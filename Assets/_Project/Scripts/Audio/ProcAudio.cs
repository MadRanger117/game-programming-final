using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    public enum Sfx
    {
        Footstep, FootstepB, DoorOpen, DoorClose, Locked, Unlock, Drawer, Pickup, Throw,
        ImpactWood, ImpactCeramic, ButtonClick, ShelfGrind, Growl1, Growl2, Growl3, ZombieAttack,
        ZombieStep, DistantMoan, WaveWarning, Hum, Spark, PowerUp, Buzzer, CafeAmbience, MusicCalm,
        MusicDread, Heartbeat, Hurt, Victory, Blip, Static, Knock, Whisper, Tick, BookThud, Bang,
        DistantSteps, Lever, Stinger, UiClick, Death, Wrong,
        Creak, Chime, ClockTick, RadioStatic, RadioVoice, WakeVoice, ReverseVoices, TapeStop, Rumble, Unlatch
    }

    /// <summary>
    /// Synthesizes every sound effect and music loop at startup (placeholder audio — swap in recorded
    /// clips later by replacing Get()). Mono, 22.05 kHz.
    /// </summary>
    public static class ProcAudio
    {
        const int SR = 22050;
        const float TAU = Mathf.PI * 2f;
        static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        static System.Random rng = new System.Random(1234);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { clips.Clear(); }

        public static AudioClip Get(Sfx s)
        {
            if (clips.TryGetValue(s, out var c) && c) return c;
            rng = new System.Random(1000 + (int)s);
            float[] b = Generate(s);
            c = AudioClip.Create(s.ToString(), b.Length, 1, SR, false);
            c.SetData(b, 0);
            clips[s] = c;
            return c;
        }

        public static void Preload()
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx))) Get(s);
        }

        // ------------------------------------------------------------------ primitives
        static float[] Buf(float sec) => new float[Mathf.Max(1, (int)(sec * SR))];
        static float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float Saw(float ph) => 2f * (ph - Mathf.Floor(ph + 0.5f));
        static float Sq(float ph) => (ph - Mathf.Floor(ph)) < 0.5f ? 1f : -1f;

        static void Lowpass(float[] b, float cutoff)
        {
            float rc = 1f / (TAU * cutoff), dt = 1f / SR, a = dt / (rc + dt), y = 0;
            for (int i = 0; i < b.Length; i++) { y += a * (b[i] - y); b[i] = y; }
        }

        static void Highpass(float[] b, float cutoff)
        {
            float rc = 1f / (TAU * cutoff), dt = 1f / SR, a = rc / (rc + dt);
            float prevX = 0, prevY = 0;
            for (int i = 0; i < b.Length; i++) { float y = a * (prevY + b[i] - prevX); prevX = b[i]; prevY = y; b[i] = y; }
        }

        static void Normalize(float[] b, float peak)
        {
            float m = 0.0001f;
            for (int i = 0; i < b.Length; i++) m = Mathf.Max(m, Mathf.Abs(b[i]));
            float k = peak / m;
            for (int i = 0; i < b.Length; i++) b[i] *= k;
        }

        static void Fade(float[] b, float inSec, float outSec)
        {
            int fi = (int)(inSec * SR), fo = (int)(outSec * SR);
            for (int i = 0; i < fi && i < b.Length; i++) b[i] *= i / (float)fi;
            for (int i = 0; i < fo && i < b.Length; i++) b[b.Length - 1 - i] *= i / (float)fo;
        }

        static void Reverb(float[] b, float mix, float decay = 0.55f)
        {
            int[] d = { (int)(0.0297f * SR), (int)(0.0371f * SR), (int)(0.0411f * SR), (int)(0.0437f * SR) };
            var wet = new float[b.Length];
            foreach (int delay in d)
            {
                var line = new float[b.Length];
                for (int i = 0; i < b.Length; i++)
                {
                    float fb = i >= delay ? line[i - delay] : 0f;
                    line[i] = b[i] + fb * decay;
                    wet[i] += line[i] * 0.25f;
                }
            }
            for (int i = 0; i < b.Length; i++) b[i] = b[i] * (1 - mix) + wet[i] * mix;
        }

        static void Add(float[] b, float[] src, float atSec, float gain = 1f)
        {
            int o = (int)(atSec * SR);
            for (int i = 0; i < src.Length && o + i < b.Length; i++) b[o + i] += src[i] * gain;
        }

        static void AddWrapped(float[] b, int index, float v) { b[((index % b.Length) + b.Length) % b.Length] += v; }

        static float[] Noise(float sec)
        {
            var b = Buf(sec);
            for (int i = 0; i < b.Length; i++) b[i] = N();
            return b;
        }

        static float[] Thump(float sec, float f0, float f1, float decay)
        {
            var b = Buf(sec);
            float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(f1, f0, Mathf.Exp(-t / (decay * 0.6f)));
                ph += f / SR;
                b[i] = Mathf.Sin(ph * TAU) * Mathf.Exp(-t / decay);
            }
            return b;
        }

        static float[] Burst(float sec, float decay, float lp, float hp = 0)
        {
            var b = Noise(sec);
            if (lp > 0) Lowpass(b, lp);
            if (hp > 0) Highpass(b, hp);
            for (int i = 0; i < b.Length; i++) b[i] *= Mathf.Exp(-(i / (float)SR) / decay);
            return b;
        }

        static float[] Ring(float sec, float[] freqs, float[] decays, float gain = 1f)
        {
            var b = Buf(sec);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR, s = 0;
                for (int k = 0; k < freqs.Length; k++) s += Mathf.Sin(TAU * freqs[k] * t) * Mathf.Exp(-t / decays[k]);
                b[i] = s * gain;
            }
            return b;
        }

        static float[] Growl(float sec, float f0, float rough)
        {
            var b = Buf(sec);
            float ph = 0, wob = 0;
            var formant = Noise(sec);
            Lowpass(formant, 900); Highpass(formant, 250);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR;
                wob += (N() * 0.5f - wob) * 0.002f;
                float f = f0 * (1f + 0.09f * Mathf.Sin(TAU * 5.5f * t) + wob * 0.6f);
                ph += f / SR;
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((sec - t) / 0.35f);
                float am = 0.65f + 0.35f * Mathf.Sin(TAU * 13f * t + Mathf.Sin(TAU * 3f * t) * 2f);
                float v = Saw(ph) * 0.8f + formant[i] * rough * 3f;
                b[i] = (float)Math.Tanh(v * 2.5f * am) * env;
            }
            Lowpass(b, 1700);
            return b;
        }

        // ------------------------------------------------------------------ voice-like babble (subtitles carry the words)
        static readonly float[,] Vowels = { { 750, 1200 }, { 500, 1850 }, { 320, 2250 }, { 520, 900 }, { 340, 820 }, { 640, 1500 } };

        static void Biquad(float f, float q, out float b0, out float b2, out float a1, out float a2)
        {
            float w0 = TAU * f / SR, alpha = Mathf.Sin(w0) / (2f * q), a0 = 1f + alpha;
            b0 = alpha / a0; b2 = -alpha / a0; a1 = -2f * Mathf.Cos(w0) / a0; a2 = (1f - alpha) / a0;
        }

        /// <summary>
        /// Speech-like murmur: a pitched glottal buzz through two moving formant filters, chopped into
        /// syllables and words. phrases = (start, length) in seconds.
        /// </summary>
        static float[] Voice(float total, float f0, (float at, float len)[] phrases, float breath = 0.15f)
        {
            var b = Buf(total);
            foreach (var (at, len) in phrases)
            {
                int i0 = (int)(at * SR), n = (int)(len * SR);
                float ph = 0;
                float y1a = 0, y2a = 0, x1 = 0, x2 = 0, y1b = 0, y2b = 0;
                int syl = 0, sylEnd = 0, sylStart = 0;
                float fa = 600, fb = 1400, tfa = 600, tfb = 1400;
                bool gap = false;
                for (int k = 0; k < n && i0 + k < b.Length; k++)
                {
                    if (k >= sylEnd)
                    {
                        syl++;
                        sylStart = k;
                        gap = syl > 1 && rng.NextDouble() < 0.22;   // word boundary
                        float dur = gap ? 0.06f + (float)rng.NextDouble() * 0.08f : 0.11f + (float)rng.NextDouble() * 0.15f;
                        sylEnd = k + (int)(dur * SR);
                        int v = rng.Next(Vowels.GetLength(0));
                        tfa = Vowels[v, 0]; tfb = Vowels[v, 1];
                    }
                    float t = k / (float)SR, u = k / (float)n;
                    fa += (tfa - fa) * 0.003f; fb += (tfb - fb) * 0.003f;
                    // falling intonation over the phrase, small rise at the end of questions is left to the subtitle
                    float pitch = f0 * (1.12f - 0.22f * u) * (1f + 0.03f * Mathf.Sin(TAU * 5f * t));
                    ph += pitch / SR;
                    float src = Saw(ph) * 0.8f + N() * breath;
                    float sl = (k - sylStart) / (float)Mathf.Max(1, sylEnd - sylStart);
                    float env = gap ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01(sl)) * (0.7f + 0.3f * Mathf.Sin(TAU * 2.3f * t));
                    if (!gap && sl < 0.12f && rng.NextDouble() < 0.5) src += N() * 0.6f; // consonant hiss
                    Biquad(fa, 6f, out float b0, out float b2, out float a1, out float a2);
                    float ya = b0 * src + b2 * x2 - a1 * y1a - a2 * y2a;
                    Biquad(fb, 8f, out float c0, out float c2, out float d1, out float d2);
                    float yb = c0 * src + c2 * x2 - d1 * y1b - d2 * y2b;
                    x2 = x1; x1 = src;
                    y2a = y1a; y1a = ya; y2b = y1b; y1b = yb;
                    float edge = Mathf.Clamp01(k / (0.05f * SR)) * Mathf.Clamp01((n - k) / (0.08f * SR));
                    b[i0 + k] += (ya * 1.0f + yb * 0.6f) * env * edge;
                }
            }
            return b;
        }

        // ------------------------------------------------------------------ generators
        static float[] Generate(Sfx s)
        {
            float[] b;
            switch (s)
            {
                case Sfx.Footstep:
                case Sfx.FootstepB:
                {
                    b = Burst(0.18f, 0.03f, s == Sfx.Footstep ? 900 : 1300);
                    Add(b, Thump(0.15f, 95, 70, 0.04f), 0, 0.7f);
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.DoorOpen:
                {
                    b = Buf(1.0f);
                    float ph = 0, jit = 0;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        jit += (N() - jit) * 0.01f;
                        float f = 340 + 110 * Mathf.Sin(t * 4.5f) + jit * 90;
                        ph += f / SR;
                        float stick = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 70f + Mathf.Sin(t * 9f))), 4f);
                        b[i] = Saw(ph) * (0.25f + 0.75f * stick) * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1.0f - t) / 0.3f);
                    }
                    Lowpass(b, 2600);
                    Add(b, Burst(0.04f, 0.01f, 4000), 0, 1.2f);
                    Reverb(b, 0.25f);
                    Normalize(b, 0.55f);
                    return b;
                }
                case Sfx.DoorClose:
                {
                    b = Thump(0.6f, 75, 55, 0.12f);
                    Add(b, Burst(0.2f, 0.02f, 2500), 0, 0.8f);
                    Add(b, Burst(0.15f, 0.03f, 5000, 1500), 0.05f, 0.25f);
                    Reverb(b, 0.3f);
                    Normalize(b, 0.7f);
                    return b;
                }
                case Sfx.Locked:
                {
                    b = Buf(0.45f);
                    for (int k = 0; k < 3; k++)
                    {
                        Add(b, Burst(0.06f, 0.012f, 5000, 1200), k * 0.12f, 0.8f);
                        Add(b, Ring(0.08f, new[] { 1800f, 2650f }, new[] { 0.03f, 0.02f }, 0.4f), k * 0.12f);
                    }
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.Unlock:
                {
                    b = Buf(0.8f);
                    Add(b, Burst(0.03f, 0.006f, 6000), 0, 0.8f);
                    Add(b, Thump(0.3f, 130, 90, 0.08f), 0.09f, 1f);
                    Add(b, Burst(0.1f, 0.02f, 1500), 0.09f, 0.6f);
                    Add(b, Ring(0.6f, new[] { 1400f, 2210f }, new[] { 0.25f, 0.15f }, 0.25f), 0.09f);
                    Reverb(b, 0.2f);
                    Normalize(b, 0.7f);
                    return b;
                }
                case Sfx.Drawer:
                {
                    b = Noise(0.6f);
                    Lowpass(b, 650);
                    for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] *= Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.45f)) * (1 + 0.4f * Mathf.Sin(t * 120)); }
                    Add(b, Thump(0.15f, 110, 80, 0.03f), 0.44f, 0.8f);
                    Normalize(b, 0.55f);
                    return b;
                }
                case Sfx.Pickup:
                {
                    b = Burst(0.12f, 0.025f, 3000, 400);
                    Add(b, Ring(0.1f, new[] { 620f }, new[] { 0.03f }, 0.3f), 0);
                    Normalize(b, 0.4f);
                    return b;
                }
                case Sfx.Throw:
                {
                    b = Noise(0.35f);
                    float y = 0;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        float cut = 300 + 2200 * Mathf.Sin(Mathf.PI * t / 0.35f);
                        float a = (1f / SR) / (1f / (TAU * cut) + 1f / SR);
                        y += a * (b[i] - y);
                        b[i] = y * Mathf.Sin(Mathf.PI * t / 0.35f);
                    }
                    Normalize(b, 0.4f);
                    return b;
                }
                case Sfx.ImpactWood:
                {
                    b = Ring(0.25f, new[] { 190f, 420f, 760f }, new[] { 0.05f, 0.03f, 0.015f });
                    Add(b, Burst(0.05f, 0.008f, 2500), 0, 1f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.ImpactCeramic:
                {
                    b = Ring(0.45f, new[] { 2350f, 3610f, 5100f }, new[] { 0.14f, 0.09f, 0.05f });
                    Add(b, Burst(0.04f, 0.006f, 8000, 1000), 0, 0.8f);
                    Normalize(b, 0.45f);
                    return b;
                }
                case Sfx.ButtonClick:
                {
                    b = Buf(0.15f);
                    Add(b, Burst(0.02f, 0.003f, 8000, 1500), 0, 1);
                    Add(b, Burst(0.02f, 0.003f, 6000, 1000), 0.06f, 0.8f);
                    Add(b, Ring(0.1f, new[] { 3200f }, new[] { 0.02f }, 0.3f), 0);
                    Normalize(b, 0.7f);
                    return b;
                }
                case Sfx.ShelfGrind:
                {
                    b = Noise(3.4f);
                    Lowpass(b, 220);
                    Normalize(b, 1f);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        b[i] = b[i] * (0.6f + 0.4f * Mathf.Sin(t * 7f)) + Mathf.Sin(TAU * 46 * t) * 0.35f;
                    }
                    for (float t = 0.1f; t < 3.2f; t += 0.17f + (float)rng.NextDouble() * 0.05f)
                        Add(b, Burst(0.03f, 0.006f, 4000, 800), t, 0.35f);
                    Fade(b, 0.25f, 0.5f);
                    Reverb(b, 0.35f);
                    Normalize(b, 0.75f);
                    return b;
                }
                case Sfx.Growl1: b = Growl(1.3f, 78, 0.5f); Reverb(b, 0.15f); Normalize(b, 0.8f); return b;
                case Sfx.Growl2: b = Growl(1.6f, 64, 0.7f); Reverb(b, 0.15f); Normalize(b, 0.8f); return b;
                case Sfx.Growl3: b = Growl(1.0f, 96, 0.4f); Reverb(b, 0.15f); Normalize(b, 0.8f); return b;
                case Sfx.ZombieAttack:
                {
                    b = Growl(0.7f, 125, 0.8f);
                    var sw = Noise(0.3f); Lowpass(sw, 1800); Highpass(sw, 300);
                    for (int i = 0; i < sw.Length; i++) sw[i] *= Mathf.Sin(Mathf.PI * i / sw.Length);
                    Add(b, sw, 0.3f, 1.2f);
                    Normalize(b, 0.9f);
                    return b;
                }
                case Sfx.ZombieStep:
                {
                    b = Noise(0.32f); Lowpass(b, 480);
                    for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] *= Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t / 0.1f); }
                    Add(b, Thump(0.15f, 80, 60, 0.04f), 0.02f, 0.6f);
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.DistantMoan:
                {
                    b = Buf(3.2f);
                    float ph = 0;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        float f = Mathf.Lerp(150, 92, t / 3.2f) * (1 + 0.03f * Mathf.Sin(TAU * 4 * t));
                        ph += f / SR;
                        float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3.0f));
                        b[i] = (Mathf.Sin(ph * TAU) + 0.5f * Saw(ph)) * env;
                    }
                    Lowpass(b, 550);
                    Reverb(b, 0.6f, 0.7f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.WaveWarning:
                {
                    b = Thump(4.2f, 48, 35, 1.4f);
                    Add(b, Burst(1.0f, 0.3f, 300), 0, 0.8f);
                    Add(b, Ring(3.5f, new[] { 321f, 514f, 779f, 1131f }, new[] { 1.8f, 1.2f, 0.9f, 0.6f }, 0.25f), 0.02f);
                    var dr = Buf(4.2f); float ph = 0;
                    for (int i = 0; i < dr.Length; i++) { float t = i / (float)SR; ph += 55f / SR; dr[i] = Saw(ph) * Mathf.Clamp01(t / 3f) * Mathf.Clamp01((4.2f - t) / 0.5f); }
                    Lowpass(dr, 320);
                    Add(b, dr, 0, 0.6f);
                    Reverb(b, 0.45f, 0.65f);
                    Normalize(b, 0.85f);
                    return b;
                }
                case Sfx.Hum:
                {
                    b = Buf(2f);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        b[i] = Mathf.Sin(TAU * 50 * t) * 0.5f + Mathf.Sin(TAU * 100 * t) * 0.3f + Mathf.Sin(TAU * 150 * t) * 0.15f + Sq(100 * t) * 0.06f;
                    }
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.Spark:
                {
                    b = Buf(0.8f);
                    for (float t = 0; t < 0.7f; t += 0.01f + (float)rng.NextDouble() * 0.06f)
                        Add(b, Burst(0.03f, 0.004f, 9000, 2000), t, 0.4f + (float)rng.NextDouble() * 0.6f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.PowerUp:
                {
                    b = Buf(2.4f);
                    float ph = 0;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        float f = Mathf.Lerp(55, 230, Mathf.Clamp01(t / 1.8f));
                        ph += f / SR;
                        b[i] = (Mathf.Sin(ph * TAU) + 0.4f * Saw(ph * 2)) * Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((2.4f - t) / 0.6f);
                    }
                    Lowpass(b, 1800);
                    Add(b, Thump(0.3f, 140, 90, 0.07f), 0, 1.2f);
                    Add(b, Burst(0.05f, 0.01f, 6000), 0, 0.8f);
                    Reverb(b, 0.35f);
                    Normalize(b, 0.8f);
                    return b;
                }
                case Sfx.Buzzer:
                case Sfx.Wrong:
                {
                    float dur = s == Sfx.Buzzer ? 0.7f : 0.35f;
                    float f = s == Sfx.Buzzer ? 110f : 160f;
                    b = Buf(dur);
                    for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] = Sq(f * t) * Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((dur - t) / 0.05f); }
                    Lowpass(b, s == Sfx.Buzzer ? 2200 : 700);
                    Normalize(b, s == Sfx.Buzzer ? 0.5f : 0.4f);
                    return b;
                }
                case Sfx.CafeAmbience:
                {
                    const float L = 10f;
                    b = Buf(L);
                    var room = Noise(L); Lowpass(room, 350); Normalize(room, 0.25f);
                    var murmur = Noise(L); Lowpass(murmur, 900); Highpass(murmur, 220); Normalize(murmur, 0.5f);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / L / SR * TAU;
                        float env = 0.35f + 0.25f * Mathf.Sin(t * 3 + 1) + 0.2f * Mathf.Sin(t * 7) + 0.15f * Mathf.Sin(t * 13 + 2);
                        b[i] = room[i] + murmur[i] * Mathf.Max(0, env) * 0.6f;
                    }
                    for (int k = 0; k < 7; k++)
                    {
                        float at = (float)rng.NextDouble() * (L - 0.6f);
                        Add(b, Ring(0.4f, new[] { 2200f + (float)rng.NextDouble() * 1500f, 3800f }, new[] { 0.1f, 0.05f }, 0.12f), at);
                    }
                    // make the loop seamless by blending the tail into the head
                    int x = SR / 2;
                    for (int i = 0; i < x; i++) { float a = i / (float)x; b[i] = b[i] * a + b[b.Length - x + i] * (1 - a); }
                    Array.Resize(ref b, b.Length - x);
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.MusicCalm:
                {
                    const float L = 16f;
                    b = Buf(L);
                    // Am - F - C - G pad, written modulo length so it loops seamlessly
                    float[][] chords =
                    {
                        new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f },
                        new[] { 130.81f, 196f, 261.63f }, new[] { 196f, 246.94f, 293.66f }
                    };
                    int len = b.Length;
                    for (int c = 0; c < 4; c++)
                    {
                        int start = (int)(c * 4f * SR), dur = (int)(5f * SR);
                        for (int i = 0; i < dur; i++)
                        {
                            float t = i / (float)SR;
                            float env = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((5f - t) / 1.5f);
                            float v = 0;
                            foreach (float f in chords[c]) v += Mathf.Sin(TAU * f * t) + 0.4f * Mathf.Sin(TAU * f * 1.003f * t);
                            AddWrapped(b, start + i, v * env * 0.12f);
                        }
                    }
                    float[] scale = { 440f, 523.25f, 587.33f, 659.25f, 783.99f };
                    for (float at = 0.5f; at < L; at += 1.0f + (float)rng.NextDouble() * 1.5f)
                    {
                        float f = scale[rng.Next(scale.Length)];
                        int st = (int)(at * SR);
                        for (int i = 0; i < SR * 2; i++)
                        {
                            float t = i / (float)SR;
                            AddWrapped(b, st + i, (Mathf.Sin(TAU * f * t) + 0.3f * Mathf.Sin(TAU * f * 2 * t)) * Mathf.Exp(-t / 0.5f) * 0.08f);
                        }
                    }
                    Lowpass(b, 2500);
                    Normalize(b, 0.4f);
                    return b;
                }
                case Sfx.MusicDread:
                {
                    const float L = 16f;
                    b = Buf(L);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        float swell = 0.6f + 0.4f * Mathf.Sin(TAU * t / L);
                        float drone = Saw(55f * t) * 0.5f + Saw(58.27f * t) * 0.5f;
                        float high = (Mathf.Sin(TAU * 880f * t) + Mathf.Sin(TAU * 932.33f * t)) * 0.05f * (0.5f + 0.5f * Mathf.Sin(TAU * 0.25f * t));
                        b[i] = drone * 0.4f * swell + high;
                    }
                    Lowpass(b, 420);
                    for (float at = 0; at < L; at += 2f)
                    {
                        var th = Thump(0.5f, 52, 40, 0.15f);
                        int st = (int)(at * SR);
                        for (int i = 0; i < th.Length; i++) AddWrapped(b, st + i, th[i] * 0.5f);
                    }
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.Heartbeat:
                {
                    b = Buf(0.9f);
                    Add(b, Thump(0.25f, 60, 45, 0.07f), 0, 1);
                    Add(b, Thump(0.25f, 55, 42, 0.07f), 0.26f, 0.75f);
                    Lowpass(b, 300);
                    Normalize(b, 0.7f);
                    return b;
                }
                case Sfx.Hurt:
                {
                    b = Thump(0.45f, 320, 110, 0.12f);
                    Add(b, Burst(0.25f, 0.05f, 1300), 0, 0.9f);
                    Normalize(b, 0.75f);
                    return b;
                }
                case Sfx.Victory:
                {
                    b = Buf(3.5f);
                    float[] f = { 261.63f, 329.63f, 392f, 523.25f, 659.25f };
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        for (int k = 0; k < f.Length; k++) v += Mathf.Sin(TAU * f[k] * t) * Mathf.Clamp01((t - k * 0.12f) / 0.4f);
                        b[i] = v * Mathf.Clamp01((3.5f - t) / 1.5f);
                    }
                    Reverb(b, 0.4f, 0.6f);
                    Normalize(b, 0.55f);
                    return b;
                }
                case Sfx.Blip:
                {
                    b = Buf(0.09f);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        b[i] = (Mathf.Sin(TAU * 170 * t) + 0.5f * Mathf.Sin(TAU * 510 * t) + 0.25f * Mathf.Sin(TAU * 850 * t)) * Mathf.Sin(Mathf.PI * t / 0.09f);
                    }
                    Normalize(b, 0.35f);
                    return b;
                }
                case Sfx.Static:
                {
                    b = Noise(2.5f); Highpass(b, 800); Normalize(b, 0.25f);
                    for (float t = 0; t < 2.4f; t += 0.05f + (float)rng.NextDouble() * 0.2f) Add(b, Burst(0.02f, 0.004f, 9000), t, 0.5f);
                    Fade(b, 0.05f, 0.2f);
                    return b;
                }
                case Sfx.Knock:
                {
                    b = Buf(1.4f);
                    for (int k = 0; k < 3; k++)
                    {
                        Add(b, Thump(0.2f, 140, 100, 0.04f), k * 0.28f, 1);
                        Add(b, Burst(0.05f, 0.01f, 1200), k * 0.28f, 0.6f);
                    }
                    Reverb(b, 0.5f, 0.6f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.Whisper:
                {
                    b = Noise(1.8f); Highpass(b, 1800); Lowpass(b, 6500);
                    for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] *= Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 9f + Mathf.Sin(t * 3f))), 2f) * Mathf.Sin(Mathf.PI * t / 1.8f); }
                    Reverb(b, 0.5f);
                    Normalize(b, 0.35f);
                    return b;
                }
                case Sfx.Tick:
                    b = Burst(0.03f, 0.004f, 7000, 1500); Normalize(b, 0.3f); return b;
                case Sfx.BookThud:
                {
                    b = Thump(0.3f, 150, 100, 0.05f);
                    Add(b, Burst(0.12f, 0.02f, 4000, 600), 0, 0.5f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.Bang:
                {
                    b = Thump(0.7f, 85, 50, 0.13f);
                    Add(b, Burst(0.3f, 0.04f, 2500), 0, 1f);
                    Add(b, Burst(0.3f, 0.06f, 5000, 1500), 0.03f, 0.3f);
                    Reverb(b, 0.35f);
                    Normalize(b, 0.95f);
                    return b;
                }
                case Sfx.DistantSteps:
                {
                    b = Buf(3.4f);
                    for (int k = 0; k < 6; k++)
                    {
                        var st = Burst(0.2f, 0.04f, 500);
                        Add(st, Thump(0.15f, 80, 60, 0.04f), 0, 0.6f);
                        Add(b, st, 0.2f + k * 0.5f, 0.4f + 0.12f * k);
                    }
                    Reverb(b, 0.55f, 0.65f);
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.Lever:
                {
                    b = Ring(0.4f, new[] { 610f, 930f, 1480f }, new[] { 0.08f, 0.05f, 0.03f }, 0.5f);
                    Add(b, Burst(0.06f, 0.01f, 5000), 0, 1f);
                    Add(b, Thump(0.2f, 120, 80, 0.05f), 0.02f, 0.7f);
                    Normalize(b, 0.65f);
                    return b;
                }
                case Sfx.Stinger:
                {
                    b = Buf(2.6f);
                    float[] f = { 466.16f, 493.88f, 523.25f, 987.77f };
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        foreach (float ff in f) v += Saw(ff * t * (1 + 0.004f * Mathf.Sin(TAU * 6 * t)));
                        b[i] = v * Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t / 0.9f);
                    }
                    Lowpass(b, 3500);
                    Add(b, Thump(1.5f, 45, 30, 0.5f), 0, 2f);
                    Reverb(b, 0.4f, 0.6f);
                    Normalize(b, 0.8f);
                    return b;
                }
                case Sfx.Creak:
                {
                    b = Buf(1.9f);
                    float ph = 0;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR;
                        float f = 95f + 40f * Mathf.Sin(TAU * 0.6f * t) + 25f * Mathf.Sin(TAU * 3.1f * t);
                        ph += f / SR;
                        float stick = 0.5f + 0.5f * Mathf.Sin(TAU * 11f * t + Mathf.Sin(TAU * 2f * t) * 3f);
                        b[i] = Saw(ph) * stick * Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((1.9f - t) / 0.4f);
                    }
                    Highpass(b, 250); Lowpass(b, 2200);
                    Reverb(b, 0.3f);
                    Normalize(b, 0.45f);
                    return b;
                }
                case Sfx.Chime:
                {
                    b = Buf(4.5f);
                    for (int k = 0; k < 2; k++)
                        Add(b, Ring(3.4f, new[] { 196f, 392.5f, 588f, 783f, 1047f }, new[] { 2.4f, 1.8f, 1.1f, 0.7f, 0.4f }, 0.3f), k * 1.0f, 1f - k * 0.25f);
                    Reverb(b, 0.35f, 0.6f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.ClockTick:
                {
                    b = Buf(2f);
                    Add(b, Burst(0.03f, 0.005f, 6000, 1800), 0f, 1f);
                    Add(b, Ring(0.05f, new[] { 2400f }, new[] { 0.01f }), 0f, 0.3f);
                    Add(b, Burst(0.03f, 0.006f, 4000, 900), 1f, 0.85f);
                    Add(b, Ring(0.05f, new[] { 1700f }, new[] { 0.012f }), 1f, 0.3f);
                    Normalize(b, 0.35f);
                    return b;
                }
                case Sfx.RadioStatic:
                {
                    b = Noise(3f); Highpass(b, 500); Lowpass(b, 5000);
                    for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] *= 0.75f + 0.25f * Mathf.Sin(TAU * t / 3f * 4f); }
                    for (float t = 0.05f; t < 2.9f; t += 0.04f + (float)rng.NextDouble() * 0.25f) Add(b, Burst(0.015f, 0.003f, 9000), t, 0.6f);
                    int x = (int)(0.05f * SR);
                    for (int i = 0; i < x; i++) { float a = i / (float)x; b[i] = b[i] * a + b[b.Length - x + i] * (1 - a); }
                    Array.Resize(ref b, b.Length - x);
                    Normalize(b, 0.3f);
                    return b;
                }
                case Sfx.RadioVoice:
                {
                    b = Voice(14.5f, 128f, new[] { (0.1f, 1.3f), (2.3f, 2.2f), (5.1f, 3.1f), (8.7f, 1.9f), (11.3f, 1.6f) }, 0.2f);
                    Highpass(b, 380); Lowpass(b, 2600);
                    for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] = (float)Math.Tanh(b[i] * 3f) * (0.85f + 0.15f * Mathf.Sin(TAU * 0.37f * t)); }
                    var hiss = Noise(14.5f); Highpass(hiss, 1500); Add(b, hiss, 0, 0.04f);
                    Normalize(b, 0.7f);
                    return b;
                }
                case Sfx.WakeVoice:
                {
                    b = Voice(2.4f, 205f, new[] { (0.05f, 0.35f), (0.95f, 0.7f) }, 0.25f);
                    Highpass(b, 150); Lowpass(b, 4200);
                    Reverb(b, 0.45f, 0.65f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.ReverseVoices:
                {
                    b = Voice(5f, 150f, new[] { (0.2f, 1.8f), (2.4f, 2.1f) }, 0.2f);
                    var v2 = Voice(5f, 215f, new[] { (0.9f, 1.5f), (3.0f, 1.7f) }, 0.2f);
                    Add(b, v2, 0, 0.7f);
                    Reverb(b, 0.55f, 0.7f);
                    Array.Reverse(b);
                    Lowpass(b, 3000);
                    Fade(b, 0.4f, 0.2f);
                    Normalize(b, 0.5f);
                    return b;
                }
                case Sfx.TapeStop:
                {
                    b = Buf(1.2f);
                    float ph = 0;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)SR, k = Mathf.Clamp01(1f - t / 1.1f);
                        ph += 220f * k * k / SR;
                        b[i] = (Mathf.Sin(ph * TAU) + 0.4f * Saw(ph * 1.5f)) * k;
                    }
                    Lowpass(b, 1200);
                    Normalize(b, 0.35f);
                    return b;
                }
                case Sfx.Rumble:
                {
                    b = Noise(3.5f); Lowpass(b, 90); Lowpass(b, 90);
                    Fade(b, 0.6f, 1.2f);
                    Normalize(b, 0.8f);
                    return b;
                }
                case Sfx.Unlatch:
                {
                    b = Thump(0.4f, 130, 90, 0.07f);
                    Add(b, Ring(0.3f, new[] { 1250f, 1880f }, new[] { 0.06f, 0.04f }, 0.4f), 0.01f, 1f);
                    Add(b, Burst(0.05f, 0.008f, 6000, 800), 0f, 0.7f);
                    Add(b, Burst(0.04f, 0.006f, 6000, 800), 0.12f, 0.4f);
                    Normalize(b, 0.6f);
                    return b;
                }
                case Sfx.UiClick:
                    b = Ring(0.06f, new[] { 1800f }, new[] { 0.012f }); Normalize(b, 0.3f); return b;
                case Sfx.Death:
                {
                    b = Thump(3.2f, 60, 28, 1.2f);
                    var dr = Buf(3.2f); float ph = 0;
                    for (int i = 0; i < dr.Length; i++) { float t = i / (float)SR; ph += Mathf.Lerp(220, 70, t / 3.2f) / SR; dr[i] = (Saw(ph) + Saw(ph * 1.06f)) * Mathf.Clamp01((3.2f - t) / 1f); }
                    Lowpass(dr, 900);
                    Add(b, dr, 0, 0.5f);
                    Reverb(b, 0.5f, 0.6f);
                    Normalize(b, 0.85f);
                    return b;
                }
            }
            return Buf(0.1f);
        }
    }
}
