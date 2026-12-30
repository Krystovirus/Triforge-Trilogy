using System;
using Triforge.Modding;
using Triforge.Snes;

namespace Triforge.Api;

/// <summary>
/// Other colors for tiles of the scenery (<see cref="TileRegistry.Recolor"/> and the methods beside it): the game's own
/// graphics are drawn, with the colors a mod gives them, any of the 32768 the console knows, whatever their palette has. It
/// lasts until it is off (<see cref="On"/>) or taken away (<see cref="Remove"/>); the game's data never changes.
/// </summary>
public sealed class TileRecolor
{
    private const ushort NotAsked = 0, Clear = 1;   // (an opaque color has 0x8000)

    private readonly Func<uint, uint> _color;
    private readonly Action<ShownTile> _paint;
    private readonly Func<ShownTile, bool> _where;
    private readonly ushort[] _asked;

    // Where it is: everywhere, or a rectangle of a world's side or of a room (world pixels).
    internal bool HasPlace, IsDark;
    internal ModWorld World;
    internal int Room = -1, Left, Top, Right, Bottom;
    /// <summary>The places it may be meant for, world pixels (null: all of them).</summary>
    internal Func<int, int, bool> IsMeantFor;

    internal TileRecolor(Func<uint, uint> color, Action<ShownTile> paint, Func<ShownTile, bool> where)
    {
        (_color, _paint, _where) = (color, paint, where);
        if (color != null)
            _asked = new ushort[0x8000];
    }

    /// <summary>Whether it shows (true at first).</summary>
    public bool On { get; set; } = true;

    /// <summary>
    /// It changes the pictures the game lays over the land or behind it too: the woods' fog and canopy, the rain, the clouds
    /// (<see cref="ShownTile.IsOverlay"/>). False at first.
    /// </summary>
    public bool Overlays { get; set; }

    /// <summary>
    /// Asks for the colors again: a color function is asked once for each color, and its answer kept. To be called when it
    /// would answer something else (the season changed, a slider moved).
    /// </summary>
    public void Refresh()
    {
        if (_asked != null)
            Array.Clear(_asked);
    }

    /// <summary>Takes it away: the game's colors are back.</summary>
    public void Remove() => TileRegistry.Instance.Remove(this);

    /// <summary>A tile's place is one it may be meant for: quick, before the tile is read.</summary>
    internal bool IsNear(int x, int y)
    {
        if (IsMeantFor != null) return IsMeantFor(x, y);
        if (!HasPlace) return true;
        (x, y) = AsPut(x, y);
        return x + ShownTile.Size > Left && x < Right && y + ShownTile.Size > Top && y < Bottom;
    }

    // A place as it would be in the room it was made for, when another room shows it now (RoomLinks).
    private (int X, int Y) AsPut(int x, int y)
    {
        if (Room < 0 || RoomLinks.Played(Room) is var played && played == Room) return (x, y);
        var rooms = RoomRegistry.Instance;
        return (x - rooms.WorldX(played, 0) + rooms.WorldX(Room, 0), y - rooms.WorldY(played, 0) + rooms.WorldY(Room, 0));
    }

    /// <summary>Changes the tile's colors when it is one of those meant. A mod's function that throws switches it off.</summary>
    internal void Apply(ShownTile tile)
    {
        if (tile.IsOverlay && !Overlays)
            return;
        if (HasPlace && (!IsNear(tile.X, tile.Y)
                         || (Room >= 0 ? tile.Room is not { } r || !RoomLinks.IsIn(Room, (int)r) : tile.Room != null || tile.World != World || tile.IsDarkWorld != IsDark)))
            return;
        try
        {
            if (_where != null && !_where(tile))
                return;
            if (_paint != null)
            {
                _paint(tile);
                return;
            }
            var pixels = tile.Read.Wanted;
            ushort behind = tile.BehindColor, behindThen = behind == 0 ? (ushort)0 : Answer(behind);
            ulong behindAt = 0;
            var (tileX, tileY) = HasPlace ? AsPut(tile.X, tile.Y) : (tile.X, tile.Y);
            for (int i = 0; i < pixels.Length; i++)
            {
                ushort now = pixels[i];
                int x = tileX + i % ShownTile.Size, y = tileY + i / ShownTile.Size;
                if (HasPlace && (x < Left || x >= Right || y < Top || y >= Bottom))
                    continue;
                if ((now & 0x8000) == 0)
                {
                    behindAt |= 1ul << i;
                    continue;
                }
                ushort then = Answer(now);
                if (then == now)
                    continue;
                pixels[i] = then;
                tile.Changed = true;
            }
            if (behindAt != 0 && behindThen != 0 && behindThen != behind)
            {
                tile.BehindColor = behindThen;
                tile.BehindAt |= behindAt;
                tile.Changed = true;
            }
        }
        catch (Exception ex)
        {
            On = false;
            var asker = (Delegate)_paint ?? _color;
            ModLog.Error(ModLoader.OwnerOf(asker.Method.DeclaringType?.Assembly), "a tile's recoloring, now off", ex);
        }
    }

    // The function's color for one of the game's (0: not drawn), asked for once.
    private ushort Answer(ushort now)
    {
        ref ushort asked = ref _asked[now & 0x7fff];
        if (asked == NotAsked)
            asked = ShownTile.FromRgba(_color(ShownTile.ToRgba(now))) is not 0 and var c ? c : Clear;
        return asked == Clear ? (ushort)0 : asked;
    }
}
