using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Classic;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.Host.Panel;
using Triforge.Presentation;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Classic;

internal sealed class ClassicSidePanel
{
	private const int kEvery = 66;

	private const float kWide = 620f;

	private const float kPad = 12f;

	private const float kStatus = 64f;

	private const float kTabs = 42f;

	private readonly IClassicGame _game;

	private readonly List<(Rectangle Box, Action Do)> _touch = new List<(Rectangle, Action)>();

	private RenderTarget2D _picture;

	private Texture2D _map;

	private int _mapVersion = -1;

	private const int kFogW = 128;

	private const int kFogH = 64;

	private readonly byte[] _fogSeen = new byte[kFogW * kFogH / 8];

	private Texture2D _fogTex;

	private uint[] _fogPixels;

	private int _fogFile = -1;

	private int _fogMinX = kFogW, _fogMinY = kFogH, _fogMaxX = -1, _fogMaxY = -1;

	private bool _fogFull = true;

	private bool _fogUnsaved;

	private long _fogSavedAt;

	private int _mapZoom = 1;

	private float _panX, _panY;

	private Rectangle _mapRect;

	private Vector2 _panLast;

	private bool _panning;

	private long _drawn;

	private bool _touched;

	private bool _fresh;

	private Rectangle _under;

	private readonly PanelMenus _menus;

	private readonly List<TouchPad.FingerState> _fingers = new List<TouchPad.FingerState>();

	private TouchPad.FingerState _held;

	private Rectangle _menuPlace;

	private long _updated;

	private static readonly Color kHeart = new Color(228, 60, 48);

	private static readonly Color kNoHeart = new Color(92, 60, 56);

	private static readonly Color kMagic = new Color(56, 176, 80);

	private static readonly Color kNoMagic = new Color(44, 72, 52);

	private static readonly string[] kHeartShape = new string[6] { ".XX.XX.", "XXXXXXX", "XXXXXXX", ".XXXXX.", "..XXX..", "...X..." };

	private static Point Second
	{
		get
		{
			if (SettingsStore.General.Display.SecondScreen != SecondScreenMode.Never && SecondScreen.Show != null)
			{
				return SecondScreen.Size;
			}
			return Point.Zero;
		}
	}

	private static PanelPage Shown
	{
		get
		{
			return SettingsStore.General.Display.PanelPage;
		}
		set
		{
			if (Shown != value)
			{
				SettingsStore.General.Display.PanelPage = value;
				SettingsStore.Save();
			}
		}
	}

	public ClassicSidePanel(IClassicGame game)
	{
		_game = game;
		_menus = new PanelMenus(() => new PanelMenus.Entry[2]
		{
			PanelMenus.Start(() => new ClassicStartPage(game)),
			PanelMenus.Achievements
		});
	}

	private static Rectangle Page(Point size)
	{
		float num = (float)size.X / 620f;
		float num2 = 12f * num;
		float num3 = 2f * num2 + 42f * num + ((Shown == PanelPage.Menu) ? 0f : (64f * num + num2));
		if (!((float)size.Y < 266f * num))
		{
			return new Rectangle((int)num2, (int)num3, (int)((float)size.X - 2f * num2), (int)((float)size.Y - num2 - num3));
		}
		return Rectangle.Empty;
	}

	public void Update(Viewport window, int gameWidth, int gameHeight)
	{
		SecondScreen.TakeNotes();
		Point second = Second;
		_under = ((second == Point.Zero && Upright.Is(window.Width, window.Height)) ? Upright.Parts(window.Width, window.Height, gameWidth, gameHeight).Panel : Rectangle.Empty);
		_menuPlace = ((_game.Playing && Shown == PanelPage.Menu && _picture != null) ? Page((second != Point.Zero) ? second : _under.Size) : Rectangle.Empty);
		if (_menuPlace.IsEmpty)
		{
			_menus.Leave();
		}
		bool flag = !UiScreens.IsOpen;
		TouchPad.FingerState finger;
		while (SecondScreen.TakeTouch(out finger))
		{
			if (flag && second != Point.Zero)
			{
				Finger(finger);
			}
		}
		if (flag)
		{
			TouchPad.FingerState finger2 = TouchPad.Finger;
			if ((finger2.Down || finger2.Released) && _under.Contains(finger2.Start))
			{
				Finger(finger2 with
				{
					At = finger2.At - _under.Location.ToVector2(),
					Start = finger2.Start - _under.Location.ToVector2()
				});
			}
		}
		if (!flag)
		{
			_fingers.Clear();
			_held = default(TouchPad.FingerState);
		}
	}

