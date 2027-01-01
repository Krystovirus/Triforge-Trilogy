using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Retro;

/// <summary>
/// RetroAchievements while the game is played (docs/dev/retroachievements.md): the profile chose them in the launcher, in the place of
/// Triforge's own. The site's own set for the player's own ROM, judged by the site's own library on the game's memory, which is the console's
/// byte for byte. It reads that memory after each frame and never writes it. In casual mode, the only one the site opens to a game's port.
/// </summary>
public static class RetroPlay
{
    /// <summary>How it goes: each one has its sentence in the pause menu's Achievements.</summary>
    public enum Stage { Off, Connecting, Playing, NoGame, LogIn, NoConnection, Mods, Edited, Broken }

    /// <summary>What a card on the screen tells.</summary>
    public enum News { Started, Waits, Unlocked, Completed, Lost, Back, Refused }
    public sealed record Card(News What, RetroAchievement Achievement, RetroGame Game, string Text);

    /// <summary>The profile's achievements are RetroAchievements (--retro FOLDER, the launcher's folder of the account): Triforge's own rest.</summary>
    public static bool Chosen { get; private set; }

    public static Stage Now { get; private set; }
    /// <summary>Not counted for now: another's game, a replay, the debug mode.</summary>
    public static bool Paused { get; private set; }
    public static RetroGame Game { get; private set; }
    public static string Player => s_account?.Name ?? s_account?.User;

    /// <summary>The set as the player has it, the ones under way first; made again when it changed.</summary>
    public static IReadOnlyList<RetroAchievement> All
    {
        get
        {
            lock (s_lock)
            {
                if (s_client != null && (s_listOld || Environment.TickCount64 - s_listAt > 1000))
                    (s_list, s_listOld, s_listAt) = (Listed(), false, Environment.TickCount64);
                return s_list;
            }
        }
    }

    /// <summary>The ones being tried now (their small pictures on the screen), and the one whose count just went up.</summary>
    public static IReadOnlyList<RetroAchievement> Challenges { get; private set; } = Array.Empty<RetroAchievement>();
    public static RetroAchievement Counting { get; private set; }

    /// <summary>What there is to tell, in order: taken by the screen.</summary>
    public static readonly ConcurrentQueue<Card> Cards = new();

    private static readonly object s_lock = new();
    private static RetroClient s_client;
    private static RetroAccount s_account;
    private static string s_folder, s_print;
    private static bool s_edited, s_withMods, s_started, s_listOld;
    private static IReadOnlyList<RetroAchievement> s_list = Array.Empty<RetroAchievement>();
    private static long s_listAt, s_again;
    private static int s_tries;
    private static bool s_moved;       // the game is at another moment than the last frame judged
    private static byte[] s_loaded;    // how far they were then, when the state loaded says it
    private static string s_saving;    // the state being saved, its file still open

    // ------------------------------------------------------------------ the launch's arguments

    /// <summary>One of the launcher's arguments: --retro FOLDER, --retro-print MD5, --retro-with mods, --retro-not edited. False: not one of these.</summary>
    public static bool Argument(string name, string value)
    {
        switch (name)
        {
            case "--retro": (Chosen, s_folder) = (true, Path.GetFullPath(value)); return true;
            case "--retro-print": s_print = value; return true;
            case "--retro-with": s_withMods = value == "mods"; return true;
            case "--retro-not": s_edited = value == "edited"; return true;
            default: return false;
        }
    }

    /// <summary>Once the mods are loaded, before the game's first frame.</summary>
    public static void Start(bool anyMod)
    {
        if (!Chosen || s_started)
            return;
        s_started = true;
        if (LaunchArgs.Get("TF_RETRO_HOST") is { } host && host.StartsWith("http://127.0.0.1:", StringComparison.Ordinal))
            RetroSite.TestHost = host.TrimEnd('/');
        s_account = RetroAccount.Read(s_folder);
        string trouble = null;
        Stage stage = s_account == null ? Stage.LogIn : s_edited || string.IsNullOrEmpty(s_print) ? Stage.Edited : anyMod && !s_withMods ? Stage.Mods
            : (trouble = RetroNative.Trouble()) != null ? Stage.Broken : Stage.Connecting;
        GameLog.Log($"retro: {stage}{(trouble == null ? "" : ", " + trouble)} ({RetroSite.Agent})");
        if (stage == Stage.Connecting)
            try
            {
                s_client = new RetroClient(Byte, Heard);
                Connect();
                return;
            }
            catch (InvalidOperationException ex) { stage = Stage.Broken; GameLog.LogError("retro: " + ex.Message); }
        Waits(stage);
    }

    private static List<RetroAchievement> Listed() => s_client.List().Where(a => !RetroSite.IsNotice(a.Id)).ToList();

