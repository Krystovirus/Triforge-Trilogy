using System;
using Triforge.Modding;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// How an actor looks, drawn in the game's place each frame: the game still runs it (its behavior, its body, its
/// hurts), only its picture is the look's. Put on a type (<see cref="ActorType.Look"/>: every Octorok) or on one
/// actor (<see cref="Actor.Look"/>); sprites (the game's and the mods') and ancillas.
/// For a sprite the look shows while it is active, carried, stunned, and blinking while it dies; falling into a hole,
/// drowning, burning and the like stay the game's.
/// </summary>
public interface ILook
{
    /// <summary>Draws the actor this frame; <paramref name="priority"/> is the one the game drew it with (0-3).</summary>
    void Draw(Actor actor, int priority);
}

/// <summary>
/// A look from a picture: its frames played in turn (or the one asked by <see cref="FrameOf"/>), drawn at the
/// actor's place (the top left of its 16 x 16 body, raised by its height), mirrored when it faces left if asked.
/// <code>
/// var slime = ModImage.Load(ctx.PathOf("Content/slime.png"), 16, 16);
/// Game.Enemies[EnemyId.Octorok].Look = new Look(slime) { FrameTime = 10, MirrorWhenFacingLeft = true };
/// </code>
/// </summary>
public class Look : ILook
{
    /// <summary>A look drawing the picture, frame 0, on the actor's place.</summary>
    public Look(ModImage image) => Image = image ?? throw new ArgumentNullException(nameof(image));

    /// <summary>The picture, cut in frames (<see cref="ModImage.Load"/>'s frame size).</summary>
    public ModImage Image { get; set; }

    /// <summary>The frames played in turn (null: all of the picture's, in order).</summary>
    public int[] Frames { get; set; }

    /// <summary>Game frames each frame of the picture shows (60 a second).</summary>
    public int FrameTime { get; set; } = 8;

    /// <summary>The frame to show for an actor (instead of playing <see cref="Frames"/>): by its state, its facing...</summary>
    public Func<Actor, int> FrameOf { get; set; }

    /// <summary>Where the picture's top left is from the actor's place, in pixels.</summary>
    public int OffsetX { get; set; }
    /// <summary>Where the picture's top left is from the actor's place, y.</summary>
    public int OffsetY { get; set; }

    /// <summary>The picture faces right: mirrored when the actor faces left.</summary>
    public bool MirrorWhenFacingLeft { get; set; }

    /// <summary>A shadow under it (the game's small one) while it is above the ground.</summary>
    public bool Shadow { get; set; }

    /// <summary>Draws the picture's frame for this game frame at the actor's place (moved by the offsets, raised by its height), with the small shadow and the mirroring when asked. Nothing when <see cref="Image"/> is null.</summary>
    public virtual void Draw(Actor actor, int priority)
    {
        if (Image == null)
            return;
        int frame;
        if (FrameOf != null)
            frame = FrameOf(actor);
        else
        {
            int count = Frames?.Length ?? Image.FrameCount;
            int n = count == 0 ? 0 : frame_counter / Math.Max(1, FrameTime) % count;
            frame = Frames != null ? Frames[n] : n;
        }
        DrawFrame(actor, priority, frame, OffsetX, OffsetY, MirrorWhenFacingLeft && actor.Facing == Facing.Left);
    }

    private protected void DrawFrame(Actor actor, int priority, int frame, int x, int y, bool mirrored)
    {
        if (Shadow && actor.Z > 0)
            GraphicsRegistry.Instance.DrawWorld(Shadow_, 0, actor.X + 2, actor.Y + 10, priority);
        if(Image.Pixels.Alpha!=null)
            GraphicsRegistry.Instance.DrawWorld(Image,frame,actor.X+x,actor.Y+y-actor.Z,new PictureStyle{Priority=priority,FlipX=mirrored});
        else GraphicsRegistry.Instance.DrawWorld(Image, frame, actor.X + x, actor.Y + y - actor.Z, priority, mirrored);
    }

