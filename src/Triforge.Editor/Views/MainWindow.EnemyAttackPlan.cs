using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using System.Runtime.CompilerServices;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private async Task<bool> EditEnemyAttackPlan(Window owner, EventCommand command)
    {
        if (!EnemyAttackPlan.Read(command.T, out var plan, out var why))
        {
            await Dialogs.Ask(owner, "Attack plan", why, "Close");
            return false;
        }
        var numbers = CommandNumbers(command, EventCommands.Kind(command.Op));
        EnemyAttackPlanEditor editor = null;
        var win = new EventWindow("Enemy attack planner", "Arrange phases, rehearse the fight, then save the plan as one event command.", (EventWindow w) =>
        {
            editor = new EnemyAttackPlanEditor(w, plan, numbers, EnemyChoices(ParamKind.EnemyTarget));
            w.OkCheck = () => EventCombat.Problem(new EventCommand("enemyplan", editor.Plan.ToJson(), numbers.ToArray()));
            return editor;
        }) { Width = 1280, Height = 880, MinWidth = 1000, MinHeight = 640 };
        if (TestCommandWindow != null) TestCommandWindow(win); else await win.ShowDialog(owner);
        if (!win.Ok) return false;
        command.N = numbers.Take(2).ToArray(); command.T = editor.Plan.ToJson();
        return true;
    }

    private void EnemyPlanCommandSettings(EventWindow win, StackPanel page, List<int> n, StrongBox<string> text)
    {
        page.Children.Add(EventWindow.Row("Enemy", win.Choice(EnemyChoices(ParamKind.EnemyTarget), n[0], v => n[0] = v)));
        var summary = EventWindow.Note(EnemyAttackPlan.Read(text.Value, out var plan, out _) ? $"{plan.Name} · {plan.Phases.Count} phases" : "This plan needs repair.");
        page.Children.Add(summary);
        page.Children.Add(EventWindow.Note("Build a sequence of projectile formations, melee attacks and pauses. The visual planner includes replay, frame stepping and a movable target."));
        var open = new Button { Name = "OpenEnemyAttackPlanner", Content = "Open visual attack planner…", Classes = { "gold" } };
        open.Click += async (_, _) =>
        {
            var draft = new EventCommand("enemyplan", text.Value, n.Take(2).ToArray());
            if (!await EditEnemyAttackPlan(win, draft)) return;
            text.Value = draft.T; n[0] = draft.Arg(0, -2); n[1] = draft.Arg(1);
            win.Rebuild();
        };
        page.Children.Add(open);
    }
}

internal sealed class EnemyAttackPlanEditor : Grid
{
    public EnemyAttackPlan Plan { get; private set; }
    private readonly EventWindow _window;
    private readonly List<int> _numbers;
    private readonly ListBox _phases = new() { Name = "AttackPhaseList", MinHeight = 150 };
    private readonly StackPanel _fields = new() { Spacing = 10 };
    private readonly AttackPlanPreview _preview = new() { Name = "AttackPlanPreview", MinHeight = 110, ClipToBounds = true };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _error = new() { Foreground = Brushes.Salmon, TextWrapping = TextWrapping.Wrap };
    private readonly Slider _scrub = new() { Name = "AttackPlanScrub", Minimum = 0, Maximum = 900 };
    private readonly Button _play = new() { Name = "AttackPlanPlay", Content = "Play" };
    private readonly TextBox _name;
    private readonly List<(int, string)> _targets;
    private bool _filling, _scrubbing, _onlyPhase;
    private int _selected;