    private static void Waits(Stage stage)
    {
        Now = stage;
        Cards.Enqueue(new Card(News.Waits, null, null, null));
    }

    // ------------------------------------------------------------------ the site

    private static void Connect()
    {
        Now = Stage.Connecting;
        s_client.Login(s_account.User, s_account.Token, (result, error) =>
        {
            if (result == 0)
                s_client.Load(s_print, Loaded);
            else
                Failed(result, error);
        });
    }

    private static void Loaded(int result, string error)
    {
        if (result != 0)
        {
            Failed(result, error);
            return;
        }
        (Now, s_tries, s_listOld) = (Stage.Playing, 0, true);
        Game = s_client.Game();
        if (Game == null || Game.Total == 0)
        {
            Waits(Stage.NoGame);
            return;
        }
        GameLog.Log($"retro: {Game.Title}, {Game.Unlocked} of {Game.Total}");
        KeepEarned();
        Cards.Enqueue(new Card(News.Started, null, Game, null));
    }

    private static void Failed(int result, string error)
    {
        const int kNoGame = -29, kAborted = -31, kDenied = -33, kWrong = -34, kExpired = -35;
        GameLog.Log($"retro: {result}, {error}");
        if (result == kAborted)
            return;
        if (result is kNoGame)
            Waits(Stage.NoGame);
        else if (result is kDenied or kWrong or kExpired)
            Waits(Stage.LogIn);
        else
        {
            // no connection, the site busy: asked again by itself, less and less often; said once
            if (s_tries++ == 0)
                Waits(Stage.NoConnection);
            Now = Stage.NoConnection;
            s_again = Environment.TickCount64 + Math.Min(300, 15 * s_tries) * 1000L;
        }
    }

    // For the launcher, which shows it as soon as the game is over.
    private static void KeepEarned() =>
        RetroEarned.Write(s_folder, s_account.User, s_print, Listed().Where(a => a.Unlocked).ToDictionary(a => a.Id, a => a.At));

    // What the library tells as a frame is judged, or as an answer comes.
    private static void Heard(RetroClient.Told t)
    {
        s_listOld = true;
        switch (t.Type)
        {
            case RetroClient.Triggered when RetroSite.IsNotice(t.Achievement.Id):   // (its own words, as they are)
                Cards.Enqueue(new Card(News.Refused, null, null, t.Achievement.Description));
                break;
            case RetroClient.Triggered:
                GameLog.Log($"retro: {t.Achievement.Id} unlocked");
                Cards.Enqueue(new Card(News.Unlocked, t.Achievement, null, null));
                KeepEarned();
                break;
            case RetroClient.ChallengeShow:
                Challenges = Challenges.Where(a => a.Id != t.Achievement.Id).Append(t.Achievement).ToArray();
                break;
            case RetroClient.ChallengeHide:
                Challenges = Challenges.Where(a => a.Id != t.Achievement.Id).ToArray();
                break;
            case RetroClient.ProgressShow or RetroClient.ProgressUpdate:
                Counting = t.Achievement;
                break;
            case RetroClient.ProgressHide:
                Counting = null;
                break;
            case RetroClient.Completed or RetroClient.SetCompleted:
                GameLog.Log("retro: all of them earned");
                Cards.Enqueue(new Card(News.Completed, null, s_client.Game(), t.Text));
                break;
            case RetroClient.ServerError:
                GameLog.Log($"retro: {t.Api}: {t.Result}, {t.Text}");
                Cards.Enqueue(new Card(News.Refused, null, null, t.Text));
                break;
            case RetroClient.Disconnected:
                Cards.Enqueue(new Card(News.Lost, null, null, null));
                break;
            case RetroClient.Reconnected:
                Cards.Enqueue(new Card(News.Back, null, null, null));
                break;
        }
    }

    // ------------------------------------------------------------------ the console's memory, as the site counts it

    private const uint kSaveMemory = 0x20000;

    // The Super Nintendo's work memory, then the cartridge's saved one.
    private static int Byte(uint at)
    {
        var ram = Ram.g_ram;
        if (at < kSaveMemory)
            return at < ram.Length ? ram[at] : -1;
        var sram = ZeldaRtl.Env.sram;
        return at - kSaveMemory < sram.Length ? sram[at - kSaveMemory] : -1;
    }

    // ------------------------------------------------------------------ each frame

