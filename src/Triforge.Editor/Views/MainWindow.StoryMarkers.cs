using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal bool ShowStoryOnWorld(int id)
    {
        if (!_book.Events.Any(e => e.Id == id && e.Map?.StartsWith("room:") == false)) return false;
        ShowOverview();
        return _overview?.FocusStory(id) == true;
    }

    internal sealed partial class OverviewPanel
    {
        internal readonly CheckBox StoryLayer = new() { Content = "Events", Margin = new Thickness(8, 0) };

        private void AddStoryLayer(WrapPanel bar)
        {
            ToolTip.SetTip(StoryLayer, "Show map events. Select a violet dot to inspect or edit it.");
            bar.Children.Add(StoryLayer);
            View.OpenStory = id => {
                if (View.FocusedStory?.Id != id) { FocusStory(id); return; }
                if (LegacyStoryEnabled) _owner.ShowStory(id);
                else _owner.CampaignAction = _owner.EditCampaignEvent(id);
            };
            StoryLayer.IsCheckedChanged += (_, _) =>
            {
                View.ShowStories = StoryLayer.IsChecked == true;
                View.StoryLinks = View.ShowStories ? _owner.StoryEdges() : [];
                View.InvalidateVisual();
                if (View.World != null) Inspect();
            };
        }

        internal bool FocusStory(int id)
        {
            for (int i = 0; i < _worlds.Count; i++)
            foreach (var m in _worlds[i].Maps)
            {
                var ev = m.Stories.FirstOrDefault(e => e.Id == id);
                if (ev == null) continue;
                Picker.SelectedIndex = i;
                StoryLayer.IsChecked = true;
                _owner._storyId = id;
                View.CenterStory(m, ev);
                return true;
            }
            return false;
        }

        private void InspectStories(Sheet m, Action<string> heading)
        {
            if (View.FocusedStory is { } selected && m.Stories.Contains(selected))
            {
                _details.Children.Add(ActionButton("Edit event", () => _owner.CampaignAction = _owner.EditCampaignEvent(selected.Id)));
                _details.Children.Add(ActionButton("Find on map", () => _owner.CampaignAction = _owner.LocateStory(selected.Id)));
                if (LegacyStoryEnabled)
                    _details.Children.Add(_owner.StoryInspector(selected, View.StoryLinks,
                        id => { if (!FocusStory(id)) _owner.ShowStory(id); },
                        () => _ = _owner.EditStory(selected.Id), () => _ = _owner.LocateStory(selected.Id)));
            }
            heading($"Story events ({m.Stories.Count})");
            if (m.Stories.Count == 0) _details.Children.Add(Note("No events on this map."));
            else _details.Children.Add(Note("Select an event, then edit its pages or find it on the map."));
            foreach (var e in m.Stories.OrderByDescending(e => e == View.FocusedStory).ThenBy(e => e.Id))
            {
                string name = string.IsNullOrWhiteSpace(e.Name) ? "Event" : e.Name;
                var button = ActionButton("", () => View.OpenStory(e.Id));
                button.Content = new TextBlock { Text = $"#{e.Id}  {name}", TextWrapping = TextWrapping.Wrap };
                if (e == View.FocusedStory) button.Classes.Add("gold");
                ToolTip.SetTip(button, $"Tile ({e.X}, {e.Y})");
                _details.Children.Add(button);
            }
        }
    }

    internal sealed partial class Mosaic
    {
        internal List<(int From, int To, string Label)> StoryLinks = [];
        internal bool ShowStories;
        internal Action<int> OpenStory;
        internal ScriptEvent FocusedStory;
        private ScriptEvent _storyPress;
        private Sheet _pendingStoryMap;

        internal void CenterStory(Sheet m, ScriptEvent ev)
        {
            FocusedStory = ev;
            _pendingStoryMap = m;
            Select(m, false);
            CenterPendingStory();
        }

        private void CenterPendingStory()
        {
            if (_pendingStoryMap is not {} m || Bounds.Width < 40 || Bounds.Height < 40) return;
            _pendingStoryMap = null;
            if (World == null || !World.Maps.Contains(m) || Selected != m) return;
            _fit = false;
            Scale = Math.Max(Scale, 12);
            Offset += new Point(Bounds.Width / 2, Bounds.Height / 2) - MarkerPoint(m, FocusedStory);
            InvalidateVisual();
        }

        private Point MarkerPoint(Sheet m, ScriptEvent e) =>
            new((m.Box.X + e.X + .5) * Scale + Offset.X, (m.Box.Y + e.Y + .5) * Scale + Offset.Y);

        internal ScriptEvent StoryAt(Point p)
        {
            if (World == null || !ShowStories) return null;
            ScriptEvent nearest = null;
            double best = 8;
            foreach (var m in World.Maps)
            foreach (var ev in m.Stories)
            {
                double distance = ((Vector)(MarkerPoint(m, ev) - p)).Length;
                if (distance > best || distance == best && nearest == FocusedStory && nearest != null) continue;
                best = distance;
                nearest = ev;
            }
            return nearest;
        }

        private void DrawStories(DrawingContext dc)
        {
            if (FocusedStory is { } focus)
            {
                var points = new Dictionary<int, Point>();
                foreach (var sheet in World.Maps)
                foreach (var story in sheet.Stories) points[story.Id] = MarkerPoint(sheet, story);
                foreach (var edge in StoryLinks)
                {
                    if (edge.From != focus.Id && edge.To != focus.Id) continue;
                    if (!points.TryGetValue(edge.From, out var a) || !points.TryGetValue(edge.To, out var b)) continue;
                    var delta = (Vector)(b - a);
                    if (delta.Length < 20) continue;
                    var pen = new Pen(edge.From == focus.Id ? Ui.Gold : Ui.Ok, 2);
                    var dir = delta / delta.Length;
                    var side = new Vector(-dir.Y, dir.X) * 5;
                    var tip = b - dir * 9;
                    dc.DrawLine(pen, a, tip);
                    dc.DrawLine(pen, tip, tip - dir * 8 + side);
                    dc.DrawLine(pen, tip, tip - dir * 8 - side);
                }
            }
            var outline = new Pen(Ui.Page, 1.5);
            foreach (var m in World.Maps)
            foreach (var ev in m.Stories)
            {
                var p = MarkerPoint(m, ev);
                dc.DrawEllipse(Brushes.Violet, outline, p, 5, 5);
                if (ev == FocusedStory) dc.DrawEllipse(null, new Pen(Ui.Gold, 2), p, 9, 9);
            }
        }
    }
}
