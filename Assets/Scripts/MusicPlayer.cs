using UnityEngine;

namespace CardGame
{
    // Synthesizes a looping swing groove at runtime, with no audio assets: eight bars in D minor with a
    // walking bass, brushes and a few electric-piano stabs. A second loop of the same length adds a kick,
    // busier stabs and a lead line, and fades in as the pot grows.
    public class MusicPlayer : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const float Bpm = 116f;
        private const int Bars = 8;
        private const float Swing = 2f / 3f; // where the off-beat falls within a beat
        private const float GrooveVolume = 0.34f, TensionVolume = 0.36f;
        private const float FadePerSecond = 0.6f;

        private static readonly int[] Bass =
        {
            50, 53, 57, 53,  50, 48, 46, 45, // Dm9
            43, 46, 50, 53,  55, 53, 50, 46, // Gm9
            52, 55, 58, 55,                  // Em7b5
            45, 49, 52, 55,                  // A7b9
            50, 52, 53, 50,                  // Dm9
            45, 46, 47, 49                   // A7b9, climbing back to D
        };

        private static readonly int[] Dm9 = { 53, 57, 60, 64 }, Gm9 = { 53, 57, 58, 62 },
            Em7b5 = { 55, 58, 62, 64 }, A7b9 = { 55, 58, 61, 64 };
        private static readonly int[][] Chords = { Dm9, Dm9, Gm9, Gm9, Em7b5, A7b9, Dm9, A7b9 };

        // Lead line: bar, beat (x.5 is the swung off-beat), note, length in beats.
        private static readonly float[,] Lead =
        {
            { 1, 1.5f, 69, 0.5f }, { 1, 2, 72, 0.5f }, { 1, 2.5f, 74, 1.2f },
            { 3, 0.5f, 77, 0.5f }, { 3, 1, 74, 0.5f }, { 3, 1.5f, 72, 0.5f }, { 3, 2, 70, 1.2f },
            { 5, 0.5f, 73, 0.5f }, { 5, 1, 76, 0.5f }, { 5, 1.5f, 79, 0.5f }, { 5, 2, 82, 0.6f }, { 5, 3, 79, 0.6f },
            { 7, 0, 76, 0.5f }, { 7, 0.5f, 73, 0.5f }, { 7, 1, 70, 0.5f }, { 7, 1.5f, 69, 1.2f }
        };

        public bool Muted;
        private AudioSource _groove, _tension;
        private float _target, _level;

        private void Start()
        {
            _groove = AddLoop("groove", Groove());
            _tension = AddLoop("tension", Tension());
            _groove.volume = GrooveVolume;
            _tension.volume = 0f;
            // One start time keeps the two loops locked together.
            double start = AudioSettings.dspTime + 0.1;
            _groove.PlayScheduled(start);
            _tension.PlayScheduled(start);
        }

        // 0 is a quiet hand, 1 a big pot.
        public void SetTension(float amount) => _target = Mathf.Clamp01(amount);

        public void ToggleMute() => Muted = !Muted;

        private void Update()
        {
            _level = Mathf.MoveTowards(_level, _target, FadePerSecond * Time.deltaTime);
            _groove.volume = Muted ? 0f : GrooveVolume;
            _tension.volume = Muted ? 0f : TensionVolume * _level;
        }

