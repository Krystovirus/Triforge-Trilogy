using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The pause menu (Escape): the logo, "Paused", the game file played and its time, then Continue, Options,
/// Achievements, Save (while a game file can be saved), apart Return to title screen and Quit to desktop, and marking the moment for a bug report; under
/// them a line that says when the game was just saved, or that progress is not saved yet. Leaving always asks first:
/// with progress not saved, save and go on (chosen first: nothing is lost, and it is the quick way to save and quit), go
/// on without saving, or back; else yes or back, the cursor on Back. The game waits under it, dimmed.
/// </summary>
internal sealed class PauseScreen : UiScreen
{
    private const int Save = 4, ToTitle = 5, Quit = 6, Report = 7, Talk = 8;   // (Talk: only with players on other devices, shown second)

    /// <summary>What a game other than A Link to the Past says of the game file played; null: A Link to the Past.</summary>
    public static Func<string> OtherGame { get; set; }

    // Another game than A Link to the Past is for one player and takes no bug report; another adventure on its engine is for one too.
    private static bool Alone => Settings.GameSettings.Without != null;
    private static readonly int[] kOrderOther = { 0, 2, 3, Save, ToTitle, Quit }, kOrderAlone = { 0, 2, 3, Save, ToTitle, Quit, Report };
    private static readonly int[][] kPairsOther = { new[] { 0, 2 }, new[] { 3, Save }, new[] { ToTitle, Quit } },
        kPairsAlone = { new[] { 0, 2 }, new[] { 3, Save }, new[] { ToTitle, Quit }, new[] { Report } };

    // On a low screen (a phone), the lines two by two: each row's.
    private static readonly int[][] kPairs = { new[] { 0, 1 }, new[] { 2, 3 }, new[] { Save }, new[] { ToTitle, Quit }, new[] { Report } },
        kPairsFar = { new[] { 0, Talk }, new[] { 1, 2 }, new[] { 3, Save }, new[] { ToTitle, Quit }, new[] { Report } };
    private static int[][] Pairs => OtherGame != null ? kPairsOther : Alone ? kPairsAlone : Input.NetParty.Running ? kPairsFar : kPairs;
    // The lines from the top down.
    private static readonly int[] kOrderFar = { 0, Talk, 1, 2, 3, Save, ToTitle, Quit, Report };
    private int[] Order => _confirm != null ? Enumerable.Range(0, Items.Length).ToArray()
        : OtherGame != null ? kOrderOther : Alone ? kOrderAlone : Input.NetParty.Running ? kOrderFar : Enumerable.Range(0, Items.Length).ToArray();

    /// <summary>Marks this moment for a bug report (the program sets it).</summary>
    public static Action MarkBug;
    private readonly Func<bool> _canSave, _hasUnsaved;
    private readonly Action _save, _reset, _quit;
    private int _cursor;
    private string _confirm;   // "Reset" or "Quit" waiting for the answer, else null
    private bool _unsaved;     // the question offers to save first
    private double _savedAt = -1, _askedAt;
    private readonly List<Rectangle> _rects = new();
    private bool _pairs;   // the lines two by two: a low screen (a phone)

    private static string[] MenuItems => new[] { EngineTexts.PauseContinue.Text, EngineTexts.PausePlayers.Text, EngineTexts.PauseOptions.Text, EngineTexts.PauseAchievements.Text, EngineTexts.PauseSave.Text,
        (Input.NetParty.IsGuest ? EngineTexts.NetLeave : EngineTexts.PauseReset).Text, EngineTexts.PauseQuit.Text, EngineTexts.PauseReport.Text }
        .Concat(Input.NetParty.Running ? new[] { EngineTexts.TalkMenu.Text } : Array.Empty<string>()).ToArray();

    /// <param name="ask">"Reset" or "Quit": open on that question (Ctrl+R, closing the window)</param>
    public PauseScreen(Func<bool> canSave, Func<bool> hasUnsaved, Action save, Action reset, Action quit, string ask = null)
    {
        _canSave = canSave;
        _hasUnsaved = hasUnsaved;
        _save = save;
        _reset = reset;
        _quit = quit;
        if (ask != null)
            Ask(ask);
    }

