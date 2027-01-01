using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// A Link to the Past as a world in three dimensions, in the UHD 3D style: the land with its heights, houses and trees one sees round,
/// real light and shadow, the characters standing in it. It is drawn by a library of its own (native/hd2d, from promptnpray's
/// Zelda 3 HD-2D), which only looks at the game's memory after each frame: the game plays the same. Where that has no such view
/// (0 of hd_draw), or the library is not there, the picture is the one of the other styles.
/// </summary>
public sealed unsafe class World3D
{
    private const string kLib = "hd2d";   // (libhd2d.so, hd2d.dll: beside the program, or among an app's own libraries)
    private const int kVersion = 2;
    private enum Option { Bloom, Effects, EffectsOff, Sharp, Angle, Soft, BossCamera, Daytime, Hud, Diorama, RoundFigures }

    [StructLayout(LayoutKind.Sequential)]
    private struct Layer
    {
        public ushort HScroll, VScroll, Tilemap, Tiles;
        public byte Wider, Higher, Pad0, Pad1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Regs
    {
        public Layer Layer0, Layer1, Layer2, Layer3;
        public ushort ObjTiles1, ObjTiles2;
        public fixed short M7[8];
        public fixed byte ScreenEnabled[2];
        public fixed byte ScreenWindowed[2];
        public byte ObjSize, MosaicEnabled, MosaicSize, Mode;
        public byte ClipMode, PreventMath, AddSubscreen, Subtract, Half, MathEnabled;
        public byte FixedR, FixedG, FixedB, ForcedBlank, Brightness, ExtraLeftRight;
        public byte Window1Left, Window1Right, Window2Left, Window2Right;
        public uint WindowSel;
        public byte M7Large, M7CharFill, M7FlipX, M7FlipY;
    }

    // Its functions, asked for by name from the library opened by its path: an app's own loader need not know of it.
    private static delegate* unmanaged<int> hd_version;
    private static delegate* unmanaged<byte*, int, int> hd_open;
    private static delegate* unmanaged<byte*, ushort*, ushort*, ushort*, Regs*, byte*, short*, int, void> hd_frame;
    private static delegate* unmanaged<byte*, byte*, int, void> hd_keep_link;
    private static delegate* unmanaged<int, void> hd_boulder;
    private static delegate* unmanaged<uint, int, int, uint, int, int, int> hd_draw_texture;
    private static delegate* unmanaged<int, int, void> hd_set;
    private static delegate* unmanaged<IntPtr> hd_error;
    private static delegate* unmanaged<byte*, void> hd_journal;

    /// <summary>The folder of the app's own libraries, where that is not the program's (Android).</summary>
    public static string Folder { get; set; }

    private static void Load()
    {
        IntPtr lib = Folder != null ? NativeLibrary.Load(Path.Combine(Folder, "lib" + kLib + ".so")) : NativeLibrary.Load(kLib, typeof(World3D).Assembly, null);
        IntPtr Of(string name) => NativeLibrary.GetExport(lib, name);
        hd_version = (delegate* unmanaged<int>)Of("hd_version");
        hd_open = (delegate* unmanaged<byte*, int, int>)Of("hd_open");
        hd_frame = (delegate* unmanaged<byte*, ushort*, ushort*, ushort*, Regs*, byte*, short*, int, void>)Of("hd_frame");
        hd_keep_link = (delegate* unmanaged<byte*, byte*, int, void>)Of("hd_keep_link");
        hd_boulder = (delegate* unmanaged<int, void>)Of("hd_boulder");
        hd_draw_texture = (delegate* unmanaged<uint, int, int, uint, int, int, int>)Of("hd_draw_texture");
        hd_set = (delegate* unmanaged<int, int, void>)Of("hd_set");
        hd_error = (delegate* unmanaged<IntPtr>)Of("hd_error");
        hd_journal = (delegate* unmanaged<byte*, void>)Of("hd_journal");
    }

    // The first pictures are written down step by step (world3d.log): a graphics driver that cannot bear them ends the whole
    // program. The next start finds what it left, tells it, and goes on without the 3D world until the player turns it on again.
    private const string kJournal = "world3d.log";
    private const int kTrial = 120;   // pictures
    private int _trial;

    private static string Journal => Path.Combine(GameFolders.Profile, kJournal);

