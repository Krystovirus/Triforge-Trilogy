using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using LiteNetLib;
using Triforge.Api;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Lan;

// A device that plays in another's game.
internal sealed partial class LanPlay
{
    private const double kPress = 1 / 61.0;   // seconds between two words of the buttons held
    private const int kWords = 10;            // each is told that many times: a packet lost is nothing
    private const double kSilent = 1, kStuck = 15;   // seconds without a frame: it is said; the game is given up for lost
    private const int kHurry = 8;             // frames late: they are played at once

    private FoundGame _joined;                // the game chosen
    private IPEndPoint _host;                 // where it is
    private NetPeer _peer;
    private byte _me;                         // this device's number there
    private double _since, _heardAt, _toldAt;

    private readonly Dictionary<uint, LanFrame> _given = new();
    private readonly Dictionary<uint, LanChange> _changesAt = new();
    private uint _next, _have;                // the next frame to play; the last of those received one after the other
    private readonly List<ushort> _words = new();
    private uint _word;
    private bool _stateAsked;
    private double _stateAskedAt, _patience;
    private double _measuredAt;
    private int _calm = 60, _keep = 2;   // how many frames in a row one must be too many before it is given up; from how many there are too many
    private double _keptSince;
    private int _least = 999, _most, _waited;   // (for the log: how the network goes)

    // the player's own game and settings, put aside
    private ZeldaRtl.GameSnapshot _own;
    private (bool Unclean, bool StateLoaded) _ownClean;
    private GameFileOptions _ownImposed;
    private (int, bool, bool)? _ownShape;
    private Dictionary<ModContext, Dictionary<string, JsonElement>> _ownMods;

    // ---- In, and out ----

    public override void Join(FoundGame game)
    {
        if (State is not (NetState.Off or NetState.Refused))
            return;
        if (_busy() is { } why)
        {
            Refuse(why);
            return;
        }
        (_joined, _host, HostName) = (game, (IPEndPoint)game.Where, game.Name);
        _game = LanGame.Here();
        Search(false);
        State = NetState.Joining;
        Why = Array.Empty<string>();
        GameLog.Log($"[LAN] the game on {HostName} is asked for");
        Reach();
    }

    private void Refuse(params string[] why)
    {
        Stop();
        (State, Why) = (NetState.Refused, why);
        GameLog.Log($"[LAN] not joined: {string.Join(" / ", why)}");
    }

    // A connection to the game chosen (again, when it was lost).
    private void Reach()
    {
        if (_look != null && _look != _link)
            Search(false);
        _link?.Dispose();
        _link = LanLink.Look();
        (_peer, _since, IsLetIn) = (null, Clock, false);
        _given.Clear();   // (what another connection gave)
        _changesAt.Clear();
        if (_link == null)
            return;
        _link.Came = peer =>
        {
            GameLog.Log($"[LAN] {_joined.Name} answers");
            LanLink.Send(peer, JsonSerializer.SerializeToUtf8Bytes(new LanHello(s_id, Name, 0, _game, SettingsStore.General.System.DimFlashes)).Prepend((byte)LanMessage.Hello).ToArray());
        };
        _link.Got = (peer, message) => { if (peer == _peer) Told(message); };
        _link.Gone = (peer, closed) => { if (peer == _peer) Left(closed); };
        _peer = _link.Connect(_host);
    }

    // The other side is gone: before it let this device in, or since.
    private void Left(bool closed)
    {
        _peer = null;
        if (State == NetState.Joining)
            Refuse(string.Format(EngineTexts.NetNoAnswer.Text, HostName));
        else if (State == NetState.Joined)
            Lose();
    }

    // The network is lost: this device's game stops there, the others' goes on. It tries again until it is back, or the player goes home.
    private void Lose()
    {
        if (State != NetState.Joined)
            return;
        GameLog.Log("[LAN] the network is lost");
        State = NetState.Lost;
        Why = Array.Empty<string>();
        _given.Clear();
        _changesAt.Clear();
        _link?.Dispose();
        (_link, _peer) = (null, null);
        NetNotes.Waiting(null);
        UiScreens.CloseAll();
        UiScreens.Open(new NetLostScreen());
    }

