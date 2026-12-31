using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using LiteNetLib;
using Triforge.Diagnostics;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Lan;

// The device whose game it is.
internal sealed partial class LanPlay
{
    private const int kLog = 2048;                 // the frames kept for those who did not receive them yet
    private const double kQuiet = 0.5, kWeak = 1;  // seconds without a word: their Link stands still; the others are told
    private const double kAway = 15;               // the device answers but its game does not (an app left): out

    private sealed class Guest
    {
        public NetPeer Peer;
        public byte Id;
        public string Token, Name;
        public Party.Seat Seat;
        public bool In;              // the frames are for them too
        public bool SoftFlashes;
        public bool WantsState;
        public uint Acked, OwnChange;
        public double HeardAt;
        public readonly Queue<double> Said = new();   // when they said the last things

        // Their buttons, a word for each sixtieth of a second: one is taken for each frame.
        private readonly Queue<ushort> _held = new();
        private uint _last;
        private ushort _now;

        public void Hear(uint last, ushort[] newestFirst)
        {
            HeardAt = Clock;
            for (int i = newestFirst.Length - 1; i >= 0; i--)
                if ((int)(last - (uint)i - _last) > 0)
                    _held.Enqueue(newestFirst[i]);
            if ((int)(last - _last) > 0)
                _last = last;
        }

        public int Take()
        {
            if (Clock - HeardAt > kQuiet)
            {
                _held.Clear();
                return _now = 0;
            }
            // (several came at once: those that say the same are passed, a press never is)
            while (_held.Count > 2 && _held.Peek() == _now)
                _held.Dequeue();
            if (_held.TryDequeue(out ushort next))
                _now = next;
            return _now;
        }
    }

    private readonly List<Guest> _guests = new();
    protected override bool HasGuests => _guests.Exists(g => g.In);
    private readonly Dictionary<string, int> _colors = new();   // of those who were here
    private readonly LanFrame[] _log = new LanFrame[kLog];
    private uint _frame = 1;              // the next one
    private ulong _after;                 // the game as the last frame left it
    private int _loads;
    private readonly List<LanNote> _news = new();
    private List<LanPlayer> _players = new();
    private byte[] _setup;
    private bool _setupAsked;
    private int _modChanges = -1;
    private double _statesAt;
    private bool _alone;                  // everybody went at once: this device's own network may be the one lost

    public override bool Open()
    {
        if (State == NetState.Open)
            return true;
        if (State != NetState.Off)
            return false;
        if (_busy() is { } why)
        {
            Why = new[] { why };
            return false;
        }
        Search(false);
        _link = LanLink.Listen();
        if (_link == null)
        {
            Why = new[] { EngineTexts.NetCannotOpen.Text };
            return false;
        }
        _game = LanGame.Here();
        (_players, _setup, _setupAsked, _loads, _after, _alone) = (new(), null, true, ZeldaRtl.StatesLoaded, ZeldaRtl.MomentHash(), false);
        _link.Answer = () => new LanAnswer(s_id, Name, Math.Max(1, Party.Seats.Count), _game.Version);
        _link.Got = (peer, message) => Safely(peer, () => Heard(peer, message));
        _link.Gone = (peer, closed) =>
        {
            if (_guests.Find(g => g.Peer == peer) is { } g)
                Out(g, closed ? NetNews.Left : NetNews.Lost);
        };
        Why = Array.Empty<string>();
        State = NetState.Open;
        GameLog.Log($"[LAN] the game is open to the network, port {_link.Port}");
        return true;
    }

    public override void Close()
    {
        if (State != NetState.Open)
            return;
        foreach (var g in _guests)
        {
            LanLink.Send(g.Peer, new[] { (byte)LanMessage.Bye });
            Party.Remove(g.Seat);
        }
        _guests.Clear();
        SoftFlashes(false);
        for (int i = 0; i < 4; i++)   // (the word goes before the end)
        {
            _link.Poll();
            System.Threading.Thread.Sleep(5);
        }
        Stop();
        GameLog.Log("[LAN] the game is closed to the network");
    }

    // A message that makes no sense: that device is out, nobody else sees anything of it.
    private void Safely(NetPeer peer, Action read)
    {
        try { read(); }
        catch (Exception ex)   // (whatever is in it, it came from the network)
        {
            GameLog.Log($"[LAN] a message cannot be read ({ex.Message}): closed");
            _link?.Close(peer);
        }
    }

