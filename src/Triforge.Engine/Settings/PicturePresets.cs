using System;

namespace Triforge.Engine.Settings;

/// <summary>The ready choices of the picture, the first line of the Video options; Custom: the player's own.</summary>
public enum PicturePreset { Fast, Balanced, Beautiful, Uhd, Custom }

/// <summary>How the three games look, in one line: the pictures they had, drawn anew, with the HD effects, in 3D (a Diorama where the game has one).</summary>
public enum GraphicsStyle { Classic, Modern, ModernHd, Uhd3D }

/// <summary>
/// The picture's settings in one choice: Fast (the game as the console shows it, for a small phone or an old computer), Balanced (the HD
/// effects that cost little), Beautiful (all of them), Uhd (the relief and the depth of a small model too). A preset sets what costs time to draw and nothing else: neither the
/// window, nor the pictures per second, the HUD, the brightness, the water's style... None is kept in the settings: the one in
/// use is told from them (<see cref="Of"/>), so a setting changed by hand makes it Custom by itself.
/// </summary>
public static class PicturePresets
{
    /// <summary>The lines the picture is drawn with at most in Balanced: a phone's screen is small, and so is what draws on it.</summary>
    private static readonly int s_lines = OperatingSystem.IsAndroid() ? 720 : 1080;

    private const string kSmooth = "xbrz";   // the filter the relief is made on

    /// <summary>The preset the settings are.</summary>
    public static PicturePreset Of(EngineSettings s)
    {
        var now = PictureLook.Of(s);
        // (with no effect the lines only count for the world map, whose style is the player's)
        if (With(now, PicturePreset.Fast) with { RenderLines = now.RenderLines, WorldMap = now.WorldMap } == now)
            return PicturePreset.Fast;
        return With(now, PicturePreset.Balanced) == now ? PicturePreset.Balanced
            : With(now, PicturePreset.Beautiful) == now ? PicturePreset.Beautiful
            : With(now, PicturePreset.Uhd) == now ? PicturePreset.Uhd : PicturePreset.Custom;
    }

    /// <summary>There are settings of the player's own to go back to (or they are in use).</summary>
    public static bool HasOwn(EngineSettings s) => s.OwnPicture != null || Of(s) == PicturePreset.Custom;

    /// <summary>Chooses one. The player's own settings are kept as another takes their place; Custom puts them back.</summary>
    public static void Choose(EngineSettings s, PicturePreset p)
    {
        var now = PictureLook.Of(s);
        if (p == PicturePreset.Custom)
        {
            s.OwnPicture?.Give(s);
            return;
        }
        // (Fast takes the filter off, and a phone's drawn map: kept too, when nothing of the player's own is yet)
        if (Of(s) == PicturePreset.Custom || p == PicturePreset.Fast && s.OwnPicture == null
            && (now.Filter != "" || now.ScreenEffect != "" || With(now, p).WorldMap != now.WorldMap && Of(s) != PicturePreset.Fast))
            s.OwnPicture = now;
        if (p == PicturePreset.Uhd)   // (the Diorama comes with it: nobody has to look for it)
            (s.Effects.PixelWorld, s.Effects.World3D) = (false, true);
        With(now, p).Give(s);
    }

    /// <summary>
    /// The game played has pictures drawn anew beside its own (the two NES games, and the remake): Fast shows its own, as the console did,
    /// the others the new ones. A Link to the Past has only its own: nothing of this counts for it.
    /// </summary>
    public static bool NewPictures { get; set; }

    /// <summary>The one of the two NES games that is played has its Diorama (the first).</summary>
    public static bool HasDiorama { get; set; }

    /// <summary>Which of the NES games is played: 1, 2; 0: none, A Link to the Past.</summary>
    public static int NesGame { get; set; }

