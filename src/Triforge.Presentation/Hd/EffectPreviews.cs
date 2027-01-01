using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Hd;

/// <summary>
/// The previews shown in the options' help. Each kind has a scene of the game (water, a room lit by torches, the world
/// outdoors, the Lost Woods, the Dark World, a full HUD, a crowd, the world map, the opening's map), made once from the
/// player's own game data by a run of the game of its own, hidden and silent (the program's Host/PreviewScenes), and
/// kept in the player's saves folder (saves/previews): never made with the game, never shared. The options draw it
/// live, with the settings as they are now, and look closely at what the chosen one changes (<see cref="View"/>): a
/// setting changed shows at once. Without a scene (being made, or it could not be) the picture the player's game took
/// while playing (Host/PreviewShots) is shown, else where to play for it. A setting whose preview does not show what it
/// does is a fault: --TF_OPTIONSTOUR looks at every one (Host/DevTools/OptionsTour).
/// </summary>
public static class EffectPreviews
{
    /// <summary>What a picture shows, and where to play for it (null: only its scene shows it).</summary>
    public sealed record Kind(string Name, string Where);

    /// <summary>What the help of a setting shows: a scene, the part of it looked at and whether the game's HUD is in it.</summary>
    /// <param name="Scene">The scene.</param>
    /// <param name="X">The middle of the part shown, across the scene: 0 its left side, 1 its right one.</param>
    /// <param name="Y">The same, down the scene.</param>
    /// <param name="Closer">How much closer than the whole scene (1: all its width).</param>
    /// <param name="Hud">The setting is one of the game's HUD: it is in the picture.</param>
    /// <param name="Rests">The setting is when the HUD shows: out of the picture unless it always does.</param>
    /// <param name="Names">The setting is the map's names: the map they show on.</param>
    /// <param name="Live">Only the scene drawn live shows it, not the picture the player's game took.</param>
    /// <param name="Buttons">The items on L, R and X are in the HUD.</param>
    internal sealed record View(Kind Scene, float X = 0.5f, float Y = 0.5f, float Closer = 1f, bool Hud = false, bool Names = false, bool Live = false, bool Rests = false, bool Buttons = false)
    {
        /// <summary>Nothing to show without its scene.</summary>
        public bool NeedsScene => Live || Scene.Where == null;
    }

    /// <summary>The picture of the water effects; taken near water.</summary>
    public static readonly Kind Water = new("water", Language.Say("Play near water (a lake, a river, the sea) and its picture appears here."));
    /// <summary>The picture of the lights; taken in a room lit by torches.</summary>
    public static readonly Kind Lights = new("lights", Language.Say("Go into a room lit by torches and its picture appears here."));
    /// <summary>The picture of the outdoor effects (cloud shadows, atmosphere, shadows); taken outdoors in the Light World.</summary>
    public static readonly Kind Outdoors = new("outdoors", Language.Say("Play outdoors in the Light World and its picture appears here."));
    /// <summary>The picture of the Dark World's effect; taken outdoors in the Dark World.</summary>
    public static readonly Kind DarkWorld = new("darkworld", Language.Say("Play outdoors in the Dark World and its picture appears here."));
    /// <summary>The picture of the world map; taken while the map is open.</summary>
    public static readonly Kind Map = new("map", Language.Say("Open the world map (X) and its picture appears here."));
    /// <summary>The Lost Woods once clear, where the mist floats.</summary>
    internal static readonly Kind Woods = new("woods", null);
    /// <summary>A sandy room with enemies the game draws no shadow for.</summary>
    internal static readonly Kind Sand = new("sand", null);
    /// <summary>A room of the Ice Palace.</summary>
    internal static readonly Kind Ice = new("ice", null);
    /// <summary>A dark room, lit by Link's lamp.</summary>
    internal static readonly Kind Dark = new("dark", null);
    /// <summary>A house by day, with windows on its walls.</summary>
    internal static readonly Kind House = new("house", null);
    /// <summary>A place with a full HUD: hearts, magic, an item, counters.</summary>
    internal static readonly Kind Hud = new("hud", null);
    /// <summary>More characters side by side than the console draws on a line.</summary>
    internal static readonly Kind Crowd = new("crowd", null);
    /// <summary>The map the opening's story flies over.</summary>
    internal static readonly Kind Story = new("story", null);

    /// <summary>Every kind of picture the player's game takes.</summary>
    public static IReadOnlyList<Kind> All { get; } = new[] { Water, Lights, Outdoors, DarkWorld, Map };

