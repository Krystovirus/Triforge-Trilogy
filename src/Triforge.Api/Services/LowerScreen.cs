using System;
using Microsoft.Xna.Framework;
using Triforge.Modding;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>
/// The lower screen (<c>Game.Ui.LowerScreen</c>): the second screen of a device that has two, or what is under the game's picture
/// on a phone held upright. It shows the hearts and the counters, and three pages: Items, Map, and a menu
/// (<see cref="ModContext.AddMenu(string, System.Func{ModHdScreen})"/> puts a mod's in its list). A mod that is a game of its own
/// draws the others itself.
/// </summary>
/// <example><code>
/// using Microsoft.Xna.Framework;
/// using Triforge.Presentation.Ui;
///
/// Game.Ui.LowerScreen.Items.Replace(page =>
/// {
///     var p = page.Painter;
///     p.Fill(page.Place, UiTheme.Value);
///     var candle = new Rectangle(page.Place.X + (int)(12 * p.S), page.Place.Y + (int)(12 * p.S), (int)(64 * p.S), (int)(64 * p.S));
///     p.Frame(candle, UiTheme.Gold, 2);
///     page.OnTouch(candle, () => context.Log("the candle is touched"));
/// }, "Spells");
/// </code></example>
public sealed class LowerScreen
{
    /// <summary>The one LowerScreen (<c>Game.Ui</c> gives it).</summary>
    internal static readonly LowerScreen Instance = new();

    private LowerScreen() { }

    /// <summary>There is a lower screen now, and a game file is played: its pages show.</summary>
    public bool IsShown { get; internal set; }

    /// <summary>The hearts and the counters are on the lower screen, not over the game's picture (the player chooses): a mod that draws its own shows them on one of the two.</summary>
    public bool HasStatus { get; internal set; }

    /// <summary>The first page, the items.</summary>
    public LowerScreenPart Items { get; } = new("items");

    /// <summary>The second page, the map.</summary>
    public LowerScreenPart Map { get; } = new("map");

    /// <summary>The hearts, the magic and the counters, above the page: 64 * S high.</summary>
    public LowerScreenPart Status { get; } = new("hearts and counters");
}

/// <summary>A part of the lower screen that a mod can draw itself (<see cref="LowerScreen"/>).</summary>
public sealed class LowerScreenPart
{
    private readonly string _what;
    private Action<LowerScreenDrawing> _draw;

    internal LowerScreenPart(string what) => _what = what;

    /// <summary>A mod draws it.</summary>
    public bool IsReplaced => _draw != null;

    /// <summary>The page's name on its tab; null: the game's.</summary>
    public string Title { get; private set; }

    /// <summary>
    /// The mod draws it, about fifteen times a second while it shows. What throws is written in the mods' log, and the game's own comes back.
    /// The last mod that asks has it.
    /// </summary>
    /// <param name="draw">Draws it, in <see cref="LowerScreenDrawing.Place"/>.</param>
    /// <param name="title">The page's name on its tab (null: the game's).</param>
    public void Replace(Action<LowerScreenDrawing> draw, string title = null)
    {
        _draw = draw ?? throw new ArgumentNullException(nameof(draw));
        Title = string.IsNullOrWhiteSpace(title) ? null : title;
    }

    /// <summary>The game's own again.</summary>
    public void Restore() => (_draw, Title) = (null, null);

    /// <summary>Draws the mod's; false: the game's is to be drawn.</summary>
    internal bool Draw(UiPainter p, Rectangle place, Action<Rectangle, Action> touch, Action<Rectangle, Action<LowerScreenFingers>> fingers, Action again)
    {
        if (_draw is not { } draw)
            return false;
        var owner = ModLoader.OwnerOf(draw.Method.Module.Assembly);
        p.Clip(place);
        try
        {
            draw(new LowerScreenDrawing(p, place, (box, act) => touch(Rectangle.Intersect(box, place), () =>
            {
                try { act(); }
                catch (Exception ex) { ModLog.Error(owner, $"the lower screen's {_what}, touched", ex); }
            }), does => fingers(place, f =>
            {
                try { does(f); }
                catch (Exception ex) { ModLog.Error(owner, $"the lower screen's {_what}, under the fingers", ex); }
            }), again));
            return true;
        }
        catch (Exception ex)
        {
            ModLog.Error(owner, $"the lower screen's {_what}", ex);
            Restore();
            return false;
        }
        finally
        {
            p.Alpha = 1;
            p.Clip(null);
        }
    }
}

/// <summary>What a mod draws a part of the lower screen with (<see cref="LowerScreenPart.Replace"/>).</summary>
public sealed class LowerScreenDrawing
{
    private readonly Action<Rectangle, Action> _touch;
    private readonly Action<Action<LowerScreenFingers>> _fingers;
    private readonly Action _again;

    internal LowerScreenDrawing(UiPainter painter, Rectangle place, Action<Rectangle, Action> touch, Action<Action<LowerScreenFingers>> fingers, Action again) =>
        (Painter, Place, _touch, _fingers, _again) = (painter, place, touch, fingers, again);

    /// <summary>The painter, in the lower screen's pixels. Its <see cref="UiPainter.S"/> follows that screen's width, which is always 620 * S.</summary>
    public UiPainter Painter { get; }

    /// <summary>Where to draw. What goes past it is cut.</summary>
    public Rectangle Place { get; }

    /// <summary>What a touch there does, until the next drawing: say it again each time. At least 44 * S on each side is easy to touch.</summary>
    public void OnTouch(Rectangle box, Action does)
    {
        ArgumentNullException.ThrowIfNull(does);
        _touch(box, does);
    }

    /// <summary>
    /// What the fingers do on this page, for one that is dragged or zoomed (a map), until the next drawing: say it again each time. Asked
    /// each time they move, from where they come down until they are lifted. A finger that comes down on a box of <see cref="OnTouch"/> is that box's.
    /// </summary>
    public void OnFingers(Action<LowerScreenFingers> does)
    {
        ArgumentNullException.ThrowIfNull(does);
        _fingers(does);
    }

    /// <summary>Something still moves on it: it is drawn again with the game's next picture, not a fifteenth of a second later.</summary>
    public void DrawAgain() => _again();
}

/// <summary>What the fingers do on a page of the lower screen (<see cref="LowerScreenDrawing.OnFingers"/>), in its pixels.</summary>
/// <param name="At">Where the first finger is, or was as it was lifted.</param>
/// <param name="IsDown">It is down; false: just lifted.</param>
/// <param name="IsTap">It was lifted where it came down, alone all the while.</param>
/// <param name="Two">Two fingers are there, or were since the first came down: no drag of one.</param>
/// <param name="Pinch">Two fingers pinch: this much nearer (more than 1) or further (less) since the last time; 1 when they don't.</param>
/// <param name="PinchFrom">The middle between the two as it was: what is under it goes to <paramref name="PinchTo"/>.</param>
/// <param name="PinchTo">The middle between the two now.</param>
/// <param name="FloorSwipe">Two fingers swept up (1) or down (-1), 0 otherwise: a floor up or down on the map of a dungeon.</param>
public readonly record struct LowerScreenFingers(Vector2 At, bool IsDown, bool IsTap, bool Two, float Pinch, Vector2 PinchFrom, Vector2 PinchTo, int FloorSwipe);
