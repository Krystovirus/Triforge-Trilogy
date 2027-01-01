using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// A file sent to a TV from a phone or a computer of the same network, with nothing to install there: while the launcher asks for one, it
/// answers at an address the TV shows (and draws, for a phone's camera), with a page that takes the file. For the TVs whose own screen of
/// files cannot be used with a remote, or shows no folder a file could be put in (a Fire TV).
/// What comes is taken with the code the TV shows only, kept in the folder given, and read afterwards as any chosen file.
/// Once the file is there, or the question closed, nothing listens any more.
/// </summary>
internal static class SentFiles
{
    private const int kPort = 8080, kPorts = 10;       // (easy to type; the next ones when another program has it)
    private const int kWrong = 20;                     // codes tried and wrong: no more are read
    private const long kMost = 2L << 30;
    private const int kHead = 16 * 1024;
    private static readonly TimeSpan kQuiet = TimeSpan.FromSeconds(30), kWait = TimeSpan.FromMinutes(30);

    private sealed class Question
    {
        public ILauncherWindow Window;
        public string Title, Folder;
        public bool Several;
        public string[] Endings;
        public TcpListener Door;
        public int Wrong, Count;
        public readonly List<string> Files = new();
        public readonly CancellationTokenSource Over = new();
        public readonly TaskCompletionSource<(bool Here, string[] Files)> Answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static Question s_asked;

    /// <summary>The self test's: reached from this computer only (the system's firewall asks nothing).</summary>
    internal static bool OnlyHere { get; set; }

    /// <summary>Four digits, the same as long as the launcher is open: a page left open on the phone goes on.</summary>
    internal static readonly string Code = RandomNumberGenerator.GetInt32(10000).ToString("0000", CultureInfo.InvariantCulture);

    /// <summary>
    /// Asks for a file, on a thread that may wait: those that came (null: closed without one), or Here, the player will choose it with this
    /// system's own screen (or there is no network to be reached by).
    /// </summary>
    public static (bool Here, string[] Files) Ask(ILauncherWindow window, string title, bool several, IEnumerable<string> patterns, string folder)
    {
        var q = new Question { Window = window, Title = title, Several = several, Folder = folder, Endings = patterns.Select(p => p.TrimStart('*').ToLowerInvariant()).ToArray() };
        if (Mine() is not { } mine || (q.Door = Listen()) == null)
            return (true, null);
        Close(Interlocked.Exchange(ref s_asked, q));   // (one at a time)
        try
        {
            string address = $"{mine}:{((IPEndPoint)q.Door.LocalEndpoint).Port}";
            Tell(q, "send", new { title, address, code = Code, qr = QrCode.Of($"http://{address}/?{Code}") });
            _ = Accept(q);
            return q.Answer.Task.Wait(kWait) ? q.Answer.Task.Result : (false, null);
        }
        finally
        {
            Close(q);
            Interlocked.CompareExchange(ref s_asked, null, q);
            Tell(q, "send.end", null);
        }
    }

    /// <summary>The page's requests: "send.here" (this system's own screen instead), "send.cancel".</summary>
    public static object Receive(string what)
    {
        s_asked?.Answer.TrySetResult((what == "send.here", null));
        return null;
    }

    private static void Close(Question q)
    {
        if (q == null)
            return;
        q.Answer.TrySetResult((false, null));
        q.Over.Cancel();
        q.Door.Stop();
    }

    private static void Tell(Question q, string evt, object data) => q.Window.Send(JsonSerializer.Serialize(new { @event = evt, data }, State.Json));

    private static TcpListener Listen()
    {
        for (int i = 0; i <= kPorts; i++)
        {
            var door = new TcpListener(OnlyHere ? IPAddress.Loopback : IPAddress.Any, i < kPorts ? kPort + i : 0);
            try
            {
                door.Start(16);
                return door;
            }
            catch (SocketException) { door.Stop(); }
        }
        return null;
    }

    /// <summary>The address this device has on its network (null: none).</summary>
    private static IPAddress Mine()
    {
        if (OnlyHere)
            return IPAddress.Loopback;
        IPAddress found = null;
        try
        {
            // (the way out of the network: nothing is sent, the system only says which of its addresses it would use)
            using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            s.Connect(new IPAddress(new byte[] { 192, 0, 2, 1 }), 9);
            found = (s.LocalEndPoint as IPEndPoint)?.Address;
        }
        catch (SocketException) { }
        return Choose(found, Networks());
    }

    /// <summary>One address of this device, and the network it has it on.</summary>
    internal readonly record struct Network(string Name, string About, NetworkInterfaceType Type, bool WayOut, IPAddress Address);