    // the game's small shadow, as the mods' sprites draw it
    private static ModImage s_shadow;
    private static ModImage Shadow_ => s_shadow ??= MakeShadow();

    private static ModImage MakeShadow()
    {
        const int w = 12, h = 6;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double dx = (x + 0.5 - w / 2.0) / (w / 2.0), dy = (y + 0.5 - h / 2.0) / (h / 2.0);
                if (dx * dx + dy * dy <= 1)
                    px[y * w + x] = 0x80000000;
            }
        return new ModImage(w, h, px);
    }
}

/// <summary>
/// A look that keeps the game's own picture of the actor, its colors changed: each piece the game drew this frame
/// (its tiles and colors as the player's game has them, flips, size, place) drawn again with every color through
/// <see cref="Color"/>. For a kind of arrow, bomb or monster told apart by its colors only, with nothing of the
/// game's pictures in the mod.
/// <code>
/// // frost arrows: the fletching and the tip icy blue, the shaft as it is
/// Game.Ancillas[AncillaId.Arrow].Look = new Recolor(c => Recolor.Blue(c) > Recolor.Red(c) + 40 ? 0xfff8d8a8 : c);
/// </code>
/// </summary>
public sealed class Recolor : ILook
{
    /// <summary>A look changing each color (0xAABBGGRR, alpha 255) of the game's picture into the one returned.</summary>
    public Recolor(Func<uint, uint> color) => Color = color ?? throw new ArgumentNullException(nameof(color));

    /// <summary>The colors' change (0xAABBGGRR in, 0xAABBGGRR out; a color with alpha 0 is not drawn).</summary>
    public Func<uint, uint> Color { get; }

    /// <summary>
    /// Changes the pieces too, each before it is drawn: moved, turned, or null to leave it out
    /// (<see cref="GraphicsRegistry.DrawGamePicture(Func{GamePiece, GamePiece?})"/>). Null: they stay where the game drew them.
    /// </summary>
    public Func<GamePiece, GamePiece?> Piece { get; set; }

    /// <summary>A color's red, 0-255.</summary>
    public static int Red(uint c) => (int)(c & 0xff);
    /// <summary>A color's green, 0-255.</summary>
    public static int Green(uint c) => (int)(c >> 8 & 0xff);
    /// <summary>A color's blue, 0-255.</summary>
    public static int Blue(uint c) => (int)(c >> 16 & 0xff);
    /// <summary>A color (0xAABBGGRR, opaque) from its red, green and blue.</summary>
    public static uint Rgb(int r, int g, int b) => 0xff000000u | (uint)Math.Clamp(b, 0, 255) << 16 | (uint)Math.Clamp(g, 0, 255) << 8 | (uint)Math.Clamp(r, 0, 255);

    // the pieces already recolored, by their graphics and their colors
    private readonly System.Collections.Generic.Dictionary<ulong, ModImage> _cache = new();

    /// <summary>Draws the pieces the game drew for the actor this frame, each color passed through <see cref="Color"/>.</summary>
    public void Draw(Actor actor, int priority)
    {
        GraphicsRegistry.Instance.DrawPieces(Piece == null ? LookRunner.Pieces : LookRunner.Changed(Piece), p =>
        {
            int pal = p.Attr >> 1 & 7;
            ulong key = GraphicsRegistry.CharsKey(p.Char, p.Size, pal);
            if (!_cache.TryGetValue(key, out var img))
            {
                if (_cache.Count > 512)
                    _cache.Clear();
                img = GraphicsRegistry.Instance.SpriteChars(p.Char, p.Size, pal).Recolor(c => c >> 24 == 0 ? c : Color(c));
                _cache[key] = img;
            }
            return img;
        });
    }
}

