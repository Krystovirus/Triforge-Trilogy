using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void OceanTest(MainWindow w,string folder,Action<string> log)
    {
        int passed=0;
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("Ocean: "+name);log($"PASS Ocean {++passed}: {name}");}
        void Settle()=>Pump(Task.Delay(300));
        var n=Find(w.Maps,MapKind.Field,1);Pump(w.Open(n));w.SetLayer(EditLayer.Lower);if(!w.TerrainTools)w.ToggleTerrainTools();Settle();
        var old=w.TestWorldJson();var task=w.OpenContinent();Settle();var dialog=w.WorldDialog;
        Check(dialog!=null&&dialog.Extent.Items.Cast<string>().Any(t=>t.Contains("128 x 128")),"world window exposes 128 x 128 region size");
        dialog.LiveTerrain.IsChecked=false;dialog.Across.SelectedIndex=0;dialog.Down.SelectedIndex=0;dialog.Seed.Value=12345;
        dialog.Extent.SelectedIndex=3;Settle();
        Check(dialog.Plan.Width==256&&dialog.Plan.Height==256&&dialog.Plan.Wide(0)==128,"ordinary landscape plan restores 128 tile regions");
        dialog.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="WorldPageTerrain").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));Settle();
        var choice=dialog.GetVisualDescendants().OfType<ComboBox>().Single(c=>c.Items.Cast<object>().Any(t=>t?.ToString()=="Open ocean / islands"));
        choice.SelectedIndex=5;Settle();
        var plan=dialog.Plan;Check(plan.Geography.Landform==5,"ocean landform selected through the real world window");
        double sea=plan.Water.Count/(double)(plan.Width*plan.Height);
        Check(sea>.52&&sea<.86&&plan.Road.Count==0&&plan.Links.Count==0,"ocean has ample land and deep water, no artificial connecting causeways");
        Check(plan.Hubs.All(p=>!plan.Water.Contains(p)&&plan.Reserve.Contains(p)),"each region has a dry protected starting clearing");
        var again=MainWindow.OceanIslands(128,128,12345,45,38,65,82,56);
        var wider=MainWindow.OceanIslands(128,128,12345,45,80,65,82,56);
        var crowded=MainWindow.OceanIslands(128,128,12345,95,38,10,82,56);
        Check(wider.Heights.Cast<double>().Count(z=>z>0)>again.Heights.Cast<double>().Count(z=>z>0)&&crowded.IslandCount>again.IslandCount,"island size, density and spacing change the generated layout");
        int Largest(MainWindow.OceanRegion o)
        {
            int height=o.Heights.GetLength(0),width=o.Heights.GetLength(1),largest=0;
            var seen=new bool[height,width];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                if(seen[y,x]||o.Heights[y,x]<=0)continue;
                int count=0;var queue=new Queue<PixelPoint>();queue.Enqueue(new(x,y));seen[y,x]=true;
                while(queue.TryDequeue(out var p))
                {
                    count++;
                    foreach(var q in new[]{new PixelPoint(p.X+1,p.Y),new PixelPoint(p.X-1,p.Y),new PixelPoint(p.X,p.Y+1),new PixelPoint(p.X,p.Y-1)})
                    {
                        if(q.X<0||q.Y<0||q.X>=width||q.Y>=height||seen[q.Y,q.X]||o.Heights[q.Y,q.X]<=0)continue;
                        seen[q.Y,q.X]=true;queue.Enqueue(q);
                    }
                }
                largest=Math.Max(largest,count);
            }
            return largest;
        }
        var giant=MainWindow.OceanIslands(128,128,12345,35,100,50,68,68);
        var defaultIsland=MainWindow.OceanIslands(128,128,12345,45,68,50,68,68);
        log($"Largest contiguous island: small {Largest(again)}, default {Largest(defaultIsland)}, max {Largest(giant)} tiles");
        Check(Largest(defaultIsland)>2800&&Largest(giant)>4500&&Largest(giant)>Largest(again)*2,"128 tile regions have substantial explorable landmasses and meaningful size range");
        Check(Enumerable.Range(1,5).All(seed=>Largest(MainWindow.OceanIslands(128,128,seed,45,68,50,68,68))>2600),"large main islands across five different seeds");
        var twin=MainWindow.OceanIslands(128,128,12345,45,38,65,82,56);
        Check(again.Heights.Cast<double>().SequenceEqual(twin.Heights.Cast<double>()),"same seed and controls regenerate identical islands");
        // Save screenshot of real world overview, then create directly from exactly that preview.
        Snap(dialog,Path.Combine(folder,"ocean-world-dialog.png"));
        dialog.Close();Pump(task);Settle();Check(w.TestWorldJson()==old,"preview cancellation leaves project unchanged");
        var requests=Enumerable.Range(0,plan.Hubs.Length).Select(i=>new MainWindow.WorldRequest(7,123+i,false,false,false,6,false,3)).ToArray();
        var create=w.MakeContinent(plan,"Ocean test",true,0,progress:t=>log(t),requests:requests);Pump(create);
        var ids=create.Result;Check(ids.Length==4&&ids.All(id=>w.World.Map(id).Width==128&&w.World.Map(id).Height==128&&w.World.Map(id).Region.Sea),"actual world export creates four 128 tile sea regions");
        var spawned=w.BookModel.Events.Where(e=>ids.Any(id=>e.Map==EventBook.FieldKey(id))&&e.Pages.Any(p=>p.GameBehavior&&p.Sprite>=0)).ToList();
        Check(spawned.Count==24&&spawned.All(e=>{int i=Array.FindIndex(ids,id=>EventBook.FieldKey(id)==e.Map);var o=plan.Origin(i);return !plan.Water.Contains(new(e.X+o.X,e.Y+o.Y));}),"world population places 24 native coastal enemies in themed bands only on dry islands");
        Check(w.Save(),"generated huge ocean world saves");
        var reloaded=WorldBook.Beside(w.DataPath);var marks=FieldTerrain.Read(Path.GetDirectoryName(w.DataPath));
        var paths=OpenBorders.Build(reloaded,EventBook.Beside(w.DataPath),marks,t=>t==52,nativeWater:t=>t is 717 or 726 or 740);
        Check(paths.Paths.Values.Any(p=>p.Swim)&&paths.Paths.Values.All(p=>p.Swim),"saved sea-region seams register matching swim-only lanes, not dry roads");
        Check(reloaded.Start!=null&&ids.Contains(reloaded.Start.Map)&&reloaded.Map(reloaded.Start.Map).Width==128,"saved start is on the generated world");
        var runtime=GameEngine.Run(()=>{
            var snapshot=ZeldaRtl.CaptureState();
            try
            {
                if(!WorldBook.Apply(w.DataPath)||WorldBook.WorldOf(ids[0]) is not {} world)return (false,false,false);
                sram_progress_indicator=2;
                Game.World.ModWorlds.Warp(world,world.AddExit(0,126,60),Facing.Right);
                for(int i=0;i<200&&!(Game.World.IsPlaying&&ModWorldRegistry.Instance.Current==world&&i>40);i++){GraphicsRegistry.Instance.BeginFrame();ZeldaRtl.RunFrame(0);WorldBook.AfterFrame();}
                Game.Link.X=127*16-4;Game.Link.Y=60*16-8;
                link_item_flippers=0;link_player_handler_state=4;
                bool blocked=!OpenBorders.Leave(world,Facing.Right,127*16,60*16);
                link_item_flippers=1;link_player_handler_state=4;
                bool started=OpenBorders.Leave(world,Facing.Right,127*16,60*16);
                for(int i=0;i<140 && (RegionScroll.Walking||ModWorldRegistry.Instance.Current==world);i++){
                    var buttons=RegionScroll.Step(0);GraphicsRegistry.Instance.BeginFrame();ZeldaRtl.RunFrame(buttons);RegionScroll.EndFrame();WorldBook.AfterFrame();
                }
                log($"Sea traversal: {started}, walking {RegionScroll.Walking}, module {main_module_index:X2}/{submodule_index:X2}, current {ModWorldRegistry.Instance.Current?.Id}, expected {WorldBook.WorldOf(ids[1])?.Id}, link {Game.Link.X},{Game.Link.Y}");
                bool crossed=ModWorldRegistry.Instance.Current==WorldBook.WorldOf(ids[1]);
                return (blocked,started,crossed);
            }
            finally{ZeldaRtl.RestoreState(snapshot);}
        });Pump(runtime);var checks=runtime.Result;
        Check(checks.Item1&&checks.Item2,"runtime rejects water seam without flippers and accepts swimming with them");
        Check(checks.Item3,"actual engine arrives in the neighboring sea region");
        log($"Ocean: {passed} passed");
    }
}
