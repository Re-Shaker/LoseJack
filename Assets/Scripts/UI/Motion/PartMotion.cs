using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>What an IdleLoop moves.</summary>
    public enum IdleKind { Rotation, Offset, Scale }

    /// <summary>One part's pose away from rest (offset 0, rotation 0, scale 1, opacity 1) and the timing to reach it.</summary>
    [Serializable]
    public class PartMotion<TPart> where TPart : Enum
    {
        public TPart part;

        [Tooltip("Pivot of scale and rotation, in % of the part (0,0 = top-left, 100,100 = bottom-right). Unused when neither changes.")]
        public Vector2 pivot = new(50f, 50f);

        [Tooltip("Offset in pixels.")]
        public Vector2 offset;

        [Tooltip("Degrees. Keep 0 on a tilted Label: rotating it would erase its Figma tilt.")]
        public float rotation;

        public Vector2 scale = Vector2.one;

        [Range(0f, 1f)] public float opacity = 1f;

        [Tooltip("Timing of offset, rotation and scale.")]
        public TweenSettings move = new(0.15f, Ease.OutBack);

        [Tooltip("Timing of opacity.")]
        public TweenSettings fade = new(0.05f, Ease.Linear);
    }

    /// <summary>One looping idle motion of one part: a smooth back-and-forth between -amount and +amount.</summary>
    [Serializable]
    public class IdleLoop<TPart> where TPart : Enum
    {
        public TPart part;
        public IdleKind kind;

        [Tooltip("Rotation: x = degrees each way. Scale: x = fraction each way (0.006 = 0.6%). Offset: pixels each way (x, y). " +
                 "Use one loop per kind per part (two loops of the same kind on one part fight).")]
        public Vector2 amount;

        [Tooltip("Pivot of rotation and scale, in % of the part's parent. Rotation and Scale loops on the same part share one pivot; Offset ignores it.")]
        public Vector2 pivot = new(50f, 50f);

        [Tooltip("Where in the loop it starts (0..1 of a full back-and-forth). Different phases keep the parts out of sync.")]
        [Range(0f, 1f)] public float phase;

        [Tooltip("Duration = one swing (half a loop). Keep Ease InOutSine, Cycles -1, Yoyo and Use Unscaled Time.")]
        public TweenSettings timing = new(2f, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true);
    }

    /// <summary>Plays PartMotions on UI parts, and builds motion entries. Shared by the dialog box and the menus.</summary>
    public static class UIMotion
    {
        /// <summary>
        /// Plays motions on the parts (indexed by the part enum) as one unscaled-time Sequence.
        /// toPose false: pose to rest (entrances). toPose true: rest to pose (exits).
        /// Only the values that differ from rest are animated.
        /// </summary>
        public static Sequence Play<TPart>(PartMotion<TPart>[] motions, VisualElement[] parts, bool toPose = false) where TPart : Enum
        {
            Sequence sequence = Sequence.Create(useUnscaledTime: true);
            foreach (PartMotion<TPart> m in motions)
            {
                VisualElement e = parts[Convert.ToInt32(m.part)];
                if (e == null) continue;
                if (m.rotation != 0f || m.scale != Vector2.one)
                    e.style.transformOrigin = new TransformOrigin(Length.Percent(m.pivot.x), Length.Percent(m.pivot.y));

                // Entrances snap to the pose first, so delayed parts don't flash at rest for a frame.
                if (m.offset != Vector2.zero)
                {
                    if (!toPose) e.style.translate = new Translate(m.offset.x, m.offset.y);
                    sequence.Group(Tween.Position(e.transform, Settings((Vector3)m.offset, Vector3.zero, toPose, m.move)));
                }
                if (m.rotation != 0f)
                {
                    if (!toPose) e.style.rotate = new Rotate(new Angle(m.rotation, AngleUnit.Degree));
                    sequence.Group(Tween.Rotation(e.transform, Settings(Quaternion.Euler(0f, 0f, m.rotation), Quaternion.identity, toPose, m.move)));
                }
                if (m.scale != Vector2.one)
                {
                    if (!toPose) e.style.scale = new Scale(m.scale);
                    sequence.Group(Tween.Scale(e.transform, Settings(new Vector3(m.scale.x, m.scale.y, 1f), Vector3.one, toPose, m.move)));
                }
                if (m.opacity < 1f)
                {
                    if (!toPose) e.style.opacity = m.opacity;
                    sequence.Group(Tween.VisualElementOpacity(e, Settings(m.opacity, 1f, toPose, m.fade)));
                }
            }
            return sequence;
        }

        /// <summary>Builds a PartMotion (for the default values of animation assets).</summary>
        public static PartMotion<TPart> Part<TPart>(TPart part, Vector2 pivot, Vector2 offset, float rotation, Vector2 scale, float opacity,
                                                    float delay, float duration, Ease ease, float fadeDuration, Ease fadeEase = Ease.Linear)
            where TPart : Enum => new()
        {
            part = part, pivot = pivot, offset = offset, rotation = rotation, scale = scale, opacity = opacity,
            move = new TweenSettings(duration, ease, startDelay: delay),
            fade = new TweenSettings(fadeDuration, fadeEase, startDelay: delay),
        };

        /// <summary>Builds an IdleLoop (for the default values of animation assets).</summary>
        public static IdleLoop<TPart> Loop<TPart>(TPart part, IdleKind kind, Vector2 amount, Vector2 pivot, float swingSeconds, float phase)
            where TPart : Enum => new()
        {
            part = part, kind = kind, amount = amount, pivot = pivot, phase = phase,
            timing = new TweenSettings(swingSeconds, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true),
        };

        private static TweenSettings<T> Settings<T>(T pose, T rest, bool toPose, TweenSettings timing) where T : struct =>
            toPose ? new TweenSettings<T>(rest, pose, timing) : new TweenSettings<T>(pose, rest, timing);
    }
}