	private void Finger(TouchPad.FingerState finger)
	{
		if (_menuPlace.Contains(finger.Start))
		{
			Vector2 vector = _menuPlace.Location.ToVector2();
			_fingers.Add(finger with
			{
				At = finger.At - vector,
				Start = finger.Start - vector
			});
			return;
		}
		if (finger.Pressed)
		{
			if (Touch(finger.At.ToPoint()))
			{
				_panning = false;
				return;
			}
			if (Shown == PanelPage.Map && _mapZoom > 1 && _mapRect.Contains(finger.Start.ToPoint()))
			{
				_panning = true;
				_panLast = finger.At;
			}
		}
		else if (_panning && finger.Down)
		{
			Vector2 d = finger.At - _panLast;
			_panLast = finger.At;
			_panX += d.X;
			_panY += d.Y;
			_touched = true;
		}
		else if (finger.Released)
		{
			_panning = false;
		}
	}

	public void AfterFrames()
	{
		long tickCount = Environment.TickCount64;
		double seconds = Math.Min(0.1, (double)(tickCount - _updated) / 1000.0);
		_updated = tickCount;
		if (!_menuPlace.IsEmpty)
		{
			float density = ((Second != Point.Zero) ? SecondScreen.Density : TouchPad.Density);
			for (int i = 0; i < _fingers.Count - 1; i++)
			{
				_menus.Update(0.0, _fingers[i], density);
			}
			PanelMenus menus = _menus;
			TouchPad.FingerState finger;
			if (_fingers.Count == 0)
			{
				finger = _held;
			}
			else
			{
				List<TouchPad.FingerState> fingers = _fingers;
				finger = fingers[fingers.Count - 1];
			}
			menus.Update(seconds, finger, density);
			_menus.TakeChosen();
			_touched |= _fingers.Count != 0 || UiScreens.BesideRuns;
			if (_fingers.Count != 0)
			{
				List<TouchPad.FingerState> fingers2 = _fingers;
				_held = fingers2[fingers2.Count - 1]with
				{
					Pressed = false,
					Released = false
				};
			}
			_fingers.Clear();
		}
	}

	private bool Touch(Point at)
	{
		foreach (var (rectangle, action) in _touch)
		{
			if (rectangle.Contains(at))
			{
				action();
				_touched = true;
				return true;
			}
		}
		return false;
	}

	private string FogPath(int file) =>
		System.IO.Path.Combine(ZeldaGame.GameFolders.Saves, $"fog-slot{file}.bin");

	private void LoadFog(int file)
	{
		if (_fogUnsaved && _fogFile > 0)
			SaveFog();
		_fogFile = file;
		Array.Clear(_fogSeen);
		_fogFull = true;
		_fogUnsaved = false;
		if (file <= 0)
			return;
		try
		{
			string p = FogPath(file);
			if (System.IO.File.Exists(p))
			{
				byte[] b = System.IO.File.ReadAllBytes(p);
				if (b.Length == _fogSeen.Length)
					Buffer.BlockCopy(b, 0, _fogSeen, 0, _fogSeen.Length);
			}
		}
		catch { }
	}

	internal void SaveFog()
	{
		if (!_fogUnsaved || _fogFile <= 0)
			return;
		try
		{
			System.IO.Directory.CreateDirectory(ZeldaGame.GameFolders.Saves);
			string p = FogPath(_fogFile);
			System.IO.File.WriteAllBytes(p + ".new", _fogSeen);
			System.IO.File.Move(p + ".new", p, true);
			_fogUnsaved = false;
			_fogSavedAt = Environment.TickCount64;
		}
		catch { }
	}

