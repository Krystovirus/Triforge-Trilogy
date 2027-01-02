using Avalonia.Controls;
using Triforge.Api;

namespace Triforge.Editor.Views;

internal static class EnemyAttackPlanDialog
{
    internal static async Task<EnemyAttackPlan> Edit(Window owner, EnemyAttackPlan plan, Action<EventWindow> test = null, string context = null, int previewType = (int)SpriteId.GreenSwordSoldier, int[] previewColors = null)
    {
        if (plan?.Problem() is { } why) { await Dialogs.Ask(owner, "Attack pattern", why, "Close"); return null; }
        EnemyAttackPlanEditor editor = null;
        var copy = (plan ?? EnemyAttackPlan.Preset(0)).Copy();
        var window = new EventWindow("Attack pattern", context ?? "Arrange phases and rehearse the pattern. Changes take effect when you save this editor.", win =>
        {
            editor = new(win, copy, new() { EventCombat.ThisEvent, 0 }, new(), definition: true, previewType: previewType, previewColors: previewColors);
            win.OkCheck = () => editor.Plan.Problem();
            return editor;
        }) { Width = 1280, Height = 880, MinWidth = 1000, MinHeight = 640 };
        if (test != null) test(window); else await window.ShowDialog(owner);
        return window.Ok ? editor.Plan.Copy() : null;
    }
}
