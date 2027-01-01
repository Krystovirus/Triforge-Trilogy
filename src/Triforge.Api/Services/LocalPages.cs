using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Pages a mod shows in a browser of this computer (<c>Game.Ui.LocalPages</c>): what a streaming program's "Browser source" shows over the game, a tracker on the
/// second screen, or on a phone of the home when the player opens it to them. Nothing is sent anywhere else, and a page only shows: what comes from it is never read.
/// </summary>
/// <example><code>
/// var page = Game.Ui.LocalPages.Open(8377);
/// page.Put("/", "text/html", """
///     &lt;p id="count"&gt;&lt;/p&gt;
///     &lt;script&gt;
///       // what it hears: the name, a line break, what was said
///       new WebSocket(`ws://${location.host}/live?what=rupees`).onmessage = e => count.textContent = e.data.split('\n')[1];
///     &lt;/script&gt;
///     """);
/// // every page open shows it
/// Game.Events.Frame.Ended.Subscribe(_ => page.Say("rupees", Game.Link.Rupees.ToString()));
/// </code></example>
public sealed class LocalPages
{
    /// <summary>The one LocalPages (<c>Game.Ui</c> gives it).</summary>
    internal static readonly LocalPages Instance = new();

    private readonly List<LocalPage> _open = new();

    private LocalPages() { }

    /// <summary>Opens an address on this computer, <c>http://localhost:port/</c>. Null when another program has that number, or its next ones, already.</summary>
    /// <param name="port">Its number, 1024 to 65535: the same each time, for the player gives it to their streaming program once.</param>
    /// <param name="toTheHome">The devices of the home may open it too. Only when the player asked for it: their system may then ask them whether to allow it.</param>
    public LocalPage Open(int port, bool toTheHome = false)
    {
        if (port is < 1024 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(port));
        for (int i = 0; i < 5 && port + i <= 65535; i++)
            try
            {
                var page = new LocalPage(port + i, toTheHome, p => { lock (_open) _open.Remove(p); });
                lock (_open)
                    _open.Add(page);
                return page;
            }
            catch (SocketException) { }   // (taken: the next one)
        return null;
    }

    internal void CloseAll()
    {
        LocalPage[] all;
        lock (_open)
            all = _open.ToArray();
        foreach (var page in all)
            page.Close();
    }
}

