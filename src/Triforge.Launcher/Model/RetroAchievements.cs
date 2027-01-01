using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Triforge.Retro;

namespace Triforge.Launcher.Model;

/// <summary>
/// RetroAchievements (retroachievements.org) in the place of Triforge's own achievements, for the profiles that choose them
/// (docs/dev/retroachievements.md). The account is the launcher's, one for every profile: LauncherData\retro\, never in a profile (a copy, a
/// file sent or a cloud drive would carry its key). The launcher logs in and shows the set; the game alone earns.
/// </summary>
public static class RetroAchievements
{
    public const string Chosen = "retro";

    /// <summary>The profile has them: it chose them, and plays A Link to the Past (the two NES games have Triforge's own).</summary>
    public static bool Has(Profile p) => p.Achievements == Chosen && GameData.Of(p)?.IsNes != true;

    public sealed class Item
    {
        public uint Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Points { get; set; }
        public string Badge { get; set; }
        public string Locked { get; set; }
        /// <summary>How many of the players earned it, in a hundred.</summary>
        public double Rarity { get; set; }
    }

    /// <summary>A game's set as the site gave it last. Game 0: it knows no achievements for this ROM.</summary>
    public sealed class Set
    {
        public uint Game { get; set; }
        public string Title { get; set; }
        public string Picture { get; set; }
        public DateTime Read { get; set; }
        public List<Item> Items { get; set; } = new();
        /// <summary>The ones earned, and by whom.</summary>
        public string User { get; set; }
        public List<uint> Done { get; set; } = new();
    }

    public static string Folder => Path.Combine(ProfileStore.LauncherFolder, "retro");

    /// <summary>The account logged in, or null.</summary>
    public static RetroAccount Account => RetroAccount.Read(Folder);

    private static readonly Lazy<HttpClient> s_http = new(() => RetroSite.Client(20));
    private static readonly object s_lock = new();

    static RetroAchievements()
    {
        if (LaunchArgs.Get("TF_RETRO_HOST") is { } host && host.StartsWith("http://127.0.0.1:", StringComparison.Ordinal))
            RetroSite.TestHost = host.TrimEnd('/');   // (the tests' own site: tools/retro/site.py)
    }

    // ------------------------------------------------------------------ the game a profile plays

    private static readonly ConcurrentDictionary<string, (long, DateTime, string)> s_prints = new();

    /// <summary>The print the site knows a profile's game by; null: none, or the player's own work (the GD Editor's), which it cannot know.</summary>
    public static string PrintOf(Profile p)
    {
        if (GameData.Of(p) is not { Edited: false } e || new FileInfo(e.RomPath) is not { Exists: true } rom)
            return null;
        if (s_prints.TryGetValue(rom.FullName, out var known) && known.Item1 == rom.Length && known.Item2 == rom.LastWriteTimeUtc)
            return known.Item3;
        try
        {
            string print = RetroSite.PrintOf(File.ReadAllBytes(rom.FullName));
            s_prints[rom.FullName] = (rom.Length, rom.LastWriteTimeUtc, print);
            return print;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The game told of it, among its arguments: the account's folder (never its key), the print, what keeps them from counting.</summary>
    internal static void TellGame(List<string> args, Profile p)
    {
        if (!Has(p))
            return;
        args.AddRange(new[] { "--retro", Folder });
        if (PrintOf(p) is { } print)
            args.AddRange(new[] { "--retro-print", print });
        else
            args.AddRange(new[] { "--retro-not", "edited" });
        if (p.RetroWithMods == true)
            args.AddRange(new[] { "--retro-with", "mods" });
        if (RetroSite.TestHost != null)
            args.Add("--TF_RETRO_HOST=" + RetroSite.TestHost);
    }

    // ------------------------------------------------------------------ what is kept of the site's answers

    private static string SetPath(string print) => Path.Combine(Folder, "games", print + ".json");

    public static Set Kept(string print)
    {
        try { return print != null && File.Exists(SetPath(print)) ? JsonSerializer.Deserialize<Set>(File.ReadAllText(SetPath(print)), Profile.Json) : null; }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    private static void Keep(string print, Set set)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SetPath(print)));
        File.WriteAllText(SetPath(print) + ".new", JsonSerializer.Serialize(set, Profile.Json));
        File.Move(SetPath(print) + ".new", SetPath(print), true);
    }