    private void Heard(NetPeer peer, byte[] message)
    {
        if (message.Length == 0)
            return;
        var r = new BinaryReader(new MemoryStream(message, 1, message.Length - 1));
        var guest = _guests.Find(g => g.Peer == peer);
        switch ((LanMessage)message[0])
        {
            case LanMessage.Hello when guest == null:
                Welcome(peer, JsonSerializer.Deserialize<LanHello>(message.AsSpan(1)));
                break;
            case LanMessage.Held when guest != null:
                uint acked = r.ReadUInt32(), last = r.ReadUInt32();
                var held = new ushort[r.ReadByte()];
                for (int i = 0; i < held.Length; i++)
                    held[i] = r.ReadUInt16();
                if ((int)(acked - guest.Acked) > 0 && (int)(_frame - acked) > 0)
                    guest.Acked = acked;
                guest.Hear(last, held);
                break;
            case LanMessage.AskState when guest != null:
                guest.WantsState = true;
                break;
            case LanMessage.Color when guest != null:
                guest.Seat.Color = PlayerColors.Next(Party.Seats, guest.Seat, r.ReadByte() != 0 ? 1 : -1);
                break;
            case LanMessage.Talk when guest != null:
                Says(guest, r);
                break;
            case LanMessage.Bye when guest != null:
                Out(guest, NetNews.Left);
                _link.Close(peer);
                break;
        }
    }

    private void Welcome(NetPeer peer, LanHello hello)
    {
        if (hello?.Game?.Mods == null || hello.Token is not { Length: > 0 and < 65 })
            throw new InvalidDataException("who is it?");
        string name = Clean(hello.Name);
        void Refuse(bool full)
        {
            GameLog.Log($"[LAN] {name} is not let in ({(full ? "four play already" : "not the same game: " + string.Join(" / ", hello.Game.Differences(_game, Name)))})");
            LanLink.Send(peer, JsonSerializer.SerializeToUtf8Bytes(new LanRefusal(full, _game)).Prepend((byte)LanMessage.Refused).ToArray());
        }
        if (hello.Game.Differences(_game, Name).Count != 0)
        {
            Refuse(full: false);
            return;
        }
        // back before the game knew that they were gone: their place is still theirs
        if (_guests.Find(g => g.Token == hello.Token) is { } same)
        {
            var before = same.Peer;
            (same.Peer, same.WantsState, same.In, same.HeardAt) = (peer, true, false, Clock);
            same.SoftFlashes = hello.SoftFlashes;
            _link.Close(before);
            LanLink.Send(peer, new[] { (byte)LanMessage.Welcome });
            Say(NetNews.Back, same);
            return;
        }
        if (Party.Seats.Count >= Party.Most)
        {
            Refuse(full: true);
            return;
        }
        byte id = 1;
        while (_guests.Exists(g => g.Id == id))
            id++;
        bool known = _colors.TryGetValue(hello.Token, out int color);
        if (!known || Party.Seats.Any(s => s.Color == color))
            color = PlayerColors.Free(Party.Seats.Count == 0 ? new[] { new Party.Seat(Party.Everything, PlayerColors.InOrder[0]) } : Party.Seats);
        var guest = new Guest { Peer = peer, Id = id, Token = hello.Token, Name = name, WantsState = true, HeardAt = Clock, SoftFlashes = hello.SoftFlashes };
        guest.Seat = new Party.Seat(Party.Network + id, color) { Name = name };
        _guests.Add(guest);
        Party.Add(guest.Seat);
        LanLink.Send(peer, new[] { (byte)LanMessage.Welcome });
        GameLog.Log($"[LAN] {name} comes in (player {Party.Seats.Count})");
        Say(known ? NetNews.Back : NetNews.Joined, guest);
        _alone = false;
    }

    private void Say(NetNews what, Guest of)
    {
        var note = new LanNote(what, of.Name, (byte)of.Seat.Color);
        _news.Add(note);
        NetNotes.Show(note.What, note.Name, note.Color);
    }

    // They play no more: their Link goes at the next frame, the game goes on.
    private void Out(Guest g, NetNews why)
    {
        _guests.Remove(g);
        _colors[g.Token] = g.Seat.Color;
        Party.Remove(g.Seat);
        GameLog.Log($"[LAN] {g.Name} is out ({why})");
        if (why == NetNews.Lost && _alone)   // (it is this device that lost it: said once, for all)
            return;
        Say(why, g);
    }

