using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Presentation;
using Triforge.Presentation.Hd;
using Triforge.Presentation.Settings;
using Triforge.Presentation.Ui;

namespace Triforge.Host.DevTools;

/// <summary>
/// TF_OPTIONSTOUR=DIR (with TF_OPEN=options): each line of the options that has a live preview is chosen in turn, with each of
/// its choices. What the preview shows is saved as DIR/KEY_CHOICE.png, and DIR/tour.txt says how much of the picture each
/// choice changes; "NOT SEEN" is a setting its own preview does not show. The lines with no preview are told too. The game
/// quits at the end. "DIR;KEY,KEY...": only these lines.
/// </summary>
internal sealed class OptionsTour
{
    private const int kPictures = 14;        // drawn with a choice before it is looked at
    private const int kLevels = 6;           // a color that far from what it was has changed
    private const double kSeen = 0.008;      // the least part of the picture a choice changes
    // (choices that may show the same as the one before: an HD effect keeps the pixels sharp already; the largest HUD does not
    // fit a narrow picture, as its help says; the HUD away is away, whatever brings it back)
    private static readonly string[] kAlike = { "Filter Sharp", "HudSize 150%", "HudSize 175%", "HudShown After the item menu" };

    private readonly string _folder;
    private readonly List<string> _said = new();
    private readonly List<(Color[] Picture, string Choice)> _seen = new();
    private Queue<(int Tab, Setting Line)> _lines;
    private (int Tab, Setting Line) _line;
    private Queue<int> _choices;
    private int _was, _choice, _drawn, _waited;

    private readonly string[] _only;

    private OptionsTour(string asked)
    {
        var parts = asked.Split(';');
        Directory.CreateDirectory(_folder = parts[0]);
        _only = parts.Length > 1 ? parts[1].Split(',') : null;
    }

    /// <summary>The tour asked for this run, or null.</summary>
    public static OptionsTour Asked() => LaunchArgs.Get("TF_OPTIONSTOUR") is { Length: > 0 } f ? s_running = new OptionsTour(f) : null;

    private static OptionsTour s_running;

    /// <summary>The time of the scenes' effects while a tour runs: the same for each choice, so that the setting alone makes a difference.</summary>
    public static uint? Moment => s_running == null ? null : 600 + (uint)s_running._drawn;

    /// <summary>After each picture. True: the tour is over.</summary>
    public bool Drawn(GraphicsDevice gd)
    {
        if (UiScreens.Top is not OptionsScreen options)
            return false;
        if (_lines == null)
        {
            _lines = new(Enumerable.Range(0, GameSettings.Tabs.Length).SelectMany(t => GameSettings.InTab(t).Select(s => (t, s)))
                .Where(l => EffectPreviews.Of(l.s.Key) != null && (_only == null || _only.Contains(l.s.Key))).OrderBy(l => l.s.Cards));   // (the presets change the others: the last)
            _said.Add("without a preview: " + string.Join(", ", Enumerable.Range(0, GameSettings.Tabs.Length).SelectMany(t => GameSettings.InTab(t))
                .Where(s => EffectPreviews.Of(s.Key) == null && s.Key != "Reset").Select(s => s.Key).Distinct()));
            return !NextLine(options);
        }
        var state = EffectPreviews.StateOf(EffectPreviews.Of(_line.Line.Key));
        if (state == EffectPreviews.SceneState.Making && _waited++ < 60 * 600)
            return false;   // (its scene is being made)
        if (++_drawn < kPictures)
            return false;
        Look(gd, options);
        if (_choices.Count != 0)
        {
            NextChoice();
            return false;
        }
        Tell(state);
        GameSettings.Choose(_line.Line, _was);
        if (NextLine(options))
            return false;
        File.WriteAllLines(Path.Combine(_folder, "tour.txt"), _said);
        foreach (string s in _said) GameLog.Log("TF_OPTIONSTOUR " + s);
        return true;
    }

    private bool NextLine(OptionsScreen options)
    {
        if (_lines.Count == 0)
            return false;
        _line = _lines.Dequeue();
        options.Show(_line.Tab, _line.Line);
        _was = _line.Line.Current;
        var all = Enumerable.Range(0, _line.Line.Choices.Length).Where(c => _line.Line.Has?.Invoke(c) != false).ToList();
        _choices = new(all.Append(all[0]));   // (the first one twice: what changes by itself)
        _seen.Clear();
        NextChoice();
        return true;
    }

    private void NextChoice()
    {
        (_choice, _drawn) = (_choices.Dequeue(), 0);
        GameSettings.Choose(_line.Line, _choice);
    }

    private void Look(GraphicsDevice gd, OptionsScreen options)
    {
        var box = Rectangle.Intersect(options.Preview, gd.Viewport.Bounds);
        if (box.IsEmpty)
            return;
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        var window = new Color[w * h];
        WindowPicture.Read(gd, window);
        var picture = new Color[box.Width * box.Height];
        for (int y = 0; y < box.Height; y++)
            Array.Copy(window, (box.Y + y) * w + box.X, picture, y * box.Width, box.Width);
        string choice = _line.Line.Choices[_choice];
        if (_choices.Count != 0)
        {
            using var t = new Texture2D(gd, box.Width, box.Height);
            t.SetData(picture);
            using var file = File.Create(Path.Combine(_folder, $"{_line.Line.Key}_{_choice}.png"));
            t.SaveAsPng(file, box.Width, box.Height);
        }
        _seen.Add((picture, choice));
    }

    private void Tell(EffectPreviews.SceneState state)
    {
        var s = _line.Line;
        if (_seen.Count < 2 || state != EffectPreviews.SceneState.Ready)
        {
            _said.Add($"{s.Key}: NO PICTURE ({state})");
            return;
        }
        double alone = Changed(_seen[0].Picture, _seen[^1].Picture), least = 1;
        var parts = new List<string>();
        for (int i = 1; i < _seen.Count - 1; i++)
        {
            double part = Changed(_seen[i - 1].Picture, _seen[i].Picture);
            if (!kAlike.Contains($"{s.Key} {_seen[i].Choice}"))
                least = Math.Min(least, part);
            parts.Add($"{_seen[i].Choice} {part * 100:0.00} %");
        }
        string verdict = !s.Available ? "OFF NOW" : least < Math.Max(kSeen, alone * 2) ? "NOT SEEN" : "seen";
        _said.Add($"{s.Key}: {verdict}; from {_seen[0].Choice}: {string.Join(", ", parts)}; by itself {alone * 100:0.00} %");
    }

    private static double Changed(Color[] a, Color[] b)
    {
        if (a.Length != b.Length)
            return 1;
        int n = 0;
        for (int i = 0; i < a.Length; i++)
            if (Math.Abs(a[i].R - b[i].R) > kLevels || Math.Abs(a[i].G - b[i].G) > kLevels || Math.Abs(a[i].B - b[i].B) > kLevels)
                n++;
        return n / (double)a.Length;
    }
}
