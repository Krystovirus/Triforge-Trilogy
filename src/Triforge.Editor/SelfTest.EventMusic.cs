using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EventMusicTest(MainWindow w, string folder, Action<string> log)
    {
        var failed = new List<string>();
        int passed = 0;
        void Check(bool ok, string what)
        {
            log((ok ? "PASS" : "FAIL") + " Event music · " + what);
            if (ok) passed++; else failed.Add(what);
        }
        static T Control<T>(EventWindow win, string name) where T : Control => win.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        void Settle() => Pump(Task.Delay(65));
        void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        List<ListBoxItem> Rows(EventWindow win) => Control<ListBox>(win, "EventMusicList").Items.OfType<ListBoxItem>().ToList();
        string Label(ListBoxItem row) => AutomationProperties.GetName(row);
        bool ListenMatches(EventWindow win, short[] expected)
        {
            var previous = SoundPreview.Last;
            Click(Control<Button>(win, "EventMusicListen"));
            for (int i = 0; i < 60 && ReferenceEquals(previous, SoundPreview.Last); i++) Settle();
            return SoundPreview.Last != null && !ReferenceEquals(previous, SoundPreview.Last) && SoundPreview.Last.SequenceEqual(expected);
        }
        void Select(EventWindow win, string name)
        {
            var list = Control<ListBox>(win, "EventMusicList");
            list.SelectedItem = Rows(win).Single(r => string.Equals(Label(r), name, StringComparison.OrdinalIgnoreCase)); Settle();
        }
        void Filter(EventWindow win, int source, string words = "")
        {
            Control<ComboBox>(win, "EventMusicSource").SelectedIndex = source;
            Control<TextBox>(win, "EventMusicSearch").Text = words; Settle();
        }
        bool Edit(EventCommand command, Action<EventWindow> change, bool keep = true)
        {
            w.TestCommandWindow = win => { win.Show(); Settle(); change(win); if (keep) win.TestOk(); else win.TestCancel(); };
            try { var task = w.EditCommand(w, command, null); Pump(task); return task.Result; }
            finally { w.TestCommandWindow = null; }
        }

        var fixture = Path.Combine(folder, "event-music");
        Directory.CreateDirectory(fixture);
        var file = Path.Combine(fixture, "Evening rain.wav");
        var pulse = new short[640]; pulse[160] = pulse[161] = 12000;
        SoundPreview.Wav(file, pulse);
        var decoded = Triforge.ZeldaGame.Audio.DecodeFile(file, 32000);
        Check(decoded is { Length: > 0 } && decoded.Max() > 11000, "the diagnostic audio file decodes with an audible pulse");
        var halfVolume = decoded.Select(sample => (short)(sample / 2)).ToArray();
        var bytes = File.ReadAllBytes(file);
        const string relative = "music/Evening rain.wav";
        w.TestDatabaseWindow = win => win.Accept();
        try { Pump(w.EditDatabase()); } finally { w.TestDatabaseWindow = null; }
        var model = w.SpritesModel;
        var originalModel = model.Snapshot();
        bool silent = SoundPreview.Silent;
        SoundPreview.Silent = true;
        string map = w.EmptyProject ? EventBook.FieldKey(1) : EventBook.MapKey(false, 0x2c);
        int id = w.BookModel.NewEventId();
        w.TestBook(b => b.Events.Add(new ScriptEvent { Id = id, Map = map, Name = "Evening music", X = 10, Y = 11, Pages = [new()] }));
        var node = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        Pump(w.Open(node)); Pump(w.EnterMapEvents());
        try
        {
            model.Music[2] = (file, null); model.More.MusicVolumes[2] = 50;
            w.TestPickCommand = () => "music";
            w.TestCommandWindow = win =>
            {
                win.Show(); Settle();
                var commandSearch = Control<TextBox>(win, "CommandSearch");
                commandSearch.Text = "change music"; Settle();
                Check(win.GetVisualDescendants().OfType<ListBox>().SelectMany(l => l.Items.OfType<ListBoxItem>()).Any(i => i.Tag as string == "music"), "Add command finds Change music by the words authors use");
                Filter(win, 1);
                Check(Rows(win).Count == DatabaseWindow.Tracks.Count && Rows(win).Any(r => Label(r) == "Kakariko"), "the actual Add command window lists every named game track");
                Check(Rows(win).All(r => !Label(r).Contains("volume", StringComparison.OrdinalIgnoreCase)), "playback controls are separate from game tracks");
                Filter(win, 1, "eveNING rain");
                Check(Rows(win).Count == 1 && Label(Rows(win)[0]).Equals("Light world", StringComparison.OrdinalIgnoreCase), "track search also matches a project's replacement filename");
                Select(win, "Light world");
                Check(ListenMatches(win, halfVolume), "Listen uses the assigned replacement file at its project volume");
                Click(Control<Button>(win, "EventMusicStop"));
                Filter(win, 1, "not a track");
                Check(Rows(win).Count == 0 && !Control<Button>(win, "EventMusicListen").IsEnabled && Control<TextBlock>(win, "EventMusicStatus").Text == "No matching music.", "an empty search explains the result and disables preview");
                Filter(win, 1, "kaKariKo"); Select(win, "Kakariko");
                Filter(win, 1); Snap(win, Path.Combine(folder, "event-music-tracks.png"));
                Check(win.TestOk() == null, "a named track can be accepted from the map's Add command window");
            };
            w.TestEventWindow = win => { win.Show(); Settle(); Click(Control<Button>(win, "AddEventCommand")); win.TestOk(); };
            Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == id)));
            w.TestCommandWindow = null; w.TestPickCommand = null; w.TestEventWindow = null;
            var command = w.BookModel.Events.Single(e => e.Id == id).Pages[0].Commands.Single();
            Check(command.Op == "music" && command.N.SequenceEqual([(int)MusicTrack.Kakariko]), "choosing a named track stores the existing native command and track ID");
            w.TestImportPath = file;
            void Import(EventWindow win)
            {
                string before = Control<TextBlock>(win, "EventMusicSelection").Text;
                Click(Control<Button>(win, "EventMusicImport"));
                for (int i = 0; i < 40 && Control<TextBlock>(win, "EventMusicSelection").Text == before; i++) Settle();
            }
            Check(!Edit(command, Import, false) && command.Op == "music" && !w.EventFiles.ContainsKey(relative), "cancelling an import changes neither the command nor the project library");
            w.TestPickCommand = () => "musicfile";
            w.TestCommandWindow = win => { win.Show(); Settle(); Import(win); win.TestOk(); };
            w.TestEventWindow = win =>
            {
                win.Show(); Settle(); Click(Control<Button>(win, "AddEventCommand"));
                Check(w.EventFiles.ContainsKey(relative), "an accepted command import is available while the enclosing event is still a draft");
                win.AskClose = () => Task.FromResult(1);
                win.TestCancel(); Settle();
            };
            Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == id)));
            w.TestPickCommand = null; w.TestCommandWindow = null; w.TestEventWindow = null;
            command = w.BookModel.Events.Single(e => e.Id == id).Pages[0].Commands.Single();
            Check(command.Op == "music" && !w.EventFiles.ContainsKey(relative), "discarding the enclosing event removes its staged import and restores its commands");
            Check(Edit(command, win =>
            {
                Import(win);
                Check(Control<TextBlock>(win, "EventMusicSelection").Text.Contains("Evening rain.wav"), "import selects the file and identifies its playback behavior");
                Snap(win, Path.Combine(folder, "event-music-files.png"));
            }) && command.Op == "musicfile" && command.Arg(0) == 0 && command.T == "Evening rain.wav", "the same chooser imports a project file using the existing file command");
            Check(w.EventFiles.TryGetValue(relative, out var imported) && imported.SequenceEqual(bytes), "accepted imports keep their original bytes");
            Edit(command, win =>
            {
                Check(ListenMatches(win, decoded), "an unsaved standalone file previews independently of the track replacement volume");
                Import(win);
                Check(Rows(win).Select(Label).Contains("Evening rain (2).wav"), "importing a second file with the same name preserves the original");
            }, false);
            var viaFile = new EventCommand("musicfile", "", 0);
            Edit(viaFile, win => { Check(Control<ComboBox>(win, "EventMusicSource").SelectedIndex == 2, "Play a music file opens the project files list"); Filter(win, 3); Select(win, "Return to game music"); });
            Check(viaFile.Op == "musicfile" && viaFile.Arg(0) == 1, "return to game music retains the original restore command");
            Edit(viaFile, win => { Filter(win, 3); Select(win, "Fade out game music"); });
            Check(viaFile.Op == "music" && viaFile.Arg(0) == -1, "fade out retains the original fade command");
            foreach (int value in new[] { 40, 0xf1, 0xf2, 0xff })
            {
                var old = new EventCommand("music", "old metadata", value, 7);
                bool accepted = Edit(old, win => Check(!Control<Button>(win, "EventMusicListen").IsEnabled, $"saved value {value} is visible without an invalid native preview"));
                Check(accepted && old.N.SequenceEqual([value, 7]) && old.T == "old metadata", $"saved value {value} round-trips without normalization");
            }
            var missing = new EventCommand("musicfile", "Lost file.ogg", 0);
            Edit(missing, win => Check(!Control<Button>(win, "EventMusicListen").IsEnabled && Rows(win).Any(r => Label(r) == "Lost file.ogg"), "missing project music remains visible and editable"));
            Check(missing.T == "Lost file.ogg", "opening an existing missing-file command preserves its reference");
            w.TestImportPath = Path.Combine(fixture, "Notes.txt");
            File.WriteAllText(w.TestImportPath, "Not audio");
            Edit(command, win =>
            {
                Click(Control<Button>(win, "EventMusicImport"));
                Check(Control<TextBlock>(win, "EventMusicStatus").Text == "Choose an OGG, MP3 or WAV file." && !Rows(win).Any(r => Label(r) == "Notes.txt"),
                    "an unsupported file leaves the music selection intact");
            }, false);
            bool HasFile(string dir) => File.Exists(Path.Combine(dir, GameDatabase.PicturesFolder, relative)) &&
                File.ReadAllBytes(Path.Combine(dir, GameDatabase.PicturesFolder, relative)).SequenceEqual(bytes);
            var draft = Path.Combine(fixture, "test-draft");
            w.PrepareTest(draft);
            Check(HasFile(Path.Combine(draft, "data")), "Test draft includes an unsaved event music import");
            Check(!HasFile(Path.GetDirectoryName(w.DataPath)), "testing an import leaves the source project unsaved");
            Check(w.Save() && HasFile(Path.GetDirectoryName(w.DataPath)), "the first save keeps the event file");
            Check(w.Save() && HasFile(Path.GetDirectoryName(w.DataPath)), "a later save keeps the event file byte for byte");
            var stored = EventBook.Beside(w.DataPath).Events.Single(e => e.Id == id).Pages[0].Commands.Single();
            Check(stored.Op == "musicfile" && stored.T == command.T && stored.Arg(0) == 0, "the file command survives reopening the saved event book");
            string audio = Path.Combine(Path.GetDirectoryName(w.DataPath), GameDatabase.PicturesFolder, "music");
            File.WriteAllBytes(Path.Combine(audio, "09.wav"), bytes);
            model.Music.Remove(2);
            Check(w.Save() && !File.Exists(Path.Combine(audio, "02.wav")) && File.Exists(Path.Combine(audio, "09.wav")),
                "retiring an owned replacement preserves unrelated files even when their names look like track numbers");
            model.Music[2] = (file, null); w.Save();
            w.TestBook(book => book.Common.Add(new CommonEvent { Id = book.NewCommonId(), Name = "Use former slot file", Commands = [new("musicfile", "02.wav", 0)] }));
            model.Music.Remove(2);
            Check(w.Save() && File.ReadAllBytes(Path.Combine(audio, "02.wav")).SequenceEqual(bytes), "a common event can retain a previously registered slot file");
            var other = Path.Combine(fixture, "Different pulse.wav");
            SoundPreview.Wav(other, halfVolume);
            var otherBytes = File.ReadAllBytes(other);
            w.TestImportPath = other;
            w.TestPickCommand = () => "musicfile";
            w.TestCommandWindow = win => { win.Show(); Settle(); Import(win); win.TestOk(); };
            w.TestEventWindow = win =>
            {
                win.Show(); Settle(); Click(Control<Button>(win, "AddEventCommand"));
                win.Apply(); Settle();
                win.AskClose = () => Task.FromResult(1);
                win.TestCancel(); Settle();
            };
            Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == id)));
            w.TestPickCommand = null; w.TestCommandWindow = null; w.TestEventWindow = null;
            Check(w.EventFiles.ContainsKey("music/Different pulse.wav") && w.BookModel.Events.Single(e => e.Id == id).Pages[0].Commands.Any(c => c.T == "Different pulse.wav"),
                "Apply keeps the staged music and its command when the event window closes");
            model.Music[9] = (other, null);
            Check(w.Save() && File.ReadAllBytes(Path.Combine(audio, "09.wav")).SequenceEqual(bytes), "assigning track 9 preserves an existing project file named 09.wav");
            string databaseFolder = Path.GetDirectoryName(audio)!;
            var assigned = GameDatabase.Read(w.DataPath).Music["9"].File;
            Check(assigned != "music/09.wav" && File.ReadAllBytes(Path.Combine(databaseFolder, assigned)).SequenceEqual(otherBytes), "the game database points track 9 at the correct replacement bytes");
            Check(w.Save() && GameDatabase.Read(w.DataPath).Music["9"].File == assigned, "a later save reuses the collision-free replacement path");
            const string pending = "music/0A.wav";
            w.EventFiles[pending] = bytes;
            model.Music[10] = (other, null);
            Check(w.SaveAs("Event music export") && File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(w.DataPath)!, GameDatabase.PicturesFolder, pending)).SequenceEqual(bytes),
                "Save As includes the unsaved event file even when a new replacement wants its filename");
            string exported = Path.Combine(Path.GetDirectoryName(w.DataPath)!, GameDatabase.PicturesFolder);
            var exportedTrack = GameDatabase.Read(w.DataPath).Music["10"].File;
            Check(exportedTrack != pending && File.ReadAllBytes(Path.Combine(exported, exportedTrack)).SequenceEqual(otherBytes) && !File.Exists(Path.Combine(databaseFolder, pending)),
                "Save As exports both files independently and leaves the original project alone");
            Check(!w.EventFiles.ContainsKey(pending), "a successful Save As clears staged bytes");
        }
        finally
        {
            w.TestEventWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null; w.TestImportPath = null;
            SoundPreview.Stop(); SoundPreview.Silent = silent; model.Restore(originalModel);
        }
        if (failed.Count > 0) throw new InvalidOperationException(string.Join(". ", failed));
        log($"Event music: {passed} passed");
    }
}