    private bool StoppedBefore()
    {
        try
        {
            if (!File.Exists(Journal))
                return false;
            string left = File.ReadAllText(Journal);
            File.Delete(Journal);
            if (!left.Contains("stopped: signal") && !left.StartsWith(kAgain + kAgain))   // (the player, or the system, may have closed it: twice more)
            {
                _again = (left.StartsWith(kAgain) ? kAgain : "") + kAgain;
                return false;
            }
            SettingsStore.General.Effects.World3D = false;
            SettingsStore.Save();
            CrashReport.Write(new InvalidOperationException("The 3D world stopped the game at its start, so it is off now (HD EFFECTS, 3D world). What it was doing:\n" + left));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    private const string kAgain = "again\n";
    private string _again = "";

    /// <summary>The game ends as it should.</summary>
    public void Close()
    {
        if (_trial > 0)
            TrialOver();
        _trial = 0;
    }

    private void TrialOver()
    {
        hd_journal(null);
        try { File.Delete(Journal); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    // MonoGame's own number of a texture: the library draws into it, and reads the game's picture from another
    private static readonly FieldInfo s_number = typeof(Texture).GetField("glTexture", BindingFlags.Instance | BindingFlags.NonPublic);

    private readonly GraphicsDevice _gd;
    private readonly SpriteBatch _batch;
    private RenderTarget2D _picture;
    private GCHandle _data;     // the game's data, read by the library as long as the game runs
    private bool _failed, _open, _fed;
    private short[] _marks = Array.Empty<short>();

    /// <summary>This game can be shown so (not the remake of the first game, whose land is another).</summary>
    public static bool Possible { get; set; } = true;

    public World3D(GraphicsDevice gd, SpriteBatch batch) => (_gd, _batch) = (gd, batch);

    /// <summary>The player asks for it: the UHD 3D style, with its line "3D world" on.</summary>
    private bool Wanted => Possible && !_failed && SettingsStore.General.Effects is { World3D: true, UhdRelief: > 0 };

    /// <summary>The last picture was the world in 3D.</summary>
    public bool Shown { get; private set; }

    /// <summary>A frame of the game is about to run.</summary>
    public void BeforeFrame()
    {
        World3DFeed.On = Wanted;
        World3DFeed.NewFrame();
    }

    /// <summary>It ran: the library sees the game's memory as it is now.</summary>
    public void AfterFrame()
    {
        if (!World3DFeed.On || !Open())
            return;
        var p = ZeldaRtl.Env.ppu;
        Regs r = default;
        Fill(ref r.Layer0, 0);
        Fill(ref r.Layer1, 1);
        Fill(ref r.Layer2, 2);
        Fill(ref r.Layer3, 3);
        (r.ObjTiles1, r.ObjTiles2, r.ObjSize) = (p.objTileAdr1, p.objTileAdr2, p.objSize);
        for (int i = 0; i < 8; i++) r.M7[i] = p.m7matrix[i];
        for (int i = 0; i < 2; i++) (r.ScreenEnabled[i], r.ScreenWindowed[i]) = (p.screenEnabled[i], p.screenWindowed[i]);
        (r.MosaicEnabled, r.MosaicSize, r.Mode, r.ClipMode, r.PreventMath) = (p.mosaicEnabled, p.mosaicSize, p.mode, p.clipMode, p.preventMathMode);
        (r.AddSubscreen, r.Subtract, r.Half, r.MathEnabled) = (Bit(p.addSubscreen), Bit(p.subtractColor), Bit(p.halfColor), p.mathEnabled);
        (r.FixedR, r.FixedG, r.FixedB) = (p.fixedColorR, p.fixedColorG, p.fixedColorB);
        (r.ForcedBlank, r.Brightness, r.ExtraLeftRight) = (Bit(p.forcedBlank), p.brightness, (byte)Math.Clamp(p.extraLeftRight, 0, 96));
        (r.Window1Left, r.Window1Right, r.Window2Left, r.Window2Right, r.WindowSel) = (p.window1left, p.window1right, p.window2left, p.window2right, p.windowsel);
        (r.M7Large, r.M7CharFill, r.M7FlipX, r.M7FlipY) = (Bit(p.m7largeField), Bit(p.m7charFill), Bit(p.m7xFlip), Bit(p.m7yFlip));
        int marks = World3DFeed.Marks.Count;
        if (_marks.Length < marks)
            _marks = new short[marks];
        World3DFeed.Marks.CopyTo(_marks);
        fixed (byte* ram = Ram.g_ram, owners = World3DFeed.Owners, cape = World3DFeed.CapeOam, ext = World3DFeed.CapeExt)
        fixed (ushort* vram = p.vram, cgram = p.cgram, oam = p.oam)
        fixed (short* m = _marks)
        {
            hd_set((int)Option.Hud, SidePanel.HasHud ? 0 : 1);
            hd_keep_link(cape, ext, World3DFeed.CapeFirst);
            hd_frame(ram, vram, cgram, oam, &r, owners, m, marks / 6);
        }
        foreach (int k in World3DFeed.Boulders)
            hd_boulder(k);
        _fed = true;

        void Fill(ref Layer to, int i)
        {
            var l = p.bgLayer[i];
            (to.HScroll, to.VScroll, to.Tilemap, to.Tiles, to.Wider, to.Higher) = (l.hScroll, l.vScroll, l.tilemapAdr, l.tileAdr, Bit(l.tilemapWider), Bit(l.tilemapHigher));
        }
    }

    private static byte Bit(bool on) => on ? (byte)1 : (byte)0;

    /// <summary>Draws the world at <paramref name="dest"/> on the window (or in <paramref name="output"/>); false: it has no 3D view now, nothing was drawn.</summary>
    public bool Draw(Texture2D flat, Rectangle dest, RenderTarget2D output)
    {
        Shown = false;
        if (!_fed || !Wanted || WorldMapArt.Drawn || dest.Width < 64 || dest.Height < 64)
            return false;
        long began = Profiler.Begin();
        if (_picture == null || _picture.IsDisposed || _picture.Width != dest.Width || _picture.Height != dest.Height)
        {
            _picture?.Dispose();
            _picture = new RenderTarget2D(_gd, dest.Width, dest.Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        var e = SettingsStore.General.Effects;
        hd_set((int)Option.Diorama, e.PixelWorld ? 0 : 1);
        hd_set((int)Option.RoundFigures, e.FlatFigures ? 0 : 1);
        hd_set((int)Option.Bloom, !e.PixelWorld || e.DioramaFocus > 0 ? 1 : 0);
        hd_set((int)Option.Daytime, e.DayAndNight ? 1 : 0);
        // (a phone draws it a little less finely unless the player says how)
        int lines = SettingsStore.General.Display.RenderLines;
        hd_set((int)Option.Sharp, lines <= 0 ? OperatingSystem.IsAndroid() ? 75 : 100 : lines >= dest.Height ? 100 : Math.Max(25, lines * 100 / dest.Height));
        int drawn = hd_draw_texture(Number(flat), flat.Width, flat.Height, Number(_picture), dest.Width, dest.Height);
        if (drawn < 0)
        {
            Fail(Marshal.PtrToStringUTF8(hd_error()));
            return false;
        }
        if (_trial > 0 && --_trial == 0)
            TrialOver();
        Profiler.End("world in 3D", began);
        GpuTimes.Mark("world in 3D");
        if (drawn == 0)
            return false;
        Presentation.WindowPicture.Set(_gd, output);
        _gd.Clear(Color.Black);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        _batch.Draw(_picture, dest, null, Color.White, 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);   // (OpenGL's first row is the lowest)
        _batch.End();
        return Shown = true;
    }

    private static uint Number(Texture t) => (uint)(int)s_number.GetValue(t);

    // The library, given the game's data once.
    private bool Open()
    {
        if (_open || _failed)
            return _open;
        try
        {
            if (s_number == null)
                return Fail("this MonoGame keeps its textures' numbers elsewhere");
            if (StoppedBefore())
                return Fail("it stopped the game at the last start");
            Load();
            if (hd_version() != kVersion)
                return Fail("the library is of another version");
            Directory.CreateDirectory(GameFolders.Profile);
            File.WriteAllText(Journal, _again);   // (the library goes on in it)
            fixed (byte* name = System.Text.Encoding.UTF8.GetBytes(Journal + "\0"))
                hd_journal(name);
            _trial = kTrial;
            var data = Assets.Data;
            _data = GCHandle.Alloc(data, GCHandleType.Pinned);
            if (hd_open((byte*)_data.AddrOfPinnedObject(), data.Length) != 0)
                return Fail(Marshal.PtrToStringUTF8(hd_error()));
            return _open = true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return Fail(e.Message);
        }
    }

    private bool Fail(string why)
    {
        (_failed, World3DFeed.On) = (true, false);
        GameLog.Log($"the world in 3D is not to be had: {why}");
        return false;
    }
}