/// <summary>
/// One of the squares the game's picture of an actor is made of (<see cref="GraphicsRegistry.GamePieces"/>): the console draws a character
/// with a few squares of 8 or 16 pixels. Changed with <c>with</c>.
/// <code>
/// // Agahnim without his shadow
/// Game.Bosses[BossId.Agahnim].Look = new Recolor(c =&gt; c) { Piece = piece =&gt; piece.Tile == 0x6c ? null : piece };
/// </code>
/// </summary>
public readonly record struct GamePiece
{
    internal GamePiece(LookRunner.Piece p) =>
        (X, Y, Tile, Size, Palette, Priority, FlipX, FlipY) = (p.X, p.Y, p.Char, p.Size, p.Attr >> 1 & 7, p.Attr >> 4 & 3, (p.Attr & 0x40) != 0, (p.Attr & 0x80) != 0);

    internal LookRunner.Piece AsDrawn() =>
        new(X, Y, Tile & 0x1ff, Tile >> 8 & 1 | (Palette & 7) << 1 | (Priority & 3) << 4 | (FlipX ? 0x40 : 0) | (FlipY ? 0x80 : 0), Size);

    /// <summary>Its left side, pixels from the left of the game's view.</summary>
    public int X { get; init; }

    /// <summary>Its top, pixels from the top of the game's view.</summary>
    public int Y { get; init; }

    /// <summary>Its first tile in the sprites' graphics loaded, 0-511 (<see cref="GraphicsRegistry.SpriteChars"/>).</summary>
    public int Tile { get; init; }

    /// <summary>Its width and height: 8 or 16 pixels.</summary>
    public int Size { get; }

    /// <summary>Its colors: one of the eight sprite palettes, 0-7.</summary>
    public int Palette { get; init; }

    /// <summary>In front of what (0-3, as <see cref="GraphicsRegistry.DrawWorld(ModImage, int, int, int, int, bool, bool, bool)"/>).</summary>
    public int Priority { get; init; }

    /// <summary>Turned left to right.</summary>
    public bool FlipX { get; init; }

    /// <summary>Upside down.</summary>
    public bool FlipY { get; init; }
}

