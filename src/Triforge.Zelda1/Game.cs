using Triforge.Zelda1.Actors;
using Triforge.Classic;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1;

/// <summary>What the player may have otherwise than in 1986.</summary>
internal sealed class GameEnhancements
{
    public bool RedCandleLightsDarkRooms { get; set; }
    public bool ReduceFlashing { get; set; }
    /// <summary>1 as in 1986, 5 the fastest.</summary>
    public int TextSpeed { get; set; } = 1;
}

internal sealed class Game
{
    public static class Cheats
    {
        public static bool SpeedUp = false;
        public static bool GodMode = false;
        public static bool NoClip = false;
    }

    /// <summary>What the player has made easier (not of the game's states: it stays as he has it).</summary>
    public static readonly ClassicHelp Help = new();

    public Link Link = null!;
    public readonly Sound Sound = new();
    public readonly GameEnhancements Enhancements = new();
    public readonly Input Input = new();
    public World World;

    public int FrameCounter { get; private set; }

    public Game()
    {
        World = new World(this);
    }

    public void Update()
    {
        ++FrameCounter;
        (Enhancements.TextSpeed, Enhancements.RedCandleLightsDarkRooms) = (Help.FastTexts ? 5 : 1, Help.LitRooms);
        World.Update();
        if (World.IsPlayed && World.Profile is { Hearts: > 0 } now)
        {
            if (Help.HeartsBack != 0 && World.Goes && FrameCounter % ClassicHelp.Pace(Help.HeartsBack) == 0 && now.Hearts < (now.Items[ItemSlot.HeartContainers] << 8) - 1) World.FillHearts(0x80);
            if (Help.EndlessRupees) (now.Items[ItemSlot.Rupees], now.Items[ItemSlot.RupeesToSubtract]) = (255, 0);
        }
        Input.Update();
    }

    /// <summary>A frame goes by without the game (the title).</summary>
    public void Pass()
    {
        ++FrameCounter;
        Input.Update();
    }

    public void Draw() => World.Draw();

    // JOE: TODO: Move to TryShoot pattern?
    public ObjectSlot ShootFireball(ObjType type, int x, int y)
    {
        if (World.TryFindEmptyMonsterSlot(out var slot))
        {
            var fireball = new FireballProjectile(this, type, x + 4, y, 1.75f);
            World.SetObject(slot, fireball);
            return slot;
        }

        return ObjectSlot.NoneFound;
    }

    public void AutoSave() => SaveFolder.SaveProfiles();
}
