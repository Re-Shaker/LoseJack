using System;
using PrimeTween;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>The parts of the main menu that the entrance and idle loops can move.</summary>
    public enum MenuPart
    {
        CardTopLeft, CardTop, CardBottomLeft, CardBottomRight,
        TitleLeft, TitleRight, ACard,
        LoadBack, LoadBar, LoadLabel,
        NewBack, NewBar, NewLabel,
        SettingsBack, SettingsBar, SettingsLabel,
    }

    /// <summary>
    /// Motion of the main menu: entrance, idle drift of the corner cards, button hover, the A card flip and the light.
    /// Edit this asset in Play mode to tune it live (changes are kept).
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Main Menu Animation", fileName = "MainMenuAnimation")]
    public class MainMenuAnimation : ScriptableObject
    {
        // Card centers in % of the screen (each card and its shadow sit in a full-screen wrapper).
        private static readonly Vector2 TopLeft = new(-2.4f, 18.7f);
        private static readonly Vector2 Top = new(56.2f, -3.5f);
        private static readonly Vector2 BottomLeft = new(6.8f, 102.3f);
        private static readonly Vector2 BottomRight = new(96.1f, 81.8f);
        private static readonly Vector2 Center = new(50f, 50f);

        [Tooltip("The menu appears. Each part starts at its pose and moves to rest. Buttons react to hover once it ends.")]
        public PartMotion<MenuPart>[] enter =
        {
            // The corner cards are dealt onto the table from off-screen.
            UIMotion.Part(MenuPart.CardTopLeft, TopLeft, new(-180f, -120f), -7f, new(1.06f, 1.06f), 1f, 0f, 0.16f, Ease.OutExpo, 0f),
            UIMotion.Part(MenuPart.CardBottomRight, BottomRight, new(160f, 140f), 7f, new(1.06f, 1.06f), 1f, 0.035f, 0.16f, Ease.OutExpo, 0f),
            UIMotion.Part(MenuPart.CardTop, Top, new(0f, -180f), 5f, new(1.06f, 1.06f), 1f, 0.07f, 0.16f, Ease.OutExpo, 0f),
            UIMotion.Part(MenuPart.CardBottomLeft, BottomLeft, new(-180f, 140f), -6f, new(1.06f, 1.06f), 1f, 0.105f, 0.16f, Ease.OutExpo, 0f),
            // Title: the halves slide in from both sides, then the A card pops between them.
            UIMotion.Part(MenuPart.TitleLeft, Center, new(-80f, 0f), -3f, Vector2.one, 0f, 0.12f, 0.13f, Ease.OutExpo, 0.08f, Ease.OutQuad),
            UIMotion.Part(MenuPart.TitleRight, Center, new(80f, 0f), 3f, Vector2.one, 0f, 0.155f, 0.13f, Ease.OutExpo, 0.08f, Ease.OutQuad),
            UIMotion.Part(MenuPart.ACard, Center, new(0f, -30f), -12f, new(0.75f, 0.65f), 0f, 0.18f, 0.16f, Ease.OutBack, 0.06f),
            // Buttons, left to right: red bar pops, black bar slides, then the label.
            UIMotion.Part(MenuPart.LoadBack, Center, new(-55f, 16f), -4f, new(0.85f, 0.75f), 0f, 0.26f, 0.14f, Ease.OutBack, 0.05f),
            UIMotion.Part(MenuPart.LoadBar, Center, new(-35f, 10f), 0f, Vector2.one, 0f, 0.285f, 0.11f, Ease.OutExpo, 0.05f),
            UIMotion.Part(MenuPart.LoadLabel, Center, new(16f, 0f), 0f, Vector2.one, 0f, 0.305f, 0.09f, Ease.OutExpo, 0.05f),
            UIMotion.Part(MenuPart.NewBack, Center, new(-55f, 16f), -4f, new(0.85f, 0.75f), 0f, 0.30f, 0.14f, Ease.OutBack, 0.05f),
            UIMotion.Part(MenuPart.NewBar, Center, new(-35f, 10f), 0f, Vector2.one, 0f, 0.325f, 0.11f, Ease.OutExpo, 0.05f),
            UIMotion.Part(MenuPart.NewLabel, Center, new(16f, 0f), 0f, Vector2.one, 0f, 0.345f, 0.09f, Ease.OutExpo, 0.05f),
            UIMotion.Part(MenuPart.SettingsBack, Center, new(-55f, 16f), -4f, new(0.85f, 0.75f), 0f, 0.34f, 0.14f, Ease.OutBack, 0.05f),
            UIMotion.Part(MenuPart.SettingsBar, Center, new(-35f, 10f), 0f, Vector2.one, 0f, 0.365f, 0.11f, Ease.OutExpo, 0.05f),
            UIMotion.Part(MenuPart.SettingsLabel, Center, new(16f, 0f), 0f, Vector2.one, 0f, 0.385f, 0.09f, Ease.OutExpo, 0.05f),
        };

        [Tooltip("Loops that run while the menu is open. Pivots are in % of the screen for the cards.")]
        public IdleLoop<MenuPart>[] idle =
        {
            // Each card drifts and rocks slowly, out of sync with the others.
            UIMotion.Loop(MenuPart.CardTopLeft, IdleKind.Rotation, new(0.55f, 0f), TopLeft, 2.35f, 0f),
            UIMotion.Loop(MenuPart.CardTopLeft, IdleKind.Offset, new(3f, 4f), TopLeft, 2.35f, 0.1f),
            UIMotion.Loop(MenuPart.CardTop, IdleKind.Rotation, new(0.45f, 0f), Top, 2.8f, 0.25f),
            UIMotion.Loop(MenuPart.CardTop, IdleKind.Offset, new(2f, 4f), Top, 2.8f, 0.35f),
            UIMotion.Loop(MenuPart.CardBottomLeft, IdleKind.Rotation, new(0.4f, 0f), BottomLeft, 3.15f, 0.5f),
            UIMotion.Loop(MenuPart.CardBottomLeft, IdleKind.Offset, new(4f, 3f), BottomLeft, 3.15f, 0.6f),
            UIMotion.Loop(MenuPart.CardBottomRight, IdleKind.Rotation, new(0.6f, 0f), BottomRight, 2.55f, 0.75f),
            UIMotion.Loop(MenuPart.CardBottomRight, IdleKind.Offset, new(3f, 4f), BottomRight, 2.55f, 0.85f),
        };

        public HoverMotion hover = new();
        public FlipMotion flip = new();
        public LightMotion spotlight = new();
    }

    /// <summary>Button hover: the bars swap to their hover version, which slams in with the label; the hover group shapes move.</summary>
    [Serializable]
    public class HoverMotion
    {
        [Tooltip("Label scale on the first frame of a hover (the slam).")]
        public float slamScale = 1.35f;

        [Tooltip("Extra label tilt on the first frame, in degrees. Negative tilts it further left.")]
        public float slamTilt = -5.5f;

        [Tooltip("Label scale while hovered.")]
        public float scale = 1.15f;

        [Tooltip("Extra label tilt while hovered, in degrees. Negative tilts it further left.")]
        public float tilt = -4f;

        [Tooltip("Hover bar scale on the first frame of a hover (the slam).")]
        public float barSlamScale = 1.15f;

        [Tooltip("Hover bar tilt on the first frame, in degrees. Negative tilts it left.")]
        public float barSlamTilt = -4f;

        [Tooltip("Hover bar scale while hovered.")]
        public float barScale = 1.08f;

        [Tooltip("Hover bar tilt while hovered, in degrees. Negative tilts it left.")]
        public float barTilt = -2.5f;

        [Tooltip("From the slam to the hover pose (label and hover bars). Keep Use Unscaled Time.")]
        public TweenSettings settle = new(0.12f, Ease.OutExpo, useUnscaledTime: true);

        [Tooltip("When the hover ends: the label and the normal bars ease from the hover pose back to rest. Keep Use Unscaled Time.")]
        public TweenSettings release = new(0.15f, Ease.OutCubic, useUnscaledTime: true);

        [Tooltip("Label color while hovered (over the white front bar).")]
        public Color textColor = Color.black;

        [Header("Hover group motion: each shape eases to a random pose, then on to the next")]
        [Tooltip("Random seconds per move (min, max). Each shape picks its own, so they never move in step.")]
        public Vector2 jitterDuration = new(0.3f, 0.5f);

        [Tooltip("Ease of each move.")]
        public Ease jitterEase = Ease.InOutSine;

        [Tooltip("Random horizontal scale range.")]
        public Vector2 jitterScaleX = new(0.95f, 1.08f);

        [Tooltip("Random vertical scale range.")]
        public Vector2 jitterScaleY = new(0.92f, 1.1f);

        [Tooltip("Random rotation, degrees each way.")]
        public float jitterRotation = 2.5f;

        [Tooltip("Random offset, pixels each way.")]
        public Vector2 jitterOffset = new(5f, 4f);

        [Header("Hover group copied from NEW to LOAD and SETTINGS")]
        [Tooltip("Size of the copy, as a multiple of NEW's hover group (1 = same size). Read when the menu opens.")]
        public Vector2 copySize = Vector2.one;
    }

    /// <summary>The A card in the title flips sideways now and then.</summary>
    [Serializable]
    public class FlipMotion
    {
        [Tooltip("The card's tilt in degrees, clockwise (16.7 in Figma). The flip squashes along the card's width at this angle. Read when the menu opens.")]
        public float cardTilt = 16.7f;

        [Tooltip("Seconds after the entrance before the first flip.")]
        public float firstDelay = 1.8f;

        [Tooltip("Random seconds between flips (min, max).")]
        public Vector2 interval = new(4.5f, 6f);

        [Tooltip("One full flip. Keep Use Unscaled Time.")]
        public TweenSettings timing = new(0.38f, Ease.InOutSine, useUnscaledTime: true);

        [Tooltip("How far the card lifts during the flip, in pixels.")]
        public float lift = 12f;

        [Tooltip("How much the card stretches along its height mid-flip (0.08 = 8%).")]
        public float stretch = 0.08f;
    }

    /// <summary>The light beam: off (or dim) at rest, turns on and swings to the hovered button.</summary>
    [Serializable]
    public class LightMotion
    {
        [Tooltip("Opacity when no button is hovered. 0 = the light is off.")]
        [Range(0f, 1f)] public float dimOpacity = 0f;

        [Tooltip("Opacity while a button is hovered.")]
        [Range(0f, 1f)] public float onOpacity = 0.6f;

        [Tooltip("The light fades in to dim when the menu opens. Keep Use Unscaled Time on all timings.")]
        public TweenSettings appear = new(0.3f, Ease.OutQuad, startDelay: 0.3f, useUnscaledTime: true);

        [Tooltip("Fades in when a button is hovered.")]
        public TweenSettings turnOn = new(0.25f, Ease.OutQuad, useUnscaledTime: true);

        [Tooltip("Fades out when the hover ends. The start delay stops it blinking between two buttons; the swing back waits for it too.")]
        public TweenSettings turnOff = new(0.3f, Ease.InOutQuad, startDelay: 0.06f, useUnscaledTime: true);

        [Tooltip("Swings to the hovered button, or back to rest.")]
        public TweenSettings swing = new(0.16f, Ease.OutExpo, useUnscaledTime: true);

        [Tooltip("Where the beam comes from (it narrows to this point), in screen pixels (1920x1080, off-screen top-right).")]
        public Vector2 source = new(2601f, -397f);

        [Tooltip("Direction the beam points in the design, in degrees (0 = right, 90 = down).")]
        public float restAngle = 146.6f;
    }
}