    private void UpdateOpen()
    {
        double now = Clock;
        SoftFlashes(_guests.Exists(g => g.SoftFlashes));
        // nobody is heard any more: is it this device that has no network?
        if (!_alone && _guests.Count != 0 && now - _askedNet > 1 && _guests.TrueForAll(g => now - g.HeardAt > kWeak))
        {
            _askedNet = now;
            if (IsCut || !LanLink.IsThere)
            {
                _alone = true;
                GameLog.Log("[LAN] this device lost the network");
                NetNotes.Show(EngineTexts.NetOwnLost.Text, -1);
            }
        }
        else if (_alone && _guests.Exists(g => now - g.HeardAt < kWeak))
            _alone = false;   // (back at once: nobody went)
        foreach (var g in _guests.ToArray())
        {
            g.Seat.Weak = g.In && !_alone && now - g.HeardAt > kWeak;
            if (!Party.Seats.Contains(g.Seat))   // (taken out of the players' list here)
            {
                LanLink.Send(g.Peer, new[] { (byte)LanMessage.Bye });
                _guests.Remove(g);
                Say(NetNews.Left, g);
            }
            else if (now - g.HeardAt > (IsCut ? 4 : kAway) && !g.WantsState)   // (a trial's cut: the link itself says nothing)
            {
                Out(g, NetNews.Lost);
                _link.Close(g.Peer);
            }
        }
        // this device's own network came back: whoever was here finds the game again (the port is taken once more)
        if (_alone && !IsCut && now - _listenedAt > 2 && LanLink.IsThere || IsCutOver())
            Relisten(now);
    }

    // One of them must not see the flashes: nobody does (how long they last is part of the game: it is the same for all).
    private void SoftFlashes(bool on)
    {
        uint more = on ? Features.kFeatures0_DimFlashes : 0;
        if (_runner.MoreFeatures == more)
            return;
        _runner.MoreFeatures = more;
        _runner.ApplySettings();
        _setupAsked = true;
    }

    private double _listenedAt, _askedNet;
    private bool IsCutOver()
    {
        if (_cutUntil <= 0 || IsCut || State != NetState.Open)
            return false;
        _cutUntil = -1;
        return true;
    }

    private void Relisten(double now)
    {
        (_listenedAt, _alone) = (now, false);
        var (old, again) = (_link, (LanLink)null);
        var (answer, got, gone) = (old.Answer, old.Got, old.Gone);
        old.Dispose();
        if ((again = LanLink.Listen()) == null)
        {
            _alone = true;
            _link = old;
            return;
        }
        (again.Answer, again.Got, again.Gone) = (answer, got, gone);
        _link = again;
        GameLog.Log($"[LAN] the network is back, port {_link.Port}");
    }

    // What a player of another device holds for this frame.
    private int HeldBy(int id) => _guests.Find(g => g.Id == id)?.Take() ?? 0;

    // ---- Every frame ----

    /// <summary>A frame is about to be played with those buttons: it is told to the others, after what changes before it.</summary>
    public void Give(int inputs)
    {
        if (State != NetState.Open)
            return;
        if (ZeldaRtl.MusicPlayingGiven < 0)
            ZeldaRtl.MusicPlayingGiven = ZeldaRtl.MusicPlayingHeard ? 1 : 0;   // (the same for all, whatever each one's sound does)
        ZeldaRtl.MoveView();   // (a picture was drawn of the last frame, or none: the same)
        ulong now = ZeldaRtl.MomentHash();
        bool any = _guests.Count != 0;
        if (any)
            LanTrace.Keep(_frame);

        // what changed since the last frame, and not by it: another state loaded, the game saved, an option...
        var players = Seated();
        bool newPlayers = !players.SequenceEqual(_players) || _news.Count != 0;
        _players = players;
        bool newState = now != _after || _loads != ZeldaRtl.StatesLoaded;
        if (newState)
            LanTrace.Changed(_frame, _loads != ZeldaRtl.StatesLoaded);
        _loads = ZeldaRtl.StatesLoaded;
        bool newSetup = any && SetupChanged();
        bool all = (newPlayers || newState || newSetup) && _guests.Exists(g => g.In);

        if (all || _guests.Exists(g => g.WantsState))
        {
            byte[] state = null;
            if (_guests.Exists(g => g.WantsState || g.In && newState))
            {
                if (newState && Clock - _statesAt < 0.5)
                    GameLog.LogOnce("lan_states", $"[LAN] the state changes between two frames again and again (main module {Ram.main_module_index:X2})");
                _statesAt = Clock;
                state = ZeldaRtl.CaptureState().ToBytes();
            }
            Task<byte[]> sealing = state == null ? null : Task.Run(() => ReplayFile.Seal(state));
            foreach (var g in _guests)
            {
                bool whole = g.WantsState;
                if (!whole && !(all && g.In))
                    continue;
                var change = new LanChange { Frame = _frame, You = g.Id };
                if (whole || newPlayers) change.Players = players;
                if (g.In) change.Notes.AddRange(_news);
                if (whole || newSetup) change.Setup = _setup;
                if (whole && !g.In)
                    (g.In, g.Acked) = (true, _frame - 1);
                (g.WantsState, g.OwnChange) = (false, _frame);
                if (whole || newState)
                    _sealing.Add((sealing, change, g));
                else
                    LanLink.Send(g.Peer, change.ToBytes());
            }
        }
        _news.Clear();

        var f = new LanFrame(new FrameInput((ushort)inputs, ZeldaRtl.MusicPlayingGiven == 1, Replay.Controls, Replay.Pointer, Replay.Others), (uint)now, false);
        _log[_frame % kLog] = f;
        _frame++;
        foreach (var g in _guests)
            if (g.In)
                Tell(g);
    }

