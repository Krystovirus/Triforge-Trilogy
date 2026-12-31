using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using GdeMcp.Art;
using GdeMcp.Bridge;

namespace GdeMcp;

/// <summary>
/// The editor's own window, seen and worked as a person does: whatever the editor can do and no tool of its own does here is done
/// with these three (its windows, menus, generators, painters; what a later version adds too).
/// </summary>
internal static class EditorTools
{
    private static readonly Dictionary<int, WeakReference<Control>> s_refs = new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> s_numbers = new();
    private static int s_next = 1;

    [Tool("editor_look", "SHOWS the GD Editor's window (or a window open over it) as a person sees it. Its pixels are the places editor_do clicks.", ReadOnly = true, World = true)]
    [Arg("window", "integer?", "which (editor_read numbers them; default: the one on top)")]
    [Arg("crop", "array?", "[x, y, w, h] of it only")]
    [Arg("zoom", "integer?", "1 to 4: the crop bigger")]
    internal static Answer LookTool(Args a)
    {
        var w = At(a.Int("window", WorldHost.Windows.Count));
        return new Answer(State()).Picture(Shot(w, a.List("crop"), Math.Clamp(a.Int("zoom", 1), 1, 4)));
    }

    private static byte[] Shot(Window w, JsonArray crop, int zoom)
    {
        var png = WorldHost.Look(w);
        if (crop == null && zoom == 1) return png;
        var (px, pw, ph) = Png.Read(png, solid: true);
        int x = Math.Clamp((int?)crop?[0] ?? 0, 0, pw - 1), y = Math.Clamp((int?)crop?[1] ?? 0, 0, ph - 1), cw = Math.Clamp((int?)crop?[2] ?? pw, 1, pw - x), ch = Math.Clamp((int?)crop?[3] ?? ph, 1, ph - y);
        var o = new uint[cw * zoom * ch * zoom];
        for (int v = 0; v < ch * zoom; v++) for (int u = 0; u < cw * zoom; u++) o[v * cw * zoom + u] = px[(y + v / zoom) * pw + x + u / zoom];
        return Png.Write(o, cw * zoom, ch * zoom);
    }

    private static Window At(int n) => n >= 1 && n <= WorldHost.Windows.Count ? WorldHost.Windows[n - 1] : throw new ToolException($"window: 1 to {WorldHost.Windows.Count}");

    /// <summary>The windows open and what the editor says at its foot.</summary>
    internal static string State()
    {
        var o = new StringBuilder();
        for (int i = 0; i < WorldHost.Windows.Count; i++) o.Append($"window {i + 1}: \"{WorldHost.Windows[i].Title}\" {WorldHost.Windows[i].Bounds.Width:0} x {WorldHost.Windows[i].Bounds.Height:0}\n");
        return o.Append($"the editor says: {WorldHost.W.RemoteState}").ToString();
    }

    [Tool("editor_read", "Reads a window of the GD Editor as text: its buttons, boxes, lists, tabs, menus and words, each with a number for editor_do and its place.", ReadOnly = true, World = true)]
    [Arg("window", "integer?", "which (default: the one on top)")]
    [Arg("find", "string?", "only what has these words (its hint counts)")]
    [Arg("words", "boolean?", "false: only what can be used, no plain text")]
    [Arg("most", "integer?", "lines at most (200)")]
    internal static Answer ReadTool(Args a)
    {
        var w = At(a.Int("window", WorldHost.Windows.Count));
        string find = a.Text("find");
        bool words = a.Flag("words", true);
        var lines = new List<string>();
        void Go(Visual v)
        {
            if (!v.IsVisible || v.Opacity == 0) return;
            if (v is Control c)
            {
                var (say, inside) = About(c);
                if (say != null && (words || c is not TextBlock))
                {
                    if (Place(c, w) is { } r && (find == null || say.Contains(find, StringComparison.OrdinalIgnoreCase)))
                        lines.Add($"{Number(c)} {say} [{r.X:0},{r.Y:0} {r.Width:0}x{r.Height:0}]");
                }
                if (!inside) return;
            }
            foreach (var k in v.GetVisualChildren()) Go(k);
        }
        Go(w);
        int most = Math.Clamp(a.Int("most", 200), 1, 2000);
        return State() + "\n" + string.Join("\n", lines.Take(most)) + (lines.Count > most ? $"\n... {lines.Count - most} more: use find" : lines.Count == 0 ? "\n(nothing" + (find == null ? ")" : $" with \"{find}\")") : "");
    }

    private static int Number(Control c)
    {
        if (s_numbers.TryGetValue(c, out var n)) return (int)n;
        int i = s_next++;
        s_numbers.Add(c, i);
        s_refs[i] = new(c);
        return i;
    }

