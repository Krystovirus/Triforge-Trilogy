using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using Triforge.Launcher.Model;
using Triforge.Launcher.Shell;

namespace Triforge.Droid;

/// <summary>
/// The launcher: the computers' own page and model, in the system's web view. The page's messages come through
/// window.external as on a computer, made here from the page's prompt() (<see cref="Chrome"/>); the page loads nothing
/// from the internet itself.
/// </summary>
[Activity(MainLauncher = true, Exported = true, Theme = "@style/Launcher",
    LaunchMode = LaunchMode.SingleTop, WindowSoftInputMode = SoftInput.AdjustResize,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize
                           | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode | ConfigChanges.Density)]
[IntentFilter(new[] { Intent.ActionMain }, Categories = new[] { Intent.CategoryLeanbackLauncher })]   // (among a TV's apps)
public sealed class LauncherActivity : Activity, ILauncherWindow
{
    private const string kMessage = "triforge:";
    private const int kGame = 1, kOpen = 2, kSave = 3, kFolder = 4, kAllow = 5;

    private WebView _web;
    private Bridge _bridge;
    private AndroidGameSystem _system;
    private TaskCompletionSource<Intent> _dialog;
    private readonly Dictionary<string, Android.Net.Uri> _saving = new();

    /// <summary>The launcher's screen while there is one: files came for it (<see cref="OpenActivity"/>).</summary>
    internal static LauncherActivity Open { get; private set; }

    internal void FilesCame() => System.Threading.Tasks.Task.Run(_bridge.FilesCame);

    protected override void OnCreate(Bundle bundle)
    {
        base.OnCreate(bundle);
        if (bundle == null && ToMainScreen())
            return;
        ((TriforgeApp)Application!).PutFiles();
        if (TriforgeApp.Debuggable)
        {
            string[] args = Intent?.GetStringArrayExtra(GameActivity.Arguments) ?? Array.Empty<string>();
            Launcher.Model.LaunchArgs.Read(args);
            Triforge.LaunchArgs.Use(args);
            WebView.SetWebContentsDebuggingEnabled(true);
        }
        GameSystem.Current = _system = new AndroidGameSystem(this);
        if (bundle == null)
            ProgramUpdate.AfterStart();   // (what the last update left)
        ProfileStore.Load();
        ExitReasons.Tell(this);
        Library.FirstTime();
        _bridge = new Bridge(this);
        Open = this;
        Page();
        BackPress.Listen(this, Back);
        if (TriforgeApp.Debuggable && bundle == null && Intent?.GetStringArrayExtra("game") is { Length: > 0 } game)
            StartGame(Array.ConvertAll(game, a => a.Replace("\\,", ",")));   // (a trial's own game, at once; `am` leaves the \ of a comma inside a value)
    }

    private bool _playing;   // the game is over the launcher

    // The page, in a web view of its own.
    private void Page()
    {
        _web = new WebView(this);
        var s = _web.Settings;
        s.JavaScriptEnabled = true;
        s.UseWideViewPort = true;        // (the page's own viewport: the screen's width)
        s.TextZoom = 100;                // (the page's sizes are made for a phone: the system's bigger text would break its lines)
        s.MediaPlaybackRequiresUserGesture = false;
        s.AllowFileAccess = s.AllowContentAccess = false;
        _web.SetWebChromeClient(new Chrome(this));
        _web.SetWebViewClient(new Client(this));
        _web.SetBackgroundColor(Ground);
        var frame = new FrameLayout(this);
        frame.SetBackgroundColor(Ground);
        frame.AddView(_web);
        frame.SetOnApplyWindowInsetsListener(new Room(this));
        SetContentView(frame);
        if (_system.IsTv)
            _web.RequestFocus();   // (nobody touches it there: without it the page has no focus of its own, and OK does nothing on Play)
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
            Window!.SetDecorFitsSystemWindows(false);
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            Window!.NavigationBarContrastEnforced = false;
        const string bridge = "<script>Object.defineProperty(window,'external',{value:{sendMessage:m=>{prompt('" + kMessage + "'+m)},receiveMessage:f=>{window.__receive=f}}})</script>";
        string page = Triforge.Launcher.Shell.Assets.Page(phone: true)
            .Replace("<meta charset=\"utf-8\">", "<meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" + bridge);
        _web.LoadDataWithBaseURL("https://launcher.triforge.invalid/", page, "text/html", "utf-8", null);
    }

    // Behind the game the page is not seen, and its web view takes some 300 MB: with little memory the game gets them,
    // and the page comes back anew after it.
    protected override void OnStop()
    {
        base.OnStop();
        if (!_playing || _web == null || !Triforge.Host.DeviceInfo.HasLittleMemory)
            return;
        var web = _web;
        _web = null;
        (web.Parent as ViewGroup)?.RemoveView(web);
        web.Destroy();
    }

    protected override void OnStart()
    {
        base.OnStart();
        if (_web == null && _bridge != null)
            Page();
    }

    private const string kMoved = "moved";