        private AudioSource AddLoop(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        // ---------------- composition ----------------

        public static float[] Groove()
        {
            var d = NewLoop();
            var noise = new System.Random(7);
            for (int beat = 0; beat < Bars * 4; beat++)
            {
                bool backbeat = beat % 2 == 1;
                Pluck(d, beat, Bass[beat], 0.95f, 0.30f);
                Hiss(d, noise, beat, 0.09f, 34f, backbeat ? 0.17f : 0.24f);                   // ride
                if (backbeat) Hiss(d, noise, beat + Swing, 0.05f, 50f, 0.15f);
                if (backbeat) Hiss(d, noise, beat, 0.16f, 17f, 0.24f, 0.55f);                 // brush
            }
            for (int bar = 0; bar < Bars; bar++)
            {
                Stab(d, bar * 4, Chords[bar], 0.16f);
                if (bar % 2 == 0) Stab(d, bar * 4 + 1 + Swing, Chords[bar], 0.19f);
            }
            return Finish(d);
        }

        public static float[] Tension()
        {
            var d = NewLoop();
            var noise = new System.Random(11);
            for (int beat = 0; beat < Bars * 4; beat++)
            {
                Kick(d, beat, beat % 4 == 0 ? 0.46f : 0.34f);
                Hiss(d, noise, beat + Swing, 0.04f, 60f, 0.18f);
                if (beat % 4 == 3) Hiss(d, noise, beat + Swing, 0.12f, 22f, 0.28f, 0.5f);
            }
            for (int bar = 0; bar < Bars; bar++)
            {
                Stab(d, bar * 4 + 2 + Swing, Chords[bar], 0.17f);
                Stab(d, bar * 4 + 3 + Swing, Chords[bar], 0.14f);
            }
            for (int i = 0; i < Lead.GetLength(0); i++)
            {
                float beat = Lead[i, 1], whole = Mathf.Floor(beat);
                Bell(d, Lead[i, 0] * 4 + whole + (beat > whole ? Swing : 0f), (int)Lead[i, 2], Lead[i, 3], 0.26f);
            }
            return Finish(d);
        }

        // ---------------- instruments ----------------

        private static float[] NewLoop() => new float[(int)(SampleRate * 60f / Bpm * 4 * Bars)];

        // Adds a sound at a beat. Tails wrap to the start, so the loop has no seam.
        private static void Add(float[] d, float beat, float seconds, System.Func<float, float> wave)
        {
            int start = (int)(beat * 60f / Bpm * SampleRate), n = (int)(seconds * SampleRate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float edge = Mathf.Min(1f, Mathf.Min(t / 0.003f, (seconds - t) / 0.01f)); // no clicks
                d[(start + i) % d.Length] += wave(t) * edge;
            }
        }

        private static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        private static void Pluck(float[] d, float beat, int note, float beats, float amp)
        {
            float f = Note(note);
            Add(d, beat, beats * 60f / Bpm, t => amp * Mathf.Exp(-3.2f * t) *
                (Sine(f, t) + 0.90f * Mathf.Exp(-2f * t) * Sine(2 * f, t) + 0.50f * Mathf.Exp(-6f * t) * Sine(3 * f, t)));
        }

        private static void Stab(float[] d, float beat, int[] chord, float amp)
        {
            foreach (int note in chord)
            {
                float f = Note(note);
                Add(d, beat, 0.42f, t => amp * Mathf.Exp(-8f * t) * Mathf.Sin(2f * Mathf.PI * f * t + 1.4f * Mathf.Exp(-14f * t) * Sine(2 * f, t)));
            }
        }

        private static void Bell(float[] d, float beat, int note, float beats, float amp)
        {
            float f = Note(note);
            Add(d, beat, beats * 60f / Bpm + 0.25f, t => amp * Mathf.Exp(-4.5f * t) * (Sine(f, t) + 0.35f * Mathf.Exp(-10f * t) * Sine(4 * f, t)));
        }

        private static void Kick(float[] d, float beat, float amp)
        {
            Add(d, beat, 0.22f, t => amp * Mathf.Exp(-16f * t) * Mathf.Sin(2f * Mathf.PI * (52f * t + 2.6f * (1f - Mathf.Exp(-30f * t)))));
        }

        // Filtered noise: smooth 0 is a bright cymbal, higher is a duller brush.
        private static void Hiss(float[] d, System.Random noise, float beat, float seconds, float decay, float amp, float smooth = 0f)
        {
            float last = 0f, held = 0f;
            Add(d, beat, seconds, t =>
            {
                float n = (float)(noise.NextDouble() * 2.0 - 1.0);
                float bright = n - last; // drops the low end
                last = n;
                held = Mathf.Lerp(bright, held, smooth);
                return amp * Mathf.Exp(-decay * t) * held;
            });
        }

        // Rounds off peaks so the loop can sit loud without clipping.
        private static float[] Finish(float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] = 0.9f * (float)System.Math.Tanh(1.1f * d[i]);
            return d;
        }

        private static float Note(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }
}
