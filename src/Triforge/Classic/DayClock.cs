using System;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

/// <summary>The light outside at an hour: what comes from the sun or the moon, from where, and what the sky and the ground give back.</summary>
public readonly record struct DayLight(Vector3 ToSun, Vector3 Sun, Vector3 Sky, Vector3 Earth, Vector3 Haze, float Night);

/// <summary>The time of day outside in the Diorama: a whole day takes an hour of play, as in A Link to the Past. Kept beside the game files.</summary>
public sealed class DayClock
{
    private const float kSecondsPerHour = 3600f / 24;

    /// <summary>No day goes by: the light of a fine afternoon.</summary>
    public static readonly DayLight Still = new(Vector3.Normalize(new(-0.62f, 1.05f, 0.46f)), new(1.78f, 1.54f, 1.18f), new(0.42f, 0.53f, 0.76f), new(0.30f, 0.27f, 0.20f), new(0.62f, 0.76f, 0.92f), 0);

    /// <summary>Under the leaves of a wood: little of the sun comes through.</summary>
    public static readonly DayLight Wood = new(Still.ToSun, new(1.02f, 1.10f, 0.66f), new(0.26f, 0.40f, 0.36f), new(0.13f, 0.17f, 0.12f), new(0.10f, 0.22f, 0.18f), 0);

    private static readonly (float Hour, Vector3 Sun, Vector3 Sky, Vector3 Earth, Vector3 Haze, float Night)[] s_keys =
    {
        (0, new(0.24f, 0.35f, 0.68f), new(0.075f, 0.11f, 0.27f), new(0.03f, 0.04f, 0.075f), new(0.05f, 0.08f, 0.19f), 1),
        (4.6f, new(0.24f, 0.35f, 0.68f), new(0.075f, 0.11f, 0.27f), new(0.03f, 0.04f, 0.075f), new(0.05f, 0.08f, 0.19f), 1),
        (6, new(1.20f, 0.66f, 0.50f), new(0.40f, 0.38f, 0.56f), new(0.20f, 0.16f, 0.16f), new(0.74f, 0.56f, 0.60f), 0.35f),
        (7.5f, new(1.74f, 1.30f, 0.90f), new(0.42f, 0.49f, 0.70f), new(0.28f, 0.24f, 0.19f), new(0.76f, 0.76f, 0.84f), 0),
        (9.5f, Still.Sun, Still.Sky, Still.Earth, Still.Haze, 0),
        (15.5f, Still.Sun, Still.Sky, Still.Earth, Still.Haze, 0),
        (17, new(1.88f, 1.26f, 0.70f), new(0.43f, 0.46f, 0.64f), new(0.31f, 0.24f, 0.17f), new(0.84f, 0.70f, 0.60f), 0),
        (18, new(1.50f, 0.66f, 0.34f), new(0.40f, 0.35f, 0.52f), new(0.24f, 0.17f, 0.15f), new(0.80f, 0.48f, 0.42f), 0.35f),
        (19.4f, new(0.30f, 0.38f, 0.68f), new(0.15f, 0.17f, 0.35f), new(0.06f, 0.06f, 0.10f), new(0.14f, 0.15f, 0.30f), 0.85f),
        (20.6f, new(0.24f, 0.35f, 0.68f), new(0.075f, 0.11f, 0.27f), new(0.03f, 0.04f, 0.075f), new(0.05f, 0.08f, 0.19f), 1),
        (24, new(0.24f, 0.35f, 0.68f), new(0.075f, 0.11f, 0.27f), new(0.03f, 0.04f, 0.075f), new(0.05f, 0.08f, 0.19f), 1),
    };

    // --TF_TIME=hour (tests): that hour always
    private static readonly float? s_fixed = float.TryParse(LaunchArgs.Get("TF_TIME"), NumberStyles.Float, CultureInfo.InvariantCulture, out float h) ? h : null;

    private static string Days => Path.Combine(GameFolders.Saves, "days.txt");
    private static string File_ => Path.Combine(GameFolders.Saves, "daytime.txt");

    private float _hour = 10, _since;
    private bool _read;

    public float Hour => s_fixed ?? _hour;

    /// <summary>How many days went by.</summary>
    public int Day { get; private set; }

    /// <summary>So many seconds were played.</summary>
    public void Run(float seconds)
    {
        if (!_read)
        {
            _read = true;
            try { if (File.Exists(File_) && float.TryParse(File.ReadAllText(File_), NumberStyles.Float, CultureInfo.InvariantCulture, out float kept) && kept is >= 0 and < 24) _hour = kept; if (File.Exists(Days) && int.TryParse(File.ReadAllText(Days), out int days) && days >= 0) Day = days; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GameLog.LogOnce("daytime", $"the time of day was not read: {e.Message}"); }
        }
        _hour += seconds / kSecondsPerHour;
        if (_hour >= 24) (_hour, Day) = (_hour % 24, Day + 1);
        if (s_fixed != null || (_since += seconds) < 20) return;
        _since = 0;
        try { Directory.CreateDirectory(GameFolders.Saves); File.WriteAllText(File_, _hour.ToString("0.000", CultureInfo.InvariantCulture)); File.WriteAllText(Days, Day.ToString(CultureInfo.InvariantCulture)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GameLog.LogOnce("daytime", $"the time of day was not kept: {e.Message}"); }
    }

    public static DayLight At(float hour)
    {
        int k = 0;
        while (k < s_keys.Length - 2 && hour >= s_keys[k + 1].Hour) k++;
        var (a, b) = (s_keys[k], s_keys[k + 1]);
        float t = (hour - a.Hour) / (b.Hour - a.Hour);
        // up in the east, down in the west, never so low that the shadows have no end; in small steps, so that they stay still for a while
        bool sun = hour is >= 6 and < 18;
        float way = sun ? (hour - 6) / 12 : (hour + 6) % 24 / 12, angle = MathF.Floor(way * 480) / 480 * MathF.PI;
        var from = Vector3.Normalize(new Vector3(MathF.Cos(angle) * 1.05f, 0.58f + 0.62f * MathF.Sin(angle), 0.52f));
        // between the sun and the moon neither lights: the sky makes up for some of it
        float there = MathHelper.SmoothStep(0, 1, way / 0.06f) * (1 - MathHelper.SmoothStep(0, 1, (way - 0.94f) / 0.06f));
        return new DayLight(from, Vector3.Lerp(a.Sun, b.Sun, t) * there, Vector3.Lerp(a.Sky, b.Sky, t) * (1.35f - 0.35f * there), Vector3.Lerp(a.Earth, b.Earth, t) * (1.35f - 0.35f * there), Vector3.Lerp(a.Haze, b.Haze, t), MathHelper.Lerp(a.Night, b.Night, t));
    }
}
