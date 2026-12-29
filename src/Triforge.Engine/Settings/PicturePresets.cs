using System;

namespace Triforge.Engine.Settings;

/// <summary>The ready choices of the picture, the first line of the Video options; Custom: the player's own.</summary>
public enum PicturePreset { Fast, Balanced, Beautiful, UhdDiorama, Custom }

/// <summary>Unified single-line graphics style preset across all three games.</summary>
public enum GraphicsStyle { Classic, Modern, ModernHd, Uhd3D }

/// <summary>
/// The picture's settings in one choice: Fast (the game as the console shows it, for a small phone or an old computer), Balanced (the HD
/// effects that cost little), Beautiful (all of them). A preset sets what costs time to draw and nothing else: neither the
/// window, nor the pictures per second, the HUD, the brightness, the water's style... None is kept in the settings: the one in
/// use is told from them (<see cref="Of"/>), so a setting changed by hand makes it Custom by itself.
/// </summary>
public static class PicturePresets
{
    /// <summary>The lines the picture is drawn with at most in Balanced: a phone's screen is small, and so is what draws on it.</summary>
    private static readonly int s_lines = OperatingSystem.IsAndroid() ? 720 : 1080;

    /// <summary>The preset the settings are.</summary>
    public static PicturePreset Of(EngineSettings s)
    {
        var now = PictureLook.Of(s);
        // (with no effect the lines only count for the world map)
        if (With(now, PicturePreset.Fast) with { RenderLines = now.RenderLines } == now)
            return PicturePreset.Fast;
        return With(now, PicturePreset.Balanced) == now ? PicturePreset.Balanced
            : With(now, PicturePreset.Beautiful) == now ? PicturePreset.Beautiful
            : With(now, PicturePreset.UhdDiorama) == now ? PicturePreset.UhdDiorama : PicturePreset.Custom;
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
        // (Fast takes the filter off: kept too, when nothing of the player's own is yet)
        if (Of(s) == PicturePreset.Custom || p == PicturePreset.Fast && s.OwnPicture == null && (now.Filter != "" || now.ScreenEffect != ""))
            s.OwnPicture = now;
        With(now, p).Give(s);
    }

    /// <summary>Classifies the current profile settings into Classic / Modern / Modern HD / UHD 3D.</summary>
    public static GraphicsStyle StyleOf(EngineSettings s)
    {
        var e = s.Effects;
        if (e.OriginalPictures)
            return GraphicsStyle.Classic;
        if (e.UhdRelief > 0 || e.DioramaFocus >= 2)
            return GraphicsStyle.Uhd3D;
        if (e.Water || e.Lights || e.CloudShadows || e.Atmosphere || e.SoftShadows || e.DarkMiasma)
            return GraphicsStyle.ModernHd;
        return GraphicsStyle.Modern;
    }

    /// <summary>Applies a unified Classic / Modern / Modern HD / UHD 3D graphics style without altering RenderLines.</summary>
    public static void ApplyStyle(EngineSettings s, GraphicsStyle style)
    {
        var (d, e) = (s.Display, s.Effects);
        switch (style)
        {
            case GraphicsStyle.Classic:
                e.OriginalPictures = true;
                e.Water = false; e.Lights = false; e.CloudShadows = false; e.DarkMiasma = false;
                e.Atmosphere = false; e.SoftShadows = false; e.ZoomEffects = false;
                e.WorldMap = WorldMapStyle.Original;
                e.UhdRelief = 0; e.DioramaFocus = 0;
                d.Filter = ""; d.ScreenEffect = "";
                break;
            case GraphicsStyle.Modern:
                e.OriginalPictures = false;
                e.Water = false; e.Lights = false; e.CloudShadows = false; e.DarkMiasma = false;
                e.Atmosphere = false; e.SoftShadows = false; e.ZoomEffects = true;
                e.WorldMap = WorldMapStyle.OriginalHd;
                e.UhdRelief = 0; e.DioramaFocus = 0;
                d.Filter = ""; d.ScreenEffect = "";
                break;
            case GraphicsStyle.ModernHd:
                e.OriginalPictures = false;
                e.Water = true; e.WaterSurface = true; e.WaterFoam = true; e.WaterMist = true;
                e.Reflections = true; e.SkyReflection = true; e.WaterGlints = true; e.Caustics = true;
                e.Lights = true; e.Ambience = true; e.CloudShadows = true; e.DarkMiasma = true;
                e.Atmosphere = true; e.SoftShadows = true; e.ZoomEffects = true;
                if (e.WorldMap is WorldMapStyle.Original or WorldMapStyle.OriginalHd)
                    e.WorldMap = WorldMapStyle.RealWorld;
                e.UhdRelief = 0; e.DioramaFocus = 0;
                break;
            case GraphicsStyle.Uhd3D:
                e.OriginalPictures = false;
                e.Water = true; e.WaterSurface = true; e.WaterFoam = true; e.WaterMist = true;
                e.Reflections = true; e.SkyReflection = true; e.WaterGlints = true; e.Caustics = true;
                e.Lights = true; e.Ambience = true; e.CloudShadows = true; e.DarkMiasma = true;
                e.Atmosphere = true; e.SoftShadows = true; e.ZoomEffects = true;
                if (e.WorldMap is WorldMapStyle.Original or WorldMapStyle.OriginalHd)
                    e.WorldMap = WorldMapStyle.RealWorld;
                e.UhdRelief = 3; e.DioramaFocus = 3;
                if (string.IsNullOrEmpty(d.Filter))
                    d.Filter = "xbrz";
                break;
        }
    }

