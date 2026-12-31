using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Triforge.View3D;

/// <summary>What a surface is made of (<see cref="Corner.Look"/>.Y, Common3D.fxh): the skin gives each its own grain and shine.
/// ByPicture: nothing said. Models say it corner by corner;
/// only what the shaders name there looks its own way so far.</summary>
internal enum Matter { ByPicture, Water, Pit, Bed, Ice, Lava, Leaves, Metal, Glow, Wood, Cloth, Stone, Brick, Grass, Earth, Sand, Tiles, Roof, Gold, Glass, Snow, Clay, Bone, Plaster, Thatch, Bark, Rock, Moss }

/// <summary>How something that stands in the world is made of its own picture when nobody has a model of it.</summary>
internal enum Form { Fold, Round, Low, House, Mass }

/// <summary>Tiles that belong together: which, and the box around them (in tiles, the ends not in it).</summary>
internal sealed record Patch(List<int> Tiles, int X0, int Y0, int X1, int Y1);

/// <summary>
/// Something that stands by itself: a pot, a chest, a tree, a hedge, a house. X, Y, W, H: its picture in the window
/// (pixels). Kind: the game's number for its tiles. Tiles: which are its own.
/// </summary>
internal sealed record Thing(int Id, int X, int Y, int W, int H, What What, byte Kind, Form Form, List<int> Tiles)
{
    /// <summary>The middle of its foot, at the front.</summary>
    public Vector3 Foot { get; private set; }
    /// <summary>The height its picture's rows are counted from (<see cref="Shape.Seen"/>): its floor's in a room, 0 outside.</summary>
    public float Flat { get; private set; }

    /// <summary>It stands at that height, its front on that line of the 3D world.</summary>
    public void On(float height, float z, float flat) => (Foot, Flat) = (new(X + W / 2f, height, z), flat);
}
