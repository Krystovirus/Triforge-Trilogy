using System;
using System.Collections.Generic;

using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// Any item as a dungeon's prize, in place of its pendant or crystal (<see cref="Dungeon.OwnPrize"/>): it falls once the boss is
/// beaten, Link holds it up to a pendant's music, then he is out of the dungeon. What a crystal brings (the maiden's words) does
/// not come with it.
/// </summary>
public sealed class OwnPrize
{
    /// <summary>An item as a prize.</summary>
    /// <param name="item">What Link gets as he touches it: <see cref="EventHub.PlayerEvents.ItemGiving"/> is raised for it as for any item.</param>
    /// <param name="taken">Link had it: nothing falls any more, the doors of the boss's room open. The mod keeps it, in its <see cref="ModContext.FileData"/>.</param>
    public OwnPrize(ReceiptId item, Func<bool> taken)
    {
        ArgumentNullException.ThrowIfNull(taken);
        (Item, Taken) = (item, taken);
    }

    /// <summary>What Link gets.</summary>
    public ReceiptId Item { get; }

    /// <summary>Link had it.</summary>
    public Func<bool> Taken { get; }

    /// <summary>Called as Link touches it, just before he is given the item.</summary>
    public Action Touched { get; init; }

    /// <summary>What falls, as it is now (16 x 16 pixels); null: the item's own picture.</summary>
    public Func<ModImage> Picture { get; init; }

    internal sealed class Falling : IDungeonPrize, IHeldPicture
    {
        public OwnPrize Prize { get; }
        public Falling(OwnPrize prize) => Prize = prize;

        bool IDungeonPrize.Taken => Prize.Taken();

        byte IDungeonPrize.Take()
        {
            Prize.Touched?.Invoke();
            return (byte)Math.Clamp((int)Prize.Item, 0, 0x4b);
        }

        IHeldPicture IDungeonPrize.Picture => this;

        void IHeldPicture.Draw(int x, int y, int width)
        {
            if ((Prize.Picture?.Invoke() ?? ItemRegistry.Instance.ReceiptIcon(Prize.Item)) is { } image)
                GraphicsRegistry.Instance.DrawScreen(image, 0, x - (image.FrameWidth - width) / 2, y, 2);
        }
    }
}

// Game.World.Dungeons: the prizes that are any item (its summary is with the class's main part).
public sealed partial class DungeonRegistry
{
    internal OwnPrize GetOwnPrize(int dungeon) => (ModHost.World.OwnPrize(dungeon) as OwnPrize.Falling)?.Prize;

    internal void SetOwnPrize(int dungeon, OwnPrize prize)
    {
        if (prize == null)
            ModHost.World.OwnPrizes?.Remove(dungeon);
        else
            (ModHost.World.OwnPrizes ??= new Dictionary<int, IDungeonPrize>())[dungeon] = new OwnPrize.Falling(prize);
    }
}
