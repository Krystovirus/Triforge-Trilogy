using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.Presentation.Input;

namespace Triforge.Api;

/// <summary>What Triforge itself does at an input of the player's choice, beside the game's buttons (<see cref="GameControls.Shortcut"/>).</summary>
public enum GameShortcut
{
    /// <summary>Opens the pause menu (Escape always does too).</summary>
    PauseMenu,
    /// <summary>Saves and goes back to the game files: two to four inputs held together.</summary>
    SaveAndQuit,
    /// <summary>The game runs faster while it is held.</summary>
    Turbo,
    /// <summary>Keeps this exact moment.</summary>
    SaveState,
    /// <summary>Goes back to the moment kept.</summary>
    LoadState,
    /// <summary>A picture of the screen.</summary>
    Screenshot,
    /// <summary>Marks this moment for a bug report.</summary>
    MarkBug,
    /// <summary>Confirms, in the menus only.</summary>
    MenuConfirm,
    /// <summary>Goes back, in the menus only.</summary>
    MenuBack,
    /// <summary>One game played on several devices: small pictures and phrases for the other players.</summary>
    Talk,
    /// <summary>The item put on X in the item menu (the option "Items on L and R"), where it has a button of its own: X is then the map's alone. <see cref="Buttons.FourthItem"/> tells a mod that it is held.</summary>
    FourthItem,
}

// What is not a button of the game: Triforge's own shortcuts, the turbo, the mods' controls; and what is held now.
public sealed partial class GameControls
{
    /// <summary>
    /// What does one of Triforge's own shortcuts on the keyboard or on a controller: one input, or several held together; empty:
    /// nothing (or, for the turbo, the key it comes with: <see cref="TurboIsLeftOfOne"/>).
    /// </summary>
    public IReadOnlyList<ControlInput> Shortcut(GameShortcut what, bool keyboard) => ModControl.Api(Inputs(what, keyboard));

    private static InputBinding[] Inputs(GameShortcut what, bool keyboard) => what switch
    {
        GameShortcut.PauseMenu => InputBindings.MenuInputs(keyboard),
        GameShortcut.SaveAndQuit => InputBindings.QuitInputs(keyboard),
        GameShortcut.MarkBug => InputBindings.MarkInputs(keyboard),
        GameShortcut.MenuConfirm => new[] { InputBindings.InMenus(keyboard)[(int)SnesButton.A] },
        GameShortcut.MenuBack => new[] { InputBindings.InMenus(keyboard)[(int)SnesButton.B] },
        _ => InputBindings.ShortcutInputs(Of(what), keyboard),
    };

    private static Shortcut Of(GameShortcut what) => what switch
    {
        GameShortcut.Turbo => Presentation.Input.Shortcut.Turbo, GameShortcut.SaveState => Presentation.Input.Shortcut.SaveState,
        GameShortcut.LoadState => Presentation.Input.Shortcut.LoadState, GameShortcut.Screenshot => Presentation.Input.Shortcut.Screenshot,
        GameShortcut.Talk => Presentation.Input.Shortcut.Talk, GameShortcut.FourthItem => Presentation.Input.Shortcut.FourthItem,
        _ => throw new ArgumentOutOfRangeException(nameof(what)),
    };

    /// <summary>
    /// The turbo is still on the key it comes with, the one left of 1: it writes another character on each kind of keyboard, so no
    /// <see cref="ControlInput"/> names it.
    /// </summary>
    public bool TurboIsLeftOfOne => InputBindings.TurboHasItsKey;

