using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>Pictures from the loaded project's equipment sheets and item menu. Read once on the engine thread.</summary>
internal sealed class ItemGameArt
{
    private readonly Dictionary<ItemId, ModImage> _inventory = new();
    private readonly ModImage _swordIcon = Game.Items[Equipment.Sword].IconAt(1, fromGameData: true);
    internal readonly ModImage Blade, Hammer, Hook, Chain, HookGrip;
    internal readonly uint[] ProjectileColors = Game.Graphics.Palette("kPalette_MainSpr", 0, 60);

    internal ItemGameArt()
    {
        foreach (var id in new[] { ItemId.Bow, ItemId.Bombs, ItemId.FireRod, ItemId.IceRod, ItemId.CaneOfSomaria, ItemId.Hookshot, ItemId.Hammer })
            _inventory[id] = Game.Items[id].IconAt(1, fromGameData: true);
        _inventory[ItemId.Flute] = Game.Items[ItemId.Flute].IconAt(2, fromGameData: true);
        _inventory[ItemId.Ether] = Game.Items[ItemId.Ether].IconAt(1, fromGameData: true);
        // The sword and shield share the upper half of object palette 5. The unflipped horizontal blade points left.
        var steel = new uint[8];
        Game.Graphics.Palette("kPalette_Sword", 0, 3).CopyTo(steel, 1);
        Game.Graphics.Palette("kPalette_Shield", 0, 4).CopyTo(steel, 4);
        var sword = Game.Graphics.SpriteSheet(0x5e, steel);
        Blade = sword.Crop(24, 8, 16, 8, flipX: true);

        var equipment = Game.Graphics.SpriteSheet(0, Game.Graphics.SpriteColors("kPalette_MainSpr", 8));
        // The right-facing hook uses object tiles 09 and 0A vertically. Tile 19 supplies one chain link.
        Hook = ModImage.Compose(16, 16, (equipment, 32, 16, 8, 8, 4, 0, false, false),
            (equipment, 40, 16, 8, 8, 4, 8, false, false));
        Chain = equipment.Crop(32, 24, 8, 8);
        HookGrip = equipment.Crop(40, 24, 8, 8);
        // The game stores this hammer upright. The stroke renderer expects the grip on the left.
        var upright = equipment.Crop(13 * 8, 0, 8, 16).GetPixels();
        var sideways = new uint[16 * 8];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 8; x++) sideways[x * 16 + (15 - y)] = upright[y * 8 + x];
        Hammer = new ModImage(16, 8, sideways);
    }

    internal ModImage Menu(string action, ItemEffect effect, ItemParts parts)
    {
        var id = action switch
        {
            "arrow" => ItemId.Bow, "bomb" or "blast" => ItemId.Bombs, "firerod" => ItemId.FireRod,
            "icerod" => ItemId.IceRod, "somaria" => ItemId.CaneOfSomaria,
            "effect" when effect?.NativeHook == true => ItemId.Hookshot,
            _ when string.IsNullOrEmpty(action) && parts is { Stroke: ItemStroke.None, Summon: not null } => ItemId.Flute,
            _ when string.IsNullOrEmpty(action) && parts is { Stroke: ItemStroke.None, Flair: not null } => ItemId.Ether,
            _ when parts?.Stroke == ItemStroke.Slam => ItemId.Hammer, _ => ItemId.None,
        };
        return _inventory.TryGetValue(id, out var picture) ? picture
            : parts is { Stroke: not ItemStroke.None } && action != "effect" ? _swordIcon : null;
    }

    internal ModImage Stroke(ItemParts parts, ModImage inventory) =>
        parts.WieldIcon ? inventory : parts.Stroke switch { ItemStroke.Slam => Hammer, ItemStroke.Lash => Hook, _ => Blade };
}
