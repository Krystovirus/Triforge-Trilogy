using Avalonia;
using Triforge.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void StructureTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(125));
        if(Environment.GetCommandLineArgs().Contains("--references"))
        {
            foreach(int area in new[]{24,27,19,34,44,20,41,16,35,49,0,3,30,53,59,67,88,94,112,116,5,7,15,22,23,69,71,129})
            {
                var task=GameEngine.Run(()=>{
                    var grid=GameEngine.AreaMap(area);
                    var pic=new Picture(grid.GetLength(1)*16,grid.GetLength(0)*16);
                    var rows=new List<string>();
                    for(int y=0;y<grid.GetLength(0);y++)
                    {
                        var ids=new List<int>();
                        for(int x=0;x<grid.GetLength(1);x++)
                        {
                            ids.Add(grid[y,x]);
                            GameEngine.Blit(pic,Game.Graphics.TilePixels((AreaId)area,grid[y,x],false),x*16,y*16);
                        }
                        rows.Add(string.Join(" ",ids));
                    }
                    File.WriteAllLines(Path.Combine(folder,area+".txt"),rows);
                    return pic;
                });
                Pump(task);using var bmp=Controls.Bitmaps.From(task.Result);
                SavePng(bmp,Path.Combine(folder,area+".png"));
            }
            return;
        }
        w.DecorModel.Depth.Clear();
        Task action=null;MainWindow.ShapeWindow d=null;
        void Open(string style="Structures")
        {
            action=w.ShapePaint(style);Wait();d=w.Shapes;d._size.Value=1;Pump(d.Pending);
        }
        void Draw(int type,int floors,int roof,int x,int y,int a,int b,int shape=1,bool right=false)
        {
            d.HouseTool.SelectedIndex=type;d.Storeys.SelectedIndex=floors-1;d.RoofChoice.SelectedIndex=roof;
            d.Shape.SelectedIndex=shape;d.CanvasMap.TestPress(new(x,y),right);d.CanvasMap.TestDrag(new(a,b));
            d.CanvasMap.TestRelease(new(a,b));Pump(d.Pending);
            log($"DRAW {type} at {x},{y} output {d.Output.Count} extra {d.Extra.Count} buildings {Count()}");
        }
        int Count()=>d.Output.Values.Where(m=>m.Design!=null).Select(m=>m.Stamp).Distinct().Count();
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();
        }
        void Cancel(){d.Close();Pump(action);Wait();}
        void SnapAs(string name){Wait();Snap(d,Path.Combine(folder,name+".png"));}
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        var lower=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();var marks=w.DecorModel.ToJson();
        if(Environment.GetCommandLineArgs().Contains("--dark-build"))
        {
            Check(w.OpenNode.Kind==MapKind.Field,"Dark building test uses a disposable custom field");
            int field=w.OpenNode.Id;
            Pump(w.RemoteWorld("Set dark look",book=>book.Map(field).Look=88));Wait();
            w.SetAuthoringStyle(true);Wait();
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            void Build(){Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();}
            void Drag(int x,int y,int a,int b,bool erase=false)
            {var grid=w.MapGrid;grid.TestPress(new(x,y),erase);grid.TestDrag(new(a,b));grid.TestRelease(new(a,b));Pump(d.Pending);}
            Build();
            var manorCard=w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Tag is string name && name.StartsWith("Regional piece") && name.EndsWith("Outcast manor"));
            Check(manorCard!=null && manorCard.IsEffectivelyVisible,"Vanilla Dark World exposes compatible Outcast native manor stamp");
            int tileCount=w.TilesModel.Count;
            Click(manorCard);Wait();Drag(1,1,1,1);
            int[] exact=[1015,1016,1017,1017,1018,1019,1020,1646,1022,1022,1654,1024,1026,1027,2498,2499,1029,1030,1034,1035,1036,1037,1035,1038,1076,1077,251,252,1077,1475];
            Check(d.Output.Count==30 && exact.Select((id,i)=>d.Output[new(1+i%6,1+i/6)].Tile==id).All(ok=>ok),"Vanilla manor uses the exact native map16 footprint");
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();Check(w.TilesModel.Count==tileCount,"Vanilla dark construction imports no extra tiles");
            Pump(w.UndoStep(true));Wait();
            w.SetAuthoringStyle(false);Wait();Build();
            int Id(string label)=>d.Catalog.Single(k=>Equals(k.Value.Tag,label)).Key;
            int manor=Id("Outcast manor"),hedge=Id("Outcast hedge east-west"),grate=Id("Outcast decorative grate"),bridge=Id("Dark Mountain bridge"),palace=Id("Palace of Darkness entrance"),mire=Id("Mire shrine platform");
            Check(Equals(d.BuildRegionPicker.SelectedItem,"Dark World") && d.Catalog[manor].IsEffectivelyVisible && !d.Catalog[0].IsEffectivelyVisible,"Dark World defaults to relevant prefab gallery rather than Kakariko visuals");
            void Piece(int kind,int x,int y,int a,int b){Click(d.Catalog[kind]);Wait();Drag(x,y,a,b);}
            Piece(manor,2,2,11,2);
            var house=d.Output.Values.Where(m=>m.Piece?.Type==manor).Select(m=>m.Piece).ToArray();
            Check(house.Length==50 && house.Count(m=>m.Panel==27)==1 && house.Count(m=>m.Panel==28)==1,"Widened manor preserves one native entrance and central ornament");
            Click(d.PiecesTab);Wait();Check(d.Catalog[hedge].IsEffectivelyVisible && d.Catalog[bridge].IsEffectivelyVisible && !d.Catalog[26].IsEffectivelyVisible,"Dark World parts filter displays matching architectural spans");
            Piece(hedge,2,8,9,8);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==hedge)==16 && d.Output[new(2,8)].Piece.Panel==1 && d.Output[new(9,8)].Piece.Panel==3,"Hedge stretches and retains both native edge caps");
            Piece(grate,2,10,6,14);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==grate)==25 && d.Output[new(2,10)].Piece.Panel==1 && d.Output[new(6,14)].Piece.Panel==9,"Decorative grate stretches with intact corners");
            Piece(bridge,10,10,21,10);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==bridge)==36 && d.Output[new(10,11)].Piece.Panel==8 && d.Output[new(21,11)].Piece.Panel==14,"Dark Mountain bridge retains its full rails and deck across the stretched span");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"dark-build-tool-preview.png"));SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"dark-build-pieces.png"));
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();Check(w.Save(),"Save Dark World construction footprints");
            var copy=new MainWindow(new GameDataChoice("Dark construction test","",assets)){Width=1400,Height=860};copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(copy.DecorModel.ToJson()==w.DecorModel.ToJson() && Same(copy.OpenUpper,w.OpenUpper),"All Dark World piece metadata and visuals survive reopening");copy.Close();
            Build();Click(d.PrefabTab);Wait();Piece(palace,2,17,2,17);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==palace)==117 && d.Output[new(8,23)].Piece.Panel==85,"Place complete Palace of Darkness frontage with its actual central stair");
            d.UndoMask();Pump(d.Pending);Piece(mire,20,2,20,2);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==mire)==64,"Place complete Mire shrine with native courtyard and icon");
            Snap(w,Path.Combine(folder,"dark-mire-shrine.png"));
            d.Close();Wait();return;
        }
        if(Environment.GetCommandLineArgs().Contains("--native-prefabs"))
        {
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();
            Check(d.Catalog[0].IsEffectivelyVisible && d.Catalog[2].IsEffectivelyVisible &&
                !d.Catalog[13].IsEffectivelyVisible,"Native prefab library opens first");
            d.BuildSearch.Text="sanctuary";Wait();
            Check(d.Catalog[3].IsEffectivelyVisible&&!d.Catalog[0].IsEffectivelyVisible,"Search filters prefabs");
            d.BuildSearch.Text="";d.BuildRegionPicker.SelectedItem="Castle";Wait();
            Check(d.Catalog[2].IsEffectivelyVisible&&!d.Catalog[0].IsEffectivelyVisible,"Region filter also applies to prefabs");
            d.BuildRegionPicker.SelectedItem="All regions";Wait();
            var grid=w.MapGrid;
            void Drag(int x,int y,int a,int b)
            {
                grid.TestPress(new(x,y),false);grid.TestDrag(new(a,b));grid.TestRelease(new(a,b));Pump(d.Pending);
            }
            void Place(int k,int x,int y,int a,int b){Click(d.Catalog[k]);Wait();Drag(x,y,a,b);}
            void Clear(){Click(d.DiscardDraft);Pump(d.Pending);}
            void Match(int kind,int bank,int sx,int sy,int x,int y,int depth,int width,int roof)
            {
                Click(d.Catalog[kind]);d.RoofChoice.SelectedIndex=roof;Wait();Drag(x,y,x,y);
                var src=GameEngine.Run(()=>{
                    var area=GameEngine.AreaMap(bank);
                    return (Game.Graphics.TilePixels((AreaId)bank,52,false)[0],
                        Enumerable.Range(0,width*(depth+1)).Select(i=>Game.Graphics.TilePixels((AreaId)bank,area[sy+i/width,sx+i%width],false)).ToArray());
                });
                Pump(src);var (grass,original)=src.Result;
                int left=x-width/2,top=y-depth,diff=0;
                for(int i=0;i<width*depth;i++)
                {
                    var m=d.Output[new(left+i%width,top+i/width)];
                    var tile=d.TerrainPictures[m.Crown].Select(c=>c==0?grass:c).ToArray();
                    diff+=tile.Where((c,j)=>c!=original[i][j]).Count();
                }
                Check(diff==0,$"Native prefab {kind}, roof {roof} matches original body pixels ({diff} differences)");
                Clear();
            }
            Match(0,24,10,19,6,8,5,6,1);
            Match(0,24,37,37,6,8,5,6,2);
            Match(1,24,49,36,6,8,5,6,2);
            Match(8,34,11,4,6,8,5,6,3);
            Place(0,2,2,11,8);
            Check(d.Output.Values.Count(m=>m.Design?.Kind==0)==10*7+2,"Drag makes a ten-wide seven-deep native house");
            Place(1,18,2,26,8);
            Check(Count()==2,"Two independently sized native buildings");
            Click(d.EditBuildTab);Wait();Click(d.ResizePrefabButton);Wait();Drag(3,2,14,9);
            var a=d.Output.Where(m=>m.Value.Design?.Kind==0).ToArray();
            Check(a.Length==12*8+2 && a.Count(p=>p.Key.Y==p.Value.Foot)==2,"Resize changes width/depth, preserving a two-tile door");
            Check(a.Where(p=>p.Key.Y==p.Value.Foot).Select(p=>p.Key.X).Order().SequenceEqual(new[]{6,7}),"Resize preserves doorstep coordinates");
            d.UndoMask();Pump(d.Pending);Check(d.Output.Values.Count(m=>m.Design?.Kind==0)==72,"Undo resize restores footprint");
            Click(d.PrefabTab);Wait();w.FitMap();Wait();Snap(w,Path.Combine(folder,"prefab-house.png"));
            Clear();
            Place(2,2,2,27,10);Check(Count()==1 && d.Output.Values.Count(m=>m.Design?.Kind==2)==26*9+2,"Native castle stretches to large footprint");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"prefab-castle.png"));Clear();
            Place(3,3,2,22,9);Check(Count()==1 && d.Output.Values.Count(m=>m.Design?.Kind==3)==20*8+2,"Native sanctuary stretches");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"prefab-temple.png"));

            Clear();
            int cottage=d.Catalog.Single(k=>(string)k.Value.Tag=="Lakeside cottage").Key;
            Place(cottage,2,2,13,9);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==cottage)==12*8,"Lakeside regional prefab resizes both axes");
            Clear();Place(3,3,2,22,9);
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();Check(w.Save(),"Save native prefab");
            var copy=new MainWindow(new GameDataChoice("Prefab test","",assets)){Width=1400,Height=860};
            copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(Same(copy.OpenUpper,w.OpenUpper)&&copy.DecorModel.ToJson()==w.DecorModel.ToJson(),"Reopen native prefab and editable metadata");
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--smart-regions"))
        {
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();Click(d.PiecesTab);Wait();
            d.BuildRegionPicker.SelectedItem="All regions";Wait();
            int Kind(string name)=>d.Catalog.Single(k=>(string)k.Value.Tag==name).Key;
            var grid=w.MapGrid;
            void Piece(string name,int x,int y,int a,int b,bool erase=false)
            {
                d.BuildRegionPicker.SelectedItem="All regions";Click(d.Catalog[Kind(name)]);Wait();
                grid.TestPress(new(x,y),erase);grid.TestDrag(new(a,b));grid.TestRelease(new(a,b));Pump(d.Pending);
            }
            int CountKind(string name)=>d.Output.Values.Count(m=>m.Piece?.Type==Kind(name));
            void Clear(){Click(d.DiscardDraft);Pump(d.Pending);}
            foreach(var (id,b) in d.Catalog.Where(k=>k.Key>=83).ToArray())
            {
                Piece((string)b.Tag,1,1,1,1);
                Check(d.Output.Values.Any(m=>m.Piece?.Type==id),"Native smart piece previews: "+b.Tag);
                Clear();
            }
            Piece("Smart Eastern Palace frontage",2,2,24,9);
            Check(CountKind("Smart Eastern Palace frontage")==23*8,"Eastern Palace frontage stretches to 23 tiles");
            Piece("Smart temple steps",12,10,12,17);
            Check(CountKind("Smart temple steps")==3*8,"Temple steps extend vertically without repeating the caps");
            Piece("Smart temple terrace",2,10,10,10);
            Check(CountKind("Smart temple terrace")==9*2,"Terrace extends horizontally");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"smart-eastern.png"));Clear();
            Piece("Sky void",1,1,28,28);
            Check(CountKind("Sky void")==28*28-1 || CountKind("Sky void")==28*28,"Void brush covers the map except protected start");
            Piece("Cloud bank",3,3,10,10);
            Check(CountKind("Cloud bank")==64,"Cloud bank replaces an area of void");
            Piece("Smart mountain bridge",3,11,26,11);
            Check(CountKind("Smart mountain bridge")==24*3,"Bridge spans the drawn void length");
            Check(d._extraTypes.GetValueOrDefault(d.Output[new(9,12)].Tile-BookMap.OwnBase)==0 && d._extraTypes.GetValueOrDefault(d.Output[new(9,11)].Tile-BookMap.OwnBase)==1,"Bridge deck is walkable and rails are solid");
            Piece("Smart mountain ladder",2,19,2,27);
            Check(CountKind("Smart mountain ladder")==2*9,"Mountain ladder length follows drag");
            Check(d._extraTypes.GetValueOrDefault(d.Output[new(2,21)].Tile-BookMap.OwnBase)==0x1d,"Ladder keeps stair collision");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"smart-mountain.png"));Clear();
            Piece("Smart Tower of Hera frontage",2,2,24,9);
            Check(CountKind("Smart Tower of Hera frontage")==23*8,"Hera frontage keeps the central stairs while widening");
            Piece("Smart cliff face (east-west)",1,18,18,23);
            Check(CountKind("Smart cliff face (east-west)")==18*6,"Cliff face stretches on both axes");
            Piece("Smart Turtle Rock stone portal",20,20,20,20);
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"smart-hera.png"));Clear();
            Piece("Zora deep water",2,2,27,27);
            Piece("Smart Zora waterfall",5,5,22,10);
            Check(CountKind("Smart Zora waterfall")==18*6,"Zora waterfall resizes on both axes");
            Piece("Zora river shallows",9,17,20,22);
            Check(CountKind("Zora river shallows")==12*6,"Shallow water is painted independently");
            var waterfall=d.Output[new(6,6)];var shallow=d.Output[new(10,18)];
            Check(d._extraTypes.GetValueOrDefault(waterfall.Tile-BookMap.OwnBase)==8 && d._extraTypes.GetValueOrDefault(shallow.Tile-BookMap.OwnBase)==9,"Deep and shallow water keep distinct collision");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"smart-zora.png"));
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();Check(w.Save(),"Save native smart terrain");
            var copy=new MainWindow(new GameDataChoice("Smart regions","",assets)){Width=1400,Height=860};
            copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(Same(copy.OpenTiles,w.OpenTiles)&&Same(copy.OpenUpper,w.OpenUpper)&&copy.DecorModel.ToJson()==w.DecorModel.ToJson(),"Smart region panels and ground restore after reopen");
            int fallsKind=Kind("Smart Zora waterfall");w=copy;Open();Draw(fallsKind,1,0,5,5,8,8,1,true);
            Check(d.Output[new(5,5)].Piece==null,"Erase a selected stretch section after reopen");Cancel();
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--wall-kit"))
        {
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();Click(d.PiecesTab);Wait();
            d.BuildRegionPicker.SelectedItem="Castle";Wait();
            Check(new[]{28,65,70,71,72,73,74,75,76,77,78,79,80,81,82}.All(k=>d.Catalog[k].IsEffectivelyVisible),"Four directional faces, thick walls, corners and smart wall appear in Castle");
            var grid=w.MapGrid;
            void Piece(int kind,int x,int y,int a,int b,bool erase=false,int shape=0)
            {
                Click(d.Catalog[kind]);d.Shape.SelectedIndex=shape;Wait();
                grid.TestPress(new(x,y),erase);grid.TestDrag(new(a,b));grid.TestRelease(new(a,b));Pump(d.Pending);
            }
            // Assemble the actual wide native runs with their matching
            // southwestern and southeastern outer corners.
            Piece(72,2,9,2,17);Piece(72,17,9,17,17);
            Piece(74,1,18,1,18);Piece(75,17,18,17,18);
            Piece(73,7,18,10,18);Piece(73,14,18,16,18);
            Piece(26,11,18,13,27,false,1);
            Check(d.Output.Values.Any(m=>m.Piece?.Type==72) && d.Output.Values.Any(m=>m.Piece?.Type==73) &&
                d.Output.Values.Any(m=>m.Piece?.Type==74) && d.Output.Values.Any(m=>m.Piece?.Type==75),"Assemble matching thick north-south and east-west native wall sections with outer corners");
            w.FitMap();Wait();Snap(w,Path.Combine(folder,"native-directional-wall.png"));SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"native-layout-map.png"));
            Click(d.DiscardDraft);Pump(d.Pending);
            Piece(82,2,2,26,24,false,1);
            int expected=25*23-15*9;
            Check(d.Output.Count(k=>k.Value.Piece?.Type==82)==expected && !d.Output.ContainsKey(new(15,15)),"Rectangle creates a full-width hollow castle wall");
            var horizontal=d.Output[new(13,2)].Crown;var vertical=d.Output[new(2,13)].Crown;
            Check(horizontal!=vertical && d.Output[new(2,24)].Crown!=horizontal,"Wide smart wall has real horizontal, vertical and corner artwork");
            Check(d.Output.Values.All(m=>m.Piece?.Type!=82 || m.Tile!=m.Piece.Ground),"Wall blocks movement but leaves the courtyard clear");
            Piece(82,12,18,15,24,true,1);
            Check(!d.Output.ContainsKey(new(12,24))&&!d.Output.ContainsKey(new(15,18)),"Carve an open gate through the full wall thickness");
            d.UndoMask();Pump(d.Pending);
            Check(d.Output.ContainsKey(new(12,24)) && d.Output[new(12,24)].Piece?.Type==82,"Undo restores the complete wall");
            Piece(82,12,18,15,24,true,1);
            Piece(26,12,18,15,28,false,1);
            Check(d.Output[new(13,23)].Piece?.Type==26 && d.Output[new(13,23)].Tile==d.Output[new(13,23)].Piece.Ground,"Pave the open gateway, keeping it walkable");
            w.FitMap();Wait();
            Snap(w,Path.Combine(folder,"smart-wall.png"));
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();Check(w.Save(),"Save castle wall network");
            var copy=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(Same(copy.OpenUpper,w.OpenUpper) && copy.DecorModel.ToJson()==w.DecorModel.ToJson(),"Wall orientation and metadata survive reopen");
            w=copy;Open();Draw(82,1,0,2,2,4,4,1,true);
            Check(d.Output[new(2,2)].Piece==null && d.Output.Keys.Any(p=>p.X>4||p.Y>4),"Saved corner removal redraws the wide neighboring wall");Cancel();
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--regions"))
        {
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();
            Click(d.PiecesTab);Wait();
            Check(d.BuildRegionPicker.IsEffectivelyVisible && d.Catalog[13].IsEffectivelyVisible && !d.Catalog[26].IsEffectivelyVisible,
                "Regional category restricts visible icons");
            var grid=w.MapGrid;
            void Piece(int kind,int x,int y,int a,int b,bool erase=false)
            {
                d.BuildRegionPicker.SelectedItem="All regions";Click(d.Catalog[kind]);Wait();
                grid.TestPress(new(x,y),erase);grid.TestDrag(new(a,b));grid.TestRelease(new(a,b));Pump(d.Pending);
            }
            foreach(int kind in d.Catalog.Keys.Where(k=>k>=26).ToArray())
            {
                Piece(kind,1,1,1,1);
                Check(d.Output.Values.Any(m=>m.Piece?.Type==kind) && d.HomeLots.Count==0,
                    $"Regional piece {kind} previews its native art");
                d.UndoMask();Pump(d.Pending);
            }
            d.BuildRegionPicker.SelectedItem="Castle";Wait();
            Check(d.Catalog[26].IsEffectivelyVisible && !d.Catalog[45].IsEffectivelyVisible,"Castle category contains castle art, hides mountain art");
            Piece(26,3,3,12,5);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==26)==30 &&
                d.Output.Where(k=>k.Value.Piece?.Type==26).All(k=>k.Value.Tile==lower[k.Key.Y,k.Key.X]),"Castle paving stretches and keeps walkable ground");
            Piece(27,3,7,12,7);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==27)==40 && d.Output[new(5,8)].Tile!=lower[8,5],"Castle wall repeats matching four-panel sections and blocks movement");
            Piece(29,17,2,17,2);Piece(31,22,3,22,3);Piece(45,17,11,17,11);Piece(45,20,11,20,11);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==45)==8,"Two complete mountain boulders");
            Piece(45,18,12,18,12,true);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==45)==4 && !d.Output.ContainsKey(new(17,11)),"Erase any panel removes complete boulder");
            d.UndoMask();Pump(d.Pending);
            Check(d.Output.Values.Count(m=>m.Piece?.Type==45)==8,"Undo restores boulder footprint");
            d.BuildRegionPicker.SelectedItem="Castle";Wait();Snap(w,Path.Combine(folder,"regional-castle.png"));
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();
            Check(w.OpenUpper[8,5]>=0 && w.Save(),"Apply and save regional construction");
            var copy=new MainWindow(new GameDataChoice("Regional test","",assets)){Width=1400,Height=860};
            copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(copy.DecorModel.ToJson()==w.DecorModel.ToJson() && Same(copy.OpenUpper,w.OpenUpper),"Reopen regional artwork and footprint metadata");
            w=copy;Open();Draw(45,1,0,18,12,18,12,1,true);
            Check(d.Output[new(17,11)].Piece==null && d.Output[new(18,12)].Piece==null,"Saved regional scenery remains removable as a complete object");
            Cancel();
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--kit"))
        {
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();
            Click(d.PiecesTab);Wait();
            Check(d.BuildWorkspace && d.Catalog[13].IsEffectivelyVisible && w.MapGrid.Ghost!=null,"Open Build pieces and show cursor art");
            var grid=w.MapGrid;
            void Piece(int type,int x,int y,int a,int b,bool erase=false)
            {
                Click(d.Catalog[type]);Wait();
                grid.TestPress(new(x,y),erase);grid.TestDrag(new(a,b));Pump(d.Pending);
                if(type==16 && a==12)
                {
                    log(d._count.Text);
                    Check(d.Output.Values.Count(m=>m.Piece?.Type==16)==32 && !d.ApplyButton.IsEnabled,"Roof rendered during drag");
                    Snap(w,Path.Combine(folder,"roof.png"));
                }
                grid.TestRelease(new(a,b));Pump(d.Pending);
                log(type+" "+d._count.Text);
            }
            Piece(13,15,15,15,15);
            Check(d.Output.Count==0 && !d.ApplyButton.IsEnabled,"Protect the player start from modular pieces");
            d.UndoMask();Pump(d.Pending);
            Piece(15,1,6,3,8);Piece(17,13,3,17,5);
            Check(d.Output.Values.Any(m=>m.Piece?.Type==15) && d.Output.Values.Any(m=>m.Piece?.Type==17),"Place red and thatched roof sections");
            d.UndoMask();Pump(d.Pending);d.UndoMask();Pump(d.Pending);
            void MatchVillage(int type,int ox,int oy)
            {
                Piece(type,5,5,10,8);
                Piece(13,5,9,10,9);Piece(14,6,9,6,9);Piece(14,9,9,9,9);
                Piece(18,7,9,7,9);Piece(25,7,10,7,10);
                var source=GameEngine.Run(()=>{
                    var area=GameEngine.AreaMap(24);
                    return (Game.Graphics.TilePixels((AreaId)24,52,false)[0],
                        Enumerable.Range(0,36).Select(i=>Game.Graphics.TilePixels((AreaId)24,area[oy+i/6,ox+i%6],false)).ToArray());
                });
                Pump(source);
                var (grass,original)=source.Result;
                var comparison=new Picture(200,96);
                int diff=0;
                for(int i=0;i<36;i++)
                {
                    int x=i%6,y=i/6;
                    if(y==5 && x is not (2 or 3))continue;
                    var m=d.Output[new(x+5,y+5)];
                    var tile=d.TerrainPictures[m.Crown].Select(c=>c==0?grass:c).ToArray();
                    GameEngine.Blit(comparison,original[i],x*16,y*16);
                    GameEngine.Blit(comparison,tile,104+x*16,y*16);
                    diff+=tile.Where((c,j)=>c!=original[i][j]).Count();
                }
                using var pair=Controls.Bitmaps.From(comparison);
                SavePng(pair,Path.Combine(folder,"village-"+type+".png"));
                Check(diff==0,$"Village {type} roof, walls, windows, door and steps match source pixels ({diff} differences)");
                Piece(18,7,9,7,9,true);
                Check(!d.Output.ContainsKey(new(8,9)),"Remove both panels of the door together");
                for(int i=0;i<7;i++){d.UndoMask();Pump(d.Pending);}
            }
            MatchVillage(15,10,19);MatchVillage(16,37,37);
            Piece(16,5,5,12,8);
            Piece(13,5,9,12,9);Piece(14,6,9,6,9);Piece(14,11,9,11,9);Piece(18,8,9,8,9);
            Piece(21,8,11,9,14);Piece(25,8,10,8,10);Piece(20,4,13,13,13);Piece(22,8,13,8,13);
            Piece(19,14,6,14,13);Piece(23,14,13,14,13);Piece(24,15,13,15,13);
            Check(d.Output[new(6,9)].Piece.Type==14 && d.Output[new(9,9)].Piece.Type==18 && d.HomeLots.Count==0,"Combine window and door without creating interiors");
            Check(d.Output[new(9,13)].Tile==lower[13,9] && d.Output[new(4,13)].Tile!=lower[13,4],"Arch walkable, fence solid");
            Piece(13,6,9,6,9,true);
            Check(!d.Output.ContainsKey(new(6,9)),"Right-click lifts one piece");
            d.UndoMask();Pump(d.Pending);
            Check(d.Output[new(6,9)].Piece.Type==14,"Undo erased window");
            Snap(w,Path.Combine(folder,"kit.png"));
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();
            Check(w.OpenUpper[9,6]>=0 && w.Save(),"Apply and save custom structure");
            var copy=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(copy.DecorModel.ToJson()==w.DecorModel.ToJson() && Same(copy.OpenUpper,w.OpenUpper),"Reopen kit with matching metadata and art");
            w=copy;
            foreach(string style in new[]{"Reset ground","Erase vegetation"})
            {
                Open(style);
                d.Shape.SelectedIndex=1;
                d.CanvasMap.TestPress(new(1,3),false);d.CanvasMap.TestDrag(new(17,14));
                d.CanvasMap.TestRelease(new(17,14));Pump(d.Pending);
                Check(d.Style==style && !d.Output.ContainsKey(new(6,9)) && !d.Canopy.ContainsKey(new(6,9)),
                    style+" protects saved modular window");
                Cancel();
            }
            Open();Draw(13,1,0,8,6,8,6,1,true);
            Check(d.Output[new(8,6)].Piece==null && d.Output.Values.Any(m=>m.Piece?.Type==16),"Rebuild neighboring eaves after removing one saved tile");
            Cancel();Open();Draw(13,1,0,1,3,17,14,1,true);Commit();
            Check(Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Removing pieces restores both original layers");
            Pump(w.UndoStep(true));Wait();Check(w.OpenUpper[9,6]>=0,"Undo removal restores saved structure");
            return;
        }
        Open();Check(d.Style=="Structures" && d.Shape.SelectedIndex==1,"Structures opens in rectangle mode");
        Draw(2,1,0,7,10,7,10);Draw(3,1,0,21,10,21,10);Draw(1,1,1,5,21,5,21);
        d.EntryChoice.SelectedIndex=2;Draw(0,2,2,14,19,25,23);
        SnapAs("small");
        Check(Count()==4 && d.Output[new(22,24)].Design.Door==2,"Click presets and offset door on a resized house");
        var existing=d.Output[new(22,24)];
        Draw(12,1,1,22,22,22,22);
        var restyled=d.Output[new(22,24)];
        Check(restyled.Stamp==existing.Stamp && restyled.Design==existing.Design with{Roof=1} && existing.Design.Roof==2,"Roof edit preserves building, door and floors");
        Cancel();Open();Draw(2,3,0,8,2,8,2);Check(!d.ApplyButton.IsEnabled,"Reject roof beyond the map");
        Draw(1,1,0,14,17,14,17);Check(!d.ApplyButton.IsEnabled,"Protect the player start");Cancel();
        Open();Draw(0,1,1,1,1,12,10,2);Draw(3,2,0,17,6,26,12);
        Check(Count()==2,"Fit an ellipse and a neighbouring temple in the same sketch");
        Draw(5,2,0,4,5,4,5);Check(Count()==2,"Keep the rest of the sketch while adjusting a height");Cancel();
        Open();d.FinishChoice.SelectedIndex=9;
        Draw(4,2,0,0,0,29,29);SnapAs("village");
        Check(Count()>=5 && d.Output.Values.Any(m=>m.Design?.Kind==1),"Village fits houses and shops around protected cells");
        Check(d.Output.GroupBy(t=>t.Value.Stamp).All(g=>g.Count(p=>p.Key.Y==p.Value.Foot)==2),"All village doorsteps are two tiles wide");
        Check(d.Output.Values.Select(m=>m.Design.Finish).Distinct().Count()>=3,"Local mix varies the village finish");
        Cancel();
        Open();Draw(8,1,0,1,5,6,9);d.FinishChoice.SelectedIndex=4;Draw(1,2,2,9,5,16,9);
        d.FinishChoice.SelectedIndex=7;Draw(3,3,0,19,5,28,10);
        d.FinishChoice.SelectedIndex=8;Draw(2,3,0,1,17,14,24);d.FinishChoice.SelectedIndex=1;Draw(0,2,3,17,17,27,24);
        SnapAs("styles");
        Check(Count()==5 && d.Output[new(3,10)].Design.Finish==2,"Direct woodland hut and four different finishes in one sketch");
        Cancel();
        Open();Draw(0,1,1,4,10,4,10);Draw(1,1,2,13,10,13,10);Draw(3,1,0,23,10,23,10);Draw(2,1,0,7,25,7,25);
        for(int floors=1;floors<=3;floors++)
        {
            Draw(5,floors,0,0,0,29,29);d.FinishChoice.SelectedIndex=0;Draw(7,1,0,0,0,29,29);
            var steps=d.Output.Where(t=>t.Key.Y==t.Value.Foot).ToDictionary(t=>t.Key,t=>d.TerrainPictures[t.Value.Crown]);
            var baseTiles=d.Output.ToDictionary(t=>t.Key,t=>t.Value.Tile!=t.Value.Under);
            Check(Count()==4 && steps.Count==8 && d.Output.Values.All(m=>m.Design.Floors==floors),"Four foundations at height "+floors);
            for(int style=1;style<=8;style++)
            {
                d.FinishChoice.SelectedIndex=style;Draw(7,1,0,0,0,29,29);
                Check(Count()==4 && d.Output.Count==baseTiles.Count && d.Output.All(t=>t.Value.Design.Finish==style &&
                    baseTiles[t.Key]==(t.Value.Tile!=t.Value.Under)) && steps.All(t=>t.Value.SequenceEqual(d.TerrainPictures[d.Output[t.Key].Crown])),
                    $"Style {style} keeps all four entrances and collisions at height {floors}");
                if(floors==2)SnapAs("finish"+style);
            }
        }
        Cancel();
        Open();Draw(0,1,1,1,5,6,9);Draw(1,2,2,9,5,16,9);Draw(3,3,0,19,5,28,10);
        Draw(2,3,0,1,17,14,24);Draw(0,2,3,17,17,27,24);SnapAs("town");
        Check(Count()==5,"Five independent buildings across three heights");
        d.UndoMask();Pump(d.Pending);Check(Count()==4,"Undo only the most recent uncommitted plot");
        Draw(0,2,3,17,17,27,24);
        d.FinishChoice.SelectedIndex=8;Draw(7,1,0,7,20,7,20);
        d.FinishChoice.SelectedIndex=2;Draw(7,1,0,23,20,23,20);
        d.FinishChoice.SelectedIndex=7;Draw(7,1,0,21,8,21,8);
        SnapAs("saved");
        var planned=d.Output.ToDictionary(p=>p.Key,p=>p.Value);
        Check(planned.All(t=>t.Value.Crown==d.Canopy[t.Key] && t.Value.Under==lower[t.Key.Y,t.Key.X]),"Each panel owns its upper tile and remembers its ground");
        Check(planned.All(t=>(t.Value.Tile!=t.Value.Under)==(t.Key.Y>t.Value.Foot-t.Value.Design.Depth && t.Key.Y<t.Value.Foot)),
            "Solid foundations with clear doorsteps and walk-behind upper storeys");
        Check(planned.Values.Where(m=>m.Tile!=m.Under).All(m=>d._extraTypes.GetValueOrDefault(m.Tile-BookMap.OwnBase)==1),
            "All blocking foundation panels use solid tile behaviour");
        Commit();
        var high=(int[,])w.OpenUpper.Clone();var low=(int[,])w.OpenTiles.Clone();var saved=w.DecorModel.ToJson();
        Check(planned.All(t=>high[t.Key.Y,t.Key.X]==t.Value.Crown && low[t.Key.Y,t.Key.X]==t.Value.Tile),"Applied art and collision match preview");
        Pump(w.UndoStep(true));Wait();Check(w.DecorModel.ToJson()==marks && Same(upper,w.OpenUpper) && Same(lower,w.OpenTiles),"Undo a whole town in one step");
        Pump(w.UndoStep(false));Wait();Check(w.DecorModel.ToJson()==saved && Same(high,w.OpenUpper) && Same(low,w.OpenTiles),"Redo restores the town");
        Open();Draw(0,1,0,3,10,3,10);Check(!d.ApplyButton.IsEnabled,"Reject overlap");Cancel();
        foreach(var layer in new[]{EditLayer.Upper,EditLayer.Lower})
        {
            w.SetLayer(layer);w.SetTool(PaintTool.Pencil);w.TestSetBrush(new[,]{{52}});
            w.MapGrid.TestPress(new(4,8),false);w.MapGrid.TestRelease(new(4,8));Wait();
            Check(Same(low,w.OpenTiles) && Same(high,w.OpenUpper) && saved==w.DecorModel.ToJson(),"Protect the whole house from pencil edits on "+layer);
        }
        foreach(string brush in new[]{"Wilderness","Polish field"})
        {
            Open(brush);Check(!planned.Keys.Any(p=>d.Output.ContainsKey(p) || d.Canopy.ContainsKey(p)),brush+" preserves each building");Cancel();
        }
        Check(w.Save(),"Save structures");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(saved==reload.DecorModel.ToJson() && Same(high,reload.OpenUpper) && Same(low,reload.OpenTiles),"All buildings survive reopening");
        w=reload;Open();d.FinishChoice.SelectedIndex=6;Draw(7,1,0,3,7,3,7);Commit();
        Check(!Same(high,w.OpenUpper) && Same(low,w.OpenTiles),"Restyle a saved building in place");
        Open();Draw(5,3,0,3,7,3,7);SnapAs("raised");
        Check(Count()==1 && d.Output[new(3,10)].Design.Floors==3 && d.Output[new(3,10)].Stamp==planned[new(3,10)].Stamp &&
            d.Output.Keys.Min(p=>p.Y)==1,"Raise a saved cottage in place without moving the threshold");
        Check(d.Output[new(3,10)].Design.Finish==6,"Height preserves chosen finish");
        Commit();Check(Same(low,w.OpenTiles),"Height leaves ground collision unchanged");
        Open();Draw(0,1,0,3,7,3,7,1,true);
        Check(d.Output.Count==6*9+2 && d.Output.Values.All(m=>m.Design==null),"Right-click removes only the touched building");
        Draw(6,1,0,0,0,29,29);Commit();
        Check(Same(upper,w.OpenUpper) && Same(lower,w.OpenTiles) && marks==w.DecorModel.ToJson(),"Remove buildings to recover original ground, upper art and metadata");
        Open();var tree=d._trees.First(t=>t[0,0]==174);Cancel();
        void Stamp(EditLayer layer,int[,] brush,int x,int y)
        {
            w.SetLayer(layer);w.SetTool(PaintTool.Pencil);w.TestSetBrush(brush);
            w.MapGrid.TestPress(new(x,y),false);w.MapGrid.TestRelease(new(x,y));Wait();w.SetLayer(EditLayer.Lower);
        }
        Stamp(EditLayer.Lower,tree,2,3);Stamp(EditLayer.Upper,tree,10,5);
        Stamp(EditLayer.Lower,tree,19,4);Stamp(EditLayer.Lower,new[,]{{54}},7,10);Stamp(EditLayer.Lower,new[,]{{527}},8,9);
        Stamp(EditLayer.Upper,new[,]{{198}},8,7);
        Open();Draw(0,1,1,5,5,10,8);
        Check(!d.ApplyButton.IsEnabled && d.Output.Count==0 && d.Canopy.Count==0,"Hand-authored overlay rejects the whole lot without partial clearing");
        Cancel();Pump(w.UndoStep(true));Wait();
        var native=w.DecorModel.ToJson();var nativeFloor=(int[,])w.OpenTiles.Clone();var nativeTop=(int[,])w.OpenUpper.Clone();
        Open();Check(d.ClearSite.IsChecked!=true && d.MakeHomes.IsChecked!=true,"Clearing and interiors default off");
        d.ClearSite.IsChecked=false;Draw(0,1,1,5,5,10,8);SnapAs("site-before");
        Check(!d.ApplyButton.IsEnabled && d.Output.Count==0 && d.Canopy.Count==0,"Protect scenery when clearing is off");
        d.ClearSite.IsChecked=true;Pump(d.Pending);SnapAs("site-after");
        Check(Count()==1 && d.Output[new(2,3)].Tile==52 && d.Canopy[new(13,5)]<0,"Clear entire lower and upper trees intersected by a single column");
        Check(d.Output[new(7,10)].Tile==52 && d.Output[new(8,9)].Tile==52 && !d.Output.ContainsKey(new(19,4)),"Open front step and approach, leave other tree alone");
        Draw(6,1,0,6,6,6,6);
        Check(d.Output.Count==0 && d.Canopy.Count==0,"Removing an uncommitted lot cancels all clearing");
        d.UndoMask();Pump(d.Pending);Commit();
        Check(w.OpenTiles[3,2]==52 && w.OpenUpper[5,13]<0 && w.OpenTiles[4,19]==174,"Commit only touched scenery");
        Pump(w.UndoStep(true));Wait();
        Check(native==w.DecorModel.ToJson() && Same(nativeFloor,w.OpenTiles) && Same(nativeTop,w.OpenUpper),"One undo restores trees, plants, stone, depth and both layers");
        Pump(w.UndoStep(false));Wait();Check(w.OpenUpper[5,13]<0 && w.OpenTiles[3,2]==52,"Redo clears both layers again");
        for(int i=0;i<6;i++)Pump(w.UndoStep(true));Wait();
        Check(Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Return to empty test lot");
        Open("Biome brush");d.Species.SelectedIndex=3;Draw(0,1,0,0,0,29,29);
        var grove=d.Output.Where(k=>k.Value.Terrain=="wild:tree").GroupBy(k=>k.Value.Stamp)
            .Select(g=>g.Select(t=>t.Key).ToArray()).ToList();
        Check(grove.Count>2,"Seed generated woodland");Commit();
        Open("Biome brush");d.Species.SelectedIndex=9;Draw(0,1,0,0,0,29,29);Commit();
        var wild=w.DecorModel.ToJson();var forest=(int[,])w.OpenTiles.Clone();var leaves=(int[,])w.OpenUpper.Clone();
        Open();d.ClearSite.IsChecked=true;Pump(d.Pending);SnapAs("woodland");Draw(4,2,0,0,0,29,29);SnapAs("settlement");
        Check(Count()>=5 && grove.Any(g=>g.Any(p=>d.Output.GetValueOrDefault(p)?.Design!=null)),"Village block fits generated woodland and boulders");
        Check(grove.All(g=>!g.Any(d.Output.ContainsKey) || g.All(d.Output.ContainsKey)),"No half-trees after clearing multiple lots");
        var footprint=d.Output.Where(k=>k.Value.Design!=null).ToDictionary(k=>k.Key,k=>k.Value);
        Commit();Check(w.Save(),"Save the cleared settlement");
        var restored=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        restored.Show();Pump(restored.Ready);Pump(restored.Open(restored.OpenNode));Wait();
        Check(footprint.All(t=>restored.OpenTiles[t.Key.Y,t.Key.X]==t.Value.Tile && restored.OpenUpper[t.Key.Y,t.Key.X]==t.Value.Crown) &&
              restored.DecorModel.ToJson()==w.DecorModel.ToJson(),"Cleared sites, doorsteps and depth survive reopening");
        restored.Close();
        Pump(w.UndoStep(true));Wait();
        Check(wild==w.DecorModel.ToJson() && Same(forest,w.OpenTiles) && Same(leaves,w.OpenUpper),"Undo the settlement and restore generated plants and biome");
        Pump(w.UndoStep(true));Pump(w.UndoStep(true));Wait();
        Open("Blend biomes");d.BuildRegionPicker.SelectedIndex=6;Draw(0,1,0,0,0,29,29);Commit();
        Open("Hills & ramps");d.HillTool.SelectedIndex=1;Draw(0,1,0,1,1,28,22);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;Draw(0,1,0,9,20,11,25);Commit();
        var relief=w.DecorModel.ToJson();var hill=(int[,])w.OpenTiles.Clone();var top=(int[,])w.OpenUpper.Clone();
        Open("Dirt path");Draw(0,1,0,9,16,10,19);Draw(0,1,0,9,15,22,16);Draw(0,1,0,21,14,22,15);Commit();
        relief=w.DecorModel.ToJson();hill=(int[,])w.OpenTiles.Clone();top=(int[,])w.OpenUpper.Clone();
        Open();d.FinishChoice.SelectedIndex=8;Draw(2,2,0,4,6,15,13);
        d.FinishChoice.SelectedIndex=6;Draw(3,1,0,18,7,25,12);SnapAs("summit");
        Check(Count()==2 && d.Output.Values.All(m=>m.Rise==2 && m.Surface==0),"Castle and shrine rest on a level second terrace");
        Draw(1,1,1,10,22,10,22);Check(Count()==2,"Leave the hillside ramp and cliff clear");Commit();
        Open();Draw(6,1,0,0,0,29,29);Commit();
        Check(Same(hill,w.OpenTiles) && Same(top,w.OpenUpper) && relief==w.DecorModel.ToJson(),"Recover blended hilltop and ramp after demolition");
        reload.Close();
    }
}
