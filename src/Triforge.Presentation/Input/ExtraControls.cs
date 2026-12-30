using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Input;

/// <summary>
/// A control of a mod's own, beside the game's buttons and Triforge's shortcuts: one input, or several held together, on the
/// keyboard and on a controller. The options' Change buttons shows it and changes it as the others.
/// </summary>
internal sealed class ExtraControl
{
    /// <summary>Its name in the settings of the touch screen's buttons ("LivingWorld.weather").</summary>
    public string Key { get; init; }

    /// <summary>Whose it is (the mod's name), its name and what it does, as shown.</summary>
    public string Owner { get; init; }
    public string Name { get; init; }
    public string Help { get; init; }

    public InputBinding[] DefaultKeyboard { get; init; } = Array.Empty<InputBinding>();
    public InputBinding[] DefaultController { get; init; } = Array.Empty<InputBinding>();

    /// <summary>The player's own choice on each side; null: as the mod made it, empty: nothing.</summary>
    public InputBinding[] Keyboard { get; set; }
    public InputBinding[] Controller { get; set; }

    /// <summary>Keeps the player's choice.</summary>
    public Action Save { get; init; }

    /// <summary>What does it on one side; empty: nothing. The mod's own, alone, gives way to whatever else has that input.</summary>
    public InputBinding[] Inputs(bool keyboard)
    {
        if ((keyboard ? Keyboard : Controller) is { } chosen)
            return chosen;
        var own = keyboard ? DefaultKeyboard : DefaultController;
        return own.Length == 1 && ExtraControls.HasOtherUse(own[0], this) ? Array.Empty<InputBinding>() : own;
    }

    /// <summary>Its inputs are held now, all of them on one side (not on another player's controller), or the touch screen's button the player gave it.</summary>
    public bool Held(KeyboardState kb) => InputBindings.AllHeld(Inputs(true), kb) || InputBindings.AllHeld(Inputs(false), kb, link: true) || TouchPad.Holds(Key);
}

/// <summary>The mods' own controls, in the order they were added.</summary>
internal static class ExtraControls
{
    private static readonly List<ExtraControl> s_all = new();

    public static IReadOnlyList<ExtraControl> All => s_all;

    public static void Add(ExtraControl c)
    {
        s_all.Add(c);
        InputBindings.Told();
    }

    /// <summary>Sets what does it on one side (empty: nothing; null: as the mod made it) and keeps it.</summary>
    public static void Set(ExtraControl c, bool keyboard, InputBinding[] inputs)
    {
        if (keyboard) c.Keyboard = inputs; else c.Controller = inputs;
        c.Save?.Invoke();
        InputBindings.Told();
    }

    /// <summary>All of them as their mods made them.</summary>
    public static void Reset()
    {
        foreach (var c in s_all)
        {
            (c.Keyboard, c.Controller) = (null, null);
            c.Save?.Invoke();
        }
    }

    // One input alone already does something else: a button of the game, something of Triforge's, a control added before.
    internal static bool HasOtherUse(InputBinding b, ExtraControl of) =>
        Array.IndexOf(b.IsKeyboard ? InputBindings.Keyboard : InputBindings.Controller, b) >= 0
        || InputBindings.ReservedBy(b, of) != null;

    /// <summary>The control that input does alone, among those before <paramref name="until"/> (null: all of them).</summary>
    internal static ExtraControl Of(InputBinding b, ExtraControl until = null)
    {
        foreach (var c in s_all)
        {
            if (c == until)
                break;
            if (c.Inputs(b.IsKeyboard) is [var one] && one == b)
                return c;
        }
        return until == null ? null : s_all.SkipWhile(c => c != until).Skip(1)
            .FirstOrDefault(c => (b.IsKeyboard ? c.Keyboard : c.Controller) is [var one] && one == b);   // (one after it, that the player chose)
    }
}
