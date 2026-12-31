using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Editor.Engine;
using Triforge.Editor.Controls;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A character or action fills the tile. The small badge always describes the trigger.
    private static readonly Lazy<Dictionary<string,Geometry>> StorySymbols = new(() => new Dictionary<string,string>
    {
        ["Action"]="M4 20 L12 4 L20 20 M8 14 H16",
        ["Text"]="M4 4 H20 V16 H12 L7 20 V16 H4 Z M8 9 H16 M8 12 H13",
        ["Touch"]="M5 13 L5 5 Q8 0 11 6 V12 Z M6 16 H10 V19 H6 Z M14 15 V9 Q17 4 20 10 V15 Z M15 18 H19 V21 H15 Z",
        ["Autorun"]="M6 4 L19 12 L6 20 Z",
        ["Parallel"]="M4 5 L11 12 L4 19 Z M13 5 L20 12 L13 19 Z",
        ["Enter"]="M11 4 H20 V20 H11 M3 12 H15 M10 7 L15 12 L10 17",
        ["Call"]="M3 6 V13 H19 M13 7 L19 13 L13 19",
        ["Scene"]="M3 8 H21 V20 H3 Z M3 8 L2 4 L20 1 L21 5 Z M8 4 L10 6 M14 3 L16 5 M9 12 L15 14 L9 17 Z",
        ["Hit"]="M3 21 L9 15 M5 11 L13 19 M7 13 L17 3 H21 V7 L11 17",
        ["SteppedOff"]="M3 18 H13 V21 H3 Z M7 14 V9 H20 M15 4 L20 9 L15 14",
        ["BlockOn"]="M5 3 H19 V15 H5 Z M5 3 L19 15 M19 3 L5 15 M2 18 H22 V21 H2 Z",
        ["EnemiesBeaten"]="M4 15 V8 L8 4 H16 L20 8 V15 H16 V20 H8 V15 Z M7 10 L10 12 M14 12 L17 10 M12 17 V20",
        ["Switch"]="M3 10 H21 V18 H3 Z M9 10 L15 4 M14 3 H18 V6 H14 Z M7 14 H10",
        ["Torch"]="M9 14 H15 L14 21 H10 Z M8 11 C4 6 11 5 11 1 C17 6 19 9 15 11 Z",
        ["Lock"]="M5 10 H19 V21 H5 Z M8 10 V7 C8 1 16 1 16 7 V10 M12 14 V17",
        ["Door"]="M5 21 V4 H19 V21 M3 21 H21 M9 21 V8 H17 V21 M13 14 H15",
        ["Group"]="M3 3 H9 V9 H3 Z M3 15 H9 V21 H3 Z M15 9 H21 V15 H15 Z M9 6 H12 V18 H9 M12 12 H15",
        ["Item"]="M3 10 H21 V20 H3 Z M3 10 L5 5 H19 L21 10 M3 13 H10 V16 H14 V13 H21",
        ["shop"]="M3 10 L6 4 H18 L21 10 Z M5 10 V20 H19 V10 M9 20 V14 H15 V20",
        ["Common"]="M6 3 H18 V8 H6 Z M12 8 V13 M5 16 V13 H19 V16 M2 16 H8 V21 H2 Z M16 16 H22 V21 H16 Z",
        ["Missing"]="M12 3 L22 20 H2 Z M12 9 V13 M12 16 V17"
    }.ToDictionary(p=>p.Key,p=>(Geometry)StreamGeometry.Parse(p.Value)));

    private static string TriggerLabel(EventTrigger trigger) => trigger switch
    {
        EventTrigger.BlockOn => "Block on tile", EventTrigger.EnemiesBeaten => "Enemies beaten",
        EventTrigger.SteppedOff => "Step off", EventTrigger.Enter => "Enter map",
        EventTrigger.Call => "Called", EventTrigger.Touch => "Player touch", _ => trigger.ToString()
    };

    private static IBrush SymbolColor(string key) => key switch
    {
        "Hit" or "EnemiesBeaten" or "Missing" => Ui.Bad,
        "Torch" or "Item" or "Lock" or "Action" or "shop" or "Text" => Ui.Gold,
        "Scene" or "Call" or "Parallel" or "Group" or "Common" => RouteInk,
        _ => Ui.Ok
    };

    private static string Subject(EventPage p, bool common)
    {
        foreach(var c in p?.Commands ?? new())
        {
            string symbol = c.Op switch
            {
                "text" or "message" or "choice" => "Text", "shop" => "shop",
                "item" or "give" => "Item", "transfer" => "Door", "switch" => "Switch",
                "common" or "call" => "Call", _ => null
            };
            if (symbol != null) return symbol;
        }
        return common ? "Common" : p?.Trigger.ToString() ?? "Missing";
    }

    private static string PuzzleSymbol(string label, string name)
    {
        var text = (name+" "+label).ToLowerInvariant();
        if (text.Contains("missing")) return "Missing";
        if (label=="Trigger group") return "Group";
        if (text.Contains("lock") && !text.Contains("block")) return "Lock";
        if (text.Contains("shutter") || text.Contains("door")) return "Door";
        if (text.Contains("torch")) return "Torch";
        if (text.Contains("block")) return "BlockOn";
        if (text.Contains("switch") || text.Contains("plate")) return "Switch";
        if (text.Contains("chest")) return "Item";
        if (text.Contains("enem")) return "EnemiesBeaten";
        return "Group";
    }

    private static void Symbol(DrawingContext dc, string key, Rect box, IBrush ink, double stroke = 2)
    {
        if (!StorySymbols.Value.TryGetValue(key, out var geometry)) return;
        using var transform = dc.PushTransform(Matrix.CreateScale(box.Width/24,box.Height/24) *
            Matrix.CreateTranslation(box.X,box.Y));
        dc.DrawGeometry(null,new Pen(ink,stroke,lineCap:PenLineCap.Round,lineJoin:PenLineJoin.Round),geometry);
    }

    // Scene pages deliberately have no display sprite. Resolve the actor for this view
    // only, so browsing a scene can never spawn another copy of its actor in play.
    private static int StoryRoomPortrait(int sprite, int room) => 0x10000 + room * 256 + sprite;
    internal static int StoryPortrait(EventPage page)
    {
        if (page == null) return -1;
        if (page.Sprite >= 0) return page.Sprite;
        if (page.Trigger != EventTrigger.Scene || GameScenes.Of(page.Scene) is not {} scene) return -1;
        if (scene.Sprite == 0x76) return StoryRoomPortrait(scene.Sprite,0x80);
        if (scene.Sprite == (int)SpriteId.UncleAndPriest)
            return StoryRoomPortrait(scene.Sprite, page.Scene switch
            {
                "UncleLeftHouse" => 0x104, "UncleGaveSword" => 0x55, _ => 0x12
            });
        return scene.Sprite;
    }

    // In the cell the actor is drawn with the follower tiles, updated by the
    // game's frame transfer. A still capture normally misses this transfer.
    // Run on the engine thread and restore all temporary state even on failure.
    private static SpriteFrame StoryFollowerFrame(SpritePictures pictures)
    {
        var ram=(byte[])g_ram.Clone();
        var vram=(ushort[])ZeldaRtl.Env.vram.Clone();
        try
        {
            follower_indicator=1;
            LoadGfx.LoadFollowerGraphics();
            follower_indicator=0;
            sram_progress_flags &= 0xfb;
            // Front-facing, standing pose from CrystalMaiden_Draw, Misc and Nmi.
            for (int half=0;half<2;half++)
            for (int row=0;row<2;row++)
            {
                int src=0xb940+(half==0?0:0xa0)*2+row*0x200;
                int dst=0x4200+half*0x20+row*0x100;
                Buffer.BlockCopy(g_ram,src,ZeldaRtl.Env.vram,dst*2,0x40);
            }
            return pictures.InRoom(0x80).Frame(0,1,0);
        }
        finally
        {
            ram.CopyTo(g_ram,0);
            vram.CopyTo(ZeldaRtl.Env.vram,0);
        }
    }

    private void DrawStoryTile(DrawingContext dc, Rect r, EventPage page, bool common, string puzzle = null,
        ScriptEvent source = null)
    {
        string kind = puzzle ?? Subject(page,common);
        dc.DrawRectangle(Ui.MapBack,null,r,r.Width*.18,r.Width*.18);
        var portrait = page?.Sprite >= 0 ? _spritePreviews.GetValueOrDefault((page.Sprite, page.EnemyVariant))
            : _spritePictures.GetValueOrDefault(StoryPortrait(page));
        if (puzzle == null && portrait != null)
        {
            double scale = .85 * r.Width / Math.Max(portrait.Size.Width,portrait.Size.Height);
            var size = portrait.Size * scale;
            dc.DrawImage(portrait,new Rect(r.Center.X-size.Width/2,r.Center.Y-size.Height/2,size.Width,size.Height));
        }
        else if (puzzle == null && source?.Id > 0 && _storyCrops.TryGetValue(source.Id, out var crop))
            dc.DrawImage(crop, r);
        else Symbol(dc,kind,r.Deflate(r.Width*.13),SymbolColor(kind));
        if (puzzle == null && page != null)
        {
            string key = page.Trigger.ToString();
            var d = r.Width*.48;
            var badge = new Rect(r.Right-d*.78,r.Bottom-d*.78,d,d);
            dc.DrawEllipse(SymbolColor(key),new Pen(Ui.MapBack,1),badge);
            Symbol(dc,key,badge.Deflate(d*.13),Ui.MapBack,2.5);
        }
    }

    private readonly Dictionary<int,Task> _portraitLoads = new();
    private async Task LoadPortrait(int id,Control target)
    {
        if (id < 0 || _spritePictures.ContainsKey(id)) return;
        if (!_portraitLoads.TryGetValue(id,out var task))
            _portraitLoads[id] = task = id >= 0x10000 ? SpritePicture(id & 255, (id - 0x10000) >> 8) : SpritePicture(id);
        try { await task; target.InvalidateVisual(); }
        catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
        finally { if (_portraitLoads.GetValueOrDefault(id) == task) _portraitLoads.Remove(id); }
    }

    private sealed class TriggerTile : Control
    {
        private readonly string _symbol;
        public TriggerTile(EventTrigger trigger)
        {
            _symbol = trigger.ToString();
            Name = "TriggerThumbnail";
            Width = Height = 22;
            Margin = new Thickness(0,0,8,0);
        }
        public override void Render(DrawingContext dc) =>
            Symbol(dc,_symbol,new Rect(Bounds.Size),SymbolColor(_symbol));
    }

    private static readonly (int, string)[] HitChoices =
        Enum.GetValues<BlowKind>().Where(k=>k!=BlowKind.None).OrderBy(k=>k!=BlowKind.Any)
            .Select(k=>((int)k,k==BlowKind.Any?"Any hit":k.ToString())).ToArray();

    private sealed class PageTile : Control
    {
        private readonly MainWindow _owner;
        private readonly EventPage _page;
        private readonly ScriptEvent _source;
        internal PageTile(MainWindow owner, EventPage page, ScriptEvent source)
        {
            _owner=owner; _page=page; _source=source;
            Name="EventThumbnail";
            Width=Height=37;
            Margin=new Thickness(0,1,9,5);
            VerticalAlignment=VerticalAlignment.Center;
            RenderOptions.SetBitmapInterpolationMode(this,BitmapInterpolationMode.None);
            _ = owner.PrepareStoryTile(source,page,this);
        }
        public override void Render(DrawingContext dc) => _owner.DrawStoryTile(dc,new Rect(Bounds.Size),_page,_source.Id<0,source:_source);
    }

    private Control EventRow(ScriptEvent ev, string name, EventPage page = null, bool detail = false)
    {
        page ??= ev.Pages.FirstOrDefault();
        var title = new TextBlock {Text=name,FontSize=detail?15:13,Foreground=detail?Ui.Gold:Ui.Cream,
            TextWrapping=TextWrapping.Wrap,MaxLines=2,TextTrimming=TextTrimming.CharacterEllipsis};
        var texts = new StackPanel { Spacing=2, VerticalAlignment=VerticalAlignment.Center, Children={title} };
        if (!detail && page!=null)
            texts.Children.Add(new TextBlock { Text=TriggerLabel(page.Trigger)+(ev.Id>0 ? $" · {StoryMap(ev.Map)?.Name ?? ev.Map}" : " · Common")+(ev.Pages.Count>1?$" · {ev.Pages.Count} pages":""),
                Foreground=SymbolColor(page.Trigger.ToString()),FontSize=12,TextTrimming=TextTrimming.CharacterEllipsis });
        return new DockPanel {Children={Docked(new PageTile(this,page,ev),Dock.Left),texts}};
    }
}
