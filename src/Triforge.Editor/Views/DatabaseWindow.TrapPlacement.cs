using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal Func<SpriteEntry, string> TrapPlacementProblem { get; set; }
    internal MainWindow.PlaceBrush TrapPlacement { get; private set; }

    private Control PlaceTrapButton(SpriteEntry entry)
    {
        var button = new Button { Name = "PlaceTrapOnMap", Content = "Place on map", IsVisible = entry.Kind == ActorKind.Hazard, Classes = { "gold" } };
        if (!button.IsVisible) return button;
        string problem = TrapPlacementProblem == null ? "Open an editable map first." : TrapPlacementProblem(entry);
        button.IsEnabled = problem == null;
        ToolTip.SetTip(button, problem ?? "Apply the Database edits, then choose where this trap goes.");
        button.Click += (_, _) =>
        {
            TrapPlacement = MainWindow.TrapBrush(entry);
            Accept();
        };
        return button;
    }
}
