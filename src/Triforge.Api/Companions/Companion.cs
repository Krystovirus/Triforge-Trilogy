using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// What a <see cref="Companion"/> is told to do. The ready ones are <see cref="Follow"/>, <see cref="Stay"/>, <see cref="GoTo"/> and
/// <see cref="Attack"/>; one of your own is a name and what he does each frame. Add it to his <see cref="Companion.Orders"/>.
/// <code>
/// // he runs to the nearest pickup
/// var ally = ctx.AddCompanion("bram", "Bram");
/// ally.Orders.Add(new CompanionOrder("fetch", "Fetch", c =>
/// {
///     var thing = Game.Actors.Sprites.Where(s => s.Kind == ActorKind.Pickup).OrderBy(s => c.DistanceTo(s)).FirstOrDefault();
///     if (thing == null || c.WalkTo(thing.X, thing.Y) == WalkState.Arrived)
///         c.Give(CompanionOrder.Follow);
/// }));
/// </code>
/// </summary>
public sealed class CompanionOrder
{
    /// <summary>An order of your own.</summary>
    /// <param name="id">Its name in game files: never changed once the mod is out.</param>
    /// <param name="name">Its name to show.</param>
    /// <param name="does">What he does each frame of it.</param>
    public CompanionOrder(string id, string name, Action<Companion> does)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        (Id, Name, Does) = (id, name ?? id, does ?? throw new ArgumentNullException(nameof(does)));
    }

    private CompanionOrder(string id, string name) => (Id, Name) = (id, name);

    /// <summary>Its name in game files.</summary>
    public string Id { get; }
    /// <summary>Its name to show.</summary>
    public string Name { get; set; }
    /// <summary>What he does each frame of it; null: a ready one.</summary>
    public Action<Companion> Does { get; }
    /// <summary>He goes for foes near him meanwhile, and does what he does without one (true).</summary>
    public bool Fights { get; set; } = true;

    /// <summary>Behind Link, by the way Link went.</summary>
    public static CompanionOrder Follow { get; } = new("follow", "Follow");
    /// <summary>Where he is; he comes back there after a fight.</summary>
    public static CompanionOrder Stay { get; } = new("stay", "Wait");
    /// <summary>To <see cref="Companion.Place"/>, then he stays there.</summary>
    public static CompanionOrder GoTo { get; } = new("goto", "Go there");
    /// <summary>At one foe (<see cref="Companion.Foe"/>), however far, until it is beaten; then after Link again.</summary>
    public static CompanionOrder Attack { get; } = new("attack", "Attack");

    /// <inheritdoc/>
    public override string ToString() => Id;
}

/// <summary>
/// Someone who goes with Link (<see cref="ModContext.AddCompanion"/>): he follows him through doors, on stairs and off ledges, fights beside him,
/// does as he is told, can be hurt and can be helped up again. He is in game files and save states by himself.
/// <code>
/// var guard = ctx.AddCompanion("guard", "Bram");
/// guard.Person = PersonId.RunningMan;
/// guard.MaxHealth = 32;                          // four hearts
/// guard.Attacks.Add(CompanionAttack.Strike());
/// guard.Orders.Add(CompanionOrder.Stay);
/// guard.Join();                                  // once the story says so
/// Game.Companions.OrderButton = Buttons.R;       // the player tells them what to do
/// </code>
/// </summary>
public sealed class Companion : IPlaced
{
    internal Companion(Mod mod, string id, string name)
    {
        (Mod, Id, Name) = (mod, id, name ?? id);
        Body = new CompanionBody(this);
    }

    internal readonly CompanionBody Body;
    internal readonly CompanionRunner.State S = new();

    /// <summary>The mod that added him.</summary>
    public Mod Mod { get; }
    /// <summary>His name among the mod's.</summary>
    public string Id { get; }
    /// <summary>His name among all: "MyMod.guard".</summary>
    public string FullId => $"{Mod.Id}.{Id}";
    /// <summary>His name to show.</summary>
    public string Name { get; set; }

