using System;
using System.IO;
using Microsoft.Xna.Framework.Audio;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The game's sound to the sound card: a block of samples rendered after each game frame (the turbo's frames squeezed
/// together, higher pitched), or on its own while a screen that keeps the sound pauses the game. With no output for now
/// (<see cref="AudioDevice"/>), it is made all the same and thrown away: the music keeps pace with the game.
/// <see cref="Lock"/> keeps the game frame, the sound rendering and the saves apart.
/// Tests: --TF_AUDIOWAV=&lt;file&gt; renders the sound as usual but writes it to that WAV file, never to the sound card
/// (with --TF_NOAUDIO too: the hidden runs hear nothing).
/// </summary>
public sealed class AudioOutput : IDisposable
{
    public readonly object Lock = new();

    // Blocks kept waiting at the sound card (four: 67 ms). Fewer, and a game frame a little late, or a screen a little
    // under 60 pictures a second (59.94: the game follows it, the sound card does not), leaves it with nothing to play.
    private const int kAhead = 4;

    private AudioDevice _device;
    private int _framesPerBlock;
    private byte _channels;
    private short[] _turboAudio = new short[0];
    private int _turboAudioFrames;
    private FileStream _wav;
    private int _wavRate;

    private int _loudest, _peak, _peakBlocks;   // the loudest sample of the last second, and of the one being made
    private static AudioOutput s_playing;

    private bool Running => _device != null || _wav != null;

    /// <summary>The game's sound now, in a few words (the bug reports: a game not heard).</summary>
    public static string Told
    {
        get
        {
            var a = s_playing;
            if (a?._device == null)
                return "off";
            return $"{(a._heard ? "playing" : "no output takes it")}, loudest {a._loudest * 100 / 32768}%, " +
                $"{a._device.Outputs} outputs on this computer, moved {a._device.Moves} times";
        }
    }
    private bool _heard;

    /// <summary>Optional external audio callback for classic NES games (Zelda 1 / Zelda II).</summary>
    public Action<short[], int, int> Source { get; init; }

    /// <summary>Active output sample rate (Hz).</summary>
    public int Rate { get; private set; }

    /// <summary>Per the settings' audio; none at all with TF_NOAUDIO (the hidden test runs, tools/run-hidden.ps1).</summary>
    public void Start(Config cfg)
    {
        string wav = Triforge.LaunchArgs.Get("TF_AUDIOWAV");
        if (wav == null && (!cfg.EnableAudio || Triforge.LaunchArgs.Get("TF_NOAUDIO") != null))
            return;
        int freq = cfg.AudioFreq;
        if (freq < 11025 || freq > 48000) freq = 44100;
        _channels = cfg.AudioChannels;
        if (_channels < 1 || _channels > 2) _channels = 2;
        _framesPerBlock = (534 * freq) / 32000;
        Rate = freq;
        if (wav != null)
        {
            _wav = new FileStream(wav, FileMode.Create, FileAccess.Write);
            _wavRate = freq;
            _wav.Write(new byte[44]);   // the header, written at the end
            return;
        }

        _device = new AudioDevice(freq, _channels == 2 ? AudioChannels.Stereo : AudioChannels.Mono);
        s_playing = this;
    }

    private void Make(short[] block)
    {
        if (Source != null)
        {
            Source(block, _framesPerBlock, _channels);
            return;
        }
        ZeldaRtl.RenderAudio(block, _framesPerBlock, _channels);
        Audio.DiscardUnusedAudioFrames();
    }

    /// <summary>After a game frame run unseen (the editor's test getting ready): its sound made and thrown away.</summary>
    public void SilentFrame()
    {
        if (!Running)
            return;
        lock (Lock)
        {
            var block = new short[_framesPerBlock * _channels];
            Make(block);
        }
    }

