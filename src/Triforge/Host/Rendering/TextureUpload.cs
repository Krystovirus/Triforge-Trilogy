using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Host.Rendering;

/// <summary>
/// The textures given new pixels at each picture. The library waits after each one until the graphics card has done all it was asked
/// (glFinish), five to seven times for one view of the game: here once a picture, with the first (the game never runs ahead of the card
/// by more than a picture, as before), the others being sent without a wait. Where OpenGL cannot be reached: the library's own way.
/// </summary>
internal static unsafe class TextureUpload
{
    private static delegate* unmanaged[Stdcall]<int, int*, void> s_get;
    private static delegate* unmanaged[Stdcall]<int, int, void> s_bind;
    private static delegate* unmanaged[Stdcall]<int, int, void> s_store;
    private static delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, void*, void> s_send;
    private static bool s_looked, s_ready, s_waited;

    private const int kTexture2D = 0x0DE1, kBound = 0x8069, kAlignment = 0x0CF5, kUnsignedByte = 0x1401, kFloat = 0x1406,
        kRed = 0x1903, kRgba = 0x1908, kRg = 0x8227;

    /// <summary>A picture begins: its first texture waits for the card.</summary>
    public static void PictureBegins() => s_waited = false;

    /// <summary>All of <paramref name="texture"/>, from the array's beginning.</summary>
    public static void Send<T>(this Texture2D texture, T[] data) where T : unmanaged => Send(texture, new Rectangle(0, 0, texture.Width, texture.Height), data);

    /// <summary>A part of <paramref name="texture"/>, from the array's beginning.</summary>
    public static void Send<T>(this Texture2D texture, Rectangle part, T[] data) where T : unmanaged
    {
        var (format, type, size) = texture.Format switch
        {
            SurfaceFormat.Color => (kRgba, kUnsignedByte, 4),
            SurfaceFormat.Single => (kRed, kFloat, 4),
            SurfaceFormat.Vector2 => (kRg, kFloat, 8),
            SurfaceFormat.Vector4 => (kRgba, kFloat, 16),
            _ => default,
        };
        long bytes = (long)part.Width * part.Height * size;
        if (!s_waited || size == 0 || !(s_looked ? s_ready : Look(texture)) || bytes > (long)data.Length * sizeof(T))
        {
            s_waited = true;
            texture.SetData(0, part, data, 0, (int)(bytes == 0 ? data.Length : bytes / sizeof(T)));
            return;
        }
        int mine = Name(texture), bound;
        s_get(kBound, &bound);
        if (bound != mine)
            s_bind(kTexture2D, mine);
        s_store(kAlignment, Math.Min(size, 8));
        fixed (T* pixels = data)
            s_send(kTexture2D, 0, part.X, part.Y, part.Width, part.Height, format, type, pixels);   // (OpenGL has read them all when it returns)
        if (bound != mine)
            s_bind(kTexture2D, bound);
    }

    private static bool Look(Texture texture)
    {
        s_looked = true;
        if (OperatingSystem.IsAndroid())
            return false;
        try
        {
            s_get = (delegate* unmanaged[Stdcall]<int, int*, void>)SDL_GL_GetProcAddress("glGetIntegerv");
            s_bind = (delegate* unmanaged[Stdcall]<int, int, void>)SDL_GL_GetProcAddress("glBindTexture");
            s_store = (delegate* unmanaged[Stdcall]<int, int, void>)SDL_GL_GetProcAddress("glPixelStorei");
            s_send = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, void*, void>)SDL_GL_GetProcAddress("glTexSubImage2D");
            s_ready = s_get != null && s_bind != null && s_store != null && s_send != null && Name(texture) > 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or MissingFieldException) { }
        return s_ready;
    }

    // OpenGL's own number of a texture, which the library keeps to itself.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "glTexture")]
    private static extern ref int Name(Texture texture);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern nint SDL_GL_GetProcAddress(string name);
}