    // The look with what a preset asks for; what it says nothing of stays.
    private static PictureLook With(PictureLook now, PicturePreset p)
    {
        if (p == PicturePreset.Fast)
            return now with
            {
                Water = false, Lights = false, CloudShadows = false, DarkMiasma = false, Atmosphere = false, SoftShadows = false, ZoomEffects = false,
                UhdRelief = 0, DioramaFocus = 0,
                Filter = "", ScreenEffect = "",
                // (the drawn world maps: a computer makes them with ease, a small phone does not)
                RenderLines = OperatingSystem.IsAndroid() ? Lines(now) : now.RenderLines,
            };
        bool diorama = p == PicturePreset.UhdDiorama;
        bool all = p is PicturePreset.Beautiful or PicturePreset.UhdDiorama;
        return now with
        {
            Water = true, WaterSurface = true, WaterFoam = true, Reflections = true, Lights = true, CloudShadows = true, Atmosphere = true, SoftShadows = true,
            SkyReflection = all, WaterGlints = all, WaterMist = all, Caustics = all, Ambience = all, DarkMiasma = all, ZoomEffects = all,
            UhdRelief = diorama ? 3 : all ? 2 : 1,
            DioramaFocus = diorama ? 3 : 1,
            Filter = diorama ? "xbrz" : now.Filter,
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
    public bool ZoomEffects { get; init; }
    public int UhdRelief { get; init; }
    public int DioramaFocus { get; init; }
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
            CloudShadows = e.CloudShadows, DarkMiasma = e.DarkMiasma, Atmosphere = e.Atmosphere, SoftShadows = e.SoftShadows,
            ZoomEffects = e.ZoomEffects, UhdRelief = e.UhdRelief, DioramaFocus = e.DioramaFocus, WorldMap = e.WorldMap,
            RenderLines = d.RenderLines, Filter = d.Filter ?? "", ScreenEffect = d.ScreenEffect ?? "",
        };
    }

    public void Give(EngineSettings s)
    {
        var (d, e) = (s.Display, s.Effects);
        (e.Water, e.WaterSurface, e.WaterFoam, e.WaterMist, e.Reflections) = (Water, WaterSurface, WaterFoam, WaterMist, Reflections);
        (e.SkyReflection, e.WaterGlints, e.Caustics, e.Lights, e.Ambience) = (SkyReflection, WaterGlints, Caustics, Lights, Ambience);
        (e.CloudShadows, e.DarkMiasma, e.Atmosphere, e.SoftShadows) = (CloudShadows, DarkMiasma, Atmosphere, SoftShadows);
        (e.ZoomEffects, e.UhdRelief, e.DioramaFocus, e.WorldMap) = (ZoomEffects, UhdRelief, DioramaFocus, WorldMap);
        (d.RenderLines, d.Filter, d.ScreenEffect) = (RenderLines, Filter, ScreenEffect);
    }
}
