using Triforge.ZeldaGame;

namespace Triforge.Api;

public sealed partial class GameSound
{
    /// <summary>
    /// Plays a music file anywhere (a full path: a game data's own music...), as <see cref="PlayMusicFile"/> does a
    /// mod's: .ogg, .mp3, .wav or MSU-1 .pcm, looping from <paramref name="loopSeconds"/>; false if it cannot be played.
    /// </summary>
    public bool PlayMusicAt(string path, double? loopSeconds = null) => Audio.PlayModMusic(path, loopSeconds);

    /// <summary>Plays a sound effect file anywhere (a full path), <paramref name="pan"/> -1 left to 1 right, at a volume 0-1.</summary>
    public bool PlayEffectAt(string path, float pan = 0, float volume = 1) => Audio.PlayEffect(path, pan, volume: volume);

    /// <summary>Plays a sound file anywhere (a full path) on in a loop, as <see cref="PlayLoop"/> does a mod's; null: it cannot be played, or none is left.</summary>
    public SoundLoop PlayLoopAt(string path, float volume = 1, float pan = 0, bool once = false) =>
        Audio.PlayLoop(path, volume, pan, once) is { Playing: true } l ? new SoundLoop(l) : null;
}
