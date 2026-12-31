namespace Triforge.Api;

internal static partial class EventCombat
{
    private static CommandKind[] PlanCommands() => new[]
    {
        new CommandKind("enemyplan", "Design enemy attack plan", Group, "Arrange projectile, melee and recovery phases. Replay and scrub their timing and hit areas. Planned bullets support dense patterns without native sprite slots. A plan can control the enemy or run beside its normal AI.", new[] { Target(), new CommandParam("Wait for finite plan to finish", ParamKind.YesNo) }),
        new CommandKind("enemyplanstop", "Stop enemy attack plan", Group, "Stops this enemy's attack plan, clears its planned bullets and native shots, and restores the movement and appearance it had before the plan.", new[] { Target() }),
    };
}
