using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void StampEventObjectTest(MainWindow w, string folder, Action<string> log)
    {
        int checks=0;
        void Check(bool ok,string title) { log($"{(ok?"PASS":"FAIL")} Object stamp: {title}"); if (!ok) throw new InvalidOperationException(title); checks++; }
        int field=w.MakeField("Stamp courtyard",0,20,20,0x2c), other=w.MakeField("Other courtyard",0,20,20,0x2c);
        Pump(w.Open(Find(w.Maps,MapKind.Field,field)));
        w.SetLayer(EditLayer.Lower);
        var lookTask=GameEngine.Run(()=>Game.World.Overworld.GameAreaLook((AreaId)0x2c)); Pump(lookTask);
        var ground=w.OpenTiles[6,5];
        int a=ground==113?54:113, b=ground==54?198:54;
        var stamp=new EventTileStamp("Raised garden",lookTask.Result,[[a,-1],[b,a]]);
        Check(w.KeepEventObject(stamp) && w.DecorModel.Objects.First().Name==stamp.Name,"named object kept in project");
        Check(w.TestStampProblem(EventBook.FieldKey(field),stamp,19,19)!=null,"reject clipped footprint before applying");
        Check(w.TestStampProblem(EventBook.FieldKey(field),stamp with { Look=999 },5,6)!=null,"reject mismatched artwork");
        Check(w.TestStampProblem("room:104",stamp,5,6)!=null,"room layers not silently accepted");
        var ev=new ScriptEvent { Id=1, Name="Build garden",Map=EventBook.FieldKey(field),X=4,Y=4 };
        var cmd=new EventCommand("stamp",null,5,6);
        w.TestCommandWindow=win=>
        {
            win.Show(); Dispatcher.UIThread.RunJobs();
            var picker=win.GetVisualDescendants().OfType<ComboBox>().Single(c=>c.Name=="StampEventObjectChoice");
            Check(picker.ItemCount>1,"stored object available in event command picker"); picker.SelectedIndex=1; Dispatcher.UIThread.RunJobs();
            Snap(win,Path.Combine(folder,"stamp-event-object.png"));
            Check(win.TestOk()==null,"event command accepts object and destination");
        };
        try { var edit=w.EditCommand(w,cmd,ev,true);Pump(edit);Check(edit.Result && EventTileStamp.Decode(cmd.T)?.Name==stamp.Name && cmd.N.SequenceEqual([5,6]),"command stores immutable snapshot and coordinates"); }
        finally { w.TestCommandWindow=null; }
        w.TestDeleteMyObject(0);
        Check(EventTileStamp.Decode(cmd.T)?.Tiles[1][0]==b,"deleting source object cannot alter command snapshot");
        ev.Pages=[new(){Trigger=EventTrigger.Enter,Commands=[cmd,new("selfswitch",null,0,1)]},new(){SelfSwitch="A"}];
        w.TestBook(book=>book.Events.Add(ev));
        Check(w.Save(),"save the event and maps");
        var saved=EventBook.Beside(w.DataPath).Events.Single(e=>e.Id==ev.Id);
        Check(saved.Pages[0].Commands[0].T==cmd.T,"saved event contains exact stamp snapshot");
        var play=GameEngine.Run(()=>
        {
            var snapshot=ZeldaRtl.CaptureState();var runner=MapEventRunner.Instance;
            void Frame(){ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None,Buttons.None));runner.AfterFrame();TextRegistry.Instance.AfterFrame();}
            void Warp(int id)
            {
                var world=WorldBook.WorldOf(id);Game.World.ModWorlds.Warp(world,world.AddExit(0,3,3),Facing.Right);
                for(int i=0;i<600;i++){Frame();if(i>50 && MapEventRunner.MapNow()==EventBook.FieldKey(id) && Ram.main_module_index==9 && Ram.submodule_index==0) break;}
                for(int i=0;i<60;i++)Frame();
            }
            int Tile(int tx,int ty)
            {
                int wx=(Ram.overworld_area_index&7)*512+tx*16,wy=((Ram.overworld_area_index&0x3f)>>3)*512+ty*16;
                ushort pos=(ushort)(((wy-Ram.overworld_offset_base_y)&Ram.overworld_offset_mask_y)*8 | (((wx>>3)-Ram.overworld_offset_base_x)&Ram.overworld_offset_mask_x));
                return Game.Memory.Get_overworld_tileattr(pos>>1);
            }
            try
            {
                runner.Use(new());Ram.sram_progress_indicator=2;WorldBook.Apply(w.DataPath);Warp(field);
                int original=Tile(6,6);
                runner.Use(new(){Events=[saved]});for(int i=0;i<120;i++)Frame();
                var first=new[]{Tile(5,6),Tile(6,6),Tile(5,7),Tile(6,7)};
                Warp(other);Warp(field);
                var again=new[]{Tile(5,6),Tile(6,6),Tile(5,7),Tile(6,7)};
                var persisted=EventWorld.Changed(EventBook.FieldKey(field)).Where(r=>r[0]>=5&&r[0]<=6&&r[1]>=6&&r[1]<=7).ToArray();
                return (first,again,original,persisted:persisted.Length,expected:new[]{a,original,b,a});
            }
            finally{runner.Use(new());ZeldaRtl.RestoreState(snapshot);}
        });
        Pump(play);var result=play.Result;
        Check(result.first.SequenceEqual(result.expected),$"game renders native patch, preserves transparent cell ({string.Join(',',result.first)} expected {string.Join(',',result.expected)})");
        Check(result.persisted==3 && result.again.SequenceEqual(result.expected),"three nontransparent cells persist after leaving and re-entering the field");
        log($"Object stamp: {checks} checks passed");
    }
}

