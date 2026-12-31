using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Link's counters past the game's limits: more hearts, a bigger magic meter, more rupees, bombs and arrows. Set
/// them in Load; they hold for every game file. Once one is set, Link's values are the real ones
/// (any size) and the HUD makes room for them: wider numbers, the hearts moved right, up to 4 rows of hearts on the
/// HUD and more drawn below. The game's code keeps working on a stand-in of each value in its own range, so its tests (full health, enough magic, enough rupees...) mean the same.
/// </summary>
public sealed partial class LinkLimits
{
    /// <summary>The one LinkLimits (<c>Game</c> gives it).</summary>
    internal static readonly LinkLimits Instance = new();

    private LinkLimits() { }

    private bool s_lifted;

    /// <summary>Most hearts heart containers and pieces can give (game: 20).</summary>
    public int MaxHearts
    {
        get => ExtStats.HeartLimit / 8;
        set { ExtStats.HeartLimit = Math.Max(value, 1) * 8; Lift(); }
    }

    /// <summary>
    /// Magic units in a full meter (game: 128). Items cost what they cost in the game (the fire rod 8, half with
    /// the magic upgrade), so a bigger meter lasts longer; jars and refills fill the same share of the meter.
    /// </summary>
    public int MaxMagic
    {
        get => ExtStats.MaxMagic;
        set { ExtStats.MaxMagic = Math.Max(value, 1); Lift(); }
    }

    /// <summary>Most rupees (game: 999, or 9999 with the "carry more rupees" option); the HUD shows as many digits.</summary>
    public int MaxRupees
    {
        get => ExtStats.RupeeMax;
        set { ExtStats.RupeeLimit = Math.Max(value, 1); Lift(); }
    }

    /// <summary>Most bombs; null: the game's, by upgrade level (10 to 50).</summary>
    public int? MaxBombs
    {
        get => ExtStats.BombLimit < 0 ? null : ExtStats.BombLimit;
        set { ExtStats.BombLimit = value is int v ? Math.Max(v, 0) : -1; Lift(); }
    }

    /// <summary>Most arrows; null: the game's, by upgrade level (30 to 70).</summary>
    public int? MaxArrows
    {
        get => ExtStats.ArrowLimit < 0 ? null : ExtStats.ArrowLimit;
        set { ExtStats.ArrowLimit = value is int v ? Math.Max(v, 0) : -1; Lift(); }
    }

    /// <summary>
    /// Ancillae at once (Link's and the game's projectiles and effects: bombs, arrows, boomerang, fire, sparkles...;
    /// game: 10). Past 10, when the game finds none of its slots free it takes an extra one instead of giving up or
    /// overwriting a sparkle; the extra ones run the game's own code and draw with no OAM limit. Each item's own cap
    /// (two bombs on the ground...) stays the game's. Does not change Link's counters (not a "lift" of those).
    /// </summary>
    public int MaxAncillas
    {
        get => ExtAncillaSlots.MaxAncillae;
        set => ExtAncillaSlots.MaxAncillae = Math.Max(value, 10);
    }

    /// <summary>
    /// Garnish at once (the small effects: debris, splashes, fire trails, sparkles of sprites; game: 30). Past 30, the
    /// game takes an extra slot instead of giving up or overwriting its oldest one.
    /// </summary>
    public int MaxGarnish
    {
        get => ExtAncillaSlots.MaxGarnish;
        set => ExtAncillaSlots.MaxGarnish = Math.Max(value, 30);
    }

    // True once a mod set a limit: the real values are kept here.
    internal bool Lifted => s_lifted;

    private void Lift()
    {
        s_lifted = true;
        if (ExtStats.On)
        {
            ExtStats.Pull();   // a limit changed during play: the values go into the new range
            ExtStats.Push();
        }
    }

    // ---- The game file's real values (with the game file and save states) ----

    internal void FileStarted()
    {
        if (!s_lifted)
            return;
        ExtStats.On = true;
        ExtStats.Load(ModLoader.CoreFileData.Get<int[]>("Stats"));
    }

    internal void Stop() => ExtStats.On = false;

    internal void ToFileData()
    {
        if (ExtStats.On)
            ModLoader.CoreFileData.Set("Stats", ExtStats.Save());
    }

    /// <summary>Before a game frame: the game's stand-ins of the real values.</summary>
    internal void BeforeFrame()
    {
        if (ExtStats.On)
            ExtStats.Push();
    }

    /// <summary>After a game frame: what the game did to the stand-ins.</summary>
    internal void AfterFrame()
    {
        if (main_module_index < 0x05)
            ExtStats.On = false;   // title and file select: no game file played (the next one starts afresh)
        if (!ExtStats.On)
            return;
        ExtStats.Pull();
    }
}
