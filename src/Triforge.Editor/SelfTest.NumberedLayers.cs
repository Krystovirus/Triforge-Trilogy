using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void NumberedLayersTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        int passed=0;
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("Numbered layers: "+name);log($"PASS Numbered layers {++passed}: {name}");}
        void Settle(){for(int i=0;i<200&&(i<6||w.RoomBusy);i++)Pump(Task.Delay(10));}
        var node=Find(w.Maps,MapKind.Field,1);
        w.Select(node);Pump(w.Open(node));Settle();
        int key=MainWindow.FieldBase+1;
        int[,] original=(int[,])w.OpenTiles.Clone(), upper=(int[,])w.OpenUpper.Clone();
        var defs=WorldBook.DefaultLayers();
        defs[0]=defs[0] with{Name="Stone trim",Solid=true};
        defs.Add(new(){Id=6,Name="Lantern details",AboveActors=true});
        w.SetNumberedLayerDefinitions(defs);Settle();
        var picker=w.GetVisualDescendants().OfType<ComboBox>().Single(c=>c.Name=="NumberedMapLayer");
        Check(picker.Items.Cast<string>().Any(s=>s.Contains("6")&&s.Contains("Lantern details")),"new named layer is selectable in the visible map layer picker");
        int[] tiles=Enumerable.Range(0,w.SectionCount).SelectMany(s=>w.SectionIds(s)).Where(t=>t>=0).Distinct().Take(3).ToArray();
        Check(tiles.Length==3,"three valid native brush tiles");
        void Paint(int layer,int tile,int x,int y)
        {
            w.TestChooseNumberedLayer(layer);Settle();w.SetTool(PaintTool.Pencil);w.TestSetBrush(new[,]{{tile}});
            w.MapGrid.TestPress(new PixelPoint(x,y),false);w.MapGrid.TestRelease(new PixelPoint(x,y));Settle();
        }
        Paint(3,tiles[0],5,5);Paint(4,tiles[1],5,5);Paint(6,tiles[2],5,5);
        Check(w.TestExtraLayer(key,3)[5,5]==tiles[0]&&w.TestExtraLayer(key,4)[5,5]==tiles[1]&&w.TestExtraLayer(key,6)[5,5]==tiles[2],
            "three overlapping brush strokes retain independent tiles");
        Check(Same(original,w.OpenTiles)&&Same(upper,w.OpenUpper),"native ground and canopy unaffected");
        Check(w.TestExtraComposite,"editor shows composite from all artwork layers");
        Pump(w.UndoStep(true));Settle();
        Check(w.TestExtraLayer(key,6)[5,5]==-1&&w.TestExtraLayer(key,3)[5,5]==tiles[0]&&w.TestExtraLayer(key,4)[5,5]==tiles[1],"undo is scoped to selected overlay");
        Pump(w.UndoStep(false));Settle();
        Check(w.TestExtraLayer(key,6)[5,5]==tiles[2],"redo restores selected overlay");
        w.TestChooseNumberedLayer(4);Settle();w.SetTool(PaintTool.Eraser);w.MapGrid.TestPress(new PixelPoint(5,5),false);w.MapGrid.TestRelease(new PixelPoint(5,5));Settle();
        Check(w.TestExtraLayer(key,4)[5,5]==-1&&w.TestExtraLayer(key,3)[5,5]==tiles[0]&&w.TestExtraLayer(key,6)[5,5]==tiles[2],"eraser clears only the selected layer");
        Pump(w.UndoStep(true));Settle();
        defs[1]=defs[1] with{Visible=false,Locked=true};
        w.SetNumberedLayerDefinitions(defs);Settle();
        Paint(4,tiles[2],5,5);
        Check(w.TestExtraLayer(key,4)[5,5]==tiles[1],"hidden or locked layer cannot be painted");
        Check(w.Save(),"save the numbered layers");
        var book=WorldBook.Beside(assets);var field=book.Map(1);
        Check(book.LayerDefinitions().Any(d=>d.Id==6&&d.Name=="Lantern details")&&field.Layers.Count==3,
            "serialized custom layer names and three independent tile grids");
        Check(field.Layers.All(l=>BookUpper.Decode(l.Tiles,field.Width*field.Height).Count(t=>t>=0)==1),"saved data uses only authored cells");
        Snap(w,Path.Combine(folder,"numbered-layers.png"));
        var runtime=GameEngine.Run(()=>
        {
            var snapshot=ZeldaRtl.CaptureState();
            try
            {
                if(!WorldBook.Apply(assets)||WorldBook.WorldOf(1) is not {} world)return (false,false,false);
                sram_progress_indicator=2;
                Game.World.ModWorlds.Warp(world,world.AddExit(0,5,6),Facing.Down);
                for(int i=0;i<160&&!(Game.World.IsPlaying&&ModWorldRegistry.Instance.Current==world&&i>20);i++)
                {GraphicsRegistry.Instance.BeginFrame();ZeldaRtl.RunFrame(0);WorldBook.AfterFrame();GraphicsRegistry.Instance.SortForDrawing();}
                GraphicsRegistry.Instance.BeginFrame();NumberedMapLayers.Draw();GraphicsRegistry.Instance.SortForDrawing();
                var objects=ZeldaRtl.Env.ppu.extObjs;
                
                return (NumberedMapLayers.Count==3,objects.Any(o=>o.Front&&o.Priority==3)&&objects.Any(o=>!o.Front&&o.Priority==2),
                    ModHost.World.OverworldTileAttr?.Invoke(5*16+8,5*16+8,(byte)TileBehavior.Floor)==(byte)TileBehavior.Solid);
            }
            finally{ZeldaRtl.RestoreState(snapshot);}
        });
        Pump(runtime);var (registered,rendered,solid)=runtime.Result;
        Check(registered,"runtime registers all three saved overlays including editor-hidden layer");
        Check(rendered,"real runtime queues artwork both behind and in front of actors");
        Check(solid,"solid custom-field layer registers solid with the native collision hook");
        log($"Numbered layers: {passed} passed");
    }
}
