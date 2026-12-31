using Avalonia.Platform.Storage;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class SketchWindow
    {
        // Coordinates only. No project paths, graphics, events or map IDs.
        private sealed record DraftData(int Version,int Width,int Height,bool Dark,int Seed,
            Dictionary<int,Guide> Cells,int[] Protected,string[] Locked,bool? Classic=null);
        internal byte[] DraftBytes()
        {
            var a=Land.Base;
            int Index(PixelPoint p)=>p.Y*a.Width+p.X;
            return JsonSerializer.SerializeToUtf8Bytes(new DraftData(1,a.Width,a.Height,a.Dark,Current.Seed,
                Current.Paint.ToDictionary(k=>Index(k.Key),v=>v.Value),Current.Protected.Select(Index).ToArray(),
                Locks.Where(k=>k.Value.IsChecked==true).Select(k=>k.Key).ToArray(),Collection==null?null:a.Geography.ClassicDark));
        }
        internal void ReadDraft(byte[] data)
        {
            var d=JsonSerializer.Deserialize<DraftData>(data);
            var a=Land.Base;
            if(d==null || d.Version!=1 || d.Width!=a.Width || d.Height!=a.Height || d.Dark!=a.Dark)
                throw new InvalidDataException($"Choose a draft for this {a.Width} × {a.Height} world.");
            int area=a.Width*a.Height;
            if(d.Cells==null || d.Protected==null || d.Locked==null || d.Cells.Count>area || d.Protected.Length>area ||
               d.Locked.Length>Locks.Count || d.Locked.Any(key=>key==null || !Locks.ContainsKey(key)) ||
               d.Protected.Any(i=>(uint)i>=area) || d.Cells.Any(k=>(uint)k.Key>=area || k.Value is not
                   {Height:>=-1 and <=MaxHill,Wet:>=-1 and <=1,Cover:>=-1 and <=1} ||
                   k.Value.Biome!=0 && !_biomes.Contains(k.Value.Biome)))throw new InvalidDataException("Invalid brush or protection data.");
            PixelPoint At(int i)=>new(i%a.Width,i/a.Width);
            Current=new(d.Cells.ToDictionary(k=>At(k.Key),v=>v.Value),d.Protected.Select(At).ToHashSet(),d.Seed);
            foreach(var (name,box) in Locks)box.IsChecked=d.Locked.Contains(name);
            if(Collection!=null && d.Classic is bool classic)Collection.SelectedIndex=classic?0:1;
            Record("Loaded draft");
        }
        private async Task DraftFile(bool save)
        {
            var type=new FilePickerFileType("World brush draft"){Patterns=["*.json"]};
            try
            {
                if(save)
                {
                    var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title="Save world brush draft",
                        SuggestedFileName="world-draft.json",DefaultExtension="json",FileTypeChoices=[type]});
                    if(file==null)return;
                    var bytes=DraftBytes();
                    await using var stream=await file.OpenWriteAsync();
                    if(stream.CanSeek)stream.SetLength(0);
                    await stream.WriteAsync(bytes);
                    _kept=_at;
                    _status.Text="Saved brushes, protection and locks.";
                }
                else
                {
                    var files=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{Title="Load a draft",FileTypeFilter=[type],AllowMultiple=false});
                    if(files.Count!=1)return;
                    await using var stream=await files[0].OpenReadAsync();
                    using var buffer=new MemoryStream();
                    var block=new byte[65536];
                    int size;
                    while((size=await stream.ReadAsync(block))>0)
                    {
                        if(buffer.Length+size>48*1024*1024)throw new InvalidDataException("Draft exceeds 48 MiB.");
                        buffer.Write(block,0,size);
                    }
                    ReadDraft(buffer.ToArray());
                }
            }
            catch(Exception e){_status.Text=e.Message;}
        }
    }
}