    // ---- how he looks

    /// <summary>He looks like one of the game's people; null (default) with no <see cref="Look"/>: Kakariko's running man.</summary>
    public PersonId? Person { get; set; }
    /// <summary>A look of your own: it comes before <see cref="Person"/>.</summary>
    public PersonLook Look { get; set; }
    /// <summary>Draws him in place of both (<see cref="DrawReady"/> draws the ready picture): a fairy, a dog, a slime.</summary>
    public Action<Companion> Draw { get; set; }
    /// <summary>He is a second Link, in colors of his own; it goes before <see cref="Person"/> and <see cref="Look"/>. Null: he is not.</summary>
    public LinkLook LinkLook { get; set; }
    /// <summary>Drawn so many pixels above the ground: he flies (0).</summary>
    public int Height { get; set; }

    /// <summary>The body's size: 1 is its normal size, 0.25 to 4. Its picture and hit box follow.</summary>
    public double Scale
    {
        get => ActorTable.ModType(Body).Scale;
        set => ActorTable.ModType(Body).Scale = value;
    }

    // ---- in the water

    /// <summary>
    /// What he does where Link swims. Null (default): he swims if there are pictures of it (one of the game's people, a second Link, a <see cref="Look"/> with
    /// <see cref="PersonLook.HeadRows"/>, a <see cref="SwimLook"/>), else he is out of sight until Link is ashore.
    /// </summary>
    public CompanionInWater? InWater { get; set; }
    /// <summary>
    /// His own pictures for the water, laid out as a <see cref="Look"/>: whoever is not a person needs them (a dog, a slime). They show him as he is in the water, its
    /// foam included. They come before all others there.
    /// </summary>
    public PersonLook SwimLook { get; set; }
    /// <summary>He is in deep water now. <see cref="Draw"/> is called there too when <see cref="InWater"/> says he swims.</summary>
    public bool IsSwimming => CompanionRunner.IsSwimming(this);

    // ---- how he goes

    /// <summary>How fast he walks, 1/16 pixel a frame (26; Link walks 24). He hurries when Link is far.</summary>
    public int Speed { get; set; } = 26;
    /// <summary>How far behind Link, or behind the companion before him, he goes, pixels (20).</summary>
    public int Distance { get; set; } = 20;
    /// <summary>Farther than this from Link, or with no way to him, he is beside him again (256).</summary>
    public int LostAt { get; set; } = 256;
    /// <summary>
    /// Told to stay, he stays though Link leaves the room or area, and is there when Link comes back. False (default): he comes along.
    /// </summary>
    public bool StaysBehind { get; set; }

    // ---- while there is nothing to do