    /// <summary>The game played has day and night on: each has its own switch.</summary>
    public static bool DayAndNight(EffectSettings e) => NesGame switch { 1 => e.DayAndNightFirst, 2 => e.DayAndNightSecond, _ => e.DayAndNight };
    public static void SetDayAndNight(EffectSettings e, bool on) { if (NesGame == 1) e.DayAndNightFirst = on; else if (NesGame == 2) e.DayAndNightSecond = on; else e.DayAndNight = on; }

    /// <summary>The game played can be shown as a Diorama: A Link to the Past, and the NES game that has one.</summary>
    public static bool CanDiorama => !NewPictures || HasDiorama;

    /// <summary>It is shown so: UHD 3D, where the player did not ask for its pixels.</summary>
    public static bool ShowsDiorama(EngineSettings s) => CanDiorama && s.Effects is { UhdRelief: > 0, PixelWorld: false } e && !(NewPictures ? e.OriginalPictures : !e.World3D);

    /// <summary>The style the settings are.</summary>
    public static GraphicsStyle StyleOf(EngineSettings s)
    {
        var e = s.Effects;
        return Of(s) == PicturePreset.Fast || NewPictures && e.OriginalPictures ? GraphicsStyle.Classic
            : e.UhdRelief > 0 || e.DioramaFocus > 0 ? GraphicsStyle.Uhd3D
            : e.Water || e.Lights || e.CloudShadows || e.Atmosphere || e.SoftShadows || e.DarkMiasma ? GraphicsStyle.ModernHd : GraphicsStyle.Modern;
    }

    /// <summary>Chooses a style: the preset that goes with it; Modern: the new pictures and the finer maps, with none of the effects. The lines the picture is drawn with stay.</summary>
    public static void ChooseStyle(EngineSettings s, GraphicsStyle style)
    {
        var (d, e) = (s.Display, s.Effects);
        int lines = d.RenderLines;
        Choose(s, style switch { GraphicsStyle.Uhd3D => PicturePreset.Uhd, GraphicsStyle.ModernHd => PicturePreset.Beautiful, _ => PicturePreset.Fast });
        d.RenderLines = lines;
        if (style != GraphicsStyle.Modern)
            return;
        (e.OriginalPictures, e.ZoomEffects) = (false, true);
        if (e.WorldMap == WorldMapStyle.Original)
            e.WorldMap = WorldMapStyle.OriginalHd;
    }

    // The look with what a preset asks for; what it says nothing of stays.
    private static PictureLook With(PictureLook now, PicturePreset p)
    {
        if (p == PicturePreset.Fast)
            return now with
            {
                Water = false, Lights = false, CloudShadows = false, DarkMiasma = false, Atmosphere = false, SoftShadows = false, Ice = false, Glow = SoftGlow.Off, ZoomEffects = false,
                UhdRelief = 0, DioramaFocus = 0, OriginalPictures = NewPictures,
                Filter = "", ScreenEffect = "",
                // (the drawn world maps: a computer makes them with ease, a small phone does not: the console's own there)
                WorldMap = OperatingSystem.IsAndroid() && now.WorldMap != WorldMapStyle.OriginalHd ? WorldMapStyle.Original : now.WorldMap,
                RenderLines = OperatingSystem.IsAndroid() ? Lines(now) : now.RenderLines,
            };
        bool relief = p == PicturePreset.Uhd;
        bool all = p is PicturePreset.Beautiful or PicturePreset.Uhd;
        return now with
        {
            Water = true, WaterSurface = true, WaterFoam = true, Reflections = true, Lights = true, CloudShadows = true, Atmosphere = true, SoftShadows = true,
            SkyReflection = all, WaterGlints = all, WaterMist = all, Caustics = all, Ambience = all, Ice = all, DarkMiasma = all, ZoomEffects = all,
            UhdRelief = relief ? 3 : 0, DioramaFocus = relief ? 3 : 0, OriginalPictures = false,
            Filter = relief ? kSmooth : now.UhdRelief > 0 && now.Filter == kSmooth ? "" : now.Filter,   // (the smoothing comes and goes with the relief)
            WorldMap = now.WorldMap is WorldMapStyle.Original or WorldMapStyle.OriginalHd ? WorldMapStyle.RealWorld : now.WorldMap,
            RenderLines = all ? (now.RenderLines >= 1440 ? now.RenderLines : 0) : Lines(now),
        };
    }

