using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>The native artwork used both by the map catalog and by sprites placed as events.</summary>
internal static class SpritePlacementArt
{
    // Additional figures only seen as children or in particular scenes.
    private static readonly Dictionary<int, (int Parent, int Room, int Area)> s_sources = new()
    {
        [0x02] = (0xA7, -1, -1), [0x0C] = (0x08, -1, -1), [0x10] = (0x0F, -1, -1),
        [0xBE] = (0xBD, -1, -1), [0xA3] = (0xA2, -1, -1),
        [0x76] = (-1, 0x80, -1), [0xDF] = (-1, 0x12, -1), [0xE6] = (-1, 0x12, -1), [0xAB] = (-1, 0x5A, -1),
        [0xEA] = (-1, 0xC8, -1), [0xE5] = (-1, 0xC8, -1),
        [0xD6] = (-1, 0x00, -1), [0xD7] = (-1, 0x00, -1), [0xCE] = (-1, 0xAC, -1), [0xB6] = (-1, -1, 0x5E),
    };

    // A visible pose for creatures that start hidden or obscured.
    private static readonly Dictionary<int, (int Graphics, int Direction, int Behavior)> s_poses = new()
    {
        [0x3F] = (0, 2, -1), [0x47] = (0x10, 2, 2), [0x49] = (4, 2, 2), [0x56] = (4, 2, -1), [0x71] = (9, 0, 2),
    };
    private static readonly (int Graphics, int Behavior)[] s_visibleTries = { (0, -1), (1, -1), (0, 1), (0, 3) };

    internal static (int Graphics, int Direction, int Behavior)? FeaturedPose(int type) =>
        s_poses.TryGetValue(type, out var pose) ? pose : null;

    internal static bool IsHiddenTrap(SpriteId type) => type is SpriteId.Medusa or SpriteId.FourWayShooter;

    // A number of native draw routines pick a different palette from their setup flags.
    internal static int PaletteOf(SpriteId type, SpriteFrame frame) =>
        frame is { Pieces.Length: > 0 } ? frame.Pieces.GroupBy(p => p.Pal).OrderByDescending(g => g.Count()).First().Key
            : Game.Graphics.SpritePalettes.Of(type);

    // These native roles are selected by a specific room or vanilla quest. A field placement uses the pictured figure.
    internal static bool UseFieldFigure(SpriteId type) => type is SpriteId.KakarikoAdult or SpriteId.PurpleChest;

    private static readonly Dictionary<(SpriteId Type, bool Indoors), (SpritePictures Pictures, SpriteFrame Frame)?> s_references = new();
    private static int s_referenceRevision = -1;

    internal static (SpritePictures Pictures, SpriteFrame Frame)? Reference(SpriteId type, bool indoors = false)
    {
        if (s_referenceRevision != SpritePictures.SourceRevision)
        {
            s_references.Clear();
            s_referenceRevision = SpritePictures.SourceRevision;
        }
        var key = (type, indoors);
        if (!s_references.TryGetValue(key, out var reference))
            s_references[key] = reference = FindReference(type, indoors);
        return reference;
    }

    private static (SpritePictures Pictures, SpriteFrame Frame)? FindReference(SpriteId type, bool indoors)
    {
        var native = SpritePictures.ForPlacement(type);
        var pictures = type == SpriteId.Boulder && !indoors ? SpritePictures.OutdoorBoulder : native;
        if (FirstVisible(pictures, type) is { } existing) return (pictures, existing);
        if (!s_sources.TryGetValue((int)type, out var source)) return null;

        int room = source.Room, area = source.Area;
        if (source.Parent >= 0)
        {
            var parent = Game.Sprites[(SpriteId)source.Parent].Pictures;
            if (parent.Room is RoomId r) room = (int)r;
            else if (parent.Area is AreaId a) area = (int)a;
        }
        var donor = room >= 0 ? native.InRoom(room) : area >= 0 ? native.In((AreaId)area) : null;
        return FirstVisible(donor, type) is { } borrowed ? (donor, borrowed) : null;
    }

    internal static SpriteFrame FirstVisible(SpritePictures pictures, SpriteId type)
    {
        if (pictures == null || !pictures.Exists) return null;
        if (FeaturedPose((int)type) is { } pose && Visible(pictures.Frame(pose.Graphics, pose.Direction, pose.Behavior)) is { } featured)
            return featured;
        if (Visible(pictures.Frame(-1, -1)) is { } first) return first;
        foreach (var (graphics, behavior) in s_visibleTries)
            if (Visible(pictures.Frame(graphics, -1, behavior)) is { } frame) return frame;
        return null;
    }

    private static SpriteFrame Visible(SpriteFrame frame) =>
        frame != null && frame.Image.GetPixels().Any(pixel => pixel >> 24 != 0) ? frame : null;
}