    private static Control Of(int n) => s_refs.TryGetValue(n, out var r) && r.TryGetTarget(out var c) && c.IsAttachedToVisualTree() ? c
        : throw new ToolException($"{n} is no longer there: editor_read again.");

    // a number of editor_read's, or its words: what can be used comes before plain text, the whole words before a part of them
    private static Control Find(JsonNode v, Window w)
    {
        if (v.GetValueKind() == JsonValueKind.Number) return Of((int)v);
        string want = (string)v;
        var found = new List<(int Rank, Control C)>();
        void Go(Visual x)
        {
            if (!x.IsVisible || x.Opacity == 0) return;
            bool inside = true;
            if (x is Control c)
            {
                (string say, inside) = About(c);
                if (say != null && Place(c, w) != null)
                {
                    string words = (c is TextBlock t ? Text(t) : c is MenuItem { Header: string head } ? head : c is TextBox b ? b.PlaceholderText : Words(c)) ?? "", plain = words.Replace("_", ""), hint = ToolTip.GetTip(c) as string;
                    int rank = plain.Equals(want, StringComparison.OrdinalIgnoreCase) ? 0 : hint != null && hint.Equals(want, StringComparison.OrdinalIgnoreCase) ? 1 : plain.StartsWith(want, StringComparison.OrdinalIgnoreCase) ? 2 : say.Contains(want, StringComparison.OrdinalIgnoreCase) ? 3 : 9;
                    if (rank < 9) found.Add((rank * 2 + (c is TextBlock ? 1 : 0), c));
                }
            }
            if (inside) foreach (var k in x.GetVisualChildren()) Go(k);
        }
        Go(w);
        if (found.Count == 0) throw new ToolException($"nothing here says \"{want}\"");
        var best = found.Where(f => f.Rank == found.Min(g => g.Rank)).ToList();
        return best.Count == 1 ? best[0].C : throw new ToolException($"{best.Count} things say \"{want}\": {string.Join("; ", best.Take(8).Select(f => $"{Number(f.C)} {About(f.C).Say}"))}");
    }

    /// <summary>Its rectangle in the window, null: scrolled or cut away.</summary>
    private static Rect? Place(Control c, Visual of)
    {
        if (c.TransformToVisual(of) is not { } m) return null;
        var r = new Rect(c.Bounds.Size).TransformToAABB(m);
        for (var v = c.GetVisualParent(); v != null && v != of; v = v.GetVisualParent())
            if (v.ClipToBounds && v.TransformToVisual(of) is { } t) r = r.Intersect(new Rect(v.Bounds.Size).TransformToAABB(t));
        r = r.Intersect(new Rect(of.Bounds.Size));
        return r.Width < 1 || r.Height < 1 ? null : r;
    }

    private static string Words(Visual v)
    {
        var l = new List<string>();
        void Go(Visual x) { if (!x.IsVisible) return; if (x is TextBlock t && Text(t) is { Length: > 0 } s) l.Add(s); else foreach (var k in x.GetVisualChildren()) Go(k); }
        Go(v);
        string all = string.Join(" ", l);
        return all.Length > 160 ? all[..160] + "..." : all;
    }

    private static string Text(TextBlock t) => t.Inlines is { Count: > 0 } i ? i.Text : t.Text;

    // what a control is, in words, and whether what is inside it is told too
    private static (string Say, bool Inside) About(Control c)
    {
        string hint = ToolTip.GetTip(c) switch { string s => s, Visual v => Words(v), _ => null };
        string Say(string kind, string what) => $"{kind} \"{(what is { Length: > 0 } ? what.Replace("\n", " / ") : hint)}\"{(hint != null && what is { Length: > 0 } && hint != what ? $" (hint: {hint.Replace("\n", " / ")})" : "")}{(c.IsEffectivelyEnabled ? "" : " (greyed)")}";
        switch (c)
        {
            case CheckBox or RadioButton: return (Say(((ToggleButton)c).IsChecked == true ? "[x]" : "[ ]", Words(c)), false);
            case ToggleSwitch s: return (Say(s.IsChecked == true ? "[on]" : "[off]", Words(c)), false);
            case ToggleButton t: return (Say(t.IsChecked == true ? "button (in)" : "button", Words(c)), false);
            case Button: return (Say("button", Words(c)), false);
            case TextBox t: return (Say("text box", t.Text) + (t.PlaceholderText is { Length: > 0 } p ? $" ({p})" : ""), false);
            case NumericUpDown n: return (Say("number", $"{n.Value}") + $" ({n.Minimum} to {n.Maximum})", false);
            case Slider s: return (Say("slider", $"{s.Value:0.##}") + $" ({s.Minimum:0.##} to {s.Maximum:0.##})", false);
            case ComboBox b: return (Say("choice", Item(b.SelectedItem)) + $" of {b.ItemCount}" + (b.ItemCount <= 24 ? ": " + string.Join(" | ", b.Items.Select(Item)) : ""), false);
            case MenuItem m: return (Say("menu", m.Header is string h ? h : Words(c)), true);
            case TabItem t: return (Say(t.IsSelected ? "tab (open)" : "tab", Words(c)), false);
            case ListBoxItem i: return (Say(i.IsSelected ? "row (chosen)" : "row", Words(c)), c.GetVisualDescendants().Any(d => d is Button or TextBox or ComboBox or NumericUpDown));
            case TreeViewItem i: return (Say($"{(i.ItemCount == 0 ? "leaf" : i.IsExpanded ? "branch (open)" : "branch")}{(i.IsSelected ? " (chosen)" : "")}", i.Header is Visual hv ? Words(hv) : i.Header?.ToString() is { } hs && !hs.Contains("Avalonia") ? hs : Words(i.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().FirstOrDefault() ?? (Visual)i)), true);
            case TextBlock t: return (Text(t) is { Length: > 0 } s2 ? $"\"{s2.Replace("\n", " / ")}\"" : null, false);
            case ScrollBar or Popup: return (null, false);
        }
        if (c.GetType().Namespace?.StartsWith("Triforge") == true && c is not (Window or UserControl)) return (Say(c.GetType().Name, c.Name), true);
        return (hint != null ? Say(c.GetType().Name, null) : null, true);
    }

