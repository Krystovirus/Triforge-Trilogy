using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The sprites' colors. A game sprite draws in the 8 sprite palettes (its type's, <see cref="Of"/>, or
/// others its code picks); three of them change with the place (0, 5 and 6, their left halves:
/// <see cref="OfRoomPalette"/>, <see cref="OfAreaPalette"/>), so an enemy moved elsewhere shows in that place's
/// colors. A sprite may carry colors of its own instead, for one of its palettes: its type everywhere
/// (<see cref="SetColors(SpriteId, int, IReadOnlyList{int})"/>), in a room or an area (<see cref="SetRoomColors"/>,
/// <see cref="SetAreaColors"/>), or one sprite only (<see cref="SetColors(Sprite, int, IReadOnlyList{int})"/>): the
/// tiles it draws in that palette are drawn in those (colors 1-15, BGR555; -1 keeps the palette's). Drawn by the PC
/// (the Super Nintendo's 8 palettes are not used up); nothing in the original game.
/// </summary>
public sealed partial class SpritePalettes
{
    /// <summary>The one SpritePalettes (<c>Game</c> gives it).</summary>
    internal static readonly SpritePalettes Instance = new();

    private SpritePalettes() { }

    // the colors, by sprite palette: a type's everywhere, by place (a room; outdoors 0x10000 + the area), one sprite's
    private readonly Dictionary<int, ushort[][]> s_types = new();
    private readonly Dictionary<int, Dictionary<int, ushort[][]>> s_places = new();
    private readonly ushort[][][] s_slots = new ushort[ExtSpriteSlots.Most][][];
    private readonly int[] s_slotTypes = new int[ExtSpriteSlots.Most];

    private sealed class Grade
    {
        public double Hue, Saturation, Contrast, Light;
        public ushort[][] LastInput, LastOutput;
    }
    private readonly ConditionalWeakTable<Sprite, Grade> _grades = new();
    private bool _gradesActive;

