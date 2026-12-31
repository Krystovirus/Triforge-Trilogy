using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    // Only Enemy Studio variants have this card. The original type stays untouched.
    private Control EnemyTraits(SpriteEntry s, Action refresh)
    {
        var rows = new StackPanel { Spacing = 6 };
        var status = new TextBlock { Name = "TraitSummary", TextWrapping = TextWrapping.Wrap, Foreground = Ui.Cream };
        rows.Children.Add(status);
        var boxes = new Dictionary<string,CheckBox>();
        var clear = new Button { Content = "Clear traits", Name = "ClearTraits" };
        void Summary()
        {
            var selected = s.Traits.Select(Game.Traits.Find).Where(t=>t!=null).ToArray();
            var effects = selected.Aggregate((hp:1d, speed:1d, damage:1d, size:1d),
                (v,t)=>(v.hp*t.Health,v.speed*t.Speed,v.damage*t.Damage,v.size*t.Scale));
            status.Text = selected.Length == 0 ? "Choose abilities for this variant. Hover for details." :
                string.Join(" + ", selected.Select(t=>t.Name)) +
                $"\nHealth ×{effects.hp:0.##}    Speed ×{effects.speed:0.##}    Contact ×{effects.damage:0.##}    Size ×{effects.size:0.##}";
            clear.IsEnabled = s.Traits.Length > 0;
        }
        bool filling = false;
        void Set(string[] traits)
        {
            if (filling || _jBusy || _spr != s) return;
            Checkpoint();
            s.Traits = traits;
            filling = true;
            try { foreach (var (key,box) in boxes) box.IsChecked = traits.Contains(key); }
            finally { filling = false; }
            SprMark();
            Summary();
            refresh();
            Checkpoint();
        }
        void Group(string label, params (string Key, string Tip)[] options)
        {
            rows.Children.Add(new TextBlock { Text=label, Foreground=Ui.Gold, FontSize=13 });
            var flow = new WrapPanel();
            foreach (var (key,tip) in options)
            {
                var trait = Game.Traits.Find(key);
                if (trait == null) continue;
                var box = boxes[key] = new CheckBox { Content=trait.Name, Name="Trait_"+key,
                    IsChecked=s.Traits.Contains(key), MinWidth=114, Margin=new Thickness(0,0,9,2) };
                ToolTip.SetTip(box, tip);
                box.IsCheckedChanged += (_,_) =>
                {
                    if (filling) return;
                    var chosen = s.Traits.Where(id=>id!=key).ToList();
                    if (box.IsChecked == true)
                    {
                        if (key is "huge" or "tiny") chosen.RemoveAll(x=>x is "huge" or "tiny");
                        chosen.Add(key);
                    }
                    Set(chosen.ToArray());
                };
                flow.Children.Add(box);
            }
            rows.Children.Add(flow);
        }
        Group("Movement and defenses", ("flying","Hover over water and pits. Walls still stop this enemy."),
            ("charging","Rush toward Link when aligned."), ("shielded","Block frontal attacks until a hammer breaks the shield."),
            ("huge","Larger, tougher, slower. Replaces Tiny."), ("tiny","Smaller and faster. Replaces Huge."), ("elite","More health, speed, damage and better drops."));
        Group("Attacks and contact", ("fire","Shoot fireballs and burn Link."), ("ice","Slow Link and resist sword hits."),
            ("magic","Teleport when hurt and drain magic on contact."), ("draining","Drain magic on contact."), ("thieving","Steal ten rupees on contact."));
        Group("Reinforcements and defeat", ("summoning","Call up to three Keese."), ("splitting","Split into two on defeat."), ("bursting","Explode on defeat."));
        clear.Click += (_,_) => Set([]);
        rows.Children.Add(clear);
        Summary();
        return DetailCard("Traits", "Effects stack on top of the base stats. Test in game to see behavior and tints.", rows);
    }
}