    private static readonly Dictionary<string, View> s_byKey = new()
    {
        ["Quality"] = new(Water), ["GraphicsStyle"] = new(Water), ["EnhWater"] = new(Water), ["EnhWaterSurface"] = new(Water), ["EnhWaterStyle"] = new(Water),
        ["EnhWaterFoam"] = new(Water), ["EnhWaterMist"] = new(Water), ["EnhSkyReflection"] = new(Water),
        ["EnhReflections"] = new(Water, 0.5f, 0.62f, 3), ["EnhWaterGlints"] = new(Water, 0.72f, 0.78f, 3), ["EnhCaustics"] = new(Water, 0.51f, 0.61f, 4),
        ["EnhLights"] = new(Lights), ["EnhAmbience"] = new(Lights), ["LightStrength"] = new(Lights), ["LampReach"] = new(Dark), ["WindowsByDoor"] = new(House, 0.5f, 0.5f, 1.3f), ["EnhGlow"] = new(Lights), ["EnhIce"] = new(Ice, 0.5f, 0.55f, 1.6f), ["Brightness"] = new(Lights),
        ["UhdRelief"] = new(Lights, 0.5f, 0.55f, 2), ["DioramaFocus"] = new(Lights),
        ["EnhCloudShadows"] = new(Outdoors), ["EnhAtmosphere"] = new(Woods), ["NoSpriteLimits"] = new(Crowd, 0.5f, 0.7f, 1.3f),
        ["Filter"] = new(Outdoors, 0.5f, 0.55f, 3, Live: true), ["ScreenEffect"] = new(Outdoors, 0.5f, 0.55f, 3, Live: true),
        ["HudShown"] = new(Hud, Y: 0, Hud: true, Rests: true), ["HudStyle"] = new(Hud, Y: 0, Hud: true), ["HudSize"] = new(Hud, Y: 0, Hud: true), ["HudAtEdges"] = new(Hud, Y: 0, Hud: true),
        ["ShowLRItems"] = new(Hud, 0.28f, 0, 2.2f, Hud: true, Live: true, Buttons: true), ["ShowYLetter"] = new(Hud, 0.3f, 0.02f, 3.8f, Hud: true, Live: true, Buttons: true),
        ["LargeNumbers"] = new(Hud, 0.45f, 0, 2.6f, Hud: true), ["HeartColor"] = new(Hud, 0.76f, 0, 2.6f, Hud: true),
        ["EnhDarkMiasma"] = new(DarkWorld), ["EnhShadows"] = new(Sand, 0.515f, 0.53f, 3),
        ["WorldMap"] = new(Map), ["MapNames"] = new(Map, Names: true), ["EnhancedMode7"] = new(Story, 0.5f, 0.35f, 2),
    };

    /// <summary>The picture a setting shows (its key), null for one with none.</summary>
    public static Kind Of(string key) => ViewOf(key)?.Scene;

    private static readonly View s_heartsLeft = new(Hud, 0, 0, 2.6f, Hud: true);   // the hearts at the left (Parallel Worlds, the options' HUD layout)

    // Parallel Worlds': the bombs and the arrows counted at the foot of the item's box, on the right; another pond
    private static readonly Dictionary<string, View> s_inParallelWorlds = new()
    {
        ["ShowLRItems"] = new(Hud, 1, 0, 2.2f, Hud: true, Live: true, Buttons: true), ["ShowYLetter"] = new(Hud, 1, 0.02f, 3.8f, Hud: true, Live: true, Buttons: true),
        ["LargeNumbers"] = new(Hud, 0.72f, 0, 2.6f, Hud: true), ["HeartColor"] = s_heartsLeft, ["EnhWaterGlints"] = new(Water, 0.84f, 0.17f, 4.5f),
    };

    /// <summary>What the help of a setting shows (its key), null for one with no picture.</summary>
    internal static View ViewOf(string key) =>
        key == null ? null : ParallelWorlds.On && s_inParallelWorlds.TryGetValue(key, out var own) ? own
        : key == "HeartColor" && Ui.HudPlaces.IsStyled ? s_heartsLeft : s_byKey.GetValueOrDefault(key);

    /// <summary>The folder of the pictures (the player's saves).</summary>
    public static string Folder => Path.Combine(SettingsStore.Folder, "saves", "previews");

    /// <summary>The path of a kind's picture: its name with ".png" in <see cref="Folder"/> (the file may not be there yet: <see cref="Taken"/>).</summary>
    public static string File(Kind k) => Path.Combine(Folder, k.Name + ".png");

    /// <summary>The path of a kind's scene: its name with ".tfscene" in <see cref="Folder"/>.</summary>
    public static string SceneFile(Kind k) => Path.Combine(Folder, k.Name + ".tfscene");

    // ---- the live previews: the options ask for one each picture, the program draws it before the screens

    /// <summary>What the program can show for a kind's scene.</summary>
    internal enum SceneState { None, Making, Ready }

    private static View s_asked;
    private static Point s_askedSize;
    private static long s_askedAt = long.MinValue;

    /// <summary>The options' help shows <paramref name="v"/> in a box of that size (asked each picture).</summary>
    internal static void Ask(View v, int width, int height)
    {
        (s_asked, s_askedSize, s_askedAt) = (v, new Point(width, height), Environment.TickCount64);
    }

    /// <summary>What was asked in the last moments (a quarter of a second), or null: the program draws its scene then.</summary>
    internal static View Asked(out Point size)
    {
        size = s_askedSize;
        return Environment.TickCount64 - s_askedAt < 250 ? s_asked : null;
    }

    /// <summary>Set by the program: where a kind's scene is.</summary>
    internal static Func<Kind, SceneState> StateOf = _ => SceneState.None;

    /// <summary>Set by the program: the last picture drawn of a kind's scene (null: none yet).</summary>
    internal static Func<Kind, Texture2D> PictureOf = _ => null;

    /// <summary>The picture is there (taken once, never again).</summary>
    public static bool Taken(Kind k) => k.Where != null && System.IO.File.Exists(File(k));
}