/// <summary>An address of this computer where a mod shows pages (<see cref="LocalPages.Open"/>). Its functions may be used from any thread.</summary>
public sealed class LocalPage
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _over = new();
    private readonly ConcurrentDictionary<string, (string Kind, byte[] What)> _files = new(StringComparer.Ordinal);
    private readonly object _lock = new();
    private readonly Dictionary<string, string> _said = new();
    private readonly List<Listener> _listeners = new();
    private readonly Action<LocalPage> _closed;

    private sealed class Listener
    {
        public string[] What;
        public readonly Dictionary<string, string> Waiting = new();   // the newest of each not sent yet: an older one is of no use any more
        public readonly SemaphoreSlim Woken = new(0, 1);
    }

    internal LocalPage(int port, bool toTheHome, Action<LocalPage> closed)
    {
        (Port, _closed) = (port, closed);
        _listener = new TcpListener(toTheHome ? IPAddress.Any : IPAddress.Loopback, port);
        if (OperatingSystem.IsWindows())
            _listener.ExclusiveAddressUse = true;
        _listener.Start(16);
        IsToTheHome = toTheHome;
        _ = Task.Run(Accept);
    }

    /// <summary>Its number.</summary>
    public int Port { get; }

    /// <summary>The devices of the home may open it too.</summary>
    public bool IsToTheHome { get; }

    /// <summary>It is open.</summary>
    public bool IsOpen => !_over.IsCancellationRequested;

    /// <summary>Its address on this computer, with no stroke at its end: "http://localhost:8377".</summary>
    public string Address => $"http://localhost:{Port}";

    /// <summary>Its address for a device of the home (the same as <see cref="Address"/> when it is not open to them, or when this computer has no network).</summary>
    public string HomeAddress
    {
        get
        {
            if (!IsToTheHome)
                return Address;
            try
            {
                // (the address of this computer on the way out; nothing is sent)
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
                socket.Connect("192.0.2.1", 9);
                return $"http://{((IPEndPoint)socket.LocalEndPoint).Address}:{Port}";
            }
            catch (SocketException) { return Address; }
        }
    }

    /// <summary>How many pages listen now.</summary>
    public int Listeners { get { lock (_lock) return _listeners.Count; } }

    /// <summary>Someone listens to that ("": to anything): what nobody sees need not be made.</summary>
    public bool IsHeard(string what = "")
    {
        lock (_lock)
            return what.Length == 0 ? _listeners.Count != 0 : _listeners.Any(l => l.What.Contains(what));
    }

    /// <summary>What an address of it gives: a page, a script, a picture...</summary>
    /// <param name="path">"/" for the first page, "/board.js"... What follows a "?" is the page's own, and not looked at.</param>
    /// <param name="kind">"text/html", "text/javascript", "image/png", "font/ttf"...</param>
    /// <param name="what">Its bytes.</param>
    public void Put(string path, string kind, byte[] what)
    {
        if (path is not { Length: > 0 } || path[0] != '/')
            throw new ArgumentException("A path begins with /", nameof(path));
        _files[path] = (kind.StartsWith("text/", StringComparison.Ordinal) && !kind.Contains("charset") ? kind + "; charset=utf-8" : kind, what ?? throw new ArgumentNullException(nameof(what)));
    }

    /// <summary>The same with a text.</summary>
    public void Put(string path, string kind, string what) => Put(path, kind, Encoding.UTF8.GetBytes(what ?? throw new ArgumentNullException(nameof(what))));

    /// <summary>
    /// Tells the pages something new: those that listen to it get it at once (<c>new WebSocket(`ws://${location.host}/live?what=NAME`).onmessage</c>, several
    /// names with several <c>what=</c>), those opened later get the last one as they open. What they get: the name, a line break, the text. A page that is slow gets the
    /// newest only. Closed (the game was left), a page tries again by itself a second later if it wants to be there when the game comes back.
    /// </summary>
    /// <param name="what">Its name: a page may listen to one thing and not to another.</param>
    /// <param name="text">What is said, on one line (JSON...).</param>
    public void Say(string what, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.AsSpan().ContainsAny('\r', '\n'))
            throw new ArgumentException("On one line", nameof(text));
        lock (_lock)
        {
            _said[what] = text;
            foreach (var l in _listeners)
                if (l.What.Contains(what))
                {
                    l.Waiting[what] = text;
                    if (l.Woken.CurrentCount == 0)
                        l.Woken.Release();
                }
        }
    }

    /// <summary>Closes it: its pages do not change any more.</summary>
    public void Close()
    {
        if (!IsOpen)
            return;
        _over.Cancel();
        _listener.Stop();
        _closed(this);
    }

    private async Task Accept()
    {
        while (IsOpen)
            try
            {
                var client = await _listener.AcceptTcpClientAsync(_over.Token);
                _ = Task.Run(() => Serve(client));
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException or InvalidOperationException)
            {
                if (IsOpen)
                    await Task.Delay(100);
            }
    }

    private async Task Serve(TcpClient client)
    {
        using (client)
            try
            {
                client.NoDelay = true;
                var stream = client.GetStream();
                while (IsOpen)
                {
                    using var soon = CancellationTokenSource.CreateLinkedTokenSource(_over.Token);
                    soon.CancelAfter(TimeSpan.FromSeconds(30));
                    string asked = await Head(stream, soon.Token);
                    if (asked == null)
                        return;
                    string[] words = asked.Split("\r\n")[0].Split(' ');
                    // (only a page of ours asks: another site's, open in the same browser, learns nothing from it)
                    if (words.Length < 3 || words[0] is not ("GET" or "HEAD") || !OurOwn(asked))
                    {
                        await Answer(stream, "400 Bad Request", "text/plain", "", false);
                        return;
                    }
                    string[] parts = words[1].Split('?', 2);
                    string path = Uri.UnescapeDataString(parts[0]);
                    if (path == "/live")
                    {
                        if (Head(asked, "sec-websocket-key") is { Length: > 0 } key && Head(asked, "origin") is var from && (from.Length == 0 || from.EndsWith("//" + Head(asked, "host"), StringComparison.OrdinalIgnoreCase)))
                            await Live(stream, key, parts.Length < 2 ? [] : parts[1].Split('&').Where(p => p.StartsWith("what=", StringComparison.Ordinal)).Select(p => Uri.UnescapeDataString(p[5..])).ToArray());
                        else
                            await Answer(stream, "400 Bad Request", "text/plain", "", false);
                        return;
                    }
                    if (_files.TryGetValue(path, out var file))
                        await Answer(stream, "200 OK", file.Kind, file.What, words[0] == "HEAD");
                    else
                        await Answer(stream, "404 Not Found", "text/plain", "", false);
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
            catch (Exception ex) { ModLog.Error(null, "a page of this computer", ex); }
    }

    // The name it is asked by: this computer's, or its number on the home's network (another name would be a page elsewhere that points here).
    private static bool OurOwn(string head)
    {
        string host = Head(head, "host");
        int colon = host.LastIndexOf(':');
        string name = colon > 0 && !host.EndsWith(']') ? host[..colon] : host;
        return name.Equals("localhost", StringComparison.OrdinalIgnoreCase) || IPAddress.TryParse(name.Trim('[', ']'), out _);
    }

    // One line of what was asked, by its name.
    private static string Head(string asked, string name) =>
        asked.Split("\r\n").FirstOrDefault(l => l.Length > name.Length && l[name.Length] == ':' && l.StartsWith(name, StringComparison.OrdinalIgnoreCase))?[(name.Length + 1)..].Trim() ?? "";

    private static async Task<string> Head(NetworkStream stream, CancellationToken over)
    {
        var all = new byte[8192];
        for (int n = 0; n < all.Length;)
        {
            int got = await stream.ReadAsync(all.AsMemory(n), over);
            if (got == 0)
                return null;
            n += got;
            int end = all.AsSpan(0, n).IndexOf("\r\n\r\n"u8);
            if (end >= 0)
                return Encoding.ASCII.GetString(all, 0, end);
        }
        return null;
    }

    private static Task Answer(NetworkStream stream, string how, string kind, string what, bool headOnly) => Answer(stream, how, kind, Encoding.UTF8.GetBytes(what), headOnly);

    private static async Task Answer(NetworkStream stream, string how, string kind, byte[] what, bool headOnly)
    {
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {how}\r\nContent-Type: {kind}\r\nContent-Length: {what.Length}\r\nCache-Control: no-cache\r\nX-Content-Type-Options: nosniff\r\n\r\n"));
        if (!headOnly)
            await stream.WriteAsync(what);
    }

    private async Task Live(NetworkStream stream, string key, string[] what)
    {
        var me = new Listener { What = what };
        lock (_lock)
        {
            if (_listeners.Count >= 64)
                return;
            _listeners.Add(me);
            foreach (string name in what)
                if (_said.TryGetValue(name, out string last))
                    me.Waiting[name] = last;
            if (me.Waiting.Count != 0)
                me.Woken.Release();
        }
        using var left = CancellationTokenSource.CreateLinkedTokenSource(_over.Token);
        try
        {
            string yes = Convert.ToBase64String(System.Security.Cryptography.SHA1.HashData(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {yes}\r\n\r\n"));
            // (what the page says is thrown away: it only tells when it leaves)
            var gone = Task.Run(async () =>
            {
                var said = new byte[1024];
                try
                {
                    while (await stream.ReadAsync(said, left.Token) != 0) { }
                }
                catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException) { }
                left.Cancel();
            });
            while (IsOpen)
            {
                KeyValuePair<string, string>[] all = [];
                if (await me.Woken.WaitAsync(TimeSpan.FromSeconds(10), left.Token))
                    lock (_lock)
                    {
                        all = me.Waiting.ToArray();
                        me.Waiting.Clear();
                    }
                foreach (var (name, text) in all)
                    await stream.WriteAsync(Framed(0x81, Encoding.UTF8.GetBytes(name + "\n" + text)), left.Token);
                if (all.Length == 0)
                    await stream.WriteAsync(Framed(0x89, []), left.Token);   // (are you there?)
            }
        }
        finally
        {
            left.Cancel();
            lock (_lock)
                _listeners.Remove(me);
        }
    }

    // A message as a browser takes it (RFC 6455): what it is, its length, the message.
    private static byte[] Framed(byte kind, byte[] what)
    {
        byte[] head = what.Length < 126 ? [kind, (byte)what.Length]
            : what.Length < 65536 ? [kind, 126, (byte)(what.Length >> 8), (byte)what.Length]
            : [kind, 127, 0, 0, 0, 0, (byte)(what.Length >> 24), (byte)(what.Length >> 16), (byte)(what.Length >> 8), (byte)what.Length];
        return [.. head, .. what];
    }
}
