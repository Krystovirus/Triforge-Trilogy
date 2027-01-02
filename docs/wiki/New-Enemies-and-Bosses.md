# New enemies and bosses

A new kind of sprite is a class deriving from [ModSpriteType](ModSpriteType): `Update` is how it acts, `Draw` how
it looks. The game applies its own rules to it: the sword and the arrows hurt it, it is pushed back, it flashes, it
dies and leaves its prize.

## A sprite type

```csharp
public sealed class Slime : ModSpriteType
{
    private sealed class Mind { public int Wait; }
    private readonly ModImage _picture;

    public Slime(ModImage picture) => _picture = picture;

    public override string Id => "Slime";              // its full name is "<the mod's Id>.Slime"
    public override int Health => 4;
    public override int ContactDamage => 1;

    public override void Update(Sprite sprite)
    {
        sprite.CheckContactWithLink();                  // Link's weapons hurt it, its touch hurts Link
        var mind = sprite.Data<Mind>();
        if (mind.Wait > 0) { mind.Wait--; return; }
        sprite.SetVelocityToward(Game.Link, 8);
        if (!sprite.Step())                             // moved, stopping at walls; false: blocked
            mind.Wait = 30;
    }

    public override void Draw(Sprite sprite)
    {
        int frame = sprite.Age / 12 % _picture.FrameCount;
        Game.Graphics.DrawWorld(_picture, frame, sprite.X, sprite.Y);
    }
}
```

- `Update` runs each frame the sprite is active. `CheckContactWithLink` is what makes the game's rules of contact
  apply: without it, weapons go through the sprite and it never hurts Link.
- `sprite.Data<T>()` is this sprite's own data. It is kept in save states.
- `Draw` is called when the game draws its sprites. Positions are world pixels.

## Register it, make it appear

```csharp
var slime = context.RegisterSprite(new Slime(context.LoadImage("Content/slime.png", 16, 16)));

// one beside Link, now
slime.Spawn(Game.Link.X + 32, Game.Link.Y);

// placed in a room of the game: it appears each time the room loads
Game.World.Rooms[RoomId.LinksHouse].Change(room => room.ModSprites.Add(new RoomModSprite(slime, 12, 20)));

// placed in an area of the overworld
Game.World.Areas[AreaId.LinksHouse].AddSprite(20, 30, slime);

// placed on a map and in a room made in the GD Editor, by their names
Game.World.Project.Map("Misty Hollow")?.AddSprite(20, 12, slime);
Game.World.Project.Room("Hall")?.AddSprite(15, 14, slime);
```

The last two do nothing when the game data played has no such map or room ([The world](The-World#worlds-made-in-the-gd-editor)).

A registered type is also in `Game.ModTypes` under its full name, with the events and the members of every type
([Actors](Actors)): `Game.ModTypes["MyMod.Slime"].Died`.

## What the type decides

| Member | What it is |
|---|---|
| `Kind` | What it is: an enemy, unless it says otherwise (a shot, a thing to pick up, a decoration...). It decides its list in `Game.Actors`, so whether an attack that looks for enemies finds it. |
| `Health`, `ContactDamage` | Its hit points, and the damage of its touch: a number of the game's own list, 2 = none, 1 = half a heart, 3 = one heart, 5 = two, 6 = four. |
| `HitBoxShape` | Its body, one of the game's shapes. |
| `RulesFrom` | A sprite of the game whose rules it takes (what hurts it, how it dies). |
| `Untouchable` | Nothing touches it (a decoration). |
| `StaysOffScreen` | It keeps acting off the screen. Without it, one placed in a large room goes once it is far out of the view, until Link comes in again. |
| `OnSpawn(sprite)` | Called as each one appears: set it up, or remove it at once. |

## A shot of your own

A shot is a sprite type that flies straight on. This wave cuts the grass, the bushes and the pots on its way, and strikes
the enemies as Link's sword beam does.

```csharp
public sealed class Wave : ModSpriteType
{
    private readonly ModImage _picture;

    public Wave(ModImage picture) => _picture = picture;

    public override string Id => "Wave";
    public override ActorKind Kind => ActorKind.Projectile;    // a shot: not one of the enemies it looks for
    public override int ContactDamage => 2;             // its touch does nothing to Link
    public override bool Untouchable => true;           // and his weapons nothing to it

    public override void Update(Sprite wave)
    {
        wave.Move();
        wave.BreakTerrain();
        foreach (var enemy in Game.Actors.Enemies.Alive.Touching(wave.HitBox))
            enemy.Hurt(Weapon.Beam);
        if (wave.TouchesWall() || !Game.World.IsOnScreen(wave.X, wave.Y, 16, 16))
            wave.Remove();
    }

    public override void Draw(Sprite wave) => Game.Graphics.DrawWorld(_picture, 0, wave.X, wave.Y);

    public void Shoot()                                 // from Link, the way he faces, three pixels a frame
    {
        var (x, y) = Game.Link.Facing switch
        {
            Facing.Up => (0, -48), Facing.Down => (0, 48), Facing.Left => (-48, 0), _ => (48, 0),
        };
        Spawn(Game.Link.X, Game.Link.Y + 4, wave => (wave.VelocityX, wave.VelocityY) = (x, y));
    }
}
```

## A boss

A boss is a sprite type that ends as the game's bosses do: the explosions, then the heart container.

```csharp
public sealed class Golem : ModSpriteType
{
    private sealed class Fight { public bool Over; }
    private readonly ModImage _picture;

    public Golem(ModImage picture) => _picture = picture;

    public override string Id => "Golem";
    public override int Health => 40;
    public override int ContactDamage => 3;             // one heart
    public override bool StaysOffScreen => true;

    public event Action Beaten;

    public override void Update(Sprite sprite)
    {
        var fight = sprite.Data<Fight>();
        if (fight.Over) return;
        sprite.CheckContactWithLink();
        if (sprite.Health <= 8)                        // nearly out of health: it ends as a boss
        {
            fight.Over = true;
            Game.Effects.DefeatBoss(sprite, heartContainer: true, died: () => Beaten?.Invoke());
            return;
        }
        sprite.SetVelocityToward(Game.Link, 6);
        sprite.Step();
    }

    public override void Draw(Sprite sprite) => Game.Graphics.DrawWorld(_picture, 0, sprite.X - 8, sprite.Y - 16);
}
```

The Warden of Small Quest is a complete boss with a weakness (`mods/SmallQuest/Warden.cs` in the repository,
explained in [A complete game](A-Complete-Game)).

## Good to know

- The console had 16 sprite slots. Mods' sprites have slots beyond them: `Game.Actors.MaxModSprites`.
- A sprite type that throws is removed, the error written to `Mods/mods.log`.
- To change a sprite of the game rather than make a new one, put a [behavior](Writing-Behaviors) or a
  [look](Graphics) on its type.
