using Avalonia;

namespace Triforge.Editor.Engine;

/// <summary>A private import draft. Source art and the existing look are never changed.</summary>
internal sealed class SpriteSheetImport
{
    internal const int MaxFrames = 256;
    internal uint[] Pixels { get; }
    internal int Width { get; }
    internal int Height { get; }
    internal LookModel Look { get; private set; }
    internal int Added { get; private set; }

    internal SpriteSheetImport(uint[] pixels, int width, int height, LookModel existing)
    {
        if (width < 1 || height < 1 || width > 8192 || height > 8192 || (long)width * height > 16777216 || pixels?.Length != width * height)
            throw new ArgumentException("Choose a sheet up to 8192 pixels per side and 16 million pixels in total.");
        Pixels = pixels; Width = width; Height = height;
        Look = existing?.Clone() ?? new LookModel { FrameWidth = 1, FrameHeight = 1 };
    }

    internal List<PixelRect> Cells(int width, int height, int offsetX, int offsetY, int gapX, int gapY)
    {
        var cells = new List<PixelRect>();
        if (width is < 1 or > 128 || height is < 1 or > 128 || offsetX < 0 || offsetY < 0 || gapX < 0 || gapY < 0) return cells;
        long columns = Math.Max(0, (Width - offsetX + gapX) / (width + gapX)), rows = Math.Max(0, (Height - offsetY + gapY) / (height + gapY));
        if (columns * rows > 65536) return cells;
        for (int y = offsetY; y + height <= Height; y += height + gapY)
            for (int x = offsetX; x + width <= Width; x += width + gapX)
                cells.Add(new PixelRect(x, y, width, height));
        return cells;
    }

    internal uint[] Crop(PixelRect rect)
    {
        if (!Valid(rect)) throw new ArgumentException("Frames must fit inside the sheet and be between 1 and 128 pixels on each side.");
        var picture = new uint[rect.Width * rect.Height];
        for (int y = 0; y < rect.Height; y++) for (int x = 0; x < rect.Width; x++)
        {
            uint c = Pixels[(rect.Y + y) * Width + rect.X + x];
            picture[y * rect.Width + x] = (c >> 24) < 128 ? 0u : c | 0xff000000u;
        }
        return picture;
    }

    private bool Valid(PixelRect r) => r.X >= 0 && r.Y >= 0 && r.Width is >= 1 and <= 128 && r.Height is >= 1 and <= 128
        && r.X + r.Width <= Width && r.Y + r.Height <= Height;

    internal string Add(IReadOnlyList<PixelRect> selection, string name, int ticks, IEnumerable<string> poses, bool everyPose)
    {
        name = name?.Trim() ?? "";
        if (selection.Count is < 1 or > MaxFrames) return $"Select between 1 and {MaxFrames} frames.";
        if (selection.Any(r => !Valid(r))) return "A selected frame is outside the sheet or larger than 128 × 128.";
        if (name.Length is < 1 or > 80) return "Give this animation a name of 1–80 characters.";
        if (Look.Animations.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase))) return "That animation name is already used. Give this one a different name.";
        if (ticks is < 1 or > 600) return "Choose a frame duration between 1 and 600 game frames.";

        var next = Look.Clone();
        int width = Math.Max(next.FrameWidth, selection.Max(r => r.Width)), height = Math.Max(next.FrameHeight, selection.Max(r => r.Height));
        if (width != next.FrameWidth || height != next.FrameHeight)
        {
            next.Pictures = next.Pictures.Select(p => Pad(p, next.FrameWidth, next.FrameHeight, width, height)).ToList();
            next.FrameWidth = width; next.FrameHeight = height;
        }
        var animation = new AnimationModel { Name = name };
        foreach (var r in selection)
        {
            animation.Frames.Add(next.Pictures.Count); animation.Times.Add(ticks);
            next.Pictures.Add(Pad(Crop(r), r.Width, r.Height, width, height));
        }
        next.Animations.Add(animation);
        if (everyPose) { next.Shows.Clear(); next.Otherwise = name; }
        else foreach (string pose in poses ?? Array.Empty<string>()) next.Shows[pose] = name;
        Look = next; Added++;
        return null;
    }

    private static uint[] Pad(uint[] pixels, int width, int height, int toWidth, int toHeight)
    {
        var result = new uint[toWidth * toHeight];
        for (int y = 0; y < height; y++) Array.Copy(pixels, y * width, result, y * toWidth, width);
        return result;
    }
}
