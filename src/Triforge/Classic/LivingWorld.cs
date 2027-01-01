using System;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.Presentation;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

public enum WorldSeason { None, Spring, Summer, Autumn, Winter }
public enum WorldWeather { Fine, Rain, Storm, Snow, Fog }

/// <summary>
/// The living world of the two NES games' mod menu: the hour, the seasons one after the other, and a weather true to each. It says what the Diorama shows
/// of them and what is heard; the game itself knows nothing of it. The idea is Lejiww's Living World, a mod for A Link to the Past.
/// </summary>
public sealed class LivingWorld
{
    private readonly DayClock _clock = new();
    private readonly Random _chance = new();
    private bool _begun;
    private float _nextStrike = 5, _flash, _thunderIn = -1;

    /// <summary>The hour, 0 to 24.</summary>
    public float Hour => _clock.Hour;
    public WorldSeason Season { get; private set; }
    public WorldWeather Weather { get; private set; }

    /// <summary>How much there is of each now, 0 to 1: they come and go little by little.</summary>
    public float Spring { get; private set; }
    public float Autumn { get; private set; }
    public float Lying { get; private set; }
    public float Wet { get; private set; }
    public float Rain { get; private set; }
    public float Snow { get; private set; }
    public float Fog { get; private set; }
    public float Clouds { get; private set; }
    public float Wind { get; private set; }
    /// <summary>The light of a flash, 0 to 1.</summary>
    public float Flash => _flash;
    /// <summary>How far what falls has come, 0 to 64 and again.</summary>
    public float FallAt { get; private set; }

    /// <summary>Something of it is to be seen.</summary>
    public bool Shows => Spring + Autumn + Lying + Wet + Rain + Snow + Fog + Clouds > 0.004f;

    /// <summary>The thunder of a flash is heard now, so strong (0 to 1).</summary>
    public event Action<float> Thunders;

    /// <summary>So many seconds were played.</summary>
    public void Run(float seconds, ExtraSettings wanted)
    {
        _clock.Run(seconds);
        Season = wanted.Season switch { 0 => WorldSeason.None, 1 => (WorldSeason)(1 + _clock.Day % 4), _ => (WorldSeason)(wanted.Season - 1) };
        Weather = wanted.Weather switch { 0 => WorldWeather.Fine, 1 => AsItComes(_clock.Day, (int)(_clock.Hour / 3), Season), _ => (WorldWeather)(wanted.Weather - 1) };
        bool first = !_begun;
        _begun = true;
        float Toward(float now, float to, float time) => first ? to : Math.Abs(to - now) <= seconds / time ? to : now + Math.Sign(to - now) * seconds / time;
        var w = Weather;
        Spring = Toward(Spring, Season == WorldSeason.Spring ? 1 : 0, 12);
        Autumn = Toward(Autumn, Season == WorldSeason.Autumn ? 1 : 0, 12);
        Clouds = Toward(Clouds, w switch { WorldWeather.Storm => 1, WorldWeather.Rain => 0.85f, WorldWeather.Snow => 0.80f, WorldWeather.Fog => 0.9f, _ => 0 }, 7);
        Rain = Toward(Rain, w == WorldWeather.Storm ? 1 : w == WorldWeather.Rain ? 0.62f : 0, 9);
        Snow = Toward(Snow, w == WorldWeather.Snow ? 0.8f : 0, 9);
        Fog = Toward(Fog, w == WorldWeather.Fog ? 1 : w == WorldWeather.Storm ? 0.16f : w == WorldWeather.Snow ? 0.20f : 0, 10);
        Wind = Toward(Wind, w == WorldWeather.Storm ? 1 : w == WorldWeather.Snow ? 0.55f : w == WorldWeather.Fog ? 0.12f : 0, 9);
        // the snow lies all winter; out of it, it lies as long as it falls
        float lies = Season == WorldSeason.Winter ? w == WorldWeather.Rain ? 0.72f : 1 : w == WorldWeather.Snow ? 0.85f : 0;
        Lying = Toward(Lying, lies, lies > Lying ? 45 : 30);
        float wet = w switch { WorldWeather.Storm => 1, WorldWeather.Rain => 0.85f, _ => 0 };
        Wet = Toward(Wet, wet, wet > Wet ? 25 : 90);
        FallAt = (FallAt + seconds * 1.55f) % 64;
        Strikes(seconds);
    }

