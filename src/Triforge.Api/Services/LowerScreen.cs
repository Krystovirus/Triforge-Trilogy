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
    internal bool Draw(UiPainter p, Rectangle place, Action<Rectangle, Action> touch)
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
            })));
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

    internal LowerScreenDrawing(UiPainter painter, Rectangle place, Action<Rectangle, Action> touch) => (Painter, Place, _touch) = (painter, place, touch);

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
}