    // The question: saving first chosen, Back when there is nothing to save; a press that comes too soon (a double press)
    // answers nothing.
    private void Ask(string what)
    {
        _confirm = what;
        _unsaved = !Input.NetParty.IsGuest && _hasUnsaved();
        _cursor = _unsaved ? 0 : Items.Length - 1;
        _askedAt = Age;
    }

    private string[] Items => _confirm == null ? MenuItems
        : _unsaved ? new[] { _confirm == "Reset" ? EngineTexts.PauseSaveAndReset.Text : EngineTexts.PauseSaveAndQuit.Text, _confirm == "Reset" ? EngineTexts.PauseResetNoSave.Text : EngineTexts.PauseQuitNoSave.Text, EngineTexts.PauseBack.Text }
        : new[] { (_confirm != "Reset" ? EngineTexts.PauseYesQuit : Input.NetParty.IsGuest ? EngineTexts.NetLeave : EngineTexts.PauseYesReset).Text, EngineTexts.PauseBack.Text };

    private bool Enabled(int i) => _confirm != null || Array.IndexOf(Order, i) >= 0 && (i != Save || _canSave() && !Input.NetParty.IsGuest);

    private bool Settled => _confirm == null || Age - _askedAt >= 0.3;

    internal override bool TouchSized => true;

    public override void Update(UiInput input)
    {
        var items = Items;
        if (input.Back)
        {
            if (_confirm != null)
                Back();
            else
                Close();
            return;
        }
        if (_cursor >= items.Length || !Enabled(_cursor))   // (the last player of another device just left: no more Talk)
            _cursor = 0;
        if (input.Up || input.Down)
        {
            var rows = _pairs ? Pairs : Array.ConvertAll(Order, i => new[] { i });
            int row = Array.FindIndex(rows, r => Array.IndexOf(r, _cursor) >= 0), col = Array.IndexOf(rows[row], _cursor);
            do row = (row + (input.Up ? rows.Length - 1 : 1)) % rows.Length; while (!Enabled(rows[row][0]));
            _cursor = rows[row][Math.Min(col, rows[row].Length - 1)];
        }
        if (_pairs && (input.Left || input.Right) && Array.Find(Pairs, r => r.Length == 2 && Array.IndexOf(r, _cursor) >= 0) is { } two)
            _cursor = two[1 - Array.IndexOf(two, _cursor)];
        for (int i = 0; i < _rects.Count && i < items.Length; i++)
            if (_rects[i].Contains(input.Mouse) && Enabled(i))
            {
                if (input.MouseMoved) _cursor = i;
                if (input.Click && Settled) { _cursor = i; Pick(); return; }
            }
        if (input.Confirm && Settled)
            Pick();
    }

    private void Back()
    {
        _cursor = _confirm == "Reset" ? ToTitle : Quit;
        _confirm = null;
    }

    private void Pick()
    {
        if (_confirm != null)
        {
            string what = _confirm;
            if (_cursor == Items.Length - 1) { Back(); return; }
            if (_unsaved && _cursor == 0) _save();
            Close();
            if (what == "Reset" && Input.NetParty.IsGuest) Input.NetParty.Now.Leave();
            else if (what == "Reset") _reset(); else _quit();
            return;
        }
        switch (_cursor)
        {
            case 0: Close(); break;
            case 1: UiScreens.Open(new PlayersScreen()); break;
            case 2: UiScreens.Open(new OptionsScreen()); break;
            case 3: UiScreens.Open(new AchievementsScreen()); break;
            case Talk: Close(); Input.NetParty.Now.Talk(); break;
            case Save: _save(); _savedAt = Age; break;
            case Report: MarkBug?.Invoke(); break;
            case ToTitle:
            case Quit:
                Ask(_cursor == ToTitle ? "Reset" : "Quit");
                break;
        }
    }

