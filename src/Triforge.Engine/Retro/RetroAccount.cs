using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace Triforge.Retro;

/// <summary>
/// The player's RetroAchievements account on this computer: the name and the key the site gave when they logged in (never the password,
/// which is sent once and kept nowhere). In a file of the launcher's folder, apart from the profiles: no copy, no file sent and no bug
/// report ever holds it. Written by the launcher, read by the game (which is only told the folder). The launcher compiles this file too.
/// </summary>
public sealed class RetroAccount
{
    public string User { get; set; }
    /// <summary>The name as the site shows it.</summary>
    public string Name { get; set; }
    public string Token { get; set; }
    public int Points { get; set; }
    public string Picture { get; set; }

    private static string PathOf(string folder) => Path.Combine(folder, "account.json");

    /// <summary>The account in that folder; null: none.</summary>
    public static RetroAccount Read(string folder) => Last(folder) is { Token.Length: > 0 } a ? a : null;

    /// <summary>The same, its key no longer good or not (<see cref="Expired"/>): the name to log in again with.</summary>
    public static RetroAccount Last(string folder)
    {
        try
        {
            string path = PathOf(folder);
            var a = File.Exists(path) ? JsonSerializer.Deserialize<RetroAccount>(File.ReadAllText(path)) : null;
            return string.IsNullOrEmpty(a?.User) ? null : a;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The site takes its key no more: the player logs in again.</summary>
    public void Expired(string folder)
    {
        Token = null;
        Save(folder);
    }

    public void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        string path = PathOf(folder), made = path + ".new";
        File.WriteAllText(made, JsonSerializer.Serialize(this));
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(made, UnixFileMode.UserRead | UnixFileMode.UserWrite);   // (nobody else's on a shared computer)
        File.Move(made, path, true);
    }

    public static void Forget(string folder)
    {
        try { File.Delete(PathOf(folder)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

/// <summary>
/// What the account has earned in a game, as the game last knew it: written by the game beside the account, read by the launcher, which
/// shows it at once, without the site.
/// </summary>
public static class RetroEarned
{
    private static string PathOf(string folder, string user, string print) =>
        Path.Combine(folder, "games", $"{print}-{string.Concat(user.Where(char.IsAsciiLetterOrDigit)).ToLowerInvariant()}-earned.json");

    /// <summary>Each achievement earned and when (null: the site did not say); and when this was written. Null: never.</summary>
    public static (Dictionary<uint, DateTime?> Earned, DateTime At)? Read(string folder, string user, string print)
    {
        try
        {
            string path = PathOf(folder, user, print);
            return File.Exists(path) ? (JsonSerializer.Deserialize<Dictionary<uint, DateTime?>>(File.ReadAllText(path)) ?? new(), File.GetLastWriteTimeUtc(path)) : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    public static void Write(string folder, string user, string print, Dictionary<uint, DateTime?> earned)
    {
        string path = PathOf(folder, user, print), made = path + "." + Environment.ProcessId;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(made, JsonSerializer.Serialize(earned));
            File.Move(made, path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // (shown a little later, from the site)
    }
}

/// <summary>What the launcher and the game share to talk to RetroAchievements: its address, who asks, the game's print, its pictures.</summary>
public static class RetroSite
{
    public const string Address = "https://retroachievements.org";
    /// <summary>The rcheevos in triforge_retro (tools/retro/natives.py): said with each request, as they ask.</summary>
    public const string Library = "12.5";

    /// <summary>The tests' own server (--TF_RETRO_HOST=http://127.0.0.1:PORT), or null.</summary>
    public static string TestHost { get; set; }

    public static string Host => TestHost ?? Address;

    /// <summary>
    /// Who asks, the same on every request of the launcher and of the game (the site groups them by it): the name, the version, the system.
    /// Nothing about the player.
    /// </summary>
    public static string Agent { get; } = $"Triforge/{Version()} ({OnSystem()}) rcheevos/{Library}";

    private static string Version()
    {
        var v = typeof(RetroSite).Assembly.GetName().Version ?? new Version(1, 0);
        return $"{v.Major}.{Math.Max(0, v.Minor)}.{Math.Max(0, v.Build)}";
    }

    private static string OnSystem()
    {
        var v = Environment.OSVersion.Version;
        return OperatingSystem.IsWindows() ? "Windows " + (v.Build >= 22000 ? 11 : v.Major)
            : OperatingSystem.IsAndroid() ? "Android " + v.Major
            : OperatingSystem.IsMacOS() ? $"macOS {v.Major}.{v.Minor}" : "Linux";
    }

    /// <summary>Not an achievement but a word of the site among them (a program it does not know yet): never counted, never listed.</summary>
    public static bool IsNotice(uint id) => id >= 101000000;

    public static HttpClient Client(int seconds)
    {
        var http = new HttpClient(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(10), MaxAutomaticRedirections = 3 }) { Timeout = TimeSpan.FromSeconds(seconds) };
        http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", Agent);
        return http;
    }

    /// <summary>The print RetroAchievements knows a Super Nintendo game by: its ROM's MD5, the 512 bytes some copiers put first left out.</summary>
    public static string PrintOf(byte[] rom)
    {
        var game = rom.AsSpan(rom.Length % 0x2000 == 512 ? 512 : 0);
        return Convert.ToHexStringLower(MD5.HashData(game));
    }

    /// <summary>Whether a picture of the site may be fetched there: its own addresses only.</summary>
    public static bool IsPicture(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps && (uri.Host == "retroachievements.org" || uri.Host.EndsWith(".retroachievements.org", StringComparison.Ordinal))
            || TestHost != null && url.StartsWith(TestHost + "/", StringComparison.Ordinal));

    /// <summary>Where a picture of the site is kept on this computer ("Badge/12345.png" of any of its addresses); null: not one of its pictures.</summary>
    public static string PictureFile(string folder, string url)
    {
        if (!IsPicture(url))
            return null;
        string[] parts = new Uri(url).AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string name = parts.Length < 2 ? null : parts[^2] + "-" + parts[^1];
        return name != null && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.') ? Path.Combine(folder, "pictures", name) : null;
    }
}