    private static string Item(object o) => o switch { null => "", string s => s, ContentControl { Content: string t } => t, Visual v => Words(v), _ => o.ToString() };

    [Tool("editor_do", "Works the GD Editor by hand: a list of actions, one after another, each followed by the time the editor needs. For everything that has no tool of its own.", World = true)]
    [Arg("actions", "array", "each an object (a number is editor_read's): {\"click\": NUMBER, \"its words\" or [x,y], \"right\": true, \"double\": true, \"with\": \"Ctrl\"}, {\"set\": NUMBER, \"to\": value} (a text, number, choice, check, row, branch \"open\"), {\"type\": \"text\"}, {\"key\": \"Ctrl+S\"}, {\"drag\": [[x,y],[x,y]...], \"right\": true}, {\"wheel\": [x,y,steps]}, {\"hover\": NUMBER or [x,y]}, {\"file\": \"path\"} (before the action that asks for a file: the path given to it, under the server's root), {\"close\": WINDOW or true}, {\"wait\": ms}")]
    [Arg("window", "integer?", "which window the places are in (default: the one on top as each action begins)")]
    [Arg("look", "boolean?", "true: show the window after it")]
    internal static Answer DoTool(Args a)
    {
        int n = 0;
        foreach (var x in a.List("actions"))
        {
            n++;
            if (x is not JsonObject o) throw new ToolException($"action {n}: an object");
            try { Act(o, a.Int("window", 0)); }
            catch (ToolException e) { throw new ToolException($"action {n} ({o.ToJsonString()}): {e.Message}\n{State()}"); }
            WorldHost.Settle();
        }
        var answer = new Answer(State() + (WorldHost.Pickers.Next.Count > 0 ? $"\nstill to give when a file is asked for: {string.Join(", ", WorldHost.Pickers.Next)}" : ""));
        return a.Flag("look") ? answer.Picture(Shot(At(WorldHost.Windows.Count), null, 1)) : answer;
    }

