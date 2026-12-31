using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private sealed class GameThumb : Control
    {
        private readonly MainWindow owner;
        private readonly GameEntry entry;
        private readonly int portrait;
        internal GameThumb(MainWindow w,GameEntry e)
        {
            owner=w; entry=e;
            Width=Height=36;
            Margin=new Thickness(0,1,8,2);
            RenderOptions.SetBitmapInterpolationMode(this,BitmapInterpolationMode.None);
            portrait=e.Sprite switch
            {
                0x73 when e.Node?.Kind==MapKind.Room => StoryRoomPortrait(e.Sprite,e.Node.Id),
                0x76 => StoryRoomPortrait(e.Sprite,0x80),
                _ => e.Sprite
            };
            if (portrait>=0) _=w.LoadPortrait(portrait,this);
        }

        public override void Render(DrawingContext dc)
        {
            var r=new Rect(Bounds.Size);
            dc.DrawRectangle(Ui.MapBack,null,r,6,6);
            if (owner._spritePictures.GetValueOrDefault(portrait) is {} sprite)
            {
                var size=sprite.Size*(32/Math.Max(sprite.Size.Width,sprite.Size.Height));
                dc.DrawImage(sprite,new Rect(r.Center.X-size.Width/2,r.Center.Y-size.Height/2,size.Width,size.Height));
            }
            else Symbol(dc,entry.Symbol,r.Deflate(6),SymbolColor(entry.Symbol));
        }
    }

    private Control GameRow(GameEntry e)
    {
        var text=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text=e.TitleLine,FontSize=13,TextWrapping=TextWrapping.Wrap,
            MaxLines=2,TextTrimming=TextTrimming.CharacterEllipsis });
        text.Children.Add(new TextBlock { Text=e.Node==null ? GameGroups[(int)e.Group] : e.Mark==null ? e.Node.Name : $"({e.Mark.X},{e.Mark.Y}) · {e.Node.Name}",Foreground=Ui.Muted,FontSize=12,
            TextTrimming=TextTrimming.CharacterEllipsis });
        return new DockPanel { Children={Docked(new GameThumb(this,e),Dock.Left),text} };
    }

    private static Button GameAction(string label, Action action, string name=null)
    {
        var b=new Button { Content=new TextBlock {Text=label,TextWrapping=TextWrapping.Wrap}, Margin=new Thickness(2),
            HorizontalContentAlignment=HorizontalAlignment.Left };
        if (name!=null) b.Name=name;
        b.Click+=(_,_)=>action();
        return b;
    }

    private async Task LocateGame(GameEntry e)
    {
        if (e.Node is not {} node) return;
        ShowEditor();
        if (node.Kind==MapKind.Area && e.Phases!=0 && (e.Phases & (1<<_spriteStep))==0)
            await SetStory(Enumerable.Range(0,3).First(i=>(e.Phases & (1<<i))!=0));
        if (_open!=node) { HideGenerators(); await Open(node); ShowInTree(node); }
        if (OpenMapKey!=e.Key) return;
        if (e.After) { SetLayer(EditLayer.Lower); await SetAfterView(true); return; }
        if (e.Mark is not {} mark) { await EditProperties(); return; }
        SetLayer(EditLayer.Events);
        bool Same(MapEvent m) => m.Kind==mark.Kind && m.Px==mark.Px && m.Py==mark.Py && Equals(m.Source,mark.Source);
        if ((_events.FirstOrDefault(m=>Same(m) && ReferenceEquals(m.Source,mark.Source)) ??
             _events.FirstOrDefault(Same)) is not {} live) return;
        ChooseOnly(live);
        OpenInspector(SideTab.Edit);
        BuildEditPanel();
        ShowMarkers();
        _mapScroll.UpdateLayout();
        if (_map.TranslatePoint(new Point(live.X*_map.Scale,live.Y*_map.Scale),_mapScroll) is {} pt)
            _mapScroll.Offset+=new Vector(pt.X-_mapScroll.Viewport.Width/2,pt.Y-_mapScroll.Viewport.Height/2);
    }

    // Each label describes the evidence. A shared line or a matching actor
    // is not a call and must not become an executable edge in the event book.
    internal static string GameRelation(GameEntry e,ScriptEvent s)
    {
        foreach (var p in s.Pages)
        {
            if (p.Trigger==EventTrigger.Scene && e.Scenes.Contains(p.Scene)) return "Related scene";
            if (e.Scenes.Length==0 && e.Key!=null && s.Map==e.Key && p.Trigger==EventTrigger.Scene &&
                e.Sprite>=0 && GameScenes.Of(p.Scene)?.Sprite==e.Sprite) return "Scene actor";
            if (e.StateId>0 && (e.Variable ? p.Variable==e.StateId : p.Switch1==e.StateId || p.Switch2==e.StateId))
                return "Page requires";
            foreach (var c in p.Commands)
            {
                if (e.Condition is int kind && (string.IsNullOrEmpty(c.T) ? s.Map : c.T)==e.Key)
                {
                    if (c.Op=="if" && c.Arg(0)==kind && (kind!=9 || c.Arg(1)==e.Chest)) return "Checks this state";
                    if (kind==9 && c.Op=="chest" && c.Arg(0)==e.Chest || kind==10 && c.Op=="boss") return "Changes this state";
                }
                if (e.StateId>0)
                {
                    if (c.Op=="if" && c.Arg(0)==(e.Variable?1:0) && c.Arg(1)==e.StateId) return "Checks this state";
                    if (c.Op==(e.Variable?"variable":"switch") && c.Arg(0)<=e.StateId && Math.Max(c.Arg(0),c.Arg(1))>=e.StateId)
                        return "Changes this state";
                }
                if (c.Op is "gamewords" or "message" && e.Words.Contains(c.Arg(0))) return "Shared text";
            }
        }
        return null;
    }

    private static EventCommand GameCondition(GameEntry e) => e.Condition is int kind
        ? new EventCommand("if",e.Key,kind,Math.Max(0,e.Chest))
        : e.StateId>0 && !e.Variable ? new EventCommand("if",null,0,e.StateId,1) : null;

    private Control GameConnections(GameEntry e,List<ScriptEvent> events,List<GameEntry> entries,
        Action<int> pick,Action<GameEntry> select,Action<string> visit)
    {
        var flow=new StackPanel { Spacing=7,Margin=new Thickness(12) };
        flow.Children.Add(GameRow(e));
        var links=new WrapPanel();
        if (e.Destination is {} key && StoryMap(key) is {} map)
            links.Children.Add(GameAction($"→ {map.Name} · {key}",()=>visit(key),"GameDestination"));
        foreach (var s in events)
        {
            var label=GameRelation(e,s) ?? (e.Destination!=null && s.Map==e.Destination ? "Destination" : e.Key!=null && s.Map==e.Key ? "Same map" : null);
            if (label==null) continue;
            links.Children.Add(GameAction($"{label} · {EventTitle(s)}",()=>pick(s.Id),"RelatedScript"+s.Id));
        }
        foreach (var (from,to) in QuestPaths)
        {
            var keyHere=(e.Key,e.Sprite);
            if (from!=keyHere && to!=keyHere) continue;
            foreach (var other in entries.Where(a=>(a.Key,a.Sprite)==(from==keyHere ? to : from)))
                links.Children.Add(GameAction((from==keyHere?"Route → ":"Route from · ")+other.Title,()=>select(other)));
        }
        if (e.Quest && e.Key!=null)
            foreach (var door in entries.Where(a=>a.Key==e.Key && a.Mark?.Kind==EventKind.Entrance && a.Destination!=null))
                links.Children.Add(GameAction($"Nearby entrance → {door.Title}",()=>select(door)));
        if (e.Node==null && e.Words.Length==1)
            foreach (var usage in entries.Where(other=>other.Node!=null && other.Words.Contains(e.Words[0])))
                links.Children.Add(GameAction($"{usage.Title} · {usage.Node.Name}",()=>select(usage)));
        if (e.Key=="room:000" && e.Group==GameGroup.Bosses && entries.FirstOrDefault(a=>a.Key==e.Key && a.Words.Contains(0x173)) is {} ending)
            links.Children.Add(GameAction("Final scene → Triforce room",()=>select(ending)));
        if (e.Node!=null && e.Group is GameGroup.Bosses or GameGroup.Changes)
            foreach (var other in entries.Where(a=>a.Key==e.Key && a!=e &&
                (a.Group is GameGroup.Bosses or GameGroup.Changes && !a.Words.Contains(0x173) || a.Slot>=0)))
                links.Children.Add(GameAction($"Same room · {other.Title}",()=>select(other)));
        if (e.Node!=null && e.Group==GameGroup.Rules)
            foreach (var other in entries.Where(a=>a.Key==e.Key && a!=e &&
                (a.Group==GameGroup.Rules || a.Chest>=0 || a.Mark?.Kind==EventKind.Door)))
                links.Children.Add(GameAction($"Same room · {other.Title}",()=>select(other)));
        flow.Children.Add(links);
        if (links.Children.Count==0) flow.Children.Add(Wrap("No related script or destination found. The game handles this entry directly."));
        return new ScrollViewer { Content=flow };
    }

    private void InspectGame(GameEntry e,StackPanel info,List<ScriptEvent> scripts,
        Action<string,int> database,Action<string> visit,Action<EventCommand> place)
    {
        info.Children.Add(new TextBlock { Name="GameEntryTitle",Text=e.Title,Foreground=Ui.Gold,FontSize=17,TextWrapping=TextWrapping.Wrap });
        info.Children.Add(Wrap(GameGroups[(int)e.Group]+" · "+e.Place+e.Steps));
        if (e.Sprite>=0) info.Children.Add(Wrap($"{(SpriteId)e.Sprite} · 0x{e.Sprite:X2}"));
        if (!string.IsNullOrWhiteSpace(e.Detail)) info.Children.Add(Wrap(e.Detail));
        if (e.Source!=null) info.Children.Add(Wrap($"Game logic · {e.Source}"));
        if (e.Quest) info.Children.Add(Wrap("The game controls timing and behavior. Descriptions refer to the original game."));
        var buttons=new WrapPanel();
        info.Children.Add(buttons);
        if (e.Group==GameGroup.Rules)
            buttons.Children.Add(GameAction("Edit room puzzle",()=>{
                _puzzleRoom=e.Node.Id; _puzzleSlot=Math.Max(0,e.Slot); ShowStory(0,true);
            },"GamePuzzle"));
        if (e.Rule!=null && GameState.Gates.Any(g=>g.Rule==e.Rule)) buttons.Children.Add(GameAction("Edit story gates",()=>database("Story",0),"GameGate"));
        if (e.Sprite>=0) buttons.Children.Add(GameAction("Edit shared character",()=>database("Person",e.Sprite),"GamePerson"));
        if (e.Node!=null && e.Group!=GameGroup.Rules)
            buttons.Children.Add(GameAction(e.After ? "Edit changed terrain" : e.Mark==null ? "Map properties" :
                "Edit on map",()=>_=LocateGame(e),"GameLocate"));
        if (e.Destination is {} dest && StoryMap(dest) is {} m)
            buttons.Children.Add(GameAction("Go to "+m.Name,()=>visit(dest)));
        if (e.StateId>0) info.Children.Add(Wrap($"{(e.Variable ? "Variable" : "Switch")} {e.StateId} · game save"));
        if (GameCondition(e) is {} guard)
        {
            var description=EventCommands.Describe(guard,_book);
            if (e.Group==GameGroup.Bosses) info.Children.Add(Wrap("Uses the saved room completion flag. In prize rooms the heart pickup sets it."));
            info.Children.Add(new TextBlock { Name="GameCondition",Text=description,TextWrapping=TextWrapping.Wrap,Foreground=Ui.Gold });
            info.Children.Add(Wrap("Check this when an event runs. Only the commands inside the condition depend on it. The event keeps its trigger."));
            var targets=scripts.Where(s=>s.Id>0 && !FixedScene(s)).SelectMany(s=>s.Pages.Select((p,i)=>(s,p,i)))
                .Where(t=>t.p.Commands.Count>0 && t.p.Trigger!=EventTrigger.Autorun &&
                    !t.p.Commands.Any(c=>c.Op is "jump" or "label" || c.Op=="if" && c.T==guard.T && c.N.SequenceEqual(guard.N)))
                .ToList();
            if (targets.Count>0)
            {
                var choice=new ComboBox { Name="GameGuardTarget", ItemsSource=targets.Select(t=>$"{EventTitle(t.s)} · {t.s.Map} · p{t.i+1}").ToArray(),
                    HorizontalAlignment=HorizontalAlignment.Stretch,SelectedIndex=0 };
                info.Children.Add(choice);
                info.Children.Add(GameAction("Preview condition on this page",()=>{
                    if (choice.SelectedIndex<0) return;
                    var t=targets[choice.SelectedIndex];
                    StoryForm(t.s,guard:guard,guardPage:t.i);
                },"GameGuard"));
            }
            info.Children.Add(GameAction("Place a new conditional event",()=>place(guard),"GameConditional"));
        }
        var gifts=GameGifts(e).Select(People.ItemName).ToArray();
        if (gifts.Length>0) info.Children.Add(Wrap("Possible gifts · "+string.Join(", ",gifts)));
        if (e.Words.Length>0)
        {
            info.Children.Add(Wrap(e.Sprite>=0 ? "Select a line to edit it everywhere this message is used. The game chooses which lines to play." :
                "Editing this text changes every use."));
            foreach (int line in e.Words.Where(i=>i>=0 && i<(_texts?.Count??0)))
            {
                string branch=(e.Sprite,line) switch
                {
                    (0xb6,0x11e)=>"Offer to follow", (0xb6,0x11f)=>"Paid 10", (0xb6,0x120)=>"Declined or short",
                    (0xb6,0x11b)=>"Offer to open", (0xb6,0x11d)=>"Paid 100", (0xb6,0x11c)=>"No entry",
                    (0xb9,0x15b)=>"Ball · no Pearl", (0xb9,0x15c)=>"Ball · has Pearl",
                    (0xb9,0x15d)=>"Bully · no Pearl", (0xb9,0x15e)=>"Bully · has Pearl",
                    (0xd6,0x16f)=>"First speech", (0xd6,0x170)=>"Final phase",
                    (0x52,0x142)=>"Meet Zora", (0x52,0x143)=>"Offer", (0x52,0x144)=>"Bought",
                    (0x52,0x145)=>"No sale", (0x52,0x146)=>"Declined",
                    (0xc0,0x12a)=>"First gift", (0xc0,0x12b)=>"Already has Quake",
                    (0x1f,0x104)=>"Needs a bottle", (0x1f,0x105)=>"Net offered", (0x1f,0x106)=>"Afterwards",
                    _=>""
                };
                var item=GameAction((branch.Length==0?"":branch+" · " )+$"0x{line:X3} · {_texts.Short(line)}",()=>database("Texts",line),"GameText"+line);
                info.Children.Add(Wrap(StoryReadable(_texts.Get(line))));
                ToolTip.SetTip(item,_texts.Get(line));
                item.HorizontalAlignment=HorizontalAlignment.Stretch;
                info.Children.Add(item);
            }
        }
    }
}
