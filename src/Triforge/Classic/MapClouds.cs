using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Classic;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

/// <summary>
/// The clouds over what Link has not seen of the map on the panel. The Legend of Zelda keeps itself which places he has been in
/// (<see cref="ClassicPanel.Seen"/>): they follow the game file, a state loaded, going back in time. Zelda II keeps nothing: the land he
/// walked by is kept here, for each game file and each of its maps (saves\zelda2\clouds1.bin).
/// </summary>
internal sealed class MapClouds
{
    private const int kWide = 128, kHigh = 64, kNear = 7, kMaps = 4, kOne = kWide * kHigh / 8;

    private readonly byte[] _seen = new byte[kOne * kMaps];
    private readonly uint[] _pixels = new uint[kWide * kHigh];
    private readonly bool[] _clear = new bool[kWide * kHigh];
    private int _file = -1, _at = -1, _of = -1;
    private bool _begun, _unsaved;
    private long _saved;

    /// <summary>The clouds, over the whole map; null: none yet.</summary>
    public Texture2D Texture { get; private set; }

    /// <summary>No cloud is over that place of the map (0 to 1).</summary>
    public bool Clear(float x, float y) => _clear[Math.Clamp((int)(y * kHigh), 0, kHigh - 1) * kWide + Math.Clamp((int)(x * kWide), 0, kWide - 1)];

    /// <summary>Before the map is drawn: what Link sees now is clear from now on.</summary>
    public void Follow(GraphicsDevice gd, IClassicGame game, ClassicPanel panel)
    {
        bool changed = Texture == null || Texture.IsDisposed;
        if (panel.Seen is { } seen)
        {
            // (its places: 16 x 8)
            for (int i = 0; i < _clear.Length; i++)
            {
                bool clear = seen[i / kWide / (kHigh / 8) * 16 + i % kWide / (kWide / 16)];
                changed |= _clear[i] != clear;
                _clear[i] = clear;
            }
        }
        else
        {
            if (game.File != _file)
            {
                Save();
                Load(game.File);
            }
            // a game just begun where another one was: nothing of that one's
            if (game.Begun && !_begun)
            {
                Array.Clear(_seen);
                (_at, _unsaved) = (-1, true);
            }
            _begun = game.Begun;
            int x = Math.Clamp((int)(panel.MapX * kWide), 0, kWide - 1), y = Math.Clamp((int)(panel.MapY * kHigh), 0, kHigh - 1), at = y * kWide + x;
            if (at != _at || panel.MapId != _of)
            {
                (_at, _of, changed) = (at, panel.MapId, true);
                Near(x, y);
                for (int i = 0; i < _clear.Length; i++)
                    _clear[i] = (_seen[_of * kOne + (i >> 3)] >> (i & 7) & 1) != 0;
            }
            if (_unsaved && Environment.TickCount64 - _saved > 15000)
                Save();
        }
        if (changed)
            Paint(gd, whole: panel.Seen != null);
    }

    private void Near(int x, int y)
    {
        for (int dy = -kNear; dy <= kNear; dy++)
            for (int dx = -kNear; dx <= kNear; dx++)
            {
                if (dx * dx + dy * dy > kNear * kNear + 2 || (uint)(x + dx) >= kWide || (uint)(y + dy) >= kHigh)
                    continue;
                int at = (y + dy) * kWide + x + dx;
                ref byte eight = ref _seen[_of * kOne + (at >> 3)];
                _unsaved |= (eight >> (at & 7) & 1) == 0;
                eight |= (byte)(1 << (at & 7));
            }
    }

    // (whole: nothing is drawn under them; else the land shows through a little)
    private void Paint(GraphicsDevice gd, bool whole)
    {
        for (int y = 0; y < kHigh; y++)
            for (int x = 0; x < kWide; x++)
            {
                int hidden = 0;
                for (int i = 0; i < 9; i++)
                    if (!_clear[Math.Clamp(y + i / 3 - 1, 0, kHigh - 1) * kWide + Math.Clamp(x + i % 3 - 1, 0, kWide - 1)])
                        hidden++;
                uint cloud = AtlasSky.Cloud(x * 3, y * 3);
                int cover = hidden * 255 / 9;
                if (hidden is > 0 and < 9)
                    cover = whole && !_clear[y * kWide + x] ? 255 : Math.Clamp(cover + (int)(cloud & 255) - 210, 0, 255);   // (their edge is a cloud's too)
                if (!whole)
                    cover = cover * 230 / 255;
                _pixels[y * kWide + x] = Color.FromNonPremultiplied((byte)cloud, (byte)(cloud >> 8), (byte)(cloud >> 16), cover).PackedValue;
            }
        if (Texture == null || Texture.IsDisposed)
            Texture = new Texture2D(gd, kWide, kHigh, false, SurfaceFormat.Color);
        Texture.SetData(_pixels);
    }

    // ---------------------------------------------------------------- kept with the game file

    private static string PathOf(int file) => Path.Combine(GameFolders.Saves, $"clouds{file}.bin");

    private void Load(int file)
    {
        Array.Clear(_seen);
        (_file, _at, _unsaved, _begun) = (file, -1, false, false);
        try
        {
            if (file > 0 && File.Exists(PathOf(file)) && File.ReadAllBytes(PathOf(file)) is { Length: kOne * kMaps } kept)
                kept.CopyTo(_seen, 0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.LogOnce("clouds", $"the map's clouds: {ex.Message}"); }
    }

    public void Save()
    {
        if (!_unsaved || _file <= 0)
            return;
        (_unsaved, _saved) = (false, Environment.TickCount64);
        try
        {
            Directory.CreateDirectory(GameFolders.Saves);
            File.WriteAllBytes(PathOf(_file) + ".new", _seen);
            File.Move(PathOf(_file) + ".new", PathOf(_file), true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.LogOnce("clouds", $"the map's clouds: {ex.Message}"); }
    }
}
