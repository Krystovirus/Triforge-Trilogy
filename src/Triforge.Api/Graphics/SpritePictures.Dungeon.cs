using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

public sealed partial class SpritePictures
{
    // Room membership is editable. An early room with a newly placed trap must never
    // become the art reference for everything it spawns. Keep placement captures
    // separate from InRoom(), which deliberately shows the room's local graphics.
    private static byte[] s_headers, s_headerOffsets;
    private bool _placement, _flyingTile;
    private (byte Palette, byte Set)? _sourceStyle;

    private readonly record struct Home(int Room, byte Palette, byte Set, TrapKind Trap = TrapKind.None);

    // Fallbacks for standalone projects without their parent data. These select
    // the game's own sheets and colors, including the project's edits to those sheets.
    private static readonly Dictionary<SpriteId, Home> s_homes = new()
    {
        [SpriteId.Cannonball] = new(0xb9, 0x0b, 0x08, TrapKind.RollingBalls),
        [SpriteId.YellowStalfos] = new(0x0a, 0x0f, 0x19, TrapKind.FallingStalfos),
        [SpriteId.Wallmaster] = new(0x39, 0x0d, 0x13, TrapKind.Wallmasters),
        [SpriteId.Pirogusu] = new(0x36, 0x0a, 0x11, TrapKind.PirogusuOfLeftWall),
        [SpriteId.Zoro] = new(0x04, 0x18, 0x26, TrapKind.Zoros),
        [SpriteId.AntiFairy] = new(0x09, 0x0f, 0x19),
        [SpriteId.AntiFairy2] = new(0x09, 0x0f, 0x19),
        [SpriteId.CrystalSwitch] = new(0x04, 0x18, 0x26),
        [SpriteId.SparkClockwise] = new(0x27, 0x06, 0x19),
        [SpriteId.SparkCounterClockwise] = new(0x3d, 0x1a, 0x0c),
        [SpriteId.RollerDownFirst] = new(0x04, 0x18, 0x26),
        [SpriteId.RollerUpFirst] = new(0x04, 0x18, 0x26),
        [SpriteId.RollerRightFirst] = new(0x04, 0x18, 0x26),
        [SpriteId.RollerLeftFirst] = new(0x04, 0x18, 0x26),
        [SpriteId.Beamos] = new(0x53, 0x04, 0x0a),
        [SpriteId.DebirandoPit] = new(0x83, 0x09, 0x0a),
        [SpriteId.WallCannonLeft] = new(0x75, 0x09, 0x0a),
        [SpriteId.WallCannonRight] = new(0x75, 0x09, 0x0a),
        [SpriteId.WallCannonTop] = new(0x5c, 0x1b, 0x0a),
        [SpriteId.WallCannonBottom] = new(0x5c, 0x1b, 0x0a),
        [SpriteId.BigSpike] = new(0x3d, 0x1a, 0x0c),
        [SpriteId.FireBarClockwise] = new(0x17, 0x06, 0x19),
        [SpriteId.FireBarCounterClockwise] = new(0x67, 0x0d, 0x13),
        [SpriteId.AntiFairyCircle] = new(0xb8, 0x0b, 0x08),
        [SpriteId.SpikeBlock] = new(0x1a, 0x0f, 0x19),
        [SpriteId.Bumper] = new(0x17, 0x06, 0x19),
        [SpriteId.LaserEyeLeft] = new(0xc3, 0x11, 0x1d),
        [SpriteId.LaserEyeRight] = new(0x13, 0x18, 0x26),
        [SpriteId.LaserEyeTop] = new(0x23, 0x18, 0x26),
        [SpriteId.LaserEyeBottom] = new(0xc3, 0x11, 0x1d),
        [SpriteId.FourWayShooter] = new(0x26, 0x0a, 0x11),
    };

    internal static bool HasDungeonSource(SpriteId id) => s_homes.ContainsKey(id);
    internal static SpritePictures ForPlacement(SpriteId id, bool flyingTile = false)
    {
        if (!HasDungeonSource(id)) return Of(id);
        flyingTile &= id == SpriteId.Pirogusu;
        var key = (id, flyingTile ? -3 : -2);
        if (!s_all.TryGetValue(key, out var pictures))
            s_all[key] = pictures = new SpritePictures(id, null) { _placement = true, _flyingTile = flyingTile };
        return pictures;
    }

    // Only for the isolated picture capture. Match the flags set by the room
    // mechanism after spawning, without running its collision or map changes.
    private void PrepareTrapPicture(int k)
    {
        switch (Id)
        {
            case SpriteId.YellowStalfos:
                // A successful landing. The capture origin itself can be in a wall.
                sprite_A[k] = 1;
                sprite_C[k] = 10;
                sprite_flags3[k] |= 64;
                break;
            case SpriteId.Pirogusu:
                sprite_E[k] = (byte)(_flyingTile ? 1 : 0);
                if (!_flyingTile) break;
                sprite_ai_state[k] = 1;
                sprite_flags2[k] = 4;
                sprite_oam_flags[k] = 1;
                break;
            case SpriteId.Zoro:
                sprite_E[k] = sprite_C[k] = 1;
                sprite_flags2[k] = 32;
                sprite_oam_flags[k] = 13;
                break;
        }
    }

    private void SelectDungeonSource()
    {
        var home = _flyingTile ? new Home(0x43, 0x04, 0x0a, TrapKind.FlyingTiles) : s_homes[Id];
        _room = home.Room;
        _sourceStyle = (home.Palette, home.Set);
        if (s_origRooms == null || s_origRoomOffs == null || s_headers == null || s_headerOffsets == null) return;
        // Prefer the original version's placements, even when the edited room
        // changed its own header or removed the last occurrence of a mechanism.
        int want = home.Trap != TrapKind.None ? (int)home.Trap : (int)(Id switch
        {
            SpriteId.RollerUpFirst => SpriteId.RollerDownFirst,
            SpriteId.AntiFairy2 => SpriteId.AntiFairy,
            SpriteId.LaserEyeBottom => SpriteId.LaserEyeLeft,
            _ => Id,
        });
        for (int r = 0; r < 0x128 && r * 2 + 1 < s_origRoomOffs.Length && r * 2 + 1 < s_headerOffsets.Length; r++)
        {
            int pos = (s_origRoomOffs[r * 2] | s_origRoomOffs[r * 2 + 1] << 8) + 1;
            for (; pos + 2 < s_origRooms.Length && s_origRooms[pos] != 0xff; pos += 3)
            {
                bool trap = (s_origRooms[pos + 1] & 0xe0) == 0xe0;
                if (trap != (home.Trap != TrapKind.None) || s_origRooms[pos + 2] != want) continue;
                int h = s_headerOffsets[r * 2] | s_headerOffsets[r * 2 + 1] << 8;
                if (h + 3 >= s_headers.Length) continue;
                _room = r;
                _sourceStyle = (s_headers[h + 1], s_headers[h + 3]);
                return;
            }
        }
    }
}