/// <summary>Puts the looks in the game's place: what the game drew of the actor hidden, the look drawn.</summary>
internal static class LookRunner
{
    private static bool s_installed;
    private static readonly byte[] s_oam = new byte[0x220];
    private static int s_watching = -1;

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        ModHost.Enemies.LookWatches = k => ActorTable.At(k) is { } a && (a.ActiveLook != null || a.IsScaled || a.HasMaterial || TraitRunner.Colors(k)
            || ArrowFlightLook.For(a as Sprite) != null || MapEventRunner.Instance.WalkOf(a as Sprite) != null || MapEventRunner.Instance.ActorCueColor(a) != null);
        ModHost.Enemies.LookDrawn = SpriteDrawn;
        ModHost.Items.AncillaBeforeDraw = AncillaDrawing;
        ModHost.Items.AncillaAfterDraw = AncillaDrawn;
        ModSpriteRunner.Instance.DrawOverride = DrawsModSprite;
        ModHost.Enemies.SpriteHitBoxScale = k => ActorTable.At(k) is { IsScaled: true } a ? (int)Math.Round(a.ActiveScale * 1000) : 1000;
    }

    /// <summary>The graphics and the colors of its own the actor being drawn has (out of its place, of another area, given by a mod); null: those loaded.</summary>
    internal static Triforge.Snes.Ppu.AreaBank Bank { get; private set; }
    /// <summary>...its colors, by palette.</summary>
    internal static ushort[][] Colors { get; private set; }

    private static void SpriteDrawn(int k, byte[] before)
    {
        var a = ActorTable.At(k);
        if (a == null)
            return;
        var look = a.ActiveLook ?? ArrowFlightLook.For(a as Sprite);
        if (a is Sprite {IsActive:true, IsHit:false} controlled && MapEventRunner.Instance.WalkOf(controlled) is {} walk && walk.CanDraw(look)) look=walk;
        bool scaled = a.IsScaled, painted = TraitRunner.Colors(k) && a.State is (SpriteState)6 or (SpriteState)9 or (SpriteState)10 or (SpriteState)11;   // (not its flames, its splash)
        int st = (int)a.State;
        var cue = st is 9 or 10 or 11 ? MapEventRunner.Instance.ActorCueColor(a) : null;
        // Mod sprites submit their pictures directly. DrawsModSprite already colored those pictures.
        if ((cue != null || a.HasMaterial) && a is Sprite { ModType: not null, IsActive: true }) return;
        if (look == null && !scaled && !painted && cue == null && !a.HasMaterial)
            return;
        if (st is not (6 or 9 or 10 or 11) && look != null && !scaled && !painted && !a.HasMaterial)
            return;
        if (look != null && st is not (6 or 9 or 10 or 11))
            look = null;   // falling, drowning, burning: the game's picture (at its size)
        int priority = Hide(before);
        if (st == 6 && (frame_counter & 2) != 0 && look != null)
            return;   // dying: it blinks (the game's own picture blinks by itself)
        int mark = GraphicsRegistry.Instance.QueueMark;
        (Bank, Colors) = (Triforge.ZeldaGame.Sprite.BankOf(k), ModHost.Enemies.ColorsOf(k));
        try { Draw(a, look, priority, AreBlended()); }
        finally { (Bank, Colors) = (null, null); }
        if (painted)
            TraitRunner.Paint(k, mark);
        if (cue != null)
            GraphicsRegistry.Instance.RecolorSince(mark, cue);
        if (scaled)
            ScaleDrawn(a, mark);
        if(a.HasMaterial) GraphicsRegistry.Instance.MaterialSince(mark,a.ActiveMaterial,frame_counter);
    }

    // A mod's sprite: its look (instead of its own Draw), or its own Draw at its size. True: drawn here.
    private static bool DrawsModSprite(int k)
    {
        if (ActorTable.At(k) is not { } a)
            return false;
        bool painted = TraitRunner.Colors(k);
        var cue = MapEventRunner.Instance.ActorCueColor(a);
        if (!a.IsScaled && !painted && cue == null && !a.HasMaterial)
            return a.ActiveLook != null;
        int mark = GraphicsRegistry.Instance.QueueMark;
        Pieces.Clear(); // a mod owns its draw; never reuse another actor's OAM pieces
        if (a.ActiveLook is { } look)
            Draw(a, look, 2, (sprite_oam_flags[k] & 8) != 0);
        else if (a is Sprite s && s.ModType is { } type)
        {
            try { type.Draw(s); }
            catch (Exception ex) { ModLog.Error(type.Mod, $"{type.FullId}.Draw", ex); }
        }
        if (painted)
            TraitRunner.Paint(k, mark);
        if (cue != null)
            GraphicsRegistry.Instance.RecolorSince(mark, cue);
        if (a.IsScaled)
            ScaleDrawn(a, mark);
        if(a.HasMaterial) GraphicsRegistry.Instance.MaterialSince(mark,a.ActiveMaterial,frame_counter);
        return true;
    }

    // What was drawn of an actor since mark, at its size around its feet (the bottom middle of its 16 x 16 body).
    private static void ScaleDrawn(Actor a, int mark) =>
        GraphicsRegistry.Instance.ScaleSince(mark, a.ActiveScale, a.X + 8 - Triforge.ZeldaGame.FarObjects.ViewX, a.Y + 16 - Triforge.ZeldaGame.FarObjects.ViewY);

    private static void AncillaDrawing(int k)
    {
        s_watching = -1;
        if (AncillaTable.At(k) is not { } a || a.ActiveLook == null && !a.IsScaled && !a.HasMaterial)
            return;
        Array.Copy(g_ram, Triforge.ZeldaGame.Oam.oam_buf, s_oam, 0, s_oam.Length);
        s_watching = k;
    }

    private static void AncillaDrawn(int k)
    {
        if (s_watching != k)
            return;
        s_watching = -1;
        if (AncillaTable.At(k) is not { } a || a.ActiveLook == null && !a.IsScaled && !a.HasMaterial)
            return;
        int priority = Hide(s_oam);
        int mark = GraphicsRegistry.Instance.QueueMark;
        Draw(a, a.ActiveLook, priority, AreBlended());
        if (a.IsScaled)
            ScaleDrawn(a, mark);
        if(a.HasMaterial) GraphicsRegistry.Instance.MaterialSince(mark,a.ActiveMaterial,frame_counter);
    }

    /// <summary>One OAM entry the game drew of the actor being drawn: its place on the screen, char, attributes, size.</summary>
    internal readonly record struct Piece(int X, int Y, int Char, int Attr, int Size);

    /// <summary>The pieces the game drew of the actor whose look is drawn now (for <see cref="Recolor"/>).</summary>
    internal static readonly System.Collections.Generic.List<Piece> Pieces = new();

    /// <summary>
    /// The look drawn now stands for a picture of the game's that the rain, the mist and the darkness are blended with: the console's color math
    /// takes the sprites of palettes 4-7 alone. The pictures of the look are blended alike.
    /// </summary>
    internal static bool Blended { get; private set; }

    // Most of the actor's pieces are of those palettes (its shadow left out).
    private static bool AreBlended()
    {
        int with = 0, without = 0;
        foreach (var p in Pieces)
            if (p.Char is not (0x6c or 0x38) || (p.Attr & 0x0e) != 0x08)
                _ = (p.Attr & 8) != 0 ? with++ : without++;
        return with > without;
    }

    /// <summary>These pieces after a mod's change (null: left out).</summary>
    internal static System.Collections.Generic.List<Piece> Changed(Func<GamePiece, GamePiece?> change)
    {
        var changed = new System.Collections.Generic.List<Piece>(Pieces.Count);
        foreach (var p in Pieces)
            if (change(new GamePiece(p)) is { } to)
                changed.Add(to.AsDrawn());
        return changed;
    }

    // The OAM entries the actor has drawn (no longer as in `before`) hidden, and noted; the priority of the first.
    private static int Hide(byte[] before)
    {
        Pieces.Clear();
        int priority = -1;
        for (int i = 0; i < 0x200; i += 4)
        {
            int at = Triforge.ZeldaGame.Oam.oam_buf + i;
            if (g_ram[at] == before[i] && g_ram[at + 1] == before[i + 1] && g_ram[at + 2] == before[i + 2] && g_ram[at + 3] == before[i + 3])
                continue;
            if (g_ram[at + 1] == 0xf0)
                continue;
            if (priority < 0)
                priority = g_ram[at + 3] >> 4 & 3;
            int ext = g_ram[0xa20 + (i >> 2)];
            int x = g_ram[at] | (ext & 1) << 8, y = g_ram[at + 1];
            Pieces.Add(new Piece(Triforge.ZeldaGame.Oam.ShownX(i >> 2, x) + Triforge.ZeldaGame.FarObjects.Off.X, (y >= 0xe0 ? y - 256 : y) + Triforge.ZeldaGame.FarObjects.Off.Y, g_ram[at + 2] | (g_ram[at + 3] & 1) << 8, g_ram[at + 3], (ext & 2) != 0 ? 16 : 8));
            g_ram[at + 1] = 0xf0;
        }
        return priority < 0 ? 2 : priority;
    }

    // its look, or the game's own picture of it (none: drawn again at another size)
    private static void Draw(Actor a, ILook look, int priority, bool blended)
    {
        if (look == null)
        {
            if(a.HasMaterial)GraphicsRegistry.Instance.DrawCapturedGamePicture();
            else GraphicsRegistry.Instance.DrawGamePicture();
            return;
        }
        Blended = blended;
        int mark=GraphicsRegistry.Instance.QueueMark;
        try { look.Draw(a, priority); }
        catch (Exception ex)
        {
            ModLog.Error(null, $"api: look {look.GetType().Name} of {a}: taken away, the game's picture instead", ex);
            if (a.Look == look)
                a.Look = null;
            else if (a.Type?.Look == look)
                a.Type.Look = null;
            GraphicsRegistry.Instance.DiscardSince(mark);
            if(a is not Sprite{ModType:not null})
            {
                if(a.HasMaterial) GraphicsRegistry.Instance.DrawCapturedGamePicture();
                else GraphicsRegistry.Instance.DrawGamePicture();
            }
        }
        Blended = false;
    }
}
