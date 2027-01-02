using System;

namespace Triforge.Api;

/// <summary>
/// The base of every actor: what all share (place, speed, facing, body, the mods' data, its removal). The kinds add
/// what is theirs; a mod writes once what works on any actor.
/// </summary>
public abstract class Actor : IActor
{
    /// <inheritdoc/>
    public abstract string Name { get; }
    /// <inheritdoc/>
    public abstract bool Exists { get; }
    /// <inheritdoc/>
    public abstract ActorKind Kind { get; }
    /// <inheritdoc/>
    public abstract ActorType Type { get; }

    /// <inheritdoc/>
    public abstract int X { get; set; }
    /// <inheritdoc/>
    public abstract int Y { get; set; }
    /// <inheritdoc/>
    public abstract int Z { get; set; }
    /// <inheritdoc/>
    public abstract int Floor { get; set; }

    /// <inheritdoc/>
    public abstract int VelocityX { get; set; }
    /// <inheritdoc/>
    public abstract int VelocityY { get; set; }
    /// <inheritdoc/>
    public abstract int VelocityZ { get; set; }
    /// <inheritdoc/>
    public abstract Facing Facing { get; set; }
    /// <inheritdoc/>
    public abstract bool IsAlive { get; }
    /// <inheritdoc/>
    public abstract Box HitBox { get; }

    /// <summary>The mods' own data kept on this actor (<see cref="PropertyKey{T}"/>).</summary>
    public PropertyBag Properties { get; } = new();

    private IBehavior _behavior;

    /// <summary>
    /// This actor's own behavior, run every frame it is active instead of the game's (null: its type's, else the
    /// game's own). Sprites and ancillas; Link is the player's.
    /// </summary>
    public IBehavior Behavior
    {
        get => _behavior;
        set
        {
            if (!CanBehave)
                throw new NotSupportedException($"{Name} takes no behavior");
            _behavior = value;
            BehaviorRunner.Install();
            BehaviorRunner.Changed();
        }
    }

    private ILook _look;

    /// <summary>
    /// This actor's own look, drawn in the game's place (null: its type's, else the game's picture). Sprites and
    /// ancillas; Link's look is Game.Graphics.Link.
    /// </summary>
    public ILook Look
    {
        get => _look;
        set
        {
            if (!CanBehave)
                throw new NotSupportedException($"{Name} takes no look (Link's: Game.Graphics.Link)");
            _look = value;
            LookRunner.Install();
        }
    }

    /// <summary>The look it is drawn with: its own, else its type's, else null (the game's picture).</summary>
    public ILook ActiveLook => _look ?? Type?.Look;

    private EntityMaterial _material;
    /// <summary>How its pictures are drawn: see-through, other colors, an effect. Null: as its type (<see cref="ActorType.Material"/>).
    /// For sprites and effects.</summary>
    public EntityMaterial Material
    {
        get => _material;
        set
        {
            if (!CanBehave) throw new NotSupportedException($"{Name} takes no actor material");
            _material=value?.Clean(); LookRunner.Install();
        }
    }
    /// <summary>The material it is drawn with: its own, else its type's. Null: none.</summary>
    public EntityMaterial ActiveMaterial => _material ?? Type?.Material;
    internal bool HasMaterial => ActiveMaterial is { IsNeutral:false };

    private double? _scale;

    /// <summary>
    /// Its size: 1.00 the game's, 2.00 twice as big, 0.50 half (0.25 to 4). Its picture (the game's or its look) is
    /// drawn that much bigger or smaller around its feet, and its body for touching (its hit box) grows or shrinks
    /// with it. Null: its type's (<see cref="ActorType.Scale"/>). Sprites and ancillas.
    /// </summary>
    public double? Scale
    {
        get => _scale;
        set
        {
            if (!CanBehave)
                throw new NotSupportedException($"{Name} takes no size");
            _scale = value is { } v ? Math.Clamp(v, 0.25, 4) : null;
            LookRunner.Install();
        }
    }

