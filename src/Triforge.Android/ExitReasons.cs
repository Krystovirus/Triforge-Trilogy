using System;
using System.IO;
using System.Linq;
using System.Text;
using Android.App;
using Android.Content;
using Triforge.Launcher.Model;

namespace Triforge.Droid;

/// <summary>
/// How the app's processes ended, as the system wrote it down (Android 11 and later): a graphics driver or a library that
/// stops the game leaves no report of its own, so the launcher makes one at its next start, for the player to send.
/// </summary>
internal static class ExitReasons
{
    private const int kCrash = 4, kCrashNative = 5, kMost = 6000;

    public static void Tell(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(30))
            return;
        string mark = TriforgeApp.Folder + "exit.told";
        try
        {
            long told = File.Exists(mark) && long.TryParse(File.ReadAllText(mark), out long at) ? at : 0;
            var last = ((ActivityManager)context.GetSystemService(Context.ActivityService)!).GetHistoricalProcessExitReasons(null, 0, 5)
                .Where(r => (int)r.Reason is kCrash or kCrashNative && r.Timestamp > told).OrderByDescending(r => r.Timestamp).FirstOrDefault();
            if (last == null)
                return;
            File.WriteAllText(mark, last.Timestamp.ToString());
            var when = DateTimeOffset.FromUnixTimeMilliseconds(last.Timestamp).LocalDateTime;
            string file = ProfileStore.All.FirstOrDefault() is { } p ? Path.Combine(p.Folder, CrashReports.FileName) : null;
            if (file == null || File.Exists(file) && File.GetLastWriteTime(file) >= when.AddSeconds(-5))   // (it left one itself)
                return;
            var t = new StringBuilder();
            t.AppendLine("Triforge was stopped by the system").AppendLine();
            t.AppendLine($"Date:      {when:yyyy-MM-dd HH:mm:ss}");
            t.AppendLine($"Triforge:  {News.OwnVersion}");
            t.AppendLine($"System:    Android {Android.OS.Build.VERSION.Release}, {Android.OS.Build.Manufacturer} {Android.OS.Build.Model}");
            t.AppendLine($"Process:   {last.ProcessName}, reason {(int)last.Reason}, status {last.Status}, {last.Description}").AppendLine();
            t.AppendLine(Trace(last));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, t.ToString());
        }
        catch (Exception ex) { TriforgeApp.Note(ex); }   // (the launcher opens all the same)
    }

    // The texts in the system's own record of it (its functions' names among them), without what is not text.
    private static string Trace(ApplicationExitInfo info)
    {
        using var from = info.TraceInputStream;
        if (from == null)
            return "";
        using var all = new MemoryStream();
        from.CopyTo(all);
        var text = new StringBuilder();
        var word = new StringBuilder();
        foreach (byte b in all.ToArray().Append((byte)0))
        {
            if (b is >= 32 and < 127)
            {
                word.Append((char)b);
                continue;
            }
            if (word.Length >= 5)
                text.Append(word).Append('\n');
            word.Clear();
            if (text.Length > kMost)
                break;
        }
        return text.ToString();
    }
}