    /// <summary>After each game frame.</summary>
    public static void AfterFrame()
    {
        if (s_client == null)
            return;
        lock (s_lock)
        {
            s_client.Pump();
            StateWritten();
            Again();
            if (Now != Stage.Playing)
                return;
            // a replay, another player's game, a speed test, the debug mode: nothing counts, and each one under way begins again after it
            Paused = ZeldaRtl.ForeignGame || ZeldaRtl.IsReplaying || DebugMode.IsOn;
            if (Paused)
            {
                (s_moved, s_loaded) = (true, null);
                s_client.Idle();
                return;
            }
            if (s_moved)
            {
                s_client.PutBack(s_loaded);
                (s_moved, s_loaded) = (false, null);
            }
            s_client.Frame();
        }
    }

    /// <summary>While the game is paused, as often as it likes: the answers taken, the site told the player is still there.</summary>
    public static void WhilePaused()
    {
        if (s_client == null)
            return;
        lock (s_lock)
        {
            s_client.Pump();
            StateWritten();
            Again();
            if (Now == Stage.Playing)
                s_client.Idle();
        }
    }

    private static void Again()
    {
        if (Now == Stage.NoConnection && Environment.TickCount64 >= s_again)
            Connect();
    }

    // ------------------------------------------------------------------ the game's own jumps

    /// <summary>Back to the title screen, as with the console's Reset.</summary>
    public static void Reset()
    {
        if (s_client == null)
            return;
        lock (s_lock)
        {
            (s_moved, s_loaded) = (false, null);
            if (Now == Stage.Playing)
                s_client.Reset();
        }
    }

    private static string BesideState(string state) => Path.ChangeExtension(state, ".retro");

    /// <summary>A state saved in a file: how far the achievements are goes beside it, once it is closed (the next frame: nothing was judged since).</summary>
    public static void StateSaved(string file)
    {
        if (s_client != null && Now == Stage.Playing && !ZeldaRtl.ForeignGame)
            s_saving = file;
    }

    // (After the print of the very state it goes with: one saved again without it would take the old one.)
    private static void StateWritten()
    {
        if (s_saving is not { } file)
            return;
        s_saving = null;
        try
        {
            if (s_client.Progress() is { } kept)
                File.WriteAllBytes(BesideState(file), MD5.HashData(File.ReadAllBytes(file)).Concat(kept).ToArray());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.Log("retro: " + ex.Message); }
    }

    /// <summary>The game is at another moment: a state loaded from a file, or one kept in memory (null).</summary>
    public static void StateLoaded(string file)
    {
        if (s_client == null || ZeldaRtl.ForeignGame)
            return;
        lock (s_lock)
        {
            (s_moved, s_loaded) = (true, null);
            try
            {
                if (file != null && File.Exists(BesideState(file)))
                {
                    byte[] all = File.ReadAllBytes(BesideState(file));
                    if (all.Length > 16 && MD5.HashData(File.ReadAllBytes(file)).AsSpan().SequenceEqual(all.AsSpan(0, 16)))
                        s_loaded = all[16..];
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.Log("retro: " + ex.Message); }
        }
    }

    /// <summary>The game closes: an achievement just unlocked is given a moment to reach the site.</summary>
    public static void Stop()
    {
        if (s_client == null)
            return;
        lock (s_lock)
        {
            for (int i = 0; i < 150 && s_client.Asking > 0; i++)
            {
                Thread.Sleep(20);
                s_client.Pump();
            }
            s_client.Dispose();
            (s_client, Now) = (null, Stage.Off);
        }
    }

    // ------------------------------------------------------------------ the pictures

    private static readonly ConcurrentDictionary<string, bool> s_fetching = new();
    private static readonly Lazy<System.Net.Http.HttpClient> s_pictures = new(() => RetroSite.Client(20));

    /// <summary>The file of one of the site's pictures, fetched the first time; null until it is there.</summary>
    public static string PictureOf(string url)
    {
        if (s_folder == null || url == null || RetroSite.PictureFile(s_folder, url) is not { } file)
            return null;
        if (s_fetching.TryGetValue(file, out bool there))
            return there ? file : null;
        if (File.Exists(file))
        {
            s_fetching[file] = true;
            return file;
        }
        if (s_fetching.TryAdd(file, false))
            Task.Run(async () =>
            {
                try
                {
                    byte[] picture = await s_pictures.Value.GetByteArrayAsync(url).ConfigureAwait(false);
                    if (picture.Length > 1 << 20 || !picture.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47 }))
                        throw new InvalidDataException("not a PNG");   // (what the site gives)
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    string made = file + "." + Environment.ProcessId;
                    await File.WriteAllBytesAsync(made, picture).ConfigureAwait(false);
                    File.Move(made, file, true);
                    s_fetching[file] = true;
                    return;
                }
                catch (Exception ex) { GameLog.Log($"retro: a picture: {ex.Message}"); }   // (drawn without it)
                await Task.Delay(20000).ConfigureAwait(false);
                s_fetching.TryRemove(file, out _);   // (asked for again, if it is still to be shown)
            });
        return null;
    }
}