    /// <summary>
    /// Sets what does one of Triforge's own shortcuts: one input, or up to four held together, all keyboard or all controller (that
    /// side is replaced), and saves. <see cref="GameShortcut.SaveAndQuit"/> takes at least two, what the menus confirm and go back
    /// with only one. Returns null, or why they were refused.
    /// </summary>
    public string SetShortcut(GameShortcut what, params ControlInput[] inputs)
    {
        bool inMenus = what is GameShortcut.MenuConfirm or GameShortcut.MenuBack;
        if (inMenus)
        {
            if (inputs is not { Length: 1 } || inputs[0] == null)
                return Language.Say("One input.");
            int way = Array.IndexOf(inputs[0].IsKeyboard ? InputBindings.Keyboard : InputBindings.Controller, inputs[0].Binding);
            if (way is >= (int)SnesButton.Up and <= (int)SnesButton.Right)
                return $"{inputs[0].Name} moves through the menus.";
            InputBindings.SetInMenus(inputs[0].IsKeyboard, what == GameShortcut.MenuConfirm, inputs[0].Binding);
            return null;
        }
        if (what == GameShortcut.SaveAndQuit && inputs is { Length: 1 })
            return Language.Say("Two to four inputs, held together.");
        if (Refused(inputs, null, what) is { } why)
            return why;
        bool keyboard = inputs[0].IsKeyboard;
        var raw = ModControl.Raw(inputs);
        switch (what)
        {
            case GameShortcut.PauseMenu: InputBindings.SetMenu(keyboard, raw); break;
            case GameShortcut.SaveAndQuit: InputBindings.SetQuit(keyboard, raw); break;
            case GameShortcut.MarkBug: InputBindings.SetMark(keyboard, raw); break;
            default: InputBindings.SetShortcut(Of(what), keyboard, raw); break;
        }
        return null;
    }

    /// <summary>
    /// Nothing does it on the keyboard (or on a controller) any more, and saves. The menus' two are the game's own buttons again.
    /// </summary>
    public void ClearShortcut(GameShortcut what, bool keyboard)
    {
        switch (what)
        {
            case GameShortcut.PauseMenu: InputBindings.SetMenu(keyboard); break;
            case GameShortcut.SaveAndQuit: InputBindings.SetQuit(keyboard, Array.Empty<InputBinding>()); break;
            case GameShortcut.MarkBug: InputBindings.SetMark(keyboard); break;
            case GameShortcut.MenuConfirm or GameShortcut.MenuBack: InputBindings.SetInMenus(keyboard, what == GameShortcut.MenuConfirm, InputBinding.None); break;
            default: InputBindings.SetShortcut(Of(what), keyboard, Array.Empty<InputBinding>()); break;
        }
    }

    /// <summary>Puts every shortcut of Triforge's and every mod's control back as it came, and saves (the game's buttons: <see cref="ResetAll"/>).</summary>
    public void ResetShortcuts() => InputBindings.ResetOthers();

    /// <summary>The inputs of one of Triforge's own shortcuts are held now, all of them.</summary>
    public bool IsHeld(GameShortcut what) => what switch
    {
        GameShortcut.PauseMenu => InputBindings.MenuHeld(PlayerKeys.State),
        GameShortcut.Turbo => InputBindings.ShortcutHeld(Presentation.Input.Shortcut.Turbo, PlayerKeys.State),
        _ => InputBindings.AllHeld(Inputs(what, true), PlayerKeys.State) || InputBindings.AllHeld(Inputs(what, false), PlayerKeys.State),
    };

    // Why inputs cannot do something of Triforge's or of a mod's together (null: they can).
    internal static string Refused(ControlInput[] inputs, ExtraControl of, GameShortcut? what = null)
    {
        if (inputs == null || inputs.Length is < 1 or > InputBindings.Together || Array.Exists(inputs, i => i == null))
            return Language.Say("One input, or up to four held together.");
        bool keyboard = inputs[0].IsKeyboard;
        if (Array.Exists(inputs, i => i.IsKeyboard != keyboard))
            return Language.Say("All on the keyboard, or all on a controller.");
        if (inputs.Length == 1 && Array.IndexOf(keyboard ? InputBindings.Keyboard : InputBindings.Controller, inputs[0].Binding) is >= 0 and var i)
            return $"{inputs[0].Name} alone is the game's {Instance.All[i]}: hold another input with it.";
        foreach (var input in inputs)
            if (InputBindings.ReservedBy(input.Binding, of) is { } kept && !Own(input.Binding))
                return $"{input.Name} is kept for {kept}.";
        return null;

        bool Own(InputBinding b) => what is { } own && (Inputs(own, keyboard) is [var one] && one == b
            || own == GameShortcut.PauseMenu && b == InputBinding.Key(Microsoft.Xna.Framework.Input.Keys.Escape));
    }

