using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using LiteNetLib;
using Triforge.Diagnostics;

namespace Triforge.Host.Lan;

/// <summary>What the device whose game is open answers to the others of the network that look for one.</summary>
internal sealed record LanAnswer(string Id, string Name, int Players, string Version);

/// <summary>
/// The local network, for a game played together: messages between the device whose game it is and the others (UDP, LiteNetLib), and the
/// question « who has a game open? », asked to the whole network and answered to the one who asks. Only addresses of a local network are
/// listened to. Everything is read on the game's thread (<see cref="Poll"/>).
/// </summary>
internal sealed class LanLink : IDisposable
{
    /// <summary>The device whose game is open listens on the first of these that is free.</summary>
    public const int Ports = 4;
    public static readonly int FirstPort = 47640 + (Local && int.TryParse(LaunchArgs.Get("TF_LANLOCAL"), out int trial) ? 10 * (trial - 1) : 0);

    private const string kKey = "Triforge.Lan.1";
    private static readonly byte[] kAsk = Encoding.ASCII.GetBytes("TFLAN?1"), kTell = Encoding.ASCII.GetBytes("TFLAN!1");

    private readonly NetManager _net;
    private readonly EventBasedNetListener _heard = new();
    private readonly IPAddress _on;

    public Action<NetPeer> Came;
    /// <summary>True: the other side closed; false: nothing is heard of it any more, or it never answered.</summary>
    public Action<NetPeer, bool> Gone;
    public Action<NetPeer, byte[]> Got;
    /// <summary>The game open here, told to who asks; null: none.</summary>
    public Func<LanAnswer> Answer;
    public Action<LanAnswer, IPEndPoint> Found;

    /// <summary>The network is used from now on, or not any more (a phone keeps its Wi-Fi awake meanwhile).</summary>
    public static Action<bool> Used;
    private static int s_open;
    private bool _counted;

    // --TF_LANLOCAL=1: this computer only (the trials: no question of the system's firewall); 2, 3...: apart from the first, at the same time
    private static bool Local => LaunchArgs.Has("TF_LANLOCAL");

    private LanLink()
    {
        _on = Local ? IPAddress.Loopback : IPAddress.Any;
        _net = new NetManager(_heard)
        {
            AutoRecycle = true,
            IPv6Enabled = false,
            UnconnectedMessagesEnabled = true,
            BroadcastReceiveEnabled = true,
            DisconnectTimeout = 4000,   // (a device that is not heard any more is out: the game waits for nobody)
            PingInterval = 500,
            ReconnectDelay = 300,
            MaxConnectAttempts = 8,
            UpdateTime = 5,
        };
        _heard.ConnectionRequestEvent += r => { if (IsLocal(r.RemoteEndPoint.Address)) r.AcceptIfKey(kKey); else r.Reject(); };
        _heard.PeerConnectedEvent += p => Came?.Invoke(p);
        _heard.PeerDisconnectedEvent += (p, info) => Gone?.Invoke(p, info.Reason is DisconnectReason.RemoteConnectionClose or DisconnectReason.DisconnectPeerCalled);
        _heard.NetworkReceiveEvent += (p, reader, _, _) => Got?.Invoke(p, reader.GetRemainingBytes());
        _heard.NetworkReceiveUnconnectedEvent += (from, reader, _) => Asked(from, reader.GetRemainingBytes());
        _heard.NetworkErrorEvent += (_, error) => GameLog.LogOnce("lan_" + error, $"[LAN] {error}");
    }

    /// <summary>For the device whose game is open; null: the network cannot be used.</summary>
    public static LanLink Listen()
    {
        for (int i = 0; i < Ports; i++)
        {
            var link = new LanLink();
            link._net.MaxFragmentsCount = 256;   // (who joins sends little: never a flood)
            if (link.Start(FirstPort + i))
                return link;
            link.Dispose();
        }
        return null;
    }

    /// <summary>For a device that looks for a game, and joins it; null: the network cannot be used.</summary>
    public static LanLink Look()
    {
        var link = new LanLink();
        if (link.Start(0))
            return link;
        link.Dispose();
        return null;
    }

    private bool Start(int port)
    {
        try
        {
            if (!_net.Start(_on, IPAddress.IPv6Any, port))
                return false;
            _counted = true;
            if (s_open++ == 0)
                Used?.Invoke(true);
            return true;
        }
        catch (Exception ex) when (ex is SocketException or InvalidOperationException)
        {
            GameLog.Log($"[LAN] port {port}: {ex.Message}");
            return false;
        }
    }

    public int Port => _net.LocalPort;

    public void Poll()
    {
        if (s_lag != null)
            SendLate();
        _net.PollEvents();
    }

    public NetPeer Connect(IPEndPoint to)
    {
        try { return _net.Connect(to, kKey); }
        catch (Exception ex) when (ex is SocketException or InvalidOperationException) { return null; }
    }

    public static void Send(NetPeer to, byte[] message, bool mayBeLost = false)
    {
        if (s_lag == null)
        {
            SendNow(to, message, mayBeLost);
            return;
        }
        bool lost = s_dice.Next(100) < s_lag[2];
        if (lost && mayBeLost)
            return;
        double at = Now + (s_dice.Next(s_lag[0], s_lag[1] + 1) + (lost ? 3 * s_lag[1] : 0)) / 1000.0;   // (one that must arrive is sent again)
        if (!mayBeLost)
            at = s_lastSure = Math.Max(at, s_lastSure);
        s_late.Add((at, to, message, mayBeLost));
    }