    /// <summary>
    /// What he does by himself while Link stands still, or while he waits where he was told to, and no enemy is about: one thing after the other.
    /// Empty (default): he stands there. Ready ones and your own, add, change and take away as you like, also another mod's.
    /// </summary>
    public IList<CompanionIdle> Idles { get; } = new List<CompanionIdle>();
    /// <summary>So long Link has to stand still first, frames (90).</summary>
    public int IdleAfter { get; set; } = 90;
    /// <summary>So long he stands between two of them, frames, by chance between the two (60 to 180).</summary>
    public (int Least, int Most) IdleRest { get; set; } = (60, 180);
    /// <summary>How far he goes meanwhile from Link, or from where he waits, pixels (44).</summary>
    public int Strays { get; set; } = 44;
    /// <summary>Which one he does next, of those he may; null (default): by their <see cref="CompanionIdle.Chance"/>. It says null: none now.</summary>
    public Func<Companion, IReadOnlyList<CompanionIdle>, CompanionIdle> ChooseIdle { get; set; }
    /// <summary>What he does now of his <see cref="Idles"/>; null: nothing.</summary>
    public CompanionIdle Idling => S.Idle >= 0 && S.Idle < Idles.Count ? Idles[S.Idle] : null;
    /// <summary>He does this one of his <see cref="Idles"/> now, until Link goes on. False: it is not one of his, he is down or he fights.</summary>
    public bool StartIdle(CompanionIdle idle) => CompanionIdles.Begin(this, idle);
    /// <summary>He stops what he is doing for himself, and goes back to Link or to his place.</summary>
    public void StopIdle() => CompanionIdles.Stop(this);
    /// <summary>For idles of your own: a place he keeps in mind until he is done, in save states too. Null: none.</summary>
    public (int X, int Y)? IdleSpot
    {
        get => S.HasSpot ? (S.SpotX, S.SpotY) : null;
        set => (S.HasSpot, S.SpotX, S.SpotY) = (value != null, value?.X ?? 0, value?.Y ?? 0);
    }
    /// <summary>For idles of your own: a free place nearby that he can walk to straight, on plain ground; null: there is none.</summary>
    /// <param name="within">How far from Link, or from where he waits, pixels; null: <see cref="Strays"/>.</param>
    public (int X, int Y)? FindIdleSpot(int? within = null) => CompanionIdles.Find(this, within ?? Strays);

    // ---- how he fights

    /// <summary>What he does in a fight, the first that can be done first. Empty: he does not fight. Add, change and take away as you like.</summary>
    public IList<CompanionAttack> Attacks { get; } = new List<CompanionAttack>();
    /// <summary>How far from Link (told to stay: from his place) he goes for foes, pixels (96).</summary>
    public int Sight { get; set; } = 96;
    /// <summary>Which foe he goes for, of those within sight; null: the one nearest to him.</summary>
    public Func<Companion, IReadOnlyList<Sprite>, Sprite> ChooseFoe { get; set; }

    // ---- his health

    /// <summary>His health when he is well, counted as Link's: 8 are a heart (24). 0: nothing can hurt him.</summary>
    public int MaxHealth { get; set; } = 24;
    /// <summary>How long nothing hurts him again after a blow, frames (70).</summary>
    public int SafeFrames { get; set; } = 70;
    /// <summary>What a touch or a shot takes from him: told who and what it would take, it says what it does (0: nothing). Null: as from Link in green mail.</summary>
    public Func<Companion, Sprite, int, int> Hurting { get; set; }
    /// <summary>Squads of enemies (<see cref="Squad"/>) go for him too, when he is nearer than Link (true).</summary>
    public bool DrawsFoes { get; set; } = true;
    /// <summary>How long Link has to stand by him to get him up, frames (90); 0: he cannot.</summary>
    public int ReviveFrames { get; set; } = 90;
    /// <summary>How much of his health he has then, 0 to 1 (0.5).</summary>
    public double ReviveHealth { get; set; } = 0.5;
    /// <summary>He gets up by himself after so many frames; null (default): he does not.</summary>
    public int? WakesAfter { get; set; }
    /// <summary>Link goes on without him: he is up again in the next room or area (true); false: he is gone until he joins again.</summary>
    public bool CatchesUp { get; set; } = true;

    // ---- orders

    /// <summary>What he can be told, those the player goes through with <see cref="CompanionRegistry.OrderButton"/>, in this order. Follow and stay at first.</summary>
    public IList<CompanionOrder> Orders { get; } = new List<CompanionOrder> { CompanionOrder.Follow, CompanionOrder.Stay };
    /// <summary>What he does now.</summary>
    public CompanionOrder Order { get; internal set; } = CompanionOrder.Follow;
    /// <summary>Where he was told to go or to stay, world pixels.</summary>
    public (int X, int Y) Place => (S.PlaceX, S.PlaceY);
    /// <summary>Tells him what to do.</summary>
    public void Give(CompanionOrder order) => CompanionRunner.Give(this, order ?? throw new ArgumentNullException(nameof(order)));
    /// <summary>Tells him to go there (the top left of his 16 x 16 body, world pixels) and to stay.</summary>
    public void GoTo(int x, int y)
    {
        Give(CompanionOrder.GoTo);
        (S.PlaceX, S.PlaceY) = (x, y);
    }
    /// <summary>Tells him to go for this one.</summary>
    public void Attack(Sprite foe)
    {
        ArgumentNullException.ThrowIfNull(foe);
        Give(CompanionOrder.Attack);
        S.Foe = foe.Slot;
    }

