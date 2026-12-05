using LoseJack.UI;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.Dialog
{
    /// <summary>The parts of the dialog box that a DialogAnimation can move.</summary>
    public enum DialogPart { BoxBackA, BoxBackB, BoxFill, Nameplate, Portrait, Shadow, Text, Box }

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
        public PartMotion<DialogPart>[] enter =
        {
            UIMotion.Part(DialogPart.Box, BoxGroupPivot, Vector2.zero, -4f, new(0.85f, 0.75f), 1f, 0f, 0.14f, Ease.OutBack, 0f),
            UIMotion.Part(DialogPart.Portrait, PortraitPivot, new(-70f, 12f), 0f, Vector2.one, 0f, 0.02f, 0.11f, Ease.OutExpo, 0.07f, Ease.OutQuad),
            UIMotion.Part(DialogPart.Shadow, PortraitPivot, new(-95f, 18f), 0f, Vector2.one, 0f, 0.045f, 0.13f, Ease.OutExpo, 0.07f, Ease.OutQuad),
            UIMotion.Part(DialogPart.Text, Vector2.zero, Vector2.zero, 0f, Vector2.one, 0f, 0.12f, 0.06f, Ease.OutQuad, 0.06f, Ease.OutQuad),
        };

        [Tooltip("The box disappears. Each part moves from rest to its pose, then the box hides.")]
        public PartMotion<DialogPart>[] exit =
        {
            UIMotion.Part(DialogPart.Text, Vector2.zero, Vector2.zero, 0f, Vector2.one, 0f, 0f, 0.04f, Ease.Linear, 0.04f),
            UIMotion.Part(DialogPart.Box, BoxGroupPivot, Vector2.zero, 4f, new(0.85f, 0.75f), 0f, 0f, 0.09f, Ease.InQuad, 0.09f),
            UIMotion.Part(DialogPart.Portrait, PortraitPivot, new(-55f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InQuad, 0.09f),
            UIMotion.Part(DialogPart.Shadow, PortraitPivot, new(-70f, 0f), 0f, Vector2.one, 0f, 0.01f, 0.11f, Ease.InQuad, 0.1f),
        };

        [Tooltip("A line from a different speaker: the box pops in again, the new portrait snaps in, then the text appears.")]
        public PartMotion<DialogPart>[] speakerChange =
        {
            UIMotion.Part(DialogPart.Box, BoxGroupPivot, Vector2.zero, -4f, new(0.85f, 0.75f), 1f, 0f, 0.14f, Ease.OutBack, 0f),
            UIMotion.Part(DialogPart.Portrait, PortraitPivot, new(-50f, 0f), 0f, Vector2.one, 0.2f, 0f, 0.11f, Ease.OutExpo, 0.07f, Ease.OutQuad),
            UIMotion.Part(DialogPart.Shadow, PortraitPivot, new(-72f, 0f), 0f, Vector2.one, 0f, 0.02f, 0.13f, Ease.OutExpo, 0.08f, Ease.OutQuad),
            UIMotion.Part(DialogPart.Text, Vector2.zero, Vector2.zero, 0f, Vector2.one, 0f, 0.12f, 0.06f, Ease.OutQuad, 0.06f, Ease.OutQuad),
        };

        [Tooltip("The next line from the same speaker. Empty: nothing moves on click, the text just types.")]
        public PartMotion<DialogPart>[] nextLine = { };

        [Tooltip("Loops that run while the box is open, each moving one part. The text never moves (add no Text loops).")]
        public IdleLoop<DialogPart>[] idle =
        {
            // Main bubble: very subtle breathing.
            UIMotion.Loop(DialogPart.BoxFill, IdleKind.Rotation, new(0.5f, 0f), BubblePivot, 2.09f, 0f),
            UIMotion.Loop(DialogPart.BoxFill, IdleKind.Offset, new(0f, 1.5f), BubblePivot, 2.09f, 0.06f),
            UIMotion.Loop(DialogPart.BoxFill, IdleKind.Scale, new(0.006f, 0f), BubblePivot, 2.09f, 0f),
            // Backplates drift out of phase, so the gap around the white border keeps shifting.
            UIMotion.Loop(DialogPart.BoxBackB, IdleKind.Rotation, new(0.9f, 0f), BubblePivot, 2.62f, 0.29f),
            UIMotion.Loop(DialogPart.BoxBackB, IdleKind.Offset, new(2.5f, 2f), BubblePivot, 2.6f, 0.19f),
            UIMotion.Loop(DialogPart.BoxBackA, IdleKind.Rotation, new(0.7f, 0f), BubblePivot, 2.3f, 0.6f),
            UIMotion.Loop(DialogPart.BoxBackA, IdleKind.Offset, new(2f, 1.5f), BubblePivot, 2.45f, 0.45f),
            // Nameplate floats on its own, like a separate cut-paper piece.
            UIMotion.Loop(DialogPart.Nameplate, IdleKind.Offset, new(0f, 1.8f), NameplatePivot, 1.75f, 0.16f),
            UIMotion.Loop(DialogPart.Nameplate, IdleKind.Rotation, new(0.7f, 0f), NameplatePivot, 1.96f, 0.13f),
        };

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
    }
}