    /// <summary>The size it is drawn at: its own <see cref="Scale"/>, else its type's, else 1; a sprite's traits make it bigger or smaller still.</summary>
    public double ActiveScale => TraitScale == 1 ? _scale ?? Type?.Scale ?? 1 : Math.Clamp((_scale ?? Type?.Scale ?? 1) * TraitScale, 0.25, 4);

    // how many times as big its traits make it
    internal virtual double TraitScale => 1;

    /// <summary>It is drawn bigger or smaller than the game's (<see cref="ActiveScale"/> not 1).</summary>
    internal bool IsScaled => Math.Abs(ActiveScale - 1) > 0.004;

    /// <summary>The behavior that runs it: its own, else its type's, else null (the game's own).</summary>
    public IBehavior ActiveBehavior => _behavior ?? Type?.Behavior;

    // The behavior started on it (Start called), to stop it when another takes its place or the actor goes.
    internal IBehavior Started;
    internal virtual bool CanBehave => false;

    /// <summary>
    /// The game's own behavior of this frame (a mod's sprite: its type's Update), from within its behavior: before,
    /// after or instead of the behavior's own code. <paramref name="move"/> false: it keeps its place (the game's
    /// look, attacks and hurts, the behavior's moves).
    /// </summary>
    public void RunOriginal(bool move = true)
    {
        if (!Exists)
            return;
        int x = X, y = Y, z = Z;
        var parts = PixelParts;
        RunGameBehavior();
        if (!move && Exists)
        {
            X = x;
            Y = y;
            Z = z;
            PixelParts = parts;
        }
    }

    // The parts of a pixel it has gone beyond its place, where the game keeps them (left as they are, a slow step would add up wrong).
    internal virtual (byte X, byte Y, byte Z) PixelParts { get => default; set { } }

    internal virtual void RunGameBehavior() { }

    /// <summary>Moves by its speed this frame, as the game moves it.</summary>
    public abstract void Move();

    /// <summary>The game's walls where its body is now (false for Link: his own moves keep him out of them).</summary>
    public virtual bool TouchesWall() => false;

    /// <summary>
    /// Moves by its speed and keeps out of walls; true when it ran into one. Sprites as the game's do (moved, then
    /// pushed back out of the wall ahead); others slide along it (each way on its own).
    /// </summary>
    public virtual bool Step()
    {
        int x0 = X, y0 = Y;
        Move();
        if (!TouchesWall())
            return false;
        int x1 = X, y1 = Y;
        Y = y0;
        if (TouchesWall())
            X = x0;
        Y = y1;
        if (TouchesWall())
            Y = y0;
        return true;
    }

    /// <summary>Faces the way it moves (the larger axis of its speed), when it moves.</summary>
    public void FaceMovement()
    {
        int vx = VelocityX, vy = VelocityY;
        if (vx != 0 || vy != 0)
            Facing = Math.Abs(vx) > Math.Abs(vy) ? (vx < 0 ? Facing.Left : Facing.Right) : (vy < 0 ? Facing.Up : Facing.Down);
    }

    /// <summary>This actor is gone (its slot freed or taken by another).</summary>
    public GameEvent<ActorEventArgs> Removed => _removed ??= new("Removed");
    internal GameEvent<ActorEventArgs> OnRemoved => _removed;
    private GameEvent<ActorEventArgs> _removed;

    /// <summary>The middle of its body, in world pixels.</summary>
    public (int X, int Y) Center
    {
        get
        {
            var b = HitBox;
            return (b.X + b.Width / 2, b.Y + b.Height / 2);
        }
    }