    // The game is closed there, or this device was taken out of it.
    private void Over(params string[] why)
    {
        GameLog.Log("[LAN] the game joined is over");
        _link?.Dispose();
        (_link, _peer) = (null, null);
        if (State == NetState.Joining)
        {
            Refuse(why);
            return;
        }
        bool shown = State == NetState.Lost;
        (State, Why) = (NetState.Over, why);
        NetNotes.Waiting(null);
        if (shown)
            return;
        UiScreens.CloseAll();
        UiScreens.Open(new NetLostScreen());
    }

    public override void Leave()
    {
        if (State is NetState.Off or NetState.Open)
            return;
        if (_peer != null)
        {
            LanLink.Send(_peer, new[] { (byte)LanMessage.Bye });
            for (int i = 0; i < 4 && _link != null; i++)   // (the word goes before the end)
            {
                _link.Poll();
                System.Threading.Thread.Sleep(5);
            }
        }
        bool played = LocalPlayers.Follows;
        Together();
        _given.Clear();
        _changesAt.Clear();
        _peer = null;
        Search(false);
        Stop();
        if (played)
            Back();
    }

    // The player's own game put aside, the other one played in its place. Nothing of it is written here.
    private void Begin()
    {
        if (LocalPlayers.Follows)
            return;
        lock (_sound)
        {
            _own = ZeldaRtl.CaptureState();
            _ownClean = AchievementBook.Cleanness;
            ZeldaRtl.BeginForeignGame();
        }
        (_ownImposed, _ownShape) = (SettingsStore.Imposed, GameStartup.ImposedShape);
        ModSettings.Hold(true);
        _ownMods = ModLoader.Contexts.ToDictionary(c => c, c => c.Settings.Copy());
        LocalPlayers.Follows = true;
    }

    // The player's own game as it was.
    private void Back()
    {
        LocalPlayers.Follows = LocalPlayers.OnNetwork = false;
        Party.Set(Array.Empty<Party.Seat>());
        NetNotes.Waiting(null);
        foreach (var (mod, values) in _ownMods)
            mod.Settings.Take(values);
        ModSettings.Hold(false);
        (_runner.GivenFeatures, Config.WholeMapGiven) = (null, null);
        SettingsStore.Impose(_ownImposed);
        GameHost.Services.ImposeViewShape(_ownShape);
        lock (_sound)
        {
            ZeldaRtl.MusicPlayingGiven = -1;
            ZeldaRtl.EndForeignGame();
            ZeldaRtl.RestoreState(_own);
            AchievementBook.Cleanness = _ownClean;
        }
        _own = null;
        _changed();
        GameLog.Log("[LAN] back to the game played here");
    }

    public override void ChangeColor(int way)
    {
        if (State == NetState.Joined && _peer != null)
            LanLink.Send(_peer, new[] { (byte)LanMessage.Color, (byte)(way > 0 ? 1 : 0) });
    }

    // ---- What is told ----

    private void Told(byte[] message, byte from = 0)
    {
        if (message.Length == 0)
            return;
        try
        {
            var r = new BinaryReader(new MemoryStream(message, 1, message.Length - 1));
            if (IsApart)
                _heardAt = Clock;
            var guest = IsApart ? _guests.Find(g => g.Id == from) : null;
            if (from != 0 && guest != null && OfFollower((LanMessage)message[0], guest, r))
                return;
            switch ((LanMessage)message[0])
            {
                case LanMessage.Pass when from == 0:
                    Told(message[2..], (byte)(r.ReadByte() & 0x7f));
                    break;
                case not (LanMessage.Went or LanMessage.Goes or LanMessage.Come or LanMessage.Stay or LanMessage.Change or LanMessage.Frames) when from != 0:
                    break;   // (the game's device says all else)
                case LanMessage.Refused:
                    var refusal = JsonSerializer.Deserialize<LanRefusal>(message.AsSpan(1));
                    Over(refusal.Full ? new[] { EngineTexts.PlayersFull.Text } : _game.Differences(refusal.Game, HostName).ToArray());
                    break;
                case LanMessage.Welcome:
                    IsLetIn = true;
                    break;
                case LanMessage.Bye:
                    Over(string.Format(EngineTexts.NetClosed.Text, HostName));
                    break;
                case LanMessage.Talk:
                    Said(r);
                    break;
                case LanMessage.Where:
                    if (State == NetState.Joined) Hear(LanWhere.Read(r));
                    break;
                case LanMessage.File: FileChanged(r, null); break;
                case LanMessage.Come: Comes(r, from); break;
                case LanMessage.Stay: _comes = false; break;
                case LanMessage.Went: _goTo = -1; break;
                case LanMessage.Goes:
                    if (!IsApart && from == _leader)
                        _leaderGoes = r.ReadUInt32();
                    break;
                case LanMessage.Change:
                    Changes(LanChange.Read(r), from);
                    break;
                case LanMessage.Frames when State == NetState.Joined && (IsApart || from != _leader):
                    break;
                case LanMessage.Frames:
                    uint first = r.ReadUInt32();
                    int n = r.ReadByte();
                    for (uint f = first; f < first + n; f++)
                    {
                        var frame = LanFrame.Read(r);
                        if (State == NetState.Joined ? f >= _next && f < _next + kLog : _given.Count < kLog)
                            _given.TryAdd(f, frame);
                    }
                    if (State == NetState.Joined && Reached())
                        _heardAt = Clock;
                    break;
            }
        }
        catch (Exception ex)   // (whatever is in it, it came from the network)
        {
            GameLog.Log($"[LAN] a message cannot be read: {ex.Message}");
            if (from != 0)
                return;
            Over(string.Format(EngineTexts.NetNoAnswer.Text, HostName));
        }
    }

