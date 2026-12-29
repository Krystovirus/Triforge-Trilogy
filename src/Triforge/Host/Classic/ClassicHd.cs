using System;
using Triforge.Classic;
using Triforge.Presentation.Hd;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

internal static class ClassicHd
{
	private const int kNothing = 15;

	private const int kGround = 1;

	private const int kCounters = 2;

	private const int kBeing = 4;

	private const int kFire = 8;

	public static void Give(ClassicScene scene, ClassicPicture picture, uint frame)
	{
		Ppu ppu = ZeldaRtl.Env.ppu;
		int side = picture.Side;
		int width = picture.Width;
		int height = picture.Height;
		ppu.enhCapture &= side <= ppu.roomSide && height <= ppu.roomLines;
		Ppu ppu2 = ppu;
		Ppu ppu3 = ppu;
		Ppu ppu4 = ppu;
		Ppu ppu5 = ppu;
		int extraLeftRight = side;
		int extraLeftCur = side;
		int extraRightCur = side;
		float enhFade = 1f;
		ppu.extraLeftRight = extraLeftRight;
		ppu2.extraLeftCur = extraLeftCur;
		ppu3.extraRightCur = extraRightCur;
		ppu4.enhFade = enhFade;
		ppu5.enhWhite = 0f;
		HdScene.OwnLights.Clear();
		HdScene.Shadows.Clear();
		HdScene.Mirrors.Clear();
		HdScene.WaterColors.Clear();
		HdScene.Windows.Clear();
		HdScene.Glass.Clear();
		extraRightCur = height;
		extraLeftCur = (int)frame;
		extraLeftRight = scene.Place;
		HdScene.Width = width;
		HdScene.Height = extraRightCur;
		HdScene.Frame = extraLeftCur;
		HdScene.Place = extraLeftRight;
		HdScene.DarkWorld = false;
		HdScene.LostWoods = false;
		HdScene.Raining = false;
		HdScene.Chests = false;
		HdScene.StormNight = false;
		HdScene.WaterOnBg1 = false;
		HdScene.Outdoors = scene.Shown && scene.Outdoors && scene.FromAbove;
		HdScene.Indoors = scene.Shown && !scene.Outdoors;
		HdScene.DarkRoom = HdScene.Indoors && scene.Ambient < 1f && Config.Instance.EnhAmbience;
		HdScene.Ambience = false;
		HdScene.OwnFires = true;
		enhFade = picture.WorldX - side;
		float worldTop = picture.WorldY;
		HdScene.WorldLeft = enhFade;
		HdScene.WorldTop = worldTop;
		HdScene.DrawnFrom = 0;
		HdScene.DrawnTo = width;
		HdScene.HasWater = false;
		FiresBeyond.None();
		if (!ppu.enhCapture)
		{
			return;
		}
		bool flag = Layers(ppu, picture);
		ppu.oamHasFire = flag && scene.Shown;
		Rows(picture, height);
		Water(scene, picture);
		enhFade = scene.Ambient;
		float flicker = 1f + 0.04f * MathF.Sin((float)frame * 0.21f) + 0.03f * MathF.Sin((float)frame * 0.123f + 1.7f);
		HdScene.Ambient = enhFade;
		HdScene.LightR1 = 0f;
		HdScene.LightR2 = 0f;
		HdScene.LightStrength = 0f;
		HdScene.Flicker = flicker;
		foreach (var (num, num2, num3, item) in scene.Lights)
		{
			HdScene.OwnLights.Add((num + side, num2, num3, item));
		}
		foreach (var (num4, num5) in scene.Feet)
		{
			if (Config.Instance.EnhShadows && scene.FromAbove && HdScene.Shadows.Count < 16)
			{
				HdScene.Shadows.Add((num4 + side, num5 - 1, 14));
			}
			if (Config.Instance.EnhReflections && HdScene.HasWater && HdScene.Mirrors.Count < 18 && num5 > 16 && num5 < 240)
			{
				HdScene.Mirrors.Add((Math.Max(0, num4 + side - 9), Math.Min(width, num4 + side + 9), num5, 17, 0));
			}
		}
	}

	private static bool Layers(Ppu ppu, ClassicPicture picture)
	{
		int num = ppu.roomWidth * ppu.roomLines;
		int width = picture.Width;
		if (ppu.enhInfo == null || ppu.enhInfo.Length < num)
		{
			ppu.enhInfo = new uint[num];
		}
		if (ppu.enhObj == null || ppu.enhObj.Length < num)
		{
			ppu.enhObj = new uint[num];
		}
		bool flag = false;
		for (int i = 0; i < picture.Height; i++)
		{
			int num2 = i * ppu.roomWidth + ppu.roomSide - picture.Side;
			int num3 = i * width;
			for (int j = 0; j < width; j++)
			{
				ClassicLayer classicLayer = picture.Layers[num3 + j];
				uint[] enhInfo = ppu.enhInfo;
				int num4 = num2 + j;
				enhInfo[num4] = classicLayer switch
				{
					ClassicLayer.Ground => 1u, 
					ClassicLayer.Being => 4u, 
					ClassicLayer.Fire => 8u, 
					ClassicLayer.Sign => 2u, 
					_ => 15u, 
				};
				ppu.enhObj[num2 + j] = picture.Beings[num3 + j];
				flag = flag || classicLayer == ClassicLayer.Fire;
			}
		}
		return flag;
	}

	private static void Rows(ClassicPicture picture, int h)
	{
		if (HdScene.Rows.Length != h * 2)
		{
			HdScene.Rows = new float[h * 2];
		}
		for (int i = 0; i < h; i++)
		{
			ref float reference = ref HdScene.Rows[i * 2];
			ref float reference2 = ref HdScene.Rows[i * 2 + 1];
			float num = picture.WorldX - picture.Side;
			float num2 = picture.WorldY + i;
			reference = num;
			reference2 = num2;
		}
	}

	private static void Water(ClassicScene scene, ClassicPicture picture)
	{
		HdScene.TileLeft = (int)MathF.Floor(HdScene.WorldLeft / 8f);
		HdScene.TileTop = (int)MathF.Floor(HdScene.WorldTop / 8f);
		HdScene.TileColumns = Math.Min(picture.Width / 8 + 2, 128);
		HdScene.TileRows = Math.Min(picture.Height / 8 + 2, 64);
		if (HdScene.Tiles.Length < HdScene.TileColumns * HdScene.TileRows)
		{
			HdScene.Tiles = new uint[8192];
		}
		int num = 0;
		for (int i = 0; i < HdScene.TileRows; i++)
		{
			for (int j = 0; j < HdScene.TileColumns; j++)
			{
				int num2 = ((scene.Shown && scene.Water != null) ? scene.Water((HdScene.TileLeft + j) * 8 + 4, (HdScene.TileTop + i) * 8 + 4) : 0);
				HdScene.Tiles[i * HdScene.TileColumns + j] = (uint)num2;
				if (num2 != 0)
				{
					num++;
				}
			}
		}
		HdScene.HasWater = num > 0 && Config.Instance.EnhWater;
		HdScene.WaterPixels = num * 64;
		foreach (uint waterColour in scene.WaterColours)
		{
			if (HdScene.WaterColors.Count < 32)
			{
				HdScene.WaterColors.Add(((byte)waterColour, (byte)(waterColour >> 8), (byte)(waterColour >> 16)));
			}
		}
		if (HdScene.HasWater)
		{
			HdScene.ShoresBeyondOf(scene.Water);
		}
	}
}
