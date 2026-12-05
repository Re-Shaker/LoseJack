using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>Ranges and timing of a RandomMover.</summary>
    [Serializable]
    public class RandomMotion
    {
        [Tooltip("Random offset, pixels each way (x, y).")]
        public Vector2 offset;

        [Tooltip("Random rotation, degrees each way, added to the element's own tilt. 0 = no rotation tween.")]
        public float rotation;

        [Tooltip("Random horizontal scale range (min, max).")]
        public Vector2 scaleX = Vector2.one;

        [Tooltip("Random vertical scale range (min, max).")]
        public Vector2 scaleY = Vector2.one;

        [Tooltip("Random seconds per move (min, max). Each element picks its own, so they never move in step.")]
        public Vector2 moveSeconds = new(0.3f, 0.5f);

        public Ease moveEase = Ease.InOutSine;

        [Tooltip("Random seconds it holds still after each move away from rest (min, max). 0 = moves on at once.")]
        public Vector2 holdSeconds;

        [Header("Return to rest")]
        [Tooltip("On: each move out is followed by a move back to rest and a pause, so it never wanders. " +
                 "Off: it keeps easing from one random pose to the next, each move starting where the last ended.")]
        public bool returnToRest;

        [Tooltip("Random seconds of the move back to rest (min, max).")]
        public Vector2 returnSeconds = new(0.4f, 0.6f);

        public Ease returnEase = Ease.InOutSine;

        [Tooltip("Random seconds it rests before the next move out (min, max). Also the wait before the first move.")]
        public Vector2 restSeconds = new(0.8f, 2.4f);
    }

    /// <summary>
    /// Moves one element to random poses (offset, rotation, scale) within a RandomMotion's ranges.
    /// It sets the element's translate, rotate and scale, so don't tween those on the same element.
    /// </summary>
    public class RandomMover
    {
        private readonly VisualElement element;
        private readonly RandomMotion motion;
        private float restTilt; // the element's own tilt (from the UXML), kept under the random rotation
        private bool tiltRead;
        private Pose at = Pose.Rest;
        private bool away;
        private Tween tween;

        public RandomMover(VisualElement element, RandomMotion motion)
        {
            this.element = element;
            this.motion = motion;
        }

        /// <summary>Starts moving from rest. Call once the layout is resolved (it reads the element's own tilt).</summary>
        public void Play()
        {
            if (!tiltRead)
            {
                restTilt = Mathf.DeltaAngle(0f, element.transform.rotation.eulerAngles.z);
                tiltRead = true;
            }
            Stop();
            Next();
        }

        /// <summary>Stops and snaps back to rest.</summary>
        public void Stop()
        {
            tween.Stop();
            at = Pose.Rest;
            away = false;
            Apply(at);
        }

        private void Next()
        {
            RandomMotion m = motion;
            bool toRest = m.returnToRest && away;
            Pose from = at;
            Pose to = toRest ? Pose.Rest : new Pose
            {
                offset = new Vector2(Random.Range(-m.offset.x, m.offset.x), Random.Range(-m.offset.y, m.offset.y)),
                rotation = Random.Range(-m.rotation, m.rotation),
                scale = new Vector2(Random.Range(m.scaleX.x, m.scaleX.y), Random.Range(m.scaleY.x, m.scaleY.y)),
            };
            float seconds = Range(toRest ? m.returnSeconds : m.moveSeconds);
            float delay = Range(m.returnToRest && !away ? m.restSeconds : m.holdSeconds);
            var timing = new TweenSettings(seconds, toRest ? m.returnEase : m.moveEase, startDelay: delay, useUnscaledTime: true);
            tween = Tween.Custom(new TweenSettings<float>(0f, 1f, timing), t => Apply(Pose.Lerp(from, to, t)))
                         .OnComplete(() =>
                         {
                             at = to;
                             away = !toRest;
                             Next();
                         });
        }

        private void Apply(Pose p)
        {
            element.style.scale = new Scale(p.scale);
            if (motion.rotation != 0f && tiltRead) // 0: the element keeps its own tilt untouched
                element.style.rotate = new Rotate(new Angle(restTilt + p.rotation, AngleUnit.Degree));
            element.style.translate = new Translate(p.offset.x, p.offset.y);
        }

        private static float Range(Vector2 minMax) => Random.Range(minMax.x, minMax.y);

        private struct Pose
        {
            public Vector2 scale, offset;
            public float rotation;

            public static readonly Pose Rest = new() { scale = Vector2.one };

            public static Pose Lerp(Pose a, Pose b, float t) => new()
            {
                scale = Vector2.LerpUnclamped(a.scale, b.scale, t),
                offset = Vector2.LerpUnclamped(a.offset, b.offset, t),
                rotation = Mathf.LerpUnclamped(a.rotation, b.rotation, t),
            };
        }
    }
}
