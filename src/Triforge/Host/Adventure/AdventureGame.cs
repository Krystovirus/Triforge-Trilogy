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
    Texture2D terrain, player, pixel, clouds, glow, shadow;
    readonly Exploration journal=new();
    uint[] cover;
    int cachedRegion=-1, zoom=2;
    bool coverDirty, lastZoom, lastLight;
    long ticks;
    SpriteBatch batch;
    RenderTarget2D panel;
    bool lastStart, lastNext, overview;
    volatile bool quitting;
    public AdventureGame(byte[] image)
    {
        world = new World(image);
        save = Path.Combine(GameFolders.Saves, "world-v1.bin");
        if (File.Exists(save)) world.Restore(File.ReadAllBytes(save));
        if (File.Exists(save+".seen")) journal.Restore(File.ReadAllBytes(save+".seen"));
        journal.Reveal(world);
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
            File.WriteAllBytes(save+".seen.tmp",journal.Snapshot());
            File.Move(save+".seen.tmp",save+".seen",true);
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
        pixel=new Texture2D(GraphicsDevice,1,1);
        pixel.SetData(new[]{Color.White});
        player=new Texture2D(GraphicsDevice,Traveler.Width,Traveler.Height*6);
        player.SetData(Traveler.Frames());
        glow=new Texture2D(GraphicsDevice,128,128);
        shadow=new Texture2D(GraphicsDevice,128,128);
        var falloff=new Color[128*128];
        for(int i=0;i<falloff.Length;i++)
        {
            float x=(i%128-63.5f)/63.5f,y=(i/128-63.5f)/63.5f;
            float t=Math.Max(0,1-x*x-y*y);
            falloff[i]=Color.White*(t*t);
        }
        glow.SetData(falloff);
        shadow.SetData(Array.ConvertAll(falloff,c=>Color.White*(1-c.A/255f)));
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
        bool closer=Down(Buttons.LeftShoulder,Keys.Z);
        if(closer && !lastZoom) CycleZoom();
        lastZoom=closer;
        bool light=Down(Buttons.Y,Keys.T);
        if(light && !lastLight) ticks=(ticks+14400)%43200;
        lastLight=light;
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
            else if (overview)
            {
                if (y>0.86f) region=Math.Clamp((int)(4*x),0,3);
                else if (touch.State==TouchLocationState.Pressed) CycleZoom();
            }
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
                else CycleZoom();
            }
        lock (positionLock)
        {
            if (region>=0 && region!=world.Region) world.Visit(region);
            if (!overview) { world.Tick(dx,dy); ticks++; }
            journal.Reveal(world);
        }
        base.Update(time);
    }

    void CycleZoom() => zoom=zoom==4 ? 1 : zoom*2;

    void PrepareMap()
    {
        if (cachedRegion!=world.Region)
        {
            var art=new Landscape(world.Maps[world.Region]);
            terrain?.Dispose();
            terrain=new Texture2D(GraphicsDevice,Landscape.Width,art.Height);
            terrain.SetData(art.Pixels);
            clouds?.Dispose();
            clouds=new Texture2D(GraphicsDevice,Exploration.Width,world.Height*Exploration.Scale);
            cover=new uint[clouds.Width*clouds.Height];
            cachedRegion=world.Region;
            coverDirty=true;
        }
        if (coverDirty || journal.Changed)
        {
            journal.Cover(world,cover);
            clouds.SetData(cover);
            coverDirty=false;
        }
    }

    void Paint(int width,int height,bool map)
    {
        GraphicsDevice.Clear(new Color(24,36,53));
        int area=map ? height*86/100 : height;
        int unit=map ? Math.Max(1,Math.Min(width/World.Width,area/world.Height))*zoom :
            Landscape.Unit*Math.Max(1,(height+135)/270);
        int mw=World.Width*unit,mh=world.Height*unit;
        int cx=(world.PixelX+8)*unit/16, cy=(world.PixelY+8)*unit/16;
        int left=mw<=width ? (width-mw)/2 : Math.Clamp(width/2-cx,width-mw,0);
        int top=mh<=area ? (area-mh)/2 : Math.Clamp(area/2-cy,area-mh,0);
        var rect=new Rectangle(left,top,mw,mh);
        cx+=left; cy+=top;
        batch.Begin(samplerState:map ? SamplerState.LinearClamp : SamplerState.PointClamp);
        batch.Draw(terrain,rect,Color.White);
        if (map)
        {
            batch.Draw(clouds,rect,Color.White);
            int size=Math.Max(12,height/24);
            batch.Draw(player,new Rectangle(cx-size/2,cy-size*2/3,size,size*5/4),
                new Rectangle(0,4*Traveler.Height,Traveler.Width,Traveler.Height),Color.White);
            batch.Draw(pixel,new Rectangle(0,area,width,height-area),new Color(20,29,44));
            for(int i=0;i<4;i++)
            {
                int w=width/4,x=i*w;
                batch.Draw(pixel,new Rectangle(x+2,area+2,Math.Max(1,w-4),Math.Max(1,height-area-4)),
                    i==world.Region ? new Color(166,99,44) : new Color(43,60,78));
                if(i==world.Region) batch.Draw(pixel,new Rectangle(x+2,area+2,w-4,3),new Color(255,209,111));
                int bar=Math.Max(1,height/120);
                for(int j=0;j<=i;j++)
                    batch.Draw(pixel,new Rectangle(x+w/2+(2*j-i)*bar-bar/2,area+height/25,bar,height*6/100),Color.White);
            }
        }
        else
        {
            int scale=unit/Landscape.Unit;
            var (night,rain)=AtlasSky.Weather(ticks);
            // Highlights stay anchored to water rather than drifting across the shoreline.
            for(int y=Math.Max(0,-top/unit);y<world.Height && y*unit+top<height;y++)
            for(int x=Math.Max(0,-left/unit);x<World.Width && x*unit+left<width;x++)
            {
                if(world.Maps[world.Region][y*World.Width+x] is not (12 or 13)) continue;
                int n=AtlasSky.Seed(x,y);
                float shimmer=MathF.Sin((ticks%3600)*MathF.Tau/100+n%173);
                if(shimmer>0)
                    batch.Draw(pixel,new Rectangle(left+x*unit+(6+n%11)*scale,top+y*unit+(6+(n>>8)%13)*scale,
                        (2+(int)(3*shimmer))*scale,scale),Color.White*(shimmer*0.68f));
            }
            batch.Draw(glow,new Rectangle(cx-12*scale,cy+4*scale,24*scale,10*scale),Color.Black*0.75f);
            int pose=world.Dx!=0 ? 0 : world.Dy<0 ? 1 : 2;
            int frame=pose*2+(world.Remaining is >0 and <=8 ? 1 : 0);
            batch.Draw(player,new Rectangle(cx-9*scale,cy-14*scale,Traveler.Width*scale,Traveler.Height*scale),
                new Rectangle(0,frame*Traveler.Height,Traveler.Width,Traveler.Height),Color.White,0,Vector2.Zero,
                world.Mirror ? SpriteEffects.FlipHorizontally : SpriteEffects.None,0);
            if(night>0)
            {
                // Darken the scene everywhere except for a feathered pool of light.
                int radius=unit*3;
                var shade=new Color(10,20,47)*(0.79f*night);
                batch.Draw(shadow,new Rectangle(cx-radius,cy-radius,radius*2,radius*2),shade);
                void Band(int x,int y,int w,int h)
                {
                    if(w>0 && h>0) batch.Draw(pixel,new Rectangle(x,y,w,h),shade);
                }
                Band(0,0,width,cy-radius);
                Band(0,cy+radius,width,height-cy-radius);
                Band(0,cy-radius,cx-radius,2*radius);
                Band(cx+radius,cy-radius,width-cx-radius,2*radius);
                batch.Draw(glow,new Rectangle(cx-unit,cy-unit,2*unit,2*unit),new Color(255,189,76)*(night*0.19f));
            }
            if(rain>0)
            {
                int count=(int)(135*rain);
                for(int i=0;i<count;i++)
                {
                    int n=AtlasSky.Seed(i,7);
                    int x=(int)((n+ticks*scale*2)%width);
                    int y=(int)(((n>>8)+ticks*scale*5)%height);
                    batch.Draw(pixel,new Rectangle(width-x,y,Math.Max(1,scale/2),scale*5),null,
                        new Color(185,224,255)*(0.38f*rain),0.38f,Vector2.Zero,SpriteEffects.None,0);
                }
            }
        }
        batch.End();
    }

    protected override void Draw(GameTime time)
    {
        PrepareMap();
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
        shadow?.Dispose();
        glow?.Dispose();
        clouds?.Dispose();
        cachedRegion=-1;
        pixel?.Dispose();
        terrain?.Dispose();
        player?.Dispose();
        batch?.Dispose();
        base.UnloadContent();
    }
}