    // The frames received one after the other, as far as they go.
    private bool Reached()
    {
        uint before = _have;
        while (_given.ContainsKey(_have + 1))
            _have++;
        return _have != before;
    }

    private void Changes(LanChange c, byte from)
    {
        _me = c.You;
        bool met = State == NetState.Joined && c.State != null && c.Met && (IsApart || from != _leader);
        if (State == NetState.Joined && !met && (IsApart || from != _leader))
        {
            c.State = null;   // (of the place he left)
            if (from == 0)
                FromTheGame(c);
            else if (!IsApart && _early.Count < 50)
                _early.Add((from, c));   // (he leads from a frame that was not played here yet)
            return;
        }
        if (c.State != null && (State != NetState.Joined || met))
        {
            if (met)
            {
                LeavesThem(from);
                _given.Clear();   // (another leader's count of frames)
                _changesAt.Clear();
            }
            Together();
            _leader = from;
            _early.Clear();
            if (from == 0)
                (_playersThere, _setupThere) = (null, null);
            // in: this device's own game waits aside, the other one begins at that frame
            c.State = ReplayFile.Unseal(c.State);
            Begin();
            From(c);
            bool again = State == NetState.Lost;
            State = NetState.Joined;
            LocalPlayers.OnNetwork = true;
            Seats(c.Players);
            if (met)
            {
                GameLog.Log($"[LAN] with the others again, from frame {c.Frame}");
                return;
            }
            UiScreens.CloseAll();
            NetNotes.Show(again ? EngineTexts.NetBackIn.Text : string.Format(EngineTexts.NetYouAre.Text, Mine + 1), Party.ColorOf(Mine));
            GameLog.Log($"[LAN] in the game of {HostName}, player {Mine + 1}, from frame {c.Frame}");
            return;
        }
        // (before the game itself is there: kept for the frame it goes with, which could not be played without it)
        if (State == NetState.Joined ? (int)(c.Frame - _next) < 0 : _changesAt.Count >= 100)
            return;
        if (c.State != null)
            c.State = ReplayFile.Unseal(c.State);
        if (c.State != null && (IsStopped || (int)(c.Frame - _have) > 1))   // (or the frames between are not told any more: too many were missed)
            From(c);
        else
            _changesAt[c.Frame] = c;
    }

    // The game goes on from that frame, with the state that comes with it.
    private void From(LanChange c)
    {
        foreach (uint f in _given.Keys.Where(f => f < c.Frame).ToArray())
            _given.Remove(f);
        foreach (uint f in _changesAt.Keys.Where(f => f < c.Frame).OrderDescending().ToArray())
        {
            _changesAt.Remove(f, out var before);   // (its state is an older one; what else it says still holds)
            c.Players ??= before.Players;
            c.Setup ??= before.Setup;
        }
        (_next, _have, _heardAt, _playedAt, _stateAsked) = (c.Frame, c.Frame - 1, Clock, Clock, false);
        _spares.Clear();
        _changesAt[c.Frame] = c;
        Reached();
    }

    // Frames are there, none can be played: what comes before the next one never came.
    private bool IsStopped => State == NetState.Joined && !IsApart && _have >= _next && Ready == 0;
    private double _playedAt;

    private int Mine => Math.Max(0, Party.Seats.ToList().FindIndex(s => s.IsHere));

