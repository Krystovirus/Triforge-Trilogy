using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;

namespace Triforge.Presentation.Input;

/// <summary>
/// The system's own screens to choose a file and to keep one, where the game may not look at the folders itself (Android's
/// activity sets them; null elsewhere: the game has its own). They answer from any thread: the answers wait here until the
/// game's thread takes them.
/// </summary>
public static class SystemFiles
{
    /// <summary>Asks for a file of these kinds (".json"); given its name and its bytes, null when the player changed their mind.</summary>
    public static Action<IReadOnlyList<string>, Action<string, byte[]>> Choose;

    /// <summary>The same for a file that may weigh gigabytes: given its name, its length and how it is read, a null name when the player changed their mind.</summary>
    public static Action<IReadOnlyList<string>, Action<string, long, Func<Stream>>> ChooseWhole;

    /// <summary>Asks for a folder: given its name and the files in it (their names from there, their lengths, how they are read); a null name when the player changed their mind.</summary>
    public static Action<Action<string, IReadOnlyList<(string Name, long Length, Func<Stream> Open)>>> ChooseFolder;

    /// <summary>Asks where to keep a file of that name with these bytes; told the name it was given, null when it is not kept.</summary>
    public static Action<string, byte[], Action<string>> Keep;

    /// <summary>
    /// Asks the player for a file, by the game's own screen or by the system's: what is asked for, the kinds (".png"), what is done with its
    /// name and its bytes (not called when they change their mind). The program sets it, as the three below.
    /// </summary>
    internal static Action<string, IReadOnlyList<string>, Action<string, byte[]>> Ask;

    /// <summary>Asks the player where to keep a file of that name with these bytes, and tells the name it was given there.</summary>
    internal static Action<string, byte[], Action<string>> Save;

    /// <summary>The pixels of a picture's file (RGBA, 0xAABBGGRR); throws when it is not one.</summary>
    internal static Func<byte[], (int W, int H, uint[] Pixels)> ReadPicture;

    /// <summary>A PNG file of these pixels.</summary>
    internal static Func<uint[], int, int, byte[]> WritePng;

    /// <summary>What is to be done by the game's thread.</summary>
    public static readonly ConcurrentQueue<Action> Answers = new();
}
