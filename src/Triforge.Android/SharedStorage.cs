using System;
using System.IO;
using System.Linq;
using Android;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.OS.Storage;
using Android.Provider;
using Environment = Android.OS.Environment;

namespace Triforge.Droid;

/// <summary>
/// The storage all the apps of the device see (its own, and a card's), where the player may keep their profiles: an app that carries files from
/// one device to the other finds them there, and they stay when Triforge is removed. Triforge works on files, by their paths: the system asks
/// the player for the access to all files (its settings; before Android 11, a question), when they choose such a folder and never before.
/// </summary>
internal static class SharedStorage
{
    private const string kProvider = "com.android.externalstorage.documents", kPrimary = "primary", kDocuments = "home";

    public static bool MayUse(Context context) => OperatingSystem.IsAndroidVersionAtLeast(30) ? Environment.IsExternalStorageManager
        : context.CheckSelfPermission(Manifest.Permission.WriteExternalStorage) == Permission.Granted;

    /// <summary>Before Android 11: what the system's question is about.</summary>
    public static readonly string[] Asked = { Manifest.Permission.WriteExternalStorage, Manifest.Permission.ReadExternalStorage };

    /// <summary>From Android 11 on: the system's settings, on Triforge's line, or on the list of the apps.</summary>
    public static Intent[] Settings(Context context) => new[]
    {
        new Intent("android.settings.MANAGE_APP_ALL_FILES_ACCESS_PERMISSION", Android.Net.Uri.Parse("package:" + context.PackageName)),
        new Intent("android.settings.MANAGE_ALL_FILES_ACCESS_PERMISSION"),
    };

    /// <summary>The path of a folder the player chose in the system's own screen; null: it is not on this device's storage (an app's, a cloud's).</summary>
    public static string PathOf(Context context, Android.Net.Uri tree)
    {
        string id = DocumentsContract.GetTreeDocumentId(tree) ?? "";
        if (id.StartsWith("raw:", StringComparison.Ordinal))   // (the downloads, by their own name)
            return id[4..];
        int colon = id.IndexOf(':');
        if (tree.Authority != kProvider || colon < 0)
            return null;
        string volume = id[..colon], rest = id[(colon + 1)..];
        string own = Environment.ExternalStorageDirectory!.AbsolutePath;
        string top = volume switch
        {
            kPrimary => own, kDocuments => Path.Combine(own, Environment.DirectoryDocuments!), _ => Card(context, volume),
        };
        return top == null ? null : rest.Length == 0 ? top : Path.Combine(top, rest);
    }

    /// <summary>The storage itself, or a folder the system made in it (Documents, Download, Pictures...).</summary>
    public static bool IsForAll(string folder)
    {
        string own = Environment.ExternalStorageDirectory!.AbsolutePath;
        return folder == own || Path.GetDirectoryName(folder) is { } above && (above == own || Path.GetDirectoryName(above) == "/storage")
            && Path.GetFileName(folder) is "Documents" or "Download" or "Pictures" or "Music" or "Movies" or "DCIM" or "Android" or "Alarms" or "Audiobooks" or "Notifications" or "Podcasts" or "Recordings" or "Ringtones";
    }

    private static string Card(Context context, string volume) => !OperatingSystem.IsAndroidVersionAtLeast(30) ? "/storage/" + volume
        : ((StorageManager)context.GetSystemService(Context.StorageService))?.StorageVolumes.FirstOrDefault(v => string.Equals(v.Uuid, volume, StringComparison.OrdinalIgnoreCase))?.Directory?.AbsolutePath;

    /// <summary>What opens the Files app on a folder of that storage; null: it is not there.</summary>
    public static Intent Shows(string folder)
    {
        string own = Environment.ExternalStorageDirectory!.AbsolutePath, id = null;
        if (folder == own || folder.StartsWith(own + "/", StringComparison.Ordinal))
            id = kPrimary + ":" + folder[own.Length..].Trim('/');
        else if (folder.StartsWith("/storage/", StringComparison.Ordinal) && folder.Split('/', 4) is { Length: > 2 } parts)
            id = parts[2] + ":" + (parts.Length > 3 ? parts[3].Trim('/') : "");
        return id == null ? null : new Intent(Intent.ActionView).SetDataAndType(DocumentsContract.BuildDocumentUri(kProvider, id), DocumentsContract.Document.MimeTypeDir)!
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask);
    }
}
