using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// A new game file with what was won in the one being played (<see cref="WonGame"/>): where the story takes up, the game file it
/// is written in, then its button. The game file played is not touched.
/// </summary>
internal sealed class WonGameScreen : UiScreen
{
    private const int Story = 0, File = 1, Make = 2, Rows = 3;

    private readonly int[] _files = Enumerable.Range(1, 3).Where(f => f != SettingsStore.CurrentFile).ToArray();
    private readonly Rectangle[] _rows = new Rectangle[Rows], _values = new Rectangle[Rows];
    private (Rectangle First, Rectangle Second) _cases;
    private int _row, _file;
    private bool _fromStart;

    public WonGameScreen() => _file = _files.FirstOrDefault(f => !WonGame.IsUsed(f), _files[0]);

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;

    private static string NameOf(int file)
    {
        if (!WonGame.IsUsed(file))
            return EngineTexts.WonFileEmpty.Format(file);
        var (frames, _) = AchievementBook.PlayTimeOf(file);
        return frames < 0 ? EngineTexts.WonFileUsed.Format(file) : EngineTexts.WonFilePlayed.Format(file, AchievementBook.FormatTime(frames));
    }

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Up) _row = (_row + Rows - 1) % Rows;
        else if (input.Down) _row = (_row + 1) % Rows;
        else if ((input.Left || input.Right) && _row == Story) _fromStart = input.Right;
        else if (input.Confirm) Use();
        for (int i = 0; i < Rows; i++)
        {
            if (!_rows[i].Contains(input.Mouse))
                continue;
            if (input.MouseMoved || input.Click)
                _row = i;
            if (!input.Click)
                continue;
            if (i != Story)
                Use();
            else if (_values[i].Contains(input.Mouse))
                _fromStart = input.Mouse.X >= _cases.Second.X;
        }
    }

    private void Use()
    {
        if (_row == Story)
            _fromStart = !_fromStart;
        else if (_row == File)
            UiScreens.Open(new ChoiceListScreen(() => _values[File], _files.Select(f => (f, NameOf(f))), _file, f => _file = f));
        else if (WonGame.IsUsed(_file))
            UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.WonReplaceTitle.Format(_file), EngineTexts.WonReplaceText, Array.Empty<(string, string)>(),
                EngineTexts.WonReplaceYes, EngineTexts.HintBack), MakeIt));
        else
            MakeIt();
    }

    private void MakeIt()
    {
        if (!WonGame.CanMake)
            return;
        WonGame.Make(_file, story: !_fromStart);
        Close();
        UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.WonDoneTitle.Format(_file), EngineTexts.WonDoneText.Format(_file), Array.Empty<(string, string)>(), null, EngineTexts.HintBack), () => { }));
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, pad = 30 * S, w = Math.Min(p.Width - 40 * S, 860 * S), inner = w - 2 * pad;
        float small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal), title = p.LineHeight(UiTextSize.Large);
        int row = (int)Math.Max(50 * S, normal + 20 * S), gap = (int)(6 * S);
        // (the longer of the two explanations keeps its room: nothing moves from one to the other)
        float whatH = Math.Max(p.Wrap(EngineTexts.WonGoesOnText, inner, UiTextSize.Small).Count, p.Wrap(EngineTexts.WonFromStartText, inner, UiTextSize.Small).Count) * small;
        float noteH = p.Wrap(EngineTexts.WonNote, inner, UiTextSize.Small).Count * small;
        float h = pad + title + 14 * S + row + 10 * S + whatH + 18 * S + row + gap + noteH + 18 * S + row + 16 * S + small + pad * 0.6f;
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.55f);
        p.Panel(box);
        float x = box.X + pad, y = box.Y + pad;
        p.Text(p.Ellipsis(EngineTexts.WonTitle, inner, UiTextSize.Large), x, y, UiTheme.Section, UiTextSize.Large);
        y += title + 14 * S;

        var v = Row(p, Story, EngineTexts.WonStory, x, y, inner, row);
        _cases = ValueCell.Cases(p, v, EngineTexts.WonGoesOn, EngineTexts.WonFromStart, _fromStart, _row == Story, true);
        y += row + 10 * S;
        p.Paragraph(_fromStart ? EngineTexts.WonFromStartText : EngineTexts.WonGoesOnText, x, y, inner, UiTheme.HelpText, UiTextSize.Small);
        y += whatH + 18 * S;

        v = Row(p, File, EngineTexts.WonFile, x, y, inner, row);
        ValueCell.List(p, v, NameOf(_file), _row == File, true);
        y += row + gap;
        bool used = WonGame.IsUsed(_file);
        p.Paragraph(used ? EngineTexts.WonReplaceText : EngineTexts.WonNote, x, y, inner, used ? UiTheme.Warn : UiTheme.Dim, UiTextSize.Small);
        y += noteH + 18 * S;

        _rows[Make] = _values[Make] = new Rectangle((int)(box.Center.X - 190 * S), (int)y, (int)(380 * S), row);
        ConfirmScreen.Button(p, _rows[Make], EngineTexts.WonMake, _row == Make);
        y += row + 16 * S;
        p.Hints(x, y, (EngineTexts.KeysUpDown, EngineTexts.HintChoose),
            _row == Story ? (EngineTexts.KeysLeftRight, EngineTexts.HintChange) : (EngineTexts.KeysConfirm, _row == File ? EngineTexts.HintOpen : EngineTexts.HintSelect),
            (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    // A line as the options have them: its name, and the box of its value.
    private Rectangle Row(UiPainter p, int i, string name, float x, float y, float w, int h)
    {
        float S = p.S;
        int inset = Math.Max(2, (int)(3 * S));
        bool sel = _row == i;
        var r = _rows[i] = new Rectangle((int)x, (int)y, (int)w, h);
        p.Fill(r, sel ? UiTheme.RowSel : UiTheme.Row);
        if (sel) p.Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(4 * S)), r.Height), UiTheme.Gold);
        p.Text(p.Ellipsis(name, w * 0.36f - 30 * S, UiTextSize.Normal), r.X + 22 * S, r.Center.Y - p.LineHeight(UiTextSize.Normal) / 2, sel ? Color.White : UiTheme.Text);
        return _values[i] = new Rectangle(r.X + (int)(w * 0.36f), r.Y + inset, (int)(w * 0.64f) - inset, h - 2 * inset);
    }
}
