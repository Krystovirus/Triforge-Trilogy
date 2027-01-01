using System;

namespace Triforge.Host.Classic;

/// <summary>What is heard of the weather, made as it goes and mixed under the game's own sound: the rain, the wind, the thunder.</summary>
public sealed class WeatherSound(int rate)
{
    // What is asked (the game's thread), and what it has come to (the sound's).
    private volatile float _rain, _wind, _inside;
    private volatile float _strike;
    private float _rainNow, _windNow, _insideNow = 1, _thunder, _thunderFor, _low, _high, _drop, _dropBand, _windLow, _windBand, _rumble, _rumble2, _muffle;
    private double _way;
    private uint _seed = 0x2545F491;

    /// <summary>How much of each there is now (0 to 1); <paramref name="inside"/>: heard through walls.</summary>
    public void Ask(float rain, float wind, bool inside) => (_rain, _wind, _inside) = (rain, wind, inside ? 1 : 0);

    public void Thunder(float strong) => _strike = strong;

    private float Noise()
    {
        _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
        return (int)_seed / 2147483648f;
    }

    public void Mix(short[] to, int frames, int channels)
    {
        if (_rain == 0 && _wind == 0 && _rainNow < 0.001f && _windNow < 0.001f && _thunderFor <= 0 && _strike == 0) { (_rainNow, _windNow) = (0, 0); return; }
        if (_strike > 0) (_thunder, _thunderFor, _strike) = (_strike, 1, 0);
        float k = 44100f / rate, slow = 0.00004f * k;
        for (int i = 0; i < frames; i++)
        {
            _rainNow += (_rain - _rainNow) * slow;
            _windNow += (_wind - _windNow) * slow;
            _insideNow += (_inside - _insideNow) * slow * 4;
            float n = Noise();
            // the rain: a soft rush, and single drops in it
            _low += (n - _low) * Math.Min(1, 0.40f * k);
            _high += (_low - _high) * Math.Min(1, 0.060f * k);
            if ((_seed & 0x3FFF) < 24 * _rainNow * k) _drop = 0.55f + 0.45f * Noise();
            _drop *= 1 - Math.Min(0.9f, 0.016f * k);
            _dropBand += (_drop * Noise() - _dropBand) * Math.Min(1, 0.30f * k);
            float heard = _rainNow * ((_low - _high) * 0.115f + _dropBand * 0.15f);
            // the wind: a band of it that goes up and down
            _way += k / 44100;
            float gust = 0.5f + 0.5f * MathF.Sin((float)(_way * 0.43 % (2 * Math.PI))) * MathF.Sin((float)(_way * 0.17 % (2 * Math.PI)) + 1), f = (0.020f + 0.036f * gust) * k;
            _windLow += f * _windBand;
            _windBand += f * (n - _windLow - 0.16f * _windBand);
            heard += _windNow * _windBand * 0.030f * (0.35f + 0.65f * gust);
            // the thunder: a crack, then a long rumble
            if (_thunderFor > 0)
            {
                _rumble += (n - _rumble) * 0.011f * k;
                _rumble2 += (_rumble - _rumble2) * 0.05f * k;
                float t = 1 - _thunderFor, form = Math.Min(1, t * 60) * MathF.Exp(-t * 4.2f) * (0.72f + 0.28f * MathF.Sin(t * 47) * MathF.Sin(t * 19));
                heard += _thunder * form * _rumble2 * 5.2f;
                _thunderFor -= k / 44100 / 5.5f;
            }
            _muffle += (heard - _muffle) * Math.Min(1, 0.045f * k);
            heard += (_muffle * 0.7f - heard) * _insideNow;
            int add = (int)(heard * 32767);
            for (int c = 0; c < channels; c++) { int at = i * channels + c; to[at] = (short)Math.Clamp(to[at] + add, short.MinValue, short.MaxValue); }
        }
    }
}
