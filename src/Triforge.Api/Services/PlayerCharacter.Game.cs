using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The poses the game draws Link's body in (<see cref="PlayerCharacter.Pose"/>), each with its own number of steps
/// (<see cref="PlayerCharacter.StepsOf"/>). His sword, his shield and his shadow come with those that have them.
/// </summary>
public enum BodyPose : byte
{
    Walking = 0, SwordOut = 2, SwordPoking = 3, FallingIntoHole = 4, Recoiling = 5, UsingRod = 6, DrawingBow = 7,
    SprinklingPowder = 8, ThrowingBoomerang = 9, Wading = 10, Digging = 12, Carrying = 13, Throwing = 14, SpinAttacking = 15,
    Lifting = 16, TreadingWater = 17, SwimmingFast = 18, Swimming = 19, Electrocuted = 20, CastingMedallion = 21, Pushing = 22,
    PullingMasterSword = 23, Pulling = 24, ClimbingUp = 25, ClimbingDown = 26, Dying = 27, HoldingUpOneHand = 29,
    HoldingUpBothHands = 30, InBed = 31, FiringHookshot = 32, Bunny = 33, UsingCane = 34, SwingingNet = 35, HoldingSwordUp = 36,
    SwingingSword = 39,
}

/// <summary>The parts the game draws Link in (<see cref="PlayerCharacter.HiddenParts"/>).</summary>
[Flags]
public enum LinkParts
{
    /// <summary>None of him.</summary>
    None = 0,
    /// <summary>His body: head, arms and legs.</summary>
    Body = 1,
    /// <summary>What he holds: his sword, a rod, a cane, the hammer, the bow...</summary>
    Held = 2,
    /// <summary>His shield.</summary>
    Shield = 4,
    /// <summary>What is at his feet: his shadow, tall grass, ripples.</summary>
    Ground = 8,
    /// <summary>All of him, as <see cref="PlayerCharacter.IsHidden"/>.</summary>
    All = Body | Held | Shield | Ground,
}

/// <summary>How the game showed Link in its last frame (<see cref="PlayerCharacter.Shown"/>).</summary>
/// <param name="Pose">The pose of his body.</param>
/// <param name="Step">Its step, from 0 (<see cref="PlayerCharacter.StepsOf"/>).</param>
/// <param name="Facing">Which way he faces.</param>
/// <param name="X">Where he was drawn, world pixels: on stairs a little beside <see cref="PlayerCharacter.X"/>.</param>
/// <param name="Y">The top of his 16 x 24 picture, world pixels, his height above the ground not counted.</param>
/// <param name="Z">His height above the ground.</param>
/// <param name="IsSeen">False while he blinks out after a blow, wears the cape or is out of sight.</param>
public readonly record struct LinkShown(BodyPose Pose, int Step, Facing Facing, int X, int Y, int Z, bool IsSeen);

/// <summary>The game's player states (what Link is doing), for Game.Link.State.</summary>
public enum LinkState : byte
{
    Ground = 0, FallingIntoHole = 1, RecoilWall = 2, SpinAttacking = 3, Swimming = 4, TurtleRock = 5, RecoilOther = 6,
    Electrocution = 7, Ether = 8, Bombos = 9, Quake = 10, FallOffLedge = 12, JumpOffLedgeDiagonal = 14, StartDash = 17,
    StopDash = 18, Hookshot = 19, Mirror = 20, HoldUpItem = 21, AsleepInBed = 22, PermaBunny = 23, ReceivingEther = 25,
    ReceivingBombos = 26, OpeningDesertPalace = 27, TempBunny = 28, PullForRupees = 29, SpinAttackMotion = 30,
}

/// <summary>Which world the player is in.</summary>
public enum WorldKind { LightWorld, DarkWorld, ModWorld }

// Link's part from the game: his place, state, counters, items and progress.
public sealed partial class PlayerCharacter
{
    // ---------------------------------------------------------------- where

