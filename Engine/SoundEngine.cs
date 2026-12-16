using System;
using Microsoft.Xna.Framework.Audio;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// Pure-C# procedural 16-bit Neo-Geo style arcade SFX synthesizer.
/// </summary>
public sealed class SoundEngine : IDisposable
{
    private const int SampleRate = 22050;
    public bool Muted { get; set; }

    private readonly SoundEffect? _handgun;
    private readonly SoundEffect? _machineGun;
    private readonly SoundEffect? _shotgun;
    private readonly SoundEffect? _rocket;
    private readonly SoundEffect? _flame;
    private readonly SoundEffect? _knife;
    private readonly SoundEffect? _explosion;
    private readonly SoundEffect? _bigExplosion;
    private readonly SoundEffect? _panicYelp;
    private readonly SoundEffect? _enemyHit;
    private readonly SoundEffect? _powRescue;
    private readonly SoundEffect? _pickup;
    private readonly SoundEffect? _extraLife;
    private readonly SoundEffect? _heal;
    private readonly SoundEffect? _bossCharge;
    private readonly SoundEffect? _jump;
    private readonly SoundEffect? _grenadeToss;

    public SoundEngine()
    {
        try
        {
            _handgun = BuildNoiseBurst(0.09f, 520f, 160f, 0.55f);
            _machineGun = BuildNoiseBurst(0.06f, 700f, 220f, 0.42f);
            _shotgun = BuildNoiseBurst(0.24f, 240f, 50f, 0.85f);
            _rocket = BuildSweep(0.32f, 240f, 90f, 0.55f, noiseMix: 0.45f);
            _flame = BuildNoiseBurst(0.16f, 180f, 95f, 0.38f);
            _knife = BuildSweep(0.08f, 1400f, 350f, 0.40f, noiseMix: 0.35f);
            _explosion = BuildExplosion(0.45f, 0.78f);
            _bigExplosion = BuildExplosion(0.90f, 0.95f);
            _panicYelp = BuildCartoonYelp();
            _enemyHit = BuildSweep(0.10f, 420f, 120f, 0.42f, noiseMix: 0.25f);
            _powRescue = BuildArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.065f, 0.45f);
            _pickup = BuildArpeggio(new[] { 440f, 554.37f, 659.25f, 880f }, 0.055f, 0.42f);
            _extraLife = BuildArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f }, 0.07f, 0.52f);
            _heal = BuildArpeggio(new[] { 392f, 523.25f, 659.25f }, 0.06f, 0.44f);
            _bossCharge = BuildSweep(0.45f, 160f, 640f, 0.36f, noiseMix: 0.15f);
            _jump = BuildSweep(0.12f, 240f, 520f, 0.30f, noiseMix: 0.0f);
            _grenadeToss = BuildSweep(0.14f, 480f, 280f, 0.28f, noiseMix: 0.05f);
        }
        catch
        {
            Muted = true;
        }
    }

    public void PlayHandgun() => Play(_handgun, 0.45f, 0.05f);
    public void PlayMachineGun() => Play(_machineGun, 0.35f, 0.12f);
    public void PlayShotgun() => Play(_shotgun, 0.65f, 0.05f);
    public void PlayRocket() => Play(_rocket, 0.55f, 0.06f);
    public void PlayFlame() => Play(_flame, 0.32f, 0.15f);
    public void PlayKnife() => Play(_knife, 0.50f, 0.08f);
    public void PlayExplosion() => Play(_explosion, 0.65f, 0.12f);
    public void PlayBigExplosion() => Play(_bigExplosion, 0.80f, 0.06f);
    public void PlayPanicYelp() => Play(_panicYelp, 0.52f, 0.18f);
    public void PlayEnemyHit() => Play(_enemyHit, 0.38f, 0.15f);
    public void PlayPowRescue() => Play(_powRescue, 0.55f, 0.0f);
    public void PlayPickup() => Play(_pickup, 0.55f, 0.0f);
    public void PlayExtraLife() => Play(_extraLife, 0.65f, 0.0f);
    public void PlayHeal() => Play(_heal, 0.55f, 0.0f);
    public void PlayBossCharge() => Play(_bossCharge, 0.45f, 0.04f);
    public void PlayJump() => Play(_jump, 0.30f, 0.08f);
    public void PlayGrenadeToss() => Play(_grenadeToss, 0.35f, 0.06f);

    private void Play(SoundEffect? sfx, float volume, float pitchJitter)
    {
        if (Muted || sfx == null) return;
        float pitch = pitchJitter > 0f ? ((float)Random.Shared.NextDouble() * 2f - 1f) * pitchJitter : 0f;
        try { sfx.Play(Math.Clamp(volume, 0f, 1f), Math.Clamp(pitch, -0.9f, 0.9f), 0f); }
        catch { }
    }

    private static SoundEffect BuildNoiseBurst(float duration, float startFreq, float endFreq, float amp)
    {
        int count = (int)(SampleRate * duration);
        byte[] pcm = new byte[count * 2];
        double phase = 0;
        Random rng = new(1337);
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float env = MathF.Pow(1f - t, 1.8f);
            float freq = startFreq + (endFreq - startFreq) * t;
            phase += 2.0 * Math.PI * freq / SampleRate;
            float tone = MathF.Sign(MathF.Sin((float)phase));
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            WriteSample(pcm, i, (tone * 0.35f + noise * 0.65f) * env * amp);
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildSweep(float duration, float startFreq, float endFreq, float amp, float noiseMix)
    {
        int count = (int)(SampleRate * duration);
        byte[] pcm = new byte[count * 2];
        double phase = 0;
        Random rng = new(42);
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float env = 1f - t;
            float freq = startFreq + (endFreq - startFreq) * t;
            phase += 2.0 * Math.PI * freq / SampleRate;
            float wave = MathF.Sin((float)phase);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            WriteSample(pcm, i, (wave * (1f - noiseMix) + noise * noiseMix) * env * amp);
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildExplosion(float duration, float amp)
    {
        int count = (int)(SampleRate * duration);
        byte[] pcm = new byte[count * 2];
        Random rng = new(999);
        float lp = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float env = MathF.Pow(1f - t, 1.35f);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            float alpha = 0.08f + 0.25f * (1f - t);
            lp += alpha * (raw - lp);
            float sub = MathF.Sin(i * 0.025f * (1f - 0.5f * t)) * 0.5f;
            WriteSample(pcm, i, Math.Clamp((lp * 1.6f + sub) * env * amp, -1f, 1f));
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildCartoonYelp()
    {
        float duration = 0.28f;
        int count = (int)(SampleRate * duration);
        byte[] pcm = new byte[count * 2];
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float env = MathF.Sin(t * MathF.PI);
            float freq = t < 0.35f
                ? 360f + (980f - 360f) * (t / 0.35f)
                : 980f - 340f * ((t - 0.35f) / 0.65f) + MathF.Sin(t * 75f) * 55f;
            phase += 2.0 * Math.PI * freq / SampleRate;
            float sample = MathF.Sin((float)phase) * 0.7f + MathF.Sign(MathF.Sin((float)phase)) * 0.25f;
            WriteSample(pcm, i, sample * env * 0.55f);
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildArpeggio(float[] freqs, float noteDur, float amp)
    {
        int noteSamples = (int)(SampleRate * noteDur);
        int total = noteSamples * freqs.Length;
        byte[] pcm = new byte[total * 2];
        double phase = 0;
        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < noteSamples; i++)
            {
                float lt = (float)i / noteSamples;
                float env = 1f - lt * 0.45f;
                phase += 2.0 * Math.PI * freqs[n] / SampleRate;
                float sq = MathF.Sign(MathF.Sin((float)phase)) * 0.55f + MathF.Sin((float)phase) * 0.45f;
                WriteSample(pcm, n * noteSamples + i, sq * env * amp);
            }
        }
        return new SoundEffect(pcm, SampleRate, AudioChannels.Mono);
    }

    private static void WriteSample(byte[] pcm, int index, float sample)
    {
        short s = (short)(Math.Clamp(sample, -1f, 1f) * short.MaxValue);
        pcm[index * 2] = (byte)(s & 0xFF);
        pcm[index * 2 + 1] = (byte)((s >> 8) & 0xFF);
    }

    public void Dispose()
    {
        _handgun?.Dispose();
        _machineGun?.Dispose();
        _shotgun?.Dispose();
        _rocket?.Dispose();
        _flame?.Dispose();
        _knife?.Dispose();
        _explosion?.Dispose();
        _bigExplosion?.Dispose();
        _panicYelp?.Dispose();
        _enemyHit?.Dispose();
        _powRescue?.Dispose();
        _pickup?.Dispose();
        _extraLife?.Dispose();
        _heal?.Dispose();
        _bossCharge?.Dispose();
        _jump?.Dispose();
        _grenadeToss?.Dispose();
    }
}