    // The game file played and its time, or that none is.
    private static string FileLine()
    {
        if (OtherGame != null)
            return OtherGame();
        if (Input.NetParty.IsGuest)
            return EngineTexts.NetHere.Format(Input.NetParty.Now.HostName) + "   ·   " + EngineTexts.NetGoesOn;
        int file = SettingsStore.CurrentFile;
        if (Input.NetParty.Running)
            return EngineTexts.NetGoesOn.Text;
        if (file == 0)
            return EngineTexts.PauseNoFile.Text;
        var (frames, fromStart) = AchievementBook.PlayTimeOf(file);
        string head = EngineTexts.PauseFile.Format(file);
        return frames < 0 ? head : head + "   ·   " + AchievementBook.FormatTime(frames) + (fromStart ? "" : "+");
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        var items = Items;
        float pad = 30 * S;
        float rowH = Math.Max(46 * S, p.LineHeight(UiTextSize.Normal) + 20 * S), rowGap = 6 * S;
        float logoH = 40 * S, titleH = p.TitleHeight(UiTextSize.Title), lineH = p.LineHeight(UiTextSize.Normal);
        float groupGap = _confirm == null ? 24 * S : 0;   // the two ways out, apart, and the report
        float statusH = _confirm == null ? lineH + 14 * S : 0;

        string title = (_confirm == null ? Input.NetParty.Running ? EngineTexts.NetMenu : EngineTexts.PauseTitle : _confirm != "Reset" ? EngineTexts.PauseAskQuit : Input.NetParty.IsGuest ? EngineTexts.NetAskLeave : EngineTexts.PauseAskReset).Text;
        string sub = _confirm == null ? FileLine() : _unsaved ? EngineTexts.PauseUnsaved.Text : _confirm == "Reset" && Input.NetParty.IsGuest ? EngineTexts.NetAskLeaveText.Text : null;
        var hints = new[] { (EngineTexts.KeysUpDown.Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };

        // the width: the design's, wider for the hints, the title or a long row (up to the window)
        float w = 480 * S;
        w = Math.Max(w, p.HintsWidth(hints) + 2 * pad);
        w = Math.Max(w, p.Measure(title, UiTextSize.Title).X + 2 * pad);
        foreach (var it in items)
            w = Math.Max(w, p.Measure(it, UiTextSize.Normal).X + 2 * pad + 60 * S);
        w = Math.Min(w, p.Width - 32 * S);
        float subH = sub == null ? 0 : p.Wrap(sub, w - 2 * pad, UiTextSize.Normal).Count * lineH + 8 * S;

        float RowsH(int rows) => rows * rowH + (rows - 1) * rowGap;
        float Height() => pad + logoH + 14 * S + titleH + 4 * S + subH + 18 * S + 2 * S + 18 * S
                + RowsH(Order.Length) + 2 * groupGap + statusH + (p.Touching ? 0 : 16 * S + lineH) + pad;
        float h = Height();
        if (_confirm == null && h > p.Height - 16 * S)
        {
            // the lines closer to each other
            (rowH, rowGap, groupGap, pad) = (Math.Max(p.Touching ? 46 * S : 34 * S, lineH + 12 * S), 5 * S, 16 * S, 24 * S);
            h = Height();
        }
        // a low screen (a phone's): the lines two by two
        _pairs = _confirm == null && h - logoH - 14 * S > p.Height - 16 * S;
        if (_pairs)
        {
            h += RowsH(Pairs.Length) - RowsH(Order.Length);
            w = Math.Min(p.Width - 32 * S, Math.Max(w, 2 * (items.Max(it => p.Measure(it, UiTextSize.Normal).X) + 50 * S) + 14 * S + 2 * pad));
        }
        if (h > p.Height - 16 * S)
        {
            // a small window: the logo goes first
            h -= logoH + 14 * S;
            logoH = 0;
        }
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(8 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Panel(box, UiMetal.Gold, night: true);

        float y = box.Y + pad;
        if (logoH > 0 && UiTheme.Logo != null)
        {
            float lw = logoH * UiTheme.Logo.Width / UiTheme.Logo.Height;
            p.Logo(box.Center.X - lw / 2, y, logoH);
            y += logoH + 14 * S;
        }
        p.Title(title, box, box.Center.X, y, w - 2 * pad, UiTextSize.Title, _confirm == null && UiStyle.Classic ? UiTheme.Text : UiTheme.Section, middle: true);
        y += titleH + 4 * S;
        if (sub != null)
        {
            var lines = p.Wrap(sub, w - 2 * pad, UiTextSize.Normal);
            foreach (var l in lines)
            {
                p.TextCentered(l, box.Center.X, y, _confirm != null ? UiTheme.Warn : UiTheme.Dim, UiTextSize.Normal);
                y += lineH;
            }
            y += 8 * S;
        }
        y += 18 * S;
        p.Rule(box.X + (int)pad, (int)y, box.Width - (int)(2 * pad));
        y += 2 * S + 18 * S;

        _rects.Clear();
        _rects.AddRange(new Rectangle[items.Length]);
        foreach (int i in Order)
        {
            int[] pair = _pairs ? Array.Find(Pairs, r => r.Length == 2 && Array.IndexOf(r, i) >= 0) : null;
            float colW = pair != null ? (box.Width - 2 * pad - 14 * S) / 2 : box.Width - 2 * pad;
            bool second = pair != null && pair[1] == i;
            if (_confirm == null && i is ToTitle or Report)
            {
                // the ways out, then the report, apart from the rest
                float ly = y - rowGap / 2 + groupGap / 2 - S;
                p.Rule(box.X + (int)(pad + 40 * S), (int)ly, box.Width - (int)(2 * pad + 80 * S));
                y += groupGap;
            }
            var r = new Rectangle((int)(box.X + pad + (second ? colW + 14 * S : 0)), (int)y, (int)colW, (int)rowH);
            _rects[i] = r;
            bool on = Enabled(i), sel = i == _cursor && on;
            if (sel) p.Chosen(r = p.Raised(r));
            else p.Fill(r, UiTheme.Row);
            float ty = r.Y + (r.Height - lineH) / 2;
            string words = p.Ellipsis(items[i], r.Width - 44 * S, UiTextSize.Normal);
            var ink = !on ? UiTheme.Faint : sel ? UiTheme.ChosenInk : !UiStyle.Classic && i == Quit ? UiTheme.Bad : UiTheme.Text;
            if (sel) p.Mark(r, words);
            p.Text(words, UiStyle.Classic ? r.X + 22 * S : r.Center.X - p.Measure(words, UiTextSize.Normal).X / 2, ty, ink, UiTextSize.Normal);
            if (pair == null || second)
                y += rowH + rowGap;
        }
        y -= rowGap;

        if (_confirm == null)
        {
            // the status line: just saved, or progress not saved yet (the same colors wherever the cursor is)
            float sy = y + 14 * S;
            if (_savedAt >= 0 && Age - _savedAt < 2.5)
            {
                float tw = p.Measure(EngineTexts.PauseSaved, UiTextSize.Normal).X, cr = 9 * S * p.TextZoom;
                float sx = box.Center.X - (tw + 2 * cr + 10 * S) / 2;
                p.Check(new Vector2(sx + cr, sy + lineH / 2), cr, UiTheme.Ok);
                p.Text(EngineTexts.PauseSaved, sx + 2 * cr + 10 * S, sy, UiTheme.Ok, UiTextSize.Normal);
            }
            else if (!Input.NetParty.IsGuest && _canSave() && _hasUnsaved())
                p.TextCentered(EngineTexts.PauseNotSaved, box.Center.X, sy, UiTheme.Dim, UiTextSize.Normal);
        }
        float hw = p.HintsWidth(hints);
        p.Hints(box.Center.X - hw / 2, box.Bottom - pad - lineH + 4 * S, hints);
    }
}