    /// <summary>His place along x in world pixels: the left of his 16 x 16 body.</summary>
    public override int X { get => link_x_coord; set => link_x_coord = (ushort)value; }
    /// <summary>His place along y in world pixels: the top of his 16 x 16 body.</summary>
    public override int Y { get => link_y_coord; set => link_y_coord = (ushort)value; }
    /// <summary>Height above the ground (jumping, falling from a ledge...).</summary>
    public override int Z { get => (short)link_z_coord < 0 ? 0 : link_z_coord; set => link_z_coord = (ushort)value; }
    /// <summary>The floor Link is on in rooms with two levels: 0 the upper, 1 the lower (sprites count it the same way).</summary>
    public override int Floor { get => link_is_on_lower_level; set => link_is_on_lower_level = (byte)value; }

    /// <summary>His position on the game's 256-wide view (the wide sides are negative / past 256), his body's top left.</summary>
    public int ScreenX => X - GameCamera.Instance.X;
    /// <summary>His place on the game's view, y.</summary>
    public int ScreenY => Y - GameCamera.Instance.Y;
    /// <summary>His middle on the game's view (his body, raised by his height): to draw around him.</summary>
    public (int X, int Y) ScreenCenter => (ScreenX + 8, ScreenY + 12 - Z);
    /// <summary>
    /// Link as the game drew him this frame (his body, his sword and shield; not the items he holds out), its top left
    /// from his place (<see cref="Actor.X"/>, <see cref="Actor.Y"/>): to show him elsewhere (another player's screen, a
    /// replay's ghost). Null when he is not drawn, and on the first call (the game starts noting his pieces then).
    /// </summary>
    public ActorPicture Picture() =>
        GraphicsRegistry.Instance.OwnedPicture(0, X - BG2HOFS_copy2, Y - BG2VOFS_copy2);

    /// <summary>
    /// His middle where the picture shows him: <see cref="ScreenCenter"/> moved as the wide camera moves the world.
    /// For HD screens drawn around him (UiPainter.GamePoint); Game.Graphics.DrawScreen takes ScreenCenter.
    /// </summary>
    public (int X, int Y) PictureCenter
    {
        get
        {
            var ppu = ZeldaRtl.Env.ppu;
            var (x, y) = ScreenCenter;
            return (x - ppu.viewShiftX, y + ppu.viewShiftY);
        }
    }

    // the dungeon as the game counts them (2 Eastern... 13 Ganon's Tower; 0-1 the castle and sewers), -1 outside
    // (Game.World.CurrentDungeon)
    internal int Dungeon => WorldRegistry.Instance.IsIndoors && cur_palace_index_x2 != 0xff ? cur_palace_index_x2 >> 1 : -1;

    /// <summary>
    /// Start would open the item menu now: he walks around and is free (no medallion spell, not held still, the menu
    /// not blocked, outdoors no special entrance opening). Where he is: <see cref="Game.World"/>.
    /// </summary>
    public bool CanOpenMenu => WorldRegistry.Instance.IsPlaying &&
        (flag_custom_spell_anim_active | flag_is_link_immobilized | flag_block_link_menu |
         (main_module_index != 0x07 ? trigger_special_entrance : 0)) == 0;

    // ---------------------------------------------------------------- what he is doing (to draw him yourself, see IsHidden)

    /// <summary>
    /// True: the game no longer draws Link (his body, shield, sword and what he holds); the mod draws him, e.g.
    /// with Game.Graphics.DrawWorld at (X, Y - Z) from Game.Events.Frame.Ended, picking its picture from the properties
    /// below. Any size, any number of poses and frames.
    /// </summary>
    public bool IsHidden { get => ModHost.Player.LinkHidden; set => ModHost.Player.LinkHidden = value; }
    /// <summary>
    /// The parts of him the game does not draw: his body alone, so that a mod's own body has the game's sword and shield, or his
    /// sword alone. It stays until set back. He strikes, blocks and is hurt as ever.
    /// <code>
    /// Game.Link.HiddenParts = LinkParts.Shield;   // his shield on his back: not seen, it still blocks
    /// </code>
    /// </summary>
    public LinkParts HiddenParts { get => (LinkParts)ModHost.Player.HiddenLinkParts; set => ModHost.Player.HiddenLinkParts = (int)(value & LinkParts.All); }

