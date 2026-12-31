namespace Triforge.ZeldaGame;

/// <summary>What the game's sound asks of the layers above.</summary>
public interface ISoundHost
{
    /// <summary>
    /// The sound of a render is made and the sound buses that process (<see cref="AudioBus"/>) hold their input
    /// (<c>samples</c> stereo frames at <c>sampleRate</c>): each bus's processor fills its Output, the wet sound mixed in
    /// next. Audio lock held. The original game has no buses: nothing.
    /// </summary>
    void ProcessBuses(int samples, int sampleRate);
    /// <summary>
    /// The recording of the player's music pack (its number, <paramref name="isThere"/> telling the ones it has) to play for a
    /// track. The original game: the track's own number.
    /// </summary>
    int RecordingFor(int track, System.Func<int, bool> isThere);
    /// <summary>The music is not heard, whatever the options say.</summary>
    bool MusicOff { get; }
    /// <summary>Nothing of the game's own sound is heard, only what the layers above play.</summary>
    bool GameOff { get; }
    /// <summary>The game does not wait for the end of the music of a pendant or a crystal.</summary>
    bool FanfaresAreShort { get; }
    /// <summary>The sound effects in another order (<see cref="EffectTables"/>), null: the game's.</summary>
    EffectTables Effects { get; }
    /// <summary>The game sends a sound effect to its channel (1, 2), the value as in sound_effect_1 / _2: the one to send instead, 0 none.</summary>
    byte EffectSent(int channel, byte value);
}