    // Who plays, as the game's device has them.
    private void Seats(List<LanPlayer> players)
    {
        if (players == null)
            return;
        // (the seats that are the same are kept: a sole player's list is none)
        Party.Set(players.Select(p => new Party.Seat(p.Id == _me ? Party.Everything : Party.Network + p.Id, p.Color) { Name = Clean(p.Name), Weak = p.Weak }));
        WhoIsAway();
    }

    private void UpdateGuest()
    {
        double now = Clock;
        switch (State)
        {
            case NetState.Joining when now - _since > 12 && !IsLetIn:
                Refuse(string.Format(EngineTexts.NetNoAnswer.Text, HostName));
                break;
            case NetState.Joined:
                double quiet = now - _heardAt;
                if (now - _measuredAt > 30 && _peer != null)
                {
                    if (_measuredAt > 0)
                        GameLog.Log($"[LAN] {_peer.RoundTripTime} ms there and back, {_least} to {_most} frames ahead, {_waited} times without one");
                    (_measuredAt, _least, _most, _waited) = (now, 999, 0, 0);
                }
                if (quiet > kDrops && !IsApart && _leader != 0)
                {
                    // the one who played this place is not heard any more, the game's device is: he goes on by himself (they meet again, if he is there)
                    GameLog.Log($"[LAN] nothing from player number {_leader}: on alone");
                    OnAlone();
                    quiet = 0;
                }
                NetNotes.Waiting(quiet > kSilent ? string.Format(EngineTexts.NetWaiting.Text, _leader == 0 ? HostName : NameOf(_leader)) : null);
                if (quiet > kStuck)
                    Lose();
                else if (now - _playedAt > 3 && IsStopped && (!_stateAsked || now - _stateAskedAt > 3) && _peer != null)
                {
                    // (never seen since what is sent keeps its order; a game that stands still without a word is the worst that can be)
                    GameLog.Log($"[LAN] frame {_next} cannot be played, what comes before it is not there: the state is asked for");
                    (_stateAsked, _stateAskedAt) = (true, now);
                    SendTo(_leader, new[] { (byte)LanMessage.AskState });
                }
                break;
            case NetState.Lost when !IsCut:
                // asked of the whole network: it may have another address now
                if (_peer == null && _look == null)
                    Search(true);
                if (_peer == null && _found.TryGetValue(_joined.Id, out var again) && now - again.At < 3)
                {
                    _host = (IPEndPoint)again.Game.Where;
                    Reach();
                }
                else if (_peer != null && now - _since > 6 && !IsLetIn)
                    (_link, _peer) = (Dropped(), null);
                break;
        }
    }

    private LanLink Dropped()
    {
        _link?.Dispose();
        return null;
    }

    // ---- The frames ----

    private readonly Queue<int> _spares = new();   // how many frames were left after each update, of late

    /// <summary>The buttons held here now: they are the player's in the game of the others.</summary>
    public void Holds(int buttons)
    {
        if (State != NetState.Joined || _peer == null)
            return;
        ushort word = (ushort)(buttons & ZeldaGame.FourthItem.All);
        double now = Clock;
        if (now - _toldAt < kPress && _words.Count != 0 && _words[0] == word)
            return;
        _toldAt = now;
        _words.Insert(0, word);
        if (_words.Count > kWords)
            _words.RemoveAt(kWords);
        _word++;
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        w.Write((byte)LanMessage.Held);
        w.Write(_have);
        w.Write(_word);
        w.Write((byte)_words.Count);
        foreach (ushort b in _words)
            w.Write(b);
        SendTo(IsApart ? (byte)0 : _leader, o.ToArray(), mayBeLost: true);
    }

    /// <summary>The frames that can be played now, one after the other.</summary>
    private int Ready
    {
        get
        {
            int n = 0;
            for (uint f = _next; f <= _have && n < 600 && (!_given[f].Changes || _changesAt.ContainsKey(f)); f++)
                n++;
            return n;
        }
    }

