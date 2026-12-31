using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Host.DevTools;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;
using Triforge.Presentation;
using Triforge.Presentation.Hd;

namespace Triforge.Host.Rendering;

/// <summary>
/// The PPU's picture into a texture: drawn again only when a game frame ran since the last one (with a high FPS limit
/// the same picture is shown again), or for each in-between picture with motion smoothing; then the HD passes' data.
/// </summary>
public sealed class FrameRenderer
{
    private readonly GraphicsDevice _gd;
    private readonly HdLayers _hd;
    private readonly Screenshots _screenshots = new();
    private byte[] _pixelBuffer;
    private bool _needRender = true;
    private int _picturesThisFrame;

    public FrameRenderer(GraphicsDevice gd, HdLayers hd)
    {
        _gd = gd;
        _hd = hd;
        Hud = new HudLayer(gd);
    }

    /// <summary>The picture's HUD, when it is at another size than the game's: not in <see cref="Picture"/>, to be drawn over it.</summary>
    public HudLayer Hud { get; }

    /// <summary>The game's picture, at the PPU's scale (4 with the HD mode 7).</summary>
    public Texture2D Picture => _pictures.Now;
    private readonly TextureRing _pictures = new();

    /// <summary>The texture at its first size (before the first frame).</summary>
    public void Create(int snesWidth, int snesHeight, int renderFlags)
    {
        int renderScale = (renderFlags & Snes.Ppu.kPpuRenderFlags_4x4Mode7) != 0 ? 4 : 1;
        _pictures.Next(_gd, snesWidth * renderScale, snesHeight * renderScale);
    }

    /// <summary>The picture must be drawn again (a game frame ran, a setting changed).</summary>
    public void Invalidate() => _needRender = true;

    /// <summary>A game frame ran: its first picture comes next.</summary>
    public void NewGameFrame() => _picturesThisFrame = 0;

    /// <summary>
    /// The picture of the game's current state. <paramref name="gameFrames"/>: how far the clock is toward the next
    /// game frame (motion smoothing draws the picture part of the way there).
    /// </summary>
    public void Render(int snesWidth, int snesHeight, int renderFlags, uint frame, double gameFrames)
    {
        int renderScale = ZeldaRtl.GetCurrentRenderScale(renderFlags);
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu.Grown && !Lens.Wanted)
            ppu.Shrink();   // (a map, another screen: at the player's own size)
        // a mod's camera farther away: more of the world than the player's picture has, shown smaller (Lens)
        int ownWidth = snesWidth, ownHeight = snesHeight;
        if (ppu.Grown)
            (snesWidth, snesHeight) = (256 + 2 * ppu.extraLeftRight, 224 + ppu.extraBottomMax);
        int w = snesWidth * renderScale;
        int h = snesHeight * renderScale;

        if (Picture.Width != w || Picture.Height != h || _hd.Incomplete)
            _needRender = true;

        if (!_needRender)
            return;
        _needRender = false;

        if (_pixelBuffer == null || _pixelBuffer.Length != w * h * 4)
            _pixelBuffer = new byte[w * h * 4];   // kept from frame to frame (no 1 MB to collect each frame)
        byte[] pixelBuffer = _pixelBuffer;
        Array.Clear(pixelBuffer);   // as a new one: what the PPU leaves undrawn stays black
        long pt = Profiler.Begin();
        WorldMapArt.Warm(_gd);   // the HD world map made ahead, a little each picture
        WorldMapArt.Prepare(_gd, frame + Math.Clamp(gameFrames, 0, 1));   // the real world on the HD world map
        _hd.Choose();   // (once it is known whether this picture is the map or the world)
        ZeldaRtl.MoveView();   // (where the game is, not where a smoothed picture stands)
        // motion smoothing: the picture part of the way from the last frame to this one
        bool smooth = MotionSmoothing.Apply(MotionSmoothing.Enabled ? Math.Clamp(gameFrames, 0, 1) : 1);
        double part = smooth ? Math.Clamp(gameFrames, 0, 1) : 1;
        ZeldaRtl.RepeatPicture = _picturesThisFrame++ > 0;
        try { ZeldaRtl.DrawPpuFrame(pixelBuffer, w * 4, renderFlags); }
        finally { if (smooth) MotionSmoothing.Restore(); ZeldaRtl.RepeatPicture = false; }
        if (_hd.OtherWorld)
            WorldView.Current?.Read(frame);
        Hud.Take(ZeldaRtl.Env.ppu);
        if (!_hd.IsPreview)
            Lens.Take(ppu.hudApart, ownWidth, ownHeight, part);
        if (ZeldaRtl.Env.ppu.m7Overlay)
            WorldMapArt.FindMarks(pixelBuffer, w * 4, w, h);   // the game's marks on the HD map, each kept its own size
        Screenshots.SmoothDump(frame, _picturesThisFrame, w, h, (buf, part) =>
        {
            bool sm = MotionSmoothing.Apply(part);
            ZeldaRtl.RepeatPicture = true;
            try { ZeldaRtl.DrawPpuFrame(buf, w * 4, renderFlags); }
            finally { if (sm) MotionSmoothing.Restore(); ZeldaRtl.RepeatPicture = false; }
        });
        Profiler.End("PPU picture", pt);

        if (ZeldaRtl.DungeonMapShown && MirrorWorld.Here)
            MirrorRooms(MemoryMarshal.Cast<byte, uint>(pixelBuffer), w, h, (snesWidth - 256) / 2, renderScale);

        _hd.Build(pixelBuffer, w * 4, renderScale, snesHeight, frame, _picturesThisFrame == 1);
        _screenshots.OnPicture(pixelBuffer, w, h, frame);

        // BGR0 to RGB0 (MonoGame's SurfaceFormat.Color is RGBA in byte order): blue and red swapped, a whole pixel
        // at a time
        var px32 = MemoryMarshal.Cast<byte, uint>(pixelBuffer);
        var many = MemoryMarshal.Cast<uint, Vector<uint>>(px32);
        for (int i = 0; i < many.Length; i++)
        {
            var v = many[i];
            many[i] = v & new Vector<uint>(0xff00ff00u) | v >> 16 & new Vector<uint>(0xffu) | (v & new Vector<uint>(0xffu)) << 16;
        }
        for (int i = many.Length * Vector<uint>.Count; i < px32.Length; i++)
        {
            uint v = px32[i];
            px32[i] = (v & 0xff00ff00u) | (v >> 16 & 0xffu) | (v & 0xffu) << 16;
        }

        long ps = Profiler.Begin();
        _pictures.Next(_gd, w, h).Send(pixelBuffer);
        Profiler.End("picture upload", ps);
        GpuTimes.Mark("picture upload");
        _hd.Prepare(Picture, renderScale);
    }

    // A mirrored dungeon's map: its rooms turned around in their frame, the floors' names beside them as ever.
    private static void MirrorRooms(Span<uint> picture, int width, int height, int side, int scale)
    {
        const int kLeft = 138, kRight = 230;   // the rooms' frame on the map's screen
        for (int y = 0; y < height; y++)
            picture.Slice(y * width + (side + kLeft) * scale, (kRight - kLeft) * scale).Reverse();
    }
}
