using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The options' "Show the items on L and R": the items put on L, R and X in the item menu (the "Items on L and R" option),
/// each in a box like the one of Y, under it. Drawn in the game's HUD layer: they fade, move and hide with it.
/// </summary>
internal static class ButtonItems
{
    // the button's number in the game (Hud.ItemOnButton), its letter; from top to bottom
    private static readonly (int Button, string Letter)[] kButtons = { (2, "L"), (3, "R"), (1, "X") };

    private const int Size = 20, Step = Size + 2;
    // under the box of Y, its picture right under the other (in Parallel Worlds that box is at the right)
    private static int Left => Hud.StatusIsHigh ? 206 : 38;
    private static int Top => Hud.StatusIsHigh ? 47 : 44;

    private static ModImage s_box, s_four, s_y;
    private static readonly ModImage[] s_letters = new ModImage[kButtons.Length];
    private static ModHudPart s_part;   // the player can move them (the options' Move the HUD)

    /// <summary>After a game frame: the boxes of the buttons that have an item.</summary>
    public static void Draw()
    {
        s_part ??= HudDrawings.Instance.AddPart("ButtonItems", Presentation.Ui.EngineTexts.HudButtonItems.Text, Left, Top, 0, 0);
        s_part.Shown = false;
        if (!GameHost.PortAdditions || (enhanced_features0 & Features.kFeatures0_SwitchLR) == 0 || !SettingsStore.Current.ShowLRItems
            || !GraphicsRegistry.Instance.IsHudShown)
            return;
        var (dx, dy, hidden) = HudDrawings.Instance.PartMoved(HudPart.ItemBox);   // (a mod's HUD: they follow the box of Y)
        if (hidden)
            return;
        int x = Left + dx * 8, y = Place(x: Left + dx * 8, y: Top + dy * 8, button => Hud.ItemOnButton(button) is > 0 and var item ? ItemRegistry.Instance.HudItemIcon(item) : null,
            hud_cur_item != 0, (picture, px, py) => GraphicsRegistry.Instance.DrawHud(picture, 0, px, py));
        s_part.Name = Presentation.Ui.EngineTexts.HudButtonItems.Text;
        s_part.Area = new Box(x, Top + dy * 8, Size + 10, y - Top - dy * 8 - 2);
        s_part.Shown = y > Top + dy * 8;
    }

    /// <summary>The boxes as the options are now, with an item on each button, for the options' picture (the HUD's own, of a moment of the game).</summary>
    public static void Example(Snes.Ppu ppu)
    {
        ppu.hudObjs.Clear();
        if (SettingsStore.Current.ShowLRItems)
            Place(Left, Top, button => Game.Items[button switch { 2 => ItemId.Hookshot, 3 => ItemId.Lamp, _ => ItemId.Hammer }].IconAt(1, true), true, (picture, x, y) =>
            {
                picture.FrameOrigin(0, out int sx, out int sy);
                ppu.hudObjs.Insert(0, new Snes.Ppu.ExtObj { Image = picture.Pixels, SrcX = sx, SrcY = sy, Width = picture.FrameWidth, Height = picture.FrameHeight, X = x, Y = y, Screen = true, Priority = 3 });
            });
    }

    // The boxes from there down, of the buttons that have an item, and the letters; returns where the next one would be.
    private static int Place(int x, int y, System.Func<int, ModImage> itemOn, bool onY, System.Action<ModImage, int, int> put)
    {
        int top = y;
        for (int i = 0; i < kButtons.Length; i++)
        {
            if (itemOn(kButtons[i].Button) is not { } item)
                continue;
            put(s_box ??= Box(), x, y);
            put(item, x + 2, y + 2);
            var letter = s_letters[i] ??= ModImage.Text(kButtons[i].Letter, 0xfff8f8f8, false);
            if (kButtons[i].Button == 1 && InputBindings.FourthItemApart(keyboard: !InputDevice.IsController))
                letter = s_four ??= ModImage.Text("4", 0xfff8f8f8, false);   // (X is the map's: the item has a button of its own)
            put(letter, x + Size + 2, y + (Size - letter.Height) / 2);
            y += Step;
        }
        // (under the rupees' number, which begins right beside the box; Parallel Worlds' box goes farther to the right)
        if (y > top && onY && SettingsStore.Current.ShowYLetter)
            put(s_y ??= ModImage.Text("Y", 0xfff8f8f8, false), x + Size + (Hud.StatusIsHigh ? 7 : 2), top - s_y.Height - 3);
        return y;
    }

    // The box of Y made to the size of a picture: a gold line with round corners, a white one, black inside.
    private static ModImage Box()
    {
        const uint gold = 0xff00ade7, white = 0xffffffff, black = 0xff000000;
        var px = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int ex = System.Math.Min(x, Size - 1 - x), ey = System.Math.Min(y, Size - 1 - y);   // from the nearest sides
                px[y * Size + x] = ex + ey == 0 ? 0 : ex == 0 || ey == 0 || ex + ey == 2 ? gold : ex == 1 || ey == 1 ? white : black;
            }
        return new ModImage(Size, Size, px);
    }
}
