using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The same source-aware brush serves neighbor strips and World Overview.
    private int[,] BrushForMap(int key) => BrushForMap(key,_brush,LookArea & 127,_open?.Kind == MapKind.Field ? _project.Map(_open.Id)?.Tileset ?? 0 : 0);

    private int[,] BrushForMap(int key,int[,] source,int sourceLook,int sourceSet)
    {
        if (!AllowedBrush(source)) throw new InvalidOperationException("Choose a native brush or switch to Expanded.");
        var field = IsFieldKey(key) ? _project.Map(key - FieldBase) : null;
        int look = field?.Look ?? key;
        var ids = source.Cast<int>().Distinct().ToDictionary(t => t, t => t);
        GameEngine.RunFirst(() =>
        {
            foreach (int t in ids.Keys.ToArray())
            {
                if (t < 0) continue;
                if (IsOwnClipboardTile(t))
                {
                    if (field == null || sourceSet == 0 || sourceSet != field.Tileset)
                        throw new InvalidOperationException("This brush uses a different project tileset. Paste its recipe on the target map first.");
                    continue;
                }
                int from = t >= BookMap.KeptBase ? BookMap.KeptLook(t) : sourceLook & 127;
                int tile = BookMap.GameTile(t);
                if (from != (look & 127) && (field != null || key < 128)) ids[t] = BookMap.Keep(from, tile);
                else if (PixelDigest(SurfaceRecipe.LocalTile(from, tile)) == PixelDigest(SurfaceRecipe.LocalTile(look & 127, tile))) ids[t] = tile;
                else throw new InvalidOperationException("That native map cannot retain this brush's source appearance. Use a project map or a local brush.");
            }
            return true;
        }).GetAwaiter().GetResult();
        var result = (int[,])source.Clone();
        for (int y = 0; y < result.GetLength(0); y++) for (int x = 0; x < result.GetLength(1); x++) result[y, x] = ids[result[y, x]];
        return result;
    }
}
