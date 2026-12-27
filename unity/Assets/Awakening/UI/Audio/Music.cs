using System;
using System.Collections;
using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;

namespace Awakening.UI
{
    /// <summary>
    /// Adaptive score synthesised at startup, so the game still ships without audio files. Port of
    /// the Web Audio sketch in prototypes/awakening-score (2026-12-17). Unity's WebGL player has no
    /// audio filters, OnAudioFilterRead or mixer effects, so every timbre is rendered into clips
    /// here and the score only moves volumes and pitch at run time: Awareness crossfades a dark and
    /// a bright drone instead of opening a filter. Alerts duck the music (GDD §06: deadlines and
    /// threats above ambience), and a pending threat adds a heartbeat that quickens as its months run out.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        public const int Rate = 22050;
        const float Tau = Mathf.PI * 2;
        /// <summary>The score sits under the effects at the same volume setting.</summary>
        const float Under = 0.85f;

        /// <summary>RMS every loop is rendered at, so mix levels mean the same across layers.</summary>
        const float Bed = 0.25f;

        public float Volume = 0.4f;
        public bool Muted;

        /// <summary>Layer levels (0–1) for one moment of the run; pure, so UiChecks can test it.</summary>
        public struct Mix
        {
            public float Sea, DroneDark, DroneBright, Tritone, Harmonium, Box, Clock, Whisper, Rise;
            /// <summary>Harmonium detune swing in cents; Madness warps the reeds.</summary>
            public float Wobble;
            public float ChordSeconds;
            public string[] Progression;
        }

        public static readonly string[] Calm = { "i", "VI", "iv", "V" };
        public static readonly string[] Tense = { "i", "II", "i", "II" };
        public static readonly string[] Aligned = { "i", "II", "c", "II" };

        /// <summary>
        /// phase: "menu" (start screen, placing, ended run), "prep", "align" (stars aligned) or "rite".
        /// awareness and madness are 0–100; month is the run's elapsed month.
        /// </summary>
        public static Mix Levels(string phase, float awareness, float madness, int month)
        {
            bool menu = phase == "menu", align = phase == "align" || phase == "rite";
            float t = menu ? 0 : align ? 1 : Mathf.Clamp01(Mathf.Max(awareness - 40, madness - 40) / 45f);
            float p = phase == "rite" ? 1 : Mathf.Clamp01((month - Balance.PreparationMonths) / (float)Balance.AlignmentMonths);
            float drone = menu ? 0 : align ? 0.7f : 0.2f + 0.45f * t;
            float bright = Mathf.Clamp01((awareness * 11f + (align ? 400 : 0) - 40) / 1200f);
            return new Mix
            {
                Sea = menu ? 0.5f : align ? 0.22f : 0.42f * (1 - 0.45f * t),
                DroneDark = drone * (1 - bright),
                DroneBright = drone * bright,
                Tritone = menu ? 0 : Mathf.Clamp01(Mathf.Clamp01((madness - 50) / 50f) * 0.9f + (align ? 0.4f : 0)),
                Harmonium = menu ? 0.55f : align ? 0.32f : 0.5f - 0.15f * t,
                Box = menu ? 0.6f : align ? 0 : 0.5f * (1 - t),
                Clock = menu ? 0 : align ? 0.9f : 0.12f + 0.55f * Mathf.Pow(Mathf.Clamp01(month / (float)Balance.PreparationMonths), 4),
                Whisper = menu ? 0 : Mathf.Clamp01(Mathf.Clamp01((madness - 35) / 65f) * 0.9f + (align ? 0.25f : 0)),
                Rise = align ? 0.12f + 0.6f * p : 0,
                Wobble = menu ? 0 : madness * 0.35f + (align ? 12 : 0),
                ChordSeconds = menu ? 9 : align ? 4 : t < 0.5f ? 7 : 5,
                Progression = menu || t < 0.5f && !align ? Calm : align ? Aligned : Tense,
            };
        }

        /// <summary>Seconds between heartbeats with this many months left on the nearest threat.</summary>
        public static float Heartbeat(int monthsLeft) => 0.45f + 0.5f * Mathf.Clamp01(monthsLeft / (float)Balance.ThreatGraceMonths);

