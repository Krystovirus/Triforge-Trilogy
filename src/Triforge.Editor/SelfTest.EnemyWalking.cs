using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EnemyWalkingTest(string folder,Action<string> log)
    {
        var task=GameEngine.Run(()=>
        {
            int passed=0;
            void Check(bool really,string label){log((really?"PASS ":"FAIL ")+"Enemy walk: "+label);if(!really)throw new InvalidOperationException(label);passed++;}
            var runner=MapEventRunner.Instance;var snapshot=ZeldaRtl.CaptureState();
            void LogError(string source,ModLogLevel level,string message,string detail){if(level==ModLogLevel.Error)log($"Game log {source}: {message} {detail}");}
            ModLog.Written+=LogError;
            void Frame(int count=1){for(int i=0;i<count;i++){GraphicsRegistry.Instance.BeginFrame(); ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None,Buttons.None)); runner.AfterFrame();TextRegistry.Instance.AfterFrame();GraphicsRegistry.Instance.SortForDrawing();}}
            void Capture(string name)
            {
                int side=ZeldaRtl.Env.ppu.extraLeftRight,width=256+side*2;
                var buffer=new byte[width*240*4]; ZeldaRtl.DrawPpuFrame(buffer,width*4,Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
                var pixels=new uint[256*224];
                for(int y=0;y<224;y++)for(int x=0;x<256;x++){int i=(y*width+x+side)*4;pixels[y*256+x]=0xff000000u|(uint)buffer[i+2]|(uint)buffer[i+1]<<8|(uint)buffer[i]<<16;}
                Controls.Png.Write(Path.Combine(folder,name+".png"),pixels,256,224);
            }
            bool Diff(SpriteFrame a,SpriteFrame b)=>a.Mirrored!=b.Mirrored||a.Width!=b.Width||a.Height!=b.Height||!a.Image.GetPixels().SequenceEqual(b.Image.GetPixels());
            try
            {
                runner.Use(new EventBook());sram_progress_indicator=2;
                Game.World.ModWorlds.Warp(null,0x2c,13,24);
                for(int i=0;i<400&&!(main_module_index==9&&submodule_index==0&&i>30);i++)Frame();
                link_player_handler_state=0;Game.Link.MaxHealth=Game.Link.Health=160;
                foreach(var a in Game.Actors.Sprites.ToArray())a.Remove();Frame(2);
                foreach(var type in new[]{SpriteId.Octorok,SpriteId.GreenSwordSoldier,SpriteId.BlueArcher})
                {
                    var pictures=Game.Sprites[type].Pictures;
                    foreach(var direction in Enum.GetValues<Facing>())
                    {
                        var frames=pictures.Walking(direction);
                        int distinct=frames.Count;
                        log($"{type} {direction}: {distinct} frames, {string.Join(",",frames.Select(f=>$"{f.Graphics}:{f.Direction}:{f.Mirrored}"))}");
                        Check(frames.Count>0,$"{type} has a native pose for {direction}");
                    }
                    var left=pictures.Walking(Facing.Left);var right=pictures.Walking(Facing.Right);
                    Check(left.Count>1 && right.Count>1 && Diff(left[0],right[0]),$"{type} has changing side-walk frames facing opposite ways");
                }
                var control=new EventPage{Trigger=EventTrigger.Call};
                runner.Use(new EventBook{Events={
                    new(){Id=1,Name="Movement controller",Map="area:2C",Pages=new(){control}},
                    new(){Id=2,Name="Native Octorok follow",Map="area:2C",X=17,Y=24,Pages=new(){new(){Trigger=EventTrigger.Call,Sprite=(int)SpriteId.Octorok,GameBehavior=true}}},
                }});Frame(12);
                var enemy=runner.LookOf(2);
                Check(enemy is {IsAlive:true},"native placed enemy exists");
                control.Commands=new(){new EventCommand("enemybehavior","",2,4,24,96)};
                if(runner.StartEvent(1) is {} why)throw new InvalidOperationException(why);
                Frame(3);
                Check(runner.WalkOf(enemy)!=null,"event Follow Link applies authored walk presentation");
                int originX=enemy.X,originY=enemy.Y;
                void SetTarget(int dx,int dy)
                {
                    enemy.X=originX;enemy.Y=originY;enemy.VelocityX=enemy.VelocityY=0;
                    Game.Link.X=originX+dx;Game.Link.Y=originY+dy-8;
                    countdown_for_blink=0;link_give_damage=0;link_disable_sprite_damage=1;
                }
                foreach(var dir in new[]{Facing.Left,Facing.Right})
                {
                    SetTarget(dir==Facing.Left?-64:64,0);
                    var seen=new List<SpriteFrame>();int moved=0;
                    for(int i=0;i<20;i++){Frame();var walk=runner.WalkOf(enemy);if(walk?.Frame!=null)seen.Add(walk.Frame);moved=Math.Max(moved,Math.Abs(enemy.X-originX));if(i==8||i==15)Capture($"follow-{dir}-{i}");}
                    Check(moved>3 && runner.WalkOf(enemy)?.Direction==dir && enemy.Facing==dir,$"Follow Link actually walks and faces {dir}");
                    Check(seen.Any(f=>Diff(f,seen[0])),$"rendered walk presentation cycles native frames while moving {dir}");
                }
                control.Commands=new(){new EventCommand("enemybehavior","",2,0,16,96)};
                if(runner.StartEvent(1) is {} err)throw new InvalidOperationException(err);Frame(3);
                Check(runner.WalkOf(enemy)==null && enemy.ActiveLook==null,"restore native behavior releases the authored walking presentation");
                // A real non-native event page exercises the same follower entry point as the editor.
                runner.Use(new EventBook());Game.World.ModWorlds.Warp(null,0x2c,13,24);
                for(int i=0;i<400&&!(main_module_index==9&&submodule_index==0&&i>30);i++)Frame();
                link_player_handler_state=0;foreach(var a in Game.Actors.Sprites.ToArray())a.Remove();Frame(2);
                runner.Use(new EventBook{Events={new(){Id=3,Name="Scripted follower",Map="area:2C",X=17,Y=24,Pages=new(){new(){Trigger=EventTrigger.Call,Sprite=(int)SpriteId.Octorok,GameBehavior=false,Move=EventMove.TowardLink,Stepping=true,Speed=3,Through=true}}}}});Frame(10);
                var figure=runner.LookOf(3);Check(figure is {IsAlive:true},"scripted map-event figure exists");
                int fx=figure.X,fy=figure.Y;Game.Link.X=fx-80;Game.Link.Y=fy;Frame(48);
                var figState=figure.Data<EventActorType.State>();
                log($"Follower: from {fx},{fy}, to {figure.X},{figure.Y}; facing {figState.Facing}, step {figState.Step}, walking {figState.Walking}, timer {figState.Timer}, holding {runner.Holding}");
                Check(figure.X<fx-5&&figState.Facing==(int)Facing.Left&&figState.MotionTicks>8,"scripted event follows Link with genuine facing and stepping");
                int turnedFrom=figure.X;Game.Link.X=figure.X+64;Game.Link.Y=figure.Y;Frame(20);
                Check(figure.X>turnedFrom+4&&figState.Facing==(int)Facing.Right,"scripted follower retargets and turns when Link changes sides");
                Capture("scripted-follow-left");runner.Use(new EventBook());Frame(2);
            }
            finally{ModLog.Written-=LogError;runner.Use(new EventBook());ZeldaRtl.RestoreState(snapshot);}
            return passed;
        });Pump(task);log($"Enemy walking: {task.Result} passed");
    }
}
