using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void StoryFollowerArtTest(MainWindow w,string folder,Action<string> log)
    {
        var task=GameEngine.Run(()=>{
            var result=new List<(SpriteId Id,SpriteFrame Frame)>();
            foreach(var id in new[]{SpriteId.Zelda,SpriteId.BlindMaiden,SpriteId.Smithy})
            {
                var before=g_ram.ToArray();var video=ZeldaRtl.Env.vram.ToArray();
                var pics=SpritePictures.Of(id);var frame=pics.Frame(0,1,0);
                if(frame==null||frame.Image.GetPixels().Count(p=>p!=0)<30)throw new Exception(id+" did not render");
                if(id==SpriteId.Smithy&&pics.Room==null)throw new Exception("Smithy default did not use forge room");
                if(!before.SequenceEqual(g_ram)||!video.SequenceEqual(ZeldaRtl.Env.vram))throw new Exception(id+" changed engine state");
                if(id!=SpriteId.Smithy)
                {
                    var pixels=frame.Image.GetPixels();
                    if(frame.Height<20||!pixels.Skip(frame.Width*14).Any(p=>p!=0))throw new Exception(id+" body missing");
                }
                result.Add((id,frame));
            }
            return result;
        });Pump(task);
        foreach(var (id,frame) in task.Result)
        {
            var pic=FramePicture.FromFrame(frame,frame.Graphics,frame.Direction);
            var bmpTask=w.SpritePreview((int)id);Pump(bmpTask);
            if(bmpTask.Result==null)throw new Exception(id+" editor preview absent");
            SavePng(bmpTask.Result,Path.Combine(folder,id+"-preview.png"));
            log($"PASS {id}: native picture {frame.Width}x{frame.Height}, source {pic.BlockSheets[1]}, RAM and VRAM restored");
        }
    }
}
