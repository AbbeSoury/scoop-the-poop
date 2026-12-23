using System;

namespace ScoopThePoop.Core
{
    public enum Sfx { Scrub, Scoop, Scrape, Clean, Money, Flush, Denied, Click, Gurgle, Rumble, Pop, Grumble }

    /// <summary>Sons rétro calculés au lancement, repris de la version validée. Aucun fichier audio.</summary>
    public static class SoundBank
    {
        public const int Rate = 22050;

        sealed class Track
        {
            public readonly float[] D;
            readonly Rng rng = new Rng(9);
            public Track(float seconds) { D = new float[(int)(seconds * Rate)]; }
            // montée puis descente exponentielles, comme les enveloppes du prototype
            static float Env(float t, float attack, float decay, float v)
                => t < attack ? .0001f * MathF.Pow(v / .0001f, t / attack) : v * MathF.Pow(.0001f / v, (t - attack) / decay);

            public void Tone(bool triangle, float f0, float f1, float at, float decay, float v, float attack = .002f)
            {
                float phase = 0; int start = (int)(at * Rate), n = (int)((attack + decay) * Rate);
                for (int i = 0; i < n && start + i < D.Length; i++)
                {
                    float t = i / (float)Rate, f = f0 * MathF.Pow(f1 / f0, Math.Min(1, t / decay));
                    phase = (phase + f / Rate) % 1f;
                    float w = triangle ? 4 * MathF.Abs(phase - .5f) - 1 : phase < .5f ? 1 : -1;
                    D[start + i] += w * Env(t, attack, decay, v);
                }
            }
            public void Beep(float f, float at, float decay = .09f, float v = .12f) => Tone(false, f, f, at, decay, v);

            /// <summary>Bruit filtré autour d'une fréquence.</summary>
            public void Hiss(float f0, float f1, float q, float at, float decay, float v)
            {
                float low = 0, band = 0; int start = (int)(at * Rate), n = (int)((decay + .002f) * Rate);
                for (int i = 0; i < n && start + i < D.Length; i++)
                {
                    float t = i / (float)Rate, f = 2 * MathF.Sin(MathF.PI * Math.Min(.16f, f0 * MathF.Pow(f1 / f0, t / decay) / Rate));
                    float x = rng.Next() * 2 - 1;
                    low += f * band; band += f * (x - low - band / q);
                    D[start + i] += band / q * 1.6f * Env(t, .002f, decay, v);
                }
            }
            public float[] Done(float gain)
            {
                for (int i = 0; i < D.Length; i++) D[i] = MathF.Tanh(D[i] * gain);
                return D;
            }
        }

        static float Note(int midi) => 440f * MathF.Pow(2, (midi - 69) / 12f);

        public static float[] Make(Sfx s)
        {
            switch (s)
            {
                case Sfx.Scrub: { var t = new Track(.16f); for (int i = 0; i < 3; i++) t.Hiss(3000 + i * 300, 3000 + i * 300, 3, i * .05f, .025f, .5f); return t.Done(1.6f); }
                case Sfx.Scoop: { var t = new Track(.2f); float[] f = { 330, 247, 165, 110, 82 }; for (int i = 0; i < 5; i++) t.Beep(f[i], i * .028f, .025f, .15f); t.Hiss(1200, 400, 1, 0, .12f, .4f); return t.Done(1.6f); }
                case Sfx.Scrape: { var t = new Track(.16f); for (int i = 0; i < 4; i++) t.Hiss(1900 - i * 200, 1300, 5, i * .035f, .03f, .7f); t.Beep(98, 0, .03f, .08f); return t.Done(1.6f); }
                case Sfx.Clean: { var t = new Track(.45f); int[] n = { 67, 71, 74, 79, 83, 86 }; for (int i = 0; i < n.Length; i++) t.Beep(Note(n[i]), i * .06f, .07f, .11f); return t.Done(1.6f); }
                case Sfx.Money: { var t = new Track(.45f); t.Beep(Note(83), 0, .07f); t.Beep(Note(88), .08f, .3f); return t.Done(1.6f); }
                case Sfx.Flush:
                    {
                        var t = new Track(1.5f);
                        for (int i = 0; i < 26; i++) { float f = 3200 * MathF.Pow(.93f, i); t.Hiss(f, f, 2, i * .045f, .04f, .6f); }
                        for (int i = 0; i < 12; i++) t.Beep(520 * MathF.Pow(.87f, i), .3f + i * .055f, .04f, .06f);
                        return t.Done(1.6f);
                    }
                case Sfx.Denied: { var t = new Track(.25f); t.Beep(147, 0, .08f, .12f); t.Beep(110, .1f, .12f, .12f); return t.Done(1.4f); }
                case Sfx.Gurgle: { var t = new Track(1.3f); float[] f = { 90, 140, 80, 170, 100, 210, 130 }; for (int i = 0; i < f.Length; i++) { t.Tone(true, f[i], f[i] * 1.8f, i * .15f, .13f, .3f); t.Hiss(500, 900, 4, i * .15f + .05f, .08f, .3f); } return t.Done(1.6f); }
                case Sfx.Rumble: { var t = new Track(3f); for (int i = 0; i < 20; i++) { t.Hiss(90 + i * 9, 60 + i * 6, 1.5f, i * .14f, .3f, .3f + i * .02f); t.Tone(true, 42 + i, 34 + i, i * .14f, .16f, .25f); } return t.Done(1.6f); }
                case Sfx.Pop: { var t = new Track(.9f); t.Tone(true, 180, 900, 0, .07f, .5f); t.Hiss(1500, 500, 1, .05f, .06f, .5f); t.Hiss(700, 220, 2, .2f, .6f, .35f); return t.Done(1.6f); }
                case Sfx.Grumble: { var t = new Track(.8f); float[] f = { 95, 82, 104, 70 }; for (int i = 0; i < 4; i++) t.Tone(false, f[i], f[i] * .8f, i * .17f, .15f, .16f); return t.Done(1.6f); }
                default: { var t = new Track(.06f); t.Beep(660, 0, .04f, .1f); return t.Done(1.4f); }
            }
        }

        /// <summary>Boucle de quatre mesures.</summary>
        public static float[] Music()
        {
            const float Q = .15f;
            int[] root = { 45, 45, 41, 40 }, arp = { 0, 12, 7, 12, 3, 12, 7, 10 };
            int[][] mel = { new[] { 69, 0, 0, 72, 0, 71, 0, 0 }, new[] { 0, 0, 76, 0, 75, 0, 72, 0 }, new[] { 69, 0, 0, 68, 0, 69, 0, 0 }, new[] { 71, 0, 68, 0, 64, 0, 0, 0 } };
            var t = new Track(Q * 64);
            for (int bar = 0; bar < 4; bar++)
                for (int i = 0; i < 16; i++)
                {
                    float u = (bar * 16 + i) * Q, f = Note(root[bar] + arp[i % 8]);
                    t.Tone(true, f, f, u, .1f, .22f);
                    if (i % 2 == 0 && mel[bar][i / 2] > 0) t.Beep(Note(mel[bar][i / 2]), u, .2f, .055f);
                    if (i % 4 == 2) t.Hiss(3400, 3400, 1, u, .03f, .12f);
                    if (i % 8 == 0) t.Tone(false, 130, 40, u, .08f, .16f);
                }
            return t.Done(1.1f);
        }
    }
}
