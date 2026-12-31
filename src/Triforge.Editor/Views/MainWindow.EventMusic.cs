using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static bool IsEventMusic(string op) => op is "music" or "musicfile";

    private async Task<bool> EditEventMusic(Window owner, EventCommand command)
    {
        var picker = new EventMusicPicker(this, command);
        var window = new EventWindow("Change music", "Choose the music this event will play.", picker.Show, 1);
        if (TestCommandWindow != null) TestCommandWindow(window); else await window.ShowDialog(owner);
        if (window.Ok) picker.Apply(command, owner);
        return window.Ok;
    }

    private sealed class EventMusicPicker
    {
        private const string Formats = ".ogg|.mp3|.wav";
        private enum Group { All, Tracks, Files, Playback }
        private sealed record Entry(Group Group, string Name, string Detail, string Op, int Value, string File = "", string AudioPath = null, double Volume = 1);

        private readonly MainWindow _owner;
        private readonly List<Entry> _entries = new();
        private readonly Dictionary<string, byte[]> _imports = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _usedFiles = new(StringComparer.OrdinalIgnoreCase);
        private readonly Entry _initial;
        private Entry _selected;
        private Group _group;

        internal EventMusicPicker(MainWindow owner, EventCommand command)
        {
            _owner = owner;
            var tracks = DatabaseWindow.Tracks.ToDictionary(t => t.Id, t => t.Name);
            var overrides = TrackFiles(owner);
            foreach (var id in overrides.Keys.Where(id => id is > 0 and < 0xf0)) tracks.TryAdd(id, $"Track {id}");
            foreach (var (id, name) in tracks.OrderBy(t => t.Key))
            {
                if (overrides.TryGetValue(id, out var replacement))
                {
                    _usedFiles.Add($"{id:X2}{Path.GetExtension(replacement.File)}");
                    _entries.Add(new(Group.Tracks, name, "Replacement · " + Path.GetFileName(replacement.File), "music", id,
                        AudioPath: replacement.File, Volume: replacement.Volume));
                }
                else _entries.Add(new(Group.Tracks, name, $"Game track {id}", "music", id));
            }
            foreach (var file in owner.EventFileNames("music", Formats)) AddFile(file);
            int value = command.Arg(0);
            _entries.Add(new(Group.Playback, "Fade out game music", "Fade the game soundtrack", "music", value == (int)MusicTrack.FadeOut ? value : -1));
            _entries.Add(new(Group.Playback, "Return to game music", "End the project file override", "musicfile", 1));
            _entries.Add(new(Group.Playback, "Half game music volume", "Lower volume", "music", (int)MusicTrack.LowerVolume));
            _entries.Add(new(Group.Playback, "Full game music volume", "Restore volume", "music", (int)MusicTrack.FullVolume));
            _entries.Add(new(Group.Playback, "Keep current music", "Same track", "music", (int)MusicTrack.Same));
            _entries.Add(new(Group.Playback, "No music request", "Track 0", "music", 0));
            if (command.Op == "musicfile" && value == 0)
            {
                _selected = _entries.FirstOrDefault(e => e.Group == Group.Files && string.Equals(e.File, command.T, StringComparison.OrdinalIgnoreCase));
                if (_selected == null && !string.IsNullOrEmpty(command.T)) _selected = AddFile(command.T, missing: true);
                _group = Group.Files;
            }
            else
            {
                _selected = _entries.FirstOrDefault(e => e.Op == command.Op && e.Value == value);
                if (_selected == null)
                {
                    _selected = new(Group.Playback, $"Saved {command.Op} value {value}", "Existing command", command.Op, value, command.T ?? "");
                    if (command.Op == "music" && value is > 0 and < 0xf0)
                        _selected = new(Group.Tracks, $"Track {value}", "Music pack track", "music", value);
                    _entries.Add(_selected);
                }
                _group = _selected.Group == Group.Playback ? Group.Playback : Group.All;
            }
            _initial = _selected;
        }

        private static Dictionary<int, (string File, double Volume)> TrackFiles(MainWindow owner)
        {
            if (owner._sprites is { } model)
                return model.Music.ToDictionary(p => p.Key, p => (p.Value.File, model.More.MusicVolumes.GetValueOrDefault(p.Key, 100) / 100.0));
            var result = new Dictionary<int, (string, double)>();
            foreach (var (key, data) in GameDatabase.Read(owner.DataPath).Music ?? new())
                if (int.TryParse(key, out int id) && !string.IsNullOrEmpty(data?.File))
                    result[id] = (Path.Combine(owner.DataFolder, GameDatabase.PicturesFolder, data.File), (data.Volume ?? 100) / 100.0);
            return result;
        }

        private Entry AddFile(string file, bool missing = false)
        {
            var entry = new Entry(Group.Files, file, missing ? "Missing project file" : "Project file", "musicfile", 0, file,
                Path.Combine(_owner.DataFolder, GameDatabase.PicturesFolder, "music", Path.GetFileName(file)));
            _entries.Add(entry);
            _usedFiles.Add(file);
            return entry;
        }

        internal void Apply(EventCommand target, Window owner)
        {
            if (_selected == null || ReferenceEquals(_selected, _initial)) return;
            target.Op = _selected.Op;
            target.N = [_selected.Value];
            target.T = _selected.File;
            if (_selected.Group != Group.Files || !_imports.TryGetValue(_selected.File, out var bytes)) return;
            string key = "music/" + _selected.File;
            _owner.EventFiles[key] = bytes;
            // Test draft needs the new file immediately. Discard it if its enclosing
            // event editor is cancelled before the author uses Apply or Done.
            if (owner is EventWindow editor)
            {
                bool applied = false;
                if (editor.Apply != null) editor.Apply += () => applied = true;
                editor.Closed += (_, _) =>
                {
                    if (!editor.Ok && !applied && _owner.EventFiles.TryGetValue(key, out var current) && ReferenceEquals(current, bytes))
                        _owner.EventFiles.Remove(key);
                };
            }
        }

        internal void Show(EventWindow window)
        {
            var page = window.Page("Music library");
            var search = new TextBox { Name = "EventMusicSearch", Watermark = "Search by track or file name" };
            var group = new ComboBox { Name = "EventMusicSource", ItemsSource = new[] { "All music", "Game tracks", "Project files", "Playback actions" }, SelectedIndex = (int)_group, MinWidth = 145 };
            var filters = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(group, Dock.Right); group.Margin = new Thickness(8, 0, 0, 0);
            filters.Children.Add(group); filters.Children.Add(search); page.Children.Add(filters);
            var list = new ListBox { Name = "EventMusicList", Height = 270, FontSize = 14 };
            page.Children.Add(list);
            var summary = EventWindow.Note(""); summary.Name = "EventMusicSelection";
            var note = EventWindow.Note(""); note.Name = "EventMusicStatus";
            int generation = 0;
            bool ownsPreview = false;
            void Stop()
            {
                generation++;
                if (ownsPreview) SoundPreview.Stop();
                ownsPreview = false;
            }
            var listen = EventWindow.Action("Listen", async () =>
            {
                Stop();
                int request = generation;
                var selected = _selected;
                if (selected == null) return;
                ownsPreview = true;
                try
                {
                    var samples = await Preview(selected);
                    if (request != generation) return;
                    if (samples is { Length: > 0 }) { SoundPreview.Play(samples); note.Text = "Playing preview"; }
                    else note.Text = "Audio preview unavailable for this selection.";
                }
                catch (Exception ex) { if (request == generation) note.Text = "Could not preview music. " + ex.Message; }
            }, "Preview up to 20 seconds of the selected track or file");
            listen.Name = "EventMusicListen";
            var stop = EventWindow.Action("Stop", () => { Stop(); note.Text = ""; });
            stop.Name = "EventMusicStop";
            bool importing = false;
            var import = EventWindow.Action("Import music…", async () =>
            {
                if (importing) return;
                importing = true;
                try
                {
                    var path = await _owner.PickEventFilePath(window, "Import music", Formats);
                    if (path == null) return;
                    if (!Formats.Split('|').Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                    {
                        note.Text = "Choose an OGG, MP3 or WAV file.";
                        return;
                    }
                    note.Text = $"Importing {Path.GetFileName(path)}…";
                    byte[] bytes = await File.ReadAllBytesAsync(path);
                    var name = Path.GetFileName(path);
                    int suffix = 2;
                    while (_usedFiles.Contains(name)) name = $"{Path.GetFileNameWithoutExtension(path)} ({suffix++}){Path.GetExtension(path)}";
                    _imports[name] = bytes;
                    _selected = AddFile(name); _group = Group.Files;
                    search.Text = ""; group.SelectedIndex = (int)_group; Fill();
                }
                catch (Exception ex) { note.Text = "Could not import music. " + ex.Message; }
                finally { importing = false; }
            }, "Choose an OGG, MP3 or WAV to keep with this project");
            import.Name = "EventMusicImport";
            page.Children.Add(EventWindow.Buttons(listen, stop, import));
            page.Children.Add(summary); page.Children.Add(note);

            void Describe()
            {
                summary.Text = _selected == null ? "Choose a track or import a music file."
                    : _selected.Group == Group.Files ? $"Selected · {_selected.Name}\nLoops until a Return to game music command."
                    : $"Selected · {_selected.Name}";
                listen.IsEnabled = list.SelectedItem != null && _selected != null && CanPreview(_selected);
            }
            bool filling = false;
            void Fill()
            {
                Stop(); filling = true;
                string query = (search.Text ?? "").Trim();
                list.Items.Clear();
                foreach (var entry in _entries.Where(e => (_group == Group.All || e.Group == _group) &&
                    (e.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || e.Detail.Contains(query, StringComparison.OrdinalIgnoreCase))))
                {
                    var info = new TextBlock { Text = entry.Detail, FontSize = 12.5, Opacity = .85, MaxWidth = 230,
                        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
                    var row = new DockPanel(); DockPanel.SetDock(info, Dock.Right); row.Children.Add(info);
                    row.Children.Add(new TextBlock { Text = entry.Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                    var item = new ListBoxItem { Tag = entry, Content = row, Padding = new Thickness(8, 4), HorizontalContentAlignment = HorizontalAlignment.Stretch };
                    Avalonia.Automation.AutomationProperties.SetName(item, entry.Name);
                    list.Items.Add(item);
                    if (entry == _selected) list.SelectedItem = item;
                }
                filling = false;
                if (list.SelectedItem != null) list.ScrollIntoView(list.SelectedItem);
                note.Text = list.ItemCount == 0 ? (_group == Group.Files && query.Length == 0 ? "Use Import music to add the first project file." : "No matching music.") : "";
                Describe();
            }
            list.SelectionChanged += (_, _) =>
            {
                if (filling || list.SelectedItem is not ListBoxItem { Tag: Entry selected }) return;
                Stop(); note.Text = ""; _selected = selected; Describe();
            };
            group.SelectionChanged += (_, _) => { _group = (Group)group.SelectedIndex; Fill(); };
            search.TextChanged += (_, _) => Fill();
            search.KeyDown += (_, e) =>
            {
                if (e.Key is not (Key.Down or Key.Enter)) return;
                if (list.ItemCount > 0) { list.SelectedIndex = 0; list.Focus(); }
                e.Handled = true;
            };
            page.DetachedFromVisualTree += (_, _) => Stop();
            window.OkCheck = () => importing ? "Wait for the music file to finish importing."
                : _selected == null ? "Choose a track, project file, or playback action." : null;
            Fill();
        }

        private bool CanPreview(Entry entry) => entry.Group switch
        {
            Group.Files => _imports.ContainsKey(entry.File) || _owner.EventFiles.ContainsKey("music/" + entry.File) || File.Exists(entry.AudioPath),
            Group.Tracks => entry.AudioPath != null ? File.Exists(entry.AudioPath) : Enum.IsDefined((MusicTrack)entry.Value),
            _ => false
        };

        private async Task<short[]> Preview(Entry entry)
        {
            if (entry.Group == Group.Files && (_imports.TryGetValue(entry.File, out var data) || _owner.EventFiles.TryGetValue("music/" + entry.File, out data)))
            {
                string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + Path.GetExtension(entry.File));
                try { await File.WriteAllBytesAsync(path, data); return await SoundPreview.MakeFile(path, 20, 1); }
                finally { File.Delete(path); }
            }
            return entry.AudioPath != null ? await SoundPreview.MakeFile(entry.AudioPath, 20, entry.Volume)
                : await SoundPreview.Make(true, entry.Value, 20);
        }
    }
}