    // ---- with Link or not

    /// <summary>He goes with Link.</summary>
    public bool IsWithLink => S.With;
    /// <summary>
    /// He goes with Link from now on, well again; he comes from where <paramref name="from"/> is, or from beside Link. Called while the mod
    /// loads: every game file begins with him, once.
    /// </summary>
    public void Join(IPlaced from = null) => CompanionRunner.Join(this, from);
    /// <summary>He no longer goes with Link.</summary>
    public void Leave() => CompanionRunner.Leave(this);

    // ---- now

    /// <summary>He himself in the room or area; null: he is not there now. His place, his speed and what is on him, as any sprite's.</summary>
    public Sprite Sprite => CompanionRunner.SpriteOf(this);
    /// <summary>His place, world pixels: the top left of his 16 x 16 body. Set: he is there at once.</summary>
    public int X { get => S.X; set => CompanionRunner.Put(this, value, S.Y); }
    /// <inheritdoc cref="X"/>
    public int Y { get => S.Y; set => CompanionRunner.Put(this, S.X, value); }
    /// <summary>His height above the ground, pixels.</summary>
    public int Z { get; set; }
    /// <summary>The floor (layer) he stands on.</summary>
    public int Floor { get => S.Floor; set => S.Floor = value; }
    /// <summary>The way he faces.</summary>
    public Facing Facing { get => (Facing)S.Facing; set => S.Facing = (int)value; }
    /// <summary>He is walking.</summary>
    public bool IsWalking => S.Walking;
    /// <summary>Frames he has been there, for pictures that move.</summary>
    public int Age => S.Age;
    /// <summary>His health now (<see cref="MaxHealth"/>).</summary>
    public int Health { get => MaxHealth <= 0 ? 0 : Math.Min(S.Health, MaxHealth); set => CompanionRunner.SetHealth(this, value); }
    /// <summary>He has no health left and lies on the ground.</summary>
    public bool IsDown => S.Down;
    /// <summary>How far Link has got him up, 0 to 1.</summary>
    public double Reviving => ReviveFrames <= 0 ? 0 : Math.Min(1, S.Raised / (double)ReviveFrames);
    /// <summary>Gets him up; <paramref name="health"/> null: <see cref="ReviveHealth"/>.</summary>
    public void Revive(int? health = null) => CompanionRunner.Revive(this, health);
    /// <summary>The foe he goes for; null: none.</summary>
    public Sprite Foe => CompanionRunner.FoeOf(this);
    /// <summary>What he is doing to it now; null: nothing.</summary>
    public CompanionAttack Attacking => S.Attack >= 0 && S.Attack < Attacks.Count ? Attacks[S.Attack] : null;
    /// <summary>How much of that is over, 0 to 1.</summary>
    public double AttackPart => Attacking is { } a ? Math.Min(1, S.AttackFrame / (double)Math.Max(1, a.Frames)) : 0;
    /// <summary>How far he is with charging what he does (<see cref="CompanionAttack.Charge"/>), 0 to 1; 1 too when it needs none.</summary>
    public double Charging => Attacking is { Charge: > 0 } a ? Math.Min(1, S.Charged / (double)a.Charge) : 1;
    /// <summary>He was just hurt and cannot be hurt again yet.</summary>
    public bool IsSafe => S.Safe > 0;

