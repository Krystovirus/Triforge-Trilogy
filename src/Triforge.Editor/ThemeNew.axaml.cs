using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Triforge.Editor;

/// <summary>What the launcher's new styles change over Theme.axaml (Views/EditorLook.cs puts it there, and takes it away for Classic).</summary>
public partial class ThemeNew : Styles
{
    public ThemeNew() => AvaloniaXamlLoader.Load(this);
}