    private static int Lines(PictureLook now) => now.RenderLines > 0 && now.RenderLines <= s_lines ? now.RenderLines : s_lines;
}

/// <summary>What the presets set: a look of the picture, kept for the player's own.</summary>
public sealed record PictureLook
{
    public bool Water { get; init; }
    public bool WaterSurface { get; init; }
    public bool WaterFoam { get; init; }
    public bool WaterMist { get; init; }
    public bool Reflections { get; init; }
    public bool SkyReflection { get; init; }
    public bool WaterGlints { get; init; }
    public bool Caustics { get; init; }
    public bool Lights { get; init; }
    public bool Ambience { get; init; }
    public bool CloudShadows { get; init; }
    public bool DarkMiasma { get; init; }
    public bool Atmosphere { get; init; }
    public bool SoftShadows { get; init; }
    public bool Ice { get; init; }
    public SoftGlow Glow { get; init; }
    public bool ZoomEffects { get; init; }
    public int UhdRelief { get; init; }
    public int DioramaFocus { get; init; }
    public bool OriginalPictures { get; init; }
    public WorldMapStyle WorldMap { get; init; }
    public int RenderLines { get; init; }
    public string Filter { get; init; } = "";
    public string ScreenEffect { get; init; } = "";

    public static PictureLook Of(EngineSettings s)
    {
        var (d, e) = (s.Display, s.Effects);
        return new PictureLook
        {
            Water = e.Water, WaterSurface = e.WaterSurface, WaterFoam = e.WaterFoam, WaterMist = e.WaterMist, Reflections = e.Reflections,
            SkyReflection = e.SkyReflection, WaterGlints = e.WaterGlints, Caustics = e.Caustics, Lights = e.Lights, Ambience = e.Ambience,
            CloudShadows = e.CloudShadows, DarkMiasma = e.DarkMiasma, Atmosphere = e.Atmosphere, SoftShadows = e.SoftShadows, Ice = e.Ice, Glow = e.Glow,
            ZoomEffects = e.ZoomEffects, UhdRelief = e.UhdRelief, DioramaFocus = e.DioramaFocus, WorldMap = e.WorldMap,
            OriginalPictures = PicturePresets.NewPictures && e.OriginalPictures,
            RenderLines = d.RenderLines, Filter = d.Filter ?? "", ScreenEffect = d.ScreenEffect ?? "",
        };
    }

    public void Give(EngineSettings s)
    {
        var (d, e) = (s.Display, s.Effects);
        (e.Water, e.WaterSurface, e.WaterFoam, e.WaterMist, e.Reflections) = (Water, WaterSurface, WaterFoam, WaterMist, Reflections);
        (e.SkyReflection, e.WaterGlints, e.Caustics, e.Lights, e.Ambience) = (SkyReflection, WaterGlints, Caustics, Lights, Ambience);
        (e.CloudShadows, e.DarkMiasma, e.Atmosphere, e.SoftShadows, e.Ice, e.Glow) = (CloudShadows, DarkMiasma, Atmosphere, SoftShadows, Ice, Glow);
        (e.ZoomEffects, e.UhdRelief, e.DioramaFocus, e.WorldMap) = (ZoomEffects, UhdRelief, DioramaFocus, WorldMap);
        (d.RenderLines, d.Filter, d.ScreenEffect) = (RenderLines, Filter, ScreenEffect);
        if (PicturePresets.NewPictures)
            e.OriginalPictures = OriginalPictures;
    }
}
