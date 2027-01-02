using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// A game sprite drawn with its own pictures (SpritePictures: its graphics and colours as the game loads them where it
/// lives), the picture of what it does now (its sprite_graphics and sprite_D), mirrored as the game mirrors it: so that a
/// sprite shows right where the place it is in has not loaded its sheets or its colours (an edited game data's sprite put
/// anywhere, an event's).
/// </summary>
internal sealed class OwnPicturesLook : ILook
{
    private readonly SpritePictures _pictures;

    public OwnPicturesLook(SpriteId type) => _pictures = Game.Sprites[type].Pictures;

    public void Draw(Actor actor, int priority)
    {
        if (actor is not Sprite s || s.Slot < 0 || s.Slot >= 16) return;
        int k = s.Slot;
        var f = _pictures.Frame(sprite_graphics[k], sprite_D[k]) ?? _pictures.Frame(0);
        f?.Draw(actor.X, actor.Y, actor.Z, (sprite_oam_flags[k] & 0x40) != 0, priority);
    }
}

/// <summary>
/// A game sprite's own graphics anywhere: the video memory's sprite tiles and the 128 sprite colours its first picture
/// was captured with (where it lives, SpritePictures), handed to the PPU as a bank for its OAM entries (as the open
/// world draws a neighbouring area's sprites). The game draws the sprite itself, as ever (its pieces' order, the wide
/// view, the camera, the HUD); only the tiles and colours its entries read are its own.
/// </summary>
internal static class OwnGraphics
{
    private static readonly Dictionary<SpriteId, Triforge.Snes.Ppu.AreaBank> s_banks = new();   // (as captured, given to nobody yet)
    private static readonly HashSet<SpriteId> s_given = new();   // the types drawn with theirs everywhere
    private static readonly ConditionalWeakTable<Sprite, Triforge.Snes.Ppu.AreaBank> s_authored = new();
    private static readonly ConditionalWeakTable<SpriteFrame, Triforge.Snes.Ppu.AreaBank> s_referenceBanks = new();

    // An authored actor has no native placement carrying its area's bank. In particular, a type existing
    // in a neighbouring area does not mean its sheets are loaded at this event's position.
    internal static void GiveActor(Sprite actor) => GiveActor(actor, actor.GameType);
    private static void GiveActor(Sprite actor, SpriteId source)
    {
        if (BankOf(source) is { } bank) BindActor(actor, bank);
    }

    internal static bool GivePlacedActor(Sprite actor)
    {
        // The tile room reuses the Pirogusu slot with its own sheets and palette.
        var frame = actor.GameType == SpriteId.Pirogusu && actor.Slot >= 0 && sprite_E[actor.Slot] != 0
            ? SpritePictures.ForPlacement(actor.GameType, flyingTile: true).Frame(0, 0, 1)
            : SpritePlacementArt.Reference(actor.GameType, indoors: player_is_indoors != 0)?.Frame;
        if (frame?.SpriteVram == null || frame.Colours.Length < 128) return false;
        BindActor(actor, s_referenceBanks.GetValue(frame, BankFromFrame));
        var palettes = Game.Graphics.SpritePalettes;
        int row = SpritePlacementArt.PaletteOf(actor.GameType, frame);
        if (row != palettes.Of(actor.GameType) && palettes.ColorsSet(actor.GameType, row) == null &&
            palettes.ColorsSet(actor.GameType) is { } colors)
            palettes.SetColors(actor, row, colors);
        return true;
    }

    private static void BindActor(Sprite actor, Triforge.Snes.Ppu.AreaBank bank)
    {
        s_authored.Remove(actor); s_authored.Add(actor, bank); HookOn();
    }

    private static bool s_on;

