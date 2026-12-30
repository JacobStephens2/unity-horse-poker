using UnityEngine;

namespace CardGame
{
    // Synthesizes the table's sounds at startup, with no audio assets: clay chips, cards on felt, knuckles on
    // wood, and a chime in the music's key. Frequent sounds have a few takes so they don't repeat exactly.
    public static class Sfx
    {
        private const int SampleRate = 44100;
        private const int Takes = 3;
        private const float Volume = 0.42f;

        private static AudioSource _src;
        private static AudioClip[] _click, _chip, _deal, _check, _fold, _win, _lose;
        public static bool Muted;

        public static void Init(GameObject host)
        {
            _src = host.AddComponent<AudioSource>();
            _src.spatialBlend = 0f;
            _src.playOnAwake = false;

            _click = Render("click", RenderClick);
            _chip = Render("chip", RenderChip);
            _deal = Render("deal", RenderDeal);
            _check = Render("check", RenderCheck);
            _fold = Render("fold", RenderFold);
            _win = Render("win", RenderWin);
            _lose = Render("lose", RenderLose);
        }

        public static void Click() => Play(_click, 0.4f);
        public static void Chip() => Play(_chip);
        public static void Deal() => Play(_deal);
        public static void Check() => Play(_check);
        public static void Fold() => Play(_fold);
        public static void Win() => Play(_win);
        public static void Lose() => Play(_lose);

        private static void Play(AudioClip[] takes, float level = 1f)
        {
            if (_src != null && takes != null && !Muted) _src.PlayOneShot(takes[Random.Range(0, takes.Length)], Volume * level);
        }

        private static AudioClip[] Render(string name, System.Func<int, float[]> render)
        {
            var clips = new AudioClip[Takes];
            for (int i = 0; i < Takes; i++)
            {
                var data = render(i + 1);
                clips[i] = AudioClip.Create(name + (i + 1), data.Length, 1, SampleRate, false);
                clips[i].SetData(data, 0);
            }
            return clips;
        }

        // ---------------- sounds ----------------

        // A light wooden tick for the buttons.
        public static float[] RenderClick(int take)
        {
            var c = new Clip(0.06f, take);
            c.Tone(0f, 0.05f, 1150f + c.Vary(60f), 130f, 0.5f);
            c.Tone(0f, 0.04f, 520f, 110f, 0.4f);
            return c.Finish();
        }

        // A few clay chips dropped on the pile.
        public static float[] RenderChip(int take)
        {
            var c = new Clip(0.34f, take);
            float[] at = { 0f, 0.048f, 0.088f, 0.142f }, amp = { 0.8f, 1f, 0.6f, 0.45f };
            for (int i = 0; i < at.Length; i++) c.Clink(at[i] + Mathf.Abs(c.Vary(0.007f)), amp[i]);
            return c.Finish();
        }

        // Three cards flicked across the felt.
        public static float[] RenderDeal(int take)
        {
            var c = new Clip(0.36f, take);
            for (int i = 0; i < 3; i++)
            {
                float at = Mathf.Max(0f, i * 0.095f + c.Vary(0.008f));
                c.Swish(at, 0.06f, 0.30f, 0.25f);
                c.Noise(at + 0.052f, 0.05f, 110f, 0.65f, 0.45f); // the card lands
                c.Tone(at + 0.052f, 0.06f, 185f + c.Vary(12f), 62f, 0.28f);
            }
            return c.Finish();
        }

        // Two knuckle raps on the table.
        public static float[] RenderCheck(int take)
        {
            var c = new Clip(0.32f, take);
            for (int i = 0; i < 2; i++)
            {
                float at = i * 0.125f, amp = i == 0 ? 1f : 0.8f, pitch = 1f + c.Vary(0.05f);
                c.Tone(at, 0.14f, 158f * pitch, 34f, 0.75f * amp);
                c.Tone(at, 0.10f, 243f * pitch, 48f, 0.40f * amp);
                c.Tone(at, 0.06f, 415f * pitch, 75f, 0.25f * amp);
                c.Noise(at, 0.02f, 260f, 0.5f * amp, 0.6f);
            }
            return c.Finish();
        }

