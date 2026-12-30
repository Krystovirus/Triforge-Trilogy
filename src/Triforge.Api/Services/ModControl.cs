using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.Presentation.Input;

namespace Triforge.Api;

/// <summary>
/// A control of the mod's own (<see cref="ModContext.AddControl(string, string, string, ControlInput, ControlInput)"/>): a key
/// and a controller input, or several held together. The options' Change buttons shows it under the mod's name, and the player
/// changes it there as the game's buttons; their choice is kept with the mod's settings.
/// <code>
/// using Microsoft.Xna.Framework.Input;
///
/// var journal = ctx.AddControl("journal", "Open the journal", "What happened in Hyrule today.",
///     ControlInput.OfKey(Keys.J), ControlInput.OfController("L2"));
/// journal.Pressed.Subscribe(() => Game.Ui.Notifications.Show(null, 0, "Journal", "Nothing new today"));
/// </code>
/// Read by the game's frames, it is kept in the replays and the bug reports as the game's buttons are: what it changes in the
/// game happens again the same.
/// </summary>
public sealed class ModControl
{
    internal readonly ExtraControl Binding;

    internal ModControl(Mod mod, ModSettings settings, string id, string name, string help, ControlInput[] keyboard, ControlInput[] controller)
    {
        (Mod, Id, Name, Help) = (mod, id, name, help ?? "");
        Binding = new ExtraControl
        {
            Key = $"{mod.Id}.{id}", Owner = mod.Name, Name = name, Help = Help,
            DefaultKeyboard = Raw(keyboard), DefaultController = Raw(controller),
            Keyboard = Read(settings, At(true)), Controller = Read(settings, At(false)),
            Save = () =>
            {
                Write(settings, At(true), Binding.Keyboard);
                Write(settings, At(false), Binding.Controller);
            },
        };
        Pressed = new GameEvent($"{mod.Id}.{id}.Pressed");
        Released = new GameEvent($"{mod.Id}.{id}.Released");
    }

    /// <summary>The mod that added it.</summary>
    public Mod Mod { get; }

    /// <summary>Its name in the mod's settings, never shown.</summary>
    public string Id { get; }

    /// <summary>Its name as the player reads it.</summary>
    public string Name { get; }

    /// <summary>What it does, shown under the list when its line is chosen.</summary>
    public string Help { get; }

    /// <summary>
    /// What does it on the keyboard now: one key, or several held together; empty: nothing. The mod's own choice is left out
    /// while that key already does something else (a button of the game, a shortcut, another mod's control).
    /// </summary>
    public IReadOnlyList<ControlInput> Keyboard => Api(Binding.Inputs(true));

    /// <summary>What does it on a controller now: one input, or several held together; empty: nothing.</summary>
    public IReadOnlyList<ControlInput> Controller => Api(Binding.Inputs(false));

    /// <summary>What does it on the keyboard, as the player reads it ("T", "Left Shift + K"); empty: nothing.</summary>
    public string KeyboardText => Text(Keyboard);

    /// <summary>What does it on a controller, as the player reads it ("RT", "LB + RB"); empty: nothing.</summary>
    public string ControllerText => Text(Controller);

    /// <summary>
    /// The player put a button for it on the screen of their phone (the options' Touch tab): it does it as a key would. Without one,
    /// nor a controller, a phone has nothing to press for it: what matters there needs another way (a line of a menu).
    /// </summary>
    public bool IsOnTouchScreen => TouchPad.Has(Binding.Key);

    private static string Text(IReadOnlyList<ControlInput> inputs) => string.Join(" + ", inputs.Select(i => i.Name));

    /// <summary>It is held, for the coming frame of the game.</summary>
    public bool IsHeld { get; private set; }

    /// <summary>It was not held at the frame before, and is now.</summary>
    public bool IsPressed { get; private set; }

    /// <summary>It was held at the frame before, and is no longer.</summary>
    public bool IsReleased { get; private set; }

    /// <summary>
    /// It is held at this very moment, whatever the game does (paused, a screen open): for the mod's own screens. What it changes
    /// in the game itself goes by <see cref="IsHeld"/> or <see cref="Pressed"/>.
    /// </summary>
    public bool IsHeldNow => Binding.Held(PlayerKeys.State);

    /// <summary>It has just been pressed (as the coming frame of the game begins, never while the game is paused).</summary>
    public GameEvent Pressed { get; }

    /// <summary>It has just been let go.</summary>
    public GameEvent Released { get; }

    /// <summary>
    /// Sets what does it: one input, or up to four held together, all keyboard or all controller (that side is replaced), and
    /// keeps it. Returns null, or why they were refused.
    /// </summary>
    public string Set(params ControlInput[] inputs)
    {
        if (GameControls.Refused(inputs, Binding) is { } why)
            return why;
        ExtraControls.Set(Binding, inputs[0].IsKeyboard, Raw(inputs));
        return null;
    }

    /// <summary>Nothing does it on the keyboard (or on a controller) any more.</summary>
    public void Clear(bool keyboard) => ExtraControls.Set(Binding, keyboard, Array.Empty<InputBinding>());

    /// <summary>It is again as the mod made it, on both sides.</summary>
    public void Reset()
    {
        ExtraControls.Set(Binding, true, null);
        ExtraControls.Set(Binding, false, null);
    }

    /// <summary>The coming frame of the game: held or not.</summary>
    internal void Frame(bool held)
    {
        (IsPressed, IsReleased, IsHeld) = (held && !IsHeld, !held && IsHeld, held);
        if (IsPressed) Pressed.Raise();
        if (IsReleased) Released.Raise();
    }

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;

    private string At(bool keyboard) => $"control.{Id}.{(keyboard ? "keyboard" : "controller")}";

    internal static InputBinding[] Raw(ControlInput[] inputs) =>
        (inputs ?? Array.Empty<ControlInput>()).Where(i => i != null).Select(i => i.Binding).Distinct().Take(InputBindings.Together).ToArray();

    internal static List<ControlInput> Api(InputBinding[] inputs) => inputs.Where(b => !b.IsNone).Select(ControlInput.From).ToList();

    // (null: as the mod made it; empty: nothing)
    private static InputBinding[] Read(ModSettings settings, string key) =>
        settings.Get<string>(key) is { } words ? Raw(words.Split('&').Select(ControlInput.Parse).ToArray()) : null;

    private static void Write(ModSettings settings, string key, InputBinding[] inputs)
    {
        if (inputs != null)
            settings.Set(key, string.Join(" & ", Api(inputs).Select(i => i.Word)));
        else if (settings.Has(key))
            settings.Remove(key);
    }
}
