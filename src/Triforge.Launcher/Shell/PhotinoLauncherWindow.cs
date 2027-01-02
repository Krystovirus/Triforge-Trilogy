using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Photino.NET;

namespace Triforge.Launcher.Shell;

/// <summary>The launcher's window on a computer: Photino's (the system's web view), Linux's file dialogs aside (<see cref="GtkFiles"/>).</summary>
internal sealed class PhotinoLauncherWindow(PhotinoWindow window) : ILauncherWindow
{
    public void Send(string json) => window.Invoke(() => window.SendWebMessage(json));
    // (its place given straight: Photino's own Offset and MoveTo keep a window inside the first screen, so it could go to
    // no other one, and hardly moved on a screen not much larger than itself)
    public void Move(int dx, int dy) => window.Invoke(() =>
    {
        var at = window.Location;
        window.Location = new System.Drawing.Point(at.X + dx, at.Y + dy);
    });
    public void Grow(int dw, int dh) => window.Invoke(() => window.SetSize(Math.Max(window.MinWidth, window.Width + dw), Math.Max(window.MinHeight, window.Height + dh)));
    public void Minimize() => window.Invoke(() => window.SetMinimized(true));
    public void Restore() => window.Invoke(() =>
    {
        window.SetMinimized(false);
        if (OperatingSystem.IsLinux())
            LinuxDesktop.Present(window.Title);
    });
    public void ToggleMaximized() => window.Invoke(() => window.SetMaximized(!window.Maximized));
    public void Close() => window.Invoke(() => window.Close());

    public string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds) =>
        PageAsks ? PageFiles.Show(this, PageFiles.Open, title, several, null, kinds.SelectMany(k => k.Patterns))
        : Ui(() => OperatingSystem.IsLinux() ? GtkFiles.Open(title, several, kinds) : window.ShowOpenFile(title, Documents, several, kinds));

    public string OpenFolder(string title) =>
        PageAsks ? PageFiles.Show(this, PageFiles.Folder, title, false, null, Array.Empty<string>())?.FirstOrDefault()
        : Ui(() => OperatingSystem.IsLinux() ? GtkFiles.Folder(title) : window.ShowOpenFolder(title, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))?.FirstOrDefault());

    public string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds)
    {
        string file = PageAsks ? PageFiles.Show(this, PageFiles.Save, title, false, FileName(name), kinds.SelectMany(k => k.Patterns))?.FirstOrDefault()
            : Ui(() => OperatingSystem.IsLinux() ? GtkFiles.Save(title, FileName(name), kinds) : window.ShowSaveFile(title, Path.Combine(Documents, FileName(name)), kinds));
        // (a Flatpak whose system has no dialog of its own to give, a Steam Deck in Gaming Mode: the program's own folders are shown)
        if (!string.IsNullOrEmpty(file) && !SharedFolders.Keeps(Path.GetDirectoryName(file)))
            throw new InvalidOperationException("A file put in this folder would be lost: choose the Downloads folder.");
        return file;
    }

    public void Saved(string file) { }

    // (a system that has no dialog to give a Flatpak: the launcher's page asks)
    private bool PageAsks => OperatingSystem.IsLinux() && Ui(() => !GtkFiles.FromSystem);

    // (a profile's name may hold what no file's name can)
    private static string FileName(string name)
    {
        foreach (char c in "\\/:*?\"<>|")
            name = name.Replace(c, '_');
        return name;
    }

    private static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    // A dialog of the system, shown from the window's thread; its answer.
    private T Ui<T>(Func<T> show)
    {
        T result = default;
        var done = new TaskCompletionSource();
        window.Invoke(() =>
        {
            try { result = show(); }
            finally { done.SetResult(); }
        });
        done.Task.Wait();
        return result;
    }
}