    // An authored projectile can be fired by any enemy. It must not borrow that enemy's unrelated sheets.
    // Native parent-spawned projectiles still use their original inheritance, including boss-specific forms.
    internal static void GiveShot(Sprite shot)
    {
        if (shot.ModType != null) return;
        SpriteId? source = shot.GameType switch
        {
            SpriteId.FireballZora => SpriteId.WalkingZora, SpriteId.Stalfos when sprite_A[shot.Slot] == 1 => SpriteId.Stalfos,
            SpriteId.OctorokRock => SpriteId.Octorok, SpriteId.Arrow => SpriteId.BlueArcher,
            SpriteId.Cannonball => SpriteId.CannonTrooper, SpriteId.HelmasaurFireball => SpriteId.HelmasaurKing,
            SpriteId.AgahnimBalls => SpriteId.Agahnim, SpriteId.KodongoFire => SpriteId.Kodongo,
            SpriteId.MothulaBeam => SpriteId.Mothula, SpriteId.FallingIce => SpriteId.Kholdstare,
            SpriteId.VitreousLightning => g_ram[0x48e] == 0x20 ? SpriteId.Agahnim : SpriteId.Vitreous,
            _ => null,
        };
        if (source is { } type) GiveActor(shot, type);
    }

    internal static bool IsAuthored(Sprite actor) => s_authored.TryGetValue(actor, out _);

    internal static bool GiveChildOfPlacedActor(Sprite actor)
    {
        if (actor.Maker is not { } maker || !s_authored.TryGetValue(maker, out var bank)) return false;
        var parent = maker.GameType;
        var child = actor.GameType;
        bool sharesArt = child == parent
            || child == SpriteId.LaserEyeLeft && (parent is SpriteId.LaserEyeRight or SpriteId.LaserEyeTop or SpriteId.LaserEyeBottom)
            || child == SpriteId.CannonTrooper && (parent is SpriteId.WallCannonLeft or SpriteId.WallCannonRight
                or SpriteId.WallCannonTop or SpriteId.WallCannonBottom);
        if (!sharesArt) return false;
        BindActor(actor, bank);
        return true;
    }

    /// <summary>
    /// The sprites of <paramref name="type"/> drawn with its own graphics from now on, wherever the original game does
    /// not place that type (the sprite's type is the reference, not its slot: the open world moves sprites between
    /// slots and areas). False: none captured.
    /// </summary>
    public static bool Give(SpriteId type)
    {
        if (BankOf(type) == null) return false;
        s_given.Add(type);
        HookOn();
        return true;
    }

    // the game asks each sprite's bank from now on
    private static void HookOn()
    {
        if (!s_on)
        {
            s_on = true;
            ModHost.Enemies.SpriteOwnBank = k =>
            {
                // (a boss's explosions are sprites of type 0, a raven, that blow up: the graphics that are always loaded)
                if (sprite_state[k] == 0 || sprite_state[k] == 4 && sprite_A[k] != 0) return null;
                if (ActorTable.Peek(k) is { } actor && s_authored.TryGetValue(actor, out var own)) return own;
                var t = (SpriteId)sprite_type[k];
                if (Inherited(k) is { } kin && kin.Type == t) return kin.Bank;
                return s_given.Contains(t) && s_banks.TryGetValue(t, out var bank) && bank != null && !SpriteFit.OriginalHere((int)t) ? bank : null;
            };
        }
    }

    // a sprite with no pictures of its own (spawned by another: Vitreous's eyes and lightning, a boss's parts, its
    // shots), out of the place its maker lives in: its maker's graphics, the slot's until another type is there
    // (every slot: the game's 16 and the mods' extra ones after them, used when many sprites are out, e.g. several bosses)
    private static (SpriteId Type, Triforge.Snes.Ppu.AreaBank Bank)?[] s_inherited = new (SpriteId, Triforge.Snes.Ppu.AreaBank)?[16];

    private static (SpriteId Type, Triforge.Snes.Ppu.AreaBank Bank)? Inherited(int k) => k >= 0 && k < s_inherited.Length ? s_inherited[k] : null;