    /// <summary>How far away something is, pixels.</summary>
    public int DistanceTo(IPlaced other)
    {
        ArgumentNullException.ThrowIfNull(other);
        int dx = other.X - S.X, dy = other.Y + (other is PlayerCharacter ? 8 : 0) - S.Y;
        return (int)Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>He walks there by a way of his own, around walls: to call each frame, from an order of your own. <paramref name="speed"/> null: his.</summary>
    public WalkState WalkTo(int x, int y, int? speed = null) => CompanionRunner.WalkTo(this, x, y, speed ?? Speed);

    /// <summary>Draws the ready picture, from <see cref="Draw"/>.</summary>
    public void DrawReady() => CompanionRunner.DrawReady(this);

    /// <summary>He does one of his <see cref="Attacks"/> now, rested or not: from <see cref="Updating"/> or an order of your own.</summary>
    /// <returns>False: he is down, busy with one, or it is not one of his.</returns>
    public bool Use(CompanionAttack attack, Sprite foe = null) => CompanionRunner.Use(this, attack, foe);

    /// <summary>
    /// Hurts the foes around a place, as his blows do: their loot, traits and scores as from him.
    /// </summary>
    /// <returns>How many were hurt.</returns>
    public int Strike(int x, int y, int reach, int damage, StatusEffect gives = null, int push = 32) => CompanionRunner.Strike(this, x, y, reach, damage, gives, push, null, null);

    // ---- his class

    private CompanionClass _class = CompanionClass.Fighter with { Tactics = Array.Empty<CompanionTactic>() };
    /// <summary>
    /// What he is: a ready one, or one of a mod's (<see cref="CompanionClass"/>). Set: all that the class says is his now; what you change
    /// on him after that is only his.
    /// </summary>
    public CompanionClass Class
    {
        get => _class;
        set
        {
            _class = value ?? throw new ArgumentNullException(nameof(value));
            (Reaction, Slips, StepsBack, KeepsClear, Script) = (value.Reaction, value.Slips, value.StepsBack, value.KeepsClear, value.Script);
            (Pull, Threat, Defense, Strength, AttackSpeed, Spreads) = (value.Pull, value.Threat, value.Defense, value.Strength, value.AttackSpeed, value.Spreads);
            (MaxHealth, Speed, ChooseFoe) = (value.MaxHealth ?? MaxHealth, value.Speed ?? Speed, value.ChooseFoe ?? ChooseFoe);
            Tactics.Clear();
            foreach (var t in value.Tactics)
                Tactics.Add(t);
            if (value.Idles != null)
            {
                StopIdle();
                Idles.Clear();
                foreach (var i in value.Idles)
                    Idles.Add(i);
            }
            Scripts.Clear();
            foreach (var (kind, script) in value.Scripts)
                Scripts[kind] = script;
            if (value.Attacks != null)
            {
                CompanionRunner.Forget(this);
                Attacks.Clear();
                foreach (var a in value.Attacks)
                    Attacks.Add(a with { });
            }
        }
    }

    /// <summary>
    /// A number of his by any name: one of his class's <see cref="CompanionClass.Attributes"/>, or a new one. 0: he has none by that name.
    /// Kept in game files and save states.
    /// </summary>
    public double this[string attribute]
    {
        get => S.Own.TryGetValue(attribute, out double own) ? own : Class.Attributes.GetValueOrDefault(attribute);
        set => S.Own[attribute] = value;
    }

    // ---- how he is with others in a fight

    /// <summary>An enemy goes for the nearest of Link and his companions; he counts as so many pixels nearer (0). A tank has much, a healer less than nothing.</summary>
    public int Pull { get; set; }
    /// <summary>How angry his blows make an enemy: once they make it angry enough it turns to him (1).</summary>
    public double Threat { get; set; } = 1;
    /// <summary>How much of a blow he stands without harm, 0 to 1 (0): 0.5 takes half of it.</summary>
    public double Defense { get; set; }
    /// <summary>His blows and shots take so many times as much (1), healing not.</summary>
    public double Strength { get; set; } = 1;
    /// <summary>How fast he strikes and is ready again (1): 0.6 is slow and heavy, 1.5 quick.</summary>
    public double AttackSpeed { get; set; } = 1;
    /// <summary>So much room he leaves to Link and to the other companions in a fight, pixels (36).</summary>
    public int Spreads { get; set; } = 36;
    /// <summary>What he tries beside plain blows, in this order; a class brings its own. Add, change and take away as you like.</summary>
    public IList<CompanionTactic> Tactics { get; } = new List<CompanionTactic> { CompanionTactic.Flank };

    // ---- how clever he is

    /// <summary>How long he takes to see what an enemy or a shot is about, frames (14). More: he is hit more often.</summary>
    public int Reaction { get; set; } = 14;
    /// <summary>How often a blow or a shot slips by him altogether, 0 to 1 (0.2). 1: he never gets out of the way.</summary>
    public double Slips { get; set; } = 0.2;
    /// <summary>He goes back so far after a blow of his, pixels (14); 0: he stays at it.</summary>
    public int StepsBack { get; set; } = 14;
    /// <summary>He keeps so far from every enemy, pixels, and lets others fight (0): a healer, a coward.</summary>
    public int KeepsClear { get; set; }
    /// <summary>He steps out of the way of shots (true).</summary>
    public bool AvoidsShots { get; set; } = true;
    /// <summary>
    /// How he fights one kind of enemy, in place of what all companions do (<see cref="EnemyGuide.Script"/>):
    /// <code>ctx.AddCompanion("bram", "Bram").Scripts[SpriteId.Octorok] = (me, foe) =&gt; me.StepAway(foe, 60) || me.TryAttack(foe);</code>
    /// </summary>
    public IDictionary<SpriteId, CompanionScript> Scripts { get; } = new Dictionary<SpriteId, CompanionScript>();
    /// <summary>How he fights whoever has no script of its own. Null: by the ready script (to its side, a blow, a step back; out of reach while it winds up).</summary>
    public CompanionScript Script { get; set; }

    /// <summary>For scripts: he goes to a side of it, that near, around the others.</summary>
    public bool GoBeside(FoeNow foe, int gap = 6, int? speed = null) => CompanionFight.GoBeside(this, foe, gap, speed ?? Speed);
    /// <summary>For scripts: he gets away from it until so many pixels are between them. False: they are, or he has no room.</summary>
    public bool StepAway(FoeNow foe, int far, int? speed = null) => CompanionFight.StepAway(this, foe.Body, far, speed ?? Speed);
    /// <summary>For scripts: he does the first of his <see cref="Attacks"/> that is ready and reaches it. False: none.</summary>
    public bool TryAttack(FoeNow foe) => CompanionFight.TryAttack(this, foe);
    /// <summary>For scripts: he looks at it.</summary>
    public void LookAt(FoeNow foe) => CompanionFight.Face(this, foe.Body);

    // ---- code of your own

    /// <summary>Each frame he is there and up, before what he does by himself; true: he does nothing by himself.</summary>
    public Func<Companion, bool> Updating { get; set; }
    /// <summary>Link faces him and presses A; null: nothing happens.</summary>
    public Action<Companion> Talked { get; set; }
    /// <summary>He lost health.</summary>
    public Action<Companion, int> Hurt { get; set; }
    /// <summary>He went down.</summary>
    public Action<Companion> Fell { get; set; }
    /// <summary>He got up.</summary>
    public Action<Companion> Revived { get; set; }

    /// <inheritdoc/>
    public override string ToString() => FullId;
}

/// <summary>Everybody's companions (<c>Game.Companions</c>): who goes with Link, and what the player sees and presses.</summary>
public sealed class CompanionRegistry : IEnumerable<Companion>
{
    internal static CompanionRegistry Instance { get; } = new();
    private readonly List<Companion> _all = new();

