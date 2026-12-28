using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Triforge.ZeldaGame;

namespace Triforge.Host.Adventure;

/// <summary>Playable map prototype. No CPU, instruction dispatch or external application.</summary>
internal sealed class AdventureGame : Game
{
    readonly GraphicsDeviceManager graphics;
    readonly World world;
    readonly object positionLock = new();
    readonly string save;
    Texture2D terrain, player, pixel;
    SpriteBatch batch;
    RenderTarget2D panel;
    bool lastStart, lastNext, overview;
    volatile bool quitting;
    static readonly Color[] ground = {
        new(255,215,146),new(246,178,109),new(246,224,153),new(178,106,65),
        new(245,207,133),new(143,205,83),new(69,151,64),new(132,136,68),
        new(154,178,148),new(238,193,119),new(238,73,56),new(192,121,68),
        new(54,128,211),new(85,173,217),new(158,123,79),new(118,166,68)
    };
    public AdventureGame(byte[] image)
    {
        world = new World(image);
        save = Path.Combine(GameFolders.Saves, "world-v1.bin");
        if (File.Exists(save)) world.Restore(File.ReadAllBytes(save));
        graphics = new GraphicsDeviceManager(this);
#if !ANDROID
        graphics.PreferredBackBufferWidth = 1280;
        graphics.PreferredBackBufferHeight = 720;
        Window.AllowUserResizing = true;
        Window.Title = "Zelda II · Native map preview";
#endif
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0/60);
    }

    protected override void Initialize()
    {
        GameStartup.LoadSettings();
        Display.ScreensChosen?.Invoke();
        base.Initialize();
    }

    public void RequestExit() => quitting = true;

    public void SavePosition()
    {
        lock (positionLock)
        {
            Directory.CreateDirectory(GameFolders.Saves);
            File.WriteAllBytes(save+".tmp",world.Snapshot());
            File.Move(save+".tmp",save,true);
        }
    }

    protected override void OnExiting(object sender,ExitingEventArgs args)
    {
        SavePosition();
        base.OnExiting(sender,args);
    }

    protected override void LoadContent()
    {
        batch = new SpriteBatch(GraphicsDevice);
        terrain = new Texture2D(GraphicsDevice,16,16*16);
        pixel = new Texture2D(GraphicsDevice,1,1);
        pixel.SetData(new[] {Color.White});
        var colors = new Color[world.Tiles.Length];
        for (int i=0;i<colors.Length;i++)
        {
            int tile=i/256;
            var fill=ground[tile];
            colors[i]=world.Tiles[i] switch
            {
                0 => tile is 11 or 6 ? ground[5] : fill,
                1 => Color.Lerp(fill, Color.Black, 0.6f),
                2 => Color.Lerp(fill, Color.White, 0.55f),
                _ => tile is 6 or 11 ? fill : Color.Lerp(fill,Color.Black,0.22f)
            };
        }
        terrain.SetData(colors);
        player = new Texture2D(GraphicsDevice, 8, 64);
        var inks = new[] { Color.Transparent, new Color(120,72,16), new Color(254,182,132), new Color(91,203,62) };
        player.SetData(Array.ConvertAll(world.Player, index => inks[index]));
    }

    protected override void Update(GameTime time)
    {
        var pad=GamePad.GetState(PlayerIndex.One);
        var key=Keyboard.GetState();
        bool Down(Buttons b, Keys k) => pad.IsButtonDown(b) || key.IsKeyDown(k);
        if (quitting || Down(Buttons.Back,Keys.Escape))
        {
            SavePosition();
            if (TriforgeEngine.Ended != null) TriforgeEngine.Ended(); else Exit();
            return;
        }
        int dx=Down(Buttons.DPadRight,Keys.Right) || pad.ThumbSticks.Left.X>0.5f ? 1 :
               Down(Buttons.DPadLeft,Keys.Left) || pad.ThumbSticks.Left.X< -0.5f ? -1 : 0;
        int dy=Down(Buttons.DPadDown,Keys.Down) || pad.ThumbSticks.Left.Y< -0.5f ? 1 :
               Down(Buttons.DPadUp,Keys.Up) || pad.ThumbSticks.Left.Y>0.5f ? -1 : 0;
        bool start=Down(Buttons.Start,Keys.Space);
        if (start && !lastStart) overview=!overview;
        lastStart=start;
        bool next=Down(Buttons.RightShoulder,Keys.Tab);
        int region=next && !lastNext ? (world.Region+1)%4 : -1;
        lastNext=next;
        var vp=GraphicsDevice.Viewport;
        foreach (var touch in TouchPanel.GetState())
        {
            if (touch.State==TouchLocationState.Released) continue;
            float x=touch.Position.X/vp.Width, y=touch.Position.Y/vp.Height;
            if (y<0.12f)
            {
                if (touch.State==TouchLocationState.Pressed) overview=!overview;
            }
            else if (overview && y>0.86f) region=Math.Clamp((int)(4*x),0,3);
            else
            {
                if (Math.Abs(x-0.5f)>Math.Abs(y-0.5f)) dx=Math.Sign(x-0.5f);
                else dy=Math.Sign(y-0.5f);
            }
        }
        while (SecondScreen.TakeTouch(out var finger))
            if (finger.Pressed && SecondScreen.Size.X>0)
            {
                if (finger.At.Y>SecondScreen.Size.Y*0.86f)
                    region=Math.Clamp((int)(4*finger.At.X/SecondScreen.Size.X),0,3);
                else overview=!overview;
            }
        lock (positionLock)
        {
            if (region>=0 && region!=world.Region) world.Visit(region);
            if (!overview) world.Tick(dx,dy);
        }
        base.Update(time);
    }

    void Paint(int width,int height,bool map)
    {
        GraphicsDevice.Clear(new Color(13,23,34));
        int unit=Math.Max(1,map ? Math.Min(width/World.Width, (height*84/100)/world.Height)
                                : Math.Max(1,height/224)*16);
        int left=map ? (width-World.Width*unit)/2 :
            Math.Clamp(width/2-(world.PixelX+8)*unit/16,Math.Min(0,width-World.Width*unit),0);
        int top=map ? (height*84/100-world.Height*unit)/2 :
            Math.Clamp(height/2-(world.PixelY+8)*unit/16,Math.Min(0,height-world.Height*unit),0);
        batch.Begin(samplerState:SamplerState.PointClamp);
        for (int y=Math.Max(0,-top/unit);y<world.Height && y*unit+top<height;y++)
        for (int x=Math.Max(0,-left/unit);x<World.Width && x*unit+left<width;x++)
        {
            int index=world.Maps[world.Region][y*World.Width+x];
            var dest=new Rectangle(left+x*unit,top+y*unit,unit,unit);
            if (map) batch.Draw(pixel,dest,ground[index]);
            else batch.Draw(terrain,dest,new Rectangle(0,index*16,16,16),Color.White);
        }
        int cx=left+(world.PixelX+8)*unit/16, cy=top+(world.PixelY+8)*unit/16;
        if (!map)
        {
            batch.Draw(player, new Rectangle(cx-unit/4, cy-unit/2, unit/2, unit),
                new Rectangle(0,world.Frame*16,8,16), Color.White, 0, Vector2.Zero,
                world.Mirror ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        }
        else
        {
            int s=Math.Max(3,unit/3);
            batch.Draw(pixel,new Rectangle(cx-s-2,cy-s-2,s*2+4,s*2+4),Color.Black);
            batch.Draw(pixel,new Rectangle(cx-s,cy-s,2*s,2*s),Color.Gold);
            for(int i=0;i<4;i++)
            {
                batch.Draw(pixel,new Rectangle(i*width/4+3,height*86/100,width/4-6,height*14/100),
                    i==world.Region ? new Color(178,123,47) : new Color(42,65,84));
                for(int j=0;j<=i;j++)
                    batch.Draw(pixel,new Rectangle((2*i+1)*width/8+(2*j-i)*height/100-height/200,height*90/100,
                        Math.Max(1,height/100),height*6/100),Color.White);
            }
        }
        batch.End();
    }

    protected override void Draw(GameTime time)
    {
        var size=SecondScreen.Size;
        if (size.X>0 && size.Y>0 && SecondScreen.Show != null)
        {
            if (panel==null || panel.Width!=size.X || panel.Height!=size.Y)
            {
                panel?.Dispose();
                panel=new RenderTarget2D(GraphicsDevice,size.X,size.Y);
            }
            GraphicsDevice.SetRenderTarget(panel);
            try { Paint(size.X,size.Y,true); }
            finally { GraphicsDevice.SetRenderTarget(null); }
            SecondScreen.Show(GraphicsDevice,batch,panel);
        }
        var vp=GraphicsDevice.Viewport;
        Paint(vp.Width,vp.Height,overview);
        base.Draw(time);
    }

    protected override void UnloadContent()
    {
        panel?.Dispose();
        pixel?.Dispose();
        terrain?.Dispose();
        player?.Dispose();
        batch?.Dispose();
        base.UnloadContent();
    }
}
