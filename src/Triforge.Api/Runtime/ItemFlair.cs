using System;

namespace Triforge.Api;

public enum ItemBurst { None, Sparks, Ring, Shards, Petals }

/// <summary>Visuals at the hand and the point of impact. Measurements are game pixels and frames.</summary>
public sealed class ItemFlair
{
    public string Element { get; set; } = "lightning";
    public ItemBurst Release { get; set; } = ItemBurst.Ring;
    public ItemBurst Impact { get; set; } = ItemBurst.Sparks;
    public int Radius { get; set; } = 18;
    public int Frames { get; set; } = 18;
    public int Afterimages { get; set; } = 3;
    public ItemFlair Copy() => (ItemFlair)MemberwiseClone();
    public ItemFlair ForPlay()
    {
        var f = Copy();
        f.Element = ItemEffectArt.Find(Element).Id;
        if (!Enum.IsDefined(Release)) f.Release = ItemBurst.None;
        if (!Enum.IsDefined(Impact)) f.Impact = ItemBurst.None;
        f.Radius = Math.Clamp(Radius, 6, 36);
        f.Frames = Math.Clamp(Frames, 6, 48);
        f.Afterimages = Math.Clamp(Afterimages, 0, 6);
        return f;
    }

    // The same integer-pixel shapes run in rehearsal and over the game's original weapon graphics.
    internal void Draw(ItemBurst shape, int age, double x, double y, ItemCastDrawing.Line line)
    {
        if (shape == ItemBurst.None || age < 0 || age >= Frames) return;
        var colors = ItemEffectArt.Find(Element);
        double t = age / (double)Frames, alpha = Math.Min(1, (1 - t) * 3);
        double distance = Radius * (0.12 + 0.88 * (1 - (1 - t) * (1 - t)));
        int points = shape == ItemBurst.Ring ? 12 : shape == ItemBurst.Shards ? 7 : 8;
        for (int i = 0; i < points; i++)
        {
            double angle = Math.Tau * i / points + (shape == ItemBurst.Petals ? t * 1.4 : -Math.PI / 2);
            double dx = Math.Cos(angle), dy = Math.Sin(angle);
            double reach = distance * (shape == ItemBurst.Ring || i % 2 == 0 ? 1 : 0.73);
            double px = Math.Round(x + reach * dx), py = Math.Round(y + reach * dy);
            void Mark(double x1, double y1, double x2, double y2, int width, uint color) =>
                line(Math.Round(x1), Math.Round(y1), Math.Round(x2), Math.Round(y2), width, color, alpha);
            switch (shape)
            {
                case ItemBurst.Ring:
                    double next = angle + Math.Tau / points;
                    Mark(px, py, x + Math.Cos(next) * reach, y + Math.Sin(next) * reach, 1, i % 3 == 0 ? colors.Spark : colors.Body);
                    break;
                case ItemBurst.Sparks:
                    Mark(px - dx * 3, py - dy * 3, px, py, 1, colors.Body);
                    Mark(px - 1, py, px + 1, py, 1, colors.Spark);
                    if (i % 2 == 0) Mark(px, py - 1, px, py + 1, 1, colors.Spark);
                    break;
                case ItemBurst.Shards:
                    Mark(px - dx * 4, py - dy * 4, px, py, 3, colors.Ink);
                    Mark(px - dx * 3, py - dy * 3, px, py, 1, colors.Spark);
                    break;
                case ItemBurst.Petals:
                    py += Math.Round(t * t * 5);
                    Mark(px - dx * 2, py - dy * 2, px + dy, py - dx, 2, colors.Body);
                    Mark(px, py, px + dy, py - dx, 1, colors.Spark);
                    break;
            }
        }
    }
}
