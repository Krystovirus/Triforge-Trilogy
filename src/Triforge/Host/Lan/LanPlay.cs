using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Triforge.Diagnostics;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Host.Talk;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Lan;

/// <summary>
/// One game played together, each on a device of their own of the same network. It is the game of the device that opened it, on its saves:
/// it plays on and waits for nobody. Every frame it plays is told to the others (the buttons of all, whether music plays), who play the
/// same one a moment later, each seeing it from their own Link; they send their buttons back. The whole state of the game goes to who
/// comes in, and to who does not have the same any more; it is locked, only a player who has the game can open it.
/// A device that is not heard any more is out, the others are told, and it comes back by itself when it can.
/// </summary>
internal sealed partial class LanPlay : NetParty
{
    private readonly GameRunner _runner;
    private readonly object _sound;
    private readonly Action _changed;      // the picture's shape or the options may have changed
    private readonly Func<string> _busy;   // why no game can be shared now; null: one can
    private LanLink _link;
    private LanGame _game;                 // the game this device has

    public LanPlay(GameRunner runner, object sound, Action changed, Func<string> busy)
    {
        (_runner, _sound, _changed, _busy) = (runner, sound, changed, busy);
        SettingsStore.Applied += () => _setupAsked = true;
        Party.HeldFar = HeldBy;
        (Now, Version) = (this, Api.Game.Version.ToString());
        NetNotes.Install();
        TalkBubbles.Install();
    }

    private static double Clock => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    private const int kMostName = 24;

    /// <summary>This player, as the others see them named.</summary>
    private static string Name => Clean(SettingsStore.General.Controls.NetworkName is { Length: > 0 } chosen ? chosen : CrashReport.Device ?? Environment.MachineName);

    // One line, not too long; the names that come from the other devices too.
    private static string Clean(string name)
    {
        name = new string((name ?? "").Select(c => char.IsControl(c) || char.IsSurrogate(c) ? ' ' : c).ToArray()).Trim();
        return name.Length == 0 ? "?" : name.Length > kMostName ? name[..kMostName].TrimEnd() : name;
    }

    public override string MyName => Name;

    public override void AskName() =>
        UiScreens.Open(new DescribeScreen(new(EngineTexts.NetMyName, EngineTexts.NetMyNameHelp, null, (-1, ""), "OK", new[] { SettingsStore.General.Controls.NetworkName ?? "" }, kMostName), (name, _) =>
        {
            SettingsStore.General.Controls.NetworkName = name.Length == 0 ? "" : Clean(name);
            SettingsStore.Save();
        }));

    // The same every time this device plays with this profile, and nothing of it can be read in it.
    private static readonly string s_id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("Triforge.Lan|" + Environment.MachineName + "|" + CrashReport.Device + "|" + GameFolders.Profile)))[..16];

    /// <summary>Once an update of the program, before the game's frames.</summary>
    public void Update()
    {
        Tried();
        _link?.Poll();
        if (_look != _link)
            _look?.Poll();
        if (State == NetState.Open)
            UpdateOpen();
        else if (State != NetState.Off)
            UpdateGuest();
        Going();
        Looks();
        LocalPlayers.OnNetwork = Running;
        if (Worlds.Far && !Running)
            Worlds.Allowed = false;   // (nobody of another device is left: those of this one stay together)
        Worlds.Far = Running;
    }

    /// <summary>The game is left for good: the others are told.</summary>
    public void Quit()
    {
        if (State == NetState.Open) Close();
        else if (State != NetState.Off) Leave();
        Search(false);
    }

    private void Stop()
    {
        if (_look == _link)
            _look = null;
        _link?.Dispose();
        _link = null;
        State = NetState.Off;
        Why = Array.Empty<string>();
    }

    // ---- The games of the network ----

    private LanLink _look;   // (the link of the game joined asks too, when it is lost)
    private readonly Dictionary<string, (FoundGame Game, double At)> _found = new();
    private double _askedAt, _lookedSince;

    public override IReadOnlyList<FoundGame> Games => _found.Values.Select(f => f.Game).OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).ToList();

    public override void Search(bool on)
    {
        if (on == (_look != null))
            return;
        if (!on)
        {
            if (_look != _link)
                _look.Dispose();
            _look = null;
            _found.Clear();
            return;
        }
        _look = LanLink.Look();
        if (_look == null)
            return;
        (_askedAt, _lookedSince) = (double.NegativeInfinity, Clock);
        _look.Found = (game, from) =>
        {
            if (game.Id != s_id)
                _found[game.Id] = (new(game.Id, Clean(game.Name), game.Players, game.Version, from), Clock);
        };
    }

    // Asked each second; from the third on, every address one by one too, now and then.
    private void Looks()
    {
        if (_look == null)
            return;
        double now = Clock;
        if (now - _askedAt >= 1)
        {
            int second = (int)(now - _lookedSince + 0.5);
            _look.Ask(eachOne: second % 5 == 2, _host?.Address);
            _askedAt = now;
        }
        foreach (var (id, f) in _found.ToArray())
            if (now - f.At > 7)
                _found.Remove(id);
    }

    // ---- The trials: --TF_LAN=open or join, then --TF_LANCUT=FRAME,SECONDS (the network cut from that frame of the game, for that long) ----
    // --TF_LAN=menu: opened from a menu (--TF_OPEN), which closes two seconds after another device came in, as players do it.

    private readonly string _tried = LaunchArgs.Get("TF_LAN");
    private readonly double[] _cut = LaunchArgs.Get("TF_LANCUT")?.Split(',').Select(double.Parse).ToArray();
    private double _cutUntil;
    private bool _begun;

    private void Tried()
    {
        if (_tried == null)
            return;
        if (_tried == "open" && !_begun)
            _begun = Open() || true;
        else if (_tried == "menu" && UiScreens.IsOpen)
        {
            if (!_begun)
                _begun = Open() || true;
            else if (_guests.Exists(g => !g.In && Clock - g.HeardAt > 2))
                UiScreens.CloseAll();
        }
        else if (_tried == "join" && !_begun)
        {
            Search(true);
            if (Games.FirstOrDefault() is { } game)
            {
                _begun = true;
                Join(game);
            }
        }
        if (_cut == null)
            return;
        if (_cutUntil == 0 && _runner.FrameCount >= _cut[0] && _link != null)
        {
            GameLog.Log($"[LAN] the network is cut for {_cut[1]} s (a trial)");
            _cutUntil = Clock + _cut[1];
            _link.Cut();
            if (State == NetState.Joined)
                Lose();
        }
    }
    private bool IsCut => Clock < _cutUntil;
}
