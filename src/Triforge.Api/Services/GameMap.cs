using Microsoft.Xna.Framework;
using Triforge.Presentation.Hd;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>The maps of the world the player can choose (<see cref="GameMap.Style"/>).</summary>
public enum MapStyle
{
    /// <summary>The game's own.</summary>
    Original,
    /// <summary>The game's own, drawn finer.</summary>
    OriginalHd,
    /// <summary>The world seen from the sky, with its clouds.</summary>
    RealWorld,
    /// <summary>A drawing on an old sheet.</summary>
    Parchment,
}

/// <summary>
/// The game's own map of the world (X outdoors), for a mod's marks on it: whether it is shown, and where
/// a world point shows on it now (zoomed in or out, scrolled), as the game places its crystals' and pendants' marks.
/// Marks in pixel art: <see cref="GraphicsRegistry.DrawScreen(ModImage, int, int, int, int, bool, bool, bool)"/> at <see cref="ScreenPoint"/> while <see cref="IsOpen"/>; marks at
/// the window's size: a drawing of the HUD, at <see cref="PointOn"/> with <see cref="Presence"/> as its opacity. Read only.
/// </summary>
public sealed partial class GameMap
{
    /// <summary>The one GameMap (<c>Game</c> gives it).</summary>
    internal static readonly GameMap Instance = new();

    private GameMap() { }

    /// <summary>The map is on the screen (from its fade in to its fade out).</summary>
    public bool IsOpen => main_module_index == 14 && submodule_index == 7 && overworld_map_state is 4 or 5;

    /// <summary>The world's map is the screen: X's (with its fades in and out) or the flute's, where Link picks where
    /// the bird takes him. Seen from above the clouds: nothing of the weather falls on it.</summary>
    public bool IsShown => main_module_index == 14 && submodule_index is 7 or 0x0a;

    /// <summary>How the Real world map looks now (its night, sky, snow, autumn), set by a mod while it shows.</summary>
    public MapLook Look => MapLook.Instance;

    // ---- the places Link has been to ----

    /// <summary>Link has been to this screen of the overworld (0-63 the Light World, 64-127 the Dark World) in this game
    /// file: a large area counts for its four screens. Kept with the game file.</summary>
    public bool IsExplored(AreaId screen) => Engine.Play.ExploredPlaces.Has((int)screen);

    /// <summary>Counts an area as explored, as if Link had been there (its number as the game gives it: a large
    /// area's top left screen, + 0x40 in the Dark World; its four screens with it).</summary>
    public void Explore(AreaId area) => Engine.Play.ExploredPlaces.Explore((int)area);

    /// <summary>Forgets every place (as a new game file).</summary>
    public void ForgetExplored() => Engine.Play.ExploredPlaces.Forget();

    // The engine keeps them with the game file, mods or not (ExploredPlaces); a state with the mods' data has its own.
    internal void ToFileData() => Modding.ModLoader.CoreFileData.Set("Overworld.Explored", Engine.Play.ExploredPlaces.All);

    internal void FromState()
    {
        if (Modding.ModLoader.CoreFileData.Get<int[]>("Overworld.Explored") is { } list)
            Engine.Play.ExploredPlaces.All = list;
    }

    /// <summary>The Dark World's map is the one shown.</summary>
    public bool IsDarkWorld => (overworld_screen_index & 0x40) != 0 || ModWorldRegistry.Instance.Current?.GameMapAt is (_, _, true);

    /// <summary>Where world point (<paramref name="x"/>, <paramref name="y"/>) (overworld pixels, the same in both
    /// worlds) shows on the map: a point of the game's view; false when it is off the part shown.</summary>
    public bool ScreenPoint(int x, int y, out int sx, out int sy) => Messaging.WorldMap_PointOf(x, y, out sx, out sy);

    // ---- marks drawn over the map at the window's size ----