    /// <summary>
    /// How the game showed him in its last frame: the pose it chose, whatever he does, also while a mod hides him
    /// (<see cref="IsHidden"/>, <see cref="HiddenParts"/>). To draw a mod's picture for each pose.
    /// </summary>
    public LinkShown Shown => new((BodyPose)Triforge.ZeldaGame.LinkParts.Pose, Triforge.ZeldaGame.LinkParts.Step, (Facing)(Triforge.ZeldaGame.LinkParts.Facing >> 1),
        Triforge.ZeldaGame.LinkParts.X, Triforge.ZeldaGame.LinkParts.Y, Z, Triforge.ZeldaGame.LinkParts.Seen);

    private Func<LinkShown, ActorPicture> _body;
    /// <summary>
    /// A mod's pictures for his body, of any size and any colors, in its place among his things: before what he holds behind him and
    /// behind what he holds before him. Asked each frame; null for a pose: the game's body. Null: the game's body in all of them.
    /// The picture's place is from Link's own, its height counted by the game. It is not drawn while he blinks or is out of sight.
    /// <code>
    /// var tall = new Dictionary&lt;BodyPose, ActorPicture&gt; { [BodyPose.Walking] = new(ModImage.Load("tall.png"), -4, -8) };
    /// Game.Link.BodyPicture = link =&gt; tall.GetValueOrDefault(link.Pose);
    /// </code>
    /// </summary>
    public Func<LinkShown, ActorPicture> BodyPicture
    {
        get => _body;
        set
        {
            _body = value;
            ModHost.Player.LinkBody = _body == null && _whole == null ? null : DrawBody;
        }
    }

    private LinkBody _whole;
    /// <summary>
    /// Link drawn whole: a picture of any size for each pose, with as many frames as wished, instead of the game's head, body and
    /// arms (<see cref="LinkBody"/>). His sword and shield stay the game's, unless the pictures have their own
    /// (<see cref="PosePictures.Hides"/>). A pose it has no picture for is the game's. Null: the game's Link. Where
    /// <see cref="BodyPicture"/> has a picture, that one is shown.
    /// <code>
    /// Game.Link.Body = context.LoadLinkBody("Content/hero.aseprite");
    /// </code>
    /// </summary>
    public LinkBody Body
    {
        get => _whole;
        set
        {
            _whole = value;
            ModHost.Player.LinkBody = _body == null && _whole == null ? null : DrawBody;
        }
    }

    private int DrawBody(int entry, byte priority)
    {
        ActorPicture picture = null;
        var hides = LinkParts.None;
        try { picture = _body?.Invoke(Shown); }
        catch (Exception ex)
        {
            BodyPicture = null;   // (told once: the game's body from here)
            Game.Log.Error("Game.Link.BodyPicture", ex.Message, ex.ToString());
        }
        try
        {
            if (_whole?.Next(Shown, out var with) is { } whole && picture?.Image == null)
                (picture, hides) = (whole, with);
        }
        catch (Exception ex)
        {
            Body = null;
            Game.Log.Error("Game.Link.Body", ex.Message, ex.ToString());
        }
        if (picture?.Image == null)
            return 0;
        if (Shown.IsSeen)
            GraphicsRegistry.Instance.DrawAtEntry(picture.Image, Shown.X + picture.OffsetX, Shown.Y - Z + picture.OffsetY, entry, priority, (link_palette_bits_of_oam & 0x800) != 0);
        return (int)(hides | LinkParts.Body);
    }

    /// <summary>
    /// The side of him his shield covers now: where he faces, or, while he strikes, the side it has moved to. Null when it stops
    /// nothing: he has none, carries something or is a bunny. What each shield stops: <see cref="Projectile"/>.
    /// </summary>
    public Facing? ShieldSide => link_shield_type == 0 || link_is_bunny_mirror != 0 || (link_state_bits & 0x80) != 0 ? null
        : ShieldSideWhen(Facing, button_b_frames != 0);