    /// <summary>
    /// Slot <paramref name="k"/>'s new sprite, which has no pictures of its own, drawn with the graphics of the sprite
    /// drawn with its own nearest to it (the one that made it: a sprite spawns where its maker is), if one is near.
    /// </summary>
    public static bool Inherit(int k, SpriteId type)
    {
        int slots = ActorTable.SlotCount;
        if (k < 0 || k >= slots) return false;
        if (s_inherited.Length < slots) Array.Resize(ref s_inherited, slots);
        s_inherited[k] = null;
        // (a pot, a bush or a stone Link lifted: no foe made it, its graphics are the place's)
        if (type == SpriteId.ThrownItem) return false;
        int x = sprite_x_lo[k] | sprite_x_hi[k] << 8, y = sprite_y_lo[k] | sprite_y_hi[k] << 8;
        Triforge.Snes.Ppu.AreaBank best = null;
        // (within 64 pixels: a sprite is made where its maker is, give or take its own offset - Vitreous's eyes around
        // it; farther, it is another sprite put there, whose graphics would draw it wrong: the place's own, then)
        int bestDist = 64 * 64;
        for (int j = 0; j < slots; j++)
        {
            if (j == k || sprite_state[j] == 0) continue;
            var tj = (SpriteId)sprite_type[j];
            var bank = Inherited(j) is { } kin && kin.Type == tj ? kin.Bank
                : !SpriteFit.OriginalHere((int)tj) && Game.Sprites[tj].Pictures.Exists ? BankOf(tj) : null;
            if (bank == null) continue;
            int dx = (sprite_x_lo[j] | sprite_x_hi[j] << 8) - x, dy = (sprite_y_lo[j] | sprite_y_hi[j] << 8) - y;
            if (dx * dx + dy * dy < bestDist) { bestDist = dx * dx + dy * dy; best = bank; }
        }
        if (best == null) return false;
        s_inherited[k] = (type, best);
        HookOn();
        return true;
    }

    /// <summary>Two slots' sprites exchanged: the graphics their makers gave them too.</summary>
    public static void SlotsSwapped(int a, int b)
    {
        if (s_inherited.Length < ActorTable.SlotCount) Array.Resize(ref s_inherited, ActorTable.SlotCount);
        (s_inherited[a], s_inherited[b]) = (s_inherited[b], s_inherited[a]);
    }

    /// <summary>A sprite's own bank in words (tests): its tiles' nonzero words at the low sheets and the sprite set, its nonzero colours.</summary>
    internal static string Describe(SpriteId type)
    {
        var b = BankOf(type);
        if (b == null) return $"{type}: no bank";
        int lo = b.LowChars.Count(w => w != 0), ob = b.ObjChars.Count(w => w != 0), co = b.Colors.Skip(0x80).Count(c => c != 0);
        return $"{type}: low {lo} obj {ob} colours {co} rows " + string.Join("/", Enumerable.Range(0, 8).Select(r => string.Join(",", Enumerable.Range(1, 3).Select(i => b.ObjRows[r][i].ToString("X4")))));
    }

    private static Triforge.Snes.Ppu.AreaBank BankOf(SpriteId type)
    {
        if (s_banks.TryGetValue(type, out var known)) return known;
        // (some show nothing in their first moment - a Geldman, a Leever, a Blob, a Wizzrobe, a StalfosKnight, under the floor or
        // unseen yet: their graphics are taken from a later one)
        var pictures = Game.Sprites[type].Pictures;
        var f = pictures.Frame(0) ?? pictures.Frame(2, 0, 1) ?? pictures.Frame(2, 0, 2);
        return s_banks[type] = BankFromFrame(f);
    }

    private static Triforge.Snes.Ppu.AreaBank BankFromFrame(SpriteFrame frame)
    {
        if (frame?.SpriteVram == null || frame.Colours.Length < 128) return null;
        var bank = new Triforge.Snes.Ppu.AreaBank { LowChars = new ushort[Triforge.Snes.Ppu.AreaBank.LowWords] };
        Array.Copy(frame.SpriteVram, 0, bank.LowChars, 0, bank.LowChars.Length);
        Array.Copy(frame.SpriteVram, Triforge.Snes.Ppu.AreaBank.ObjFirst - Triforge.Snes.Ppu.AreaBank.LowFirst, bank.ObjChars, 0, bank.ObjChars.Length);
        for (int c = 0; c < 128; c++) bank.Colors[0x80 + c] = frame.Colours[c];
        bank.MakeRows();
        return bank;
    }
}

/// <summary>
/// Whether a sprite shows right where it is: the sheets its pictures take (the four slots of the sprite graphics set, the
/// misc sheet) loaded there, and its palettes' colours the same. A sprite that would not gets its own pictures
/// (<see cref="OwnGraphics"/>: its own tiles and colours, drawn by the game) — every graphic brings what it needs.
/// </summary>
internal static class SpriteFit
{
    private static bool s_on;
    public static bool IsOn => s_on;
    private static readonly HashSet<SpriteId> s_told = new();
    private static string Why;

