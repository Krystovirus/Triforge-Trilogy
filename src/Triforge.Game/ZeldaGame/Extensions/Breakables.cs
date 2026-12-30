using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: what a mod's attack breaks (Game.World.Break): the tall grass, the bushes and the rooms' pots, by the game's own code
/// for Link's sword and hammer, anywhere in the area or the room he is in. The same pieces, the same sound, and what is hidden
/// there comes out. The small rocks too when the mod asks: in the game only the gloves take them away.
/// </summary>
public static class Breakables
{
    /// <summary>The kinds, numbered as the mods' event has them (<see cref="IGameEvents.OnTerrainBroken"/>).</summary>
    public const int Grass = 1, Bush = 2, DarkBush = 3, Rock = 4, Pot = 5;

    // The tiles redrawn in one frame have the 254 bytes from 0x1002 to the scrolling's own (0x1100): 16 a bush, 24 a pot. No
    // more is begun past this, which leaves the game its share: the rest is for the next frame.
    private const int kBegunBefore = 0xa0;

    /// <summary>
    /// What can be broken at a world place (pixels), on a level of the room (0 the upper one, 1 the lower); 0: nothing.
    /// </summary>
    public static int At(int x, int y, int level)
    {
        if (submodule_index != 0 || x < 0 || y < 0)
            return 0;
        if (LooseThings.Here != null && LooseThings.Here.Covers(x, y, level))
            return LooseThings.Here.KindAt(x, y, level);
        if (player_is_indoors != 0)
        {
            // (the part of the room that is loaded: a mod's big room has several)
            if (main_module_index != 7 || (x ^ link_x_coord) >> 9 != 0 || (y ^ link_y_coord) >> 9 != 0)
                return 0;
            int at = (y & 0x1f8) * 8 + (x >> 3 & 0x3f) + (level != 0 ? 0x1000 : 0);
            byte tile = Get_dung_bg2_attr_table(at);
            return (tile & 0xf0) == 0x70 && (ObjectSlots.State(ObjectSlots.At(at, tile)) & 0xf0f0) == 0x1010 ? Pot : 0;
        }
        if (!OwExtTilemap.IsOverworld(main_module_index))
            return 0;
        int m16 = !OwBigArea.BufExt ? OwExtTilemap.Map16At(x, y) : OwBigArea.TryReadWorld(x, y, out ushort big) ? big : -1;
        return m16 switch { 0x37e => Grass, 0x36 => Bush, 0x72a => DarkBush, 0x20f or 0x239 => Rock, _ => 0 };
    }

    /// <summary>
    /// Breaks what <see cref="At"/> finds there, as Link does: its kind. 0 when nothing was broken: nothing there, a rock not
    /// asked for (<paramref name="rocks"/>), as many broken already as one frame redraws, or no place left for what a pot holds.
    /// </summary>
    public static int Break(int x, int y, int level, bool rocks)
    {
        int kind = At(x, y, level);
        if (kind == 0 || kind == Rock && !rocks || vram_upload_offset >= kBegunBefore || OwBigArea.FarOpen)
            return 0;
        if (kind == Pot && FreePlaces() < 2)
            return 0;
        if (LooseThings.Here != null && LooseThings.Here.Covers(x, y, level))
            return LooseThings.Here.Break(x, y, level, rocks) ? kind : 0;
        // What the game's code reads of Link (his tool, how he stands, his level) and what it writes on its way: put back.
        var (hand, stance, lower) = (link_item_in_hand, link_position_mode, link_is_on_lower_level);
        var (tile, dug, s0, s1) = (index_of_interacting_tile, word_7E04B2, scratch_0, scratch_1);
        (link_item_in_hand, link_position_mode, link_is_on_lower_level) = (0, 0, (byte)(level != 0 ? 1 : 0));
        if (kind == Pot)
        {
            link_item_in_hand = 2;   // the hammer: the tool that breaks them in the game
            Dungeon.HandleItemTileAction_Dungeon((ushort)(x >> 3 & 0x3f), (ushort)y);
        }
        else
        {
            (x, y) = (x & ~15 | 8, y & ~15 | 8);   // the middle of its tile, where the sword's point is: the pieces are on it
            int pos = ((y - overworld_offset_base_y) & overworld_offset_mask_y) * 8 + (((x >> 3) - overworld_offset_base_x) & overworld_offset_mask_x);
            bool far = OwBigArea.FarBegin(x >> 3, y, pos, 1, 1);
            if (kind == Rock)
                BreakRock(x, y, (ushort)pos);
            else
                Overworld.Overworld_ToolAndTileInteraction((ushort)(x >> 3), (ushort)y);
            if (far)
                OwBigArea.FarEnd();
        }
        (link_item_in_hand, link_position_mode, link_is_on_lower_level) = (hand, stance, lower);
        (index_of_interacting_tile, word_7E04B2, scratch_0, scratch_1) = (tile, dug, s0, s1);
        return kind;
    }

    /// <summary>
    /// Port (option "Wide sword cut", Features.kFeatures0_SwordCutsWide): a swing cuts too what is on each side of the tile it reaches, the
    /// pots where the sword breaks them.
    /// </summary>
    public static void BesideSword(byte reach)
    {
        if ((Features.enhanced_features0 & Features.kFeatures0_SwordCutsWide) == 0)
            return;
        bool upright = link_direction_facing < 4;   // facing up or down: the two tiles are at his left and his right
        var (x, y) = TileDetect.SwordReach(reach);
        for (int side = -16; side <= 16; side += 32)
        {
            int px = x + (upright ? side : 0), py = y + (upright ? 0 : side);
            if (At(px, py, link_is_on_lower_level) != Pot || BreaksPots)
                Break(px, py, link_is_on_lower_level, rocks: false);
        }
    }

    // As Dungeon.HandleItemTileAction_Dungeon has it for the tile in front.
    private static bool BreaksPots => ParallelWorlds.Of123
        || (Features.enhanced_features0 & Features.kFeatures0_BreakPotsWithSword) != 0
            && (GearStory.Sword != 1 || (Features.enhanced_features0 & Features.kFeatures0_PotsWithFirstSword) != 0);

    // The pieces take one of the game's 16 sprite places, what was hidden another. When all are taken a bush breaks without
    // them, as under Link's sword; a pot waits for its two, or a key would be lost.
    private static int FreePlaces()
    {
        int free = 0;
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] == 0)
                free++;
        return free;
    }

    // A small rock: the ground as when Link lifts it (Overworld_LiftingSmallObj), its pieces as when the one he throws lands.
    private static void BreakRock(int x, int y, ushort pos)
    {
        byte pieces = (byte)(OwExtTilemap.TileAttr(x, y) == 0x53 ? 5 : 1);   // the dark one, the light one
        (x, y) = (x & ~15, y & ~15);
        ushort under = Overworld.Overworld_RevealSecret(pos);
        if (under == 0)
            under = 0xdca;
        Set_dung_bg2(pos >> 1, under);
        Overworld.Overworld_Memorize_Map16_Change(pos, under);
        Overworld.Overworld_DrawMap16(pos, under);
        nmi_load_bg_from_vram = 1;
        Sprite.Sprite_SpawnImmediatelySmashedTerrain(pieces, (ushort)x, (ushort)y);
        GameHost.Events.OnTerrainBroken(Rock, x, y);
    }
}
