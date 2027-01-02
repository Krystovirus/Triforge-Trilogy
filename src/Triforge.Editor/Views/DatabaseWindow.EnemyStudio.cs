using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Editor.Controls;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    private async Task EnemyThumbnail(SpriteEntry s, Panel host, bool forCard = true)
    {
        var frames = await _sprites.Frames(s.Id);
        if (forCard && (!_enemyCards.TryGetValue(s, out var card) || card.Art != host)) return;
        var frame = frames.FirstOrDefault(f => f.Width > 0 && f.Height > 0);
        var picture = EnemyLookFrame(s.Look, frame, 0);
        if (frame == null && picture == null)
        {
            if (!forCard)
            {
                host.Children.Clear();
                host.Children.Add(EventWindow.Note("This creature has no standalone picture in the project. Its summon appears as a magic wisp."));
                return;
            }
            SpritePicture(s.Id, host, 48);
            return;
        }
        int width = picture == null ? frame.Width : s.Look.FrameWidth;
        int height = picture == null ? frame.Height : s.Look.FrameHeight;
        var image = new PixelCanvas { ShowGrid = false, Zoom = 1, IsHitTestVisible = false };
        var pixels=picture ?? frame.WithColours(frame.MainPalette,s.Colors).Draw(SheetNow);
        if(s.Material is {IsNeutral:false} m)pixels=m.PreviewPixels(pixels);
        image.ShowColours(pixels,width,height);
        host.Children.Clear();
        host.Children.Add(new Viewbox { Child = image, Width = 40, Height = 40 });
    }

    private Control EnemyBehaviorDonor(SpriteEntry entry, Action refresh)
    {
        var donors = _sprites.All.Where(s => s.Id != entry.Id &&
            SpriteVariant.CanBorrowBehavior((SpriteId)entry.Id, (SpriteId)s.Id)).OrderBy(s => s.Name).ToArray();
        var ids = new int?[] { null }.Concat(donors.Select(s => (int?)s.Id)).ToArray();
        var pick = new ComboBox { Name = "EnemyBehaviorDonor", ItemsSource = new[] { "Original native AI" }
            .Concat(donors.Select(s => s.Name)).ToArray(),
            HorizontalAlignment = HorizontalAlignment.Stretch, SelectedIndex = Math.Max(0, Array.IndexOf(ids,entry.BehaviorType)) };
        var status = new TextBlock { Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap };
        void Describe() => status.Text = pick.SelectedIndex <= 0
            ? donors.Length > 0 ? "Uses its original AI. Any ordinary enemy appearance can borrow a supported native behavior. Boss AI is excluded."
                : "This actor is not an ordinary enemy; it keeps its original native setup."
            : $"Looks like {entry.OriginalName}; runs {donors[pick.SelectedIndex-1].Name}'s native movement and attacks. Health, contact damage, drops, palette and size still belong to this variant. Native collision and special abilities come from the donor.";
        pick.SelectionChanged += (_,_) =>
        {
            if (_jBusy || _spr != entry || pick.SelectedIndex < 0 || entry.BehaviorType == ids[pick.SelectedIndex]) return;
            Checkpoint(); entry.BehaviorType = ids[pick.SelectedIndex]; SprMark(); refresh(); Describe(); Checkpoint();
        };
        Describe();
        return DetailCard("Native behavior", "Borrow an enemy's AI independently of its appearance. Patterns and traits can still be layered over native AI.",
            new StackPanel { Spacing=6, Children={pick,status} });
    }

    private Control EnemyMaterial(SpriteEntry s, Action refresh)
    {
        var defaultMaterial=new EntityMaterial();
        var panel=new StackPanel{Spacing=7};
        var grid=new WrapPanel();
        bool syncing=false;
        EntityMaterial Current()=>s.Material??defaultMaterial;
        void Change(EntityMaterial next)
        {
            if(syncing||_jBusy||_spr!=s)return;
            next=next.Clean();
            if(Current()==next)return;
            Checkpoint();s.Material=next.IsNeutral?null:next;SprMark();refresh();Checkpoint();
        }
        var settings=new List<(NumericUpDown Box,Func<EntityMaterial,int> Read)>();
        void Field(string name,string title,int min,int max,Func<EntityMaterial,int> read,Func<EntityMaterial,int,EntityMaterial> set)
        {
            var box=new NumericUpDown{Name="Material"+name,Minimum=min,Maximum=max,Increment=5,Value=read(Current()),Width=110,FormatString="0"};
            box.ValueChanged+=(_,_)=>{if(box.Value is decimal v)Change(set(Current(),(int)v));};
            settings.Add((box,read));
            grid.Children.Add(new StackPanel {Margin=new Thickness(0,0,8,6),Spacing=3,Children={new TextBlock{Text=title,FontSize=13},box}});
        }
        Field("Opacity","Opacity %",0,100,m=>m.Opacity,(m,v)=>m with{Opacity=v});
        Field("Hue","Hue °",-360,360,m=>m.Hue,(m,v)=>m with{Hue=v});
        Field("Saturation","Saturation %",-100,100,m=>m.Saturation,(m,v)=>m with{Saturation=v});
        Field("Contrast","Contrast %",-100,100,m=>m.Contrast,(m,v)=>m with{Contrast=v});
        Field("Brightness","Brightness %",-100,100,m=>m.Brightness,(m,v)=>m with{Brightness=v});
        Field("Strength","Effect strength %",0,100,m=>m.Strength,(m,v)=>m with{Strength=v});
        panel.Children.Add(grid);
        var effect=new ComboBox{Name="MaterialEffect",ItemsSource=new[]{"None","Pulse light","Spectral blue","White silhouette"},SelectedIndex=(int)Current().Effect,HorizontalAlignment=HorizontalAlignment.Stretch};
        effect.SelectionChanged+=(_,_)=>{if(effect.SelectedIndex>=0)Change(Current() with{Effect=(EntityPixelEffect)effect.SelectedIndex});};
        panel.Children.Add(effect);
        var shader=new TextBox{Name="MaterialShader",Text=Current().Shader??"",AcceptsReturn=true,MinHeight=60,
            FontFamily=new FontFamily("Consolas"),Watermark="rgb(r, g, b)"};
        var validity=new TextBlock {Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap,FontSize=12};
        var apply=new Button{Name="MaterialShaderApply",Content="Apply shader"};
        void Validate()
        {
            string error=EntityShader.Problem(shader.Text);
            validity.Text=error??"RGB and time in 0–1. Example: rgb(r, g, b * (0.5 + 0.5 * sin(time * 2 * pi)))";
            apply.IsEnabled=error==null;
        }
        shader.TextChanged+=(_,_)=>Validate();apply.Click+=(_,_)=>{if(EntityShader.Problem(shader.Text)==null)Change(Current() with{Shader=shader.Text??""});};
        Validate();panel.Children.Add(new Expander{Header="Optional pixel shader",Content=new StackPanel{Spacing=6,Children={shader,validity,apply}},IsExpanded=!string.IsNullOrWhiteSpace(Current().Shader)});
        var reset=new Button{Name="MaterialReset",Content="Reset material"};
        reset.Click+=(_,_)=>{Change(defaultMaterial);syncing=true;try{foreach(var (box,read) in settings)box.Value=read(Current());effect.SelectedIndex=(int)Current().Effect;shader.Text=Current().Shader;}finally{syncing=false;}};
        panel.Children.Add(reset);
        return DetailCard("Entity material","Live masked effects on native, borrowed or imported art. No changes to the game's shared colors.",panel);
    }

    private Control EnemyStudioPage(SpriteEntry s, Button duplicate, Button remove)
    {
        var source = _sprites.All.First(x => x.Id == s.Id);
        var actions = new WrapPanel();
        foreach (var control in new Control[] { NameCard(s), duplicate, remove })
        {
            control.Margin = new Thickness(0, 0, 8, 4);
            actions.Children.Add(control);
        }
        var summary = new TextBlock { Foreground = Ui.Muted, FontSize = 13, TextWrapping = TextWrapping.Wrap };
        void Refresh()
        {
            summary.Text = $"Variant of {source.Name} · Changes affect every placement of this variant. Duplicate for a different version, then place it from Enemies.";
            ToolTip.SetTip(duplicate, "Create a separate variant. Existing placements keep their current enemy.");
            ToolTip.SetTip(remove, $"Remove this variant. Its map placements revert to {source.Name}.");
            if (_enemyCards.TryGetValue(s, out var card)) card.Health.Text = HealthWords(s, true) + " · own";
        }
        Refresh();
        return new StackPanel
        {
            Name = "EnemyStudioPanel", Spacing = 10,
            Children =
            {
                actions, summary, EnemyComparison(s), EnemyBehaviorDonor(s, Refresh), EnemyMaterial(s, Refresh), EnemyTuning(s, Refresh), EnemyTraits(s, Refresh),
                DetailCard("Palette", "Use Look for custom pictures and animations", OwnColours(s))
            }
        };
    }
}