    // the sprite types the original game places in each area ((false, area)) and room ((true, room)): those are drawn by
    // the game there (a type may look otherwise in another place: the uncle and the priest are one type)
    private static HashSet<(bool Room, int Place, int Type)> s_original;

    /// <summary>
    /// Every sprite that appears from now on checked (the hooks run). <paramref name="originalData"/>: the original game
    /// data an edited one was made from (its zelda3_assets.dat), whose placed sprites the game draws as ever.
    /// </summary>
    public static void Start(string originalData, bool loadedIsOriginal = false)
    {
        if (s_on) return;
        s_on = true;
        s_original = OriginalPlacements(originalData, loadedIsOriginal);
        if (s_original != null) SpritePictures.UseOriginal(originalData);   // (its pictures taken where the original game puts it)
        Game.Events.Sprites.Spawned.Subscribe(e => Check(e.Sprite));
        // (a state loaded: its sprites did not appear, they are there)
        Game.Events.Game.StateLoaded.Subscribe(_ =>
        {
            for (int k = 0; k < ActorTable.SlotCount; k++)
                if (sprite_state[k] != 0) Check(ActorTable.At(k) as Sprite);
        });
        BossesAway.Start(anywhere: true);   // (a boss put away from its room: its room's slots and state)
    }

    public static void Check(Sprite s)
    {
        if (s == null || s.ModType != null || s.Slot < 0) return;
        if (OwnGraphics.IsAuthored(s) || OwnGraphics.GiveChildOfPlacedActor(s)) return;
        var type = (SpriteId)sprite_type[s.Slot];
        bool room = player_is_indoors != 0;
        if (s_original != null && Original(room, room ? dungeon_room_index : overworld_area_index, (int)type)) return;
        if (room && s.MakerType == null && SpritePictures.HasDungeonSource(type) && OwnGraphics.GivePlacedActor(s)) return;
        if (!room && type == SpriteId.Boulder)
        {
            // The native mountain spawner already has the right area graphics.
            if (byte_7E0FFD == 0) OwnGraphics.GivePlacedActor(s);
            return;
        }
        // its own graphics always (not only where they differ now: the open world loads another area's sheets as Link
        // walks on, under a sprite that fitted where it appeared)
        bool fits = Fits(type);
        if (!Game.Sprites[type].Pictures.Exists)
        {
            // A directly placed trap may use tiles normally loaded by a different sprite.
            if (s.MakerType == null && OwnGraphics.GivePlacedActor(s)) return;
            if (OwnGraphics.Inherit(s.Slot, type) && s_told.Add(type)) ModLog.Write("pictures", $"{type}: drawn with the graphics of the sprite that made it");
            return;
        }
        if (!OwnGraphics.Give(type)) return;
        if (!fits && s_told.Add(type)) ModLog.Write("pictures", $"{type}: drawn with its own graphics here ({Why})");
    }

    /// <summary>The original game places this sprite type where Link is (or in a neighbouring area outdoors).</summary>
    public static bool OriginalHere(int type)
    {
        if (!s_on) s_original ??= OriginalPlacements(null, loaded: true);
        if (s_original == null) return false;
        bool room = player_is_indoors != 0;
        return Original(room, room ? dungeon_room_index : overworld_area_index, type);
    }

