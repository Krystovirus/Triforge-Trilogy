using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private sealed record Voice(string Name, string Habit, string[] Talk, string[] Shop);
    private static readonly Voice[] Voices =
    [
        new("Warm", "Feeds every visitor",
            ["Pull up a chair.\nI made too much soup again.", "I saved you the crusty end.\nBest bit of the loaf!",
             "Take your boots off.\nThe floor's warm by the fire.", "Stay for supper?\nOne more bowl is no trouble."],
            ["What do you need, dear?", "Here, take a look!", "What can I get you?", "Back for supplies, dear?"]),
        new("Wary", "Checks the locks twice",
            ["Did you shut the gate?\nWould you check again?", "I heard steps last night.\nThey stopped when I did.",
             "I sleep with my boots on.\nJust in case.", "Mind the window.\nSound carries after dark."],
            ["Just us? Good. Buying?", "Keep it quiet. What for?", "Buy before dark?", "Quick. What do you need?"]),
        new("Playful", "Collects bad jokes",
            ["I taught a frog to sing.\nNow it wants a stage.", "My scarecrow quit.\nSaid the crows were rude.",
             "I once raced a snail.\nWe both got lost.", "I named my boots Left and\nRight. They still argue."],
            ["Care to lighten that purse?", "Buy a little trouble?", "Fine junk! Take a peek?", "My wares tell no jokes!"]),
        new("Practical", "Fixes worn-out tools",
            ["Oil a hinge before it sings.\nSaves waking the house.", "A bent nail still has a job.\nPass me that hammer.",
             "Tie a spare lace to your bag.\nYou'll thank me later.", "Measure twice. Cut once.\nThen hide the scraps."],
            ["Tools or supplies?", "Pick what you'll use.", "Stock up for the road?", "What needs replacing?"]),
        new("Dreamy", "Keeps a sky journal",
            ["Last night the moon wore\na little hat of cloud.", "I draw the stars at dawn,\nbefore I forget where they go.",
             "Ever see two clouds meet\nand sail off as one?", "I dreamt the sky was a lake.\nThe stars were little fish."],
            ["Something catch your eye?", "See anything that shines?", "What calls to you?", "A gift for the road?"]),
        new("Gruff", "Secretly cares for strays",
            ["That cat isn't mine.\nIt just eats here. Every day.", "Don't wake the pup.\nI just got it to sleep.",
             "Mind that saucer.\nIt's for a friend.", "Yes, I knitted the blanket.\nNo, you can't have it."],
            ["Buying or staring?", "Pick one. No haggling.", "Need something?", "Make it quick."]),
        new("Curious", "Maps unfamiliar roads",
            ["Which way did you come in?\nI'm drawing all the roads.", "How far can you walk\nbefore a path gets a name?",
             "Do you keep a map?\nCan I see the corners?", "I mark every fork I find.\nSome lead right back here."],
            ["Off somewhere? Stock up?", "What's in your pack?", "Going far? Need anything?", "What are you looking for?"]),
        new("Superstitious", "Carries a lucky button",
            ["Button your coat from below.\nBad luck starts at the top.", "I found a button in my tea.\nThat means company. See?",
             "A loose thread brings rain.\nI've got my needle ready.", "I keep a button in my shoe.\nLucky, but uncomfortable."],
            ["Feeling lucky today?", "Pick with your left hand!", "A lucky find for you?", "Fortune favors a buyer!"])
    ];
    private static readonly string[] VillageNames =
        "Pip Ansel Lark Nell Moss Iris Edda Finn Kit Wren Otis Bram Rue Orla Corin Sol Bea Fern Toma Ada Oren Hazel Nellie Dax Fenn Pella Rune Linden Asa Cleo Jo Tess".Split(' ');

    // An inert event comment travels with the project, including through undo and copy.
    private const string VoiceTag = "NPC Studio / voice / ";
    private static Voice ReadVoice(EventCommand c) => c.Op == "comment" && c.T?.StartsWith(VoiceTag, StringComparison.Ordinal) == true
        ? Voices.FirstOrDefault(v => VoiceTag + v.Name == c.T) : null;
    private static Voice VoiceOf(ScriptEvent e) => e.Pages.SelectMany(p => p.Commands).Select(ReadVoice).FirstOrDefault(v => v != null);
    private static void RememberVoice(EventPage page, Voice voice)
    {
        var tag = page.Commands.FirstOrDefault(c => ReadVoice(c) != null);
        if (tag == null) page.Commands.Add(new EventCommand("comment", VoiceTag + voice.Name));
        else tag.T = VoiceTag + voice.Name;
    }

    private static string Suggest(Voice voice, bool shop, string previous)
    {
        var choices = (shop ? voice.Shop : voice.Talk).Where(t => t != previous).ToArray();
        return choices[Random.Shared.Next(choices.Length)];
    }

    private static Control VoicePicker(EventCommand command, TextBox line, Voice current, Action<Voice> remember)
    {
        var group = new StackPanel { Spacing = 6 };
        var preview = new TextBlock { Name = "VoicePreview", Foreground = Ui.Cream, TextWrapping = TextWrapping.Wrap };
        var habit = new TextBlock { Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap };
        var options = new ComboBox { Name = "VoiceChoice", ItemsSource = Voices.Select(v => v.Name).ToArray(),
            HorizontalAlignment = HorizontalAlignment.Stretch, SelectedIndex = current == null ? Random.Shared.Next(Voices.Length) : Array.IndexOf(Voices, current) };
        var shuffle = new Button { Name = "VoiceShuffle", Content = "New personality" };
        var roll = new Button { Name = "VoiceRoll", Content = "Reroll line" };
        var take = new Button { Name = "VoiceUse", Content = "Use suggestion", Classes = { "gold" } };
        Voice Selected() => Voices[options.SelectedIndex];
        void Roll()
        {
            if (options.SelectedIndex < 0) return;
            habit.Text = Selected().Habit;
            preview.Text = Suggest(Selected(), command.Op == "shop", preview.Text ?? line.Text);
            take.IsEnabled = true;
        }
        options.SelectionChanged += (_, _) => Roll();
        shuffle.Click += (_, _) => options.SelectedIndex = (options.SelectedIndex + Random.Shared.Next(1, Voices.Length)) % Voices.Length;
        roll.Click += (_, _) => Roll();
        take.Click += (_, _) =>
        {
            line.Text = command.T = preview.Text;
            remember(Selected());
            take.IsEnabled = false;
        };
        Roll();
        group.Children.Add(options);
        group.Children.Add(habit);
        group.Children.Add(new WrapPanel { Children = { shuffle, roll } });
        group.Children.Add(new Border { Child = preview, Padding = new Thickness(10), Background = Ui.MapBack, CornerRadius = new CornerRadius(6) });
        group.Children.Add(take);
        return new Expander { Name = "VoicePanel", Header = "Generate dialogue", Content = group, HorizontalAlignment = HorizontalAlignment.Stretch };
    }

    private static bool UntouchedResident(ScriptEvent e) =>
        e.Name == "Resident" && e.Map?.StartsWith("room:") == true && e.Pages is [var p] &&
        p.Trigger == EventTrigger.Action && p.Sprite == (int)SpriteId.LostOldMan && !p.GameBehavior &&
        p.Commands is [var c] && (c.Op == "text" && c.T == "Welcome!" || c.Op == "shop" && string.IsNullOrEmpty(c.T));

    private void VillageVoices(List<ScriptEvent> matches)
    {
        if (_storyDraft != null || _storyView == null) return;
        var candidates = matches.Where(UntouchedResident).ToList();
        var used = _book.Events.Select(e => e.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var pool = new Queue<string>(VillageNames.Where(n => !used.Contains(n)).OrderBy(_ => Random.Shared.Next()));
        int serial = 0;
        string NextName()
        {
            if (pool.TryDequeue(out var n)) return n;
            string name;
            do { name = VillageNames[serial % VillageNames.Length] + " " + (2 + serial / VillageNames.Length); serial++; }
            while (!used.Add(name));
            return name;
        }
        var rows = new StackPanel { Spacing = 8 };
        var edits = new List<(CheckBox Include, Action Commit)>();
        var header = new TextBlock { Text = $"Give voices to {candidates.Count} default residents\n{matches.Count - candidates.Count} other visible NPCs left alone. Uncheck anyone to skip.",
            Foreground = Ui.Gold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) };
        var voices = Voices.OrderBy(_ => Random.Shared.Next()).ToArray();
        foreach (var e in candidates)
        {
            var page = e.Pages[0];
            var cmd = page.Commands[0];
            var voice = voices[edits.Count % voices.Length];
            string name = NextName();
            var include = new CheckBox { Content = $"{name}   /   {NpcHome(e)}", IsChecked = true };
            var suggestion = new TextBlock { Foreground = Ui.Cream, TextWrapping = TextWrapping.Wrap };
            var detail = new TextBlock { Foreground = Ui.Gold };
            var reroll = new Button { Content = "Reroll", HorizontalAlignment = HorizontalAlignment.Right };
            void Fill()
            {
                detail.Text = $"{voice.Name}  /  {NpcRole(e)}";
                suggestion.Text = Suggest(voice, cmd.Op == "shop", suggestion.Text);
            }
            Fill();
            reroll.Click += (_, _) =>
            {
                voice = Voices[(Array.IndexOf(Voices, voice) + Random.Shared.Next(1, Voices.Length)) % Voices.Length];
                Fill();
            };
            var row = new StackPanel { Spacing = 4, Children = { new DockPanel { Children = { Docked(reroll, Dock.Right), include } }, detail, suggestion } };
            rows.Children.Add(new Border { Background = Ui.Island, Padding = new Thickness(10), CornerRadius = new CornerRadius(8), Child = row });
            edits.Add((include, () => { e.Name = name; cmd.T = suggestion.Text; RememberVoice(page, voice); }));
        }
        var apply = new Button { Name = "VoiceBatchApply", Content = "Apply selected", Classes = { "gold" } };
        var cancel = new Button { Name = "VoiceBatchCancel", Content = "Cancel" };
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0,10,0,0), Children = { apply, cancel } };
        void Finish()
        {
            _pages.Children.Remove(_storyDraft);
            _storyDraft = null;
            _editorTab.IsEnabled = OverviewTab.IsEnabled = _storyTab.IsEnabled = true;
            ShowStory(_storyId);
        }
        cancel.Click += (_, _) => Finish();
        apply.Click += async (_, _) =>
        {
            var chosen = edits.Where(x => x.Include.IsChecked == true).ToArray();
            if (chosen.Length == 0) { Finish(); return; }
            _storyDraft.IsEnabled = false;
            var step = Begin("Generate NPC names and dialogue", new[] { "book" }, MapNode.None);
            foreach (var edit in chosen) edit.Commit();
            End(step);
            try { if (_open != null) await LoadEvents(_open); }
            finally { Finish(); }
        };
        _storyDraft = new Border { Background = Ui.Bg, Width = 404, HorizontalAlignment = HorizontalAlignment.Right, Padding = new Thickness(14),
            Child = new DockPanel { Children = { Docked(header, Dock.Top), Docked(footer, Dock.Bottom), new ScrollViewer { Content = rows } } } };
        _editorTab.IsEnabled = OverviewTab.IsEnabled = _storyTab.IsEnabled = _storyView.IsEnabled = false;
        _pages.Children.Add(_storyDraft);
    }
}
