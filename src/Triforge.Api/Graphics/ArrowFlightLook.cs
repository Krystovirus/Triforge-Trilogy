using System;
using System.Runtime.CompilerServices;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Rotate the native pieces, including their palette and impact frame. The projectile still runs
// its own movement, walls, damage and shield response. Custom looks keep complete control.
internal sealed class ArrowFlightLook : ILook
{
    private static readonly ConditionalWeakTable<Sprite, ArrowFlightLook> Flights = new();
    internal double Heading { get; private set; }

    internal static ArrowFlightLook For(Sprite actor)
    {
        if (actor == null || !actor.Exists || actor.GameType != SpriteId.Arrow || actor.ActiveLook != null
            || sprite_state[actor.Slot] != 9) return null;
        Flights.TryGetValue(actor, out var look);
        if (actor.Timer == 0 && (actor.VelocityX != 0 || actor.VelocityY != 0))
        {
            double heading = Math.Atan2(actor.VelocityY, actor.VelocityX) * 180 / Math.PI;
            if (look == null && Math.Abs(Math.IEEERemainder(heading - Direction(actor), 360)) < 0.001) return null;
            look ??= Flights.GetValue(actor, _ => new());
            look.Heading = heading;
        }
        // An arrow stuck in a wall keeps its incoming angle while the native impact animation runs.
        return look;
    }

    private static double Direction(Sprite actor) => actor.Facing switch
    {
        Facing.Down => 90, Facing.Left => 180, Facing.Up => -90, _ => 0,
    };

    public void Draw(Actor actor, int priority) =>
        Game.Graphics.DrawGamePictureTurned(Heading - Direction((Sprite)actor));
}
