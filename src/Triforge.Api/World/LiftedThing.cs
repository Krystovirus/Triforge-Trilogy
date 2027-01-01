using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A bush, a rock, a pot or a sign a mod took off the ground (<see cref="WorldRegistry.Lift"/>). It stays in the air where it is put, hurts nobody and
/// falls only when it is thrown: then it is as one Link threw, hits the enemies on its way, and breaks where it lands.
/// <code>
/// var pot = Game.World.Lift(Game.Link.X + 64, Game.Link.Y);   // from across the room
/// pot?.MoveTo(Game.Link.X, Game.Link.Y, 24);                   // each frame: it follows him
/// if (Game.Actors.Enemies.FirstOrDefault() is { } enemy)
///     pot?.ThrowAt(enemy);
/// </code>
/// </summary>
public sealed class LiftedThing : IPlaced
{
    internal LiftedThing(Sprite sprite, Terrain? kind) => (Sprite, Kind) = (sprite, kind);

    /// <summary>The thing, an actor as any other: its place, its looks, its effects.</summary>
    public Sprite Sprite { get; }
    /// <summary>What it is; null: a sign.</summary>
    public Terrain? Kind { get; }
    /// <summary>It still is in the air: not thrown, nor in Link's hands, nor gone with the area.</summary>
    public bool IsHeld => Sprite.Exists && Lifting.IsHeld(Sprite.Slot);

    /// <summary>Its place, x (world pixels, its top left).</summary>
    public int X { get => Sprite.X; set { if (IsHeld) Sprite.X = value; } }
    /// <summary>Its place on the ground, y.</summary>
    public int Y { get => Sprite.Y; set { if (IsHeld) Sprite.Y = value; } }
    /// <summary>How high it is above it.</summary>
    public int Z { get => Sprite.Z; set { if (IsHeld) Sprite.Z = Math.Clamp(value, 0, 120); } }
    /// <summary>The floor of the room it is on.</summary>
    public int Floor { get => Sprite.Floor; set { if (IsHeld) Sprite.Floor = value != 0 ? 1 : 0; } }

    /// <summary>It is put there (world pixels), <paramref name="z"/> above the ground (0 to 120), on a floor of the room (null: the one it is on).</summary>
    public void MoveTo(int x, int y, int z = 0, int? floor = null)
    {
        if (!IsHeld)
            return;
        (Sprite.X, Sprite.Y, Sprite.Z) = (x, y, Math.Clamp(z, 0, 120));
        if (floor is { } f)
            Sprite.Floor = f != 0 ? 1 : 0;
    }

    /// <summary>It flies off, in 1/16 pixel a frame each way (-128 to 127; <paramref name="up"/>: upwards). Link throws with 62. False: it was not held any more.</summary>
    public bool Throw(int dx, int dy, int up = 4) =>
        IsHeld && Lifting.Throw(Sprite.Slot, Math.Clamp(dx, -128, 127), Math.Clamp(dy, -128, 127), Math.Clamp(up, -128, 127));

    /// <summary>It flies at somebody, or at any place.</summary>
    public bool ThrowAt(IPlaced target, int speed = 62, int up = 4)
    {
        ArgumentNullException.ThrowIfNull(target);
        double dx = target.X - X, dy = target.Y - Y, far = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
        return Throw((int)Math.Round(dx / far * speed), (int)Math.Round(dy / far * speed), up);
    }

    /// <summary>It falls where it is, and breaks.</summary>
    public bool Drop() => Throw(0, 0, 0);

    /// <summary>Link has it over his head, as if he had lifted it: he throws it himself. False: his hands are not free, or it is gone.</summary>
    public bool GiveToLink() => IsHeld && Lifting.ToLink(Sprite.Slot);
}