    /// <summary>What the account earned of a set, and when: the game's own note of it, or the site's answer when it came after.</summary>
    public static Dictionary<uint, DateTime?> Earned(string print, Set set)
    {
        var none = new Dictionary<uint, DateTime?>();
        if (Account is not { } a || set == null)
            return none;
        var game = RetroEarned.Read(Folder, a.User, print);
        if (set.User != a.User || game is { } g && g.At >= set.Read)
            return game?.Earned ?? none;
        return set.Done.ToDictionary(id => id, id => game?.Earned.GetValueOrDefault(id));
    }

    /// <summary>
    /// How it goes for a profile: "norom" (it has no game yet), "edited" (a game of the player's own), "login", "none" (the site has no
    /// achievements for this version), "unread" (not asked for yet), "ok".
    /// </summary>
    public static string StateOf(Profile p, Set set) => GameData.Of(p) is not { } e ? "norom" : e.Edited || PrintOf(p) == null ? "edited"
        : set is { Game: 0 } ? "none" : Account == null ? "login" : set == null || set.Items.Count == 0 ? "unread" : "ok";

    // ------------------------------------------------------------------ the site

    private static JsonElement Ask(params (string Key, string Value)[] what)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RetroSite.Host + "/dorequest.php")
        {
            Content = new FormUrlEncodedContent(what.Select(w => new KeyValuePair<string, string>(w.Key, w.Value))),
        };
        int status = 0;
        try
        {
            using var answer = s_http.Value.Send(request, HttpCompletionOption.ResponseHeadersRead);
            status = (int)answer.StatusCode;
            if (answer.Content.Headers.ContentLength > Net.MaxText)
                throw new InvalidDataException("RetroAchievements answered something Triforge does not understand.");
            using var body = answer.Content.ReadAsStream();
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(status >= 500 || status == 429 ? "RetroAchievements is busy. Try again in a moment." : "RetroAchievements answered something Triforge does not understand.");
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
        {
            throw new InvalidOperationException("RetroAchievements cannot be reached. Look at your Internet connection, then try again.");
        }
    }

    private static string Text(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static double Number(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
    private static bool Went(JsonElement e) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty("Success", out var v) && v.ValueKind == JsonValueKind.True;

    // An account as the site answers it; null: it refused.
    private static RetroAccount Logged(JsonElement e) => !Went(e) || Text(e, "Token") is not { Length: > 0 } token ? null : new RetroAccount
    {
        User = Text(e, "User"), Name = Text(e, "DisplayName") ?? Text(e, "User"), Token = token,
        // (what casual mode earns, then what the site's stricter mode did, elsewhere)
        Points = (int)(Number(e, "SoftcoreScore") + Number(e, "Score")), Picture = Text(e, "AvatarUrl"),
    };

    /// <summary>Logs in: the password goes to the site, once, and is kept nowhere. Throws, with what to tell the player.</summary>
    public static void LogIn(string user, string password)
    {
        user = user?.Trim();
        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException("Write your RetroAchievements name and your password.");
        var answer = Ask(("r", "login2"), ("u", user), ("p", password));
        var account = Logged(answer);
        if (account == null)
            throw new InvalidOperationException(Text(answer, "Code") is "invalid_credentials" ? "This name and this password do not go together." : Text(answer, "Error") ?? "RetroAchievements refused this account.");
        account.Save(Folder);
    }

    public static void LogOut() => RetroAccount.Forget(Folder);

    /// <summary>
    /// The set of a profile's game and what the account earned of it, read from the site when what is kept is older than a minute
    /// (<paramref name="now"/>: whatever its age). Throws, with what to tell the player; what was kept stays.
    /// </summary>
    public static void Refresh(Profile p, bool now)
    {
        if (PrintOf(p) is not { } print)
            return;
        lock (s_lock)
        {
            var kept = Kept(print);
            var account = Account;
            if (!now && kept != null && (account == null || kept.User == account.User) && DateTime.UtcNow - kept.Read < TimeSpan.FromMinutes(1))
                return;
            uint game = kept?.Game ?? 0;
            if (game == 0)   // (asked without an account: the player knows before making one)
            {
                var found = Ask(("r", "gameid"), ("m", print));
                game = (uint)Number(found, "GameID");
                if (game == 0 && !Went(found))
                    throw new InvalidOperationException(Text(found, "Error") ?? "RetroAchievements answered something Triforge does not understand.");
                if (game == 0 || account == null)
                {
                    Keep(print, new Set { Game = game, Read = DateTime.UtcNow });
                    return;
                }
            }
            if (account == null)
                return;
            var again = Ask(("r", "login2"), ("u", account.User), ("t", account.Token));
            if (Logged(again) is not { } known)
            {
                if (Text(again, "Code") is "expired_token" or "invalid_credentials" or "access_denied")
                {
                    account.Expired(Folder);
                    return;
                }
                throw new InvalidOperationException(Text(again, "Error") ?? "RetroAchievements answered something Triforge does not understand.");
            }
            known.Save(Folder);
            var sets = Ask(("r", "achievementsets"), ("u", known.User), ("t", known.Token), ("m", print));
            var done = Ask(("r", "unlocks"), ("u", known.User), ("t", known.Token), ("g", game.ToString()), ("h", "0"));
            if (!Went(sets) || !Went(done))
                throw new InvalidOperationException(Text(sets, "Error") ?? Text(done, "Error") ?? "RetroAchievements answered something Triforge does not understand.");
            var set = new Set { Game = game, Title = Text(sets, "Title"), Picture = Text(sets, "ImageIconUrl"), Read = DateTime.UtcNow, User = known.User };
            foreach (var one in Many(sets, "Sets"))
                foreach (var a in Many(one, "Achievements"))
                    if (Number(a, "Flags") == 3 && !RetroSite.IsNotice((uint)Number(a, "ID")))   // (3: the set itself, not what its authors are trying)
                        set.Items.Add(new Item
                        {
                            Id = (uint)Number(a, "ID"), Name = Text(a, "Title") ?? "", Description = Text(a, "Description") ?? "", Points = (int)Number(a, "Points"),
                            Badge = Text(a, "BadgeURL"), Locked = Text(a, "BadgeLockedURL"), Rarity = Number(a, "Rarity"),
                        });
            set.Done.AddRange(Many(done, "UserUnlocks").Where(u => u.ValueKind == JsonValueKind.Number).Select(u => u.GetUInt32()).Where(id => set.Items.Any(i => i.Id == id)));
            Keep(print, set);
        }
    }

    private static IEnumerable<JsonElement> Many(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray() : [];

    // ------------------------------------------------------------------ its pictures

    /// <summary>The site's pictures (their addresses, as it gave them), for the page: each one kept on this computer once read; null: not to be had.</summary>
    public static string[] Pictures(string[] urls)
    {
        var got = new string[urls.Length];
        Parallel.For(0, urls.Length, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => got[i] = PictureOf(urls[i]));
        return got;
    }

    private static string PictureOf(string url)
    {
        if (url == null || RetroSite.PictureFile(Folder, url) is not { } file)
            return null;
        try
        {
            if (File.Exists(file))
                return Net.PictureData(File.ReadAllBytes(file));
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var answer = s_http.Value.Send(new HttpRequestMessage(HttpMethod.Get, url), HttpCompletionOption.ResponseHeadersRead, stop.Token);
            if (!answer.IsSuccessStatusCode || answer.Content.Headers.ContentLength > Net.MaxPicture)
                return null;
            using var body = answer.Content.ReadAsStream(stop.Token);
            using var all = new MemoryStream();
            body.CopyTo(all);
            if (all.Length > Net.MaxPicture || Net.PictureData(all.ToArray()) is not { } picture)
                return null;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string made = file + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(made, all.ToArray());
            File.Move(made, file, true);
            return picture;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The account's own picture, once read; null: none yet (asked for behind).</summary>
    public static string Portrait(RetroAccount a) => a.Picture != null && RetroSite.PictureFile(Folder, a.Picture) is { } file && File.Exists(file) ? PictureOf(a.Picture) : null;
}
