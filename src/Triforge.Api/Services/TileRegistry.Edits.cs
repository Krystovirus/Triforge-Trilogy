using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

namespace Triforge.Api;

// A tile changed wherever the game uses it.
public sealed partial class TileRegistry
{
    private readonly record struct Edit(TilePatch With, TileBehavior? Does);

    private readonly Dictionary<(int Area, int Tile), Edit> s_mapEdits = new();                       // (area -1: all)
    private readonly Dictionary<(int TileSet, int Number), (TileLook Look, TileBehavior? Does)> s_roomEdits = new();
    private readonly Dictionary<int, int> s_tileSets = new();   // by room

    /// <summary>
    /// Changes a 16 x 16 tile of the overworld's maps everywhere it is used, in one area or in all: another picture, other colors, another tile. To change
    /// only some places, put it there with <see cref="SetPatch"/> instead: the tile itself stays as it is.
    /// <code>
    /// // every bush of the game in the colors of the Dark World, and one tile drawn new
    /// var tiles = Game.World.Tiles;
    /// tiles.SetTile(OverworldTile.Bush, TilePatch.OfTile(AreaId.Pyramid, OverworldTile.Bush));
    /// tiles.SetTile((OverworldTile)0x35, TilePatch.OfPicture(ModImage.Load(ctx.PathOf("Content/flowers.png"), 16, 16)));
    /// </code>
    /// </summary>
    /// <param name="tile">Which.</param>
    /// <param name="with">What is shown for it: 2 x 2 tiles; where the patch has none, the game's. Null: the game's again.</param>
    /// <param name="area">Only in this area; null: in all, and in the mods' worlds.</param>
    /// <param name="behavior">What it does from now on; null: as ever (a bush is still cut).</param>
    public void SetTile(OverworldTile tile, TilePatch with, AreaId? area = null, TileBehavior? behavior = null)
    {
        if (with != null && (with.Width != 2 || with.Height != 2)) throw new ArgumentException($"{with.Width} x {with.Height}: a map tile is 2 x 2 tiles", nameof(with));
        var key = (area is { } a ? (int)a : -1, (int)tile);
        if (with == null) s_mapEdits.Remove(key);
        else s_mapEdits[key] = new(with, behavior);
        UpdateOutdoorProbe();
        UpdatePainter();
    }

    /// <summary>
    /// Changes an 8 x 8 tile of the rooms in every room with that tile set: it is shown as the look has the tile of the same number
    /// (<see cref="TileLook.WithTile"/>, <see cref="TileLook.WithTileColors"/>, another palace's).
    /// </summary>
    /// <param name="tileSet">The rooms' (<see cref="RoomDefinition.TileSet"/>).</param>
    /// <param name="number">The tile's number, 0-1023 (<see cref="RoomDrawing.TileAt"/>, bits 0-9).</param>
    /// <param name="look">Null: the game's again.</param>
    /// <param name="behavior">What it does from the next time Link comes in; null: as ever.</param>
    public void SetTileInRooms(int tileSet, int number, TileLook look, TileBehavior? behavior = null)
    {
        if ((uint)number >= 1024) throw new ArgumentOutOfRangeException(nameof(number), $"{number}: 0 to 1023");
        if (look == null) s_roomEdits.Remove((tileSet, number));
        else s_roomEdits[(tileSet, number)] = (look, behavior);
        UpdatePainter();
    }

    private bool HasEdits => s_mapEdits.Count != 0 || s_roomEdits.Count != 0;

    // By the area the tile is in (with Open World on, that of its place).
    private bool EditOf(int tile, int x, int y, out Edit edit)
    {
        edit = default;
        if (s_mapEdits.Count == 0 || tile < 0) return false;
        return s_mapEdits.TryGetValue((AreaOf(x, y), tile), out edit) || s_mapEdits.TryGetValue((-1, tile), out edit);
    }

    private static int AreaOf(int x, int y) => ModWorldRegistry.Instance.Current != null ? -1 : (y >> 9 & 7) << 3 | x >> 9 & 7 | (Ram.savegame_is_darkworld != 0 ? 0x40 : 0);

    // What an edited tile of the map shows there.
    private (TileLook Look, int Word)? EditOutdoors(ShownTile shown)
    {
        if (s_mapEdits.Count == 0 || shown.MapTile is not { } tile || !EditOf((int)tile, shown.X, shown.Y, out var edit)) return null;
        int tx = shown.X >> 3 & 1, ty = shown.Y >> 3 & 1;
        return edit.With[tx, ty] is >= 0 and var word ? (edit.With.LookAt(tx, ty), word) : null;
    }

    private int TileSetOf(int room)
    {
        if (!s_tileSets.TryGetValue(room, out int set))
            s_tileSets[room] = set = RoomRegistry.Instance.Get(room).TileSet;
        return set;
    }

    private TileLook EditIndoors(int room, int word) =>
        s_roomEdits.Count != 0 && s_roomEdits.TryGetValue((TileSetOf(room), word & 0x3ff), out var edit) ? edit.Look : null;

    // The behaviors that came with the edits of a room's tiles.
    private void ApplyEditedBehaviors(int room)
    {
        if (s_roomEdits.Count == 0) return;
        int set = TileSetOf(room);
        for (int t = 0; t < RoomPieces.Tiles; t++)
            if (s_roomEdits.TryGetValue((set, Ram.Get_dung_bg2(t) & 0x3ff), out var edit) && edit.Does is { } does)
                Ram.Set_dung_bg2_attr_table(t, (byte)does);
    }
}
