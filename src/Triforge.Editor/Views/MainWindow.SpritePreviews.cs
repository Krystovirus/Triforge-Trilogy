using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // These pictures belong to the editor's current database, not the running game.
    // Keep variants separate from both base types and room-specific scene portraits.
    private readonly Dictionary<(int Sprite, int Variant), WriteableBitmap> _spritePreviews = new();
    private readonly Dictionary<(int Sprite, int Variant), Task<WriteableBitmap>> _spritePreviewLoads = new();
    private Task<GameSheets> _previewSheetsLoading;
    private int _spritePreviewGeneration;

    private (int Sprite, int Variant) EventSprite(MapEvent ev, int page = 0)
    {
        switch (ev.Source)
        {
            case ScriptRef reference when Script(reference.Id) is { Pages.Count: > 0 } script:
                var appearance = script.Pages[Math.Clamp(page, 0, script.Pages.Count - 1)];
                return (appearance.Sprite, appearance.EnemyVariant);
            case OverworldSprite sprite:
                return (sprite.Type, sprite.Variant);
            case RmSprite sprite when !sprite.IsOverlord:
                return (sprite.Type, sprite.Variant);
            default:
                return (-1, 0);
        }
    }

    internal Task<WriteableBitmap> SpritePreview(int sprite, int variant = 0)
    {
        if (sprite < 0) return Task.FromResult<WriteableBitmap>(null);
        var key = (sprite, variant);
        if (_spritePreviews.TryGetValue(key, out var known)) return Task.FromResult(known);
        if (_spritePreviewLoads.TryGetValue(key, out var loading)) return loading;
        // Yield inside Read so even a synchronously available picture is registered
        // before the task removes itself from this dictionary.
        return _spritePreviewLoads[key] = ReadSpritePreview(sprite, variant, _spritePreviewGeneration);
    }

    private async Task<WriteableBitmap> ReadSpritePreview(int sprite,int variant,int generation,EntityMaterial overrideMaterial=null,bool cache=true)
    {
        await Task.Yield();
        WriteableBitmap result = null;
        try
        {
            var model = await CombatModel();
            var source = model.All.FirstOrDefault(s => s.Id == sprite);
            var entry = model.Variants.FirstOrDefault(s => variant > 0 && s.Variant == variant && s.Id == sprite) ?? source;
            var look = entry?.Look ?? source?.Look;
            var colors = entry?.Colors ?? source?.Colors;
            if (entry != source && entry?.Colors is { } own && source?.Colors is { } inherited)
            {
                colors = Enumerable.Repeat(-1, 15).ToArray();
                Array.Copy(inherited, colors, Math.Min(inherited.Length, colors.Length));
                for (int i = 0; i < Math.Min(own.Length, colors.Length); i++)
                    if (own[i] >= 0) colors[i] = own[i];
            }
            var material=overrideMaterial??entry?.Material??source?.Material;
            int size = Math.Clamp(entry?.Size ?? 100, 25, 400);
            if (look == null && colors == null && size == 100 && (material==null||material.IsNeutral))
                result = await SpritePicture(sprite);
            else
            {
                var reference = await GameEngine.Run(() => SpritePlacementArt.Reference((SpriteId)sprite)?.Frame);
                if (reference != null)
                {
                    var frame = FramePicture.FromFrame(reference, reference.Graphics, reference.Direction);
                    var pixels = PreviewLookFrame(look, frame);
                    bool mirrored = pixels == null && reference.Mirrored;
                    int width = pixels == null ? frame.Width : look.FrameWidth;
                    int height = pixels == null ? frame.Height : look.FrameHeight;
                    if (pixels == null)
                    {
                        _sheets ??= await (_previewSheetsLoading ??= GameSheets.Load());
                        pixels = frame.WithColours(SpritePlacementArt.PaletteOf((SpriteId)sprite, reference), colors).Draw(sh =>
                            sh >= 0 && sh < _sheets.Sprites.Count ? _sheets.Sprites[sh].Indexes : null);
                    }
                    if (width > 0 && height > 0 && pixels.Length >= width * height)
                        result = PreviewBitmap(material is {IsNeutral:false}?material.PreviewPixels(pixels):pixels,width,height,size,mirrored);
                }
                else result = await SpritePicture(sprite);
            }
            if (generation != _spritePreviewGeneration) return null;
            if(cache)_spritePreviews[(sprite, variant)] = result;
            return result;
        }
        catch (Exception error)
        {
            System.Diagnostics.Debug.WriteLine(error);
            if (cache&&generation == _spritePreviewGeneration) _spritePreviews[(sprite, variant)] = null;
            return null;
        }
        finally
        {
            if (cache&&generation == _spritePreviewGeneration) _spritePreviewLoads.Remove((sprite, variant));
        }
    }

    // Use the animation assigned to this native pose, including an explicit
    // "use native art" assignment. Merely importing pictures does not assign them.
    private static uint[] PreviewLookFrame(LookModel look, FramePicture frame)
    {
        if (look == null) return null;
        string name = look.Shows.GetValueOrDefault($"{frame.Graphics}:{frame.Direction}", look.Otherwise);
        if (string.IsNullOrEmpty(name)) return null;
        var animation = look.Animations.LastOrDefault(a => a.Name == name && a.Frames.Count > 0);
        return animation == null ? null : look.Pictures.ElementAtOrDefault(animation.Frames[0]);
    }

    private static WriteableBitmap PreviewBitmap(uint[] pixels, int width, int height, int size, bool mirrored = false)
    {
        int w = Math.Max(1, (int)Math.Round(width * size / 100.0)), h = Math.Max(1, (int)Math.Round(height * size / 100.0));
        var picture = new Picture(w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int sx = x * width / w;
            uint c = pixels[y * height / h * width + (mirrored ? width - 1 - sx : sx)];
            int at = (y * w + x) * 4;
            picture.Bgra[at] = (byte)(c >> 16); picture.Bgra[at + 1] = (byte)(c >> 8);
            picture.Bgra[at + 2] = (byte)c; picture.Bgra[at + 3] = (byte)(c >> 24);
        }
        return Bitmaps.From(picture);
    }

    private async Task ShowSpritePreview(Image image, EventPage page, TextBlock caption)
    {
        image.Source = await PageSpritePreview(page);
        await DescribeSpritePreview(caption, page, true);
    }

    private Task<WriteableBitmap> PageSpritePreview(EventPage page)=>page.Prefab is {} prefab?Task.FromResult(PrefabArt(prefab)):page.Sprite<0?Task.FromResult<WriteableBitmap>(null):
        page.Material==null?SpritePreview(page.Sprite,page.EnemyVariant):ReadSpritePreview(page.Sprite,page.EnemyVariant,_spritePreviewGeneration,page.Material,false);

    private string SpritePreviewCaption(EventPage page)
    {
        var entry = VariantOf(page.EnemyVariant);
        if (entry?.Id != page.Sprite) entry = _sprites?.All.FirstOrDefault(s => s.Id == page.Sprite);
        return MapPrefabs.Find(page.Prefab) is {} prefab?prefab.Name:page.Sprite < 0 ? "Invisible event" : $"{entry?.Name ?? Engine.Events.SpriteName(page.Sprite)} · {entry?.Size ?? 100}% size";
    }

    private async Task DescribeSpritePreview(TextBlock caption, EventPage page, bool detail = false)
    {
        await SpritePreview(page.Sprite, page.EnemyVariant);
        caption.Text = SpritePreviewCaption(page);
        if (detail && page.Sprite >= 0) caption.Text += "\nStill preview · Test draft to see movement.";
    }

    private void InvalidateSpritePreviews()
    {
        _spritePreviewGeneration++;
        _spritePreviews.Clear();
        _eventMaterialPreviews.Clear();_eventMaterialPending.Clear(); _spritePreviewLoads.Clear();
        _spritePictures.Clear(); _portraitLoads.Clear(); _picturesAsked.Clear();
    }

    private void RefreshSpritePreviews()
    {
        InvalidateSpritePreviews();
        BuildPalette();
        if (_tab == SideTab.Edit && _chosenEvent != null) BuildEditPanel();
        ShowMarkers();
    }
}
