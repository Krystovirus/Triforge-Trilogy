using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// The variants of the game's sprites (<see cref="SpriteVariant"/>) put on the maps in place of their type: a variant by
/// where it is put (a room's sprite list: the room and its tile; an area's: the area and its tile), given its numbers as
/// the game sets the sprite up.
/// </summary>
internal static class SpriteVariants
{
    private static readonly Dictionary<string, SpriteVariant> s_placed = new();
    private static readonly Dictionary<int, SpriteVariant> s_named = new();
    private static readonly SpriteVariant[] s_slot = new SpriteVariant[ExtSpriteSlots.Most];

    /// <summary>The key of a place: "r:C8:12:7" (a room, its tile), "a:18:10:20" (an area, its tile).</summary>
    public static string RoomKey(int room, int x, int y) => $"r:{room:X}:{x}:{y}";
    public static string AreaKey(int area, int x, int y) => $"a:{area:X}:{x}:{y}";

    /// <summary>A variant put at a place (null: the place the game's again).</summary>
    public static void Place(string key, SpriteVariant v)
    {
        if (v == null) s_placed.Remove(key); else s_placed[key] = v;
        Hook();
    }

    public static void Clear()
    {
        s_placed.Clear();
        s_named.Clear();
        Hook();
    }

    internal static void Register(int id, SpriteVariant variant)
    {
        s_named[id] = variant;
        Hook();
    }

    internal static SpriteVariant Find(int id) => s_named.TryGetValue(id, out var v) ? v : null;

    internal static SpriteVariant Of(Api.Sprite actor) => actor.Exists && s_slot[actor.Slot] is { } variant && variant.NativeType == actor.GameType ? variant : null;

    internal static void ClearRegistered()
    {
        s_named.Clear();
        Hook();
    }

    /// <summary>Apply after the game's spawn setup, just as a variant placed on a map.</summary>
    internal static void Apply(Api.Sprite actor, SpriteVariant variant)
    {
        if (!actor.Exists || actor.GameType != variant.NativeType) return;
        ModHost.Enemies.SpriteSlotSpeeds ??= new byte[ExtSpriteSlots.Most];
        s_slot[actor.Slot] = variant;
        Starts(actor.Slot, true);
    }

    private static void Hook()
    {
        bool any = s_placed.Count > 0 || s_named.Count > 0;
        ModHost.Enemies.Starts = any ? Starts : null;
        ModHost.Enemies.SpriteSlotSpeeds = any || TraitRunner.Any ? ModHost.Enemies.SpriteSlotSpeeds ?? new byte[ExtSpriteSlots.Most] : null;
    }

    /// <summary>Slot k changed: when it holds no variant's sprite any more, what the variant gave it taken back.</summary>
    public static void Check(int k)
    {
        if (s_slot[k] is { } v && (sprite_state[k] == 0 || sprite_type[k] != (int)v.NativeType)) Gone(k);
    }

    /// <summary>Slot k holds another sprite now (or none): what a variant gave it taken back.</summary>
    public static void Gone(int k)
    {
        if (s_slot[k] == null) return;
        s_slot[k] = null;
        if (ModHost.Enemies.SpriteSlotSpeeds is { } sp) sp[k] = 0;
        SpritePalettes.Instance.ClearSlot(k);
    }

    /// <summary>Two slots' sprites exchanged: their variants too.</summary>
    public static void SlotsSwapped(int a, int b) => (s_slot[a], s_slot[b]) = (s_slot[b], s_slot[a]);