    /// <summary>What an input already does beside the game's buttons ("the pause menu", "screenshots", a mod's control), or null: it is free.</summary>
    public string KeptFor(ControlInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return InputBindings.ReservedBy(input.Binding);
    }

    /// <summary>
    /// Binds several buttons of the game at once on one side, and saves: each button named gets that input (null: none), the others
    /// keep theirs. Nothing is swapped nor refused, unlike <see cref="Set"/>: for a mod whose own screen sorts out what clashes
    /// (<see cref="KeptFor"/>).
    /// </summary>
    public void SetAll(bool keyboard, IReadOnlyDictionary<Buttons, ControlInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        foreach (var (button, input) in inputs)
            if (input != null && input.IsKeyboard != keyboard)
                throw new ArgumentException($"{input.Name} is not of the {(keyboard ? "keyboard" : "controller")}", nameof(inputs));
        foreach (var (button, input) in inputs)
            (keyboard ? InputBindings.Keyboard : InputBindings.Controller)[(int)Snes(button)] = input?.Binding ?? InputBinding.None;
        InputBindings.Save();
    }

    // ---- the mods'

    /// <summary>Every control the mods added (<see cref="ModContext.AddControl(string, string, string, ControlInput, ControlInput)"/>), in the order they did.</summary>
    public IReadOnlyList<ModControl> OfMods => ModControls.All;

    /// <summary>
    /// The mod's own screen to change the buttons, in place of Triforge's: what the options' « Change buttons » opens. Null: Triforge's.
    /// </summary>
    public Func<ModHdScreen> ChangeScreen
    {
        get => _changeScreen;
        set
        {
            var mod = value == null ? null : ModLoader.OwnerOf(value.Method.Module.Assembly);
            _changeScreen = value;
            Presentation.Ui.ButtonsScreen.Instead = value == null ? null : () => ModScreens.Instance.Open(new ModMenuEntry(mod, "buttons", null, value, null));
        }
    }
    private Func<ModHdScreen> _changeScreen;

    // ---- the turbo

    /// <summary>
    /// The mod keeps the turbo on, until it is set back to false: the game runs faster, as while the turbo's key is held (how fast is
    /// the player's choice, in the options). The achievements earned meanwhile are not marked clean.
    /// </summary>
    public bool Turbo { get => InputBindings.TurboKept; set => InputBindings.TurboKept = value; }

    /// <summary>The game runs faster now: the turbo's key or button is held, or a mod keeps it on.</summary>
    public bool RunsFaster => InputBindings.RunsFaster;

    // ---- what is held now

    /// <summary>
    /// Every input held now on the keyboard, or on the controllers, whatever it does: to show them, or to take several held together.
    /// Nothing while they are not the game's (<see cref="KeyboardActive"/>, <see cref="ControllersActive"/>).
    /// </summary>
    public IReadOnlyList<ControlInput> HeldInputs(bool keyboard) =>
        (keyboard ? KeyboardActive : ControllersActive) ? InputBindings.HeldNow(keyboard).Distinct().Select(ControlInput.From).ToList() : Array.Empty<ControlInput>();

    /// <summary>The game's buttons held on a touch screen (none on a computer): they are part of <see cref="Held"/>.</summary>
    public Buttons HeldByTouch => (Buttons)(TouchPad.Bits & 0xfff);

    /// <summary>The keyboard and the mouse are the game's: its window is in front.</summary>
    public bool KeyboardActive => InputBindings.WindowActive;

    /// <summary>The controllers are the game's: its window is in front, or the player wants them read behind another one too.</summary>
    public bool ControllersActive => InputBindings.ControllersActive;
}