    private CompanionRegistry() { }

    /// <summary>Adds a companion owned by a mod or game project. Its id must be valid and unique within that owner.</summary>
    public Companion Add(Mod mod, string id, string name = null)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (!Mod.IsValidId(id)) throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        var c = new Companion(mod, id, name);
        if (Find(c.FullId) != null)
            throw new ArgumentException($"the companion '{c.FullId}' was already added", nameof(id));
        ModSpriteRunner.Instance.Register(mod, c.Body);
        CompanionRunner.Install();
        _all.Add(c);
        return c;
    }

    /// <summary>One by his full id ("MyMod.guard"), capitals or not: another mod's too. Null: there is none.</summary>
    public Companion Find(string id) => _all.FirstOrDefault(c => string.Equals(c.FullId, id, StringComparison.OrdinalIgnoreCase));
    /// <summary>Those with Link, in the order they joined.</summary>
    public IReadOnlyList<Companion> WithLink => CompanionRunner.With;

    /// <summary>All classes: the ready ones and the mods'.</summary>
    public CompanionClasses Classes { get; } = new();
    /// <summary>What companions know of each kind of enemy: how much room it takes, when it winds up, how to fight it.</summary>
    public EnemyGuides Guides { get; } = new();

    /// <summary>
    /// Whom an enemy goes for, by a rule of your own: told the enemy and the companions it could go for, it says one of them or <see cref="Game.Link"/>.
    /// Null (default): the nearest, by their <see cref="Companion.Pull"/> and who made it angry, and rather one that few others are after.
    /// </summary>
    public Func<Sprite, IReadOnlyList<Companion>, IPlaced> ChooseTarget { get; set; }
    /// <summary>The companion this enemy is after; null: it is after Link.</summary>
    public Companion TargetOf(Sprite enemy) => CompanionAim.Of((enemy ?? throw new ArgumentNullException(nameof(enemy))).Slot);

