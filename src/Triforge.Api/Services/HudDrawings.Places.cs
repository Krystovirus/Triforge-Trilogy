using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

// Where the HUD's parts show and how big: the player's options (Video: HUD size, Spread the HUD, Move the HUD).
public sealed partial class HudDrawings
{
    /// <summary>
    /// Where a part of the game's HUD shows now, in the game's pixels (<see cref="UiPainter.GamePoint"/>; the wide sides are below
    /// 0 and past 256): where the game has it, where the HUD spread over a wide screen has it, or where the player put it, at the
    /// HUD's <see cref="Size"/>. Empty while it is hidden.
    /// What a mod draws with <see cref="GraphicsRegistry.DrawHud"/> on a part goes with it by itself; what it draws in HD
    /// beside one starts from here.
    /// </summary>
    public Box PlaceOf(HudPart part) => HudPlaces.PlaceOf((ZeldaGame.HudPiece)part) is var at ? new Box(at.X, at.Y, at.Width, at.Height) : default;

    /// <summary>
    /// How big the HUD shows now, 1 as the game has it: the player's option, as far as the picture has the room. What a mod draws
    /// on the HUD, pictures and HD drawings, is drawn at that size by itself. Only what it measures in the game's pixels in
    /// an HD drawing, to be as big as the game's own HUD (<see cref="UiPainter.GameScale"/>) or so far from one of its parts,
    /// is to be multiplied by it.
    /// </summary>
    public float Size => HudPlaces.Size;

    /// <summary>
    /// How low a height of the game's HUD is at its <see cref="Size"/>, the game's pixels: what a mod draws in HD just under the HUD
    /// (62: under the magic's bar at the left; 46: under two rows of hearts at the right) starts there, lower when the HUD is bigger.
    /// </summary>
    public float Under(float y) => HudPlaces.Under(y);

    /// <summary>
    /// A line written as the HUD's own counters are (the rupees, the bombs, the arrows): the game's slanted digits in their colors now, with the two
    /// dots of an hour; another sign is in the game's letters. 8 pixels a digit. Made once for a text, then drawn with
    /// <see cref="GraphicsRegistry.DrawHud"/>. (ModApi 14.47)
    /// </summary>
    /// <param name="text">What it says: "12", "08:30".</param>
    /// <example><code>
    /// var hour = Game.Ui.Hud.Digits("08:30");
    /// Game.Graphics.DrawHud(hour, 0, 100, 33);
    /// </code></example>
    public ModImage Digits(string text) => ItemRegistry.CounterLine(text);

    /// <summary>
    /// A part the mod adds to the HUD, that the player can move as the game's own (the options' Move the HUD): what the mod
    /// draws in that box with <see cref="GraphicsRegistry.DrawHud"/>, at the same place as ever, shows where the player put
    /// it. Made once, as the mod loads; <see cref="ModHudPart.Shown"/> says when it is there.
    /// </summary>
    /// <param name="id">Its name in the player's settings, never another one after: letters, digits, dots ("MyMod.Clock").</param>
    /// <param name="name">Its name as the player reads it.</param>
    /// <param name="x">Its left as the mod draws it, the game's pixels.</param>
    /// <param name="y">Its top.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    public ModHudPart AddPart(string id, string name, int x, int y, int width, int height) => new(id, name, x, y, width, height);
}

/// <summary>
/// A part a mod adds to the HUD, that the player can move: the pictures of a box (<see cref="HudDrawings.AddPart"/>) or a drawing
/// in HD (<see cref="HudDrawings.Add(string, string, Action{UiPainter})"/>).
/// </summary>
public sealed class ModHudPart
{
    private readonly HudPlaces.Piece _piece;
    private readonly HudDrawing _drawing;
    private Box _area;
    private bool _shown = true;

    internal ModHudPart(string id, string name, int x, int y, int width, int height)
    {
        (Name, _area) = (name ?? id, new Box(x, y, width, height));
        _piece = HudPlaces.Declare(id, () => Name, () => _shown && _area is { Width: > 0, Height: > 0 } a ? new Rectangle(a.X, a.Y, a.Width, a.Height) : Rectangle.Empty);
    }

    internal ModHudPart(string id, string name, Action<UiPainter> draw)
    {
        Name = name ?? id;
        _drawing = UiScreens.AddHud(new HudDrawing(draw, id, () => Name));
        _piece = _drawing.Piece;
    }

    /// <summary>Its name as the player reads it.</summary>
    public string Name { get; set; }

    /// <summary>
    /// The box the mod draws it in, the game's pixels: it may change (more to show). A drawing in HD: the box of what it last drew,
    /// always known by itself.
    /// </summary>
    public Box Area
    {
        get => _drawing == null ? _area : _drawing.Piece.Box is var b ? new Box(b.X, b.Y, b.Width, b.Height) : default;
        set => _area = value;
    }

    /// <summary>
    /// It is on the HUD now: false, the player does not see it among the parts to move. A drawing in HD: whether it drew
    /// something last; set to false, it is not drawn any more.
    /// </summary>
    public bool Shown
    {
        get => _drawing == null ? _shown : _drawing.Piece.Now;
        set
        {
            _shown = value;
            if (_drawing != null)
                _drawing.Hidden = !value;
        }
    }

    /// <summary>Where it shows now, the game's pixels: <see cref="Area"/>, moved as the player did, at the HUD's <see cref="HudDrawings.Size"/>.</summary>
    public Box Place => HudPlaces.PlaceOf(_piece) is var at ? new Box(at.X, at.Y, at.Width, at.Height) : default;

    /// <summary>Takes it away: what the mod draws in that box is no part with a name any more; a drawing in HD is not drawn any more.</summary>
    public void Remove()
    {
        if (_drawing != null) UiScreens.RemoveHud(_drawing); else HudPlaces.Remove(_piece);
    }
}
