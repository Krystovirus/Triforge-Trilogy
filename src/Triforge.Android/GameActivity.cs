using System;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;
using Triforge.Host;

namespace Triforge.Droid;

/// <summary>
/// The game, played: a screen of its own, in a process of its own that ends with it, so that each game starts afresh
/// as the program does on a computer. Its arguments are the program's (--profile, --assets), from the launcher.
/// </summary>
[Activity(Process = ":game", Exported = false, Theme = "@android:style/Theme.Black.NoTitleBar.Fullscreen",
    ScreenOrientation = ScreenOrientation.UserLandscape, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize
                           | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode | ConfigChanges.Navigation | ConfigChanges.Density)]
public sealed class GameActivity : AndroidGameActivity
{
    public const string Arguments = "args";

    private Microsoft.Xna.Framework.Game _engine;
    private SecondDisplay _second;
    private KeptSurface _surface;

    protected override void OnCreate(Bundle bundle)
    {
        base.OnCreate(bundle);
        try
        {
            string[] args = Intent?.GetStringArrayExtra(Arguments) ?? Array.Empty<string>();
            LaunchArgs.Use(args);
            ProgramRun.Read(args);
            CrashReport.Device = $"{Android.OS.Build.Manufacturer} {Android.OS.Build.Model}";
            DeviceInfo.Chip = OperatingSystem.IsAndroidVersionAtLeast(31) ? $"{Android.OS.Build.SocManufacturer} {Android.OS.Build.SocModel}" : Android.OS.Build.Hardware;
            DeviceInfo.GraphicsCard = () => Android.Opengl.GLES20.GlGetString(Android.Opengl.GLES20.GlRenderer);
            CrashReport.Watch();
            Host.Rendering.World3D.Folder = ApplicationInfo!.NativeLibraryDir;
            Host.Lan.LanLink.Used = on => AwakeWifi.Keep(this, on);
            if (!ZeldaGame.GameFolders.Chosen || !System.IO.File.Exists(ZeldaGame.GameFolders.AssetsFile))
            {
                Finish();
                return;
            }
            TriforgeEngine.Ended = () => RunOnUiThread(Finish);
            // (a profile whose ROM is an NES game's: that game's engine)
            _engine = Host.Classic.ClassicStart.Is(ZeldaGame.GameFolders.AssetsFile) ? new Host.Classic.ClassicEngine() : new TriforgeEngine();
            _engine.Content = new EsContent(_engine.Services, _engine.Content.RootDirectory);
            Presentation.Hd.ShaderFx.Prepared = EsContent.ForPhones;   // (the mods' shaders too)
            var view = (View)_engine.Services.GetService(typeof(View));
            SetContentView(view);
            if (view is SurfaceView shown && view is ISurfaceHolderCallback game)
                _surface = new KeptSurface(game, shown);
            WholeScreen();
            Fingers(view);
            Files();
            Screens();
            BackPress.Listen(this, Presentation.Input.TouchPad.PressMenu);
            _engine.Run();
        }
        catch (Exception ex)
        {
            TriforgeApp.Note(ex);
            CrashReport.Write(ex);
            Finish();
        }
    }

    // The way the player holds the screen, and the other screen of a device that has two: as the options say, at once.
    private void Screens()
    {
        _second = new SecondDisplay(this);
        void Chosen()
        {
            var turn = Engine.Settings.SettingsStore.General.Display.Orientation switch
            {
                Engine.Settings.ScreenTurn.Auto => ScreenOrientation.FullUser,
                Engine.Settings.ScreenTurn.Portrait => ScreenOrientation.UserPortrait,
                _ => ScreenOrientation.UserLandscape,
            };
            if (RequestedOrientation != turn)   // (called at each change of the options)
                RequestedOrientation = turn;
            OutputMode();
            _second.Place();
        }
        Host.Display.ScreensChosen = () => RunOnUiThread(Chosen);
    }

    // The render resolution chosen, where the screen (a TV, most often) has a mode of just that: the system need not stretch the picture. Else the
    // mode stays the system's own choice, its refresh rate with it.
    private void OutputMode()
    {
        try
        {
            var screen = OperatingSystem.IsAndroidVersionAtLeast(30) ? Display : WindowManager?.DefaultDisplay;
            if (Window?.Attributes is not { } l || screen?.GetSupportedModes() is not { } modes || screen.GetMode() is not { } now)
                return;
            static int Lines(Android.Views.Display.Mode m) => Math.Min(m.PhysicalWidth, m.PhysicalHeight);
            int lines = Engine.Settings.SettingsStore.General.Display.RenderLines;
            if (lines == Lines(now))
                return;
            int mode = modes.Where(m => Lines(m) == lines).OrderBy(m => Math.Abs(m.RefreshRate - now.RefreshRate)).FirstOrDefault()?.ModeId ?? 0;
            if (l.PreferredDisplayModeId == mode)
                return;
            l.PreferredDisplayModeId = mode;
            Window.Attributes = l;
        }
        catch (Exception ex) { TriforgeApp.Note(ex); }   // (a screen that says nothing of its modes: the picture is stretched as before)
    }

