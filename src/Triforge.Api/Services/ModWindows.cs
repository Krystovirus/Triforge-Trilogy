using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The windows a mod opens beside the game's (<c>Game.Ui.Windows</c>), on a computer: a tracker on the second screen, something a streaming program takes
/// apart from the game. A mod shows pixels in it; the player moves it, makes it larger or closes it as any window.
/// </summary>
/// <example><code>
/// var window = Game.Ui.Windows.Open("My tracker", 400, 300);
/// void Draw(int width, int height)
/// {
///     var pixels = new uint[width * height];
///     Array.Fill(pixels, 0xff2a1a10);
///     window.Show(pixels, width, height);
/// }
/// window.Resized += Draw;
/// window.Clicked += (x, y, right) => context.Log($"clicked at {x}, {y}");
/// Draw(400, 300);
/// </code></example>
public sealed class ModWindows
{
    /// <summary>The one ModWindows (<c>Game.Ui</c> gives it).</summary>
    internal static readonly ModWindows Instance = new();

    private ModWindows() { }

    /// <summary>What makes one (set by the program where it can).</summary>
    internal static Func<string, Rectangle, bool, IWindow> Maker { get; set; }

    /// <summary>A window of the system, as the program has it.</summary>
    internal interface IWindow
    {
        bool IsOpen { get; }
        Rectangle Place { get; set; }
        void Show(uint[] pixels, int width, int height, Rectangle part);
        void Close();
        Action<int, int> Resized { set; }
        Action<int, int, bool> Clicked { set; }
        Action Closed { set; }
    }

    private readonly List<ModWindow> _open = new();

    /// <summary>A window can be opened here: on a computer, not on a phone nor a handheld's one screen.</summary>
    public bool AreSupported => Maker != null;

    /// <summary>The windows open now.</summary>
    public IReadOnlyList<ModWindow> All => _open;

    /// <summary>Opens one. Null where none can be (<see cref="AreSupported"/>), or when the system refuses.</summary>
    /// <param name="title">Its title, which the streaming programs show in their list of windows.</param>
    /// <param name="width">The width of what it shows, pixels.</param>
    /// <param name="height">The height of what it shows, pixels.</param>
    /// <param name="at">Where its picture's top left is on the desktop (where the player left it: <see cref="ModWindow.Place"/>); null, or a place no screen has: the system chooses.</param>
    /// <param name="onTop">It stays over the other windows.</param>
    public ModWindow Open(string title, int width, int height, Point? at = null, bool onTop = false)
    {
        if (Maker == null)
            return null;
        try
        {
            var place = new Rectangle(at?.X ?? int.MinValue, at?.Y ?? int.MinValue, Math.Clamp(width, 64, 8192), Math.Clamp(height, 64, 8192));
            if (Maker(string.IsNullOrWhiteSpace(title) ? "Triforge" : title, place, onTop) is not { } made)
                return null;
            var window = new ModWindow(made);
            _open.Add(window);
            window.Closed += () => _open.Remove(window);
            return window;
        }
        catch (Exception ex)
        {
            ModLog.Error(null, "a window of its own", ex);
            return null;
        }
    }

    internal void CloseAll()
    {
        foreach (var window in _open.ToArray())
            window.Close();
    }
}

/// <summary>A window a mod opened (<see cref="ModWindows.Open"/>). Used from the game's own thread.</summary>
public sealed class ModWindow
{
    private readonly ModWindows.IWindow _window;

    internal ModWindow(ModWindows.IWindow window)
    {
        _window = window;
        window.Resized = (w, h) => Safely(() => Resized?.Invoke(w, h));
        window.Clicked = (x, y, right) => Safely(() => Clicked?.Invoke(x, y, right));
        window.Closed = () => Safely(() => Closed?.Invoke());
    }

    private static void Safely(Action what)
    {
        try { what(); }
        catch (Exception ex) { ModLog.Error(null, "a window of its own", ex); }
    }

    /// <summary>It is there: the player did not close it.</summary>
    public bool IsOpen => _window.IsOpen;

    /// <summary>Where what it shows is on the desktop, and its size (pixels): to keep with the mod's settings, and open it there the next time.</summary>
    public Rectangle Place { get => _window.Place; set => _window.Place = value; }

    /// <summary>The player made it larger or smaller: its new width and height. Draw at that size again (until then, its picture is stretched).</summary>
    public event Action<int, int> Resized;

    /// <summary>A click in it, where (in its pixels), and whether it is the right button.</summary>
    public event Action<int, int, bool> Clicked;

    /// <summary>It is closed, by the player or by the mod.</summary>
    public event Action Closed;

    /// <summary>Shows a picture in it, all of it or only the part that changed.</summary>
    /// <param name="pixels">0xAABBGGRR, row by row; what is see-through is black.</param>
    /// <param name="width">The picture's width, which is a row of the array.</param>
    /// <param name="height">The picture's height.</param>
    /// <param name="part">What changed since the last one; null: everything.</param>
    public void Show(uint[] pixels, int width, int height, Rectangle? part = null)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        if (width <= 0 || height <= 0 || pixels.Length < width * height)
            throw new ArgumentException("The array is smaller than the picture");
        var whole = new Rectangle(0, 0, width, height);
        if (IsOpen)
            _window.Show(pixels, width, height, part is { } changed ? Rectangle.Intersect(changed, whole) : whole);
    }

    /// <summary>Closes it.</summary>
    public void Close() => _window.Close();
}
