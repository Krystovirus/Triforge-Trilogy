using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Views;
using Triforge.Modding;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void AuthorAllyAndEffects(MainWindow w, string folder, int id, Action<bool, string> check)
    {
        static T Find<T>(Window win, string name) where T : Control =>
            win.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(Task.Delay(90)); }
        var bad = new ItemParts { Flair = new() { Impact = (ItemBurst)99, Frames = 500, Radius = 0, Afterimages = 99 },
            Summon = new() { Monster = 99999, Ability = (AllyAbility)99, Hearts = 83, Rest = -10, Power = 0 } };
        var fixedParts = bad.ForPlay();
        check(fixedParts.Flair is { Impact: ItemBurst.None, Frames: 48, Radius: 6, Afterimages: 6 } &&
            fixedParts.Summon is { Ability: AllyAbility.Brawl, Hearts: 20, Power: 1, Rest: 12 } && fixedParts.Summon.Monster == (int)EnemyId.Octorok &&
            bad.Flair.Frames == 500 && bad.Summon.Hearts == 83, "out-of-range abilities are bounded on a deep copy");
        var ray = new ItemCastMotion(new ItemEffect { Shape = ItemCast.Volley, FaceTravel = true, Count = 3, Spread = 60, AnimationFrames = 2 }, 0, 0, Math.PI / 2);
        ray.Step(null, null); ray.Step(null, null);
        var angles = new List<(double Angle, int Frame)>();
        ItemCastDrawing.Draw(ray, (_, _, _, _, _, _, _) => { }, (_, _, f, _, angle) => angles.Add((angle, f)));
        check(angles.Count == 3 && angles.All(s => s.Frame == 1) && Math.Abs(angles[0].Angle - Math.PI / 3) < 0.001 &&
            Math.Abs(angles[2].Angle - 2 * Math.PI / 3) < 0.001, "each volley sprite turns through its own flight angle and advances at the selected rate");
        var variant = w.SpritesModel.Duplicate(w.SpritesModel.All.First(s => s.Id == (int)EnemyId.Octorok));
        variant.Name = "Reed scout"; variant.Size = 125;
        w.TestDatabaseWindow = db =>
        {
            db.Show(); db.TestSelectOwnItem(id); Pump(Task.Delay(70));
            Click(Find<Button>(db, "AddRecipePart"));
            Click(Find<Button>(db, "AddItemPartSummon"));
            Find<ComboBox>(db, "SummonMonster").SelectedItem = "Reed scout · project variant";
            Find<TextBox>(db, "SummonName").Text = "Reedling";
            Find<NumericUpDown>(db, "PartAllyHealth").Value = 6;
            Find<NumericUpDown>(db, "PartAllyPower").Value = 5;
            Find<NumericUpDown>(db, "PartAllyRest").Value = 30;
            Find<NumericUpDown>(db, "PartAllyHover").Value = 4;
            check((string)Find<ComboBox>(db, "SummonMonster").SelectedItem == "Reed scout · project variant", "the ally editor selects a real project variant");
            Snap(db, Path.Combine(folder, "summon-ally.png"));
            Click(Find<Button>(db, "AddRecipePart"));
            Click(Find<Button>(db, "AddItemPartEffects"));
            Find<ComboBox>(db, "FlairElement").SelectedIndex = Array.FindIndex(ItemEffectArt.All, e => e.Id == "flowers");
            Find<ComboBox>(db, "FlairRelease").SelectedIndex = (int)ItemBurst.Petals;
            Find<ComboBox>(db, "FlairImpact").SelectedIndex = (int)ItemBurst.Shards;
            Find<NumericUpDown>(db, "PartFlairFrames").Value = 22;
            Find<NumericUpDown>(db, "PartFlairRadius").Value = 21;
            Find<Button>(db, "ReplayWeaponEffects").BringIntoView();
            Click(Find<Button>(db, "ReplayWeaponEffects")); Snap(db, Path.Combine(folder, "weapon-effects.png"));
            db.Checkpoint();
            Click(Find<Button>(db, "RemoveRecipeEffects"));
            Click(Find<Button>(db, "RecipeSummon")); Click(Find<Button>(db, "RemoveRecipeSummon"));
            Pump(db.Undo()); Pump(db.Undo()); db.TestSelectOwnItem(id);
            check(w.SpritesModel.More.OwnItems.Single(i => i.Id == id).Parts is { Summon.Name: "Reedling", Flair.Frames: 22 },
                "undoing the two removals restores both fully configured abilities");
            db.Accept();
        };
        Pump(w.EditDatabase("Items", 0));
    }

    private static void CheckAlliedItem(int id, List<(bool, string)> results, Action<int, int> stand, Action<int> equip,
        Action<Buttons> frame, Action<int> frames, Action<string> capture)
    {
        var item = Game.Items.Mods.Types.Values.OfType<ProjectItems.Item>().Single(i => i.Number == id);
        var ally = item.Ally;
        if (ally == null) { results.Add((false, "the project registers its item companion")); return; }
        ally.Leave();
        foreach (var s in Game.Actors.Sprites.ToArray()) s.Remove();
        stand(12, 14); equip(id); Game.Link.Magic = 128; frames(70);
        frame(Buttons.Y); frames(2);
        results.Add((ally.IsWithLink && ally.MaxHealth == 48 && ally.Height == 4 && ally.Attacks.Single().Damage == 5 &&
            ally.Sprite is { Kind: ActorKind.Npc, ContactDamage: 0, ActiveScale: 1.25 }, "using the item calls a friendly body with the project variant’s size and the chosen health, hover and attack"));
        results.Add((ItemFlairRunner.Count > 0, "using the equipped item emits its chosen release effect in the game"));
        capture("ally-summon-in-game");
        ItemEffectRunner.Clear(); // Only the ally can damage the target in the following fight.
        var foe = Game.Sprites[(SpriteId)EnemyId.Octorok].Spawn(Game.Link.X + 50, Game.Link.Y);
        if (foe == null) { results.Add((false, "the companion fight has an enemy slot")); ally.Leave(); return; }
        frame(Buttons.None); foe.Health = 40;
        int x = foe.X, y = foe.Y, health = Game.Link.Health;
        bool attacked = false;
        for (int f = 0; f < 360 && foe.Exists; f++)
        {
            foe.X = x; foe.Y = y;
            frame(Buttons.None);
            attacked |= ally.Attacking != null;
            if (foe.Health < 40) break;
        }
        results.Add((attacked && (!foe.Exists || foe.Health < 40),
            $"the allied monster independently targets and damages a hostile monster of the same appearance (attacked {attacked}, health {foe.Health}, age {ally.Age})"));
        if (foe.Exists) foe.Remove();
        capture("ally-fight-in-game");
        if (ally.Sprite != null) { ally.X = Game.Link.X; ally.Y = Game.Link.Y; }
        int before = Game.Link.Health; frames(16);
        results.Add((Game.Link.Health == before && before <= health && !Game.Actors.Enemies.Any(e => e == ally.Sprite),
            "the summoned creature can touch Link safely and is excluded from the enemy list"));
        CompanionRunner.ToFileData(); ally.Leave(); CompanionRunner.FromFileData();
        results.Add((ally.IsWithLink && Game.Companions.WithLink.Count(c => c == ally) == 1, "the party restores exactly one summoned ally from the saved file data"));
        frames(75); frame(Buttons.Y); frames(2);
        results.Add((!ally.IsWithLink && ally.Sprite == null, "using the item again dismisses its ally and removes its body"));
        ally.Leave(); CompanionRunner.ToFileData(); ItemEffectRunner.Clear();
        var healer = ItemAlly.Register(GameDataMod.Instance, 912, new ItemSummon { Name = "Practice healer", Ability = AllyAbility.Heal, Power = 8, Rest = 30 });
        int originalHealth = Game.Link.Health;
        Game.Link.Health = 8;
        healer.Join();
        for (int i = 0; i < 360 && Game.Link.Health == 8; i++) frame(Buttons.None);
        results.Add((Game.Link.Health >= 16, "a healing summon restores a heart to Link without an enemy present"));
        var flute = new ProjectItems.Item { Magic = 8, Parts = new ItemParts { Summon = new() }, Ally = healer };
        bool freeDismissal = flute.MagicCost == 0;
        flute.Use(new ItemUse());
        results.Add((freeDismissal && !healer.IsWithLink && flute.MagicCost == 8, "a pure summoning item can dismiss its ally even with no magic left"));
        Game.Link.Health = originalHealth;
        var charm = new ProjectItems.Item { Number = 913, Label = "Ally charm", Parts = new ItemParts { Summon = new() { WhileEquipped = true } } };
        ProjectItems.Use(new[] { charm }); equip(charm.Number); frames(30);
        frame(Buttons.Y); frames(35); frame(Buttons.Y); frames(5);
        bool stayed = charm.Ally.IsWithLink && Game.Companions.WithLink.Count(c => c == charm.Ally) == 1;
        equip(id); frames(10);
        results.Add((stayed && !charm.Ally.IsWithLink, "an equipped ally stays through repeated item presses and leaves when Link switches items"));
        charm.Ally.Leave(); ProjectItems.Give(charm.Number, false);
        var arrow = new ProjectItems.Item { Does = "arrow", Parts = new ItemParts { Flair = new() { Release = ItemBurst.None, Impact = ItemBurst.Shards, Frames = 12 } } };
        arrow.Use(new ItemUse { X = Game.Link.X, Y = Game.Link.Y, Facing = Game.Link.Facing });
        var shot = Game.Actors.OfType<Triforge.Api.Ancilla>().FirstOrDefault(a => a.Id == AncillaId.Arrow);
        bool quiet = ItemFlairRunner.Count == 0 && shot != null;
        shot?.Remove(); frame(Buttons.None);
        bool burst = ItemFlairRunner.Count == 1;
        frames(12);
        results.Add((quiet && burst && ItemFlairRunner.Count == 0, "a native arrow can have just an impact burst, which expires at the authored duration"));
        var blade = new ProjectItems.Item { Number = 914, Label = "Practice blade", Parts = new ItemParts { Stroke = ItemStroke.Thrust,
            StrokeReach = 36, Flair = new() { Release = ItemBurst.None, Impact = ItemBurst.Shards, Afterimages = 5 } } };
        stand(12, 16); frame(Buttons.None);
        int targetX = Game.Link.X + 27, targetY = Game.Link.Y;
        var target = Game.Sprites[(SpriteId)EnemyId.Octorok].Spawn(targetX, targetY);
        if (target == null) { results.Add((false, "the weapon effect test has an enemy slot")); return; }
        frame(Buttons.None); target.Health = 32; target.Harmless = true;
        blade.Use(new ItemUse { X = Game.Link.X, Y = Game.Link.Y, Facing = Game.Link.Facing });
        bool weaponImpact = false, afterimages = false;
        for (int i = 0; i < 32 && target.Exists; i++)
        {
            target.X = targetX; target.Y = targetY; frame(Buttons.None);
            afterimages |= WeaponRunner.Swing?.Stroke.Trail == 5;
            weaponImpact |= ItemFlairRunner.Count > 0;
        }
        results.Add((afterimages && weaponImpact && (!target.Exists || target.Health < 32), "the native-art weapon retains its selected afterimage count and creates an impact burst on a damaging thrust"));
        if (target.Exists) target.Remove();
        ItemEffectRunner.Clear();
    }
}
