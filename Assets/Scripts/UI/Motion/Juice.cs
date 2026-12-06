using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace LoseJack.UI
{
    /// <summary>A one-shot punch: snaps to the peak scale and tilt, freezes there (the hit-stop), then settles back to rest.</summary>
    [Serializable]
    public class StampMotion
    {
        [Tooltip("Scale on the first frame (x, y).")]
        public Vector2 peak = new(1.3f, 1.3f);

        [Tooltip("Extra tilt on the first frame, in degrees.")]
        public float tilt;

        [Tooltip("Seconds it freezes at the peak.")]
        public float hold;

        [Tooltip("Seconds back to rest.")]
        public float settle = 0.18f;

        public Ease ease = Ease.OutBack;

        public StampMotion() { }

        public StampMotion(float peak, float tilt, float hold, float settle, Ease ease) : this(new Vector2(peak, peak), tilt, hold, settle, ease) { }

        public StampMotion(Vector2 peak, float tilt, float hold, float settle, Ease ease)
        {
            this.peak = peak;
            this.tilt = tilt;
            this.hold = hold;
            this.settle = settle;
            this.ease = ease;
        }
    }

    /// <summary>A fast wobble that dies out (like Balatro's cards): scale and tilt on decaying sine waves.</summary>
    [Serializable]
    public class WobbleMotion
    {
        [Tooltip("Scale swing at the start (0.06 = 6%).")]
        public float scale = 0.06f;

        [Tooltip("Tilt swing at the start, in degrees.")]
        public float degrees = 1.5f;

        public float duration = 0.35f;

        public WobbleMotion() { }

        public WobbleMotion(float scale, float degrees, float duration)
        {
            this.scale = scale;
            this.degrees = degrees;
            this.duration = duration;
        }
    }

    /// <summary>An offset that goes out and comes back: a recoil, a nudge, a red shadow lagging behind its label.</summary>
    [Serializable]
    public class KickMotion
    {
        [Tooltip("Pixels (x, y).")]
        public Vector2 offset = new(10f, 0f);

        [Tooltip("Seconds before it starts.")]
        public float delay;

        [Tooltip("Seconds out (OutQuad).")]
        public float outSeconds = 0.05f;

        [Tooltip("Seconds back (OutCubic).")]
        public float backSeconds = 0.15f;

        public KickMotion() { }

        public KickMotion(Vector2 offset, float delay, float outSeconds, float backSeconds)
        {
            this.offset = offset;
            this.delay = delay;
            this.outSeconds = outSeconds;
            this.backSeconds = backSeconds;
        }
    }

    /// <summary>A trauma shake: events add trauma (0..1), the shake is trauma squared times the max, and trauma fades linearly.</summary>
    [Serializable]
    public class ShakeMotion
    {
        [Tooltip("Pixels at full trauma.")]
        public float maxOffset = 16f;

        [Tooltip("Degrees at full trauma.")]
        public float maxDegrees = 0.8f;

        [Tooltip("How fast the shake wanders (Hz).")]
        public float frequency = 15f;

        [Tooltip("Trauma lost per second (1.8 = a full shake lasts about 0.55s).")]
        public float decay = 1.8f;

        public ShakeMotion() { }

        public ShakeMotion(float maxOffset, float maxDegrees, float frequency, float decay)
        {
            this.maxOffset = maxOffset;
            this.maxDegrees = maxDegrees;
            this.frequency = frequency;
            this.decay = decay;
        }
    }

    /// <summary>A slow idle loop: offset and tilt on one sine wave, scale on another, so it never stands still.</summary>
    [Serializable]
    public class BreatheMotion
    {
        [Tooltip("Pixels each way (x, y).")]
        public Vector2 offset;

        [Tooltip("Degrees each way.")]
        public float degrees;

        [Tooltip("Scale each way (0.02 = 2%).")]
        public float scale;

        [Tooltip("Seconds per full loop. Give each element its own, so they never move in step.")]
        public float period = 3f;

        [Tooltip("Where in the loop it starts (0..1).")]
        [Range(0f, 1f)] public float phase;
    }

    /// <summary>
    /// Reactive motion of one element, added on top of its rest pose: Stamp, Wobble, Kick, a trauma Shake,
    /// a stepped Tremble and an idle Breathe, all summed every frame so they never fight each other.
    /// A Juice owns the element's translate, rotate and scale: don't tween those elsewhere. Call Tick every frame.
    /// Shake and Tremble do nothing while TransitionScreen.ReducedMotion is on.
    /// </summary>
    public class Juice
    {
        private readonly VisualElement element;
        private readonly float restTilt, seed;
        private StampMotion stamp;
        private WobbleMotion wobble;
        private KickMotion kick;
        private ShakeMotion shake;
        private BreatheMotion breathe;
        private float stampStart, wobbleStart, kickStart, kickSign, trauma;
        private float trembleAmount, trembleStep, nextTremble;
        private Vector2 trembleOffset;
        private bool atRest = true;

        /// <param name="pivot">Pivot of scale and tilt, in pixels inside the element. Null: its center.</param>
        public Juice(VisualElement element, Vector2? pivot = null)
        {
            this.element = element;
            restTilt = element.resolvedStyle.rotate.angle.ToDegrees();
            seed = Random.value * 100f;
            if (pivot.HasValue) element.style.transformOrigin = new TransformOrigin(pivot.Value.x, pivot.Value.y);
        }

        public void Stamp(StampMotion motion)
        {
            stamp = motion;
            stampStart = Time.unscaledTime;
        }

        public void Wobble(WobbleMotion motion)
        {
            wobble = motion;
            wobbleStart = Time.unscaledTime;
        }

        /// <param name="sign">-1 kicks the other way.</param>
        public void Kick(KickMotion motion, float sign = 1f)
        {
            kick = motion;
            kickSign = sign;
            kickStart = Time.unscaledTime + motion.delay;
        }

        /// <summary>Adds trauma (0..1); the shake fades on its own.</summary>
        public void Shake(float amount, ShakeMotion motion)
        {
            shake = motion;
            trauma = Mathf.Clamp01(trauma + amount);
        }

        /// <summary>A constant jitter: a new random offset of up to this many pixels every step seconds. 0 stops it.</summary>
        public void Tremble(float pixels, float step)
        {
            trembleAmount = pixels;
            trembleStep = step;
            if (pixels <= 0f) trembleOffset = Vector2.zero;
        }

        /// <summary>Starts an idle loop (null stops it).</summary>
        public void Breathe(BreatheMotion motion) => breathe = motion;

        /// <summary>Stops everything and puts the element back at rest.</summary>
        public void Reset()
        {
            stamp = null;
            wobble = null;
            kick = null;
            breathe = null;
            trauma = 0f;
            Tremble(0f, 0f);
            Write(Vector2.one, 0f, Vector2.zero);
            atRest = true;
        }

        /// <summary>The wobble's scale change (0 = none) at t seconds in; also used by the cards.</summary>
        public static float WobbleScale(WobbleMotion m, float t) =>
            t < 0f || t >= m.duration ? 0f : m.scale * Mathf.Sin(50.8f * t) * Mathf.Pow(1f - t / m.duration, 3f);

        private static float WobbleDegrees(WobbleMotion m, float t) =>
            t < 0f || t >= m.duration ? 0f : m.degrees * Mathf.Sin(40.8f * t) * Mathf.Pow(1f - t / m.duration, 2f);

        public void Tick()
        {
            float now = Time.unscaledTime;
            bool reduced = TransitionScreen.ReducedMotion;
            Vector2 scale = Vector2.one, offset = Vector2.zero;
            float degrees = 0f;
            bool moving = false;

            if (stamp != null)
            {
                float t = now - stampStart;
                if (t >= stamp.hold + stamp.settle) stamp = null;
                else
                {
                    float p = t <= stamp.hold ? 0f : Easing.Evaluate((t - stamp.hold) / stamp.settle, stamp.ease);
                    scale = Vector2.LerpUnclamped(stamp.peak, Vector2.one, p);
                    degrees += Mathf.LerpUnclamped(stamp.tilt, 0f, p);
                    moving = true;
                }
            }

            if (wobble != null)
            {
                float t = now - wobbleStart;
                if (t >= wobble.duration) wobble = null;
                else
                {
                    scale *= 1f + WobbleScale(wobble, t);
                    degrees += WobbleDegrees(wobble, t);
                    moving = true;
                }
            }

            if (kick != null)
            {
                float t = now - kickStart;
                if (t >= kick.outSeconds + kick.backSeconds) kick = null;
                else if (t >= 0f)
                {
                    float p = t < kick.outSeconds
                        ? Easing.Evaluate(t / kick.outSeconds, Ease.OutQuad)
                        : 1f - Easing.Evaluate((t - kick.outSeconds) / kick.backSeconds, Ease.OutCubic);
                    offset += kick.offset * (kickSign * p);
                    moving = true;
                }
            }

            if (trauma > 0f && shake != null)
            {
                trauma = Mathf.Max(0f, trauma - shake.decay * Time.unscaledDeltaTime);
                if (!reduced)
                {
                    float a = trauma * trauma, n = now * shake.frequency;
                    offset += shake.maxOffset * a * new Vector2(Noise(0f, n), Noise(10f, n));
                    degrees += shake.maxDegrees * a * Noise(20f, n);
                }
                moving = true;
            }

            if (trembleAmount > 0f && !reduced)
            {
                if (now >= nextTremble)
                {
                    trembleOffset = Random.insideUnitCircle * trembleAmount;
                    nextTremble = now + trembleStep;
                }
                offset += trembleOffset;
                moving = true;
            }

            if (breathe != null && breathe.period > 0f)
            {
                float angle = (now / breathe.period + breathe.phase) * 2f * Mathf.PI;
                float wave = Mathf.Sin(angle);
                offset += breathe.offset * wave;
                degrees += breathe.degrees * wave;
                scale *= 1f + breathe.scale * Mathf.Cos(angle);
                moving = true;
            }

            if (!moving && atRest) return; // nothing to write
            Write(scale, degrees, offset);
            atRest = !moving;
        }

        private float Noise(float lane, float n) => Mathf.PerlinNoise(seed + lane, n) * 2f - 1f;

        private void Write(Vector2 scale, float degrees, Vector2 offset)
        {
            element.style.scale = new Scale(scale);
            element.style.rotate = new Rotate(new Angle(restTilt + degrees, AngleUnit.Degree));
            element.style.translate = new Translate(offset.x, offset.y);
        }
    }
}