    /// <summary>
    /// Where world point (<paramref name="x"/>, <paramref name="y"/>) (overworld pixels, the same in both worlds) is in the
    /// window on the picture <paramref name="painter"/> draws over, whichever map the player chose: the game's own, Original HD,
    /// Real world or Parchment, zoomed, moved and tilted as it is now. Null when it is not there (no map, or past its horizon);
    /// a point off the view is out of the window.
    /// <code>
    /// using Triforge.Presentation.Ui;
    ///
    /// Game.Ui.Hud.AddFixed(p =>
    /// {
    ///     var map = Game.World.Map;
    ///     if (map.Presence > 0 &amp;&amp; map.PointOn(p, 2304, 2640) is { } at)   // Link's house
    ///         p.Circle(at, 5, UiTheme.Gold * map.Presence);
    /// });
    /// </code>
    /// </summary>
    public Vector2? PointOn(UiPainter painter, int x, int y)
    {
        System.ArgumentNullException.ThrowIfNull(painter);
        if (WorldMapView.Drawn)
            return WorldMapView.At(x, y) is { } part ? painter.PicturePoint(AsSeen(part)) : null;
        return InOriginal && WorldMapView.Flat(ZeldaRtl.Env.ppu.m7Plane, 0, x, y) is { } at ? painter.GamePoint(MirrorWorld.Map ? 256 - at.X : at.X, at.Y) : null;
    }

    // A point of the map's picture on the screen, and the other way round: the mirrored world's map is mirrored too.
    private static Vector2 AsSeen(Vector2 part) => MirrorWorld.Here ? new Vector2(1 - part.X, part.Y) : part;

    /// <summary>
    /// The world point (overworld pixels, the same in both worlds) under a point of the window, on the map <paramref name="painter"/>
    /// draws over: <see cref="PointOn"/> the other way round, for a pointer or a picture made pixel by pixel. Outside 0 .. 4095 it is
    /// past the world's edges. Null when there is no map there. A shader finds it by itself (<see cref="ShaderStep.Map"/>).
    /// </summary>
    public Vector2? PlaceAt(UiPainter painter, Vector2 at)
    {
        System.ArgumentNullException.ThrowIfNull(painter);
        if (WorldMapView.Drawn)
            return WorldMapView.PlaceAt(AsSeen(painter.PictureOf(at)));
        var flat = painter.GameOf(at);
        return InOriginal ? WorldMapView.Unflat(ZeldaRtl.Env.ppu.m7Plane, 0, MirrorWorld.Map ? new Vector2(256 - flat.X, flat.Y) : flat) : null;
    }

    /// <summary>The map the player chose in the options (World map): the one drawn when it is opened.</summary>
    public MapStyle Style => GameHost.PortAdditions ? (MapStyle)Config.Instance.WorldMap : MapStyle.Original;

    /// <summary>
    /// How much of the sky over the map is to be seen on the picture being drawn, 0 to 1: in Real world it comes before the marks do
    /// (<see cref="Presence"/>), as the camera rises from the place Link is in. The opacity of what a mod draws of a weather. 0 on the
    /// other maps, which have none.
    /// </summary>
    public float SkyPresence => Style == MapStyle.RealWorld ? WorldMapView.SkyShown : 0;

    /// <summary>
    /// How much of the map is to be seen on the picture being drawn, 0 (none) to 1: its fades, and in Real world and Parchment
    /// its camera coming up from the place Link is in and going back down. The opacity of what a mod draws over it.
    /// </summary>
    public float Presence => WorldMapView.Drawn ? WorldMapView.Shown : InOriginal ? ZeldaRtl.Env.ppu.enhFade : 0;

    /// <summary>
    /// How large the map shows the world on the picture being drawn: 1 the game's map of the whole world, 4 its map close on
    /// Link; in Real world and Parchment all between and beyond, as the player zooms (R and L; a little more than 1 there for the
    /// whole world, that fills the view).
    /// </summary>
    public float Zoom => ((overworld_map_flags & 0x7f) == 0 ? 1f : 4f) * (WorldMapView.Drawn ? WorldMapView.Zoom : 1f);

    // The map drawn by the game itself is on the screen (X's or the flute's).
    private static bool InOriginal => ZeldaRtl.XMapShown || ZeldaRtl.FluteMapShown;

    // ---- the map of the panel beside the game ----

    private readonly System.Collections.Generic.List<System.Action<Presentation.Ui.UiPainter, System.Func<float, float, Microsoft.Xna.Framework.Vector2>>> _onPanel = new();

