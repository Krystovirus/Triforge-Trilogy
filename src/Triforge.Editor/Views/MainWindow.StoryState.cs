using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Matches MapEventRunner.ActivePage for a hypothetical set of conditions.
    // No live save or event commands are read into the simulation or changed.
    internal sealed class PageAssumptions
    {
        internal readonly HashSet<int> Switches=new(), Items=new();
        internal readonly HashSet<string> Self=new();
        internal readonly Dictionary<int,int> Variables=new();
        internal int Page(ScriptEvent e)
        {
            for (int i=e.Pages.Count-1;i>=0;i--)
            {
                var p=e.Pages[i];
                if (p.Switch1>0 && !Switches.Contains(p.Switch1) ||
                    p.Switch2>0 && !Switches.Contains(p.Switch2) ||
                    p.Variable>0 && Variables.GetValueOrDefault(p.Variable)<p.VariableAtLeast ||
                    p.Item>=0 && !Items.Contains(p.Item) ||
                    p.SelfSwitch is { Length:1 } && !Self.Contains(p.SelfSwitch)) continue;
                return i;
            }
            return -1;
        }
    }

    private Control StoryStatePreview(ScriptEvent ev,List<(int From,int To,string Label)> edges,
        Action<int> pick)
    {
        var stack=new StackPanel { Spacing=5 };
        var what=new PageAssumptions();
        var result=new TextBlock { Name="StoryStateResult",Foreground=Ui.Ok,TextWrapping=TextWrapping.Wrap };
        void Update()
        {
            int index=what.Page(ev);
            result.Text=index<0 ? "No active page with these conditions." :
                $"Page {index+1} would be active · {TriggerLabel(ev.Pages[index].Trigger)}";
        }
        void Check<T>(string name,string label,T key,HashSet<T> set)
        {
            var box=new CheckBox { Name=name, Content=Wrap(label) };
            box.IsCheckedChanged+=(_,_)=>{
                if (box.IsChecked==true) set.Add(key); else set.Remove(key);
                Update();
            };
            stack.Children.Add(box);
        }
        foreach (int n in ev.Pages.SelectMany(p=>new[]{p.Switch1,p.Switch2}).Where(n=>n>0).Distinct())
            Check($"StoryTrySwitch{n}",$"Switch {n} · {_book.SwitchName(n)}",n,what.Switches);
        foreach (int item in ev.Pages.Select(p=>p.Item).Where(i=>i>=0).Distinct())
            Check($"StoryTryItem{item}",$"Has {(ItemId)item}",item,what.Items);
        foreach (var self in ev.Pages.Select(p=>p.SelfSwitch).Where(s=>s is { Length:1 }).Distinct())
            Check("StoryTrySelf"+self,$"Self switch {self}",self,what.Self);
        foreach (int n in ev.Pages.Select(p=>p.Variable).Where(n=>n>0).Distinct())
        {
            var field=new NumericUpDown { Name=$"StoryTryVariable{n}",Minimum=int.MinValue,Maximum=int.MaxValue,
                Value=0,FormatString="0",HorizontalAlignment=HorizontalAlignment.Stretch };
            field.ValueChanged+=(_,_)=>{ what.Variables[n]=(int)(field.Value??0); Update(); };
            stack.Children.Add(Wrap($"Variable {n} · {_book.VariableName(n)}"));
            stack.Children.Add(field);
        }
        bool conditions=stack.Children.Count>0;
        if (conditions)
        {
            stack.Children.Insert(0,Wrap("Try earlier choices. The preview starts with switches off, no items and numbers at zero. It only checks page selection."));
            stack.Children.Add(result);
            Update();
        }
        var parents=edges.ToLookup(edge=>edge.To);
        var seen=new HashSet<int>{ ev.Id };
        var nodes=StoryNodes().ToLookup(n=>n.Id);
        var queue=new Queue<int>();
        queue.Enqueue(ev.Id);
        int listed=0;
        while (queue.TryDequeue(out int cursor))
        {
            foreach (var edge in parents[cursor])
            {
                if (!seen.Add(edge.From) || nodes[edge.From].FirstOrDefault() is not {} source) continue;
                queue.Enqueue(edge.From);
                if (listed++==0) stack.Children.Add(Wrap("Possible earlier links, nearest first. Routes describe progression and do not guarantee a game state."));
                var label=new StackPanel { Spacing=3 };
                label.Children.Add(Wrap($"{EventTitle(source)} → {EventTitle(nodes[cursor].First())}"));
                label.Children.Add(new TextBlock { Text=edge.Label,Foreground=LinkInk(edge.Label),FontSize=12,TextWrapping=TextWrapping.Wrap });
                label.Children.Add(new TextBlock { Text=StoryPlace(source),Foreground=Ui.Muted,FontSize=12,TextWrapping=TextWrapping.Wrap });
                var jump=new Button { Content=label,HorizontalAlignment=HorizontalAlignment.Stretch };
                jump.Click+=(_,_)=>pick(source.Id);
                stack.Children.Add(jump);
            }
        }
        if (!conditions && listed==0) return null;
        return new Expander { Name="StoryEarlier", Header=conditions?"Try conditions & trace earlier events":$"Trace earlier events ({listed})",
            Content=stack, HorizontalAlignment=HorizontalAlignment.Stretch };
    }
}
