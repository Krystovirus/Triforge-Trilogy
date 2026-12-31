using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// What the program draws by itself among the mods' pictures: the other players' Links and their marks on the maps (<see cref="PartnerPictures"/>),
/// the items on L, R and X, the line of items. With a mod the hooks see to it (<see cref="ModHooks.BeforeFrame"/>, <see cref="ModHooks.AfterFrame"/>);
/// in a game without one they do not run, and this alone does around each frame: pictures only, nothing of the game is touched.
/// </summary>
internal static class OwnPictures
{
    public static void BeforeFrame() => GraphicsRegistry.Instance.BeginFrame();

    public static void AfterFrame()
    {
        Draw();
        GraphicsRegistry.Instance.SortForDrawing();
    }

    /// <summary>Those that no code of the game asks for, after a frame of it.</summary>
    public static void Draw()
    {
        ButtonItems.Draw();
        ItemLine.Draw();
    }
}