    /// <summary>The side his shield would cover facing that way, his sword out or not (the option for a left-handed Link counted).</summary>
    public static Facing ShieldSideWhen(Facing facing, bool swordOut) => (Facing)(Triforge.ZeldaGame.Sprite.ShieldSide((int)facing * 2, swordOut) >> 1);

    /// <summary>
    /// The body pose the game draws him in, chosen by the mod in place of the game's (he faces <see cref="Facing"/>); null: the
    /// game's own again. It stays until set back. His step in it: <see cref="PoseStep"/>.
    /// </summary>
    public BodyPose? Pose
    {
        get => ModHost.Player.LinkPose >= 0 ? (BodyPose)(ModHost.Player.LinkPose >> 8) : null;
        set => ModHost.Player.LinkPose = value is BodyPose p ? (int)p << 8 : -1;
    }

    /// <summary>The step of <see cref="Pose"/>'s animation, from 0 (0 again each time the pose is set).</summary>
    public int PoseStep
    {
        get => ModHost.Player.LinkPose >= 0 ? ModHost.Player.LinkPose & 0xff : 0;
        set
        {
            if (Pose is BodyPose p)
                ModHost.Player.LinkPose = (int)p << 8 | Math.Clamp(value, 0, StepsOf(p) - 1);
        }
    }

    /// <summary>How many steps a pose has.</summary>
    public static int StepsOf(BodyPose pose) => PlayerOam.StepsOfPose((int)pose);

    /// <summary>The game's step of Link's walk / action animation (0-8).</summary>
    public int AnimationStep => link_animation_steps;
    /// <summary>He is walking (a direction held and moving).</summary>
    public bool IsWalking => link_direction != 0 && State == LinkState.Ground;
    /// <summary>The move of a mod's that carries him now (<see cref="ModContext.AddMove"/>); null: none. <see cref="State"/> is then
    /// <see cref="LinkState.Ground"/>.</summary>
    public LinkMove CurrentMove => LinkMoves.Running;
    /// <summary>
    /// His feet would stand on floor with his body's top left at (<paramref name="x"/>, <paramref name="y"/>), world pixels of the
    /// place he is in: no wall, ledge, door, pit, deep water or spikes there. For a <see cref="LinkMove"/> to know where it may end.
    /// </summary>
    public bool CanStandAt(int x, int y)
    {
        for (int corner = 0; corner < 4; corner++)
        {
            if (TileRegistry.Instance.BehaviorAt(x + (corner & 1) * 15, y + 8 + (corner >> 1) * 15) is not { } tile ||
                LinkMoving.KindOf((byte)tile, WorldRegistry.Instance.IsIndoors) != LinkMoving.Kind.Floor)
                return false;
        }
        return true;
    }
    /// <summary>What he is doing, as the game's player states.</summary>
    public LinkState State => (LinkState)link_player_handler_state;

    /// <summary>Link swings his sword now (a slash, a spin), as the game has it: the sword out with B, its swing not over
    /// (button_mask_b_y 0x80, button_b_frames under 9), or a spin attack.</summary>
    public bool IsSwingingSword =>
        (button_mask_b_y & 0x80) != 0 && button_b_frames < 9 || State is LinkState.SpinAttacking or LinkState.SpinAttackMotion;
    /// <summary>The frames of his sword's swing or charge so far (0 when he is not swinging or charging).</summary>
    public int SwordFrames => button_b_frames;
    /// <summary>He holds something over his head (a pot, a bush, a bomb...).</summary>
    public bool IsCarrying => (link_state_bits & 0x80) != 0;
    /// <summary>He is a bunny (the Dark World without the Moon Pearl).</summary>
    public bool IsBunny => link_is_bunny_mirror != 0;

    /// <summary>
    /// Who follows him (kept with the game file). Set: the game takes the new one as it loads the next place (its
    /// look and its place behind Link).
    /// </summary>
    public Follower Follower { get => (Follower)follower_indicator; set => follower_indicator = (byte)value; }

