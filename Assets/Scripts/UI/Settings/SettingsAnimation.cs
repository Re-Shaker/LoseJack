using System;
using PrimeTween;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>The parts of the settings screen that open and close.</summary>
    public enum SettingsPart
    {
        Fill, Stripes, EdgePanel, Panel, BottomStrip, Title, Header,
        MasterLabel, MasterBar, BgmLabel, BgmBar, SfxLabel, SfxBar,
        Card, Back, Confirm,
    }

    /// <summary>
    /// Motion of the settings screen: open and close, button hover, slider knob, card flip, and the idle motion
    /// of the background stripes. Edit it in Play mode to tune it live.
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Settings Animation", fileName = "SettingsAnimation")]
    public class SettingsAnimation : ScriptableObject
    {
        private static readonly Vector2 Center = new(50f, 50f);

        [Tooltip("The screen opens. Each part starts at its pose and moves to rest. Buttons and sliders react once it ends.")]
        public PartMotion<SettingsPart>[] enter =
        {
            // Background first: the fill fades in over the menu and the stripes slash in along their slant.
            UIMotion.Part(SettingsPart.Fill, Center, Vector2.zero, 0f, Vector2.one, 0f, 0f, 0.1f, Ease.OutQuad, 0.1f, Ease.OutQuad),
            UIMotion.Part(SettingsPart.Stripes, Center, new(260f, -70f), 0f, Vector2.one, 0f, 0f, 0.14f, Ease.OutExpo, 0.08f),
            // Left panels and the bottom strip slide in from the left.
            UIMotion.Part(SettingsPart.EdgePanel, Center, new(-180f, 30f), -3f, new(0.96f, 0.96f), 0f, 0.03f, 0.14f, Ease.OutExpo, 0.06f),
            UIMotion.Part(SettingsPart.Panel, Center, new(-220f, 15f), -2f, Vector2.one, 0f, 0.055f, 0.14f, Ease.OutExpo, 0.06f),
            UIMotion.Part(SettingsPart.BottomStrip, Center, new(-140f, 80f), 2f, Vector2.one, 0f, 0.08f, 0.14f, Ease.OutBack, 0.06f),
            UIMotion.Part(SettingsPart.Title, Center, new(-160f, 80f), 2f, Vector2.one, 0f, 0.095f, 0.14f, Ease.OutBack, 0.06f),
            // Header, then the volume rows top to bottom (label, then its bar).
            UIMotion.Part(SettingsPart.Header, Center, new(-120f, -25f), -4f, Vector2.one, 0f, 0.1f, 0.12f, Ease.OutBack, 0.05f),
            UIMotion.Part(SettingsPart.MasterLabel, Center, new(-90f, 12f), -2f, Vector2.one, 0f, 0.14f, 0.12f, Ease.OutExpo, 0.05f),
            UIMotion.Part(SettingsPart.MasterBar, Center, new(-90f, 12f), -2f, Vector2.one, 0f, 0.155f, 0.12f, Ease.OutExpo, 0.05f),
            UIMotion.Part(SettingsPart.BgmLabel, Center, new(-90f, 12f), -2f, Vector2.one, 0f, 0.175f, 0.12f, Ease.OutExpo, 0.05f),
            UIMotion.Part(SettingsPart.BgmBar, Center, new(-90f, 12f), -2f, Vector2.one, 0f, 0.19f, 0.12f, Ease.OutExpo, 0.05f),
            UIMotion.Part(SettingsPart.SfxLabel, Center, new(-90f, 12f), -2f, Vector2.one, 0f, 0.21f, 0.12f, Ease.OutExpo, 0.05f),
            UIMotion.Part(SettingsPart.SfxBar, Center, new(-90f, 12f), -2f, Vector2.one, 0f, 0.225f, 0.12f, Ease.OutExpo, 0.05f),
            // The card is dealt in, then the buttons pop up.
            UIMotion.Part(SettingsPart.Card, Center, new(180f, 140f), 12f, new(0.85f, 0.85f), 0f, 0.18f, 0.16f, Ease.OutBack, 0.06f),
            UIMotion.Part(SettingsPart.Back, Center, new(0f, 70f), -4f, new(0.9f, 0.9f), 0f, 0.22f, 0.12f, Ease.OutBack, 0.05f),
            UIMotion.Part(SettingsPart.Confirm, Center, new(0f, 70f), -4f, new(0.9f, 0.9f), 0f, 0.255f, 0.12f, Ease.OutBack, 0.05f),
        };

        [Tooltip("The screen closes (BACK or CONFIRM). Each part moves from rest to its pose, then the screen hides.")]
        public PartMotion<SettingsPart>[] exit =
        {
            // Controls whip left and the card whips right.
            UIMotion.Part(SettingsPart.Header, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.MasterLabel, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.MasterBar, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.BgmLabel, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.BgmBar, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.SfxLabel, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.SfxBar, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.Back, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.Confirm, Center, new(-120f, 0f), 0f, Vector2.one, 0f, 0f, 0.1f, Ease.InExpo, 0.1f),
            UIMotion.Part(SettingsPart.Card, Center, new(180f, 60f), 10f, Vector2.one, 0f, 0f, 0.12f, Ease.InExpo, 0.12f),
            // Then the panels pull left and the stripes slash right.
            UIMotion.Part(SettingsPart.EdgePanel, Center, new(-220f, 20f), 0f, Vector2.one, 0f, 0.04f, 0.12f, Ease.InExpo, 0.12f),
            UIMotion.Part(SettingsPart.Panel, Center, new(-220f, 20f), 0f, Vector2.one, 0f, 0.04f, 0.12f, Ease.InExpo, 0.12f),
            UIMotion.Part(SettingsPart.BottomStrip, Center, new(-220f, 20f), 0f, Vector2.one, 0f, 0.04f, 0.12f, Ease.InExpo, 0.12f),
            UIMotion.Part(SettingsPart.Title, Center, new(-220f, 20f), 0f, Vector2.one, 0f, 0.04f, 0.12f, Ease.InExpo, 0.12f),
            UIMotion.Part(SettingsPart.Stripes, Center, new(220f, -60f), 0f, Vector2.one, 0f, 0.04f, 0.12f, Ease.InExpo, 0.12f),
            // Last, the fill fades and the menu shows again.
            UIMotion.Part(SettingsPart.Fill, Center, Vector2.zero, 0f, Vector2.one, 0f, 0.08f, 0.1f, Ease.OutQuad, 0.1f, Ease.OutQuad),
        };

        [Tooltip("BACK and CONFIRM hover: the same motion as the main menu buttons.")]
        public HoverMotion hover = new();

        public KnobMotion knob = new();

        [Tooltip("The card on the right swaps between its front and back.")]
        public FlipMotion flip = new()
        {
            cardTilt = 13.7f, turn = 0.5f, firstDelay = 1.2f, interval = new(4.5f, 7.5f),
            timing = new TweenSettings(0.32f, Ease.InOutQuad, useUnscaledTime: true), lift = 14f, stretch = 0.07f,
        };

        [Header("Idle motion while open")]
        [Tooltip("Each background stripe keeps gliding to a new random offset around its own place, each move starting where the last ended. " +
                 "No rotation (keeps its Figma slant).")]
        public RandomMotion stripes = new()
        {
            offset = new(24f, 18f),
            moveSeconds = new(0.9f, 1.4f), moveEase = Ease.InOutSine,
        };
    }

    /// <summary>The slider knob: slams bigger on hover, grips while dragged.</summary>
    [Serializable]
    public class KnobMotion
    {
        [Tooltip("Knob scale on the first frame of a hover (the slam).")]
        public float slamScale = 1.32f;

        [Tooltip("Knob tilt on the first frame, in degrees. Negative tilts it left.")]
        public float slamTilt = -6f;

        [Tooltip("Knob scale while hovered.")]
        public float scale = 1.2f;

        [Tooltip("Knob tilt while hovered, in degrees.")]
        public float tilt = -3f;

        [Tooltip("Knob scale while dragged.")]
        public float dragScale = 1.25f;

        [Tooltip("Knob tilt while dragged, in degrees.")]
        public float dragTilt = 0f;

        [Tooltip("From the slam to the hover pose. Keep Use Unscaled Time on all timings.")]
        public TweenSettings settle = new(0.1f, Ease.OutExpo, useUnscaledTime: true);

        [Tooltip("To the drag pose when pressed.")]
        public TweenSettings grab = new(0.06f, Ease.OutExpo, useUnscaledTime: true);

        [Tooltip("Back to rest when the hover ends.")]
        public TweenSettings release = new(0.12f, Ease.OutCubic, useUnscaledTime: true);
    }
}
