using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Triforge.Editor.Controls;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal string TestSpriteSheetPath;
    internal Action<SpriteSheetImportDialog> TestSpriteSheetWindow;

    private Control SpriteSheetImportButton()
    {
        var button = new Button { Name = "ImportEnemySpriteSheet", Content = "Import sprite sheet…" };
        button.Click += async (_, _) => { var error = await ImportSpriteSheet(); if (error != null) await Dialogs.Ask(this, "Import sprite sheet", error, "OK"); };
        return button;
    }

    internal async Task<string> ImportSpriteSheet()
    {
        if (_anOwner == null) return "Select an enemy or effect first.";
        string path = TestSpriteSheetPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Choose a complete sprite sheet", AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("PNG sprite sheet") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return "The selected file is not available on this computer.";
        SpriteSheetImportDialog dialog;
        try
        {
            var (pixels, width, height) = Png.Read(path);
            dialog = new SpriteSheetImportDialog(OwnerName, path, pixels, width, height, Look, _anGame);
        }
        catch (Exception error) { return "Could not open the sprite sheet: " + error.Message; }
        var owner = _anOwner;
        if (TestSpriteSheetWindow != null) TestSpriteSheetWindow(dialog);
        else await dialog.Window.ShowDialog(this);
        if (!dialog.Window.Ok) return null;
        if (_anOwner != owner) return "The selected enemy changed. Import the sheet again for the intended enemy.";
        Checkpoint(); AnRemember(); Look = dialog.Draft.Look.Clone();
        _anPicture = Look.Pictures.Count - 1; _anAnim = Look.Animations.Count - 1; _anStep = 0;
        AnMark(); AnBuild(); Checkpoint();
        if (_anOwner is Engine.SpriteEntry sprite) PictureChanged(sprite.Id);
        return null;
    }
}