	private void UpdateFog(GraphicsDevice gd, ClassicPanel panel)
	{
		if (!SettingsStore.General.Effects.FogOfWar || panel == null || panel.Level != 0 || panel.MapX < 0f)
			return;
		int file = _game.File;
		if (file != _fogFile)
			LoadFog(file);
		int cx = Math.Clamp((int)(panel.MapX * kFogW), 0, kFogW - 1);
		int cy = Math.Clamp((int)(panel.MapY * kFogH), 0, kFogH - 1);
		const int rad = 7;
		for (int dy = -rad; dy <= rad; dy++)
		{
			int y = cy + dy;
			if (y < 0 || y >= kFogH) continue;
			for (int dx = -rad; dx <= rad; dx++)
			{
				if (dx * dx + dy * dy > rad * rad + 2) continue;
				int x = cx + dx;
				if (x < 0 || x >= kFogW) continue;
				int idx = y * kFogW + x;
				byte bit = (byte)(1 << (idx & 7));
				if ((_fogSeen[idx >> 3] & bit) == 0)
				{
					_fogSeen[idx >> 3] |= bit;
					_fogMinX = Math.Min(_fogMinX, x);
					_fogMinY = Math.Min(_fogMinY, y);
					_fogMaxX = Math.Max(_fogMaxX, x);
					_fogMaxY = Math.Max(_fogMaxY, y);
					_fogUnsaved = true;
				}
			}
		}
		if (_fogTex == null || _fogTex.IsDisposed)
		{
			_fogTex = new Texture2D(gd, kFogW, kFogH, false, SurfaceFormat.Color);
			_fogPixels ??= new uint[kFogW * kFogH];
			_fogFull = true;
		}
		if (!_fogFull && _fogMaxX < _fogMinX)
		{
			if (_fogUnsaved && Environment.TickCount64 - _fogSavedAt > 15000)
				SaveFog();
			return;
		}
		int x0 = _fogFull ? 0 : Math.Max(0, _fogMinX - 2);
		int y0 = _fogFull ? 0 : Math.Max(0, _fogMinY - 2);
		int x1 = _fogFull ? kFogW - 1 : Math.Min(kFogW - 1, _fogMaxX + 2);
		int y1 = _fogFull ? kFogH - 1 : Math.Min(kFogH - 1, _fogMaxY + 2);
		int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
		int w = 0;
		for (int y = y0; y <= y1; y++)
		{
			for (int x = x0; x <= x1; x++)
			{
				// Soft 3x3 neighborhood average for feathered cloud borders
				int covered = 0, total = 0;
				for (int ny = -1; ny <= 1; ny++)
				{
					int sy = Math.Clamp(y + ny, 0, kFogH - 1);
					for (int nx = -1; nx <= 1; nx++)
					{
						int sx = Math.Clamp(x + nx, 0, kFogW - 1);
						int k = sy * kFogW + sx;
						if ((_fogSeen[k >> 3] & (1 << (k & 7))) == 0)
							covered++;
						total++;
					}
				}
				uint cloud = AtlasSky.Cloud(x * 3, y * 3);
				int alpha = covered * 255 / total;
				if (alpha > 0 && alpha < 255)
					alpha = Math.Clamp(alpha + (int)(cloud & 255) - 210, 0, 255);
				alpha = alpha * 230 / 255;
				uint t = (uint)alpha;
				_fogPixels[w++] = (t << 24)
					| (((cloud & 0xffu) * t) / 255u)
					| ((((cloud >> 8) & 0xffu) * t / 255u) << 8)
					| ((((cloud >> 16) & 0xffu) * t / 255u) << 16);
			}
		}
		_fogTex.SetData(0, new Rectangle(x0, y0, bw, bh), _fogPixels, 0, bw * bh);
		_fogFull = false;
		_fogMinX = kFogW; _fogMinY = kFogH; _fogMaxX = -1; _fogMaxY = -1;
	}