    /// <summary>Apply an absolute, non-accumulating color grade to a living native sprite, in every palette it draws in.
    /// Hue is degrees; saturation, contrast and light are relative percentages. The grade follows the sprite's own
    /// graphics bank and current palette overrides, not the rest of the scene. Zeroes remove the grade.
    /// Full-color custom images are not palette-indexed; they need their own image tint.</summary>
    public void SetHueSaturation(Sprite sprite, double hue, double saturation, double contrast = 0, double light = 0)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        if (!sprite.Exists) return;
        if (!double.IsFinite(hue) || !double.IsFinite(saturation) || !double.IsFinite(contrast) || !double.IsFinite(light))
            throw new ArgumentOutOfRangeException(nameof(hue));
        _grades.Remove(sprite);
        if (hue%360 != 0 || saturation != 0 || contrast != 0 || light != 0)
        {
            _grades.Add(sprite,new Grade { Hue=hue%360, Saturation=Math.Clamp(saturation,-100,100), Contrast=Math.Clamp(contrast,-100,100), Light=Math.Clamp(light,-100,100) });
            _gradesActive=true;
        }
        Hook();
    }

    /// <summary>Restore this sprite's ungraded colors without removing its palette overrides.</summary>
    public void ClearHueSaturation(Sprite sprite) => SetHueSaturation(sprite,0,0);

    /// <summary>The color grade <see cref="SetHueSaturation"/> gave this sprite; null: none.</summary>
    public (double Hue,double Saturation,double Contrast,double Light)? GradeOf(Sprite sprite) =>
        _grades.TryGetValue(sprite,out var grade) ? (grade.Hue,grade.Saturation,grade.Contrast,grade.Light) : null;

    private ushort[][] WithGrade(int k, ushort[][] own)
    {
        if (!_gradesActive || ActorTable.Peek(k) is not { } actor || !actor.Exists || !_grades.TryGetValue(actor,out var grade)) return own;
        // A transported/placed sprite may draw with a different bank than Link's current room.
        var bank=ZeldaGame.Sprite.BankOf(k);
        var input=new ushort[8][];
        bool same=grade.LastInput!=null;
        for (int p=0;p<8;p++)
        {
            var row=input[p]=new ushort[16];
            for (int i=1;i<16;i++)
            {
                ushort color=own?[p]?[i] ?? 0;
                if ((color&0x8000)==0) color=bank?.ObjRows[p]?[i] ?? BitConverter.ToUInt16(Ram.g_ram,Ram.main_palette_buffer_offset+(128+p*16+i)*2);
                row[i]=(ushort)(color&0x7fff);
            }
            if (same && !row.AsSpan().SequenceEqual(grade.LastInput[p])) same=false;
        }
        if (same) return grade.LastOutput;
        var result=new ushort[8][];
        for (int p=0;p<8;p++)
        {
            result[p]=new ushort[16];
            for(int i=1;i<16;i++) result[p][i]=(ushort)(0x8000|Triforge.Api.Colors.ShiftSnes(input[p][i],grade.Hue,grade.Saturation,grade.Contrast,grade.Light));
        }
        grade.LastInput=input;grade.LastOutput=result;
        return result;
    }

    /// <summary>BGR555 (the Super Nintendo's colors) of an RGB color (0-255 each).</summary>
    public int Bgr555(int r, int g, int b) => (r >> 3 & 31) | (g >> 3 & 31) << 5 | (b >> 3 & 31) << 10;

    /// <summary>Sprites of type <paramref name="type"/> drawing in sprite palette <paramref name="palette"/> (0-7;
    /// -1: their type's) in colors of their own everywhere (null: the palette's).</summary>
    public void SetColors(SpriteId type, int palette, IReadOnlyList<int> colors)
    {
        int spriteType = (int)type;
        Put(s_types, spriteType, palette < 0 ? Of(type) : palette, colors);
        Hook();
    }

    /// <summary>One sprite (while it lives) drawing in sprite palette <paramref name="palette"/> (-1: its type's) in
    /// colors of its own (null: the palette's).</summary>
    public void SetColors(Sprite sprite, int palette, IReadOnlyList<int> colors) => SetSlotColors(sprite.Slot, palette, colors);

    internal void ClearSlot(int k)
    {
        if (s_slots[k] == null) return;
        s_slots[k] = null;
        Hook();
    }

    /// <summary>Two slots' sprites exchanged: their colors too.</summary>
    internal void SlotsSwapped(int a, int b)
    {
        (s_slots[a], s_slots[b]) = (s_slots[b], s_slots[a]);
        (s_slotTypes[a], s_slotTypes[b]) = (s_slotTypes[b], s_slotTypes[a]);
    }

    internal void SetSlotColors(int k, int palette, IReadOnlyList<int> colors)
    {
        if (s_slots[k] == null || s_slotTypes[k] != Ram.sprite_type[k])
            s_slots[k] = new ushort[8][];
        s_slotTypes[k] = Ram.sprite_type[k];
        s_slots[k][(palette < 0 ? Of((SpriteId)Ram.sprite_type[k]) : palette) & 7] = colors == null ? null : Make(colors);
        Hook();
    }

    /// <summary>In room <paramref name="room"/>, sprites of type <paramref name="type"/> drawing in sprite palette
    /// <paramref name="palette"/> (-1: their type's) in colors of their own.</summary>
    public void SetRoomColors(Room room, SpriteId type, int palette, IReadOnlyList<int> colors) =>
        SetPlace(room.Number, (int)type, palette, colors);

    /// <summary>The same in an overworld area.</summary>
    public void SetAreaColors(Area area, SpriteId type, int palette, IReadOnlyList<int> colors) =>
        SetPlace(0x10000 + (int)area.Id, (int)type, palette, colors);

    /// <summary>
    /// The colors set for sprites of a type everywhere (<see cref="SetColors(SpriteId, int, IReadOnlyList{int})"/>): 1-15, BGR555, -1 where the
    /// palette's are kept. Null: none are set.
    /// </summary>
    public int[] ColorsSet(SpriteId type, int palette = -1) => Set(s_types, (int)type, palette);

    /// <summary>The same set in a room (<see cref="SetRoomColors"/>); null: none are.</summary>
    public int[] ColorsSet(Room room, SpriteId type, int palette = -1) =>
        s_places.TryGetValue(room.Number, out var types) ? Set(types, (int)type, palette) : null;

    /// <summary>The same set in an overworld area (<see cref="SetAreaColors"/>); null: none are.</summary>
    public int[] ColorsSet(Area area, SpriteId type, int palette = -1) =>
        s_places.TryGetValue(0x10000 + (int)area.Id, out var types) ? Set(types, (int)type, palette) : null;

    /// <summary>The same of one sprite's own (<see cref="SetColors(Sprite, int, IReadOnlyList{int})"/>); null: it has none.</summary>
    public int[] ColorsSet(Sprite sprite, int palette = -1) =>
        s_slots[sprite.Slot] is { } own && sprite.Exists && s_slotTypes[sprite.Slot] == Ram.sprite_type[sprite.Slot]
            ? Given(own[(palette < 0 ? Of((SpriteId)Ram.sprite_type[sprite.Slot]) : palette) & 7]) : null;

    private int[] Set(Dictionary<int, ushort[][]> types, int type, int palette) =>
        types.TryGetValue(type, out var own) ? Given(own[(palette < 0 ? Of((SpriteId)type) : palette) & 7]) : null;

    // (as they are set: Make the other way round)
    private static int[] Given(ushort[] colors)
    {
        if (colors == null)
            return null;
        var c = new int[15];
        for (int i = 0; i < 15; i++)
            c[i] = colors[i + 1] == 0 ? -1 : colors[i + 1] & 0x7fff;
        return c;
    }

    /// <summary>Every sprite's own colors taken away.</summary>
    public void Clear()
    {
        s_types.Clear();
        s_places.Clear();
        System.Array.Clear(s_slots);
        _grades.Clear(); _gradesActive=false;
        Hook();
    }

    private void SetPlace(int place, int spriteType, int palette, IReadOnlyList<int> colors)
    {
        if (!s_places.TryGetValue(place, out var types))
            s_places[place] = types = new();
        Put(types, spriteType, palette < 0 ? Of((SpriteId)spriteType) : palette, colors);
        Hook();
    }

    private void Put(Dictionary<int, ushort[][]> types, int type, int palette, IReadOnlyList<int> colors)
    {
        if (!types.TryGetValue(type, out var byPalette))
            types[type] = byPalette = new ushort[8][];
        byPalette[palette & 7] = colors == null ? null : Make(colors);
    }

    // colors 1-15 given (-1: the palette's) -> by color index, BGR555 | 0x8000 where replaced
    private ushort[] Make(IReadOnlyList<int> colors)
    {
        var c = new ushort[16];
        for (int i = 0; i < colors.Count && i < 15; i++)
            if (colors[i] >= 0)
                c[i + 1] = (ushort)(colors[i] & 0x7fff | 0x8000);
        return c;
    }

    private void Hook()
    {
        bool any = _gradesActive || s_types.Count > 0 || s_places.Count > 0 || System.Array.Exists(s_slots, x => x != null);
        ModHost.Enemies.SpriteColors = any ? ColorsOf : null;
    }

    // the colors sprite k draws in now, by palette (one sprite's over its place's over its type's)
    private ushort[][] ColorsOf(int k) => WithGrade(k, BaseColorsOf(k));

    private ushort[][] BaseColorsOf(int k)
    {
        int type = Ram.sprite_type[k];
        ushort[][] slot = null, place = null, all = null;
        if (s_slots[k] != null)
        {
            if (Ram.sprite_state[k] != 0 && s_slotTypes[k] == type) slot = s_slots[k];
            else s_slots[k] = null;   // (gone: the slot taken by another sprite)
        }
        if (ExtSpriteSlots.IsMods(k))
            return slot;   // (a mod's own sprite: its type is only the one it borrows its rules from)
        int at = Ram.player_is_indoors != 0 ? RoomStore.Here : 0x10000 + Ram.overworld_screen_index;
        if (s_places.TryGetValue(at, out var types)) types.TryGetValue(type, out place);
        s_types.TryGetValue(type, out all);
        if (slot == null && place == null && all == null)
            return null;
        if (place == null && all == null) return slot;
        if (slot == null && all == null) return place;
        if (slot == null && place == null) return all;
        var r = new ushort[8][];
        for (int p = 0; p < 8; p++)
            r[p] = slot?[p] ?? place?[p] ?? all?[p];
        return r;
    }

    /// <summary>The sprite palette (0-7) a game sprite type takes.</summary>
    public int Of(SpriteId type) => (int)type is int spriteType and >= 0 and < 0xF3 ? ZeldaGame.Sprite.kSpriteInit_Flags3[spriteType] >> 1 & 7 : 0;

    /// <summary>The three changing sprite palettes (palette 0's, 5's, 6's left half) of a room palette (header byte 1).</summary>
    public (int Sp0, int Sp5, int Sp6) OfRoomPalette(int palette) => Triforge.ZeldaGame.Dungeon.SpritePalettesOf(palette);

    /// <summary>The three changing sprite palettes of an overworld area's sprite palette number (its byte of
    /// kOverworldSpritePalettes; -1: the area keeps the one shown before) in a world.</summary>
    public (int Sp0, int Sp5, int Sp6) OfAreaPalette(int palette, bool darkWorld) =>
        (darkWorld ? 3 : 1, LoadGfx.kOwSprPalInfo[palette * 2], LoadGfx.kOwSprPalInfo[palette * 2 + 1]);

    /// <summary>The 7 colors (1-7) of changing sprite palette <paramref name="row"/> (0, 5 or 6) number <paramref name="set"/>
    /// (as <see cref="OfRoomPalette"/> gives them), read as the game reads them (past its table, on into the next ones
    /// of the ROM); null past those.</summary>
    public int[] Colors(int row, int set)
    {
        // the ROM's order: the palette 0 sets (12), the misc sprites' (11), the palette 5 / 6 sets (24)
        var words = new List<ushort>();
        foreach (var name in new[] { "kPalette_SpriteAux3", "kPalette_MiscSprite_Indoors", "kPalette_SpriteAux1" })
        {
            var t = GameData.Instance.Assets.Get(name);
            for (int i = 0; i + 1 < t.Length; i += 2)
                words.Add(System.BitConverter.ToUInt16(t, i));
        }
        int at = (row == 0 ? 0 : 84 + 77) + set * 7;
        if (set < 0 || at + 7 > words.Count)
            return null;
        var c = new int[7];
        for (int i = 0; i < 7; i++)
            c[i] = words[at + i];
        return c;
    }

    // The palettes the game loaded with the last entrance (its room's palette's): the game keeps them from room to
    // room; a room whose sprites take another room's (a boss moved: Game.Rules.Bosses) has those loaded as Link comes in, the
    // others those again.
    private (int, int, int)? s_entrance;

    /// <summary>A state was loaded: Link came into its place by a door of its own.</summary>
    internal void StateLoaded() => s_entrance = null;

    internal void RoomEntered(int room, bool loaded)
    {
        int from = ModHost.Enemies.SpritePalettesFrom?.Invoke(room) ?? -1;
        if (loaded)
            s_entrance = Triforge.ZeldaGame.Dungeon.SpritePalettesOf(RoomRegistry.Instance.Get(room).Palette);
        // (after a state: those its room came back with, or in a room that takes another's those of the room behind the door)
        s_entrance ??= from < 0 ? (Ram.palette_sp0l, Ram.palette_sp5l, Ram.palette_sp6l)
            : Triforge.ZeldaGame.Dungeon.SpritePalettesOf(RoomRegistry.Instance.Get(Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, Ram.which_entrance)).Palette);
        (int, int, int) want = from >= 0 ? Triforge.ZeldaGame.Dungeon.SpritePalettesOf(from) : s_entrance.Value;
        if (want == (Ram.palette_sp0l, Ram.palette_sp5l, Ram.palette_sp6l))
            return;
        (Ram.palette_sp0l, Ram.palette_sp5l, Ram.palette_sp6l) = ((byte)want.Item1, (byte)want.Item2, (byte)want.Item3);
        LoadGfx.ReloadSpriteAuxPalettes();
        ModLog.Write("game", $"room {room:x}: sprite palettes {want.Item1} {want.Item2} {want.Item3}");
    }
}