        // Cards pushed away across the felt.
        public static float[] RenderFold(int take)
        {
            var c = new Clip(0.36f, take);
            c.Swish(0f, 0.25f, 0.42f, 0.72f);
            c.Noise(0.215f, 0.09f, 55f, 0.55f, 0.8f);
            c.Tone(0.215f, 0.09f, 128f + c.Vary(8f), 42f, 0.25f);
            return c.Finish();
        }

        // Raking in the pot, under a rising D minor 9 chime.
        public static float[] RenderWin(int take)
        {
            var c = new Clip(1.5f, take);
            for (int i = 0; i < 11; i++) c.Clink(i * 0.052f + Mathf.Abs(c.Vary(0.018f)), 0.42f - 0.022f * i);
            int[] notes = { 74, 77, 81, 84, 88 };
            for (int i = 0; i < notes.Length; i++) c.Chime(0.05f + i * 0.085f, notes[i], 4.2f, 0.30f, 0.4f);
            return c.Finish();
        }

        // A soft fall down the same chord.
        public static float[] RenderLose(int take)
        {
            var c = new Clip(1.2f, take);
            int[] notes = { 69, 65, 62 };
            for (int i = 0; i < notes.Length; i++) c.Chime(i * 0.17f, notes[i], 4.6f, 0.42f, 0.12f);
            return c.Finish();
        }

        // ---------------- instruments ----------------

        private class Clip
        {
            private readonly float[] _data;
            private readonly System.Random _random;

            public Clip(float seconds, int take)
            {
                _data = new float[(int)(seconds * SampleRate)];
                _random = new System.Random(take * 7919);
            }

            public float Vary(float by) => (float)(_random.NextDouble() * 2.0 - 1.0) * by;

            private void Add(float at, float seconds, System.Func<float, float> wave)
            {
                int start = (int)(at * SampleRate), n = (int)(seconds * SampleRate);
                for (int i = 0; i < n && start + i < _data.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    _data[start + i] += wave(t) * Mathf.Clamp01(Mathf.Min(t / 0.0008f, (seconds - t) / 0.004f));
                }
            }

            public void Tone(float at, float seconds, float hz, float decay, float amp)
            {
                Add(at, seconds, t => amp * Mathf.Exp(-decay * t) * Mathf.Sin(2f * Mathf.PI * hz * t));
            }

            // Decaying noise. smooth runs from 0 (bright) to 1 (dull).
            public void Noise(float at, float seconds, float decay, float amp, float smooth)
            {
                Hiss(at, seconds, smooth, t => amp * Mathf.Exp(-decay * t));
            }

            // Noise that swells and dies away, like a card moving through the air.
            public void Swish(float at, float seconds, float amp, float smooth)
            {
                Hiss(at, seconds, smooth, t => amp * Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t / seconds, 0.7f))));
            }

            private void Hiss(float at, float seconds, float smooth, System.Func<float, float> level)
            {
                float held = 0f;
                Add(at, seconds, t =>
                {
                    held += (Vary(1f) - held) * (1f - smooth);
                    return level(t) * held;
                });
            }

            // One clay chip: short, bright and slightly out of tune with itself.
            public void Clink(float at, float amp)
            {
                float hz = 2750f * (1f + Vary(0.14f));
                Tone(at, 0.09f, hz, 62f, 0.34f * amp);
                Tone(at, 0.09f, hz * 1.47f, 80f, 0.26f * amp);
                Tone(at, 0.09f, hz * 2.09f, 105f, 0.18f * amp);
                Tone(at, 0.09f, hz * 2.83f, 140f, 0.10f * amp);
                Tone(at, 0.04f, 480f + Vary(60f), 95f, 0.24f * amp);
                Noise(at, 0.008f, 500f, 0.35f * amp, 0.1f);
            }

            public void Chime(float at, int midi, float decay, float amp, float bright)
            {
                float hz = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
                Tone(at, 1.1f, hz, decay, amp);
                Tone(at, 0.5f, hz * 2f, decay * 2.2f, amp * bright);
                Tone(at, 0.25f, hz * 4f, decay * 4f, amp * bright * 0.5f);
            }

            // Brings every clip to the same peak.
            public float[] Finish()
            {
                float peak = 0.001f;
                foreach (float s in _data) peak = Mathf.Max(peak, Mathf.Abs(s));
                for (int i = 0; i < _data.Length; i++) _data[i] *= 0.8f / peak;
                return _data;
            }
        }
    }
}
