using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Presentation.Ui;

namespace Triforge.Presentation.Input;

/// <summary>
/// What a button of the touch screen can do (<see cref="TouchPad"/>): a button of the Super Nintendo's controller, one of Triforge's shortcuts
/// (a state saved, a picture...), or a control of a mod's own (<see cref="ExtraControls"/>), which a phone has no key for. Each by a name of its
/// own, kept in the settings.
/// </summary>
internal static class TouchActions
{
    /// <summary>The button is not there.</summary>
    public const string Nothing = "None";

    /// <summary>A moment marked for a bug report; the game saved, then back to the game files.</summary>
    public const string Mark = "Mark", Quit = "Quit";

    private static readonly SnesButton[] s_buttons =
    {
        SnesButton.A, SnesButton.B, SnesButton.X, SnesButton.Y, SnesButton.L, SnesButton.R, SnesButton.Start, SnesButton.Select,
    };

    /// <summary>The controller's button of that name, or null.</summary>
    public static SnesButton? ButtonOf(string act)
    {
        foreach (var b in s_buttons)
            if (b.ToString() == act)
                return b;
        return null;
    }

    /// <summary>Everything a button can do now: its name in the settings, how the player reads it.</summary>
    public static IEnumerable<(string Act, string Name)> All()
    {
        foreach (var b in s_buttons)
            yield return (b.ToString(), $"{b}: {ButtonsScreen.WhatOf(b)}");
        yield return (nameof(Shortcut.SaveState), EngineTexts.ButtonsSaveState);
        yield return (nameof(Shortcut.LoadState), EngineTexts.ButtonsLoadState);
        yield return (nameof(Shortcut.Turbo), $"{EngineTexts.ButtonsTurbo}: {EngineTexts.ButtonsTurboWhat}");
        yield return (nameof(Shortcut.Screenshot), EngineTexts.ButtonsPicture);
        yield return (nameof(Shortcut.Talk), $"{EngineTexts.ButtonsTalk}: {EngineTexts.ButtonsTalkWhat}");
        yield return (nameof(Shortcut.FourthItem), $"{EngineTexts.ButtonsFourthItem}: {EngineTexts.ButtonsFourthItemWhat}");
        yield return (Quit, EngineTexts.ButtonsQuit);
        yield return (Mark, EngineTexts.ButtonsMark);
        foreach (var c in ExtraControls.All)
            if (c.Key != null)
                yield return (c.Key, $"{c.Name} ({c.Owner})");
    }

    /// <summary>What is written on a button that does that; null: nothing does it now (a mod that is off).</summary>
    public static string Label(string act) => act switch
    {
        nameof(Shortcut.SaveState) => EngineTexts.TouchSaveState,
        nameof(Shortcut.LoadState) => EngineTexts.TouchLoadState,
        nameof(Shortcut.Turbo) => EngineTexts.ButtonsTurbo,
        nameof(Shortcut.Screenshot) => EngineTexts.TouchPicture,
        nameof(Shortcut.Talk) => EngineTexts.ButtonsTalk,
        nameof(Shortcut.FourthItem) => EngineTexts.TouchFourthItem,
        Quit => EngineTexts.TouchQuit,
        Mark => EngineTexts.TouchMark,
        _ => ButtonOf(act)?.ToString() ?? ExtraControls.All.FirstOrDefault(c => c.Key == act)?.Name,
    };
}
