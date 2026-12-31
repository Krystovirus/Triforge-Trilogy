using Avalonia;
using Triforge.Editor.Engine;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Keep the reference with the editor, including in standalone/offline builds.
    private sealed record Lesson(string Section, string Title, string Intro, params string[] Steps)
    {
        internal string CommandOp { get; init; }
    }
    private static readonly Lesson[] Lessons =
    [
        new("Start", "Your first map", "Start on a disposable project field. The practice prompts follow the editor as you work. They never press buttons for you.",
            "From Stamp choose Map → New map → Outside, or open an outside map in the map list. Use F5 for ground.",
            "Try Inspect in Stamp, draw a short path in Paint, place a house in Build, then preview a patch of Wilderness in Generate. Each chapter offers practice on your own map.",
            "If the tabs are disabled, turn on Tools → Paint and Generate workflows. Use Help → Guided tour for a tour of the Stamp screen."),
        new("Start", "Arrange your workspace", "Keep this guide open beside the editor. Ctrl+F1 brings it back to your current task. F1 opens the list of keys.",
            "Drag the tool panel heading across the middle of the editor or use Dock right / Dock left. Drag the divider beside the map to resize the panel. Double-click the divider to reset its width.",
            "In Stamp, drag the horizontal divider between tiles and maps. Press S to inspect, F4 to hide or show the inspector. Drag the inspector edge to resize it or choose Pop out for a separate window.",
            "Paint and Generate also offer Bar below. Pin favorite brushes in Paint. Use Tab to show or hide their settings. Return to Side panel for the full list.",
            "Help → Reset workspace layout restores the left dock and side panel. Your pins and map edits stay in place."),
        new("Start", "Move around the map", "The same controls stay above the map in all four workflows.",
            "Use − and + to zoom, F or Ctrl+0 to fit the map. Ctrl+1 through Ctrl+8 select exact zoom levels. The grid button or Ctrl+G toggles tile lines. Events always show the grid.",
            "In Stamp or Paint hold Space and drag to pan. Click the map to return keyboard focus after editing a setting.",
            "Use View → Interface size to change the size of the editor itself. This is separate from map zoom."),
        new("Stamp", "Inspect before editing", "Find out what a spot contains before choosing a tool. A single inspection click leaves the map intact.",
            "Choose Stamp and press S. Click a tile to see its actions and information. Drag to select a region instead.",
            "Press F7 for Events and select a door, character or chest. The inspector changes with the selection. Double-click to open the event editor.",
            "Press M for map details or F4 to hide the inspector. F5 goes back to ground."),
        new("Stamp", "Tiles, layers and sampling", "Stamp works directly on the selected layer. Each completed edit goes into the undo history.",
            "F5 selects the ground. F6 selects the upper layer where available, useful for roofs and arches. F7 selects events.",
            "Choose a tile in the palette, press B and drag. Shift-click extends a straight line. Right-drag a block on the map to sample it.",
            "To grow connected terrain from an existing patch, choose Terrain brush and right-drag a 3 × 3 or 5 × 3 sample. Drag over the map to extend it."),
        new("Paint", "Paint a path", "Open Paint with T on a field. The toolbar shows the selected brush and whether each stroke is direct or part of a draft.",
            "Choose Terrain → Path. Pick Freehand (B), Rectangle (R) or Ellipse (O). Use [ and ] to adjust stroke width when available.",
            "With Apply each stroke on, release to change the map and undo with Ctrl+Z. Turn it off before drawing to combine strokes in a preview.",
            "In a draft, right-drag to subtract, or undo one stroke. Enter applies. Esc leaves the tool and asks about unapplied work. In a text box, Esc first returns focus to the map."),
        new("Paint", "Hills, cliffs and ramps", "In Paint, choose Terrain and Hills & ramps. Start with Rectangle on a broad patch of open ground.",
            "Choose a level from 1 to 7. A single stroke makes a sheer cliff. Draw a smaller, higher shape inside it for each terrace. Leave two or three tiles between edges for a grassy shelf.",
            "For a quick mountain, choose Terraced hill and select the highest level. A 28 by 28 square can fit seven tiers. Smaller shapes make fewer.",
            "With Open ramp, drag from the base all the way onto the summit. Show ledges and crossings marks solid rock in red and ramps in gold. Flatten to ground restores the soil.",
            "In World Overview, paint Height or Mountain ridge. Enable Sheer sides for a continuous wall. Leave it off for stepped terrain."),
        new("Paint", "Biomes and vegetation", "Search the brush library for a material, or choose Nature to browse plants and regional ground.",
            "Try Grove for trees or Saplings, Ferns and Flowers for smaller details. Adjust density where offered. Start on walkable ground with space for the whole plant.",
            "Use the biome brush to pick a species or collection. On Dark World fields start with Classic. Extended offers alternate looks.",
            "Use Regions to blend ground across strokes. Check shores, ramps and doors before applying changes near paths."),
        new("Paint", "Repair a patch", "Adjust a small part of a landscape without rerolling the world.",
            "Choose Erase plants to remove vegetation. Use Reset ground for a larger repair and check the selected floor first.",
            "Try Blend on rough edges. Shuffle rearranges vegetation. Use Original to compare, then switch back to the preview to apply. Reroll and Previous are available for shuffling.",
            "If nothing changes, check which cells the tool can edit. Try a wider area and read the message above Apply. Protected cells may be skipped."),
        new("Build", "Place a building", "Build works on outside project fields. It selects the lower layer so you can place a footprint.",
            "Choose Buildings, then House or Shop. Move the pointer over open ground. Click for a standard building or drag for a custom footprint.",
            "Leave space at the entrance and avoid water, existing doors and blocked ground. Read the notice above Apply if placement fails.",
            "Inspect the roof, finish and height. Right-click to remove a placement from the draft. Apply when ready and try the doorway in Test play."),
        new("Build", "Pieces and crossings", "Use individual parts for custom architecture or place a crossing as a single feature.",
            "Open Pieces. Drag to draw a wall or roof, then add details. Right-drag to remove pieces from the draft.",
            "Under Buildings choose Bridge for a water crossing or Tunnel for a passage through high ground. Leave clear walkable land at each end.",
            "Apply and walk the route from both sides. Inspect the approaches as well as the crossing itself."),
        new("Generate", "Preview a landscape", "Pick a generator by how much of the project you want to change.",
            "Wilderness works inside a drawn shape. Choose Rectangle and drag on an outside field. Review the result and change the settings before applying.",
            "Terrain previews a whole field. Choose a preset and seed, then adjust terrain and detail. Lock the parts you want to keep before rerolling.",
            "Use Polish field for existing marked shores, paths or cliffs. It stays unavailable until there is compatible terrain on the field."),
        new("Generate", "Villages and encounters", "Add a settlement or place enemies in a selected area.",
            "Open Village on an editable field. Allow room for houses and doorsteps. Check the preview and the option for interiors before applying.",
            "Use Encounters to place enemies. Set the count above zero to populate the area. Review routes and keep spawn points clear.",
            "Return to Stamp and use Events to inspect individual residents or enemies. Test the map before saving."),
        new("Generate", "Worlds, dungeons and caves", "World creates connected outdoor maps. Dungeon and Cave make linked rooms.",
            "Choose World. Check which world is selected and whether the operation adds or replaces maps. Start small, change a setting and review the map boundaries and crossings in the preview.",
            "Record the seed and settings you like. Apply only after checking the target. A world change can affect several maps at once.",
            "For interiors, choose Dungeon or Cave. Review the entrance and route through the rooms. Check locks, enemies and treasure before creating them."),
        new("World", "Read World Overview", "See how your maps fit together and find gaps in travel routes.",
            "Choose a world. Fit World frames the whole layout. Zoom in and select a map to see its neighbors and connection warnings.",
            "Toggle names, boundaries, entrances and collision to check a crossing. Adjacent edges alone do not guarantee a walkable route.",
            "Double-click a map to open it. Check both ends of a connection and test the route in play."),
        new("Story", "Find original game interactions", "Explore all quests searches the whole world. Use the list above it to narrow the results to people, bosses, room puzzles, treasure, doors, text or story state.",
            "Scripts have editable commands. Game entries are references to the loaded game. Some share a sprite, a gift or a line of text. Check the location and the notes before changing a shared resource.",
            "Select a game entry to highlight its location. Follow related scenes or nearby entrances below. Use Edit on map for props and chests, or select a line to edit its shared wording. A table assignment alone does not prove a sign or tile is present.",
            "A chest, a dungeon completion flag or a switch can be checked from a different map. Choose Place a new conditional event, select the destination map and click a free tile. Write dialogue and apply. This checks state when the event runs. Opening the chest by itself does not start it."),
        new("Story", "Plan a story across maps", "Story Overview opens on your map. The menu above the picture finds maps by name, folder or ID, even places without events.",
            "Check several locations and choose Show selected, or use Whole world. The list stays in scope. The graph also includes events linked directly to those places. Focus links isolates one event.",
            "On map lists the objects and exits. Click a tile to add an event. Drag a custom pin or a card onto a tile to move it. For a different destination, choose Whole world, then open the destination from the map menu and drag the source card there. Undo restores its map and coordinates.",
            "Drag a card to empty graph space to rearrange it for this session. Arrange resets the layout. Drag a card onto another card to review a connection from page 1. Use Connect to pick a different source page.",
            "Append call runs commands here. Enable page after adds a saved switch so the destination page can run there. Original scenes stay at their native locations and can unlock a custom page. Try conditions previews which page wins under your assumptions."),
        new("Story", "Events and connections", "Start with a place on the map or look for an existing event in Story Overview.",
            "In Stamp press F7 and select an event. Open Story Overview to follow related events, switches and conditions.",
            "Select a card and read the trigger, requirements and actions. A shared switch can relate two cards without making one call the other.",
            "Check common events under Tools. For uncommon actions, inspect the original commands before changing a scene."),
        new("Story", "Puzzles and doors", "Open a room, then Story Overview → Puzzles to inspect how environmental objects interact.",
            "Look for torches, switches and blocks. Identify the input and the door it should affect. Check each group separately when a room has multiple puzzles.",
            "Test the unsolved state, solve just one group and confirm only its intended door changes. For persistent puzzles, save in play and revisit the room."),
        new("Story", "Read event thumbnails", "The large picture shows the actor, a map location or a command symbol for shared events. The small colored badge shows what starts that page.",
            "Look for footprints for player touch, an arrow through a door for map entry, a speech bubble for Action and a sword for a hit. Type a trigger name into the event search field to narrow the list.",
            "Select an event. Each page has its own picture and trigger. The last page whose conditions are met runs. Drag a divider to widen either side. Double-click a divider to reset both panels."),
        new("Story", "Test a puzzle", "Make a group from a room’s torches, floor switches or movable blocks. Choose its shutter or key door and how many inputs must be active.",
            "Select Blocks can hold floor switches to let a block count. Leave it off for a switch only Link can hold. Objects at the same coordinates on different floors are independent.",
            "In the group graph choose Test this room. The game opens a temporary copy with a lamp, magic and keys. Watch the inputs here, then check the door. A solved lock still needs its key.",
            "Stop the test and start a new one after edits. Each test begins with fresh saves. To check remembered solutions across sessions, play the project with the same save slot."),
        new("Story", "Enemy traits", "Open Database, choose Enemies, then duplicate one into Enemy Studio. Scroll to Traits under Stats and drops.",
            "Try Charging and Fire together. The summary shows how the traits multiply the base numbers. Huge and Tiny replace each other. Clear traits leaves stats and palettes alone.",
            "Place your variant on a map and test the encounter in game. The comparison shows the base artwork. Tints and abilities take effect in play."),
        new("Story", "People and enemies", "Use the inspector to find an individual character. Use the database to review shared definitions.",
            "In Events select a villager or shopkeeper. Open NPC Studio from the available actions or Story Overview. Check the dialogue, personality and shop inventory.",
            "Open Database with F8 to review characters and enemy variants. Preview palettes, stats and drops. Check whether the edit affects a shared character before saving.",
            "Use Resources to trace pictures and sounds. Tools also contains Game texts, Switches and Variables."),
        new("Finish", "Keep or undo your work", "A preview, an applied map edit and a saved project are three different stages.",
            "When switching tabs with an active draft, keep editing to stay put. Apply & switch commits the preview when it is valid. Discard & switch drops only the pending preview.",
            "In Stamp use Ctrl+Z to undo or Ctrl+Y to redo. In draft mode undo first affects the current strokes. Direct strokes already changed the map.",
            "Ctrl+S saves applied edits. For a separate copy, use Save as in Stamp. Check Tools → What I changed before sharing."),
        new("Finish", "Test your adventure", "Use a short walk to verify more than the artwork.",
            "In Stamp choose Events and right-click to set the start on your own map. The gold star marks the starting spot.",
            "F9 runs Test play with applied edits, including unsaved changes. Walk up ramps, pass under roofs and try both directions of each door.",
            "Use Tools → Check my game to look for issues. Save the project separately after playtesting.")
    ];

    private static readonly Lesson[] CampaignLessons = [
        new("Campaign", "Build your campaign on the map", "Choose a map, then Events (F7). The map stays at the center of event authoring.",
            "Double-click an empty tile to create an event. Double-click an existing event to edit its pages, appearance, conditions and commands.",
            "Each page describes one state of the event. The last page whose conditions are met is active. A trigger says when that page's commands run.",
            "Apply the event, save the project and use Test play to check it in game."),
        new("Campaign", "Track progress across maps", "Campaign holds progress flags, variables, shared events and a searchable index of event states.",
            "Add a progress flag such as Found the key. In a map event, use Control switches to turn it on. Another map's event page can require that flag.",
            "Use a variable for a changing number, such as reputation. Select it in Campaign to see where events read or write it.",
            "Use an event's self switches A–D for changes that belong only to that event, such as a chest that has already opened. Event states shows those page conditions.",
            "Campaign lists the definitions used by your game. Their values change during play."),
        new("Campaign", "Reuse shared events", "A shared event holds commands that many map events can call.",
            "Open Campaign → Shared events → Manage shared events. Choose New, give it a name and add commands.",
            "Use Call common event from any map event to run that sequence. Choose an autorun or parallel trigger only when it should run while a switch is on."),
        new("Campaign", "Characters and enemies", "Place an event on the map and edit its appearance, movement and command list.",
            "Use the event's own movement for a scripted character, or game behavior for the selected native enemy. Test the result in game.",
            "Database (F8) contains shared character and enemy definitions. Check whether a change should affect this event or a shared definition."),
        new("Campaign", "Puzzles and doors", "Rooms can keep their existing puzzle groups while you build campaign events on the map.",
            "Open a room and use its puzzle controls to choose torches, switches, blocks and the door they affect.",
            "Test each group separately. Use a campaign switch when a solved puzzle should enable an event on another map.")
    ];
    private IEnumerable<Lesson> GuideLessons => FullGuide(LegacyStoryEnabled);

    internal Window GuideWindow;
    private Action<string> _guideTopic;

    private void OpenGuide()
    {
        var topic = _campaignView != null ? "Campaign" : _storyView != null ? "Story" : _overview != null ? "World" :
            EventsOn && !LegacyStoryEnabled ? "Events" :
            GenerateMode.IsChecked == true ? "Generate" : BuildMode.IsChecked == true ? "Build" :
            PaintMode.IsChecked == true ? "Paint" : "Stamp";
        if (GuideWindow != null) { _guideTopic(topic); GuideWindow.Activate(); return; }

        var search = new TextBox { Name = "GuideSearch", PlaceholderText = "Search the guide…", Margin = new Thickness(8) };
        AutomationProperties.SetName(search,"Search the editor guide");
        var results = new TextBlock { Name = "GuideResults", Foreground = Ui.Muted, FontSize = 12, Margin = new Thickness(10,0,10,6), TextWrapping = TextWrapping.Wrap };
        var chapters = new StackPanel { Spacing = 3, Margin = new Thickness(8,0,8,10) };
        var index = new ScrollViewer { Content = chapters, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var sidebarHead = new StackPanel { Children = { search, results } };
        var side = new DockPanel { Width = 270, Background = Ui.Island, Children = { Docked(sidebarHead,Dock.Top), index } };
        var page = new StackPanel { Spacing = 14, Margin = new Thickness(24,20) };
        var reading = new ScrollViewer { Content = page, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var window = GuideWindow = new Window
        {
            Title = "GD Editor guide", Width = 1000, Height = 760, MinWidth = 640, MinHeight = 420,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Content = new DockPanel { Background = Ui.Bg, Children = { Docked(side,Dock.Left),reading } }
        };
        var links = new Dictionary<Lesson,ToggleButton>();
        IBrush Tint(string section) => section switch
        {
            "Stamp" => _modeColors[StampMode], "Paint" => _modeColors[PaintMode],
            "Build" => _modeColors[BuildMode], "Generate" => _modeColors[GenerateMode], _ => Ui.Gold
        };
        TextBlock Text(string value,double size = 15) => new() { Text = value, FontSize = size, TextWrapping = TextWrapping.Wrap };
        void Read(Lesson lesson)
        {
            page.Children.Clear();
            reading.Offset = default;
            if (lesson == null)
            {
                page.Children.Add(Text("No matching pages. Try fewer words, or clear the search to browse every chapter."));
                return;
            }
            foreach (var (item,b) in links) b.IsChecked = item == lesson;
            var section = Text(lesson.Section.ToUpperInvariant(),13);
            section.Foreground = Tint(lesson.Section);
            page.Children.Add(section);
            var heading = Text(lesson.Title,23);
            heading.Name = "GuideTitle";
            heading.FontWeight = FontWeight.Bold;
            page.Children.Add(heading);
            page.Children.Add(Text(lesson.Intro));
            int n = 0;
            foreach (var step in lesson.Steps)
            {
                var number = Text((++n).ToString());
                number.Foreground = section.Foreground;
                number.Width = 26;
                page.Children.Add(new DockPanel { Children = { Docked(number,Dock.Left),Text(step) } });
            }
            var actions = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
            if (lesson.Section is "Stamp" or "Paint" or "Build" or "Generate" && lesson == Lessons.First(x=>x.Section==lesson.Section))
            {
                var practice = new Button { Name = "PracticeLesson", Content = "Practice " + lesson.Section, Classes = { "gold" } };
                practice.Click += (_,_) =>
                {
                    window.Close();
                    ShowEditor();
                    StartPractice(lesson.Section);
                };
                actions.Children.Add(practice);
                page.Children.Add(Text("Practice uses your current map. Only your own edits change it.",13));
            }
            if (lesson.Title is "Test a puzzle" or "Puzzles and doors" or "Read event thumbnails" or "Plan a story across maps" or "Enemy traits")
            {
                bool enemies = lesson.Title == "Enemy traits", puzzles = lesson.Title is "Test a puzzle" or "Puzzles and doors";
                var go = new Button { Content = enemies ? "Open Database" : puzzles ? "Open Puzzles" : "Open Story Overview", Classes = { "gold" } };
                go.Click += (_,_) =>
                {
                    if (enemies) { window.Close(); _ = EditDatabase(); return; }
                    if (puzzles && _open?.Kind == MapKind.Room) _puzzleRoom = _open.Id;
                    ShowStory(_storyId,puzzles);
                };
                actions.Children.Add(go);
            }
            var keys = new Button { Content = "Keyboard shortcuts" };
            if (lesson.Section is "Events" or "Campaign" or "Testing" || lesson.CommandOp != null)
            {
                var go = new Button { Name = "GuideMapEvents", Content = "Map events", Classes = { "gold" } };
                go.Click += (_, _) => { window.Close(); CampaignAction = EnterMapEvents(); };
                actions.Children.Add(go);
                var globals = new Button { Name = "GuideCampaignGlobals", Content = "Campaign globals" };
                globals.Click += (_, _) => { window.Close(); ShowCampaign(); };
                actions.Children.Add(globals);
            }
            if (lesson.Section is "Enemies" or "Attacks" or "Art" or "Database")
            {
                var database = new Button { Name = "GuideOpenDatabase", Content = "Open Database", Classes = { "gold" } };
                database.Click += (_, _) => { window.Close(); _ = EditDatabase(); };
                actions.Children.Add(database);
            }
            keys.Click += (_,_) => ShowKeys();
            actions.Children.Add(keys);
            page.Children.Add(actions);
        }
        void Browse(string selected)
        {
            var words = (search.Text ?? "").Split(' ',StringSplitOptions.RemoveEmptyEntries);
            links.Clear();
            chapters.Children.Clear();
            string section = null;
            foreach (var item in GuideLessons)
            {
                string body = $"{item.Section} {item.Title} {item.Intro} {string.Join(" ",item.Steps)}";
                if (!words.All(word=>body.Contains(word,StringComparison.OrdinalIgnoreCase))) continue;
                if (section != item.Section)
                {
                    section = item.Section;
                    var label = Text(section,13);
                    label.Margin = new Thickness(6,10,0,3);
                    label.Foreground = Tint(section);
                    chapters.Children.Add(label);
                }
                var link = new ToggleButton { Content = Text(item.Title,13), HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(7,6) };
                link.Click += (_,_) => Read(item);
                chapters.Children.Add(link);
                links.Add(item,link);
            }
            results.Text = words.Length == 0 ? $"{links.Count} topics · Ctrl+F to search" : $"{links.Count} matching topics";
            string query = (search.Text ?? "").Trim();
            var target = links.Keys.FirstOrDefault(x=>x.Section==selected)
                ?? (query.Length > 0 ? links.Keys.FirstOrDefault(x=>x.Title.Equals(query,StringComparison.OrdinalIgnoreCase)) : null)
                ?? links.Keys.FirstOrDefault();
            Read(target);
            index.Offset = default;
            if (target != null && selected != null)
            {
                var link = links[target];
                Avalonia.Threading.Dispatcher.UIThread.Post(() => link.BringIntoView(), Avalonia.Threading.DispatcherPriority.Loaded);
            }
        }
        _guideTopic = s => { search.Text = ""; Browse(s); };
        search.TextChanging += (_,_) => Browse(null);
        window.KeyDown += (_,e) =>
        {
            if (e.Key == Key.Escape) { window.Close(); e.Handled = true; }
            if (e.Key == Key.F && e.KeyModifiers.AsCtrl() == KeyModifiers.Control) { search.Focus(); search.SelectAll(); e.Handled = true; }
        };
        window.Closed += (_,_) => { GuideWindow = null; _guideTopic = null; };
        TitleChrome.Dialog(window);
        FitGenerator(window);
        window.Show(this);
        Browse(topic);
    }
}
