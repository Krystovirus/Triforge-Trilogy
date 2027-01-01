using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Triforge.Launcher.Shell;

/// <summary>The self test's part on a file sent to a TV by its network (<see cref="SentFiles"/>), from this computer to itself.</summary>
internal static class SelfTestSend
{
    /// <summary>What the page would be told.</summary>
    private sealed class Page : ILauncherWindow
    {
        public readonly List<JsonObject> Told = new();

        public void Send(string json)
        {
            lock (Told)
                Told.Add(JsonNode.Parse(json)!.AsObject());
        }

        public JsonObject Last(string evt)
        {
            lock (Told)
                return Told.LastOrDefault(t => (string)t["event"] == evt);
        }

        public void Move(int dx, int dy) { }
        public void Grow(int dw, int dh) { }
        public void Minimize() { }
        public void Restore() { }
        public void ToggleMaximized() { }
        public void Close() { }
        public string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds) => null;
        public string OpenFolder(string title) => null;
        public string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds) => null;
        public void Saved(string file) { }
    }

    public static void Run(Action<string, bool> check, string folder)
    {
        SentFiles.OnlyHere = true;
        using var phone = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        (Page Page, Task<(bool Here, string[] Files)> Answer, string Address) Ask(bool several, params string[] patterns)
        {
            var page = new Page();
            var answer = Task.Run(() => SentFiles.Ask(page, "Your ROM", several, patterns, folder));
            SpinWait.SpinUntil(() => page.Last("send") != null || answer.IsCompleted, 5000);
            return (page, answer, "http://" + page.Last("send")?["data"]?["address"]);
        }
        (HttpStatusCode Status, string Text) Say(string address, string code, byte[] body = null)
        {
            using var asked = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, address);
            if (code != null)
                asked.Headers.Add("X-Code", code);
            if (body != null)
                asked.Content = new ByteArrayContent(body);
            using var got = phone.Send(asked);
            using var text = new StreamReader(got.Content.ReadAsStream());
            return (got.StatusCode, text.ReadToEnd());
        }

        var rom = new byte[1_300_000];
        new Random(7).NextBytes(rom);
        string right = SentFiles.Code, wrong = right == "0000" ? "1111" : "0000";
        var (page, answer, at) = Ask(false, "*.sfc", "*.zip");
        check("a file asked for by the network: its address and its code told", at.StartsWith("http://127.0.0.1:") && (string)page.Last("send")["data"]["code"] == right && page.Last("send")["data"]["qr"]!.AsArray().Count == 29);
        var shown = Say(at + "/", null);
        // (the logo in it is letters and digits: any four digits may be found there)
        string words = Regex.Replace(shown.Text, "data:image/png;base64,[A-Za-z0-9+/=]+", "");
        check("its page: whole, without the code", shown.Status == HttpStatusCode.OK && shown.Text.Contains("Your ROM") && !shown.Text.Contains("{{") && !Regex.IsMatch(words, @"(?<!\\u|#x|\d)" + right + @"(?!\d)"));
        check("a wrong code: refused", Say(at + "/code", wrong).Status == HttpStatusCode.Forbidden && Say(at + "/file?name=a.sfc", null, rom).Status == HttpStatusCode.Forbidden);
        check("the right one: known", Say(at + "/code", right).Status == HttpStatusCode.OK);
        bool hasLog = File.Exists(SentFiles.LogFile);
        check("the game's log: with the code only, the same as the file", Say(at + "/log", null).Status == HttpStatusCode.Forbidden && Say(at + "/code", right).Text == (hasLog ? "log" : "")
            && (hasLog ? Say(at + "/log", right) is var (status, log) && status == HttpStatusCode.OK && log == File.ReadAllText(SentFiles.LogFile) : Say(at + "/log", right).Status == HttpStatusCode.NotFound));
        check("another kind of file: refused", Say(at + "/file?name=a.exe", right, rom).Status == HttpStatusCode.UnsupportedMediaType && !answer.IsCompleted);
        check("another page: none", Say(at + "/../ui/app.js", right).Status == HttpStatusCode.NotFound);
        check("the file taken", Say(at + "/file?name=" + Uri.EscapeDataString("..\\..//Zelda é (U) [!].SFC") + "&left=0", right, rom).Status == HttpStatusCode.OK);
        var files = answer.Wait(5000) ? answer.Result.Files : null;
        check("kept in its folder only, byte for byte", files?.Length == 1 && Path.GetFileName(files[0]) == "Zelda é (U) [!].SFC" && Path.GetFullPath(files[0]).StartsWith(Path.GetFullPath(folder))
            && File.ReadAllBytes(files[0]).AsSpan().SequenceEqual(rom));
        check("its progress told, then the end", (double?)page.Last("send.progress")?["data"]?["f"] == 1 && page.Last("send.end") != null);
        bool closed = false;
        try { Say(at + "/", null); }
        catch (HttpRequestException) { closed = true; }
        check("nothing listens any more", closed);

        (_, answer, at) = Ask(true, "*.tfmod");
        Say(at + "/file?name=one.tfmod&left=1", right, rom);
        check("several files: the others waited for", !answer.Wait(300));
        Say(at + "/file?name=one.tfmod&left=0", right, rom);
        check("two files of one name, both kept", answer.Wait(5000) && answer.Result.Files?.Distinct().Count() == 2);

        (_, answer, at) = Ask(false, "*.sfc");
        for (int i = 0; i < 25; i++)
            Say(at + "/code", wrong);
        check("too many wrong codes: the right one is not read any more", Say(at + "/code", right).Status == HttpStatusCode.Forbidden);
        SentFiles.Receive("send.here");
        check("a file on the TV itself instead", answer.Wait(5000) && answer.Result.Here);
        (_, answer, _) = Ask(false, "*.sfc");
        SentFiles.Receive("send.cancel");
        check("closed without a file", answer.Wait(5000) && !answer.Result.Here && answer.Result.Files == null);
        SentFiles.OnlyHere = false;

        // The address shown when a VPN is on (GitHub #88: a Fire TV showed the VPN's, which nobody at home reaches)
        SentFiles.Network On(string name, string address, bool way = false, NetworkInterfaceType type = NetworkInterfaceType.Unknown, string about = "") => new(name, about, type, way, IPAddress.Parse(address));
        string Shown(string wayOut, params SentFiles.Network[] on) => SentFiles.Choose(wayOut == null ? null : IPAddress.Parse(wayOut), on)?.ToString();
        check("the address: a TV with a VPN, the Wi-Fi's", Shown("10.3.0.2", On("tun0", "10.3.0.2"), On("wlan0", "10.0.0.179")) == "10.0.0.179");
        check("the address: a computer with a VPN, the home's before a virtual machine's", Shown("10.8.0.5",
            On("vEthernet (WSL)", "172.28.0.1", false, NetworkInterfaceType.Ethernet), On("Office", "10.8.0.5", true, NetworkInterfaceType.Ethernet, "WireGuard Tunnel"),
            On("Wi-Fi", "192.168.1.20", true, NetworkInterfaceType.Wireless80211)) == "192.168.1.20");
        check("the address: no VPN, the way out's", Shown("10.0.0.179", On("wlan0", "10.0.0.179"), On("eth0", "192.168.1.20")) == "10.0.0.179");
        check("the address: the networks not told, the way out's", Shown("192.168.1.20") == "192.168.1.20");
        check("the address: a VPN alone, still its own", Shown("10.3.0.2", On("tun0", "10.3.0.2")) == "10.3.0.2");
        check("the address: no network, none", Shown(null) == null);
    }
}