    private static List<Network> Networks()
    {
        var on = new List<Network>();
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                // (Unknown: what Linux and Android say of some networks that work)
                if (n.OperationalStatus is not (OperationalStatus.Up or OperationalStatus.Unknown) || n.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;
                var ip = n.GetIPProperties();
                bool way = false;
                try { way = ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)); }
                catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException or IOException or UnauthorizedAccessException) { }
                on.AddRange(ip.UnicastAddresses.Select(a => new Network(n.Name, n.Description, n.NetworkInterfaceType, way, a.Address)));
            }
        }
        catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException or NotImplementedException) { }
        return on;
    }

    /// <summary>
    /// The address the others of the home reach this device at: the way out's, unless it is a VPN's (many have a home's address, 10.x, that
    /// nobody else reaches: GitHub #88); then the home network's.
    /// </summary>
    internal static IPAddress Choose(IPAddress wayOut, IReadOnlyList<Network> networks)
    {
        if (wayOut != null && IsHome(wayOut) && !networks.Any(n => n.Address.Equals(wayOut) && IsVpn(n)))
            return wayOut;
        // (the one with a way out first: a computer also has networks of its own, for its virtual machines)
        return networks.Where(n => IsHome(n.Address) && !IsVpn(n)).OrderByDescending(n => n.WayOut).Select(n => n.Address).FirstOrDefault() ?? Real(wayOut);
    }

    private static readonly string[] s_vpnNames = { "tun", "tap", "utun", "ppp", "wg", "ipsec", "tailscale", "zt", "nordlynx", "proton" };
    private static readonly string[] s_vpnWords = { "vpn", "wireguard", "wintun", "tailscale", "zerotier", "tap-windows", "openvpn", "nordlynx" };

    private static bool IsVpn(Network n) => n.Type is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp
        || s_vpnNames.Any(v => n.Name.StartsWith(v, StringComparison.OrdinalIgnoreCase))
        || s_vpnWords.Any(v => n.Name.Contains(v, StringComparison.OrdinalIgnoreCase) || n.About.Contains(v, StringComparison.OrdinalIgnoreCase));

    private static IPAddress Real(IPAddress a) => a == null || a.Equals(IPAddress.Any) || IPAddress.IsLoopback(a) ? null : a;

    private static bool IsHome(IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork && a.GetAddressBytes() is var b
        && (b[0] == 10 || b[0] == 172 && b[1] is >= 16 and < 32 || b[0] == 192 && b[1] == 168);

    // ---------------------------------------------------------------- what the phone asks

    private static async Task Accept(Question q)
    {
        try
        {
            while (!q.Over.IsCancellationRequested)
                _ = Serve(q, await q.Door.AcceptTcpClientAsync(q.Over.Token));
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException or InvalidOperationException) { }
    }

    private static async Task Serve(Question q, TcpClient client)
    {
        using (client)
            try
            {
                client.NoDelay = true;
                var stream = client.GetStream();
                var (head, rest) = await Head(q, stream);
                if (head == null)
                    return;
                bool last = await Answer(q, stream, head, rest);
                // (what it still sends is read for a moment: closed at once, a browser may not see the answer)
                client.Client.Shutdown(SocketShutdown.Send);
                using var soon = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                var away = new byte[8192];
                try { while (await stream.ReadAsync(away, soon.Token) > 0) { } }
                catch (OperationCanceledException) { }
                if (last)
                    q.Answer.TrySetResult((false, q.Files.ToArray()));
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
    }

    private static async Task<int> Read(Question q, Stream from, Memory<byte> to)
    {
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(q.Over.Token);
        quiet.CancelAfter(kQuiet);
        return await from.ReadAsync(to, quiet.Token);
    }

    // The request's lines, and what was already read of what follows them.
    private static async Task<(string[] Lines, byte[] After)> Head(Question q, Stream stream)
    {
        var got = new byte[kHead];
        int n = 0;
        while (n < got.Length)
        {
            int more = await Read(q, stream, got.AsMemory(n));
            if (more == 0)
                return default;
            n += more;
            int end = got.AsSpan(0, n).IndexOf("\r\n\r\n"u8);
            if (end >= 0)
                return (Encoding.ASCII.GetString(got, 0, end).Split("\r\n"), got[(end + 4)..n]);
        }
        return default;
    }

    private static string Header(string[] head, string name) =>
        head.Skip(1).FirstOrDefault(l => l.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))?[(name.Length + 1)..].Trim();

    // True: the last file asked for is there.
    private static async Task<bool> Answer(Question q, Stream stream, string[] head, byte[] rest)
    {
        string[] first = head[0].Split(' ');
        string path = first.Length > 1 ? first[1] : "", query = path.Contains('?') ? path[(path.IndexOf('?') + 1)..] : "";
        path = path.Split('?')[0];
        if (first[0] == "GET" && path == "/")
        {
            await Say(stream, "200 OK", "text/html", Page(q));
            return false;
        }
        // (another site opened in a browser of the network cannot give that header: this answers no question of whether it may)
        bool known = Header(head, "X-Code") == Code && Volatile.Read(ref q.Wrong) < kWrong;
        if (path is not ("/code" or "/file" or "/log"))
        {
            await Say(stream, "404 Not Found", "text/plain", "");
            return false;
        }
        if (!known)
        {
            Interlocked.Increment(ref q.Wrong);
            await Say(stream, "403 Forbidden", "text/plain", Language.Say("This is not the code your TV shows."));
            return false;
        }
        if (path == "/log")
        {
            string log = GameLog();
            await Say(stream, log == null ? "404 Not Found" : "200 OK", "text/plain", log ?? "");
            return false;
        }
        if (path == "/code" || first[0] != "POST")
        {
            await Say(stream, "200 OK", "text/plain", File.Exists(LogFile) ? "log" : "");
            return false;
        }

        var asked = query.Split('&').Select(p => p.Split('=', 2)).Where(p => p.Length == 2).ToLookup(p => p[0], p => Uri.UnescapeDataString(p[1]));
        string name = FileName(asked["name"].FirstOrDefault());
        if (!q.Endings.Any(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase)) || !long.TryParse(Header(head, "Content-Length"), out long length) || length is <= 0 or > kMost)
        {
            await Say(stream, "415 Unsupported Media Type", "text/plain", string.Format(Language.Say("“{0}” is not the kind of file asked for."), name));
            return false;
        }
        try
        {
            string folder = Path.Combine(q.Folder, Interlocked.Increment(ref q.Count).ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, name);
            try { await Keep(q, stream, rest, length, file, name); }
            catch
            {
                Tell(q, "send.progress", null);   // (waiting again)
                throw;
            }
            lock (q.Files)
                q.Files.Add(file);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException { InnerException: not SocketException })
        {
            await Say(stream, "507 Insufficient Storage", "text/plain", Language.Say("The TV could not keep this file: it may have no room left."));
            return false;
        }
        await Say(stream, "200 OK", "text/plain", "");
        return !q.Several || asked["left"].FirstOrDefault() is null or "0";
    }

    private static string FileName(string name)
    {
        name = (name ?? "").Replace('\\', '/');
        name = new string(name[(name.LastIndexOf('/') + 1)..].Select(c => char.IsControl(c) || "<>:\"|?*".Contains(c) ? '_' : c).ToArray()).Trim(' ', '.');
        return name.Length > 120 ? name[^120..] : name;
    }

    private static async Task Keep(Question q, Stream stream, byte[] rest, long length, string file, string name)
    {
        using var to = File.Create(file);
        await to.WriteAsync(rest.AsMemory(0, (int)Math.Min(rest.Length, length)));
        long got = rest.Length;
        double told = -1;
        var part = new byte[64 * 1024];
        while (true)
        {
            if (Math.Min(1, got / (double)length) is var f && (f - told >= 0.02 || f >= 1))
                Tell(q, "send.progress", new { name, f = told = f });
            if (got >= length)
                return;
            int more = await Read(q, stream, part.AsMemory(0, (int)Math.Min(part.Length, length - got)));
            if (more == 0)
                throw new EndOfStreamException();
            await to.WriteAsync(part.AsMemory(0, more));
            got += more;
        }
    }

    /// <summary>What the game wrote of its last run.</summary>
    internal static string LogFile => Path.Combine(PlayerFolder.For(GameInstall.Folder), "zelda_debug.log");

    private static string GameLog()
    {
        try
        {
            using var text = new StreamReader(new FileStream(LogFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return text.ReadToEnd();
        }
        catch (IOException) { return null; }
    }

    private static async Task Say(Stream stream, string status, string type, string text)
    {
        byte[] body = Encoding.UTF8.GetBytes(text);
        string head = $"HTTP/1.1 {status}\r\nContent-Type: {type}; charset=utf-8\r\nContent-Length: {body.Length}\r\nConnection: close\r\nCache-Control: no-store\r\n"
            + "X-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\n"
            + "Content-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:; connect-src 'self'\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head).Concat(body).ToArray());
        await stream.FlushAsync();
    }

    // The page of the phone or the computer, in the launcher's language.
    private static string Page(Question q)
    {
        static string Safe(string text) => HtmlEncoder.Default.Encode(text);
        return Assets.SendPage()
            .Replace("{{lang}}", Safe(Languages.Current?.Code ?? "en"))
            .Replace("{{title}}", Safe(q.Title))
            .Replace("{{kinds}}", Safe(string.Join(" · ", q.Endings)))
            .Replace("{{codeLabel}}", Safe(Language.Say("The code your TV shows")))
            .Replace("{{log}}", Safe(Language.Say("Save the game's log")))
            .Replace("{{choose}}", Safe(Language.Say("Choose the file…")))
            .Replace("{{multiple}}", q.Several ? "multiple" : "")
            .Replace("{{endings}}", JsonSerializer.Serialize(q.Endings))
            .Replace("{{texts}}", JsonSerializer.Serialize(new
            {
                gone = Language.Say("Your TV is not waiting for a file any more. Choose the file there once more, then try again."),
                wrong = Language.Say("This is not the code your TV shows."),
                kind = Language.Say("“{0}” is not the kind of file asked for."),
                sending = Language.Say("Sending “{0}”…"),
                done = Language.Say("Done! Look at your TV."),
                again = Language.Say("Send another file"),
            }));
    }
}
