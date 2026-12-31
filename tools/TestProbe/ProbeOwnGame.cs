using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace Probe;

/// <summary>
/// PROBE=owngame: a mod that is a game of its own (docs/wiki/A-Game-of-Your-Own.md): a ball the player moves, straight from the start, its whole
/// state in one block of bytes (saved at frame 300 of it, moved, loaded at 420, then back in time at 560), its own Items, Map and counters on
/// the lower screen, its own sound (POWNSOUND=0: the game's own too). POWNTITLE=1: a title of its own instead, whose Start goes into file 2. POWNRESET=N: Reset at that frame.
/// Logs "own:".
/// </summary>
internal static class ProbeOwnGame
{
    private static readonly byte[] s_world = new byte[4096];   // 0-3 the ball's x, 4-7 its y, 8-11 its frames; the rest: noise that stays
    private static int X { get => BitConverter.ToInt32(s_world, 0); set => BitConverter.TryWriteBytes(s_world.AsSpan(0), value); }
    private static int Y { get => BitConverter.ToInt32(s_world, 4); set => BitConverter.TryWriteBytes(s_world.AsSpan(4), value); }
    private static int Frames { get => BitConverter.ToInt32(s_world, 8); set => BitConverter.TryWriteBytes(s_world.AsSpan(8), value); }

    private static Buttons s_held;
    private static int s_all, s_blocks, s_spells = 3;
    private static double s_phase;

    public static void Start(ModContext ctx)
    {
        bool title = Game.Launch.Get("POWNTITLE") == "1";
        int reset = int.TryParse(Game.Launch.Get("POWNRESET"), out int n) ? n : -1;
        new Random(5).NextBytes(s_world.AsSpan(12));
        (X, Y, Frames) = (128, 112, 0);
        if (title)
        {
            Game.Ui.Title.ReplaceWithName("My own game");
            Game.Events.Input.Read.Subscribe(e =>
            {
                if (Game.Ui.Title.IsShown && (e.Held & ~e.Previous & Buttons.Start) != 0)
                    ctx.Log($"own: Start on the title: file 2 {Game.Ui.Title.ToFile(2)}");
            });
        }
        else
            Game.Ui.Title.StraightToFile = 1;
        Game.Sound.GameOff = Game.Launch.Get("POWNSOUND") != "0";   // (0: the game's own sound goes on, to compare)
        Game.Replay.KeptForRewind = 600;
        ctx.KeepState(() => (byte[])s_world.Clone(), bytes =>
        {
            ctx.Log($"own: a state is put back: {bytes?.Length.ToString() ?? "none"} bytes");
            bytes?.CopyTo(s_world, 0);
        });
        var bus = Game.Sound.CreateBus(ctx, "own game");
        bus.Process = block =>
        {
            s_blocks++;
            for (int i = 0; i + 1 < block.Output.Length; i += 2)
            {
                block.Output[i] = block.Output[i + 1] = (float)Math.Sin(s_phase) * 0.1f;
                s_phase += 2 * Math.PI * 440 / block.SampleRate;
            }
        };
        // the player's buttons are the ball's, Link has none
        Game.Events.Input.Read.Subscribe(e =>
        {
            s_held = Game.World.IsPlaying ? e.Held : Buttons.None;
            if (Game.World.IsPlaying)
                e.Held = Buttons.None;
        });
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            s_all++;
            if (s_all % 20 == 0 && s_all < 400)
                ctx.Log($"own: frame {s_all}: module {Triforge.ZeldaGame.Ram.main_module_index:X2}.{Triforge.ZeldaGame.Ram.submodule_index}, file {Triforge.ZeldaGame.Ram.srm_var1 >> 1}, playing {Game.World.IsPlaying}, blocks {s_blocks}");
            if (s_all == reset)
                Game.Ui.Title.Show();
            if (!Game.World.IsPlaying)
                return;
            Frames++;
            X += ((s_held & Buttons.Right) != 0 ? 2 : 0) - ((s_held & Buttons.Left) != 0 ? 2 : 0);
            Y += ((s_held & Buttons.Down) != 0 ? 2 : 0) - ((s_held & Buttons.Up) != 0 ? 2 : 0);
            if (Frames == 1)
                ctx.Log($"own: plays at frame {s_all}, room {Triforge.ZeldaGame.Ram.dungeon_room_index:X}, Link at {Game.Link.X},{Game.Link.Y}, blocks of sound {s_blocks}");
            if (s_all is 500 or 620 or 621 or 760 or 761 or 830)
                ctx.Log($"own: frame {s_all}: ball {X},{Y} at its frame {Frames}, Link {Game.Link.X},{Game.Link.Y}, blocks {s_blocks}, lower screen {Game.Ui.LowerScreen.IsShown} status {Game.Ui.LowerScreen.HasStatus}, noise {s_world.Skip(12).Sum(b => b)}");
        });
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            if (s_all == 500) ProbeStates.Save();
            if (s_all == 620) ProbeStates.Load();
            if (s_all == 760) ctx.Log($"own: back in time by {Triforge.Engine.Play.Rewind.Go(120)} frames");
        });
        Game.Ui.Hud.AddFixed(p =>
        {
            if (!Game.World.IsPlaying)
                return;
            p.Fill(p.GameView, new Color(18, 40, 60));
            float unit = p.GameScale;
            var at = p.GamePoint(X, Y);
            p.Disc(at, 12 * unit, UiTheme.Gold);
            p.TextCentered($"{Frames}", p.GameView.Center.X, p.GameView.Y + 20 * unit, UiTheme.Text, UiTextSize.Title);
        });
        var lower = Game.Ui.LowerScreen;
        lower.Items.Replace(page =>
        {
            var p = page.Painter;
            p.Fill(page.Place, UiTheme.Value);
            for (int i = 0; i < 4; i++)
            {
                int side = (int)(110 * p.S), spell = i;
                var box = new Rectangle(page.Place.X + (int)((20 + i * 140) * p.S), page.Place.Y + (int)(30 * p.S), side, side);
                p.Fill(box, i < s_spells ? UiTheme.Bar : UiTheme.Row);
                p.TextCentered($"Spell {i + 1}", box.Center.X, box.Center.Y - p.LineHeight(UiTextSize.Normal) / 2, UiTheme.Text);
                page.OnTouch(box, () => ctx.Log($"own: spell {spell + 1} touched"));
            }
        }, "Spells");
        lower.Map.Replace(page =>
        {
            page.Painter.Fill(page.Place, new Color(30, 90, 50));
            page.Painter.TextCentered("The mod's own map", page.Place.Center.X, page.Place.Center.Y, UiTheme.Text, UiTextSize.Large);
            page.Painter.Fill(new Rectangle(page.Place.Right - 20, page.Place.Y, 400, 40), Color.Red);   // (past its place: cut)
        });
        lower.Status.Replace(page =>
        {
            page.Painter.Fill(page.Place, new Color(60, 20, 60));
            page.Painter.Text($"Lives 3   Magic {Frames / 10}", page.Place.X + 10 * page.Painter.S, page.Place.Y + 16 * page.Painter.S, UiTheme.Text, UiTextSize.Large);
        });
    }
}