    private void Strikes(float seconds)
    {
        _flash = Math.Max(0, _flash - seconds * 3.2f);
        if (_thunderIn >= 0 && (_thunderIn -= seconds) < 0) Thunders?.Invoke(0.5f + (float)_chance.NextDouble() * 0.5f);
        if (Weather != WorldWeather.Storm || Rain < 0.9f || (_nextStrike -= seconds) > 0) return;
        _nextStrike = 7 + (float)_chance.NextDouble() * 15;
        // (not as bright as it could be: it is the whole picture that lights up)
        _flash = SettingsStore.General.System.DimFlashes ? 0.18f : 0.7f;
        _thunderIn = 0.5f + (float)_chance.NextDouble() * 2.2f;
    }

    // Three hours of the same weather, then perhaps another: about half of them are fine.
    private static WorldWeather AsItComes(int day, int part, WorldSeason season)
    {
        uint n = Triforge.Classic.Paint.Chance(day & 0xFFFF, part, 771) % 100;
        return season switch
        {
            WorldSeason.Winter => n < 42 ? WorldWeather.Fine : n < 88 ? WorldWeather.Snow : WorldWeather.Fog,
            WorldSeason.Autumn => n < 40 ? WorldWeather.Fine : n < 66 ? WorldWeather.Rain : n < 78 ? WorldWeather.Storm : WorldWeather.Fog,
            WorldSeason.Summer => n < 72 ? WorldWeather.Fine : n < 84 ? WorldWeather.Rain : n < 96 ? WorldWeather.Storm : WorldWeather.Fog,
            _ => n < 54 ? WorldWeather.Fine : n < 82 ? WorldWeather.Rain : n < 90 ? WorldWeather.Storm : WorldWeather.Fog,
        };
    }

    /// <summary>The light outside under this sky.</summary>
    public DayLight Under(DayLight day)
    {
        float c = Clouds, day_ = 1 - 0.75f * day.Night;
        var grey = new Vector3(0.60f, 0.66f, 0.74f) * (Rain > 0.05f ? 0.66f : 0.92f) * (1 - 0.86f * day.Night);
        float sun = 1 - c * (Snow > 0.3f ? 0.56f : Fog > 0.5f ? 0.66f : 0.60f + 0.18f * Rain);
        var sky = Vector3.Lerp(day.Sky, grey * 0.78f, c * 0.7f * day_) * (1 + 0.10f * Lying) + new Vector3(0.9f, 1.0f, 1.25f) * (_flash * 1.1f);
        return day with
        {
            Sun = day.Sun * sun + new Vector3(0.5f, 0.6f, 0.8f) * _flash,
            Sky = sky,
            Earth = Vector3.Lerp(day.Earth, sky * 0.75f, Math.Max(Lying * 0.7f, c * 0.35f)),
            Haze = Vector3.Lerp(day.Haze, grey, c) + new Vector3(0.35f, 0.40f, 0.5f) * _flash,
        };
    }

    /// <summary>The clock's line: the hour, the season, the weather.</summary>
    public string Said(ExtraSettings wanted)
    {
        int minutes = (int)(Hour * 60) / 10 * 10;
        string line = $"{minutes / 60}:{minutes % 60:00}";
        if (wanted.Season != 0) line += "  ·  " + Language.Say(Season switch { WorldSeason.Spring => "Spring", WorldSeason.Summer => "Summer", WorldSeason.Autumn => "Autumn", _ => "Winter" });
        if (wanted.Weather != 0) line += "  ·  " + Language.Say(Weather switch { WorldWeather.Rain => "Rain", WorldWeather.Storm => "Storm", WorldWeather.Snow => "Snow", WorldWeather.Fog => "Fog", _ => "Fine" });
        return line;
    }
}