    /// <summary>
    /// How many frames to play now, for those due by this device's clock: never more than were received; one more when some always wait
    /// (the player's buttons would show late for nothing), and all of them at once when it is far behind.
    /// </summary>
    public double Pace(double due, out bool hurries)
    {
        hurries = false;
        if (IsApart)
            return due;
        int ready = State == NetState.Joined ? Ready : 0, whole = (int)due;
        if (whole > 0)
        {
            (_least, _most) = (Math.Min(_least, ready), Math.Max(_most, ready));
            if (ready == 0)
            {
                _waited++;
                (_calm, _keep, _keptSince) = (Math.Min(_calm * 2, 1800), Math.Min(_keep + 1, 4), Clock);   // (this network is not that regular: one frame more is kept in hand)
            }
        }
        if (ready == 0)
        {
            _spares.Clear();
            return Math.Min(due, 0.999);   // (the picture stays where it is)
        }
        if (ready - whole > kHurry)
        {
            _spares.Clear();
            hurries = true;
            return Math.Min(ready - 2, 30);
        }
        if (whole == 0)
            return due;
        if (whole >= ready)
            return ready + due - whole;
        _spares.Enqueue(ready - whole);
        if (_spares.Count >= _calm)
        {
            if (_keep > 2 && Clock - _keptSince > 60)
                (_keep, _keptSince) = (_keep - 1, Clock);
            if (_spares.Min() >= _keep)
            {
                _spares.Clear();
                return due + 1;
            }
            _spares.Dequeue();
        }
        return due;
    }

    /// <summary>The next frame as the game's device played it: its buttons, after what changed before it.</summary>
    public int Take()
    {
        if (!_given.Remove(_next, out var f))
            return 0;   // (never: Pace gives none that is not there)
        ZeldaRtl.MoveView();
        WhoIsAway();
        if (f.Changes && _changesAt.Remove(_next, out var c))
        {
            try
            {
                Apply(c);
                HasSeen(c.Seen);
                if (c.State == null)
                    _away = c.Away.ToList();
                WhoIsAway();
            }
            catch (Exception ex)
            {
                // (nothing of the player's own is lost: it is put back as they leave)
                GameLog.Log($"[LAN] frame {_next}: what changes cannot be read: {ex.Message}");
                Over(string.Format(EngineTexts.NetNoAnswer.Text, HostName));
                return 0;
            }
        }
        if ((uint)ZeldaRtl.MomentHash() != f.Hash && (!_stateAsked || Clock - _stateAskedAt > 3) && Clock - _stateAskedAt > _patience)
        {
            // (a mod that keeps something of its own outside the game's state: again and again, less and less often)
            _patience = Clock - _stateAskedAt < 2 * _patience + 2 ? Math.Min(2 * _patience + 0.25, 10) : 0;
            // not the same game any more: the whole of it is asked for, and this one goes on until it is there
            GameLog.Log($"[LAN] frame {_next}: the game is not the same here (module {Ram.main_module_index:X2}.{Ram.submodule_index:X2}); its state is asked for");
            (_stateAsked, _stateAskedAt) = (true, Clock);
            LanTrace.Differs(_next);
            if (_peer != null)
                SendTo(_leader, new[] { (byte)LanMessage.AskState });
        }
        _playedAt = Clock;
        var i = f.Input;
        ZeldaRtl.MusicPlayingGiven = i.Music ? 1 : 0;
        (Replay.Controls, Replay.Pointer, Replay.Others) = (i.Controls, i.Pointer, i.Others);
        _next++;
        return i.Buttons;
    }

    private void Apply(LanChange c)
    {
        Seats(c.Players);
        foreach (var n in c.Notes)
            NetNotes.Show(n.What, Clean(n.Name), n.Color);
        if (c.File != null)
            IntoFile(c.File);
        if (c.Setup != null)
        {
            (_setup, _setupAsked) = (c.Setup, true);
            var s = JsonSerializer.Deserialize<LanSetup>(c.Setup);
            foreach (var mod in ModLoader.Contexts)
                if (s.Mods.TryGetValue(mod.Mod.Id, out var values))
                    mod.Settings.Take(values.ToDictionary(kv => kv.Key, kv => JsonSerializer.SerializeToElement(kv.Value)));
            (_runner.GivenFeatures, Config.WholeMapGiven) = (s.Features, s.WholeMap);
            SettingsStore.Impose(s.Options);
            GameHost.Services.ImposeViewShape((s.Sides, s.Taller, s.WideCamera));
        }
        if (c.State != null)
        {
            ZeldaRtl.RestoreState(ZeldaRtl.GameSnapshot.FromBytes(c.State));
            LinkColors.TakeOwnLook();
            _stateAsked = false;
            Worlds.Forget();
            Elsewhere(c.Away);
        }
    }
}