    private static void Starts(int k, bool prepared)
    {
        if (!prepared)
        {
            Gone(k);
            string key;
            if (player_is_indoors != 0)
                key = RoomKey(RoomStore.Here2, (sprite_x_lo[k] | sprite_x_hi[k] << 8) >> 4 & 31, (sprite_y_lo[k] | sprite_y_hi[k] << 8) >> 4 & 31);
            else
            {
                int blk = sprite_N_word[k];
                if (blk == 0xffff) return;   // (not from the area's list: made by another sprite)
                key = AreaKey(overworld_area_index, (blk & 15) | (blk >> 8 & 3) << 4, (blk >> 4 & 15) | (blk >> 10 & 3) << 4);
            }
            if (s_placed.TryGetValue(key, out var v) && (int)v.Base == sprite_type[k])
            {
                s_slot[k] = v;
                // Pick the actual native type before SpritePrep_LoadProperties/DispatchPrep.
                // Never run one sprite's update routine against another sprite's initialized RAM.
                if (v.NativeType != v.Base) sprite_type[k] = (byte)v.NativeType;
                ModLog.Write("variants", $"variant of {v.Base} (AI {v.NativeType}) at {key} (slot {k})");
            }
            return;
        }
        if (s_slot[k] is not { } w || (int)w.NativeType != sprite_type[k]) { s_slot[k] = null; return; }
        bool borrowed = w.NativeType != w.Base;
        var actor = borrowed ? ActorTable.At(k) : null; // native numbers first; variant overrides second
        var source = Game.Sprites[w.Base];
        int? health = w.Health ?? (borrowed ? source.Health : null);
        int? damage = w.ContactDamage ?? (borrowed ? source.ContactDamage : null);
        int? prize = w.PrizePack ?? (borrowed ? source.PrizePack : null);
        if (health is int h) sprite_health[k] = (byte)System.Math.Clamp(h, 0, 255);
        if (damage is int d) sprite_bump_damage[k] = (byte)(sprite_bump_damage[k] & 0xf0 | System.Math.Clamp(d, 0, 15));
        if (prize is int p) sprite_flags5[k] = (byte)(sprite_flags5[k] & 0xf0 | System.Math.Clamp(p, 0, 7));
        ModHost.Enemies.SpriteSlotSpeeds[k] = (byte)(w.Speed is int s ? System.Math.Clamp(s, 1, 255) : borrowed ? source.Speed : 0);
        if (borrowed)
        {
            var palettes = SpritePalettes.Instance;
            var inherited = palettes.ColorsSet(w.Base);
            var colors = w.Colors;
            if (colors != null || inherited != null)
                palettes.SetSlotColors(k, palettes.Of(w.NativeType),
                    Enumerable.Range(0,15).Select(i => colors != null && i < colors.Count && colors[i] >= 0 ? colors[i] : inherited?[i] ?? -1).ToArray());
            if (actor != null)
            {
                OwnGraphics.GiveActor(actor);
                actor.Look = w.Look ?? source.Look ?? new EnemySkinLook(w.Base);
                if (w.Scale != null) actor.Scale = w.Scale;
            }
        }
        else if (w.Colors is { Count: 15 } mod && !s_named.ContainsValue(w)) SpritePalettes.Instance.SetSlotColors(k, -1, mod);   // (a mod's: its type's own palette)
        else if (w.Colors is { Count: 15 } c)
        {
            var frame = SpritePlacementArt.Reference(w.Base, indoors: player_is_indoors != 0)?.Frame;
            int row = SpritePlacementArt.PaletteOf(w.Base, frame);
            var palettes = SpritePalettes.Instance;
            var inherited = palettes.ColorsSet(w.Base, row) ?? palettes.ColorsSet(w.Base);
            palettes.SetSlotColors(k, row, inherited == null ? c : c.Select((color, i) => color < 0 ? inherited[i] : color).ToArray());
        }
        if (!borrowed && (w.Look != null || w.Scale != null) && ActorTable.At(k) is { } normal)
        {
            if (w.Look != null) normal.Look = w.Look;
            if (w.Scale != null) normal.Scale = w.Scale;
        }
        if (w.Material != null && ActorTable.At(k) is { } materialActor) materialActor.Material=w.Material;
        if (w.Traits.Count > 0) ActorTable.At(k)?.Traits.Add(w.Traits.Where(t => t != null).ToArray());
    }
}