    // placed there by the original game (outdoors: there or in a neighbouring area, whose sprites the open world brings in)
    private static bool Original(bool room, int place, int type)
    {
        if (room) return s_original.Contains((true, place, type));
        int world = place & 0x40, cell = place & 0x3f, x = cell & 7, y = cell >> 3;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx > 7 || ny > 7) continue;
                if (s_original.Contains((false, world | ny << 3 | nx, type))) return true;
            }
        return place >= 0x80 && s_original.Contains((false, place, type));
    }

    // the original game data's placed sprites: kOverworldSprites (3 steps x 144 areas: y, x, type ... 0xff) and
    // kDungeonSprites (a room's: a sort byte, then y, x, type ... 0xff; an overlord left out)
    private static HashSet<(bool, int, int)> OriginalPlacements(string path, bool loaded)
    {
        var set = new HashSet<(bool, int, int)>();
        try
        {
            Dictionary<string, byte[]> a;
            if (path == null && !loaded) return null;
            if (path == null)
                a = new[] { "kOverworldSprites", "kOverworldSpriteOffs", "kDungeonSprites", "kDungeonSpriteOffs" }
                    .ToDictionary(n => n, n => GameData.Instance.Assets.GetOriginal(n));
            else if (!System.IO.File.Exists(path)) return null;
            else a = ReadAssets(path);
            byte[] ows = a["kOverworldSprites"], owo = a["kOverworldSpriteOffs"], ds = a["kDungeonSprites"], dso = a["kDungeonSpriteOffs"];
            for (int i = 0; i * 2 + 1 < owo.Length; i++)
                for (int at = owo[i * 2] | owo[i * 2 + 1] << 8; at + 2 < ows.Length && ows[at] != 0xff; at += 3)
                    set.Add((false, i % 144, ows[at + 2]));
            for (int r = 0; r * 2 + 1 < dso.Length; r++)
                for (int at = (dso[r * 2] | dso[r * 2 + 1] << 8) + 1; at + 2 < ds.Length && ds[at] != 0xff; at += 3)
                    if ((ds[at + 1] & 0xe0) != 0xe0) set.Add((true, r, ds[at + 2]));
            return set;
        }
        catch (Exception e) { ModLog.Write("pictures", $"the original game's sprites not read ({e.Message})"); return null; }
    }

    // a game data file's assets by name ("Zelda3_v0", 80 bytes of header, the count, the names' length, the sizes, the
    // names, then each asset 4-aligned)
    internal static Dictionary<string, byte[]> ReadAssets(string path)
    {
        byte[] d = System.IO.File.ReadAllBytes(path);
        int count = (int)BitConverter.ToUInt32(d, 80), keyLen = (int)BitConverter.ToUInt32(d, 84);
        int namesAt = 88 + count * 4;
        var names = System.Text.Encoding.UTF8.GetString(d, namesAt, keyLen).Split('\0');
        var all = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        long offset = namesAt + keyLen;
        for (int i = 0; i < count; i++)
        {
            int size = (int)BitConverter.ToUInt32(d, 88 + i * 4);
            offset = (offset + 3) & ~3L;
            all[names[i]] = d.AsSpan((int)offset, size).ToArray();
            offset += size;
        }
        return all;
    }

    /// <summary>The sprite's first picture's sheets and colours are the ones loaded now.</summary>
    public static bool Fits(SpriteId type)
    {
        var pics = Game.Sprites[type].Pictures;
        if (!pics.Exists) return true;
        var f = pics.Frame(0);
        if (f == null || f.Pieces.Length == 0) return true;
        int[] now = { -1, misc_sprites_graphics_index, 6, 7, sprite_gfx_subset_0, sprite_gfx_subset_1, sprite_gfx_subset_2, sprite_gfx_subset_3 };
        foreach (var p in f.Pieces)
        {
            int block = (p.Char & 0x1ff) >> 6;
            if (block >= 1 && block < 8 && f.BlockSheets.Length > block && f.BlockSheets[block] != now[block]) { Why = $"block {block}: its sheet 0x{f.BlockSheets[block]:X2}, here 0x{now[block]:X2}"; return false; }
        }
        // the colours its picture shows (only those: a palette's other colours change from place to place)
        var shown = new HashSet<uint>(f.Image.GetPixels().Where(c => (c >> 24) != 0));
        foreach (int pal in f.Pieces.Select(p => p.Pal).Distinct())
            for (int i = 1; i < 16; i++)
            {
                if (f.Colours.Length <= pal * 16 + i) break;
                ushort want = f.Colours[pal * 16 + i];
                if (want != Get_aux_palette_buffer(0x80 + pal * 16 + i) && shown.Contains(Colors.FromSnes(want))) { Why = $"palette {pal} colour {i}: {want:X4}, here {Get_aux_palette_buffer(0x80 + pal * 16 + i):X4}"; return false; }
            }
        return true;
    }
}