    public EnemyAttackPlanEditor(EventWindow window, EnemyAttackPlan plan, List<int> numbers, List<(int, string)> targets, bool definition = false, int previewType = (int)SpriteId.GreenSwordSoldier, int[] previewColors = null)
    {
        _window = window; Plan = plan; _numbers = numbers; _targets = targets;
        _preview.ActorType=previewType; _preview.ActorColors=previewColors;
        Margin = new Thickness(18, 4, 18, 6); ColumnSpacing = 14;
        ColumnDefinitions = new ColumnDefinitions("240,330,*");
        RowDefinitions = new RowDefinitions("Auto,*"); RowSpacing = 12;
        var settings = new Grid { ColumnDefinitions = new ColumnDefinitions("1.3*,1.7*,110,220,140"), ColumnSpacing = 12 };
        var header = new Border { Background = Ui.Island, Padding = new Thickness(10), Child = settings };
        Grid.SetColumnSpan(header, 3); Children.Add(header);
        void Setting(int column, Control control) { Grid.SetColumn(control, column); settings.Children.Add(control); }
        _name = new TextBox { Name = "AttackPlanName", Text = Plan.Name };
        _name.TextChanged += (_, _) => { Plan.Name = _name.Text ?? ""; Changed(false); };
        var nameField = Field("Attack plan name", _name);
        if (definition) Grid.SetColumnSpan(nameField, 2);
        Setting(0, nameField);
        if (!definition) Setting(1, Field("Enemy", _window.Choice(targets, numbers[0], v => numbers[0] = v)));
        var repeats = _window.Number(plan.Loops, 0, 99, v => { Plan.Loops = v; Changed(); }); repeats.Name = "AttackPlanLoops";
        Setting(2, Field("Cycles (0 = repeat)", repeats));
        var take = new CheckBox { Name = "AttackPlanControlsActor", Content = "Replace native AI", IsChecked = plan.ControlsActor };
        var movementHint = new TextBlock { Name = "AttackPlanMovementHint", FontSize = 11, TextWrapping = TextWrapping.Wrap };
        void MovementHint() => movementHint.Text = take.IsChecked == true
            ? "Pauses native AI; authored maneuvers and lunges move the enemy."
            : "Keeps normal movement, native animations and attacks; adds scripted maneuvers.";
        MovementHint();
        take.IsCheckedChanged += (_, _) => { Plan.ControlsActor = take.IsChecked == true; MovementHint(); Changed(); };
        var wait = new CheckBox { Name = "AttackPlanWait", Content = "Wait for plan to finish", IsChecked = numbers[1] != 0 };
        wait.IsCheckedChanged += (_, _) => { numbers[1] = wait.IsChecked == true ? 1 : 0; Changed(false); };
        var controlSettings = new StackPanel { Spacing = 3, Children = { take, movementHint } };
        if (!definition) controlSettings.Children.Add(wait);
        Setting(3, controlSettings);
        Setting(4, Field("Range (0 = any)", _window.Number(plan.Range, 0, 4096, v => { Plan.Range = v; Changed(); })));
        var left = new DockPanel(); Grid.SetRow(left, 1);
        var top = new StackPanel { Spacing = 7 };
        var preset = new ComboBox { Name = "AttackPlanPreset", ItemsSource = EnemyAttackPlan.PresetNames, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        top.Children.Add(Field("Start from a preset", preset));
        var use = Button("Use preset", "AttackPlanUsePreset", () =>
        {
            var made = EnemyAttackPlan.Preset(preset.SelectedIndex);
            Plan.Phases = made.Phases; Plan.Name = made.Name; _name.Text = made.Name; _selected = 0;
            Plan.ControlsActor = made.ControlsActor; take.IsChecked = made.ControlsActor; MovementHint();
            Changed(); BuildFields();
        });
        top.Children.Add(use);
        top.Children.Add(Button("Append combo", "AttackAppendPreset", () =>
        {
            var next=EnemyAttackPlan.Preset(preset.SelectedIndex);
            int start=Plan.Phases.Count;
            Plan.Phases.AddRange(next.Phases.Take(32-start).Select(p=>p.Copy()));
            _selected=Math.Min(start,Plan.Phases.Count-1); Changed(); BuildFields();
        }));
        top.Children.Add(EventWindow.Head("Phases"));
        DockPanel.SetDock(top, Dock.Top); left.Children.Add(top);
        var commands = new StackPanel { Spacing = 5, Margin = new Thickness(0, 8, 0, 0) };
        commands.Children.Add(new WrapPanel { Children =
        {
            Button("+ Bullets", "AttackAddBullets", () => Add(AttackPhaseKind.Projectiles)),
            Button("+ Melee", "AttackAddMelee", () => Add(AttackPhaseKind.Melee)),
            Button("+ Rest", "AttackAddRest", () => Add(AttackPhaseKind.Rest)),
            Button("+ Tactic", "AttackAddManeuver", () => Add(AttackPhaseKind.Maneuver)),
        } });
        commands.Children.Add(new WrapPanel { Children =
        {
            Button("↑", "AttackPhaseUp", () => Move(-1)), Button("↓", "AttackPhaseDown", () => Move(1)),
            Button("Duplicate", "AttackPhaseDuplicate", () => { if (Plan.Phases.Count < 32) { Plan.Phases.Insert(_selected + 1, Plan.Phases[_selected].Copy()); _selected++; Changed(); BuildFields(); } }),
            Button("Remove", "AttackPhaseRemove", () => { if (Plan.Phases.Count > 1) { Plan.Phases.RemoveAt(_selected); _selected = Math.Min(_selected, Plan.Phases.Count - 1); Changed(); BuildFields(); } }),
        } });
        DockPanel.SetDock(commands, Dock.Bottom); left.Children.Add(commands); left.Children.Add(_phases);
        _phases.SelectionChanged += (_, _) => { if (!_filling && _phases.SelectedIndex >= 0) { _selected = _phases.SelectedIndex; if (_onlyPhase) Changed(); BuildFields(); } };
        Children.Add(left);
        var middle = new ScrollViewer { Content = _fields, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(middle, 1); Grid.SetRow(middle, 1); Children.Add(middle);
        var right = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 8 };
        Grid.SetColumn(right, 2); Grid.SetRow(right, 1); Children.Add(right);
        right.Children.Add(new StackPanel { Spacing = 5, Children = { EventWindow.Head("Rehearse the attack"), EventWindow.Note("Drag Link to test aim, lead and dodges. Enable moving target and choose a route. Pixel sparks warn before the hit; ice marks a shield.") } });
        Grid.SetRow(_preview, 1); right.Children.Add(_preview);
        var playback = new StackPanel { Spacing = 4 };
        Grid.SetRow(playback, 2); right.Children.Add(playback);
        _play.Click += (_, _) => { _preview.Playing = !_preview.Playing; UpdateStatus(); };
        var orbit = new CheckBox { Name = "AttackTargetMoves", Content = "Moving target", IsChecked = false };
        orbit.IsCheckedChanged += (_, _) => { _preview.MovingTarget = orbit.IsChecked == true; _preview.Restart(); };
        playback.Children.Add(new WrapPanel { Children = { _play, Button("Restart", "AttackPlanRestart", () => _preview.Restart()), Button("Step", "AttackPlanStep", () => { _preview.Playing = false; _preview.Step(); }), orbit } });
        var only = new CheckBox { Name = "AttackSelectedPhaseOnly", Content = "Rehearse only the selected phase" };
        only.IsCheckedChanged += (_, _) => { _onlyPhase = only.IsChecked == true; Changed(); };
        var targetMotion=new ComboBox { Name="AttackTargetMotion", ItemsSource=new[]{"Circle","Strafe","Zigzag"}, SelectedIndex=0 };
        targetMotion.SelectionChanged+=(_,_)=>{_preview.TargetMotion=Math.Max(0,targetMotion.SelectedIndex); _preview.Restart();};
        playback.Children.Add(new WrapPanel { Children={only,targetMotion} });
        void Tempo(double factor)
        {
            foreach(var phase in Plan.Phases)
            {
                phase.Windup=Math.Clamp((int)Math.Round(phase.Windup*factor),0,600);
                phase.Duration=Math.Clamp((int)Math.Round(phase.Duration*factor),1,1800);
                phase.Recovery=Math.Clamp((int)Math.Round(phase.Recovery*factor),0,600);
                phase.Interval=Math.Clamp((int)Math.Round(phase.Interval*factor),1,600);
            }
            Changed(); BuildFields();
        }

        var zoom = new Slider { Name = "AttackPlanZoom", Minimum = .75, Maximum = 3, Value = _preview.Zoom, Width = 100 };
        zoom.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) { _preview.Zoom = zoom.Value; _preview.InvalidateVisual(); } };
        playback.Children.Add(new WrapPanel { Children = { EventWindow.Note("Zoom"), zoom, EventWindow.Note("Combo pace"), Button("Faster","AttackFaster",()=>Tempo(.8)),Button("Slower","AttackSlower",()=>Tempo(1.25)) } });
        // the phases that begin only at some of its health, tried without a fight
        var health = new Slider { Name = "AttackRehearsalHealth", Minimum = 1, Maximum = 100, Value = _preview.Health, Width = 100 };
        var healthNote = EventWindow.Note("Enemy health 100 %");
        health.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty) return;
            _preview.Health = Math.Round(health.Value); healthNote.Text = $"Enemy health {_preview.Health} %";
        };
        playback.Children.Add(new WrapPanel { Children = { healthNote, health } });

        _scrub.PropertyChanged += (_, e) => { if (!_scrubbing && e.Property == RangeBase.ValueProperty) { _preview.Playing = false; _preview.Seek((int)_scrub.Value); } };
        playback.Children.Add(_scrub); playback.Children.Add(_status); playback.Children.Add(_error);
        playback.Children.Add(EventWindow.Note("Same timing and hit geometry as Test play. Native AI, walls and some projectile behavior are simulated only in-game."));
        _preview.Updated = UpdateStatus;
        Changed(); BuildFields();
    }

    private static Control Field(string label, Control control) => new StackPanel { Spacing = 3, Children = { EventWindow.Note(label), control } };
    private static Button Button(string label, string name, Action clicked)
    {
        var b = new Button { Name = name, Content = label, Padding = new Thickness(9, 5), Margin = new Thickness(0, 0, 4, 4) };
        b.Click += (_, _) => clicked(); return b;
    }
    private void Add(AttackPhaseKind kind)
    {
        if (Plan.Phases.Count >= 32) return;
        var phase = kind switch
        {
            AttackPhaseKind.Melee => EnemyAttackPlan.Preset(7).Phases[1].Copy(),
            AttackPhaseKind.Maneuver => new EnemyAttackPhase { Name = "Rush", Kind = kind, Windup = 12, Duration = 24, Recovery = 30, Speed = 32, SpeedVariation = 12 },
            AttackPhaseKind.Rest => new EnemyAttackPhase { Name = "Recovery", Kind = kind, Windup = 0, Duration = 60, Recovery = 0 },
            _ => new EnemyAttackPhase { Name = "Quick fan", Formation = AttackFormation.Fan, Count = 5, Arc = 60, Windup = 12, Duration = 1, Recovery = 10, Life = 90, Speed = 40 },
        };
        Plan.Phases.Insert(_selected + 1, phase); _selected++; Changed(); BuildFields();
    }
    private void Move(int by)
    {
        int to = _selected + by;
        if (to < 0 || to >= Plan.Phases.Count) return;
        (Plan.Phases[to], Plan.Phases[_selected]) = (Plan.Phases[_selected], Plan.Phases[to]); _selected = to;
        Changed(); BuildFields();
    }
    private void Changed(bool reset = true)
    {
        _filling = true;
        _phases.ItemsSource = Plan.Phases.Select((p, i) => $"{i + 1:00}  {p.Name}\n      {p.Kind} · {p.Frames / 60.0:0.0}s{HealthText(p)}").ToArray();
        _phases.SelectedIndex = _selected; _filling = false;
        _error.Text = Plan.Problem() ?? (_numbers[1] != 0 && Plan.Loops == 0 ? "Choose a finite cycle count before waiting." : "");
        if (reset && Plan.Problem() == null)
        {
            var rehearsal = Plan.Copy();
            if (_onlyPhase)
            {
                rehearsal.Phases = new() { rehearsal.Phases[_selected] };
                rehearsal.Phases[0].HealthAtMost = rehearsal.Phases[0].HealthAbove = 0;   // (seen whatever its health)
            }
            _preview.SetPlan(rehearsal);
            _scrub.Maximum = Math.Min(3600, rehearsal.Phases.Sum(p => p.Frames) * (rehearsal.Loops == 0 ? 3 : rehearsal.Loops) + rehearsal.Phases.Max(p => p.Life));
        }
        UpdateStatus();
    }
    private static string HealthText(EnemyAttackPhase p) => (p.HealthAtMost, p.HealthAbove) switch
    {
        (0, 0) => "",
        (_, 0) => $"\n      health at most {p.HealthAtMost} %",
        (0, _) => $"\n      health above {p.HealthAbove} %",
        _ => $"\n      health above {p.HealthAbove}, at most {p.HealthAtMost} %",
    };
    private void UpdateStatus()
    {
        var s = _preview.Simulation;
        if (s == null) return;
        _status.Text = $"Frame {s.Frame} · {s.Current.Name} · {(s.SequenceDone ? "Finishing bullets" : s.Waiting ? "Waits: no phase begins at this health" : s.Telegraph ? "Wind-up" : s.Active ? "Attack" : "Recovery")}\n{s.Bullets.Count} bullets · {_preview.Hits} target hits" + (s.Dropped > 0 ? $" · {s.Dropped} skipped at bullet limit" : "");
        _play.Content = _preview.Playing ? "Pause" : "Play";
        _scrubbing = true; _scrub.Value = Math.Min(_scrub.Maximum, s.Frame); _scrubbing = false;
    }
    private void BuildFields()
    {
        _fields.Children.Clear();
        var p = Plan.Phases[_selected];
        _fields.Children.Add(EventWindow.Head($"Phase {_selected + 1}"));
        var name = new TextBox { Name = "AttackPhaseName", Text = p.Name };
        name.TextChanged += (_, _) => { p.Name = name.Text ?? ""; Changed(false); };
        _fields.Children.Add(Field("Name", name));
        void Choice(string label, string id, string[] names, int value, Action<int> set, bool rebuild = false)
        {
            var control = _window.Choice(names.Select((s, i) => (i, s)), value, v => { set(v); Changed(); if (rebuild) BuildFields(); });
            control.Name = id; _fields.Children.Add(Field(label, control));
        }
        Control Number(string label, string id, int value, int min, int max, Action<int> set)
        {
            var control = _window.Number(value, min, max, v => { set(v); Changed(); }); control.Name = id;
            return Field(label, control);
        }
        void Pair(Control a, Control b)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 }; g.Children.Add(a); Grid.SetColumn(b, 1); g.Children.Add(b); _fields.Children.Add(g);
        }
        Choice("Phase type", "AttackPhaseKind", new[] { "Projectile formation", "Melee attack", "Rest / recovery", "Movement / tactic" }, (int)p.Kind, v => p.Kind = (AttackPhaseKind)v, true);
        if (p.Kind != AttackPhaseKind.Rest)
            Pair(Number("Wind-up (frames)", "AttackWindup", p.Windup, 0, 600, v => p.Windup = v), Number("Recovery (frames)", "AttackRecovery", p.Recovery, 0, 600, v => p.Recovery = v));
        _fields.Children.Add(Number(p.Kind == AttackPhaseKind.Rest ? "Rest duration (frames)" : "Active duration (frames)", "AttackDuration", p.Duration, 1, 1800, v => p.Duration = v));
        Pair(Number("Begins at health at most (%; 0 = any)", "AttackHealthAtMost", p.HealthAtMost, 0, 100, v => p.HealthAtMost = v),
            Number("Only while health is above (%; 0 = any)", "AttackHealthAbove", p.HealthAbove, 0, 99, v => p.HealthAbove = v));
        if (p.Kind == AttackPhaseKind.Rest) return;
        var shield = new CheckBox { Name = "AttackShielded", Content = "Shield during active phase", IsChecked = p.Shielded };
        shield.IsCheckedChanged += (_, _) => { p.Shielded = shield.IsChecked == true; Changed(); };
        _fields.Children.Add(shield);
        if (p.Kind == AttackPhaseKind.Maneuver)
        {
            Choice("Tactic", "AttackManeuver", new[] { "Rush Link", "Flank", "Retreat", "Circle Link", "Burst in facing direction", "Sidestep / dodge", "Feint then advance" }, (int)p.Maneuver, v => p.Maneuver = (AttackManeuver)v);
            Pair(Number("Added speed (16 = 1 px/frame)", "AttackSpeed", p.Speed, 1, 127, v => p.Speed = v), Number("Random extra speed", "AttackSpeedVariation", p.SpeedVariation, 0, 126, v => p.SpeedVariation = v));
            _fields.Children.Add(EventWindow.Note("When native AI is retained the maneuver adds movement without replacing its normal attacks or animation. Each cycle varies the burst speed."));
            return;
        }
        if (p.Kind == AttackPhaseKind.Melee || p.Shot == -3) Choice("Pixel FX", "AttackArt", Enum.GetNames<AttackArt>(), (int)p.Art, v => p.Art = (AttackArt)v);
        if(p.Kind==AttackPhaseKind.Melee||p.Shot==-3) Choice("Sound cue", "AttackCue", Enum.GetNames<AttackCue>(), (int)p.Cue, v=>p.Cue=(AttackCue)v);
        Choice("Aim", "AttackAim", new[] { "Lock player at wind-up", "Track the player", "Enemy facing", "Fixed direction", "Lead Link (predict movement)", "Feint: lock then reacquire" }, (int)p.Aim, v => p.Aim = (AttackAim)v, true);
        if (p.Aim == AttackAim.LeadPlayer) _fields.Children.Add(Number("Prediction strength %", "AttackLead", p.LeadStrength, 0, 150, v => p.LeadStrength = v));
        if (p.Aim == AttackAim.LeadPlayer)
            _fields.Children.Add(EventWindow.Note("Uses the API's ShootAhead prediction to aim where Link is going. Move the target during replay to try it. Native shots with their own steering may change direction after launch."));
        _fields.Children.Add(Number("Angle / offset (degrees; 0 = right)", "AttackAngle", p.Angle, -360, 360, v => p.Angle = v));
        if (p.Kind == AttackPhaseKind.Melee)
        {
            Choice("Melee pattern", "AttackMelee", new[] { "Sweeping slash", "Forward thrust", "Lunge", "Circular slam", "Bite", "Claw swipe" }, (int)p.Melee, v => p.Melee = (MeleePattern)v, true);
            Pair(Number("Reach (pixels)", "AttackReach", p.Reach, 8, 160, v => p.Reach = v), Number("Hit width (pixels)", "AttackWidth", p.Width, 2, 64, v => p.Width = v));
            if (p.Melee is MeleePattern.Sweep or MeleePattern.Claw) _fields.Children.Add(Number("Sweep arc (degrees)", "AttackArc", p.Arc, 0, 360, v => p.Arc = v));
            if (p.Melee == MeleePattern.Lunge) _fields.Children.Add(Number("Lunge travel (pixels)", "AttackTravel", p.Travel, 0, 192, v => p.Travel = v));
            _fields.Children.Add(Number("Damage (8 = one heart)", "AttackDamage", p.Damage, 0, 64, v => p.Damage = v));
            _fields.Children.Add(EventWindow.Note("Pixel sparks warn about the direction before it can hurt. A melee phase hits once. Lock player at wind-up leaves room to dodge."));
            return;
        }
        var shots = new[] { (-3, "Planned bullets (dense formations)") }.Concat(EventCombat.Shots.Select(s => (s.Id, s.Name)));
        var shot = _window.Choice(shots, p.Shot, v => { p.Shot = v; if (v != -3) { p.Count = Math.Min(16, p.Count); if (p.Formation == AttackFormation.Orbit) p.Formation = AttackFormation.Ring; } Changed(); BuildFields(); }); shot.Name = "AttackProjectile";
        _fields.Children.Add(Field("Projectile", shot));
        Choice("Formation", "AttackFormation", new[] { "Stream", "Fan", "Ring", "Spiral arms", "Orbit around enemy", "Cross / spokes", "Staggered fans", "Ring with dodge lane" }, (int)p.Formation, v => { p.Formation = (AttackFormation)v; if (v == 3 && p.Rotation == 0) p.Rotation = 15; if (v == 4) p.Shot = -3; }, true);
        Pair(Number("Shots / arms", "AttackCount", p.Count, 1, p.Shot == -3 ? 64 : 16, v => p.Count = v), Number("Volley interval", "AttackInterval", p.Interval, 1, 600, v => p.Interval = v));
        if (p.Formation == AttackFormation.Orbit) Pair(Number("Orbit radius", "AttackOrbitRadius", p.OrbitRadius, 8, 160, v => p.OrbitRadius = v), Number("Degrees per frame", "AttackOrbitSpeed", p.OrbitSpeed, -20, 20, v => p.OrbitSpeed = v));
        if (p.Formation is AttackFormation.Fan or AttackFormation.AlternatingFan or AttackFormation.GapRing) _fields.Children.Add(Number(p.Formation == AttackFormation.GapRing ? "Dodge lane (degrees)" : "Fan width (degrees)", "AttackArc", p.Arc, 0, 360, v => p.Arc = v));
        Pair(Number("Rotate per volley", "AttackRotation", p.Rotation, -360, 360, v => p.Rotation = v), Number("Speed (16 = 1 px/frame)", "AttackSpeed", p.Speed, 1, 127, v => p.Speed = v));
        _fields.Children.Add(Number("Launch offset (pixels)", "AttackLaunchOffset", p.LaunchOffset, 0, 48, v => p.LaunchOffset = v));
        _fields.Children.Add(Number("Bullet lifetime (frames)", "AttackLife", p.Life, 1, 900, v => p.Life = v));
        if (p.Shot == -3)
        {
            Pair(Number("Hit radius (pixels)", "AttackRadius", p.Radius, 1, 12, v => p.Radius = v), Number("Damage (8 = one heart)", "AttackDamage", p.Damage, 0, 64, v => p.Damage = v));
            if (p.Formation != AttackFormation.Orbit) Choice("Flight behavior", "AttackFlight", new[] { "Straight / curved", "Homing", "Returning", "Zigzag", "Delayed seeking" }, (int)p.Flight, v => p.Flight = (AttackFlight)v, true);
            if (p.Flight is AttackFlight.Homing or AttackFlight.Returning or AttackFlight.DelayedHoming) _fields.Children.Add(Number("Steering degrees / frame", "AttackTurnRate", p.TurnRate, 1, 24, v => p.TurnRate = v));
            if (p.Flight == AttackFlight.DelayedHoming) _fields.Children.Add(Number("Seek delay (frames)", "AttackSeekDelay", p.SeekDelay, 0, 600, v => p.SeekDelay = v));
            Choice("Bullet color", "AttackColor", new[] { "Blue", "Pink", "Gold", "Green", "White" }, p.Color, v => p.Color = v);
            Pair(Number("Acceleration / frame", "AttackAcceleration", p.Acceleration, -8, 8, v => p.Acceleration = v), Number("Curve ° / frame", "AttackCurve", p.Curve, -12, 12, v => p.Curve = v));
            _fields.Children.Add(EventWindow.Note("Planned projectiles use their configured hit radius and pass through scenery. 512 per enemy / 2,048 across the map. Damage 0 makes a harmless rehearsal."));
        }
        else _fields.Children.Add(EventWindow.Note("Native shots keep their own damage, collision and motion after launch. The preview shows launch paths. Available sprite slots limit native volleys."));
    }
}
