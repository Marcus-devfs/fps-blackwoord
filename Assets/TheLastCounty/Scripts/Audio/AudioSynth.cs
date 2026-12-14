using System;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Small DSP toolkit used to synthesize every sound of the game at load time.</summary>
    public class Biquad
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        public static Biquad LP(float f, float q, int sr) { var b = new Biquad(); b.SetLP(f, q, sr); return b; }
        public static Biquad HP(float f, float q, int sr) { var b = new Biquad(); b.SetHP(f, q, sr); return b; }
        public static Biquad BP(float f, float q, int sr) { var b = new Biquad(); b.SetBP(f, q, sr); return b; }

        public void SetLP(float f, float q, int sr)
        {
            f = Mathf.Clamp(f, 10f, sr * 0.45f);
            float w = 2f * Mathf.PI * f / sr, cs = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
            b0 = (1f - cs) * 0.5f / a0; b1 = (1f - cs) / a0; b2 = b0; a1 = -2f * cs / a0; a2 = (1f - al) / a0;
        }
        public void SetHP(float f, float q, int sr)
        {
            f = Mathf.Clamp(f, 10f, sr * 0.45f);
            float w = 2f * Mathf.PI * f / sr, cs = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
            b0 = (1f + cs) * 0.5f / a0; b1 = -(1f + cs) / a0; b2 = b0; a1 = -2f * cs / a0; a2 = (1f - al) / a0;
        }
        public void SetBP(float f, float q, int sr)
        {
            f = Mathf.Clamp(f, 10f, sr * 0.45f);
            float w = 2f * Mathf.PI * f / sr, cs = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
            b0 = al / a0; b1 = 0f; b2 = -al / a0; a1 = -2f * cs / a0; a2 = (1f - al) / a0;
        }
        public float Process(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            if (float.IsNaN(y)) { y = 0; x1 = x2 = y1 = y2 = 0; }
            return y;
        }
    }

    public static class Synth
    {
        public const int SR = 44100;
        public const int SRLow = 22050;

        public static AudioClip Clip(string name, float[] data, int rate, float peak = 0.9f)
        {
            Normalize(data, peak);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void Normalize(float[] d, float peak)
        {
            float m = 0f;
            for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > m) m = a; }
            if (m < 1e-6f) return;
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        public static float[] Buf(float seconds, int rate) => new float[Mathf.Max(1, (int)(seconds * rate))];

        /// <summary>Generates len+fade samples and crossfades the tail into the head so the clip loops seamlessly.</summary>
        public static float[] Loopable(float seconds, float fadeSeconds, int rate, Action<float[]> fill)
        {
            int len = (int)(seconds * rate), fade = (int)(fadeSeconds * rate);
            var raw = new float[len + fade];
            fill(raw);
            var o = new float[len];
            Array.Copy(raw, o, len);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                o[i] = raw[i] * t + raw[len + i] * (1f - t);
            }
            return o;
        }

        public static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        public static void AddDecaySines(float[] d, int start, int rate, float amp, float decay, params float[] freqs)
        {
            for (int i = start; i < d.Length; i++)
            {
                float t = (i - start) / (float)rate;
                float env = Mathf.Exp(-t * decay);
                if (env < 0.0005f) break;
                float s = 0f;
                for (int k = 0; k < freqs.Length; k++) s += Mathf.Sin(2f * Mathf.PI * freqs[k] * t) / (k + 1);
                d[i] += s * env * amp;
            }
        }

        public static void AddNoiseBurst(float[] d, int start, int rate, float amp, float decay, float lp, float hp, System.Random r, float attack = 0.001f)
        {
            var flp = Biquad.LP(lp, 0.7f, rate); var fhp = Biquad.HP(hp, 0.7f, rate);
            for (int i = start; i < d.Length; i++)
            {
                float t = (i - start) / (float)rate;
                float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-t * decay);
                if (t > attack && env < 0.0005f) break;
                d[i] += fhp.Process(flp.Process(Noise(r))) * env * amp;
            }
        }

        public static void SoftClip(float[] d, float drive)
        {
            for (int i = 0; i < d.Length; i++) d[i] = (float)Math.Tanh(d[i] * drive);
        }

        public static void Echo(float[] d, int rate, float delay, float gain, int repeats)
        {
            int dl = (int)(delay * rate);
            for (int rep = 0; rep < repeats; rep++)
                for (int i = d.Length - 1; i >= dl; i--) d[i] += d[i - dl] * gain;
        }

        public static void FadeOut(float[] d, float seconds, int rate)
        {
            int n = Mathf.Min(d.Length, (int)(seconds * rate));
            for (int i = 0; i < n; i++) d[d.Length - 1 - i] *= i / (float)n;
        }

        public static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase + 0.5f));
    }
}