    // Opened on the smaller screen of a device with two: once more on the main one, where the game goes too (it is opened from
    // here, on the same screen), and the small one is left to the game's panel. Once only: a system that refuses leaves it here.
    private bool ToMainScreen()
    {
        if (Intent?.GetBooleanExtra(kMoved, false) == true || SecondDisplay.MainElsewhere(this) is not { } main)
            return false;
        try
        {
            StartActivity(new Intent(Intent).SetClass(this, typeof(LauncherActivity)).PutExtra(kMoved, true)!.SetFlags(ActivityFlags.NewTask | ActivityFlags.MultipleTask),
                ActivityOptions.MakeBasic()!.SetLaunchDisplayId(main)!.ToBundle());
        }
        catch (Java.Lang.Exception ex)   // (a screen the system keeps for itself)
        {
            TriforgeApp.Note(ex);
            return false;
        }
        FinishAndRemoveTask();
        return true;
    }

    private static Android.Graphics.Color Ground => Android.Graphics.Color.Rgb(0x21, 0x19, 0x0f);   // (the page's own background)

    // The system's bars, a notch and the keyboard: the page stays beside them, but goes on under the bar at the bottom
    // (its own bar there makes room for it).
    private sealed class Room(LauncherActivity launcher) : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            int left, top, right, bottom, keyboard;
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var bars = insets!.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout())!;
                (left, top, right, bottom) = (bars.Left, bars.Top, bars.Right, bars.Bottom);
                keyboard = insets.GetInsets(WindowInsets.Type.Ime())!.Bottom;
            }
            else
            {
                (left, top, right, bottom) = (insets!.SystemWindowInsetLeft, insets.SystemWindowInsetTop, insets.SystemWindowInsetRight, insets.SystemWindowInsetBottom);
                keyboard = bottom > 120 * v!.Resources!.DisplayMetrics!.Density ? bottom : 0;
            }
            v!.SetPadding(left, top, right, keyboard);
            launcher.Bottom(keyboard > 0 ? 0 : bottom, keyboard > 0);
            return insets;
        }
    }

    private string _room = "";

    // The page's own room at the bottom (its points), and whether the keyboard is up.
    private void Bottom(int pixels, bool typing)
    {
        _room = string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"(h=>{{if(h){{h.style.setProperty('--sb','{pixels / Resources!.DisplayMetrics!.Density:0.#}px');h.classList.toggle('typing',{(typing ? "true" : "false")})}}}})(document.documentElement);");   // (no page yet as the app opens)
        _web?.EvaluateJavascript(_room, null);
    }

    // ---------------------------------------------------------------- the page's messages

    private sealed class Chrome(LauncherActivity launcher) : WebChromeClient
    {
        public override bool OnJsPrompt(WebView view, string url, string message, string defaultValue, JsPromptResult result)
        {
            result!.Confirm("");
            if (message != null && message.StartsWith(kMessage, StringComparison.Ordinal))
                launcher._bridge.Receive(launcher, message[kMessage.Length..]);
            return true;
        }
    }

    // The page never goes anywhere else: a link is the bridge's work (open.url).
    private sealed class Client(LauncherActivity launcher) : WebViewClient
    {
        public override void OnPageFinished(WebView view, string url) => view!.EvaluateJavascript(launcher._room, null);

        public override bool ShouldOverrideUrlLoading(WebView view, IWebResourceRequest request) => true;

        // The system took the page's process away (little memory left): the launcher starts again.
        public override bool OnRenderProcessGone(WebView view, RenderProcessGoneDetail detail)
        {
            launcher.Recreate();
            return true;
        }
    }

    public void Send(string json) => RunOnUiThread(() => _web?.EvaluateJavascript("window.__receive&&window.__receive(" + JsonSerializer.Serialize(json) + ")", null));

    // ---------------------------------------------------------------- the window: the whole screen, the system's own

    public void Move(int dx, int dy) { }
    public void Grow(int dw, int dh) { }
    public void ToggleMaximized() { }
    public void Minimize() { }   // (the game's screen covers it, and gives it back when it ends)
    public void Restore() { }
    public void Close() { }

    // Back closes what the page has open, or shows the page before, then leaves the app to the system.
    private void Back() => _web?.EvaluateJavascript("!!(window.__back&&window.__back())", new Answer(stay =>
    {
        if (stay != "true" && SystemClock.ElapsedRealtime() - _backFromGame > kSettle)
            MoveTaskToBack(true);
    }));

    // A Back just after a game was meant for that game (pressed once too often on the way out): the app stays.
    private const long kSettle = 1500;   // milliseconds
    private long _backFromGame = -kSettle;

    private sealed class Answer(Action<string> then) : Java.Lang.Object, IValueCallback
    {
        public void OnReceiveValue(Java.Lang.Object value) => then(value?.ToString());
    }

    public override bool OnKeyDown(Keycode keyCode, KeyEvent e)
    {
        // A controller's B is no Back: Android makes one of it when nothing takes the button, and as a game ends the page does not read the
        // controller yet: the app could go to the background there. (The page has its own way back for a controller: pad.js.)
        if (keyCode == Keycode.ButtonB)
            return true;
        if (keyCode != Keycode.Back)
            return base.OnKeyDown(keyCode, e);
        Back();
        return true;
    }

    // ---------------------------------------------------------------- the files

    // The system's own screen to choose a file; its answer (null: cancelled). Waited for on the bridge's thread.
    private Intent Ask(Intent what, int request)
    {
        var done = new TaskCompletionSource<Intent>();
        RunOnUiThread(() =>
        {
            _dialog?.TrySetResult(null);
            _dialog = done;
            try { StartActivityForResult(what, request); }
            catch (ActivityNotFoundException) { done.TrySetResult(null); }
        });
        return done.Task.Result;
    }

    // A folder of the storage all the apps see, by its path (null: cancelled).
    public string OpenFolder(string title)
    {
        if (Ask(new Intent(Intent.ActionOpenDocumentTree), kFolder)?.Data is not { } tree)
            return null;
        return SharedStorage.PathOf(this, tree) ?? throw new InvalidOperationException("Choose a folder of this device's own storage, or of its card.");
    }

    /// <summary>Asks the player for the access to that storage, and waits for the answer.</summary>
    internal bool AskForFolders()
    {
        if (SharedStorage.MayUse(this))
            return true;
        if (!OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var done = new TaskCompletionSource<Intent>();
            RunOnUiThread(() =>
            {
                _dialog?.TrySetResult(null);
                _dialog = done;
                RequestPermissions(SharedStorage.Asked, kAllow);
            });
            done.Task.Wait();
        }
        else
            foreach (var page in SharedStorage.Settings(this))
                if (page.ResolveActivity(PackageManager!) != null)
                {
                    Ask(page, kAllow);
                    break;
                }
        return SharedStorage.MayUse(this);
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode == kAllow)
            _dialog?.TrySetResult(null);
    }

    public string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds)
    {
        // the launcher works on files: a copy of each, in the app's cache (the ones chosen before go)
        string folder = Path.Combine(CacheDir!.AbsolutePath, "chosen");
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        if (_system.IsTv)
        {
            var (here, sent) = SentFiles.Ask(this, title, several, kinds.SelectMany(k => k.Patterns), folder);
            if (!here)
                return sent;
        }
        var ask = new Intent(Intent.ActionOpenDocument).AddCategory(Intent.CategoryOpenable)!.SetType("*/*")!.PutExtra(Intent.ExtraAllowMultiple, several);
        var answer = Ask(ask, kOpen);
        var chosen = new List<Android.Net.Uri>();
        if (answer?.ClipData is { } clip)
            for (int i = 0; i < clip.ItemCount; i++)
                chosen.Add(clip.GetItemAt(i)!.Uri);
        else if (answer?.Data is { } one)
            chosen.Add(one);
        if (chosen.Count == 0)
            return null;
        var files = new List<string>();
        foreach (var uri in chosen)
        {
            string name = Path.GetFileName(NameOf(uri) ?? "file");
            if (!kinds.SelectMany(k => k.Patterns).Any(p => name.EndsWith(p.TrimStart('*'), StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"This is not the kind of file asked for ({string.Join(", ", kinds.SelectMany(k => k.Patterns).Select(p => p.TrimStart('*')))}).");
            string file = Path.Combine(folder, name);
            using var from = ContentResolver!.OpenInputStream(uri) ?? throw new IOException("This file could not be read.");
            using var to = File.Create(file);
            from.CopyTo(to);
            files.Add(file);
        }
        return files.ToArray();
    }

    private string NameOf(Android.Net.Uri uri)
    {
        using var c = ContentResolver!.Query(uri, new[] { IOpenableColumns.DisplayName }, null, null, null);
        return c != null && c.MoveToFirst() ? c.GetString(0) : null;
    }

    public string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        var ask = new Intent(Intent.ActionCreateDocument).AddCategory(Intent.CategoryOpenable)!.SetType(name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? "application/zip" : name.EndsWith(".srm", StringComparison.OrdinalIgnoreCase) ? "application/octet-stream" : "text/plain")!.PutExtra(Intent.ExtraTitle, name);
        if (Ask(ask, kSave)?.Data is not { } uri)
            return null;
        string folder = Path.Combine(CacheDir!.AbsolutePath, "saved");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, name);
        lock (_saving)
            _saving[file] = uri;
        return file;
    }

    public void Saved(string file)
    {
        Android.Net.Uri uri;
        lock (_saving)
            if (!_saving.Remove(file, out uri))
                return;
        using (var from = File.OpenRead(file))
        using (var to = ContentResolver!.OpenOutputStream(uri, "wt") ?? throw new IOException("This file could not be written."))
            from.CopyTo(to);
        File.Delete(file);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Open == this)
            Open = null;
    }

    // ---------------------------------------------------------------- the game

    internal void StartGame(string[] args) => RunOnUiThread(() =>
    {
        _playing = true;
        StartActivityForResult(new Intent(this, typeof(GameActivity)).PutExtra(GameActivity.Arguments, args), kGame);
    });

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == kGame)
        {
            _backFromGame = SystemClock.ElapsedRealtime();
            _playing = false;
            _system.GameOver();
        }
        else
            _dialog?.TrySetResult(resultCode == Result.Ok ? data : null);
    }
}
