using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

public static partial class Sprite
{
    /// <summary>
    /// Port: <see cref="Sprite_CheckIfScreenIsClear"/> as boss <paramref name="k"/> asks it (are my other parts beaten?): in a
    /// mod's big room only what is in its own part counts.
    /// </summary>
    internal static bool Sprite_CheckIfBossScreenIsClear(int k) =>
        DungBigRoom.Active ? DungBigRoom.ScreenClearFor(k) : Sprite_CheckIfScreenIsClear();

    /// <summary>Port: <see cref="Sprite_CheckIfScreenIsClear"/> and <see cref="Sprite_CheckIfRoomIsClear"/> as a room's tag asks
    /// them (its doors, its chest).</summary>
    internal static bool Sprite_CheckIfTagScreenIsClear() => Sprite_CheckIfScreenIsClear() && !ArrghusLives(true);
    internal static bool Sprite_CheckIfTagRoomIsClear() => Sprite_CheckIfRoomIsClear() && !ArrghusLives(false);

    // Arrghus is not counted among a room's enemies (sprite_flags4 0x40): he asks the same check whether his puffs are all beaten.
    // No tag of his own room waits for it, but in another room (a mod's boss shuffle) the doors opened with him alive.
    private static bool ArrghusLives(bool onScreen)
    {
        if (!GameHost.PortAdditions)
            return false;
        for (int k = ExtSpriteSlots.Last; k >= 0; k--)
            if (sprite_state[k] != 0 && sprite_type[k] == 0x8c && DungBigRoom.HoldsTag(k, onScreen))
                return true;
        return false;
    }

    private const byte kMiniMoldorm = 0x18;

    // A Mini-Moldorm's tail is kept by its slot, and there is none past the game's: one of those, the last free one.
    private static int FreeWormSlot()
    {
        for (int k = 15; k >= 0; k--)
            if (sprite_state[k] == 0)
                return k;
        return -1;
    }

    /// <summary>
    /// Port: Dungeon_LoadSprites for another part of a mod's big room (<see cref="DungBigRoom"/>): the part's list read
    /// as the game reads it (its dead sprites skipped by its own flags, key drops on the sprite before, overlords to
    /// the overlord slots), each sprite put in a slot from <paramref name="alloc"/> at its world place, sprite_N its
    /// place in the list (the bit of its death flag), its slot noted in <paramref name="slotRoom"/> (an overlord's in
    /// <paramref name="overlordRoom"/>); the part's top left is at world (<paramref name="originX"/>, <paramref name="originY"/>).
    /// </summary>
    internal static void BigRoom_LoadPartSprites(int room, int originX, int originY, Func<int> alloc, Dictionary<int, int> slotRoom, int[] overlordRoom)
    {
        var assets = Assets.GetAssetPtr(Assets.kDungeonSprites_idx);
        int off = Assets.GetAssetOffset(Assets.kDungeonSprites_idx) + RoomStore.Sprites(room);
        byte fb0 = byte_7E0FB0, fb1 = byte_7E0FB1;
        byte_7E0FB1 = (byte)(originY >> 8);   // the part's world place (as the game's for its room)
        byte_7E0FB0 = (byte)(originX >> 8);
        off++;   // sort_sprites_setting: each part's own, read when it was decoded (DungBigRoom)
        int k = 0, last = -1;
        for (; assets[off] != 0xff; off += 3)
        {
            byte y = assets[off], x = assets[off + 1], type = assets[off + 2];
            if (type == 0xe4)
            {
                if (y == 0xfe || y == 0xfd)
                {
                    if (last >= 0) sprite_die_action[last] = (byte)((y == 0xfe) ? 1 : 2);
                    continue;
                }
            }
            else if (x >= 0xe0)
            {
                int o = AllocOverlord(), at = off;
                if (o < 0)
                {
                    DungBigRoom.WaitOverlord(room, () => Dungeon_LoadSingleOverlord(assets, at));   // (more than the game's eight)
                    continue;
                }
                Dungeon_LoadSingleOverlord(assets, off);
                overlordRoom[o] = room;
                continue;
            }
            int n = k++;
            last = -1;
            if ((kSpriteInit_DeflBits[type] & 1) == 0 && (sprite_where_in_room[room] & (1 << n)) != 0)
                continue;
            int s = type == kMiniMoldorm ? FreeWormSlot() : -1;
            if (s < 0)
                s = alloc();
            if (s < 0)
                break;
            sprite_state[s] = 8;
            sprite_floor[s] = (byte)(y >> 7);
            Sprite_SetY(s, ((y << 4) & 0x1ff) + (byte_7E0FB1 << 8));
            Sprite_SetX(s, ((x << 4) & 0x1ff) + (byte_7E0FB0 << 8));
            sprite_type[s] = type;
            sprite_subtype[s] = (byte)(((y & 0x60) >> 2) | (x >> 5));
            sprite_N[s] = (byte)n;
            sprite_die_action[s] = 0;
            slotRoom[s] = room;
            last = s;
        }
        byte_7E0FB0 = fb0;
        byte_7E0FB1 = fb1;
    }
}
