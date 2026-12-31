using System;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// An HD drawing over the game's picture (<see cref="UiScreens.AddHud"/>). A mod's is a piece of the HUD by itself: the player
/// moves it, all it draws then shows there, and at the HUD's size (the options), without the mod knowing. The engine's own and
/// those said fixed are not.
/// </summary>
internal sealed class HudDrawing
{
    public Action<UiPainter> Draw { get; }

    /// <summary>Its piece of the HUD; null: it cannot be moved, or it was not drawn yet.</summary>
    public HudPlaces.Found Piece { get; private set; }

    /// <summary>Not drawn while set.</summary>
    public bool Hidden { get; set; }

    private bool _known;

    public HudDrawing(Action<UiPainter> draw, bool isFixed) => (Draw, _known, IsFixed) = (draw, isFixed, isFixed);

    /// <summary>It goes with the world, not with the HUD: each player's view has it, on a split screen.</summary>
    public bool IsFixed { get; private init; }

    /// <summary>One with a name of its own in the player's settings.</summary>
    public HudDrawing(Action<UiPainter> draw, string id, Func<string> name) : this(draw, true) => (Piece, IsFixed) = (HudPlaces.Drawing(null, id, name), false);

    /// <summary>Drawn, where the player has it.</summary>
    public void Paint(UiPainter p)
    {
        if (!_known)
        {
            _known = true;   // (at its first picture: the mods are all loaded)
            if (UiScreens.Host.OwnerOf(Draw) is { } mod)
                Piece = HudPlaces.Drawing(mod, What(Draw), null);
        }
        if (Hidden)
        {
            Piece?.See(Rectangle.Empty);
            return;
        }
        bool movable = Piece != null && HudPlaces.InPlay;
        if (movable)
        {
            Piece.AsItIs |= Piece.Covers;
            Piece.At = Piece.AsItIs ? 1 : HudPlaces.Size;
        }
        float size = movable ? Piece.At : 1;
        p.Moved = movable && HudPlaces.IsMoved(Piece) && !Piece.Covers;
        var by = Point.Zero;
        if (p.Moved)
        {
            var spot = HudPlaces.SpotOf(Piece);
            by = new Point((int)MathF.Round(spot.X * p.GameView.Width / p.GameWidth), (int)MathF.Round(spot.Y * p.GameView.Height / p.GameHeight));
        }
        p.DrawAt(size, by);
        float foot = p.Foot;
        if (p.Moved)
            p.Foot = p.Height;
        p.Seen = Rectangle.Empty;
        try
        {
            Draw(p);
            if (movable)
            {
                var seen = p.WhereShown(p.Seen);
                seen.Offset(-by.X, -by.Y);
                Piece.See(p.Seen.IsEmpty ? Rectangle.Empty : HudPlaces.InGame(seen));
                if (p.Moved && Piece.Now)
                    HudPlaces.TakenFrom(Piece);   // (it makes way for nothing any more, or is of another size: its usual place may be another)
            }
        }
        finally
        {
            if (p.Moved)
                p.Foot = foot;   // (it is not in that corner)
            p.Moved = false;
            p.DrawAt(1, Point.Zero);
        }
    }

    // What draws, by its name in the mod's code: the same from one start to the next.
    private static string What(Delegate draw)
    {
        var type = draw.Method.DeclaringType;
        while (type?.DeclaringType != null && type.Name.StartsWith('<'))
            type = type.DeclaringType;
        return type?.Name + (draw.Method.Name.StartsWith('<') ? "" : "." + draw.Method.Name);
    }
}
