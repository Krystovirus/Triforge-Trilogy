using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Triforge.Launcher.Shell;

/// <summary>
/// What the launcher asks of a Linux desktop before its window exists. The window has no frame of the system: the page
/// moves it, which Wayland lets no program do; through X11 (XWayland, there on every such desktop) it does. And WebKit
/// draws the page without the graphics card's shared buffers, which show an empty window with some drivers (NVIDIA's).
/// The AppImage brings its own GTK and WebKit, in the folder gtk beside the launcher (tools/release/appimage.sh): they are
/// loaded from there before anything asks the system for one of them, and find their own files from the launcher's folder.
/// </summary>
internal static class LinuxDesktop
{
    [DllImport("libglib-2.0.so.0")] private static extern void g_set_prgname([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport("libgdk-3.so.0")] private static extern void gdk_set_allowed_backends([MarshalAs(UnmanagedType.LPUTF8Str)] string backends);
    [DllImport("libc")] private static extern int setenv(string name, string value, int overwrite);   // (WebKit's own setting: it takes no other)
    [DllImport("libc")] private static extern int unsetenv(string name);

    public static void Prepare()
    {
        if (!OperatingSystem.IsLinux())
            return;
        try
        {
            OwnLibraries(Path.Combine(AppContext.BaseDirectory, "gtk"));
            gdk_set_allowed_backends("x11,wayland");
            setenv("WEBKIT_DISABLE_DMABUF_RENDERER", "1", 0);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }

    [DllImport("libSDL2-2.0.so.0")] private static extern int SDL_ShowSimpleMessageBox(uint flags, [MarshalAs(UnmanagedType.LPUTF8Str)] string title, [MarshalAs(UnmanagedType.LPUTF8Str)] string message, IntPtr window);

    /// <summary>The launcher could not open: said in the terminal, and in a small window of SDL (the game's own library, which needs nothing
    /// else), with what to do when the system has not the libraries the launcher's window is made with.</summary>
    public static void TellWhy(Exception ex, string log)
    {
        if (!OperatingSystem.IsLinux())
            return;
        string all = ex.ToString();
        string text = all.Contains(nameof(DllNotFoundException)) && Lacking(all) is { } lacking
            ? "Triforge's launcher needs a library this system does not have: " + lacking + ".\n\n"
                + "The easiest way is Triforge's Flatpak or its AppImage, which bring everything it needs"
                + ".\nTo keep this package, install WebKitGTK 4.1 and libnotify with your system's package manager."
            : "Triforge's launcher could not open: " + ex.GetBaseException().Message.Split('\n')[0] + "\n\nThe details are in " + log;
        Console.Error.WriteLine(text);
        try
        {
            NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, "..", "libSDL2-2.0.so.0"));   // (then found by its name)
            if (SDL_ShowSimpleMessageBox(0x10, "Triforge", text, IntPtr.Zero) != 0)   // (it needs a font of X11's own, or zenity)
                Process.Start("kdialog", ["--title", "Triforge", "--error", text]);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or Win32Exception) { }
    }

    [DllImport("libgtk-3.so.0")] private static extern IntPtr gtk_window_list_toplevels();
    [DllImport("libgtk-3.so.0")] private static extern int gtk_window_is_active(IntPtr window);
    [DllImport("libgtk-3.so.0")] private static extern IntPtr gtk_window_get_title(IntPtr window);
    [DllImport("libgtk-3.so.0")] private static extern void gtk_window_present(IntPtr window);
    [DllImport("libglib-2.0.so.0")] private static extern IntPtr g_list_nth_data(IntPtr list, uint n);
    [DllImport("libglib-2.0.so.0")] private static extern void g_list_free(IntPtr list);

    /// <summary>The window of that title is asked for again by the player, as the desktop sees it. Called on the window's thread. Only brought
    /// back from where it was hidden, WebKit's page stays as it was: no click, no new picture ("Playing…" for ever, after the game).</summary>
    public static void Present(string title)
    {
        IntPtr windows = gtk_window_list_toplevels();
        for (uint n = 0; g_list_nth_data(windows, n) is var w && w != IntPtr.Zero; n++)
            if (Marshal.PtrToStringUTF8(gtk_window_get_title(w)) == title)
                gtk_window_present(w);
        g_list_free(windows);
    }

    /// <summary>The window of that title is the one the keys go to. Called on the window's thread.</summary>
    public static bool IsInFront(string title)
    {
        IntPtr windows = gtk_window_list_toplevels();
        bool isInFront = false;
        for (uint n = 0; g_list_nth_data(windows, n) is var w && w != IntPtr.Zero; n++)
            isInFront |= gtk_window_is_active(w) != 0 && Marshal.PtrToStringUTF8(gtk_window_get_title(w)) == title;
        g_list_free(windows);
        return isInFront;
    }

    // the library the system did not find, from the message of its loader ("libx.so.1: cannot open shared object file")
    private static string Lacking(string message)
    {
        foreach (string line in message.Split('\n'))
        {
            int at = line.IndexOf(": cannot open shared object file", StringComparison.Ordinal);
            if (at > 0 && !line.Contains("Photino") && line[..at].Trim() is { Length: > 0 } name)
                return name;
        }
        return null;
    }

    // the AppImage's own GTK and WebKit, when this launcher has them beside it
    private static void OwnLibraries(string gtk)
    {
        if (!Directory.Exists(gtk))
            return;
        // the programs the launcher starts (the game, the system's file manager) are given the environment as it is now,
        // without what follows, which is GTK's and WebKit's own
        _ = Environment.GetEnvironmentVariables();
        Environment.CurrentDirectory = AppContext.BaseDirectory;
        setenv("GSETTINGS_SCHEMA_DIR", Path.Combine(gtk, "schemas"), 1);
        setenv("GIO_MODULE_DIR", Path.Combine(gtk, "gio", "modules"), 1);
        setenv("GDK_PIXBUF_MODULE_FILE", Path.Combine(gtk, "gdk-pixbuf-2.0", "2.10.0", "loaders.cache"), 1);
        foreach (string name in new[] { "GTK_PATH", "GTK_MODULES", "GTK3_MODULES", "GTK_IM_MODULE", "GIO_EXTRA_MODULES", "GTK_EXE_PREFIX", "GTK_DATA_PREFIX" })
            unsetenv(name);   // (the system's own modules are made for its GTK, not for this one)
        foreach (string name in new[] { "libgtk-3.so.0", "libwebkit2gtk-4.1.so.0", "libnotify.so.4" })
            NativeLibrary.Load(Path.Combine(gtk, name));
        g_set_prgname("TriforgeLauncher");   // (WebKit's folder of the player's is named after it: not after the AppImage's file, another one at each version)
    }
}