    /// <summary>After a game frame: its sound, `speed` frames into one block in turbo.</summary>
    public void AfterGameFrame(int speed)
    {
        if (!Running)
            return;
        try
        {
            lock (Lock)
            {
                if (speed == 1)
                {
                    _turboAudioFrames = 0;
                    RenderAhead();
                }
                else
                {
                    // Turbo: the sound of every game frame, played `speed` times faster (higher pitched, like a
                    // fast-forward) so one block of sound still covers one block of real time.
                    int n = _framesPerBlock * _channels;
                    if (_turboAudio.Length < n * speed)
                        _turboAudio = new short[n * 8];
                    var block = new short[n];
                    Make(block);
                    Array.Copy(block, 0, _turboAudio, _turboAudioFrames * n, n);
                    if (++_turboAudioFrames >= speed)
                    {
                        _turboAudioFrames = 0;
                        var card = _device?.Now;
                        if ((card?.PendingBufferCount ?? 0) < 3)
                            Submit(card, Compress(_turboAudio, n, speed));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("audio_err", $"Audio error: {ex.Message}");
        }
    }

    /// <summary>The sound with no game frame (a screen that keeps it): blocks rendered as the sound card takes them.</summary>
    public void RenderWhilePaused(bool menuSounds)
    {
        if (!Running)
            return;
        try
        {
            lock (Lock)
            {
                if (menuSounds)
                    Audio.PausedEffects();   // a menu's sounds (the ring menu's turns)
                RenderAhead();
            }
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("audio_err", $"Audio error: {ex.Message}");
        }
    }

    // The blocks the sound card is short of (lock held): one a game frame as a rule, more after a late one.
    private void RenderAhead()
    {
        var card = _device?.Now;
        if (card != null)
            Microsoft.Xna.Framework.FrameworkDispatcher.Update();   // (the count is of the last update: before a late frame)
        for (int n = 0; card != null ? card.PendingBufferCount < kAhead : n < 1; n++)   // to a file, or nowhere for now: one block a call
        {
            short[] audioBuffer = new short[_framesPerBlock * _channels];
            Make(audioBuffer);
            Submit(card, audioBuffer);
        }
    }

    // card null: to the file, or nowhere.
    private void Submit(DynamicSoundEffectInstance card, short[] samples)
    {
        foreach (short s in samples)
            _peak = Math.Max(_peak, Math.Abs((int)s));
        if (++_peakBlocks >= 60)
        {
            _loudest = _peak;
            _peak = _peakBlocks = 0;
        }
        _heard = card != null;
        if (_wav != null)
        {
            var bytes = new byte[samples.Length * 2];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            _wav.Write(bytes);
            return;
        }
        if (card == null)
            return;
        card.Volume = Math.Clamp(Triforge.Engine.Settings.SettingsStore.General.Audio.Volume, 0, 100) / 100f;   // the options' Volume, live
        byte[] byteBuffer = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, byteBuffer, 0, byteBuffer.Length);
        card.SubmitBuffer(byteBuffer);
    }

    // `speed` blocks of n interleaved samples squeezed into one block: each output sample averages `speed` inputs.
    private short[] Compress(short[] src, int n, int speed)
    {
        int ch = _channels, frames = n / ch;
        var dst = new short[n];
        for (int f = 0; f < frames; f++)
            for (int c = 0; c < ch; c++)
            {
                int sum = 0;
                for (int k = 0; k < speed; k++)
                    sum += src[(f * speed + k) * ch + c];
                dst[f * ch + c] = (short)(sum / speed);
            }
        return dst;
    }

    public void Dispose()
    {
        _device?.Dispose();
        if (_wav != null)
        {
            lock (Lock)
            {
                // the RIFF header: 16-bit PCM
                int data = (int)_wav.Length - 44, align = _channels * 2;
                var h = new BinaryWriter(_wav);
                _wav.Position = 0;
                h.Write("RIFF"u8); h.Write(36 + data); h.Write("WAVEfmt "u8); h.Write(16); h.Write((short)1);
                h.Write((short)_channels); h.Write(_wavRate); h.Write(_wavRate * align); h.Write((short)align);
                h.Write((short)16); h.Write("data"u8); h.Write(data);
                h.Flush();
                _wav.Dispose();
                _wav = null;
            }
        }
    }
}