    private static void Act(JsonObject o, int window)
    {
        var w = At(window == 0 ? WorldHost.Windows.Count : window);
        var button = o["right"]?.GetValueKind() == JsonValueKind.True ? MouseButton.Right : MouseButton.Left;
        var with = Mods((string)o["with"]);
        (Window, Point) Spot(JsonNode v)
        {
            if (v is JsonArray { Count: 2 } p) return (w, new((double)p[0], (double)p[1]));
            var c = Find(v, w);
            c.BringIntoView();
            WorldHost.Settle(40);
            var on = TopLevel.GetTopLevel(c) as Window ?? w;
            var r = Place(c, on) ?? throw new ToolException("it is hidden (behind a tab, a closed branch, or scrolled away)");
            return (on, c is TreeViewItem ? new(r.X + Math.Min(60, r.Width / 2), r.Y + 10) : r.Center);
        }
        if (o["click"] is { } click)
        {
            var (on, p) = Spot(click);
            on.MouseMove(p, with);
            for (int i = 0; i < (o["double"]?.GetValueKind() == JsonValueKind.True ? 2 : 1); i++) { on.MouseDown(p, button, with); on.MouseUp(p, button, with); }
        }
        else if (o["hover"] is { } hover) { var (on, p) = Spot(hover); on.MouseMove(p, with); WorldHost.Settle(700); }
        else if (o["drag"] is JsonArray { Count: > 1 } way)
        {
            var (on, at) = Spot(way[0]);
            var held = with | (button == MouseButton.Right ? RawInputModifiers.RightMouseButton : RawInputModifiers.LeftMouseButton);
            on.MouseMove(at, with);
            on.MouseDown(at, button, with);
            foreach (var next in way.Skip(1))
            {
                var (_, to) = Spot(next);
                int steps = Math.Max(1, (int)(Math.Max(Math.Abs(to.X - at.X), Math.Abs(to.Y - at.Y)) / 6));
                for (int i = 1; i <= steps; i++) { on.MouseMove(at + (to - at) * ((double)i / steps), held); WorldHost.Settle(1); }
                at = to;
            }
            on.MouseUp(at, button, with);
        }
        else if (o["wheel"] is JsonArray { Count: 3 } wheel) w.MouseWheel(new((double)wheel[0], (double)wheel[1]), new(0, (double)wheel[2]), with);
        else if (o["type"] is { } text) w.KeyTextInput((string)text);
        else if (o["key"] is { } key)
        {
            KeyGesture g;
            try { g = KeyGesture.Parse((string)key); } catch (Exception) { throw new ToolException("no such key: \"Ctrl+S\", \"Delete\", \"F5\""); }
            var m = (RawInputModifiers)(int)g.KeyModifiers;
            w.KeyPress(g.Key, m, PhysicalKey.None, null);
            w.KeyRelease(g.Key, m, PhysicalKey.None, null);
        }
        else if (o["file"] is { } file) WorldHost.Pickers.Next.Enqueue(Project.InsideRoot((string)file));
        else if (o["close"] is { } close) (close.GetValueKind() == JsonValueKind.Number ? At((int)close) : w).Close();
        else if (o["wait"] is { } wait) WorldHost.Settle(Math.Clamp((int)wait, 1, 20000));
        else if (o["set"] is { } set) Put(Find(set, w), o["to"]);
        else throw new ToolException("click, set, type, key, drag, wheel, hover, file, close or wait");
    }

    private static RawInputModifiers Mods(string s) => (s ?? "").Split('+', StringSplitOptions.RemoveEmptyEntries).Aggregate(RawInputModifiers.None, (m, k) => m | k.Trim().ToLowerInvariant() switch
    {
        "ctrl" => RawInputModifiers.Control, "shift" => RawInputModifiers.Shift, "alt" => RawInputModifiers.Alt, _ => throw new ToolException($"with: Ctrl, Shift or Alt, not \"{k}\""),
    });

    private static void Put(Control c, JsonNode to)
    {
        if (!c.IsEffectivelyEnabled) throw new ToolException("it is greyed: it cannot be used now");
        string t = to?.GetValueKind() == JsonValueKind.String ? (string)to : to?.ToJsonString() ?? "";
        int Row(IEnumerable<object> items)
        {
            var l = items.ToList();
            if (to?.GetValueKind() == JsonValueKind.Number) return (int)to is var i && i >= 0 && i < l.Count ? i : throw new ToolException($"0 to {l.Count - 1}");
            int at = l.FindIndex(x => Item(x).Equals(t, StringComparison.OrdinalIgnoreCase));
            if (at < 0) at = l.FindIndex(x => Item(x).Contains(t, StringComparison.OrdinalIgnoreCase));
            return at >= 0 ? at : throw new ToolException($"no \"{t}\" in: {string.Join(" | ", l.Take(60).Select(Item))}");
        }
        c.Focus();
        switch (c)
        {
            case TextBox b: b.Text = t; break;
            case NumericUpDown n: n.Value = decimal.TryParse(t, System.Globalization.CultureInfo.InvariantCulture, out var d) ? Math.Clamp(d, n.Minimum, n.Maximum) : throw new ToolException("a number"); break;
            case Slider s: s.Value = double.Parse(t, System.Globalization.CultureInfo.InvariantCulture); break;
            case ComboBox b: b.SelectedIndex = Row(b.Items); break;
            case ToggleButton b: if ((b.IsChecked == true) != (t == "true")) { var r = Place(c, TopLevel.GetTopLevel(c)) ?? throw new ToolException("it is hidden"); var w = (Window)TopLevel.GetTopLevel(c); w.MouseDown(r.Center, MouseButton.Left); w.MouseUp(r.Center, MouseButton.Left); } break;
            case TabItem i: i.IsSelected = true; break;
            case ListBoxItem i: i.IsSelected = t != "false"; break;
            case TreeViewItem i: if (t is "open" or "closed") i.IsExpanded = t == "open"; else i.IsSelected = true; break;
            case ListBox l: l.SelectedIndex = Row(l.Items); break;
            default: throw new ToolException($"a {c.GetType().Name} is clicked, not set");
        }
    }
}
