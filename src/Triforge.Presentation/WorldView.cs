using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation;

/// <summary>
/// Another way to show the world than the game's own picture (docs/dev/3d-view.md: the 3D view). The program knows only
/// this: whoever has one gives <see cref="Make"/> before the game starts. Nobody does by default, and nothing changes then.
/// It draws the world alone: the HUD, the texts and the menus are laid over it.
/// </summary>
internal abstract class WorldView
{
    /// <summary>Makes it once the graphics card is ready (null: there is none).</summary>
    public static Func<GraphicsDevice, ContentManager, WorldView> Make;

    /// <summary>The one in use, or null.</summary>
    public static WorldView Current;

    /// <summary>It can show the picture to come (not a menu's, a map's, the title's): asked before the game's own is made.</summary>
    public abstract bool Shows { get; }

    /// <summary>The game's picture was made: what this one needs of the game is read now.</summary>
    public abstract void Read(uint frame);

    /// <summary>The world drawn into <paramref name="output"/> (null: the window) at <paramref name="dest"/>, <paramref name="lines"/>
    /// of the game's lines high. False: it could not be, the game's own picture is shown.</summary>
    public abstract bool Draw(RenderTarget2D output, Rectangle dest, int lines);
}
