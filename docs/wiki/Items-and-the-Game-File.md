# Items and the game file

## Link's items

`Game.Items` ([ItemRegistry](ItemRegistry)) has every item and piece of equipment, by name.

```csharp
Game.Items[ItemId.Hookshot].Give();
Game.Items[Equipment.Sword].Level = 3;                       // the tempered sword, shown at once
Game.Items[ItemId.Bow].Take();
Game.Items.Bottles[1].Content = BottleContent.RedPotion;     // the second bottle

var item = Game.Items.Equipped;                              // the Y item
if (item != null)
    context.Log($"{item.Name}, level {item.Level} of {item.MaxLevel}");
foreach (var owned in Game.Items.YItems.Where(i => i.Has))
    context.Log(owned.Name);
```

Pendants and crystals are [DungeonPrize](DungeonPrize):

```csharp
DungeonPrize.Pendant(1).Give();
if (Game.Items.Crystals.All(c => c.Has))
    context.Log("All seven crystals");
```

Giving an item as the game does, Link holding it over his head with its tune:

```csharp
Game.Link.Receive(ReceiptId.PieceOfHeart);
```

## What is given, and where

`Game.Events.Player.ItemGiving` is raised before Link receives anything: a chest, a person's gift, a prize. A
handler may give something else.

```csharp
Game.Events.Player.ItemGiving.Subscribe(e =>
{
    if (e.Item == ReceiptId.FiveRupees)
        e.Item = ReceiptId.TwentyRupees;         // every five rupees found is twenty
});
Game.Events.Player.ItemReceived.Subscribe(e => context.Log($"Link got {e.Item}"));
```

## New items

A new item is a class deriving from [ModItemType](ModItemType): an icon, a name, and what Y does. Once given, it
shows on a second page of Link's item menu (right of the game's last item); equipped, its icon is in the HUD's box.

```csharp
public sealed class Whistle : ModItemType
{
    private readonly ModImage _icon;
    public Whistle(ModImage icon) => _icon = icon;

    public override string Id => "Whistle";
    public override string Name => "WHISTLE";
    public override ModImage Icon => _icon;
    public override int MagicCost => 4;
    public override int Cooldown => 30;               // frames before it can be used again

    public override void Use(ItemUse use)
    {
        Game.Sound.PlayEffect(SoundEffect.Secret);
        foreach (var enemy in Game.Actors.Enemies.Alive.Near(use.X, use.Y, 64))
            enemy.SetVelocityAwayFrom(Game.Link, 32);
    }
}
```

```csharp
var whistle = context.RegisterItem(new Whistle(context.LoadImage("Content/whistle.png")));
Game.Items.Mods.Give(whistle);
Game.Items.Mods.Equip(whistle);

// in a chest of a room of the mod
var room = new RoomDefinition();
room.Chests.Add(new RoomChest(whistle));
```

`Hold` and `Release` are there for an item used while Y stays held.

## How the game's items work

`Game.Items.Functions` ([ItemFunctions](ItemFunctions)) turns the game's own rules around: what weapons do, what
things cost, what falls out of bushes.

```csharp
var rules = Game.Items.Functions;
rules.HookshotStuns = false;
rules.SwordBeamAtAnyHealth = true;
rules.PotionHealth = 8 * 6;                      // a red potion gives six hearts
rules.Reset();
```

What each weapon takes from one kind of enemy alone is `Game.Sprites[id].WeaponRows`: for each of the 16 classes of weapons, the row
of `WeaponDamages` it uses, or -1 for the game's.

## Past the game's limits

```csharp
Game.Link.Limits.MaxHearts = 30;                 // set in Load
Game.Link.Limits.MaxRupees = 9999;
Game.Link.Limits.MaxBombs = 99;
```

## The places of a randomizer's seed

When the player plays a seed of the Randomizer, it tells the other mods the places where there is something to find:
`Game.Items.Places` ([ItemPlaces](ItemPlaces)). A mod that shows them its own way (a map, a list, a second screen) reads
that list; it needs no reference to the Randomizer, and works without it: the list is then empty.

```csharp
IReadOnlyList<ItemPlace> shown = null;
Game.Events.Frame.Ended.Subscribe(_ =>
{
    var places = Game.Items.Places.All;
    if (ReferenceEquals(places, shown)) return;      // the same list until something in it changes
    shown = places;
    int left = places.Count(p => !p.IsTaken), now = places.Count(p => p.Reach == PlaceReach.Yes);
    context.Log($"{left} places left, {now} within reach");
});
```

Each [ItemPlace](ItemPlace) has its name, its point on the map (`Spot`, `X`, `Y`, `IsDarkWorld`), whether it was emptied,
whether Link can get there with what he has, and the item when the player saw it there. The list says only what the
player may know. It is empty when the player turned the Randomizer's tracker off.

A mod that moves the items about itself gives its own places with `Game.Items.Places.Tell`.

## Shops

A shop of the mod's own, opened from code: a question and its offers.

```csharp
Game.Shops.Open("What would you like?", new[]
{
    new ShopOffer(ReceiptId.RedPotion, 120),
    new ShopOffer(ReceiptId.TenBombs, 50),
    new ShopOffer("A blessing", 200, () => Game.Link.Heal(160)),
});
```

For more goods, with pictures and descriptions, open a whole page: [Fight screens](Fight-Screens).

The game's own shops are stocked with `Game.Shops.SetStock`.

## The game file

`Game.File` ([GameFile](GameFile)) is the game file being played, as the game keeps it: its fields by name
([FileField](FileField)), any other byte by its offset, words with `Words`. What has a name in the API is better reached by its name (`Game.Link.Rupees`,
`Game.Story.Progress`); the bytes are for the rest.

```csharp
context.Log($"file {Game.File.Number}, {Game.File.Size} bytes");
int rupees = Game.File.Words[FileField.Rupees];  // a word of the file
int bombs = Game.File[FileField.Bombs];          // a byte of the file
```

A mod's own progress goes in `context.FileData`, saved with the file ([Your first mod](Your-First-Mod)). Players can change it in the launcher's save editor: [The save editor and your mod](Save-Editor-for-Mods).

## Good to know

- Counters set on Link (`Rupees`, `Bombs`, `Arrows`) count up or down on the HUD as the game does.
- The game's RAM itself is `Game.Memory`, by the names of the original variables or by address: for what nothing
  else reaches.