    protected override void OnStart()
    {
        base.OnStart();
        _second?.Front(true);
    }

    // (the system moved the game to the device's other screen: the panel takes the one it left)
    public override void OnConfigurationChanged(Android.Content.Res.Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        _second?.Place();
    }

    protected override void OnStop()
    {
        _second?.Front(false);
        base.OnStop();
    }

    private void WholeScreen()
    {
        Window!.AddFlags(WindowManagerFlags.KeepScreenOn);
        // the system's bars away (a swipe from the edge shows them), under a notch too
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            var l = Window!.Attributes!;
            l.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
            Window.Attributes = l;
        }
        Window!.DecorView.SystemUiFlags = SystemUiFlags.LayoutStable | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutFullscreen
                                          | SystemUiFlags.HideNavigation | SystemUiFlags.Fullscreen | SystemUiFlags.ImmersiveSticky;
        // (once more after the first layout: the room of the bars would stay empty)
        Window.DecorView.RequestApplyInsets();
    }

    // What the buttons on the screen need from the system: how big a finger is there, the holes in the screen, the
    // vibration, and the system's own gestures kept off them (a thumb sliding on the cross would go Back).
    private void Fingers(View view)
    {
        Presentation.Input.TvRemote.IsTv |= TriforgeApp.IsTv(this);
        var pad = Resources!.DisplayMetrics!;
        Presentation.Input.TouchPad.Density = pad.Density;
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
            view.SetOnApplyWindowInsetsListener(new Holes());
        Presentation.Input.TouchPad.Pressed += () =>
        {
            if (Engine.Settings.SettingsStore.General.Touch.Vibration)
                RunOnUiThread(() => view.PerformHapticFeedback(FeedbackConstants.VirtualKey));
        };
        // the mods' vibration (Game.Controls.Vibrate) while the phone itself is the controller
        if (GetSystemService(VibratorService) is Vibrator { HasVibrator: true } motor)
            Presentation.Input.Rumble.Phone = (power, ms) =>
            {
                try { motor.Vibrate(VibrationEffect.CreateOneShot(ms, Math.Clamp((int)(power * 255), 1, 255))); }
                catch (Java.Lang.Exception) { }
            };
        // what the player copied in another app (Game.Ui.ClipboardText)
        if (GetSystemService(ClipboardService) is ClipboardManager clipboard)
            Presentation.Input.Clipboard.Phone = () =>
            {
                try { return clipboard.PrimaryClip is { ItemCount: > 0 } clip ? clip.GetItemAt(0)?.CoerceToText(this) ?? "" : ""; }
                catch (Java.Lang.Exception) { return ""; }
            };
        // ... and what the game gives to paste there
        if (GetSystemService(ClipboardService) is ClipboardManager copied)
            Presentation.Input.Clipboard.PhoneSet = text => RunOnUiThread(() => copied.PrimaryClip = ClipData.NewPlainText("Triforge", text));
        // a web page (the bug report's invite), in the phone's browser or the app that takes it
        Presentation.Input.WebPages.Phone = address => RunOnUiThread(() =>
        {
            try { StartActivity(new Intent(Intent.ActionView, Android.Net.Uri.Parse(address))); }
            catch (ActivityNotFoundException ex) { Diagnostics.GameLog.Log($"[WEB] {address} was not opened: {ex.Message}"); }
        });
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            Presentation.Input.TouchPad.Placed += () =>
            {
                var parts = new System.Collections.Generic.List<Android.Graphics.Rect>();
                if (Presentation.Input.TouchPad.Shown)
                    foreach (var (_, box) in Presentation.Input.TouchPad.Parts())
                        parts.Add(new Android.Graphics.Rect(box.X, box.Y, box.Right, box.Bottom));
                RunOnUiThread(() => view.SystemGestureExclusionRects = parts);
            };
    }

    // The system's own screens to choose a file and to keep one (Game.Ui.Files): the answer comes in OnActivityResult.
    private const int kChoose = 1, kKeep = 2, kFolder = 3;
    private Action<Android.Net.Uri> _answer;

    private void Files()
    {
        Presentation.Input.SystemFiles.Choose = (kinds, then) => Ask(new Intent(Intent.ActionOpenDocument).AddCategory(Intent.CategoryOpenable)!.SetType("*/*")!, kChoose, uri =>
        {
            if (uri == null)
            {
                then(null, null);
                return;
            }
            using var from = ContentResolver!.OpenInputStream(uri) ?? throw new System.IO.IOException("no stream");
            using var bytes = new System.IO.MemoryStream();
            from.CopyTo(bytes);
            then(NameOf(uri) ?? "file", bytes.ToArray());
        }, () => then(null, null));
        Presentation.Input.SystemFiles.ChooseWhole = (kinds, then) => Ask(new Intent(Intent.ActionOpenDocument).AddCategory(Intent.CategoryOpenable)!.SetType("*/*")!, kChoose, uri =>
        {
            if (uri == null)
            {
                then(null, 0, null);
                return;
            }
            string name = NameOf(uri) ?? "file";
            // (read in any order: a file of the device is; one that comes from elsewhere is brought here first)
            string here = null;
            if (!Seeks(uri))
            {
                here = System.IO.Path.Combine(CacheDir!.AbsolutePath, "chosen");
                using var from = ContentResolver!.OpenInputStream(uri) ?? throw new System.IO.IOException("no stream");
                using var to = System.IO.File.Create(here);
                from.CopyTo(to);
            }
            System.IO.Stream Open() => here != null ? System.IO.File.OpenRead(here) : FileOf(uri);
            long length;
            using (var it = Open())
                length = it.Length;
            then(name, length, Open);
        }, () => then(null, 0, null));
        Presentation.Input.SystemFiles.ChooseFolder = then => Ask(new Intent(Intent.ActionOpenDocumentTree), kFolder, uri =>
        {
            if (uri == null)
            {
                then(null, null);
                return;
            }
            var parts = new System.Collections.Generic.List<(string, long, Func<System.IO.Stream>)>();
            string top = Android.Provider.DocumentsContract.GetTreeDocumentId(uri)!;
            Inside(uri, top, "", 0, parts);
            then(NameOf(Android.Provider.DocumentsContract.BuildDocumentUriUsingTree(uri, top)!) ?? "folder", parts);
        }, () => then(null, null));
        Presentation.Input.FolderWindow.Phone = ShowFolder;
        Presentation.Input.SystemFiles.Keep = (name, bytes, then) => Ask(new Intent(Intent.ActionCreateDocument).AddCategory(Intent.CategoryOpenable)!.SetType("application/octet-stream")!
            .PutExtra(Intent.ExtraTitle, name), kKeep, uri =>
        {
            if (uri == null)
            {
                then(null);
                return;
            }
            using (var to = ContentResolver!.OpenOutputStream(uri, "wt") ?? throw new System.IO.IOException("no stream"))
                to.Write(bytes);
            then(NameOf(uri) ?? name);
        }, () => then(null));
    }

    // A file of the device, as the system opens it for the game.
    private System.IO.Stream FileOf(Android.Net.Uri uri)
    {
        using var it = ContentResolver!.OpenFileDescriptor(uri, "r") ?? throw new System.IO.IOException("not opened");
        return new System.IO.FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(it.DetachFd(), true), System.IO.FileAccess.Read);
    }

    private bool Seeks(Android.Net.Uri uri)
    {
        try
        {
            using var file = FileOf(uri);
            return file.CanSeek && file.Length > 0;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or Java.Lang.Exception) { return false; }
    }

    // The files of a folder the player gave, with those of its folders.
    private void Inside(Android.Net.Uri tree, string folder, string way, int depth, System.Collections.Generic.List<(string, long, Func<System.IO.Stream>)> parts)
    {
        using var c = ContentResolver!.Query(Android.Provider.DocumentsContract.BuildChildDocumentsUriUsingTree(tree, folder)!, new[]
        {
            Android.Provider.DocumentsContract.Document.ColumnDocumentId, Android.Provider.DocumentsContract.Document.ColumnDisplayName,
            Android.Provider.DocumentsContract.Document.ColumnMimeType, Android.Provider.DocumentsContract.Document.ColumnSize,
        }, null, null, null);
        while (c != null && c.MoveToNext())
        {
            string id = c.GetString(0)!, name = way + (c.GetString(1) ?? "file");
            if (c.GetString(2) != Android.Provider.DocumentsContract.Document.MimeTypeDir)
                parts.Add((name, c.IsNull(3) ? -1 : c.GetLong(3), () => ContentResolver!.OpenInputStream(Android.Provider.DocumentsContract.BuildDocumentUriUsingTree(tree, id)!) ?? throw new System.IO.IOException("no stream")));
            else if (depth < 8)
                Inside(tree, id, name + "/", depth + 1, parts);
        }
    }

    // The phone's Files app, on that folder (FilesProvider).
    private bool ShowFolder(string folder)
    {
        if ((FilesProvider.Of(System.IO.Path.Combine(TriforgeApp.Folder, "Profiles"), folder) is { } uri ? FilesProvider.Shows(uri) : SharedStorage.Shows(folder)) is not { } shows)
            return false;
        RunOnUiThread(() =>
        {
            try { StartActivity(shows); }
            catch (Exception ex) when (ex is ActivityNotFoundException or Java.Lang.SecurityException)
            {
                Android.Widget.Toast.MakeText(this, Language.Say("Open the Files app: Triforge is in its menu."), Android.Widget.ToastLength.Long)!.Show();
            }
        });
        return true;
    }

    private void Ask(Intent what, int request, Action<Android.Net.Uri> answer, Action failed) => RunOnUiThread(() =>
    {
        void Failed(string why)
        {
            Android.Widget.Toast.MakeText(this, why, Android.Widget.ToastLength.Long)!.Show();
            failed();
        }
        _answer = uri => System.Threading.Tasks.Task.Run(() =>
        {
            try { answer(uri); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or Java.Lang.Exception)
            {
                RunOnUiThread(() => Failed(request != kKeep ? "This file could not be read." : "This file could not be written."));
            }
        });
        try { StartActivityForResult(what, request); }
        catch (ActivityNotFoundException) { Failed(Language.Say("There is no app to choose files on this device.")); }
    });

    private string NameOf(Android.Net.Uri uri)
    {
        using var c = ContentResolver!.Query(uri, new[] { Android.Provider.IOpenableColumns.DisplayName }, null, null, null);
        return c != null && c.MoveToFirst() ? c.GetString(0) : null;
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        var answer = _answer;
        _answer = null;
        answer?.Invoke(resultCode == Result.Ok ? data?.Data : null);
    }

    private sealed class Holes : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            var holes = new System.Collections.Generic.List<Rectangle>();
            if (insets!.DisplayCutout?.BoundingRects is { } rects)
                foreach (var r in rects)
                    holes.Add(new Rectangle(r.Left, r.Top, r.Width(), r.Height()));
            Presentation.Input.TouchPad.Holes = holes.ToArray();
            return insets;
        }
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        SecondScreen.Note(hasFocus ? "the buttons go to the game" : "the buttons go to another window");
        if (hasFocus)
            WholeScreen();
    }

    protected override void OnResume()
    {
        base.OnResume();
        _surface?.Watch(true);
    }

    // Another app in front: Android may end this one there without a word.
    protected override void OnPause()
    {
        _surface?.Watch(false);
        try
        {
            (_engine as TriforgeEngine)?.SaveNow();
            (_engine as Host.Classic.ClassicEngine)?.SaveNow();
        }
        catch (Exception ex) { TriforgeApp.Note(ex); }
        base.OnPause();
    }

    // A touch shorter than one of the game's updates is gone before it reads the fingers: each finger lifted is told to it.
    private readonly System.Collections.Generic.Dictionary<int, (Vector2 At, long When)> _down = new();

    public override bool DispatchTouchEvent(MotionEvent e)
    {
        long now = System.Environment.TickCount64;
        bool taken = base.DispatchTouchEvent(e);
        if (e == null || Window?.DecorView is not { Width: > 0, Height: > 0 } all)
            return taken;
        int i = e.ActionIndex, finger = e.GetPointerId(i);
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down or MotionEventActions.PointerDown:
                _down[finger] = (new Vector2(e.GetX(i) / all.Width, e.GetY(i) / all.Height), now);
                break;
            case MotionEventActions.Up or MotionEventActions.PointerUp:
                if (_down.Remove(finger, out var d))
                    Presentation.Input.TouchPad.Ended(d.At, d.When);
                break;
            case MotionEventActions.Cancel:
                _down.Clear();
                break;
        }
        return taken;
    }

    // Back is the menu's button, not the way out; a TV's remote has a few more keys (Presentation.Input.TvRemote).
    public override bool DispatchKeyEvent(KeyEvent e)
    {
        if (e?.KeyCode is Keycode.MediaRewind or Keycode.MediaFastForward)
        {
            if (e.Action == KeyEventActions.Down && e.RepeatCount == 0)
                Presentation.Input.TvRemote.PressTab(e.KeyCode == Keycode.MediaRewind ? -1 : 1);
            return true;
        }
        if (e?.KeyCode == Keycode.Menu)
        {
            if (e.Action == KeyEventActions.Down && e.RepeatCount == 0)
                Presentation.Input.TouchPad.PressMenu();
            return true;
        }
        if (e?.KeyCode == Keycode.Back && (e.Source & InputSourceType.Gamepad) != InputSourceType.Gamepad)
        {
            if (e.Action == KeyEventActions.Down && e.RepeatCount == 0)
                Presentation.Input.TouchPad.PressMenu();
            return true;
        }
        return base.DispatchKeyEvent(e);
    }

    protected override void OnDestroy()
    {
        _second?.Close();
        base.OnDestroy();
        Process.KillProcess(Process.MyPid());
    }
}
