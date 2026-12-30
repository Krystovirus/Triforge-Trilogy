using System;
using Triforge.Presentation.Hd;

namespace Triforge.Api;

/// <summary>A window of the house Link is in, as <see cref="HouseWindows.Share"/> is asked about it.</summary>
/// <param name="X">Where its light comes in, in world pixels.</param>
/// <param name="Y">Where its light comes in, in world pixels.</param>
/// <param name="Wall">The wall it is in: <see cref="Facing.Up"/> the wall at the top of the picture, and so on.</param>
public readonly record struct HouseWindow(int X, int Y, Facing Wall);

/// <summary>
/// The light that comes into the houses by their windows (<c>Game.Graphics.HouseWindows</c>), with the player's HD effects « Lights » and « Room
/// ambience » on: its color, the way it leans, how strong it is, for the sun of a mod that makes the hours pass. As the game has it until a mod
/// changes it; the story's stormy night keeps its own light.
/// </summary>
public sealed class HouseWindows
{
    internal static readonly HouseWindows Instance = new();
    private HouseWindows() { }

    /// <summary>The light's color: what it lights is multiplied by it. <see cref="LightColor.White"/>: the game's own.</summary>
    public LightColor Color
    {
        get => HdScene.WindowColor is var (r, g, b) ? new(r, g, b) : LightColor.White;
        set => HdScene.WindowColor = value == LightColor.White ? null : (value.Red, value.Green, value.Blue);
    }

    /// <summary>
    /// How far the light leans from straight into the room, in degrees, -75 to 75. Above 0: to the right from the windows above and below, down from
    /// those on the left and right.
    /// </summary>
    public float Lean
    {
        get => HdScene.WindowLean;
        set => HdScene.WindowLean = Math.Clamp(value, -75, 75);
    }

    /// <summary>How strong it is, 0 none to 1 full day and up to 2; null: as the hour says (<see cref="GameTime.SunDarkness"/>).</summary>
    public float? Strength
    {
        get => HdScene.WindowStrength;
        set => HdScene.WindowStrength = value is { } v ? Math.Clamp(v, 0, 2) : null;
    }

    /// <summary>
    /// How much of that light comes in by each window, 0 none to 1 all of it: the windows on the sun's side only, for example. Null: all of them. Asked
    /// at every picture.
    /// </summary>
    public Func<HouseWindow, float> Share
    {
        get => _share;
        set
        {
            _share = value;
            HdScene.WindowShare = value == null ? null : (x, y, dx, dy) =>
                Math.Clamp(value(new(x, y, dy > 0 ? Facing.Up : dy < 0 ? Facing.Down : dx > 0 ? Facing.Left : Facing.Right)), 0, 1);
        }
    }
    private Func<HouseWindow, float> _share;

    /// <summary>The game's own light again.</summary>
    public void Reset() => (Color, Lean, Strength, Share) = (LightColor.White, 0, null, null);
}
