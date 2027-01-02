using System;
using System.Collections.Generic;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A sprite of one's own made from one of the game's types (the GD Editor's Duplicate, "New enemy"): the type's code
/// and pictures with its own hit points, contact damage, prize pack, speed, size, colours and look. Placed on the maps where a
/// sprite of its base type stands (<see cref="PlaceInRoom"/>, <see cref="PlaceInArea"/>), it gets its numbers as the
/// game sets that sprite up; the other sprites of the type stay the game's.
/// </summary>
public sealed class SpriteVariant
{
    /// <summary>A variant of a game type, with that type's numbers until some are given.</summary>
    public SpriteVariant(SpriteId baseType) => Base = baseType;

    /// <summary>The game's type it is made from (its code, its pictures).</summary>
    public SpriteId Base { get; }
    /// <summary>Another enemy of the game it behaves as: a soldier that moves as a Stalfos. It keeps its pictures, its place and its figures; how
    /// it moves, what it runs into and how it takes a weapon are the other one's. Null: as <see cref="Base"/>. Which ones may: <see cref="SupportsBorrowedBehavior"/>.</summary>
    public SpriteId? BehaviorType { get; set; }

    /// <summary>The game's type it is made as: <see cref="BehaviorType"/> when it may be borrowed, else <see cref="Base"/>.</summary>
    public SpriteId NativeType => BehaviorType is { } type && CanBorrowBehavior(Base, type) ? type : Base;

    /// <summary>An enemy whose behavior another one can take: those that need neither a room of their own nor other parts.</summary>
    public static bool SupportsBorrowedBehavior(SpriteId type) => (EnemyId)type is
        EnemyId.Octorok or EnemyId.OctorokFourWay or EnemyId.Moblin or
        EnemyId.BlueSwordSoldier or EnemyId.GreenSwordSoldier or EnemyId.RedSpearSoldier or
        EnemyId.AssaultSoldier or EnemyId.GreenSpearSoldier or EnemyId.BlueArcher or
        EnemyId.GreenKnifeSoldier or EnemyId.Rat or EnemyId.Rope or EnemyId.Keese or
        EnemyId.Stalfos or EnemyId.GreenStalfos or EnemyId.YellowStalfos or
        EnemyId.Gibdo or EnemyId.BlueZazak or EnemyId.RedZazak or EnemyId.Pengator or
        EnemyId.WalkingZora or EnemyId.Lynel or EnemyId.Tektite or
        EnemyId.Raven or EnemyId.Vulture or EnemyId.Buzzblob or EnemyId.Snapdragon or
        EnemyId.Hinox or EnemyId.MiniHelmasaur or EnemyId.MiniMoldorm or EnemyId.Ropa or
        EnemyId.HardhatBeetle or EnemyId.Popo or EnemyId.Popo2 or EnemyId.Crab or
        EnemyId.Kodongo or EnemyId.Terrorpin or EnemyId.Blob or EnemyId.Wizzrobe;

    /// <summary>A sprite that can take another one's behavior: the ordinary enemies, not bosses, people, traps nor shots.</summary>
    public static bool SupportsBehaviorAppearance(SpriteId type) => Enum.IsDefined((EnemyId)type);
    /// <summary>The first can behave as the second.</summary>
    public static bool CanBorrowBehavior(SpriteId appearance, SpriteId behavior) =>
        SupportsBehaviorAppearance(appearance) && SupportsBorrowedBehavior(behavior);

    /// <summary>Makes one appear there. <paramref name="onReady"/> is called with it once it has all that is its own.</summary>
    public Sprite Spawn(int x, int y, Action<Sprite> onReady = null) =>
        Game.Sprites[NativeType].Spawn(x, y, actor =>
        {
            if (NativeType == Base) OwnGraphics.GivePlacedActor(actor); else OwnGraphics.GiveActor(actor);
            GiveTo(actor);
            onReady?.Invoke(actor);
        });
    /// <summary>Its hit points (null: its type's).</summary>
    public int? Health { get; set; }
    /// <summary>The damage it does by touching Link (0-15, the game's classes; null: its type's).</summary>
    public int? ContactDamage { get; set; }
    /// <summary>Its prize pack (0-7; null: its type's).</summary>
    public int? PrizePack { get; set; }
    /// <summary>Its speed in percent of the native movement (100 the same, 200 twice; null: its type's).</summary>
    public int? Speed { get; set; }
    /// <summary>Its size: 1.00 the game's, 0.25 to 4 (its picture and its hit box, as <see cref="Actor.Scale"/>; null: its type's).</summary>
    public double? Scale { get; set; }
    /// <summary>Its 15 colours of its palette, BGR555 (null: its type's).</summary>
    public IReadOnlyList<int> Colors { get; set; }
    /// <summary>Its look of its own (null: the game's pictures).</summary>
    public ILook Look { get; set; }
    /// <summary>How its pictures are drawn: see-through, other colors, an effect (null: as its type).</summary>
    public EntityMaterial Material { get; set; }
    /// <summary>Default attacks and tactics. Null inherits the base enemy's database default.</summary>
    public EnemyCombatSettings Combat
    {
        get => _combat;
        set
        {
            _combat = value;
            if (value != null) EnemyCombatLibrary.VariantHasOne();
        }
    }
    private EnemyCombatSettings _combat;
    /// <summary>Its traits (<see cref="Trait"/>), on top of its numbers.</summary>
    public IList<Trait> Traits { get; } = new List<Trait>();

    /// <summary>The game sprite of its base type at tile (x, y) of a room (16-pixel tiles, 0-31) is this variant.</summary>
    public void PlaceInRoom(RoomId room, int x, int y) => PlaceInRoom((int)room, x, y);
    internal void PlaceInRoom(int room, int x, int y) => SpriteVariants.Place(SpriteVariants.RoomKey(room, x, y), this);

    /// <summary>The game sprite of its base type at tile (x, y) of an area (16-pixel tiles from its top left) is this variant.</summary>
    public void PlaceInArea(AreaId area, int x, int y) => SpriteVariants.Place(SpriteVariants.AreaKey((int)area, x, y), this);

    /// <summary>The sprite at tile (x, y) of a room the game's again.</summary>
    public static void ClearRoomPlace(RoomId room, int x, int y) => ClearRoomPlace((int)room, x, y);
    internal static void ClearRoomPlace(int room, int x, int y) => SpriteVariants.Place(SpriteVariants.RoomKey(room, x, y), null);

    /// <summary>The sprite at tile (x, y) of an area the game's again.</summary>
    public static void ClearAreaPlace(AreaId area, int x, int y) => SpriteVariants.Place(SpriteVariants.AreaKey((int)area, x, y), null);

    /// <summary>A sprite already on the map becomes this variant. It must be of its <see cref="NativeType"/>.</summary>
    public void GiveTo(Sprite actor) => SpriteVariants.Apply(actor, this);

    /// <summary>The variant a sprite of the map is; null: none.</summary>
    public static SpriteVariant Of(Sprite actor) => SpriteVariants.Of(actor);

    /// <summary>Gives it the number the event commands know it by (<see cref="Find"/>).</summary>
    public void Register(int number) => SpriteVariants.Register(number, this);

    /// <summary>The variant of that number; null: none.</summary>
    public static SpriteVariant Find(int number) => SpriteVariants.Find(number);

    /// <summary>No variant has a number any more.</summary>
    public static void ClearNumbers() => SpriteVariants.ClearRegistered();

    /// <summary>Every place of every variant the game's again, and no variant has a number any more.</summary>
    public static void ClearAll() => SpriteVariants.Clear();
}
