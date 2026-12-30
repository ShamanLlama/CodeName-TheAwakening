using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awakening.UI
{
    /// <summary>Sound effects synthesised at startup, so the game ships without audio files. Port of godot/ui/sfx.gd.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        const float Tau = Mathf.PI * 2;

        public float Volume = 0.4f;
        public bool Muted;

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> _players = new List<AudioSource>();

        void Awake()
        {
            // Start-up only. Deterministic filtered noise and damped resonances give desk keys,
            // index cards and wax presses physical texture without shipping audio files.
            var random = new System.Random(1908);
            float NextNoise() => (float)random.NextDouble() * 2f - 1f;

            // Brass/wood desk key: crisp mechanical contact transient over a short damped click.
            float clickLp = 0f, clickHp = 0f;
            _clips["click"] = Render("click", 0.055f, t =>
            {
                float s = NextNoise();
                clickLp += 0.42f * (s - clickLp);
                clickHp += 0.12f * (clickLp - clickHp);
                float tick = (clickLp - clickHp) * 0.58f * Mathf.Exp(-t * 210f);
                float body = (Mathf.Sin(Tau * 340f * t) * 0.22f
                    + Mathf.Sin(Tau * 1180f * t) * 0.14f
                    + Mathf.Sin(Tau * 2450f * t) * 0.08f) * Mathf.Exp(-t * 145f);
                return (tick + body) * Mathf.Min(1f, t * 1400f);
            });

            float paperLp = 0f;
            _clips["paper"] = Render("paper", .18f, t =>
            {
                float sample = NextNoise();
                paperLp += .32f * (sample - paperLp);
                return (sample - paperLp) * .13f * Mathf.Sin(t * Mathf.PI / .18f) * (.7f + .3f * Mathf.Sin(64 * t));
            });

            // Stiff index card flick: dry high-passed paper snap with a faint folder thud.
            float tabLp = 0f;
            _clips["tab"] = Render("tab", 0.075f, t =>
            {
                float s = NextNoise();
                tabLp += 0.24f * (s - tabLp);
                float rustle = (s - tabLp) * 0.24f * Mathf.Sin(Mathf.Min(1f, t / 0.075f) * Mathf.PI) * Mathf.Exp(-t * 32f);
                float flick = (s - tabLp) * 0.34f * Mathf.Exp(-t * 165f);
                float card = Mathf.Sin(Tau * 215f * t) * 0.14f * Mathf.Exp(-t * 120f);
                return (rustle + flick + card) * Mathf.Min(1f, t * 900f);
            });

            // Heavy wax seal on paper: crisp press impact, wooden desk thud, and muted brass ring.
            float sealLp = 0f;
            _clips["seal"] = Render("seal", 0.19f, t =>
            {
                float s = NextNoise();
                sealLp += 0.35f * (s - sealLp);
                float impact = (s - sealLp) * 0.38f * Mathf.Exp(-t * 150f);
                float thud = Mathf.Sin(Tau * (118f - 95f * t) * t) * 0.52f * Mathf.Exp(-t * 34f);
                float brass = (Mathf.Sin(Tau * 410f * t) * 0.18f + Mathf.Sin(Tau * 645f * t) * 0.09f) * Mathf.Exp(-t * 72f);
                return (impact + thud + brass) * Mathf.Min(1f, t * 800f);
            });

            _clips["act"] = Render("act", 0.32f, t =>
                (Mathf.Sin(Tau * 110f * t) * 0.6f + Mathf.Sin(Tau * 165f * t + Mathf.Sin(Tau * 3f * t)) * 0.3f) * Mathf.Exp(-t * 11f) * Mathf.Min(1f, t * 200f));

            // Dull wooden latch refusal: muted double knock without a synthetic pitch sweep.
            float refLp = 0f;
            _clips["refuse"] = Render("refuse", 0.16f, t =>
            {
                float s = NextNoise();
                refLp += 0.14f * (s - refLp);
                float first = Mathf.Exp(-t * 58f);
                float second = t > 0.055f ? Mathf.Exp(-(t - 0.055f) * 48f) * 0.72f : 0f;
                float env = first + second;
                float wood = (refLp * 0.45f + Mathf.Sin(Tau * 158f * t) * 0.30f + Mathf.Sin(Tau * 242f * t) * 0.12f) * env;
                return wood * Mathf.Min(1f, t * 600f);
            });

            // Rite halted: a snapped bronze cord and a deep, sagging tritone toll in D.
            float haltLp = 0f;
            _clips["halt"] = Render("halt", 1.35f, t =>
            {
                float s = NextNoise();
                haltLp += 0.22f * (s - haltLp);
                float snap = (s - haltLp) * 0.42f * Mathf.Exp(-t * 52f)
                    + (Mathf.Sin(Tau * 311.13f * t) * 0.18f + Mathf.Sin(Tau * 466.16f * t) * 0.10f) * Mathf.Exp(-t * 28f);
                float sag = 1f - 0.058f * Mathf.Clamp01(t / 0.55f);
                float toll = (Mathf.Sin(Tau * 73.42f * sag * t) * 0.48f
                    + Mathf.Sin(Tau * 51.91f * sag * t) * 0.30f
                    + Mathf.Sin(Tau * 103.83f * sag * t) * 0.24f
                    + Mathf.Sin(Tau * 155.56f * t) * 0.12f * Mathf.Exp(-t * 4.2f)) * Mathf.Exp(-t * 2.15f);
                float tail = Mathf.Clamp01((1.35f - t) * 4f);
                return (snap + toll) * Mathf.Min(1f, t * 240f) * tail;
            });
            _clips["threat"] = Render("threat", 0.7f, t =>
            {
                float tone = t < 0.28f ? 98f : 87f;
                return Mathf.Sin(Tau * tone * t) * 0.55f * Mathf.Exp(-Mathf.Repeat(t, 0.28f) * 7f) * Mathf.Min(1f, t * 100f);
            });
            // A muffled low strike with a bruised dissonance when a threat lands and takes faithful or plans.
            _clips["loss"] = Render("loss", 0.58f, t =>
            {
                float body = Mathf.Sin(Tau * (76f - 22f * t) * t) * 0.62f * Mathf.Exp(-t * 6.5f);
                float clang = (Mathf.Sin(Tau * 196f * t) * 0.24f + Mathf.Sin(Tau * 207.6f * t) * 0.22f) * Mathf.Exp(-t * 9f);
                return (body + clang) * Mathf.Min(1f, t * 160f);
            });
            _clips["omen"] = Render("omen", 1.1f, t =>
                (Mathf.Sin(Tau * 523f * t) * 0.35f + Mathf.Sin(Tau * 784f * t) * 0.22f + Mathf.Sin(Tau * 1046.5f * t * 1.003f) * 0.12f) * Mathf.Exp(-t * 3.2f) * Mathf.Min(1f, t * 80f));
            _clips["site"] = Render("site", 1.4f, t =>
                (Mathf.Sin(Tau * 65.4f * t) * 0.5f + Mathf.Sin(Tau * 98f * t) * 0.35f + Mathf.Sin(Tau * 130.8f * t) * 0.2f) * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t * 30f));
            // Deep bronze toll and rising abyssal fifth in D when the final rite begins.
            _clips["rite"] = Render("rite", 1.85f, t =>
            {
                float tail = Mathf.Clamp01((1.85f - t) * 4f);
                float strike = (Mathf.Sin(Tau * 146.83f * t) * 0.34f + Mathf.Sin(Tau * 220f * t) * 0.20f
                    + Mathf.Sin(Tau * 311.13f * t) * 0.09f) * Mathf.Exp(-t * 3.8f) * Mathf.Min(1f, t * 140f);
                float swell = Mathf.Min(1f, t * 3.2f) * Mathf.Exp(-Mathf.Max(0f, t - 0.35f) * 1.45f);
                float shimmer = 1f + 0.002f * Mathf.Sin(Tau * 1.4f * t);
                float deep = (Mathf.Sin(Tau * 73.42f * t) * 0.44f
                    + Mathf.Sin(Tau * 110f * t * shimmer) * 0.28f
                    + Mathf.Sin(Tau * 146.83f * t) * 0.16f * Mathf.Clamp01((t - 0.15f) * 2.5f)) * swell;
                return (strike + deep) * tail;
            });
            // Rising deep fifth and open octave swell for awakening, distinct from defeat's bleak low toll.
            _clips["won"] = Render("won", 2.8f, t =>
            {
                float swell = Mathf.Min(1f, t * 2.2f) * Mathf.Exp(-Mathf.Max(0f, t - 0.55f) * 1.05f);
                float shimmer = 1f + 0.0025f * Mathf.Sin(Tau * 1.2f * t);
                float chord = Mathf.Sin(Tau * 65.4f * t) * 0.42f
                    + Mathf.Sin(Tau * 98f * t) * 0.30f
                    + Mathf.Sin(Tau * 130.8f * t * shimmer) * 0.22f
                    + Mathf.Sin(Tau * 196f * t) * 0.16f * Mathf.Clamp01((t - 0.25f) * 2f)
                    + Mathf.Sin(Tau * 261.6f * t * shimmer) * 0.10f * Mathf.Clamp01((t - 0.5f) * 1.6f);
                return chord * swell;
            });
            _clips["end"] = Render("end", 2.6f, t =>
                (Mathf.Sin(Tau * 55f * t) * 0.6f + Mathf.Sin(Tau * 82.4f * t * (1f + 0.002f * Mathf.Sin(Tau * 0.7f * t))) * 0.4f) * Mathf.Exp(-t * 1.1f) * Mathf.Min(1f, t * 8f));
            for (int i = 0; i < 4; i++)
            {
                var player = gameObject.AddComponent<AudioSource>();
                player.playOnAwake = false;
                _players.Add(player);
            }
        }

        public void Play(string sound)
        {
            if (Muted || Volume <= 0 || !_clips.TryGetValue(sound, out AudioClip clip)) return;
            foreach (AudioSource player in _players)
            {
                if (player.isPlaying) continue;
                player.volume = Volume;
                player.PlayOneShot(clip);
                return;
            }
            _players[0].Stop();
            _players[0].volume = Volume;
            _players[0].PlayOneShot(clip);
        }

        static AudioClip Render(string name, float seconds, Func<float, float> wave)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
            AudioClip clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