    private readonly List<(Task<byte[]> State, LanChange Change, Guest To)> _sealing = new();

    /// <summary>The frame was played.</summary>
    public void AfterFrame()
    {
        if (State != NetState.Open)
            return;
        ZeldaRtl.MoveView();
        _after = ZeldaRtl.MomentHash();
        LanTrace.After();
        if (!Replay.Recording && !Replay.Playing)
            ZeldaRtl.MusicPlayingGiven = -1;
        for (int i = 0; i < _sealing.Count; i++)
        {
            var (state, change, to) = _sealing[i];
            if (!state.IsCompleted)
                continue;
            _sealing.RemoveAt(i--);
            if (!_guests.Contains(to))
                continue;
            change.State = state.Result;
            var bytes = change.ToBytes();
            GameLog.Log($"[LAN] the game's state goes to {to.Name}: {bytes.Length / 1024} KB, frame {change.Frame}");
            LanLink.Send(to.Peer, bytes);
        }
    }

    // The frames they do not have yet, as many as fit.
    private void Tell(Guest g)
    {
        if (_frame - g.Acked > kLog - 1)
        {
            (g.In, g.WantsState) = (false, true);   // (too far behind: from now on again)
            return;
        }
        uint first = g.Acked + 1;
        int n = (int)Math.Min(LanFrame.Most, _frame - first);
        if (n <= 0)
            return;
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        w.Write((byte)LanMessage.Frames);
        w.Write(first);
        w.Write((byte)n);
        for (uint f = first; f < first + n; f++)
            _log[f % kLog].Write(w, f == g.OwnChange);
        LanLink.Send(g.Peer, o.ToArray(), mayBeLost: true);
    }

    private List<LanPlayer> Seated()
    {
        if (Party.Seats.Count == 0)
            return new() { new(0, Name, 0, false) };
        return Party.Seats.Select(s => new LanPlayer((byte)(s.IsHere ? 0 : s.Device - Party.Network), s.Name ?? Name, (byte)s.Color, s.Weak)).ToList();
    }

    private (uint, int, bool, bool, bool) _shape;

    private bool SetupChanged()
    {
        var ppu = ZeldaRtl.Env.ppu;
        var shape = (_runner.GivenFeatures ?? ZeldaRtl.g_wanted_zelda_features, ppu.ownLeftRight, Config.Instance.ExtendY, Config.Instance.WideCamera, Config.Instance.WorldMap >= 2);
        if (!_setupAsked && shape == _shape && _modChanges == Api.ModSettings.Changes && _setup != null)
            return false;
        (_shape, _setupAsked, _modChanges) = (shape, false, Api.ModSettings.Changes);
        var setup = new LanSetup(SettingsStore.Current, shape.Item1, shape.Item2, shape.Item3, shape.Item4, shape.Item5,
            ModLoader.Contexts.ToDictionary(c => c.Mod.Id, c => BugLog.ForOthers(c.Settings.Copy())));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(setup);
        if (_setup != null && bytes.AsSpan().SequenceEqual(_setup))
            return false;
        _setup = bytes;
        return true;
    }
}