    private static void SendNow(NetPeer to, byte[] message, bool mayBeLost) =>
        to.Send(message, mayBeLost && message.Length <= to.GetMaxSinglePacketSize(DeliveryMethod.Unreliable) ? DeliveryMethod.Unreliable : DeliveryMethod.ReliableOrdered);

    // --TF_LANLAG=least,most[,lost in 100]: what this device sends takes that many milliseconds more, some of it never arrives (the trials)
    private static readonly int[] s_lag = LaunchArgs.Get("TF_LANLAG")?.Split(',').Select(int.Parse).Append(0).Take(3).ToArray();
    private static readonly List<(double At, NetPeer To, byte[] Message, bool MayBeLost)> s_late = new();
    private static readonly Random s_dice = new(1);
    private static double s_lastSure;
    private static double Now => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;

    private static void SendLate()
    {
        double now = Now;
        foreach (var l in s_late.Where(l => l.At <= now).OrderBy(l => l.At).ToArray())
            SendNow(l.To, l.Message, l.MayBeLost);
        s_late.RemoveAll(l => l.At <= now);
    }

    /// <summary>Closes one, after what was sent to it.</summary>
    public void Close(NetPeer peer) => _net.DisconnectPeer(peer);

    /// <summary>Stops without a word, as a network that is cut (the trials).</summary>
    public void Cut() => _net.Stop(false);

    public void Dispose()
    {
        (Came, Gone, Got, Found, Answer) = (null, null, null, null, null);
        _net.Stop(true);
        if (!_counted)
            return;
        _counted = false;
        if (--s_open == 0)
            Used?.Invoke(false);
    }

    // ---- Who has a game open? ----

    private void Asked(IPEndPoint from, byte[] what)
    {
        if (!IsLocal(from.Address))
            return;
        if (Answer?.Invoke() is { } mine && what.AsSpan().SequenceEqual(kAsk))
            To(from, kTell.Concat(JsonSerializer.SerializeToUtf8Bytes(mine)).ToArray());
        else if (Found != null && what.Length is > 7 and < 1000 && what.AsSpan().StartsWith(kTell))
            try
            {
                if (JsonSerializer.Deserialize<LanAnswer>(what.AsSpan(kTell.Length)) is { Id: { Length: > 0 }, Name: not null } game)
                    Found(game, from);
            }
            catch (JsonException) { }
    }

    private void To(IPEndPoint to, byte[] what)
    {
        try { _net.SendUnconnectedMessage(what, to); }
        catch (Exception ex) when (ex is SocketException or InvalidOperationException or ArgumentException) { }
    }

    private int _rounds;

    private void AskAt(IPAddress address)
    {
        for (int i = 0; i < Ports; i++)
            To(new IPEndPoint(address, FirstPort + i), kAsk);
    }

    /// <summary>
    /// Asks the whole network. <paramref name="eachOne"/>: every address of it one by one too, for the networks (and the phones asleep)
    /// that let no question to all through.
    /// </summary>
    public void Ask(bool eachOne, IPAddress last = null)
    {
        int port = FirstPort + (eachOne ? _rounds++ % Ports : 0);   // (nearly always the first one: the others, one at each round)
        AskAt(IPAddress.Loopback);
        if (Local)
            return;
        AskAt(IPAddress.Broadcast);
        if (last != null)
            AskAt(last);
        foreach (var (address, mask) in Networks())
        {
            uint own = Number(address), net = own & mask, all = net | ~mask;
            AskAt(Address(all));
            if (!eachOne)
                continue;
            uint few = mask < 0xffffff00 ? 0xffffff00 : mask;   // (a big network: the 254 addresses around this one)
            for (uint a = (own & few) + 1; a < (own & few | ~few); a++)
                if (a != own)
                    To(new IPEndPoint(Address(a), port), kAsk);
        }
    }

    private static uint Number(IPAddress a) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(a.GetAddressBytes());
    private static IPAddress Address(uint n) => new(new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n });

    /// <summary>The local networks this device is on.</summary>
    private static List<(IPAddress Address, uint Mask)> Networks()
    {
        var on = new List<(IPAddress, uint)>();
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus is not (OperationalStatus.Up or OperationalStatus.Unknown) || n.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;
                foreach (var u in n.GetIPProperties().UnicastAddresses)
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork && IsLocal(u.Address) && !IPAddress.IsLoopback(u.Address))
                        on.Add((u.Address, u.PrefixLength is > 0 and < 31 ? uint.MaxValue << 32 - u.PrefixLength : 0xffffff00));
            }
        }
        catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException or NotImplementedException) { }
        return on;
    }

    /// <summary>This device is on a network at all.</summary>
    public static bool IsThere => Local || Networks().Count != 0;

    private static bool IsLocal(IPAddress a)
    {
        if (a.IsIPv4MappedToIPv6)
            a = a.MapToIPv4();
        if (IPAddress.IsLoopback(a))
            return true;
        if (a.AddressFamily != AddressFamily.InterNetwork)
            return false;
        uint n = Number(a);
        return n >> 24 == 10 || n >> 20 == 0xac1 || n >> 16 == 0xc0a8 || n >> 16 == 0xa9fe || n >> 22 == 0x191;   // (10/8, 172.16/12, 192.168/16, 169.254/16, 100.64/10)
    }
}