	public void Prepare(GraphicsDevice gd, SpriteBatch batch)
	{
		Point second = Second;
		Point point = ((second != Point.Zero) ? second : _under.Size);
		if (point.X < 16 || point.Y < 16)
		{
			_picture?.Dispose();
			_picture = null;
			return;
		}
		long tickCount = Environment.TickCount64;
		bool flag = _picture == null || _picture.Width != point.X || _picture.Height != point.Y || _picture.IsContentLost;
		if ((!flag && !_touched && tickCount - _drawn < 66) || (!flag && !_menuPlace.IsEmpty && UiScreens.IsOpen))
		{
			return;
		}
		long drawn = tickCount;
		_drawn = drawn;
		_touched = false;
		_fresh = true;
		if (flag)
		{
			_picture?.Dispose();
			_picture = new RenderTarget2D(gd, point.X, point.Y, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
		}
		ClassicPanel panel = _game.Panel;
		ClassicImage classicImage = panel?.Map;
		if ((object)classicImage != null && (panel.MapVersion != _mapVersion || _map == null))
		{
			if (_map == null || _map.Width != classicImage.Width || _map.Height != classicImage.Height)
			{
				_map?.Dispose();
				_map = new Texture2D(gd, classicImage.Width, classicImage.Height, false, SurfaceFormat.Color);
			}
			_map.SetData(classicImage.Pixels);
			_mapVersion = panel.MapVersion;
		}
		UpdateFog(gd, panel);
		try
		{
			gd.SetRenderTarget(_picture);
			gd.Clear(UiTheme.Top);
			UiScreens.PaintPart(batch, gd, delegate(UiPainter p)
			{
				Draw(p, panel);
			});
			if (panel != null && !_menuPlace.IsEmpty)
			{
				UiScreens.DrawBeside(batch, gd, _menuPlace);
			}
		}
		catch (Exception ex)
		{
			GameLog.LogOnce("panel", "the panel beside the game: " + ex.Message + "\n" + ex.StackTrace);
		}
		finally
		{
			WindowPicture.Set(gd);
		}
	}

	public void Show(GraphicsDevice gd, SpriteBatch batch)
	{
		if (_picture == null)
		{
			return;
		}
		if (Second != Point.Zero)
		{
			if (_fresh)
			{
				long timestamp = Stopwatch.GetTimestamp();
				_fresh = !SecondScreen.Show(gd, batch, _picture);
				SecondScreen.Took(Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds, !_fresh);
			}
		}
		else
		{
			batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
			batch.Draw(_picture, _under, Color.White);
			batch.End();
		}
	}

	private void Draw(UiPainter p, ClassicPanel panel)
	{
		_touch.Clear();
		p.S = (float)p.Width / 620f;
		float s = p.S;
		float num = 12f * s;
		if (panel == null)
		{
			float num2 = Math.Min((float)p.Height * 0.4f, 150f * s);
			float num3 = p.Logo(0f, -2f * num2, num2);
			p.Logo(((float)p.Width - num3) / 2f, ((float)p.Height - num2) / 2f, num2);
			return;
		}
		float num4 = 64f * s;
		float num5 = num;
		Rectangle r = Page(new Point(p.Width, p.Height));
		if (r.IsEmpty)
		{
			Status(p, new Rectangle((int)num, (int)(((float)p.Height - num4) / 2f), (int)((float)p.Width - 2f * num), (int)num4), panel);
			return;
		}
		float num6 = ((float)p.Width - 2f * num) * 0.28f;
		Tab(p, new Rectangle((int)num, (int)num5, (int)num6, (int)(42f * s)), EngineTexts.PanelItems, Shown == PanelPage.Items, delegate
		{
			Shown = PanelPage.Items;
		});
		Tab(p, new Rectangle((int)(num + num6), (int)num5, (int)num6, (int)(42f * s)), EngineTexts.PanelMap, Shown == PanelPage.Map, delegate
		{
			Shown = PanelPage.Map;
		});
		Tab(p, new Rectangle((int)(num + 2f * num6), (int)num5, (int)((float)p.Width - 2f * num - 2f * num6), (int)(42f * s)), _menus.Title, Shown == PanelPage.Menu, delegate
		{
			if (Shown == PanelPage.Menu)
			{
				_menus.Turn();
			}
			Shown = PanelPage.Menu;
		}, true);
		if (Shown != PanelPage.Menu)
		{
			Status(p, new Rectangle((int)num, (int)((float)r.Y - num - num4), (int)((float)p.Width - 2f * num), (int)num4), panel);
			if (Shown == PanelPage.Map)
			{
				Map(p, r, panel);
			}
			else
			{
				Items(p, r, panel);
			}
		}
	}

	private void Tab(UiPainter p, Rectangle r, string name, bool on, Action open, bool more = false)
	{
		p.Fill(r, on ? UiTheme.Bar : UiTheme.Row);
		p.TextCentered(name, r.Center.X, (float)r.Y + ((float)r.Height - p.LineHeight(UiTextSize.Normal)) / 2f, on ? UiTheme.BarText : UiTheme.Dim);
		int num = (more ? ((int)(6f * p.S)) : 0);
		for (int i = 0; i < num; i++)
		{
			p.Fill(new Rectangle((int)((float)r.Right - 18f * p.S) - num + i, r.Center.Y - num / 2 + i, 2 * (num - i), 1), on ? UiTheme.BarText : UiTheme.Dim);
		}
		_touch.Add((r, open));
	}

	private static void Heart(UiPainter p, int x, int y, int point, int halves)
	{
		for (int i = 0; i < kHeartShape.Length; i++)
		{
			for (int j = 0; j < 7; j++)
			{
				if (kHeartShape[i][j] == 'X')
				{
					p.Fill(new Rectangle(x + j * point, y + i * point, point, point), (halves == 2 || (halves == 1 && j < 4)) ? kHeart : kNoHeart);
				}
			}
		}
	}

	private static void Status(UiPainter p, Rectangle r, ClassicPanel panel)
	{
		float S = p.S;
		Rectangle rectangle = new Rectangle(r.X, r.Y, r.Height, r.Height);
		p.Fill(rectangle, UiTheme.Value);
		p.Frame(rectangle, UiTheme.Gold, Math.Max(1, (int)(2f * S)));
		ClassicImage classicImage = panel.Items.FirstOrDefault((ClassicItem i) => i.Chosen)?.Picture;
		if ((object)classicImage != null)
		{
			Picture(p, classicImage, rectangle, 0.72f);
		}
		int num = rectangle.Right + (int)(14f * S);
		int num2 = Math.Max(1, (int)(3f * S));
		int num3 = (panel.MostHearts + 8 - 1) / 8;
		int num4 = r.Height / 2;
		int num5 = r.Y + ((num3 < 2 && panel.MostMagic == 0) ? ((r.Height - 6 * num2) / 2) : ((num4 - 6 * num2) / 2));
		for (int j = 0; j < panel.MostHearts; j++)
		{
			int num6 = panel.Hearts - j * 256;
			Heart(p, num + j % 8 * 8 * num2, num5 + j / 8 * num4, num2, (num6 >= 128) ? 2 : ((num6 > 0) ? 1 : 0));
		}
		if (panel.MostMagic > 0)
		{
			int num7 = 64 * num2 - num2;
			int num8 = 4 * num2;
			int y = r.Y + num4 + (num4 - num8) / 2;
			int num9 = num7 / 8;
			p.Fill(new Rectangle(num, y, num9 * panel.MostMagic, num8), kNoMagic);
			p.Fill(new Rectangle(num, y, num9 * panel.Magic / 256, num8), kMagic);
			for (int k = 1; k < panel.MostMagic; k++)
			{
				p.Fill(new Rectangle(num + k * num9, y, Math.Max(1, num2 / 2), num8), UiTheme.Top);
			}
		}
		float cx = (float)(num + 64 * num2) + 18f * S;
		float cw = ((float)r.Right - cx) / 3f;
		float line = p.LineHeight(UiTextSize.Large);
		Counter(0, panel.RupeePicture, panel.Rupees.ToString());
		Counter(1, panel.BombPicture, panel.Bombs.ToString());
		Counter(2, panel.KeyPicture, panel.AnyKey ? "A" : panel.Keys.ToString());
		void Counter(int i, ClassicImage mark, string number)
		{
			float num10 = cx + (float)i * cw;
			float num11 = 32f * S;
			if (mark != null)
			{
				Picture(p, mark, new Rectangle((int)(num10 - num11 / 4f), (int)((float)r.Center.Y - num11 / 2f), (int)num11, (int)num11), 1f);
			}
			p.Text(number, num10 + num11 * 0.8f, (float)r.Center.Y - line / 2f, UiTheme.Text, UiTextSize.Large);
		}
	}

	internal static void Picture(UiPainter p, ClassicImage image, Rectangle box, float part)
	{
		int num = Math.Max(1, (int)((float)Math.Min(box.Width, box.Height) * part / (float)image.Height));
		int num2 = image.Width * num;
		int num3 = image.Height * num;
		p.Pixels(image.Width, image.Height, image.Pixels, new Rectangle(box.Center.X - num2 / 2, box.Center.Y - num3 / 2, num2, num3));
	}

	private void Items(UiPainter p, Rectangle r, ClassicPanel panel)
	{
		float s = p.S;
		float num = 6f * s;
		int num2 = (panel.Items.Count + 4 - 1) / 4;
		float num3 = 56f * s;
		float num4 = (float)r.Width / 4f;
		float num5 = Math.Min(((float)r.Height - num3) / (float)num2, num4);
		float num6 = (float)r.Y + ((float)r.Height - num3 - num5 * (float)num2) / 2f;
		for (int i = 0; i < panel.Items.Count; i++)
		{
			ClassicItem item = panel.Items[i];
			Rectangle rectangle = new Rectangle((int)((float)r.X + (float)(i % 4) * num4 + num / 2f), (int)(num6 + (float)(i / 4) * num5 + num / 2f), (int)(num4 - num), (int)(num5 - num));
			p.Fill(rectangle, item.Chosen ? UiTheme.RowSel : UiTheme.Value);
			p.Frame(rectangle, item.Chosen ? UiTheme.Gold : UiTheme.PanelLine, Math.Max(1, (int)((float)((!item.Chosen) ? 1 : 3) * s)));
			if (item.Picture == null)
			{
				continue;
			}
			Picture(p, item.Picture, rectangle, 0.66f);
			int? count = item.Count;
			if (count.HasValue)
			{
				p.Text(count.GetValueOrDefault().ToString(), (float)rectangle.X + 8f * s, (float)rectangle.Bottom - p.LineHeight(UiTextSize.Normal) - 4f * s, UiTheme.Text);
			}
			if (item.Usable)
			{
				_touch.Add((rectangle, delegate
				{
					_game.Choose(item.Id);
				}));
			}
		}
		float num7 = num3 * 0.8f;
		float num8 = r.X;
		foreach (ClassicItem item2 in panel.Gear)
		{
			if (item2.Picture != null)
			{
				Picture(p, item2.Picture, new Rectangle((int)num8, (int)((float)r.Bottom - num7), (int)num7, (int)num7), 1f);
			}
			num8 += num7;
		}
		if (panel.MostCrystals > 0)
		{
			Crystals(p, new Rectangle((int)((float)r.Right - (float)(panel.MostCrystals * 22) * s), (int)((float)r.Bottom - num7), (int)((float)(panel.MostCrystals * 22) * s), (int)num7), panel);
			return;
		}
		float num9 = 22f * s;
		for (int j = 0; j < 8; j++)
		{
			Piece(p, (float)r.Right - ((float)(8 - j) - 0.5f) * num9, (float)r.Bottom - num7 * 0.7f, num9 * 0.86f, (j < panel.Triforce) ? UiTheme.Gold : UiTheme.PanelLine);
		}
	}

	internal static void Crystals(UiPainter p, Rectangle r, ClassicPanel panel)
	{
		float num = (float)r.Width / (float)panel.MostCrystals;
		float num2 = Math.Min((float)r.Height * 0.8f, num * 1.3f);
		float num3 = num2 * 0.32f;
		for (int i = 0; i < panel.MostCrystals; i++)
		{
			bool flag = i < panel.Crystals;
			float num4 = (float)r.X + ((float)i + 0.5f) * num;
			float num5 = (float)r.Center.Y - num2 / 2f;
			for (int j = 0; j < (int)num2; j++)
			{
				float num6 = (float)j / num2;
				float num7 = num3 * ((num6 < 0.3f) ? (num6 / 0.3f) : ((num6 > 0.7f) ? ((1f - num6) / 0.3f) : 1f));
				p.Fill(new Rectangle((int)(num4 - num7), (int)num5 + j, Math.Max(1, (int)num7), 1), flag ? new Color(232, 112, 96) : UiTheme.PanelLine);
				p.Fill(new Rectangle((int)num4, (int)num5 + j, Math.Max(1, (int)num7), 1), flag ? new Color(184, 48, 56) : UiTheme.PanelLine);
			}
		}
	}

	private static void Piece(UiPainter p, float x, float y, float side, Color color)
	{
		int num = (int)(side * 0.866f);
		for (int i = 0; i < num; i++)
		{
			int num2 = (int)MathF.Round(((float)i + 1f) / (float)num * side / 2f);
			p.Fill(new Rectangle((int)x - num2, (int)y + i, 2 * num2, 1), color);
		}
	}

	private void Map(UiPainter p, Rectangle r, ClassicPanel panel)
	{
		_mapRect = r;
		p.Fill(r, UiTheme.BarBack);
		if (_map != null)
		{
			float baseScale = ((panel.Level != 0) ? Math.Min((float)r.Width / (float)_map.Width, (float)r.Height / (float)_map.Height) : Math.Max((float)r.Width / (float)_map.Width, (float)r.Height / (float)_map.Height));
			float zoom = panel.Level != 0 ? 1f : _mapZoom;
			float num = baseScale * zoom;
			Rectangle rectangle = new Rectangle(0, 0, (int)((float)_map.Width * num), (int)((float)_map.Height * num));
			float ox = Along(rectangle.Width, r.Width, panel.MapX) + (zoom > 1f ? _panX : 0f);
			float oy = Along(rectangle.Height, r.Height, panel.MapY) + (zoom > 1f ? _panY : 0f);
			if (rectangle.Width > r.Width) ox = Math.Clamp(ox, r.Width - rectangle.Width, 0f);
			else ox = (r.Width - rectangle.Width) / 2f;
			if (rectangle.Height > r.Height) oy = Math.Clamp(oy, r.Height - rectangle.Height, 0f);
			else oy = (r.Height - rectangle.Height) / 2f;
			rectangle.Offset(r.X + (int)ox, r.Y + (int)oy);
			p.Clip(r);
			p.Picture(_map, rectangle);
			if (SettingsStore.General.Effects.FogOfWar && panel.Level == 0 && _fogTex != null)
				p.Picture(_fogTex, rectangle);
			p.Frame(rectangle, UiTheme.PanelLine, Math.Max(1, (int)p.S));
			if (panel.MapX >= 0f)
			{
				Vector2 c = new Vector2((float)rectangle.X + panel.MapX * (float)rectangle.Width, (float)rectangle.Y + panel.MapY * (float)rectangle.Height);
				p.Disc(c, 9f * p.S, UiTheme.Value);
				p.Disc(c, 6f * p.S, UiTheme.RingColor);
			}
			p.Clip(null);
			// Interactive 1x / 2x / 4x zoom pill button on the overworld map
			if (panel.Level == 0)
			{
				int bw = (int)(54f * p.S), bh = (int)(32f * p.S), m = (int)(8f * p.S);
				Rectangle zbtn = new Rectangle(r.Right - bw - m, r.Y + m, bw, bh);
				p.Fill(zbtn, UiTheme.Bar);
				p.Frame(zbtn, UiTheme.Gold, Math.Max(1, (int)p.S));
				p.TextCentered($"{_mapZoom}x", zbtn.Center.X, zbtn.Y + (zbtn.Height - p.LineHeight(UiTextSize.Small)) / 2f, UiTheme.BarText, UiTextSize.Small);
				_touch.Add((zbtn, delegate
				{
					_mapZoom = _mapZoom == 1 ? 2 : _mapZoom == 2 ? 4 : 1;
					_panX = _panY = 0f;
				}));
			}
		}
		static int Along(int all, int room, float at)
		{
			if (all > room)
			{
				return (int)Math.Clamp((float)room / 2f - at * (float)all, room - all, 0f);
			}
			return (room - all) / 2;
		}
	}
}
