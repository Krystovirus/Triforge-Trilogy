// What the GD Editor's part of the game still takes from the engine, that no mod can do yet: each one here is a member of the public API to
// make (docs/dev/todo.md, "The GD Editor through the public API alone"). Only for this check, it never runs. Nothing is added here: what is new is
// made public instead.
using System;
using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.ZeldaGame
{
    internal static class SpriteMakers { public static void Set(int slot, int maker) { } }
    internal static class RoomStore { public const int GameRooms = 320; }
}

namespace Triforge.Modding
{
    internal static class Engine   // (methods of public classes, not public)
    {
        public static void MakeReady(this Shot shot, Api.Sprite made) { }
        public static void EquipPracticeItems(this ModItemRegistry items, IEnumerable<ModItemType> all, ModItemType selected) { }
        public static ModWeapon Add(this WeaponRegistry weapons, Mod owner, string id, string name) => null;
    }

    internal static class OwnGraphics
    {
        public static bool GiveActor(Api.Sprite actor) => false;
        public static bool GivePlacedActor(Api.Sprite actor) => false;
    }

    internal sealed class EnemySkinLook : ILook
    {
        public EnemySkinLook(SpriteId type) { }
        public bool HasPictures => false;
        public void Draw(Actor actor, int priority) { }
        public static ModImage Recolor(SpriteFrame frame, ushort[] colors) => null;
    }

    internal sealed class EnemyWalkPresentation : ILook   // (an enemy moved by an attack plan walks with its own pictures, the way it goes: GitHub #176)
    {
        public EnemyWalkPresentation(Api.Sprite actor) { }
        public Facing Direction => default;
        public int Ticks => 0;
        public static (byte X, byte Y, byte Z) PartsOf(Actor actor) => default;
        public void Observe(Actor actor, int x, int y, (byte X, byte Y, byte Z) parts) { }
        public bool CanDraw(ILook active) => false;
        public void Draw(Actor actor, int priority) { }
    }

    internal static class SpritePlacementArt
    {
        public static int PaletteOf(SpriteId type, SpriteFrame frame) => 0;
        public static bool UseFieldFigure(SpriteId type) => false;
        public static (SpritePictures Pictures, SpriteFrame Frame)? Reference(SpriteId type, bool indoors = false) => null;
    }

    internal static class Glitter
    {
        public static ParticleSystem Stars => null;
        public static ParticleSystem Sparks => null;
        public static ParticleSystem Dust => null;
        public static void At(ParticleSystem p, int x, int y, int count) { }
        public static void Burst(Api.Sprite s, ParticleSystem p) { }
    }

    internal static class ItemEffectRunner
    {
        public static void Cast(ProjectItems.Item item, ItemUse use, Action afterHook = null) { }
    }

    internal static class ModHost
    {
        public static class World { public static bool FlashesOff => false; }
    }
}