    /// <summary>Him as he is there now, to draw something behind or before him, or to stand in line with him; null: nobody walks with Link.</summary>
    public FollowerPlace FollowerNow => FollowerPlace.Now;

    /// <summary>He is no longer a bunny, at once (the game's own way out of it).</summary>
    public void ForceNotBunny() => ZeldaGame.Overworld.ForceNonbunnyStatus();
    /// <summary>He is a bunny at once, as he is in the Dark World without the Moon Pearl, and until something ends it.</summary>
    public void ForceBunny() => ZeldaGame.Overworld.ForceBunnyStatus();
    /// <summary>The item Link is using now (<see cref="ItemId.None"/>: none; the shovel is the flute's place).</summary>
    public ItemId ItemInUse => link_item_in_hand != 0 || link_position_mode != 0 ? ItemOf(current_item_active) : ItemId.None;

    // current_item_y and current_item_active (Player's item switch: 1 bombs, 2 boomerang, 3 bow, 4 hammer...: not the item
    // menu's numbers) as the items' ids
    internal static ItemId ItemOf(int number) => kItemInHand[Math.Clamp(number, 0, kItemInHand.Length - 1)];
    private static readonly ItemId[] kItemInHand =
    {
        ItemId.None, ItemId.Bombs, ItemId.Boomerang, ItemId.Bow, ItemId.Hammer, ItemId.FireRod, ItemId.IceRod, ItemId.BugNet,
        ItemId.Flute, ItemId.Lamp, ItemId.Mushroom, ItemId.Bottle, ItemId.Book, ItemId.CaneOfByrna, ItemId.Hookshot,
        ItemId.Bombos, ItemId.Ether, ItemId.Quake, ItemId.CaneOfSomaria, ItemId.Cape, ItemId.Mirror, ItemId.Flute,
    };
    /// <summary>He flashes after being hurt (frames left).</summary>
    public int Blinking => countdown_for_blink;

    // ---------------------------------------------------------------- health and counters
    // With Limits lifted the values are the real ones (ExtStats), any size; else the game's own bytes.

    /// <summary>His health in eighths of a heart (8: one heart), from 0 to <see cref="MaxHealth"/>.</summary>
    public override int Health
    {
        get => ExtStats.On ? ExtStats.Health : link_health_current;
        set { if (ExtStats.On) Ext(() => ExtStats.Health = value); else link_health_current = (byte)Math.Clamp(value, 0, link_health_capacity); }
    }
    /// <summary>Heart containers, eighths of a heart (8 to 160, or to Game.Link.Limits.MaxHearts * 8).</summary>
    public int MaxHealth
    {
        get => ExtStats.On ? ExtStats.MaxHealth : link_health_capacity;
        set { if (ExtStats.On) Ext(() => ExtStats.MaxHealth = Math.Clamp(value, 8, ExtStats.HeartLimit)); else link_health_capacity = (byte)Math.Clamp(value, 8, 160); }
    }
    /// <summary>Link running (the boots) is dashing now.</summary>
    public bool IsDashing => link_is_running != 0 && link_dash_ctr != 64;

    /// <summary>
    /// Link running hits something a mod put in his way (a post, a statue): the game's own bonk, as against
    /// a wall or a solid sprite (the tremor, the sound, the rebound). Nothing when he is not dashing.
    /// </summary>
    public void Bonk()
    {
        if (IsDashing)
            Triforge.ZeldaGame.Player.Sprite_RepelDash();
    }

