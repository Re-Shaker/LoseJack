using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.Dialog
{
    /// <summary>The parts of the dialog box that a DialogAnimation can move.</summary>
    public enum DialogPart { BoxBackA, BoxBackB, BoxFill, Nameplate, Portrait, Shadow, Text, Box }

    /// <summary>What an IdleLoop moves.</summary>
    public enum IdleKind { Rotation, Offset, Scale }

    /// <summary>
    /// Motion of the dialog box: entrance, exit, speaker change and next line.
    /// Each entry moves one part between its rest pose and the pose set on it.
    /// Edit this asset in Play mode to tune it live (changes are kept).
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Dialog Animation", fileName = "DialogAnimation")]
    public class DialogAnimation : ScriptableObject
    {
        private static readonly Vector2 BoxPivot = new(15f, 85f);
        private static readonly Vector2 PortraitPivot = new(50f, 100f);
        // In % of the box group (1757x491: the bar, nameplate and text).
        private static readonly Vector2 BoxGroupPivot = new(55f, 75f); // further left, the OutBack overshoot clips at the right screen edge
        private static readonly Vector2 BubblePivot = new(49f, 65f);
        private static readonly Vector2 NameplatePivot = new(39f, 31f);

        [Tooltip("The box appears. Each part starts at its pose and moves to rest.")]
        public PartMotion[] enter =
        {
            Part(DialogPart.Box, BoxGroupPivot, Vector2.zero, -4f, new(0.85f, 0.75f), 1f, 0f, 0.14f, Ease.OutBack, 0f),
            Part(DialogPart.Portrait, PortraitPivot, new(-70f, 12f), 0f, Vector2.one, 0f, 0.02f, 0.11f, Ease.OutExpo, 0.07f, Ease.OutQuad),
            Part(DialogPart.Shadow, PortraitPivot, new(-95f, 18f), 0f, Vector2.one, 0f, 0.045f, 0.13f, Ease.OutExpo, 0.07f, Ease.OutQuad),
            Part(DialogPart.Text, Vector2.zero, Vector2.zero, 0f, Vector2.one, 0f, 0.12f, 0.06f, Ease.OutQuad, 0.06f, Ease.OutQuad),
        };

        [Tooltip("The box disappears. Each part moves from rest to its pose, then the box hides.")]
        public PartMotion[] exit =
        {
            Part(DialogPart.Text, Vector2.zero, Vector2.zero, 0f, Vector2.one, 0f, 0f, 0.04f, Ease.Linear, 0.04f),
            Part(DialogPart.Box, BoxGroupPivot, Vector2.zero, 4f, new(0.85f, 0.75f), 0f, 0f, 0.09f, Ease.InQuad, 0.09f),
            Part(DialogPart.Portrait, PortraitPivot, new(-55f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InQuad, 0.09f),
            Part(DialogPart.Shadow, PortraitPivot, new(-70f, 0f), 0f, Vector2.one, 0f, 0.01f, 0.11f, Ease.InQuad, 0.1f),
        };

        [Tooltip("A line from a different speaker: the box pops in again, the new portrait snaps in, then the text appears.")]
        public PartMotion[] speakerChange =
        {
            Part(DialogPart.Box, BoxGroupPivot, Vector2.zero, -4f, new(0.85f, 0.75f), 1f, 0f, 0.14f, Ease.OutBack, 0f),
            Part(DialogPart.Portrait, PortraitPivot, new(-50f, 0f), 0f, Vector2.one, 0.2f, 0f, 0.11f, Ease.OutExpo, 0.07f, Ease.OutQuad),
            Part(DialogPart.Shadow, PortraitPivot, new(-72f, 0f), 0f, Vector2.one, 0f, 0.02f, 0.13f, Ease.OutExpo, 0.08f, Ease.OutQuad),
            Part(DialogPart.Text, Vector2.zero, Vector2.zero, 0f, Vector2.one, 0f, 0.12f, 0.06f, Ease.OutQuad, 0.06f, Ease.OutQuad),
        };

        [Tooltip("The next line from the same speaker. Empty: nothing moves on click, the text just types.")]
        public PartMotion[] nextLine = { };

        [Tooltip("Loops that run while the box is open, each moving one part. The text never moves (add no Text loops).")]
        public IdleLoop[] idle =
        {
            // Main bubble: very subtle breathing.
            Loop(DialogPart.BoxFill, IdleKind.Rotation, new(0.5f, 0f), BubblePivot, 2.09f, 0f),
            Loop(DialogPart.BoxFill, IdleKind.Offset, new(0f, 1.5f), BubblePivot, 2.09f, 0.06f),
            Loop(DialogPart.BoxFill, IdleKind.Scale, new(0.006f, 0f), BubblePivot, 2.09f, 0f),
            // Backplates drift out of phase, so the gap around the white border keeps shifting.
            Loop(DialogPart.BoxBackB, IdleKind.Rotation, new(0.9f, 0f), BubblePivot, 2.62f, 0.29f),
            Loop(DialogPart.BoxBackB, IdleKind.Offset, new(2.5f, 2f), BubblePivot, 2.6f, 0.19f),
            Loop(DialogPart.BoxBackA, IdleKind.Rotation, new(0.7f, 0f), BubblePivot, 2.3f, 0.6f),
            Loop(DialogPart.BoxBackA, IdleKind.Offset, new(2f, 1.5f), BubblePivot, 2.45f, 0.45f),
            // Nameplate floats on its own, like a separate cut-paper piece.
            Loop(DialogPart.Nameplate, IdleKind.Offset, new(0f, 1.8f), NameplatePivot, 1.75f, 0.16f),
            Loop(DialogPart.Nameplate, IdleKind.Rotation, new(0.7f, 0f), NameplatePivot, 1.96f, 0.13f),
        };

        /// <summary>
        /// Plays motions on the parts (indexed by DialogPart) as one unscaled-time Sequence.
        /// toPose false: pose to rest (entrances). toPose true: rest to pose (exit).
        /// Only the values that differ from rest are animated.
        /// </summary>
        public static Sequence Play(PartMotion[] motions, VisualElement[] parts, bool toPose = false)
        {
            Sequence sequence = Sequence.Create(useUnscaledTime: true);
            foreach (PartMotion m in motions)
            {
                VisualElement e = parts[(int)m.part];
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

        /// <summary>Puts every part back at rest. Text keeps its rotation (its Figma tilt).</summary>
        public static void ResetToRest(VisualElement[] parts)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                VisualElement e = parts[i];
                e.style.translate = new Translate(0f, 0f);
                e.style.scale = new Scale(Vector2.one);
                e.style.opacity = 1f;
                if (i != (int)DialogPart.Text) e.style.rotate = new Rotate(new Angle(0f, AngleUnit.Degree));
            }
        }

        private static TweenSettings<T> Settings<T>(T pose, T rest, bool toPose, TweenSettings timing) where T : struct =>
            toPose ? new TweenSettings<T>(rest, pose, timing) : new TweenSettings<T>(pose, rest, timing);

        private static PartMotion Part(DialogPart part, Vector2 pivot, Vector2 offset, float rotation, Vector2 scale, float opacity,
                                       float delay, float duration, Ease ease, float fadeDuration, Ease fadeEase = Ease.Linear) => new()
        {
            part = part, pivot = pivot, offset = offset, rotation = rotation, scale = scale, opacity = opacity,
            move = new TweenSettings(duration, ease, startDelay: delay),
            fade = new TweenSettings(fadeDuration, fadeEase, startDelay: delay),
        };

        private static IdleLoop Loop(DialogPart part, IdleKind kind, Vector2 amount, Vector2 pivot, float swingSeconds, float phase) => new()
        {
            part = part, kind = kind, amount = amount, pivot = pivot, phase = phase,
            timing = new TweenSettings(swingSeconds, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true),
        };
    }

/// <summary>One looping idle motion of one part: a smooth back-and-forth between -amount and +amount.</summary>
    [Serializable]
    public class IdleLoop
    {
        public DialogPart part;
        public IdleKind kind;

        [Tooltip("Rotation: x = degrees each way. Scale: x = fraction each way (0.006 = 0.6%). Offset: pixels each way (x, y). " +
                 "Use one loop per kind per part (two loops of the same kind on one part fight).")]
        public Vector2 amount;

        [Tooltip("Pivot of rotation and scale, in % of the part's parent (the box group for box parts). Rotation and Scale loops on the same part share one pivot; Offset ignores it.")]
        public Vector2 pivot = new(50f, 50f);

        [Tooltip("Where in the loop it starts (0..1 of a full back-and-forth). Different phases keep the parts out of sync.")]
        [Range(0f, 1f)] public float phase;

        [Tooltip("Duration = one swing (half a loop). Keep Ease InOutSine, Cycles -1, Yoyo and Use Unscaled Time.")]
        public TweenSettings timing = new(2f, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true);
    }

        /// <summary>One part's pose away from rest (offset 0, rotation 0, scale 1, opacity 1) and the timing to reach it.</summary>
    [Serializable]
    public class PartMotion
    {
        public DialogPart part;

        [Tooltip("Pivot of scale and rotation, in % of the part (0,0 = top-left, 100,100 = bottom-right). Unused when neither changes.")]
        public Vector2 pivot = new(50f, 50f);

        [Tooltip("Offset in pixels.")]
        public Vector2 offset;

        [Tooltip("Degrees. Keep 0 on Text: rotating it would erase its Figma tilt.")]
        public float rotation;

        public Vector2 scale = Vector2.one;

        [Range(0f, 1f)] public float opacity = 1f;

        [Tooltip("Timing of offset, rotation and scale.")]
        public TweenSettings move = new(0.15f, Ease.OutBack);

        [Tooltip("Timing of opacity.")]
        public TweenSettings fade = new(0.05f, Ease.Linear);
    }
}
