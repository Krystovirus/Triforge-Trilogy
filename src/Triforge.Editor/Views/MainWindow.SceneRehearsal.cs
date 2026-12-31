using Avalonia;
using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed class SceneSetup
    {
        public SceneSetup() { }
        public string Name { get; set; } = "Starting state";
        public int? PlayerX { get; set; }
        public int? PlayerY { get; set; }
        public HashSet<int> Switches { get; set; } = new();
        public Dictionary<int,int> Variables { get; set; } = new();
        public HashSet<int> Items { get; set; } = new();
        public HashSet<string> Self { get; set; } = new();
        internal SceneSetup Copy() => new() { Name=Name, PlayerX=PlayerX, PlayerY=PlayerY, Switches=new(Switches), Variables=new(Variables), Items=new(Items), Self=new(Self) };
        internal int Active(ScriptEvent e) => new PageAssumptionsProxy(this).Page(e);
        private sealed class PageAssumptionsProxy
        {
            private readonly SceneSetup _s;
            internal PageAssumptionsProxy(SceneSetup s) => _s=s;
            internal int Page(ScriptEvent e)
            {
                var p = new PageAssumptions(); p.Switches.UnionWith(_s.Switches); p.Items.UnionWith(_s.Items); p.Self.UnionWith(_s.Self);
                foreach (var pair in _s.Variables) p.Variables[pair.Key]=pair.Value;
                return p.Page(e);
            }
        }
    }

    internal sealed record ScenePose(Point Tile, int Facing = 1, bool Hidden = false);
    internal sealed record SceneBeat(int Command, int Start, int Duration, string Caption,
        Dictionary<int,ScenePose> Before, Dictionary<int,ScenePose> After, string Dialogue, SceneSetup State);
    internal sealed class SceneRehearsal
    {
        internal readonly List<SceneBeat> Beats = new();
        internal string Limitation;
        internal int Page = -1;
        internal int Length => Beats.Sum(b=>b.Duration);
        internal SceneSetup Final;
        internal static int BlockEnd(IReadOnlyList<EventCommand> commands, int start)
        {
            if (start<0 || start>=commands.Count || EventCommands.Kind(commands[start].Op)?.OpensBlock!=true) return start;
            int depth=0;
            for (int i=start;i<commands.Count;i++)
            {
                if (EventCommands.Kind(commands[i].Op)?.OpensBlock==true) depth++;
                if (commands[i].Op=="end" && --depth==0) return i;
            }
            return commands.Count-1;
        }
        private static bool Compare(int a,int op,int b) => op switch { 0=>a==b,1=>a>=b,2=>a<=b,3=>a>b,4=>a<b,_=>a!=b };
        internal static bool? Condition(EventCommand c, SceneSetup s) => c.Arg(0) switch
        {
            0 => s.Switches.Contains(c.Arg(1)) == (c.Arg(2)!=0),
            1 => Compare(s.Variables.GetValueOrDefault(c.Arg(1)), c.Arg(2), c.Arg(4)!=0 ? s.Variables.GetValueOrDefault(c.Arg(3)) : c.Arg(3)),
            2 => s.Self.Contains("ABCD"[Math.Clamp(c.Arg(1),0,3)].ToString()) == (c.Arg(2)!=0),
            3 => s.Items.Contains(c.Arg(1)),
            _ => null
        };
        internal static SceneRehearsal Build(ScriptEvent scene, SceneSetup initial, Dictionary<int,ScenePose> actors, Func<int,string> message)
        {
            var result=new SceneRehearsal { Page=initial.Active(scene) };
            var state=initial.Copy(); var poses=new Dictionary<int,ScenePose>(actors);
            result.Final=state;
            if (result.Page<0) { result.Limitation="No page is active in this setup."; return result; }
            var page=scene.Pages[result.Page];
            if (page.Trigger==EventTrigger.Scene)
            {
                result.Limitation="Native choreography is engine-owned. This stage shows the cast and story updates; use game playback to observe the original motion.";
                return result;
            }
            int time=0;
            void Beat(int i,int duration,string caption,Dictionary<int,ScenePose> before,string words=null)
            {
                duration=Math.Clamp(duration,1,36000);
                result.Beats.Add(new(i,time,duration,caption,before,new(poses),words,state.Copy())); time+=duration;
            }
            var commands=page.Commands;
            var branches=new Stack<bool>();
            bool enabled=true;
            for (int i=0;i<commands.Count && result.Beats.Count<2000;i++)
            {
                var c=commands[i];
                if (c.Op=="if")
                {
                    var condition=enabled ? Condition(c,state) : false;
                    if (condition==null) { result.Limitation=$"Preview stops at action {i+1}: this condition needs the running game."; break; }
                    branches.Push(enabled); enabled &= condition==true; continue;
                }
                if (c.Op=="else") { if (branches.Count>0) enabled=branches.Peek() && !enabled; continue; }
                if (c.Op=="end") { if (branches.Count>0) enabled=branches.Pop(); continue; }
                if (!enabled) continue;
                var before=new Dictionary<int,ScenePose>(poses);
                int duration=30; string dialogue=null;
                switch (c.Op)
                {
                    case "comment": continue;
                    case "text": dialogue=c.T; duration=120; break;
                    case "message": dialogue=message(c.Arg(0)); duration=120; break;
                    case "wait": duration=c.Arg(0); break;
                    case "switch":
                        for(int n=c.Arg(0);n<=Math.Min(9999,Math.Max(c.Arg(0),c.Arg(1)));n++)
                        { bool on=c.Arg(2)==1 || c.Arg(2)==2 && !state.Switches.Contains(n); if(on) state.Switches.Add(n); else state.Switches.Remove(n); }
                        break;
                    case "selfswitch":
                        string key="ABCD"[Math.Clamp(c.Arg(0),0,3)].ToString();
                        bool active=c.Arg(1)==1 || c.Arg(1)==2 && !state.Self.Contains(key);
                        if(active) state.Self.Add(key); else state.Self.Remove(key); break;
                    case "variable" when c.Arg(3)==0 && c.Arg(2) is 0 or 1 or 2:
                        for(int n=c.Arg(0);n<=Math.Min(9999,Math.Max(c.Arg(0),c.Arg(1)));n++)
                            state.Variables[n]=c.Arg(2)==0 ? c.Arg(4) : state.Variables.GetValueOrDefault(n)+(c.Arg(2)==1 ? c.Arg(4) : -c.Arg(4));
                        break;
                    case "route":
                        int who=c.Arg(0,-1)<0 ? scene.Id : c.Arg(0);
                        if (!poses.TryGetValue(who,out var pose) || c.Arg(1)!=0 || c.Arg(3)==0)
                        { result.Limitation=$"Preview stops at action {i+1}: repeating, concurrent, or unavailable actor routes need game playback."; return result; }
                        int speed=page.Speed;
                        foreach(var step in EventRoute.Lines(c.T))
                        {
                            var parsed=EventRoute.Read(step);
                            if(parsed==null) { result.Limitation="Unknown movement step: "+step; return result; }
                            var (kind,a,b)=parsed.Value;
                            var prior=new Dictionary<int,ScenePose>(poses);
                            int facing=pose.Facing; var tile=pose.Tile; bool hidden=pose.Hidden;
                            int frames=who==0?8:Math.Max(4,32/(1<<Math.Clamp(speed-1,0,3)));
                            switch(kind.Words)
                            {
                                case "Up": tile+=new Vector(0,-1); facing=0; break;
                                case "Down": tile+=new Vector(0,1); facing=1; break;
                                case "Left": tile+=new Vector(-1,0); facing=2; break;
                                case "Right": tile+=new Vector(1,0); facing=3; break;
                                case "Forward": var delta=EventRoute.Delta(facing); tile+=new Vector(delta.Dx,delta.Dy); break;
                                case "Jump {0} {1}": tile+=new Vector(a,b); frames=30; break;
                                case "Face up": facing=0; break;
                                case "Face down": facing=1; break;
                                case "Face left": facing=2; break;
                                case "Face right": facing=3; break;
                                case "Turn left": facing=EventRoute.TurnLeft(facing); break;
                                case "Turn right": facing=EventRoute.TurnRight(facing); break;
                                case "Turn around": facing=EventRoute.Back(facing); break;
                                case "Wait {0}": frames=a; break;
                                case "Speed {0}": speed=a; break;
                                case "Hide": hidden=true; break;
                                case "Show": hidden=false; break;
                                case "Through on": case "Through off": case "Stepping on": case "Stepping off": case "Fixed facing on": case "Fixed facing off": break;
                                default: result.Limitation="Preview stops at relative or random movement. Use game playback."; return result;
                            }
                            pose=new(tile,facing,hidden); poses[who]=pose; Beat(i,frames,step,prior);
                        }
                        continue;
                    case "exit": result.Final=state; return result;
                    default: result.Limitation=$"Preview stops at action {i+1} ({EventCommands.Kind(c.Op)?.Name ?? c.Op}). Use game playback for this instruction."; return result;
                }
                Beat(i,duration,EventCommands.Kind(c.Op)?.Name ?? c.Op,before,dialogue);
            }
            result.Final=state;
            return result;
        }
    }
}