    /// <summary>Rupees (the counter counts up or down to this).</summary>
    public int Rupees
    {
        get => ExtStats.On ? ExtStats.Rupees : link_rupees_goal;
        set { if (ExtStats.On) Ext(() => ExtStats.Rupees = value); else link_rupees_goal = (ushort)Math.Clamp(value, 0, 9999); }
    }
    /// <summary>Magic units (a full meter: 128, or Game.Link.Limits.MaxMagic).</summary>
    public int Magic
    {
        get => ExtStats.On ? ExtStats.Magic : link_magic_power;
        set { if (ExtStats.On) Ext(() => ExtStats.Magic = value); else link_magic_power = (byte)Math.Clamp(value, 0, 128); }
    }
    /// <summary>Magic use: 0 normal, 1 half, 2 quarter.</summary>
    public int MagicUse { get => link_magic_consumption; set => link_magic_consumption = (byte)Math.Clamp(value, 0, 2); }
    /// <summary>The Pegasus dash's charge, the frames left before he runs (29 as it starts, while
    /// <see cref="State"/> is StartDash). Lower it to make the dash charge faster.</summary>
    public int DashCharge { get => link_countdown_for_dash; set => link_countdown_for_dash = (byte)Math.Clamp(value, 0, 127); }
    /// <summary>The sword's spin attack charge while B is held (it is ready at 48).</summary>
    public int SpinCharge { get => link_spin_attack_step_counter; set => link_spin_attack_step_counter = (byte)Math.Clamp(value, 0, 64); }
    /// <summary>He wears the magic cape now (invisible, his magic running down).</summary>
    public bool IsCapeOn => link_cape_mode != 0;
    /// <summary>The frames he stays stunned after a blow (16 for most).</summary>
    public int StunFrames { get => link_incapacitated_timer; set => link_incapacitated_timer = (byte)Math.Clamp(value, 0, 255); }
    /// <summary>His bombs.</summary>
    public int Bombs
    {
        get => ExtStats.On ? ExtStats.Bombs : link_item_bombs;
        set { if (ExtStats.On) Ext(() => ExtStats.Bombs = value); else link_item_bombs = (byte)Math.Clamp(value, 0, 99); }
    }
    /// <summary>His arrows.</summary>
    public int Arrows
    {
        get => ExtStats.On ? ExtStats.Arrows : link_num_arrows;
        set { if (ExtStats.On) Ext(() => ExtStats.Arrows = value); else link_num_arrows = (byte)Math.Clamp(value, 0, 99); }
    }
    /// <summary>Small keys of the dungeon he is in.</summary>
    public int Keys => link_num_keys == 0xff ? 0 : link_num_keys;

    /// <summary>The bombs he can carry more than the game's 10 (the fairy's upgrades, and a mod's), 0-99.</summary>
    public int BombUpgrades { get => link_bomb_upgrades; set => link_bomb_upgrades = (byte)Math.Clamp(value, 0, 99); }

    /// <summary>The arrows he can carry more than the game's 30 (the fairy's upgrades, and a mod's), 0-99.</summary>
    public int ArrowUpgrades { get => link_arrow_upgrades; set => link_arrow_upgrades = (byte)Math.Clamp(value, 0, 99); }
    /// <summary>Heart pieces toward the next container (0-3).</summary>
    public int HeartPieces { get => link_heart_pieces & 3; set => link_heart_pieces = (byte)Math.Clamp(value, 0, 3); }

    /// <summary>His counters past the game's limits: more hearts, magic, rupees, bombs, arrows (set them in Load).</summary>
    public LinkLimits Limits => LinkLimits.Instance;

    /// <summary>How fast he walks and dashes, in pixels a frame.</summary>
    public LinkSpeeds Speeds => LinkSpeeds.Instance;

    private void Ext(Action change)
    {
        ExtStats.Pull();
        change();
        ExtStats.Push();
    }

    /// <summary>
    /// Heart containers the mod lends Link under a name of its own (eighths of a heart; 0 takes them
    /// back): added full, never written into the game's save, several mods' adding up (all of them: <see cref="BonusHealth"/>).
    /// Lend them again when a game file starts (Game.Events.Game.FileStarted).
    /// </summary>
    public void SetBonusHealth(ModContext ctx, string name, int eighths) =>
        LinkBonusHealth.Instance.Set(ctx.Mod.Id + "." + name, eighths);
    /// <summary>The health a mod gave him under a name (<see cref="SetBonusHealth"/>), in eighths of a heart.</summary>
    public int BonusHealthOf(ModContext ctx, string name) => LinkBonusHealth.Instance.Of(ctx.Mod.Id + "." + name);
    /// <summary>
    /// Wears that sword / shield / armor level (1.. the best owned; armor 0..), a lesser one by choice:
    /// the game plays with it, the story's checks and the save keep the best owned (<see cref="ItemRegistry.BestOwned"/>).
    /// False: not owned, or not now (no game played). <see cref="ItemRegistry.Level(Equipment)"/> is the one worn.
    /// </summary>
    public bool Wear(Equipment e, int level) => LinkWornGear.Instance.Wear(e, level);

