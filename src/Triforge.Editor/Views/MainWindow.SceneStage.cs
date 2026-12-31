using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly Dictionary<int,List<SceneSetup>> _sceneSetups = new();
    private bool _sceneSetupsRead;
    private const string SceneSetupsName = "zelda3_story_setups.json";   // (the previews' setups: kept by a save and a backup, not shared)
    private string SceneSetupsPath => Path.Combine(Path.GetDirectoryName(_data.DataPath), SceneSetupsName);
    private void ReadSceneSetups()
    {
        if (_sceneSetupsRead) return;
        _sceneSetupsRead=true;
        try
        {
            if (!File.Exists(SceneSetupsPath)) return;
            var saved=System.Text.Json.JsonSerializer.Deserialize<List<SceneSetup>>(File.ReadAllText(SceneSetupsPath));
            if (saved==null || saved.Any(s=>s==null || s.Switches==null || s.Variables==null || s.Items==null || s.Self==null))
                throw new InvalidDataException("A preview setup is incomplete.");
            _sceneSetups[0]=saved;
        }
        catch (Exception ex) { _state.Text="Could not read preview setups: "+ex.Message; _sceneSetupsRead=false; }
    }
    private void WriteSceneSetups()
    {
        if (!_sceneSetupsRead) throw new InvalidOperationException("The existing setup file could not be read; it was preserved.");
        File.WriteAllText(SceneSetupsPath+".new",System.Text.Json.JsonSerializer.Serialize(_sceneSetups.GetValueOrDefault(0) ?? new(),new System.Text.Json.JsonSerializerOptions { WriteIndented=true }));
        File.Move(SceneSetupsPath+".new",SceneSetupsPath,true);
    }
    internal sealed record StageActor(int Id, string Name, int Portrait, ScenePose Pose, bool Editable);

    internal sealed class SceneStage : Control
    {
        private readonly MainWindow _owner;
        private WriteableBitmap _map;
        private double _scale;
        private Point _offset;
        private double _zoom=1;
        private bool _focusActors=true;
        private Vector _pan;
        private Point? _panStart;
        private Vector _panOrigin;
        private StageActor _drag;
        private Point? _destination;
        internal List<StageActor> Actors = new();
        internal Dictionary<int,ScenePose> Poses = new();
        internal List<SceneBeat> Beats = new();
        internal Action<int,PixelPoint> Move;
        internal Action<int> Select;
        internal int Selected;
        internal bool Playing;
        internal SceneStage(MainWindow owner)
        {
            _owner=owner; Name="SceneStage"; ClipToBounds=true;
            RenderOptions.SetBitmapInterpolationMode(this,BitmapInterpolationMode.None);
            DetachedFromVisualTree+=(_,_)=>{ _map?.Dispose(); _map=null; };
            PointerWheelChanged+=(_,e)=>{_zoom=Math.Clamp(_zoom*Math.Pow(1.15,e.Delta.Y),.5,8);InvalidateVisual();e.Handled=true;};
            PointerPressed+=(_,e)=>
            {
                if(e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed) {_panStart=e.GetPosition(this);_panOrigin=_pan;e.Pointer.Capture(this);return;}
                if (Playing || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                var point=e.GetPosition(this);
                _drag=Actors.OrderBy(a=>((Vector)(At(Poses.GetValueOrDefault(a.Id,a.Pose).Tile)-point)).Length).FirstOrDefault(a=>((Vector)(At(Poses.GetValueOrDefault(a.Id,a.Pose).Tile)-point)).Length<19);
                if (_drag==null) return;
                Selected=_drag.Id; Select?.Invoke(Selected); _destination=null;
                e.Pointer.Capture(this); e.Handled=true; InvalidateVisual();
            };
            PointerMoved+=(_,e)=>{if(_panStart is {} start) {_pan=_panOrigin+(Vector)(e.GetPosition(this)-start);InvalidateVisual();return;} if(_drag==null) return; _destination=Tile(e.GetPosition(this)); InvalidateVisual(); };
            PointerCaptureLost+=(_,_)=>{ _panStart=null;_drag=null; _destination=null; InvalidateVisual(); };
            PointerReleased+=(_,e)=>
            {
                var actor=_drag; var dest=_destination; _panStart=null;_drag=null; _destination=null;
                e.Pointer.Capture(null);
                if(actor?.Editable==true && dest is {} p) Move?.Invoke(actor.Id,new PixelPoint((int)p.X,(int)p.Y));
                InvalidateVisual();
            };
        }
        internal void Art(Picture art)
        {
            _map?.Dispose(); _map=art==null?null:Bitmaps.From(art); InvalidateVisual();
        }
        internal Point At(Point tile) => _offset+new Vector((tile.X+.5)*16*_scale,(tile.Y+.5)*16*_scale);
        internal void Fit() { _focusActors=!_focusActors;_zoom=1;_pan=default;InvalidateVisual(); }
        private Point Tile(Point point) => new(Math.Clamp(Math.Floor((point.X-_offset.X)/(16*_scale)),0,Math.Max(0,(_map?.PixelSize.Width??16)/16-1)),
            Math.Clamp(Math.Floor((point.Y-_offset.Y)/(16*_scale)),0,Math.Max(0,(_map?.PixelSize.Height??16)/16-1)));
        public override void Render(DrawingContext dc)
        {
            dc.DrawRectangle(Ui.MapBack,null,new Rect(Bounds.Size));
            if(_map==null || Bounds.Width<10 || Bounds.Height<10) return;
            _scale=Math.Min((Bounds.Width-28)/_map.PixelSize.Width,(Bounds.Height-44)/_map.PixelSize.Height)*_zoom;
            _offset=new Point((Bounds.Width-_map.PixelSize.Width*_scale)/2,(Bounds.Height-_map.PixelSize.Height*_scale)/2)+_pan;
            if(_focusActors && Actors.Count>0)
            {
                var points=Actors.Where(a=>a.Editable).Select(a=>a.Pose.Tile).Concat(Beats.SelectMany(b=>b.After.Where(p=>Actors.Any(a=>a.Editable && a.Id==p.Key)).Select(p=>p.Value.Tile))).ToList();
                if(points.Count>0)
                {
                    double x0=points.Min(p=>p.X),x1=points.Max(p=>p.X),y0=points.Min(p=>p.Y),y1=points.Max(p=>p.Y);
                    _scale=Math.Max(_scale,Math.Min(Bounds.Width/(Math.Max(10,x1-x0+8)*16),Bounds.Height/(Math.Max(10,y1-y0+8)*16))*_zoom);
                    _offset=new Point(Bounds.Width/2-(x0+x1+1)*8*_scale,Bounds.Height/2-(y0+y1+1)*8*_scale)+_pan;
                }
            }
            dc.DrawImage(_map,new Rect(_offset,new Size(_map.PixelSize.Width*_scale,_map.PixelSize.Height*_scale)));
            foreach(var beat in Beats)
                foreach(var (id,after) in beat.After)
                    if(beat.Before.TryGetValue(id,out var before) && before.Tile!=after.Tile)
                    {
                        var a=At(before.Tile); var b=At(after.Tile);
                        dc.DrawLine(new Pen(id==Selected?Ui.Gold:RouteInk,2),a,b);
                        dc.DrawEllipse(Ui.Gold,null,b,3,3);
                    }
            foreach(var actor in Actors)
            {
                var pose=Poses.GetValueOrDefault(actor.Id,actor.Pose);
                if(pose.Hidden) continue;
                var at=At(pose.Tile);
                dc.DrawEllipse(Ui.MapBack,new Pen(actor.Id==Selected?Ui.Gold:actor.Editable?Ui.Ok:RouteInk,actor.Id==Selected?3:1),at,17,17);
                if(_owner._spritePictures.GetValueOrDefault(actor.Portrait) is {} picture)
                {
                    var size=picture.Size*(30/Math.Max(picture.Size.Width,picture.Size.Height));
                    dc.DrawImage(picture,new Rect(at.X-size.Width/2,at.Y-size.Height/2,size.Width,size.Height));
                }
                else Symbol(dc,actor.Id==0?"Action":"Touch",new Rect(at.X-10,at.Y-10,20,20),Ui.Gold);
                var delta=EventRoute.Delta(pose.Facing);
                dc.DrawLine(new Pen(Ui.Gold,2),at+new Vector(delta.Dx*18,delta.Dy*18),at+new Vector(delta.Dx*25,delta.Dy*25));
                var text=new FormattedText(actor.Name,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Inter"),11,Ui.Cream);
                var rect=new Rect(at.X-text.Width/2-3,at.Y+26,text.Width+6,text.Height+2);
                dc.DrawRectangle(Ui.MapBack,null,rect,3,3); dc.DrawText(text,new Point(rect.X+3,rect.Y+1));
            }
            if(_drag!=null && _destination is {} target)
                dc.DrawLine(new Pen(Ui.Gold,3),At(Poses.GetValueOrDefault(_drag.Id,_drag.Pose).Tile),At(target));
        }
    }

    // The hierarchy edits the actual page/branch/route structure. Preview state
    // and playhead are separate from both project data and the player's saves.
    private Control SceneDirector(ScriptEvent draft, List<ScriptEvent> extraActors, Dictionary<int,ScriptEvent> editedActors, Func<int> pageIndex,
        Action<int,int> inspect, Action changed, Action<PixelPoint> position, Action<string> renameScene, Action<Func<Task>> registerRefresh, Action<Func<SceneSetup>> registerSetup)
    {
        var tree=new TreeView { Name="SceneContainers", Margin=new Thickness(4) };
        var stage=new SceneStage(this);
        var status=StoryWords("Select a character on the map, then drag to add movement. Select an action on the left to edit its details.");
        var selection=StoryWords("Select a character on the map",true);
        var speech=StoryWords(""); speech.Name="SceneSpeech";
        var stateLabel=StoryWords(""); stateLabel.Name="SceneStateResult";
        var timeline=new StackPanel { Orientation=Orientation.Horizontal,Spacing=5 };
        var scrub=new Slider { Name="ScenePlayhead", Minimum=0,Maximum=1 };
        System.Threading.Timer timer=null;
        int playVersion=0;
        var setup=new SceneSetup();
        registerSetup(()=>setup.Copy());
        ReadSceneSetups();
        var stateFields=new StackPanel { Spacing=4 };
        var stateWindow=new Flyout { Content=new ScrollViewer { Content=stateFields,MaxHeight=480,Width=310 } };
        var stateButton=new Button { Name="SceneSetup",Content="Try another state…",Flyout=stateWindow };
        SceneRehearsal rehearsal=null;
        int selectedStart=-1,selectedEnd=-1,selectedPage=0,version=0;
        bool rebuilding=false,routeMode=true;
        string lastSignature=null;
        var allActors=new List<StageActor>();
        TreeViewItem cast=null;
        IEnumerable<ScriptEvent> MapActors() => _book.Events.Where(e=>e.Map==draft.Map && e.Id!=draft.Id).Select(e=>editedActors.GetValueOrDefault(e.Id,e)).Concat(extraActors).Append(draft).DistinctBy(e=>e.Id);
        ScriptEvent ActorDraft(int id)
        {
            if(id==draft.Id)return draft;
            if(extraActors.FirstOrDefault(e=>e.Id==id) is {} added)return added;
            if(editedActors.TryGetValue(id,out var edited))return edited;
            if(_book.Events.FirstOrDefault(e=>e.Id==id) is not {} source)return null;
            return editedActors[id]=new ScriptEvent {Id=source.Id,Name=source.Name,Map=source.Map,X=source.X,Y=source.Y,Pages=source.Pages.Select(p=>PageFrom(PageJson(p))).ToList()};
        }
        void RefreshCast()
        {
            allActors=new(){new(0,"Player",-1,new ScenePose(new Point(setup.PlayerX??Math.Max(0,draft.X-2),setup.PlayerY??draft.Y)),true)};
            // Self switches belong to the scene being rehearsed, not every actor.
            var otherState=setup.Copy(); otherState.Self.Clear();
            foreach(var ev in MapActors())
            {
                int p=(ev.Id==draft.Id?setup:otherState).Active(ev);
                if(p<0 && ev.Id!=draft.Id)continue;
                var page=p<0?null:ev.Pages[p];
                int portrait=page==null?-1:StoryPortrait(page);
                if(portrait<0 && ev.Id!=draft.Id)continue;
                var actor=new StageActor(ev.Id,ev.Id==draft.Id?"This event"+(p<0?" · inactive":""):ev.Name,portrait,
                    new ScenePose(new Point(ev.X,ev.Y)),!FixedScene(ev)&&page?.GameBehavior!=true);
                allActors.Add(actor);_=LoadPortrait(portrait,stage);
            }
            foreach(var e in _storyContext?.Entries.Where(e=>e.Key==draft.Map && e.Sprite>=0 && e.Mark!=null)??Enumerable.Empty<GameEntry>())
            {
                var pose=new ScenePose(new Point(e.Mark.X,e.Mark.Y));
                if(allActors.Any(a=>a.Pose.Tile==pose.Tile))continue;
                allActors.Add(new(-1000-allActors.Count,e.Title,e.Sprite,pose,false));_=LoadPortrait(e.Sprite,stage);
            }
            stage.Actors=allActors;
            if(cast!=null)
            {
                rebuilding=true;cast.Items.Clear();
                foreach(var actor in allActors)cast.Items.Add(new TreeViewItem {Header=actor.Name+(actor.Editable?"":" · game reference"),Tag=actor});
                rebuilding=false;
            }
        }
        var pendingEdit=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(180) };
        void Stop() { ++playVersion; timer?.Dispose();timer=null; stage.Playing=false; }
        ScriptEvent Current() => new() { Id=draft.Id,Map=draft.Map,Name=draft.Name,X=draft.X,Y=draft.Y,Pages=draft.Pages };
        void RebuildPreview()
        {
            Stop();
            RefreshCast();
            rehearsal=SceneRehearsal.Build(Current(),setup,allActors.Where(a=>a.Id==0 || a.Portrait>=0).ToDictionary(a=>a.Id,a=>a.Pose),n=>_texts?.Get(n)??"");
            stage.Beats=rehearsal.Beats; scrub.Maximum=Math.Max(1,rehearsal.Length); scrub.Value=0;
            timeline.Children.Clear();
            foreach(var beat in rehearsal.Beats.DistinctBy(b=>b.Command))
            {
                var b=GameAction($"{beat.Start/60d:0.0}s · {beat.Caption}",()=>{scrub.Value=beat.Start; inspect(rehearsal.Page,beat.Command);});
                b.MinWidth=90; timeline.Children.Add(b);
            }
            stateLabel.Text=rehearsal.Page<0 ? "No active page" : $"Page {rehearsal.Page+1} active · {rehearsal.Length/60d:0.0}s storyboard";
            status.Text=rehearsal.Limitation ?? "Storyboard preview · no collision or AI simulation · dialogue holds for 2 seconds. Test in game for exact behavior.";
            ShowFrame();
        }
        void ShowFrame()
        {
            var beat=rehearsal?.Beats.LastOrDefault(b=>b.Start<=scrub.Value);
            stage.Poses=allActors.ToDictionary(a=>a.Id,a=>a.Pose); speech.Text="";
            if(beat!=null)
            {
                double t=Math.Clamp((scrub.Value-beat.Start)/beat.Duration,0,1);
                foreach(var (id,after) in beat.After)
                {
                    var before=beat.Before.GetValueOrDefault(id,after);
                    stage.Poses[id]=after with { Tile=before.Tile+(after.Tile-before.Tile)*t };
                }
                speech.Text=StoryReadable(beat.Dialogue??"");
                stateLabel.Text=$"Page {rehearsal.Page+1} · {scrub.Value/60d:0.0}s / {rehearsal.Length/60d:0.0}s · {beat.State.Switches.Count} switches on";
            }
            stage.InvalidateVisual();
        }
        scrub.ValueChanged+=(_,_)=>ShowFrame();
        void Play()
        {
            RebuildPreview(); if(rehearsal.Length==0)return;
            stage.Playing=true; int playing=++playVersion;
            timer=new System.Threading.Timer(_=>Dispatcher.UIThread.Post(()=>
            {
                if(playing!=playVersion || !stage.Playing)return;
                if(scrub.Value>=rehearsal.Length){Stop();return;}
                scrub.Value=Math.Min(rehearsal.Length,scrub.Value+2);
            }),null,0,33);
        }
        var toolbar=new WrapPanel { Margin=new Thickness(4) };
        var play=GameAction("▶ Play scene",Play,"SceneReplay");play.Classes.Add("gold");toolbar.Children.Add(play);
        toolbar.Children.Add(GameAction("Ⅱ Pause",Stop,"ScenePause"));
        toolbar.Children.Add(GameAction("↺ Reset",()=>{Stop();scrub.Value=0;ShowFrame();},"SceneReset"));
        toolbar.Children.Add(stateButton);
        var fit=GameAction("Map / actors",stage.Fit);ToolTip.SetTip(fit,"Switch between the whole map and a close view of the actors.");toolbar.Children.Add(fit);
        var mode=new ComboBox { Name="SceneDragMode",ItemsSource=new[]{"Drag = add movement","Drag = place actor"},SelectedIndex=0,Margin=new Thickness(3) };
        mode.SelectionChanged+=(_,_)=>routeMode=mode.SelectedIndex==0; toolbar.Children.Add(mode);
        var actorFields=new StackPanel {Spacing=7};
        var actorFlyout=new Flyout {Content=actorFields};
        var editActor=new Button {Content="Actor settings…",Flyout=actorFlyout,IsEnabled=false};
        actorFlyout.Opening+=(_,_)=>
        {
            actorFields.Children.Clear();
            if(ActorDraft(stage.Selected) is not {} actor)return;
            actorFields.Children.Add(StoryWords("Character name"));
            var name=new TextBox {Name="SceneActorName",Text=actor.Name,MinWidth=240};actorFields.Children.Add(name);
            name.TextChanged+=(_,_)=>{actor.Name=name.Text??"";if(actor==draft)renameScene(actor.Name);selection.Text=actor.Name;changed();};
            int p=setup.Active(actor);if(p<0)p=0;
            var appearance=actor.Pages[p];
            actorFields.Children.Add(StoryWords("Appearance"));
            var options=Choices(ParamKind.Sprite);
            var look=new ComboBox {ItemsSource=options.Select(o=>o.Item2).ToArray(),SelectedIndex=options.FindIndex(o=>o.Item1==appearance.Sprite)};
            look.SelectionChanged+=(_,_)=>{if(look.SelectedIndex>=0){appearance.Sprite=options[look.SelectedIndex].Item1;changed();_=Refresh();}};actorFields.Children.Add(look);
            actorFields.Children.Add(StoryWords("To move its starting position, choose ‘Drag = place actor’ above the map."));
        };
        stage.Select=id=>
        {
            var actor=allActors.First(a=>a.Id==id);selection.Text=actor.Name;
            editActor.IsEnabled=id>0 && actor.Editable;
            status.Text=actor.Editable?actor.Name+" selected · "+(routeMode?"drag on the map to add a movement action.":"drag on the map to change its starting position."):actor.Name+" · game reference. Original choreography is still engine-owned.";
        };
        stage.Move=(id,to)=>
        {
            Stop();
            if(!routeMode)
            {
                if(id==0) { setup.PlayerX=to.X;setup.PlayerY=to.Y; }
                else if(id==draft.Id) { draft.X=to.X;draft.Y=to.Y;position(to); }
                else if(ActorDraft(id) is {} actor) {actor.X=to.X;actor.Y=to.Y;}
                changed(); _=Refresh(); return;
            }
            int page=pageIndex(); if(draft.Pages[page].Trigger==EventTrigger.Scene) {status.Text="Native choreography cannot yet be replaced by an event route.";return;}
            if(id==draft.Id && draft.Pages[page].Sprite<0) {status.Text="Choose a visible character for this event before drawing its movement.";return;}
            var commands=draft.Pages[page].Commands;
            int at=Insertion(commands,page);
            var previous=rehearsal.Beats.LastOrDefault(b=>b.Command<at);
            var actorAt=(previous?.After.GetValueOrDefault(id) ?? allActors.First(a=>a.Id==id).Pose).Tile;
            var steps=new List<string>();
            int dx=to.X-(int)Math.Round(actorAt.X),dy=to.Y-(int)Math.Round(actorAt.Y);
            steps.AddRange(Enumerable.Repeat(dx<0?"Left":"Right",Math.Abs(dx)));
            steps.AddRange(Enumerable.Repeat(dy<0?"Up":"Down",Math.Abs(dy)));
            if(steps.Count==0) return;
            commands.Insert(at,new EventCommand("route",string.Join("\n",steps),id==draft.Id?-1:id,0,1,1));
            changed(); inspect(page,at); _=Refresh();
        };
        int Insertion(List<EventCommand> commands,int page)
        {
            if(selectedPage!=page || selectedStart<0 || selectedStart>=commands.Count)
                return commands.Count>0 && commands[^1].Op is "selfswitch" or "exit" ? commands.Count-1 : commands.Count;
            if(commands[selectedStart].Op=="if")
            {
                int depth=0;
                for(int i=selectedStart+1;i<selectedEnd;i++)
                {
                    if(commands[i].Op=="else" && depth==0)return i;
                    if(EventCommands.Kind(commands[i].Op)?.OpensBlock==true)depth++;
                    if(commands[i].Op=="end")depth--;
                }
            }
            return EventCommands.Kind(commands[selectedStart].Op)?.OpensBlock==true ? selectedEnd : selectedEnd+1;
        }
        void Insert(string op)
        {
            int page=pageIndex(); var p=draft.Pages[page];
            if(p.Trigger==EventTrigger.Scene) {status.Text="Native scene hooks support immediate story updates only.";return;}
            int at=Insertion(p.Commands,page);
            var k=EventCommands.Kind(op);
            var cmd=op=="if"?new EventCommand("if",null,0,1,1):new EventCommand(op,"",k.Params.Select(x=>x.Default).ToArray());
            p.Commands.Insert(at,cmd);
            if(k.OpensBlock) p.Commands.Insert(at+1,new EventCommand("end"));
            changed(); inspect(page,at); _=Refresh();
        }
        var add=new WrapPanel();
        add.Children.Add(GameAction("+ Dialogue",()=>Insert("text"),"SceneAddtext"));
        var more=new StackPanel {Spacing=4};
        var moreFlyout=new Flyout {Content=more};
        foreach(var (op,label) in new[]{("wait","Wait before the next action"),("if","Branch on a condition"),("switch","Change a story switch")})
            more.Children.Add(GameAction(label,()=>{moreFlyout.Hide();Insert(op);},"SceneAdd"+op));
        add.Children.Add(new Button {Content="+ More actions…",Flyout=moreFlyout});
        var operations=new WrapPanel();
        void Remove()
        {
            if(selectedStart<0) return;
            var commands=draft.Pages[selectedPage].Commands;
            if((uint)selectedEnd>=commands.Count || commands[selectedStart].Op is "else" or "when" or "end" || draft.Pages[selectedPage].Trigger==EventTrigger.Scene) return;
            commands.RemoveRange(selectedStart,selectedEnd-selectedStart+1);
            selectedStart=selectedEnd=-1; changed();inspect(selectedPage,-1);_=Refresh();
        }
        operations.Children.Add(GameAction("Remove",Remove,"SceneRemove"));
        operations.Children.Add(GameAction("Duplicate",()=>
        {
            if(selectedStart<0) return;
            var p=draft.Pages[selectedPage]; if(p.Trigger==EventTrigger.Scene || p.Commands[selectedStart].Op is "else" or "when" or "end") return;
            var copies=p.Commands.Skip(selectedStart).Take(selectedEnd-selectedStart+1).Select(c=>new EventCommand(c.Op,c.T,(int[])c.N.Clone())).ToList();
            p.Commands.InsertRange(selectedEnd+1,copies);changed();inspect(selectedPage,selectedEnd+1);_=Refresh();
        },"SceneDuplicate"));
        void MoveContainer(bool down)
        {
            if(selectedStart<0) return;
            var p=draft.Pages[selectedPage];var commands=p.Commands;
            if(p.Trigger==EventTrigger.Scene || commands[selectedStart].Op is "else" or "when" or "end")return;
            int Depth(int at)
            {
                int depth=0;for(int i=0;i<at;i++){if(EventCommands.Kind(commands[i].Op)?.OpensBlock==true)depth++;if(commands[i].Op=="end")depth--;}return depth;
            }
            int other=down?selectedEnd+1:selectedStart-1;
            if(other<0 || other>=commands.Count)return;
            if(!down && commands[other].Op=="end")
            {
                int depth=1;other--;for(;other>=0;other--){if(commands[other].Op=="end")depth++;if(EventCommands.Kind(commands[other].Op)?.OpensBlock==true && --depth==0)break;}
            }
            if(other<0 || commands[other].Op is "else" or "when" or "end" || Depth(other)!=Depth(selectedStart))return;
            int count=selectedEnd-selectedStart+1;
            int destination=down?SceneRehearsal.BlockEnd(commands,other)+1-count:other;
            var moved=commands.GetRange(selectedStart,count);commands.RemoveRange(selectedStart,count);commands.InsertRange(destination,moved);
            selectedStart=destination;selectedEnd=destination+count-1;changed();inspect(selectedPage,selectedStart);_=Refresh();
        }
        operations.Children.Add(GameAction("↑ Earlier",()=>MoveContainer(false),"SceneContainerUp"));
        operations.Children.Add(GameAction("↓ Later",()=>MoveContainer(true),"SceneContainerDown"));
        add.Children.Add(new Button {Content="Selected action…",Flyout=new Flyout {Content=operations}});
        var actorSprites=Choices(ParamKind.Sprite);
        var palette=new ComboBox { Name="SceneActorPalette",ItemsSource=actorSprites.Select(p=>p.Item2).ToArray(),SelectedIndex=Math.Max(0,actorSprites.FindIndex(p=>p.Item1==(int)SpriteId.KakarikoAdult)),MaxWidth=190 };
        add.Children.Add(palette);
        var addActor=GameAction("+ Actor",()=>
        {
            if(FixedScene(draft)) {status.Text="Add actors to an authored scene. Native scene actors stay controlled by the game.";return;}
            var sprites=Choices(ParamKind.Sprite); if(palette.SelectedIndex<0) return;
            int sprite=sprites[palette.SelectedIndex].Item1;
            extraActors.Add(new ScriptEvent { Id=int.MaxValue-1-extraActors.Count,Name=$"Actor {extraActors.Count+1}",Map=draft.Map,X=draft.X+1,Y=draft.Y,
                Pages=new(){new EventPage {Sprite=sprite,Trigger=EventTrigger.Call,Through=true}} });
            changed();_=Refresh();stage.Selected=extraActors[^1].Id;stage.Select(stage.Selected);
        },"SceneAddActor");
        addActor.IsEnabled=palette.IsEnabled=draft.Map!="Common" && !FixedScene(draft);
        add.Children.Add(addActor);
        tree.SelectionChanged+=(_,_)=>
        {
            if(rebuilding) return;
            if(tree.SelectedItem is TreeViewItem {Tag:StageActor actor}) {stage.Selected=actor.Id;stage.Select?.Invoke(actor.Id);stage.InvalidateVisual();return;}
            if(tree.SelectedItem is not TreeViewItem {Tag:ValueTuple<int,int,int> tag}) return;
            (selectedPage,selectedStart,selectedEnd)=tag; inspect(selectedPage,selectedStart);
        };
        void StateFields()
        {
            stateFields.Children.Clear();
            stateFields.Children.Add(StoryWords("Preview setups · saved with this project",true));
            var presets=_sceneSetups.GetValueOrDefault(0)??new();
            foreach(var saved in presets)
                stateFields.Children.Add(GameAction(saved.Name,()=>{setup=saved.Copy();StateFields();RebuildPreview();}));
            var name=new TextBox { Name="SceneSetupName",Text=setup.Name,PlaceholderText="Setup name" };
            stateFields.Children.Add(name);
            stateFields.Children.Add(GameAction("Keep this setup",()=>
            {
                setup.Name=string.IsNullOrWhiteSpace(name.Text)?"Setup":name.Text.Trim();
                if(!_sceneSetups.TryGetValue(0,out var saved)) _sceneSetups[0]=saved=new();
                saved.RemoveAll(s=>s.Name==setup.Name);saved.Add(setup.Copy());
                try { WriteSceneSetups(); StateFields(); } catch(Exception ex) { status.Text="Could not save setup: "+ex.Message; }
            },"SceneKeepSetup"));
            stateFields.Children.Add(GameAction("All off / empty",()=>{setup=new();StateFields();RebuildPreview();}));
            stateFields.Children.Add(GameAction("Meet selected page requirements",()=>
            {
                var p=draft.Pages[pageIndex()]; setup=new();
                foreach(int s in new[]{p.Switch1,p.Switch2}.Where(n=>n>0)) setup.Switches.Add(s);
                if(p.Item>=0) setup.Items.Add(p.Item);if(!string.IsNullOrEmpty(p.SelfSwitch)) setup.Self.Add(p.SelfSwitch);
                if(p.Variable>0) setup.Variables[p.Variable]=p.VariableAtLeast;StateFields();RebuildPreview();
            },"SceneMeetRequirements"));
            var mapPages=MapActors().SelectMany(e=>e.Pages).ToList();
            var commands=mapPages.SelectMany(p=>p.Commands).ToList();
            var switches=mapPages.SelectMany(p=>new[]{p.Switch1,p.Switch2}).Concat(commands.Where(c=>c.Op=="switch").SelectMany(c=>Enumerable.Range(Math.Max(1,c.Arg(0)),Math.Max(0,Math.Min(9999,Math.Max(c.Arg(0),c.Arg(1)))-Math.Max(1,c.Arg(0))+1))))
                .Concat(commands.Where(c=>c.Op=="if" && c.Arg(0)==0).Select(c=>c.Arg(1))).Where(n=>n>0).Distinct();
            foreach(int n in switches)
            {
                var check=new CheckBox {Name="SceneStateSwitch"+n,Content=$"Switch {n} · {_book.SwitchName(n)}",IsChecked=setup.Switches.Contains(n)};
                check.IsCheckedChanged+=(_,_)=>{if(check.IsChecked==true) setup.Switches.Add(n);else setup.Switches.Remove(n);RebuildPreview();};stateFields.Children.Add(check);
            }
            foreach(string key in new[]{"A","B","C","D"})
            {
                var check=new CheckBox {Name="SceneStateSelf"+key,Content="This scene · self switch "+key,IsChecked=setup.Self.Contains(key)};
                check.IsCheckedChanged+=(_,_)=>{if(check.IsChecked==true) setup.Self.Add(key);else setup.Self.Remove(key);RebuildPreview();};stateFields.Children.Add(check);
            }
            foreach(int n in mapPages.Select(p=>p.Variable).Concat(commands.Where(c=>c.Op=="variable").Select(c=>c.Arg(0))).Concat(commands.Where(c=>c.Op=="if"&&c.Arg(0)==1).SelectMany(c=>c.Arg(4)!=0?new[]{c.Arg(1),c.Arg(3)}:new[]{c.Arg(1)})).Where(n=>n>0).Distinct())
            {
                stateFields.Children.Add(StoryWords($"Variable {n} · {_book.VariableName(n)}"));
                var value=new NumericUpDown {Name="SceneStateVariable"+n,Minimum=-999999,Maximum=999999,Value=setup.Variables.GetValueOrDefault(n)};
                value.ValueChanged+=(_,_)=>{setup.Variables[n]=(int)(value.Value??0);RebuildPreview();};stateFields.Children.Add(value);
            }
            foreach(int n in mapPages.Select(p=>p.Item).Concat(commands.Where(c=>c.Op=="if"&&c.Arg(0)==3).Select(c=>c.Arg(1))).Where(n=>n>=0).Distinct())
            {
                var check=new CheckBox {Name="SceneStateItem"+n,Content="Has "+(ItemId)n,IsChecked=setup.Items.Contains(n)};
                check.IsCheckedChanged+=(_,_)=>{if(check.IsChecked==true) setup.Items.Add(n);else setup.Items.Remove(n);RebuildPreview();};stateFields.Children.Add(check);
            }
        }
        stateWindow.Opening+=(_,_)=>StateFields();
        async Task Refresh()
        {
            string signature=$"{draft.Map}/{draft.X}/{draft.Y}/{pageIndex()}/"+string.Join("\n",draft.Pages.Select(PageJson))+string.Join(";",extraActors.Concat(editedActors.Values).Select(a=>$"{a.Id}/{a.X}/{a.Y}/{a.Name}/{string.Join("",a.Pages.Select(PageJson))}"));
            if(stage.Playing && signature==lastSignature)return;
            lastSignature=signature;
            int revision=++version;
            Stop(); rebuilding=true; tree.Items.Clear();
            for(int p=0;p<draft.Pages.Count;p++)
            {
                int index=p; var page=draft.Pages[p];
                var root=new TreeViewItem { Header=$"Page {p+1} · {TriggerLabel(page.Trigger)}",IsExpanded=true,Tag=(p,-1,-1) };
                root.Items.Add(new TreeViewItem { Header="⚡ "+TriggerLabel(page.Trigger),Tag=(p,-1,-1) });
                root.Items.Add(new TreeViewItem { Header="◇ Requirements",Tag=(p,-1,-1) });
                var sequence=new TreeViewItem {Header="▸ Sequence",IsExpanded=true,Tag=(p,-1,-1)};
                var containers=new Stack<TreeViewItem>();containers.Push(sequence);
                for(int i=0;i<page.Commands.Count;i++)
                {
                    var c=page.Commands[i]; if(ReadVoice(c)!=null)continue;
                    if(c.Op=="end") {if(containers.Count>1)containers.Pop();continue;}
                    var title=c.Op=="route" ? "Move "+(c.Arg(0)<0?"this event":c.Arg(0)==0?"Player":MapActors().FirstOrDefault(a=>a.Id==c.Arg(0))?.Name??"actor")+" · "+EventRoute.Lines(c.T).Count()+" steps" : EventCommands.Describe(c,_book,Word);
                    var item=new TreeViewItem {Header=new TextBlock {Text=$"{i+1} · {title}",TextWrapping=TextWrapping.Wrap,MaxWidth=Math.Max(85,185-(containers.Count+2)*16)},Tag=(index,i,SceneRehearsal.BlockEnd(page.Commands,i)),IsExpanded=c.Op!="route"};
                    containers.Peek().Items.Add(item);
                    if(c.Op=="route") foreach(var step in EventRoute.Lines(c.T)) item.Items.Add(new TreeViewItem {Header=step,Tag=(index,i,i)});
                    if(EventCommands.Kind(c.Op)?.OpensBlock==true)containers.Push(item);
                }
                root.Items.Add(sequence);tree.Items.Add(root);
            }
            rebuilding=false;
            cast=new TreeViewItem {Header="Actors",IsExpanded=true};
            RebuildPreview();
            tree.Items.Insert(0,cast);
            try {var art=await StoryPicture(draft.Map);if(revision==version)stage.Art(art);}
            catch(Exception ex){if(revision==version)status.Text="Map preview unavailable: "+ex.Message;}
        }
        pendingEdit.Tick+=(_,_)=>{pendingEdit.Stop();_=Refresh();};
        registerRefresh(()=>{pendingEdit.Stop();return Refresh();});
        var left=new DockPanel {Children={Docked(StoryWords("Actors & what happens",true),Dock.Top),tree}};
        var bottom=new StackPanel {Spacing=5,Margin=new Thickness(6),Children={speech,scrub,new ScrollViewer {Content=timeline,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled},stateLabel,status}};
        var selectedActor=new DockPanel {Margin=new Thickness(6),Children={Docked(editActor,Dock.Right),selection}};
        var scenePanel=new DockPanel {Children={Docked(toolbar,Dock.Top),Docked(add,Dock.Top),Docked(selectedActor,Dock.Top),Docked(bottom,Dock.Bottom),stage}};
        var panel=new Grid {Name="SceneDirector",ColumnDefinitions=new ColumnDefinitions("215,6,*")};
        panel.Children.Add(left);Grid.SetColumn(scenePanel,2);panel.Children.Add(scenePanel);
        panel.DetachedFromVisualTree+=(_,_)=>{version++;Stop();pendingEdit.Stop();};
        panel.AttachedToVisualTree+=(_,_)=>_=Refresh();
        return panel;
    }

    private static string StoryReadable(string text)
    {
        var words=(text??"").Replace("[Name]","{player}").Replace("[Waitkey]","\n\n").Replace("[... ]","…").Replace("[...]","…");
        words=System.Text.RegularExpressions.Regex.Replace(words,@"\[(1|2|3|Scroll)\]"," ");
        words=System.Text.RegularExpressions.Regex.Replace(words,@"\[(Window|Speed|Wait|Color|Position)\s+[^\]]*\]","");
        return words.Trim();
    }
}