    // ---- the player

    /// <summary>They walk behind the one the game itself has follow Link (Zelda, the old man...), not in the same place (true).</summary>
    public bool BehindFollower { get; set; } = true;
    /// <summary>The button that tells all with Link the next of their <see cref="Companion.Orders"/>; null (default): none, the mod does it.</summary>
    public Buttons? OrderButton { get; set; }
    /// <summary>Their names and hearts are on the HUD (true).</summary>
    public bool ShowsOnHud { get; set; } = true;
    /// <summary>Draws the HUD's part of them in place of the ready one: the painter, and where it stands (its top left corner).</summary>
    public Action<Presentation.Ui.UiPainter, Microsoft.Xna.Framework.Vector2> DrawHud { get; set; }

    // ---- what happens

    /// <summary>One joined Link.</summary>
    public GameEvent<Companion> Joined { get; } = new("Companions.Joined");
    /// <summary>One left him.</summary>
    public GameEvent<Companion> Left { get; } = new("Companions.Left");
    /// <summary>One went down.</summary>
    public GameEvent<Companion> Fell { get; } = new("Companions.Fell");
    /// <summary>One got up again.</summary>
    public GameEvent<Companion> Revived { get; } = new("Companions.Revived");
    /// <summary>One was told something.</summary>
    public GameEvent<Companion> Told { get; } = new("Companions.Told");

    /// <summary>All of them, with Link or not.</summary>
    public IEnumerator<Companion> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>What a companion does where Link swims (<see cref="Companion.InWater"/>).</summary>
public enum CompanionInWater
{
    /// <summary>He swims behind Link. He does not fight there.</summary>
    Swims,
    /// <summary>He goes over the water as over the ground, in his usual look, and fights there: he flies, he walks on it.</summary>
    StaysDry,
    /// <summary>He is out of sight until Link is ashore.</summary>
    Hides,
}