    /// <summary>All the hearts lent by mods now (eighths).</summary>
    public int BonusHealth => LinkBonusHealth.Instance.Total;

    /// <summary>Heals him (eighths of a heart), with the game's heart refill.</summary>
    public void Heal(int amount)
    {
        amount = Math.Max(amount, 0);
        // The game's refill takes whole hearts (8 a step: a filler of 4 would add a heart, wrap below zero and fill
        // them all): what is less than a heart is added at once, the whole hearts go through the refill.
        int part = amount % 8;
        if (part > 0)
            Health = Math.Min(MaxHealth, Health + part);
        amount -= part;
        if (amount == 0)
            return;
        if (ExtStats.On)
            ExtStats.PendingHeal += amount;
        else
            link_hearts_filler = (byte)Math.Clamp(link_hearts_filler + amount, 0, 0xa0);
    }

    /// <summary>
    /// He holds up a game item (as in Game.Events.Player.ItemGiving) and gets it with its text, as
    /// from a chest. Only while he walks around (<see cref="WorldRegistry.IsPlaying"/>); false otherwise (call it again later).
    /// Game.Events.Player.ItemGiving is raised with an <see cref="ItemSourceKind.Other"/> source.
    /// </summary>
    public bool Receive(ReceiptId receipt)
    {
        int item = (int)receipt;
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)item, 0x4bu, nameof(receipt));
        if (!WorldRegistry.Instance.IsPlaying || link_player_handler_state != 0)
            return false;
        ItemOrigin.RunningSprite = -1;
        item_receipt_method = 0;
        ZeldaGame.Player.Link_ReceiveItem((byte)item, 0);
        return true;
    }

    /// <summary>
    /// He holds up a mod's item (its icon) with the item fanfare and gets it (<see cref="ModItemRegistry.Give"/>). Only
    /// while he walks around (<see cref="WorldRegistry.IsPlaying"/>); false otherwise (call it again later).
    /// </summary>
    public bool Receive(ModItemType item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!ReceivePicture(item.Icon)) return false;
        ModItemRegistry.Instance.Give(item);
        return true;
    }

    /// <summary>
    /// He holds up a mod's picture (a 16 x 16 frame) as a chest's item, with the item fanfare; nothing of the
    /// game's is given (the mod gives what it stands for). A text shown then (Game.Texts.Show) comes once he has put it
    /// down. Only while he walks around (<see cref="WorldRegistry.IsPlaying"/>); false otherwise (call it again later). The game's
    /// item events are not raised.
    /// </summary>
    public bool ReceivePicture(ModImage image, int frame = 0)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!WorldRegistry.Instance.IsPlaying || link_player_handler_state != 0)
            return false;
        s_held = (image, frame, 0, 0, false);
        // centerd where the game holds the heart (8 pixels wide) it stands in for
        ModHost.ItemFlow.DrawReceiptPicture = (x, y) =>
        {
            x -= (image.FrameWidth - 8) / 2;
            GraphicsRegistry.Instance.DrawScreen(image, frame, x, y, 3);
            s_held = (image, frame, x, y, true);
        };
        var giving = ModHost.ItemFlow.ItemGiving;
        var received = ModHost.Events.ItemReceived;
        ModHost.ItemFlow.ItemGiving = null;
        ModHost.Events.ItemReceived = null;
        try
        {
            HeldItem.ModPicture = true;
            HeldItem.TextShown = false;
            ItemOrigin.RunningSprite = -1;
            item_receipt_method = 0;
            ZeldaGame.Player.Link_ReceiveItem(0x42, 0);   // a heart's receipt: no text, its refill skipped
        }
        finally
        {
            ModHost.ItemFlow.ItemGiving = giving;
            ModHost.Events.ItemReceived = received;
        }
        return true;
    }

    /// <summary>The game's item about to be held up is drawn as this picture (ItemGivingArgs.Picture).</summary>
    internal void HoldPicture(ModImage image, int frame, bool hd = false)
    {
        s_held = (image, frame, 0, 0, false);
        s_heldHd = hd;
        HeldItem.ItemPicture = new HeldPicture((x, y, width) =>
        {
            // centerd on the game's item (8 or 16 pixels wide at x, 16 high); HD: 16 high, its bottom on the item's
            if (hd) { s_held = (image, frame, x + width / 2, y + 16, true); return; }
            x -= (image.FrameWidth - width) / 2;
            GraphicsRegistry.Instance.DrawScreen(image, frame, x, y, 3);
            s_held = (image, frame, x, y, true);
        });
        if (hd && !s_hdHooked)
        {
            s_hdHooked = true;
            HudDrawings.Instance.Add(p =>
            {
                if (!s_heldHd || !s_held.seen || HeldItem.ItemPicture == null && !HeldItem.ModPicture) return;
                // (s_held.x, y: the middle of the game item's bottom) 16 game pixels high, as wide as the picture's shape
                float h = 16f, w = h * s_held.image.FrameWidth / s_held.image.FrameHeight;
                var a = p.GamePoint(s_held.x - w / 2, s_held.y - h);
                var b = p.GamePoint(s_held.x + w / 2, s_held.y);
                p.Image(s_held.image, s_held.frame, new Microsoft.Xna.Framework.Rectangle((int)a.X, (int)a.Y, (int)(b.X - a.X), (int)(b.Y - a.Y)));
            });
        }
    }

    private bool s_heldHd, s_hdHooked;
    private string s_heldPhoto;
    private Microsoft.Xna.Framework.Point s_photoSize;
    private (int x, int y) s_photoAt;

    /// <summary>The game's item about to be held up is drawn as this picture file, smoothed (ItemGivingArgs.PicturePhoto).</summary>
    internal void HoldPhoto(string path)
    {
        s_heldPhoto = path;
        s_photoAt = (-1000, -1000);
        HeldItem.ItemPicture = new HeldPicture((x, y, width) => s_photoAt = (x + width / 2, y + 16));   // the item's middle, bottom
        if (s_photoHooked) return;
        s_photoHooked = true;
        HudDrawings.Instance.Add(p =>
        {
            if (s_heldPhoto == null || s_photoAt.x < -500) return;
            if (HeldItem.ItemPicture == null) { s_heldPhoto = null; return; }   // put down
            float h = 16f, w = s_photoSize.Y > 0 ? h * s_photoSize.X / s_photoSize.Y : h;
            var a = p.GamePoint(s_photoAt.x - w / 2, s_photoAt.y - h);
            var b = p.GamePoint(s_photoAt.x + w / 2, s_photoAt.y);
            s_photoSize = p.Photo(s_heldPhoto, new Microsoft.Xna.Framework.Rectangle((int)a.X, (int)a.Y, (int)(b.X - a.X), (int)(b.Y - a.Y)));
        });
    }

    private bool s_photoHooked;

    private (ModImage image, int frame, int x, int y, bool seen) s_held;

    // After each frame: while a text box is open over the picture held up (the game's text module does not run the
    // receipt, whose drawing would stop), it is drawn on where it was, as the game keeps Link holding it.
    internal void DrawHeldPicture()
    {
        if (!HeldItem.ModPicture && HeldItem.ItemPicture == null) { s_held = default; s_heldHd = false; return; }
        if (s_held.seen && main_module_index == 0x0e && !s_heldHd)
            GraphicsRegistry.Instance.DrawScreen(s_held.image, s_held.frame, s_held.x, s_held.y, 3);
    }

}
