using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void ImportedHurtArtTest(string folder,Action<string> log)
    {
        var art=Enumerable.Range(0,256).Select(i=>i%16<2||i%16>13||i/16<2?0u:0xffc0d0e0u).ToArray();
        Controls.Png.Write(Path.Combine(folder,"imported-hurt-fixture.png"),art,16,16);
        var task=GameEngine.Run(()=>{
            var runner=MapEventRunner.Instance;var snapshot=ZeldaRtl.CaptureState();bool old=ModHost.World.FlashesOff;
            void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
            void Frame(){GraphicsRegistry.Instance.BeginFrame();ZeldaRtl.RunFrame(0);runner.AfterFrame();TextRegistry.Instance.AfterFrame();GraphicsRegistry.Instance.SortForDrawing();}
            try
            {
                runner.Use(new EventBook());sram_progress_indicator=2;Game.World.ModWorlds.Warp(null,0x2c,13,24);
                for(int i=0;i<400&&!(main_module_index==9&&submodule_index==0&&i>30);i++)Frame();
                foreach(var a in Game.Actors.Sprites.ToArray())a.Remove();Frame();
                runner.Use(new EventBook{Events={new(){Id=1,Map="area:2C",Name="Hurt",X=14,Y=24,Pages=new(){new(){Trigger=EventTrigger.Call,Sprite=(int)SpriteId.Octorok,GameBehavior=true}}},new(){Id=2,Map="area:2C",Name="Unaffected",X=16,Y=24,Pages=new(){new(){Trigger=EventTrigger.Call,Sprite=(int)SpriteId.Octorok,GameBehavior=true}}}}});
                for(int i=0;i<10;i++)Frame();var a1=runner.LookOf(1);var a2=runner.LookOf(2);Check(a1!=null&&a2!=null,"Two identical native actors available");
                var look=DatabaseLook.Make(new GameDatabase.LookData{Picture="imported-hurt-fixture.png",Otherwise="idle",Animations={new(){Name="idle",Frames={0},Times={8}}}},folder,(int)SpriteId.Octorok);
                Check(look!=null,"Imported RGBA appearance loaded");
                ModHost.World.FlashesOff=false;a1.Look=look;a2.Look=look;
                void Draw(int timer,bool reduced,string file)
                {
                    ModHost.World.FlashesOff=reduced;a1.HitFlash=timer==0?0:timer+1;a2.HitFlash=0;
                    Frame();
                    var objs=ZeldaRtl.Env.ppu.extObjs.Where(o=>o.Width==16&&o.Height==16).ToArray();
                    Check(objs.Length==2,"Two imported frames queued");
                    var hurt=objs.Single(o=>o.X==a1.X-FarObjects.ViewX);var unaffected=objs.Single(o=>o.X==a2.X-FarObjects.ViewX);
                    Check(ReferenceEquals(hurt.Image,unaffected.Image)&&!unaffected.Flash&&(unaffected.Style==null||unaffected.Style.Tint==System.Numerics.Vector3.One),"Shared image and unaffected enemy unchanged");
                    Check(a1.HitFlash>=Math.Max(0,timer-1)&&a1.HitFlash<=timer+1&&a2.HitFlash==0,"Native hit timer remains in control");
                    Check(timer==0?!hurt.Flash&& (hurt.Style==null||hurt.Style.Tint==System.Numerics.Vector3.One):hurt.Style!=null&&hurt.Style.Tint!=System.Numerics.Vector3.One&&hurt.Flash!=reduced,"Hurt tint only on the hurt actor, respecting reduced flashes");
                    int side=ZeldaRtl.Env.ppu.extraLeftRight,width=256+2*side;var buffer=new byte[width*240*4];ZeldaRtl.DrawPpuFrame(buffer,width*4,Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
                    var px=new uint[256*224];for(int y=0;y<224;y++)for(int x=0;x<256;x++){int i=(y*width+x+side)*4;px[y*256+x]=0xff000000u|(uint)buffer[i+2]|(uint)buffer[i+1]<<8|(uint)buffer[i]<<16;}Controls.Png.Write(Path.Combine(folder,file+".png"),px,256,224);
                }
                Draw(24,false,"hurt-blue");Draw(28,false,"hurt-pink");Draw(24,true,"hurt-reduced");Draw(0,false,"hurt-cleared");return true;
            }
            finally{ModHost.World.FlashesOff=old;runner.Use(new EventBook());ZeldaRtl.RestoreState(snapshot);}
        });Pump(task);
    }
}