        static readonly Dictionary<string, int[]> Chords = new Dictionary<string, int[]>
        {
            ["i"] = new[] { 50, 57, 62, 65 }, ["VI"] = new[] { 46, 58, 62, 65 }, ["iv"] = new[] { 43, 58, 62, 67 },
            ["V"] = new[] { 45, 57, 61, 64 }, ["II"] = new[] { 51, 58, 63, 67 }, ["c"] = new[] { 50, 51, 57, 62 },
        };
        static readonly int[] BoxNotes = { 74, 77, 79, 81, 84, 86 };

        public bool Ready { get; private set; }
        /// <summary>Real seconds spent synthesising, and the longest single frame of it (UiChecks reports both).</summary>
        public float RenderSeconds { get; private set; }
        public float RenderLongestFrame { get; private set; }
        internal readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        AudioSource _sea, _dark, _bright, _tritone, _rise, _bell, _clock, _alert;
        readonly AudioSource[] _harm = new AudioSource[2];
        readonly float[] _harmEnv = new float[2];
        readonly AudioSource[] _box = new AudioSource[2];
        readonly AudioSource[] _whisper = new AudioSource[2];
        Mix _target, _now;
        int _harmLive, _chordIndex, _boxNext, _whisperNext;
        float _nextChord, _nextBox, _nextWhisper, _nextTick, _nextBeat, _duck = 1, _duckHold;
        bool _tock;
        float _madness;
        int _lastMonth = -1;
        string _lastPhase = "";
        readonly HashSet<string> _threats = new HashSet<string>();

        void Awake()
        {
            _target = _now = Levels("menu", 0, 0, 0);
            StartCoroutine(RenderAll());
        }

        AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = 0;
            return source;
        }

        /// <summary>One layer per frame, so the start screen never stalls on synthesis.</summary>
        IEnumerator RenderAll()
        {
            var jobs = new List<(string, Func<float[]>)>
            {
                ("sea", Sea), ("drone_dark", () => Drone(250)), ("drone_bright", () => Drone(1400)), ("tritone", Tritone),
                ("rise", Rise), ("bell", Bell), ("tick", () => Tick(2600)), ("tock", () => Tick(1900)), ("thump", Thump), ("hit", Hit),
            };
            foreach (var chord in Chords) jobs.Add(("chord_" + chord.Key, () => Chord(chord.Value)));
            for (int i = 0; i < BoxNotes.Length; i++) { int n = BoxNotes[i]; jobs.Add(("box_" + i, () => Pluck(Midi(n)))); }
            for (int i = 0; i < 8; i++) jobs.Add(("whisper_" + i, Whisper));
            foreach ((string name, Func<float[]> render) in jobs)
            {
                float started = Time.realtimeSinceStartup;
                float[] data = render();
                AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                Clips[name] = clip;
                float spent = Time.realtimeSinceStartup - started;
                RenderSeconds += spent;
                RenderLongestFrame = Mathf.Max(RenderLongestFrame, spent);
                yield return null;
            }
            _sea = Loop("sea"); _dark = Loop("drone_dark"); _bright = Loop("drone_bright"); _tritone = Loop("tritone"); _rise = Loop("rise");
            for (int i = 0; i < 2; i++) { _harm[i] = Source(true); _box[i] = Source(false); _whisper[i] = Source(false); }
            _bell = Source(false); _clock = Source(false); _alert = Source(false);
            foreach (AudioSource s in new[] { _sea, _dark, _bright, _tritone, _rise }) s.Play();
            _nextChord = Time.unscaledTime;
            Ready = true;
        }

        AudioSource Loop(string clip)
        {
            AudioSource source = Source(true);
            source.clip = Clips[clip];
            return source;
        }

        // --- Following the run ------------------------------------------------------------------

        /// <summary>
        /// Called every frame with the run (null on the start screen). clockRunning is true while
        /// months pass. A threat that vanishes as a month passes landed unanswered: it gets the hit.
        /// </summary>
        public void Follow(GameState s, bool inGame, bool clockRunning)
        {
            string phase = s == null || !inGame || !GameEngine.IsActive(s) ? "menu"
                : s.Status == "awakening" ? "rite" : s.Status == "alignment" ? "align" : "prep";
            float madness = 0;
            int nearest = -1;
            var threats = new HashSet<string>();
            if (phase != "menu")
                foreach (string id in GameData.RegionIds)
                {
                    RegionState r = s.Regions[id];
                    madness = Mathf.Max(madness, (float)r.Madness);
                    if (r.Threat == null) continue;
                    threats.Add(id);
                    int left = Math.Max(0, r.Threat.DueMonth - s.ElapsedMonths);
                    nearest = nearest < 0 ? left : Math.Min(nearest, left);
                }
            int month = s?.ElapsedMonths ?? 0;
            _madness = madness;
            _target = Levels(phase, phase == "menu" ? 0 : (float)s.Awareness, madness, month);
            if (!Ready) return;

            bool monthPassed = phase != "menu" && _lastMonth >= 0 && month > _lastMonth;
            foreach (string id in _threats)
                if (!threats.Contains(id) && monthPassed) { Play(_alert, "hit", 1f); Duck(); break; }
            foreach (string id in threats)
                if (!_threats.Contains(id)) { Duck(); break; }
            _threats.Clear();
            _threats.UnionWith(threats);

            if (monthPassed && month % 12 == 0 && phase == "prep") Play(_bell, "bell", 0.8f);
            if (monthPassed && month % 6 == 0 && phase != "prep") Play(_bell, "bell", 0.6f, 0.749f);
            if (phase != _lastPhase && (phase == "align" || phase == "rite")) Play(_bell, "bell", 1f, 0.5f);
            _lastMonth = phase == "menu" ? -1 : month;
            _lastPhase = phase;

            float now = Time.unscaledTime;
            if (clockRunning && s.Speed > 0)
            {
                float half = (float)Balance.SecondsPerMonth / s.Speed / 2f;
                if (_nextTick < now - half) _nextTick = now;
                if (now >= _nextTick) { _tock = !_tock; Play(_clock, _tock ? "tock" : "tick", 1f); _nextTick += half; }
            }
            if (nearest >= 0)
            {
                if (_nextBeat < now - 1) _nextBeat = now;
                if (now >= _nextBeat)
                {
                    Play(_alert, "thump", 0.7f);
                    StartCoroutine(Later(0.16f, () => Play(_alert, "thump", 0.45f)));
                    _nextBeat += Heartbeat(nearest);
                }
            }
        }

        /// <summary>An alert sounded: the score steps back about 10 dB and returns over three seconds.</summary>
        public void Duck()
        {
            _duck = 0.3f;
            _duckHold = 2.2f;
        }

        void Update()
        {
            if (!Ready) return;
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            float k = 1 - Mathf.Exp(-dt / 0.8f);
            _now.Sea += (_target.Sea - _now.Sea) * k;
            _now.DroneDark += (_target.DroneDark - _now.DroneDark) * k;
            _now.DroneBright += (_target.DroneBright - _now.DroneBright) * k;
            _now.Tritone += (_target.Tritone - _now.Tritone) * k;
            _now.Harmonium += (_target.Harmonium - _now.Harmonium) * k;
            _now.Box += (_target.Box - _now.Box) * k;
            _now.Clock += (_target.Clock - _now.Clock) * k;
            _now.Whisper += (_target.Whisper - _now.Whisper) * k;
            _now.Rise += (_target.Rise - _now.Rise) * k;
            _now.Wobble += (_target.Wobble - _now.Wobble) * k;
            if (_duckHold > 0) _duckHold -= dt;
            else _duck += (1 - _duck) * k;

            float master = Muted ? 0 : Volume * Under;
            float bed = master * _duck;
            _sea.volume = bed * _now.Sea * 0.8f;
            _dark.volume = bed * _now.DroneDark;
            _bright.volume = bed * _now.DroneBright;
            _tritone.volume = bed * _now.Tritone * Mathf.Max(_now.DroneDark + _now.DroneBright, 0.3f) * 0.6f;
            _rise.volume = bed * _now.Rise;
            _clock.volume = bed * _now.Clock * 0.5f;
            _bell.volume = bed * 0.7f;
            _alert.volume = master;
            foreach (AudioSource w in _whisper) w.volume = bed * _now.Whisper * 0.6f;
            foreach (AudioSource b in _box) b.volume = bed * _now.Box * 0.5f;

            if (now >= _nextChord)
            {
                string[] prog = _target.Progression;
                _harmLive = 1 - _harmLive;
                _harm[_harmLive].clip = Clips["chord_" + prog[_chordIndex++ % prog.Length]];
                _harm[_harmLive].Play();
                _harmEnv[_harmLive] = 0;
                _nextChord = now + _target.ChordSeconds;
            }
            float swing = Mathf.Pow(2, _now.Wobble * Mathf.Sin(Tau * 0.31f * now) / 1200f);
            for (int i = 0; i < 2; i++)
            {
                _harmEnv[i] = i == _harmLive ? Mathf.Min(1, _harmEnv[i] + dt / 1.2f) : Mathf.Max(0, _harmEnv[i] - dt / 2f);
                _harm[i].volume = bed * _now.Harmonium * _harmEnv[i] * 0.55f;
                _harm[i].pitch = swing;
                if (_harmEnv[i] <= 0 && i != _harmLive && _harm[i].isPlaying) _harm[i].Stop();
            }

            if (now >= _nextBox)
            {
                if (_now.Box > 0.02f && UnityEngine.Random.value < 0.8f)
                {
                    AudioSource box = _box[_boxNext++ % 2];
                    box.pitch = Mathf.Pow(2, UnityEngine.Random.Range(-1f, 1f) * _madness * 0.6f / 1200f);
                    box.PlayOneShot(Clips["box_" + UnityEngine.Random.Range(0, BoxNotes.Length)]);
                }
                _nextBox = now + UnityEngine.Random.Range(1.1f, 2.7f);
            }
            if (now >= _nextWhisper)
            {
                if (_now.Whisper > 0.02f)
                {
                    AudioSource w = _whisper[_whisperNext++ % 2];
                    w.panStereo = UnityEngine.Random.Range(-0.8f, 0.8f);
                    w.PlayOneShot(Clips["whisper_" + UnityEngine.Random.Range(0, 8)]);
                }
                _nextWhisper = now + UnityEngine.Random.Range(0.12f, 0.47f);
            }
        }

        void Play(AudioSource source, string clip, float gain, float pitch = 1)
        {
            if (!Ready || Muted) return;
            source.pitch = pitch;
            source.PlayOneShot(Clips[clip], gain);
        }

        static IEnumerator Later(float seconds, Action then)
        {
            yield return new WaitForSecondsRealtime(seconds);
            then();
        }

        // --- Synthesis ----------------------------------------------------------------------

        static float Midi(int note) => 440f * Mathf.Pow(2, (note - 69) / 12f);

        /// <summary>A frequency rounded to whole cycles in the loop, so the clip repeats without a click.</summary>
        static float Fit(float hz, float loopSeconds) => Mathf.Max(1, Mathf.Round(hz * loopSeconds)) / loopSeconds;

        const int TableSize = 2048;
        static readonly float[] SineTable = Table(i => Mathf.Sin(Tau * i / TableSize));

        static float[] Table(Func<int, float> at)
        {
            var table = new float[TableSize];
            for (int i = 0; i < TableSize; i++) table[i] = at(i);
            return table;
        }

        /// <summary>One cycle of a band-limited saw, softened above cutoff like a reed through felt.</summary>
        static float[] SawTable(float hz, float cutoff)
        {
            var table = new float[TableSize];
            for (int n = 1; n * hz < Mathf.Min(cutoff * 3, Rate / 2.2f); n++)
            {
                float w = 1f / n / (1 + Mathf.Pow(n * hz / cutoff, 2));
                for (int i = 0; i < TableSize; i++) table[i] += w * Mathf.Sin(Tau * n * i / TableSize);
            }
            return table;
        }

        static void AddTone(float[] buffer, float[] table, float hz, float gain)
        {
            double phase = 0, step = hz * TableSize / (double)Rate;
            for (int i = 0; i < buffer.Length; i++)
            {
                int a = (int)phase;
                float f = (float)(phase - a);
                buffer[i] += gain * (table[a] + (table[(a + 1) % TableSize] - table[a]) * f);
                phase += step;
                if (phase >= TableSize) phase -= TableSize;
            }
        }

        /// <summary>Scales a loop to a common loudness so the mix levels mean the same across layers.</summary>
        static float[] Loudness(float[] data, float rms)
        {
            double sum = 0;
            float peak = 0;
            foreach (float v in data) { sum += v * v; peak = Mathf.Max(peak, Mathf.Abs(v)); }
            float gain = (float)(rms / Math.Sqrt(sum / data.Length + 1e-12));
            if (peak * gain > 0.95f) gain = 0.95f / peak;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
            return data;
        }

        static float[] Peak(float[] data, float peak)
        {
            float max = 1e-6f;
            foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= peak / max;
            return data;
        }

        /// <summary>Renders seconds plus a tail and folds the tail over the start, so noise loops seamlessly.</summary>
        static float[] Seamless(float seconds, float fade, Func<int, float> sample)
        {
            int n = Mathf.RoundToInt(seconds * Rate), f = Mathf.RoundToInt(fade * Rate);
            var all = new float[n + f];
            for (int i = 0; i < all.Length; i++) all[i] = sample(i);
            var loop = new float[n];
            Array.Copy(all, loop, n);
            for (int i = 0; i < f; i++)
            {
                float x = i / (float)f;
                loop[i] = loop[i] * x + all[n + i] * (1 - x);
            }
            return loop;
        }

        static float Noise() => UnityEngine.Random.value * 2 - 1;

        static float OnePole(float cutoff) => 1 - Mathf.Exp(-Tau * cutoff / Rate);

        internal static float[] Sea()
        {
            const float loop = 16;
            float a = OnePole(420), lp1 = 0, lp2 = 0, hp = 0, ah = OnePole(3500);
            return Loudness(Seamless(loop, 1.5f, i =>
            {
                float x = Noise();
                lp1 += a * (x - lp1);
                lp2 += a * (lp1 - lp2);
                hp += ah * (x - hp);
                float swell = 0.55f + 0.4f * Mathf.Sin(Tau * i / (loop * Rate));
                return (lp2 + (x - hp) * 0.035f) * swell;
            }), Bed);
        }

        internal static float[] Drone(float cutoff)
        {
            const float loop = 8;
            var data = new float[(int)(loop * Rate)];
            float d2 = Midi(38);
            AddTone(data, SawTable(d2, cutoff), Fit(d2 * Mathf.Pow(2, -7 / 1200f), loop), 0.18f);
            AddTone(data, SawTable(d2, cutoff), Fit(d2 * Mathf.Pow(2, 7 / 1200f), loop), 0.18f);
            AddTone(data, SineTable, Fit(Midi(26), loop), 0.5f);
            return Loudness(data, Bed);
        }

        internal static float[] Tritone()
        {
            const float loop = 8;
            var data = new float[(int)(loop * Rate)];
            AddTone(data, SawTable(Midi(44), 600), Fit(Midi(44), loop), 1);
            return Loudness(data, Bed);
        }

        internal static float[] Chord(int[] notes)
        {
            const float loop = 4;
            var data = new float[(int)(loop * Rate)];
            foreach (int n in notes)
                foreach (int cents in new[] { -5, 5 })
                {
                    float hz = Midi(n) * Mathf.Pow(2, cents / 1200f);
                    AddTone(data, SawTable(hz, 1700), Fit(hz, loop), 0.045f);
                }
            return Loudness(data, Bed);
        }

        /// <summary>A Shepard tone: six sines an octave apart that rise forever, loudest in the middle.</summary>
        internal static float[] Rise()
        {
            const float loop = 22;
            var phases = new double[6];
            var steps = new double[6];
            var gains = new float[6];
            return Loudness(Seamless(loop, 0.5f, i =>
            {
                // Pitch and loudness move slowly: refresh them every 32 samples, not every sample.
                if (i % 32 == 0)
                    for (int v = 0; v < 6; v++)
                    {
                        float x = (v + i / (loop * Rate)) / 6f;
                        steps[v] = 55.0 * Math.Pow(2, x * 6) * TableSize / Rate;
                        gains[v] = Mathf.Exp(-Mathf.Pow((x - 0.5f) / 0.18f, 2));
                    }
                float sum = 0;
                for (int v = 0; v < 6; v++)
                {
                    phases[v] += steps[v];
                    if (phases[v] >= TableSize) phases[v] -= TableSize;
                    sum += SineTable[(int)phases[v]] * gains[v];
                }
                return sum;
            }), Bed);
        }

        static float[] Shot(float seconds, Func<float, float> wave)
        {
            var data = new float[Mathf.CeilToInt(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)Rate);
            return data;
        }

        internal static float[] Pluck(float hz) => Peak(Shot(2f, t =>
            Mathf.Sin(Tau * hz * t) * Mathf.Exp(-t * 2.9f)
            + Mathf.Sin(Tau * hz * 3.01f * t) * 0.18f * Mathf.Exp(-t * 5f)
            + Mathf.Sin(Tau * hz * 5.4f * t) * 0.05f * Mathf.Exp(-t * 6.7f)), 0.5f);

        internal static float[] Bell()
        {
            float f = Midi(50);
            float[][] partials = { new[] { .5f, .5f, 6 }, new[] { 1f, 1, 5 }, new[] { 1.19f, .5f, 3.5f }, new[] { 1.5f, .4f, 3 }, new[] { 2f, .35f, 2.5f }, new[] { 2.74f, .2f, 2 }, new[] { 3f, .15f, 1.6f }, new[] { 4.07f, .1f, 1.2f } };
            return Peak(Shot(6f, t =>
            {
                float sum = 0;
                foreach (float[] p in partials) sum += Mathf.Sin(Tau * f * p[0] * t) * p[1] * Mathf.Exp(-t * 6.9f / p[2]) * Mathf.Min(1, t * 200);
                return sum;
            }), 0.6f);
        }

        internal static float[] Tick(float hz) => Peak(Shot(0.06f, t => Mathf.Sin(Tau * hz * t) * (0.6f + 0.4f * Noise()) * Mathf.Exp(-t * 150f)), 0.5f);

        internal static float[] Thump() => Peak(Shot(0.32f, t =>
        {
            float hz = 70f * Mathf.Pow(38f / 70f, Mathf.Min(1, t / 0.18f));
            return Mathf.Sin(Tau * hz * t) * Mathf.Min(1, t * 100) * Mathf.Exp(-t * 23f);
        }), 0.9f);

        internal static float[] Hit()
        {
            float lp = 0, a = OnePole(260);
            float[] thump = Thump();
            return Peak(Shot(1.7f, t =>
            {
                int i = (int)(t * Rate), j = i - (int)(0.09f * Rate);
                lp += a * (Noise() - lp);
                return lp * 4f * Mathf.Exp(-t * 4.3f) + (i < thump.Length ? thump[i] : 0) + (j >= 0 && j < thump.Length ? thump[j] * 0.7f : 0);
            }), 0.9f);
        }

        /// <summary>A syllable without a word: noise through a two-pole resonance that glides between formants.</summary>
        internal static float[] Whisper()
        {
            float[] formants = { 380, 650, 900, 1250, 1800, 2500 };
            float from = formants[UnityEngine.Random.Range(0, 6)], to = formants[UnityEngine.Random.Range(0, 6)];
            float seconds = UnityEngine.Random.Range(0.08f, 0.26f);
            float y1 = 0, y2 = 0;
            const float q = 10;
            return Peak(Shot(seconds, t =>
            {
                float hz = Mathf.Lerp(from, to, Mathf.Clamp01(t / 0.15f));
                float w = Tau * hz / Rate, r = 1 - w / (2 * q);
                float y = Noise() * (1 - r) + 2 * r * Mathf.Cos(w) * y1 - r * r * y2;
                y2 = y1; y1 = y;
                float env = t < seconds * 0.3f ? t / (seconds * 0.3f) : (seconds - t) / (seconds * 0.7f);
                return y * env;
            }), 0.35f);
        }
    }
}
