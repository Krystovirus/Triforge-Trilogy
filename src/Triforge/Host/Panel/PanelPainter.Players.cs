using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Panel;

/// <summary>The maps with the players who are elsewhere, for the panel and for the players' map (<see cref="PlayersMapScreen"/>).</summary>
internal sealed partial class PanelPainter
{
    // Those who are elsewhere in that world: their heads, under those who are here.
    private static void Far(UiPainter p, bool dark, Func<float, float, Vector2> place, int scale)
    {
        foreach (var far in GamePlayers.Instance.Elsewhere)
            if (far.IsDarkWorld == dark && !(far.MapX == 0 && far.MapY == 0))
            {
                var at = place((far.MapX + 8) / 16f, (far.MapY + 8) / 16f);
                p.Image(far.Head, 0, new Rectangle((int)at.X - 8 * scale, (int)at.Y - 8 * scale, 16 * scale, 16 * scale));
            }
    }

    /// <summary>The whole of one world in a square, with everybody who is there.</summary>
    public void WholeWorld(UiPainter p, Rectangle r, bool dark)
    {
        if (PanelMaps.World(dark) is not { } world)
            return;
        const int kSide = PanelMaps.WorldSide;
        float scale = Math.Min(r.Width, r.Height) / (float)kSide;
        bool mirrored = MirrorWorld.Here;
        var shown = new Rectangle(0, 0, (int)(kSide * scale), (int)(kSide * scale));
        shown.Offset(r.Center.X - shown.Width / 2, r.Center.Y - shown.Height / 2);
        p.DrawPixels(world, new Rectangle(0, 0, kSide, kSide), shown, mirrored, fill: true);
        var (here, at) = PanelMaps.Link();
        p.Clip(shown);
        Marks(p, dark, here == dark ? at : null, (x, y) => new Vector2(mirrored ? shown.Right - x * scale : shown.X + x * scale, shown.Y + y * scale));
        p.Clip(null);
    }

    /// <summary>A floor of the dungeon Link is in, with everybody who is on it.</summary>
    public void WholeFloor(UiPainter p, Rectangle r, int floor)
    {
        _touch.Clear();
        _inside = PanelMaps.InDungeon;
        Dungeon(p, r, PanelMaps.DungeonFloor(_floor = floor));
    }

    /// <summary>A place of <see cref="WholeFloor"/> was touched: another floor (null: none).</summary>
    public int? FloorAt(Point at)
    {
        int was = _floor;
        foreach (var (box, go) in _touch.ToArray())
            if (box.Contains(at))
                go();
        return _floor != was ? _floor : null;
    }
}