    /// <summary>
    /// Where the picture being drawn shows it: the top left of its body in world pixels, raised by its height. For what a mod
    /// draws on it at the window's size (<see cref="HudDrawings"/>), <see cref="WorldRegistry.PointOn"/> gives the window's point.
    /// With motion smoothing, pictures are drawn between two of the game's frames and it is part of the way in them: a mark
    /// or a light placed by <see cref="X"/> and <see cref="Y"/> would tremble around it. Elsewhere than in a drawing: its
    /// place now.
    /// </summary>
    public (int X, int Y) ShownAt
    {
        get
        {
            int i = Presentation.Hd.MotionSmoothing.Drawing ? PictureObject : -1;
            return i < 0 ? (X, Y - Z) : (X + Presentation.Hd.MotionSmoothing.ObjDX[i], Y - Z + Presentation.Hd.MotionSmoothing.ObjDY[i]);
        }
    }

    // its number among the objects of a picture between two frames (MotionSmoothing.ObjDX); -1: none
    internal virtual int PictureObject => -1;

    /// <summary>The distance in pixels to another thing's place.</summary>
    public int DistanceTo(IPlaced other) => Placement.DistanceTo(this, other);

    /// <summary>The distance in pixels to a place.</summary>
    public int DistanceTo(int x, int y) => Placement.DistanceTo(this, x, y);

    /// <summary>The way toward another thing (the larger axis).</summary>
    public Facing FacingToward(IPlaced other) => Placement.FacingToward(this, other);

    /// <summary>Its body touches the other's.</summary>
    public bool Touches(IActor other) => HitBox.Overlaps(other.HitBox);

    /// <summary>
    /// Breaks the tall grass, the bushes and the pots its body (<see cref="HitBox"/>) touches, on its floor, as Link's sword does
    /// (<see cref="WorldRegistry.Break(Box, int?, bool)"/>): how many. Called each frame, a mod's shot cuts its way through them.
    /// <paramref name="rocks"/>: the small rocks too.
    /// </summary>
    public int BreakTerrain(bool rocks = false) => WorldRegistry.Instance.Break(HitBox, Floor, rocks);

    /// <summary>
    /// Speed set toward a place (its X, Y going there, as distances are counted), <paramref name="speed"/> in 1/16
    /// pixel per frame.
    /// </summary>
    public void SetVelocityToward(int x, int y, int speed)
    {
        double dx = x - X, dy = y - Y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 1) { VelocityX = VelocityY = 0; return; }
        VelocityX = (int)Math.Round(dx / d * speed);
        VelocityY = (int)Math.Round(dy / d * speed);
    }

    /// <summary>Speed set toward another thing.</summary>
    public void SetVelocityToward(IPlaced target, int speed) => SetVelocityToward(target.X, target.Y, speed);

    /// <summary>Speed set away from another thing.</summary>
    public void SetVelocityAwayFrom(IPlaced target, int speed)
    {
        SetVelocityToward(target, speed);
        VelocityX = -VelocityX;
        VelocityY = -VelocityY;
    }

    /// <summary>Its kind and name, for logs.</summary>
    public override string ToString() => $"{Kind} {Name}";
}

/// <summary>An actor with health (every sprite, Link): it is hurt, it dies.</summary>
public abstract class Creature : Actor, ICreature
{
    /// <inheritdoc/>
    public abstract int Health { get; set; }
    /// <inheritdoc/>
    public abstract void Damage(int amount);
    /// <inheritdoc/>
    public abstract void Kill();

    /// <summary>The effects on it: burning, frozen, poisoned... (<see cref="StatusEffect"/>), to give, take away and ask for.</summary>
    public StatusSet Statuses => _statuses ??= new StatusSet(this);
    private StatusSet _statuses;

    /// <summary>This one lost health (Amount: how much).</summary>
    public GameEvent<ActorEventArgs> Damaged => _damaged ??= new("Damaged");
    internal GameEvent<ActorEventArgs> OnDamaged => _damaged;
    private GameEvent<ActorEventArgs> _damaged;

    /// <summary>This one began to die.</summary>
    public GameEvent<ActorEventArgs> Died => _died ??= new("Died");
    internal GameEvent<ActorEventArgs> OnDied => _died;
    private GameEvent<ActorEventArgs> _died;
}
