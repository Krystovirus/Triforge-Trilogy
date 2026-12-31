using Avalonia;
using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private (int Id, SceneSetup Setup)? _sceneTest;

    private async Task TestStoryScene(int id, SceneSetup setup)
    {
        if (id <= 0 || Script(id) is not {} scene) return;
        if (FixedScene(scene)) { await TestPlay(); return; }
        if (setup.Active(scene) < 0) { _state.Text="No active page in this setup. Change the preview state first."; return; }
        await LocateStory(id);
        if (OpenMapKey != scene.Map) return;
        _sceneTest=(id,setup.Copy());
        try { await TestHere(new PixelPoint(setup.PlayerX ?? Math.Max(0,scene.X-2),setup.PlayerY ?? scene.Y)); }
        finally { _sceneTest=null; }
    }

    // Modify only the disposable test copy. Replay the selected active page on
    // entry, with the requested setup, instead of waiting for an interaction.
    // The real project's pages, triggers, flags and saves are never replaced.
    internal static void PrepareSceneReplay(EventBook copy, int id, SceneSetup setup)
    {
        var source=copy.Events.FirstOrDefault(e=>e.Id==id);
        if(source==null || FixedScene(source)) return;
        int active=setup.Active(source); if(active<0) throw new InvalidOperationException("No scene page is active in this setup.");
        var page=source.Pages[active];
        var mapPages=copy.Events.Where(e=>e.Map==source.Map).SelectMany(e=>e.Pages).ToList();
        var commands=mapPages.SelectMany(p=>p.Commands).ToList();
        var prefix=new List<EventCommand>();
        var switches=mapPages.SelectMany(p=>new[]{p.Switch1,p.Switch2}).Concat(setup.Switches)
            .Concat(commands.Where(c=>c.Op=="if" && c.Arg(0)==0).Select(c=>c.Arg(1))).Where(n=>n>0).Distinct();
        foreach(int n in switches) prefix.Add(EventCommand.SetSwitch(n,setup.Switches.Contains(n)));
        var variables=mapPages.Select(p=>p.Variable).Concat(setup.Variables.Keys)
            .Concat(commands.Where(c=>c.Op=="if" && c.Arg(0)==1).SelectMany(c=>c.Arg(4)!=0?new[]{c.Arg(1),c.Arg(3)}:new[]{c.Arg(1)})).Where(n=>n>0).Distinct();
        foreach(int n in variables.Where(n=>GameState.Variable(n)?.ReadOnly!=true))
            prefix.Add(new EventCommand("variable",null,n,n,0,0,setup.Variables.GetValueOrDefault(n)));
        for(int i=0;i<4;i++) prefix.Add(new EventCommand("selfswitch",null,i,setup.Self.Contains("ABCD"[i].ToString())?1:0));
        foreach(int item in mapPages.Select(p=>p.Item).Concat(setup.Items)
            .Concat(commands.Where(c=>c.Op=="if"&&c.Arg(0)==3).Select(c=>c.Arg(1))).Where(i=>i>=0).Distinct())
            prefix.Add(new EventCommand("itemlevel",null,item,setup.Items.Contains(item)?1:0));
        var used=copy.Events.SelectMany(e=>e.Pages).Concat(copy.Common.Select(c=>new EventPage {Switch1=c.Switch,Commands=c.Commands}))
            .SelectMany(p=>new[]{p.Switch1,p.Switch2}.Concat(p.Commands.SelectMany(c=>c.N))
                .Concat(p.Commands.Where(c=>c.Op=="switch").SelectMany(c=>Enumerable.Range(Math.Max(1,c.Arg(0)),Math.Max(0,Math.Min(5000,Math.Max(c.Arg(0),c.Arg(1)))-Math.Max(1,c.Arg(0))+1)))))
            .Concat(setup.Switches).Concat(copy.Gates?.Where(g=>g.Kind==GateKind.Switch).Select(g=>g.A)??Enumerable.Empty<int>())
            .ToHashSet();
        int done=Enumerable.Range(1,5000).Reverse().FirstOrDefault(n=>!used.Contains(n) && n>copy.Switches.Count);
        if(done==0)throw new InvalidOperationException("No unused switch is available for the temporary replay.");
        // Actor pages refresh on the next frame after their requirements change.
        prefix.Add(new EventCommand("wait",null,1));
        prefix.AddRange(page.Commands); prefix.Add(EventCommand.SetSwitch(done,true));
        page.Commands=prefix;page.Trigger=EventTrigger.Enter;page.Switch1=page.Switch2=page.Variable=0;page.Item=-1;page.SelfSwitch="";
        source.Pages=new(){page,new EventPage {Switch1=done,Through=true,Sprite=page.Sprite}};
        copy.Events.Remove(source);copy.Events.Insert(0,source);
    }
}