    /// <summary>
    /// Draws on the map of the panel beside the game too (a second screen, or under the picture on a phone held upright): called
    /// each time that map is drawn while it shows the overworld, over the game's own marks and under Link's head. The world
    /// shown is <see cref="IsDarkWorld"/>'s. (ModApi 14.5)
    /// </summary>
    /// <param name="draw">What draws, with the panel's painter and the way from a world point (overworld pixels) to its place
    /// there; what falls outside the map is cut. One that throws is logged and called no more.</param>
    public void DrawOnPanel(System.Action<Presentation.Ui.UiPainter, System.Func<float, float, Microsoft.Xna.Framework.Vector2>> draw)
    {
        System.ArgumentNullException.ThrowIfNull(draw);
        _onPanel.Add(draw);
    }

    internal void PaintPanel(Presentation.Ui.UiPainter p, System.Func<float, float, Microsoft.Xna.Framework.Vector2> place)
    {
        for (int i = _onPanel.Count - 1; i >= 0; i--)
        {
            try { _onPanel[i](p, place); }
            catch (System.Exception ex)
            {
                Modding.ModLog.Write("map", Modding.ModLogLevel.Error, $"a mod's drawing on the panel's map: {ex.Message}", ex.ToString());
                _onPanel.RemoveAt(i);
            }
            p.Alpha = 1;
        }
    }

    // ---- pictures drawn into the map itself ----

    /// <summary>World pixels a pixel of the map's own picture stands for (the map shows the world at 1 / 16).</summary>
    public int Scale => 16;

    private readonly System.Collections.Generic.Dictionary<long, Snes.Ppu.ExtBgTile>[] s_tiles = { new(), new() };

    /// <summary>
    /// A picture made part of the game's map of the world (Light World, or its Dark World side), as if
    /// drawn into it: its top left at world pixel (<paramref name="worldX"/>, <paramref name="worldY"/>), each of its
    /// pixels one pixel of the map's picture (<see cref="Scale"/> world pixels), shown with the map's zoom, scroll and
    /// HD smoothing like the rest of it. Draw it in the map's style (its outlines, its few colors) for it to look the
    /// game's own. Transparent pixels show the map. Any size; placing another picture over it replaces those pixels.
    /// </summary>
    public void SetPicture(int worldX, int worldY, ModImage image, int frame = 0, bool darkWorld = false)
    {
        System.ArgumentNullException.ThrowIfNull(image);
        image.FrameOrigin(frame, out int sx, out int sy);
        var px = image.Pixels;
        var map = s_tiles[darkWorld ? 1 : 0];
        int ox = 128 + worldX / Scale, oy = 128 + worldY / Scale;   // the world on the map's plane: 128-383
        for (int y = 0; y < image.FrameHeight; y++)
            for (int x = 0; x < image.FrameWidth; x++)
            {
                ushort c = px.Pixels[(sy + y) * px.Width + sx + x];
                if ((c & 0x8000) == 0) continue;
                int mx = ox + x, my = oy + y;
                if ((uint)mx >= 1024 || (uint)my >= 1024) continue;
                long key = Snes.Ppu.ExtBgKey(mx >> 3, my >> 3);
                if (!map.TryGetValue(key, out var t)) map[key] = t = new Snes.Ppu.ExtBgTile { Pixels = new ushort[64] };
                t.Pixels[(my & 7) * 8 + (mx & 7)] = c;
            }
    }

    /// <summary>Takes away the pictures' pixels of a rectangle of world pixels (the map shows again).</summary>
    public void ClearPicture(int worldX, int worldY, int width, int height, bool darkWorld = false)
    {
        var map = s_tiles[darkWorld ? 1 : 0];
        int x0 = 128 + worldX / Scale, y0 = 128 + worldY / Scale, x1 = 128 + (worldX + width - 1) / Scale, y1 = 128 + (worldY + height - 1) / Scale;
        for (int my = y0; my <= y1; my++)
            for (int mx = x0; mx <= x1; mx++)
                if (map.TryGetValue(Snes.Ppu.ExtBgKey(mx >> 3, my >> 3), out var t))
                    t.Pixels[(my & 7) * 8 + (mx & 7)] = 0;
    }

    // Before a frame is drawn: the pictures of the map shown (only while the map is on: mode 7 elsewhere is untouched).
    internal void ForDrawing(Snes.Ppu ppu)
    {
        var map = s_tiles[IsDarkWorld ? 1 : 0];
        ppu.m7Tiles = main_module_index == 14 && submodule_index is 7 or 0x0a && map.Count != 0 ? map : null;   // (0x0A: the flute's)
    }
}
