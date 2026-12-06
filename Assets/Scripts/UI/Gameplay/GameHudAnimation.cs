using System;
using PrimeTween;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>The parts of the game HUD that move in and out.</summary>
    public enum HudPart
    {
        Stripes, Lightning, BackButton, DealerBadge, PlayerBadge, MoneyBadge, VaultBadge, Backdrop,
        Bet, AllIn, Chip75, Chip50, Chip25, Hit, Double, Stand,
    }

    /// <summary>
    /// Motion of the game HUD (TableBoard): the entrance, the action buttons swapping, the cards, the money counters
    /// and the totals. Edit it in Play mode to tune it live.
    /// Most parts are full-screen groups, so their pivots are in % of the screen (the center of the button or badge).
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Game HUD Animation", fileName = "GameHudAnimation")]
    public class GameHudAnimation : ScriptableObject
    {
        private static readonly Vector2 Center = new(50f, 50f);
        private static readonly Vector2 One = Vector2.one;
        private static readonly Vector2 BetPivot = new(13.1f, 69.5f), AllInPivot = new(19.8f, 85.6f);
        private static readonly Vector2 Chip75Pivot = new(5.6f, 54.9f), Chip50Pivot = new(12f, 53.8f), Chip25Pivot = new(17f, 52.9f);
        private static readonly Vector2 HitPivot = new(18.9f, 87.2f), DoublePivot = new(12.9f, 57.5f), StandPivot = new(15.8f, 76.3f);

        [Tooltip("The table opens (as the transition reveals it). Each part starts at its pose and moves to rest. Buttons react once it ends.")]
        public PartMotion<HudPart>[] enter =
        {
            // Stripes slash in (no fade: the stripes keep their own Figma opacity), the lightning slides in from the right.
            UIMotion.Part(HudPart.Stripes, Center, new(260f, -70f), 0f, One, 1f, 0f, 0.16f, Ease.OutExpo, 0.1f),
            UIMotion.Part(HudPart.Lightning, Center, new(420f, 0f), 0f, One, 0f, 0f, 0.24f, Ease.OutQuart, 0.1f, Ease.OutQuad),
            UIMotion.Part(HudPart.BackButton, Center, new(-260f, 0f), -8f, One, 0f, 0.04f, 0.22f, Ease.OutBack, 0.1f, Ease.OutQuad),
            // Badges come in from the right, the vault star pops.
            UIMotion.Part(HudPart.DealerBadge, new(86.8f, 13.1f), new(420f, -40f), 10f, One, 0f, 0.07f, 0.24f, Ease.OutBack, 0.1f, Ease.OutQuad),
            UIMotion.Part(HudPart.MoneyBadge, new(89.1f, 60.4f), new(420f, 0f), -6f, One, 0f, 0.11f, 0.24f, Ease.OutBack, 0.1f, Ease.OutQuad),
            UIMotion.Part(HudPart.VaultBadge, new(48.6f, 50.5f), Vector2.zero, -18f, new(0.35f, 0.35f), 0f, 0.14f, 0.26f, Ease.OutBack, 0.1f, Ease.OutQuad),
            UIMotion.Part(HudPart.PlayerBadge, new(85.8f, 84.8f), new(420f, 40f), 10f, One, 0f, 0.15f, 0.24f, Ease.OutBack, 0.1f, Ease.OutQuad),
            // Then the action stack: its backdrop, BET, ALL IN.
            UIMotion.Part(HudPart.Backdrop, new(0f, 100f), new(-300f, 200f), 0f, One, 0f, 0.12f, 0.2f, Ease.OutExpo, 0.1f, Ease.OutQuad),
            UIMotion.Part(HudPart.Bet, BetPivot, new(-420f, 160f), -12f, One, 0f, 0.18f, 0.24f, Ease.OutBack, 0.1f, Ease.OutQuad),
            UIMotion.Part(HudPart.AllIn, AllInPivot, new(-380f, 200f), 8f, One, 0f, 0.22f, 0.24f, Ease.OutBack, 0.1f, Ease.OutQuad),
        };

        [Tooltip("BET and ALL IN come back for the next bet.")]
        public PartMotion<HudPart>[] betIn =
        {
            UIMotion.Part(HudPart.Bet, BetPivot, new(-420f, 180f), -10f, One, 0f, 0f, 0.22f, Ease.OutBack, 0.08f, Ease.OutQuad),
            UIMotion.Part(HudPart.AllIn, AllInPivot, new(-420f, 180f), 8f, One, 0f, 0.04f, 0.22f, Ease.OutBack, 0.08f, Ease.OutQuad),
        };

        [Tooltip("The bet is placed: the chips, BET and ALL IN whip out (rest to pose).")]
        public PartMotion<HudPart>[] betOut =
        {
            UIMotion.Part(HudPart.Chip75, Chip75Pivot, new(-180f, 140f), 0f, new(0.5f, 0.5f), 0f, 0f, 0.14f, Ease.InBack, 0.14f, Ease.InQuad),
            UIMotion.Part(HudPart.Chip50, Chip50Pivot, new(-180f, 140f), 0f, new(0.5f, 0.5f), 0f, 0.02f, 0.14f, Ease.InBack, 0.14f, Ease.InQuad),
            UIMotion.Part(HudPart.Chip25, Chip25Pivot, new(-180f, 140f), 0f, new(0.5f, 0.5f), 0f, 0.04f, 0.14f, Ease.InBack, 0.14f, Ease.InQuad),
            UIMotion.Part(HudPart.Bet, BetPivot, new(-460f, 180f), -10f, One, 0f, 0.03f, 0.18f, Ease.InBack, 0.18f, Ease.InQuad),
            UIMotion.Part(HudPart.AllIn, AllInPivot, new(-460f, 180f), -10f, One, 0f, 0.06f, 0.18f, Ease.InBack, 0.18f, Ease.InQuad),
        };

        [Tooltip("BET clicked: the 75% / 50% / 25% chips pop out one after another.")]
        public PartMotion<HudPart>[] chipsIn =
        {
            UIMotion.Part(HudPart.Chip75, Chip75Pivot, new(0f, 90f), -14f, new(0.4f, 0.4f), 0f, 0f, 0.2f, Ease.OutBack, 0.09f, Ease.OutQuad),
            UIMotion.Part(HudPart.Chip50, Chip50Pivot, new(0f, 90f), -14f, new(0.4f, 0.4f), 0f, 0.04f, 0.2f, Ease.OutBack, 0.09f, Ease.OutQuad),
            UIMotion.Part(HudPart.Chip25, Chip25Pivot, new(0f, 90f), -14f, new(0.4f, 0.4f), 0f, 0.08f, 0.2f, Ease.OutBack, 0.09f, Ease.OutQuad),
        };

        [Tooltip("BET clicked again: the chips tuck back in, last one first.")]
        public PartMotion<HudPart>[] chipsOut =
        {
            UIMotion.Part(HudPart.Chip25, Chip25Pivot, new(0f, 80f), 0f, new(0.5f, 0.5f), 0f, 0f, 0.14f, Ease.InBack, 0.14f, Ease.InQuad),
            UIMotion.Part(HudPart.Chip50, Chip50Pivot, new(0f, 80f), 0f, new(0.5f, 0.5f), 0f, 0.025f, 0.14f, Ease.InBack, 0.14f, Ease.InQuad),
            UIMotion.Part(HudPart.Chip75, Chip75Pivot, new(0f, 80f), 0f, new(0.5f, 0.5f), 0f, 0.05f, 0.14f, Ease.InBack, 0.14f, Ease.InQuad),
        };

        [Tooltip("After the bet: HIT, STAND and DOUBLE slam in (locked until the player's turn).")]
        public PartMotion<HudPart>[] actionsIn =
        {
            UIMotion.Part(HudPart.Hit, HitPivot, new(-420f, 160f), 10f, One, 0f, 0f, 0.22f, Ease.OutBack, 0.08f, Ease.OutQuad),
            UIMotion.Part(HudPart.Stand, StandPivot, new(-450f, 120f), -8f, One, 0f, 0.05f, 0.22f, Ease.OutBack, 0.08f, Ease.OutQuad),
            UIMotion.Part(HudPart.Double, DoublePivot, new(-420f, -80f), -16f, One, 0f, 0.1f, 0.24f, Ease.OutBack, 0.08f, Ease.OutQuad),
        };

        [Tooltip("Back to betting: HIT, STAND and DOUBLE whip out (rest to pose).")]
        public PartMotion<HudPart>[] actionsOut =
        {
            UIMotion.Part(HudPart.Double, DoublePivot, new(-460f, 160f), -10f, One, 0f, 0f, 0.17f, Ease.InBack, 0.17f, Ease.InQuad),
            UIMotion.Part(HudPart.Stand, StandPivot, new(-460f, 160f), -10f, One, 0f, 0.03f, 0.17f, Ease.InBack, 0.17f, Ease.InQuad),
            UIMotion.Part(HudPart.Hit, HitPivot, new(-460f, 160f), -10f, One, 0f, 0.06f, 0.17f, Ease.InBack, 0.17f, Ease.InQuad),
        };

        [Tooltip("Each background stripe keeps gliding to a new random offset around its place, each move starting where the last ended.")]
        public RandomMotion stripes = new()
        {
            offset = new(16f, 12f),
            moveSeconds = new(2.2f, 4f), moveEase = Ease.InOutSine,
            holdSeconds = new(0.2f, 0.7f),
        };

        [Tooltip("Where BET, ALL IN, HIT, DOUBLE and STAND take the pointer: a box fitted to each one's slant (center and size in " +
                 "screen pixels, angle in degrees), so the overlapping buttons don't take each other's clicks. Read when the scene starts. " +
                 "The chips take the pointer on their label.")]
        public HitBox[] hitBoxes =
        {
            new() { part = HudPart.Bet, center = new(259.4f, 802.3f), size = new(391.3f, 138.3f), angle = -18.3f },
            new() { part = HudPart.AllIn, center = new(368.7f, 975.5f), size = new(303.8f, 107.4f), angle = -12.2f },
            new() { part = HudPart.Hit, center = new(311f, 999f), size = new(350.1f, 176.3f), angle = -17f },
            new() { part = HudPart.Double, center = new(234.4f, 682.7f), size = new(549.8f, 96.1f), angle = -46.2f },
            new() { part = HudPart.Stand, center = new(290.2f, 856.2f), size = new(359f, 117.5f), angle = -36.1f },
        };

        public ButtonMotion buttons = new();
        public CardMotion cards = new();
        public MoneyMotion money = new();

        [Header("Totals")]
        [Tooltip("A total changes: its number pops from this scale back to 1.")]
        public float totalPopScale = 1.3f;
        public TweenSettings totalPop = new(0.18f, Ease.OutBack, useUnscaledTime: true);
    }

    /// <summary>A rotated box where one button takes the pointer.</summary>
    [Serializable]
    public class HitBox
    {
        public HudPart part;
        public Vector2 center;
        public Vector2 size;
        public float angle;
    }

    /// <summary>Action button hover (label slam, like the menu buttons), the ALL IN hold and the locked look.</summary>
    [Serializable]
    public class ButtonMotion
    {
        [Tooltip("Label scale on the first frame of a hover (the slam).")]
        public float slamScale = 1.24f;

        [Tooltip("Label tilt on the first frame, in degrees. Negative tilts it left.")]
        public float slamTilt = -5f;

        [Tooltip("Label scale while hovered.")]
        public float scale = 1.12f;

        [Tooltip("Label tilt while hovered, in degrees.")]
        public float tilt = -3f;

        [Tooltip("From the slam to the hover pose. Keep Use Unscaled Time.")]
        public TweenSettings settle = new(0.12f, Ease.OutExpo, useUnscaledTime: true);

        [Tooltip("Back to rest when the hover (or a hold) ends.")]
        public TweenSettings release = new(0.14f, Ease.OutCubic, useUnscaledTime: true);

        [Header("ALL IN hold")]
        [Tooltip("Seconds ALL IN must be held before it fires.")]
        public float holdSeconds = 0.5f;

        [Tooltip("Label scale when the hold completes (it grows from the hover scale).")]
        public float holdScale = 1.3f;

        [Tooltip("Label shake in pixels when the hold completes (it grows from 0).")]
        public float holdShake = 8f;

        [Header("Locked")]
        [Tooltip("Opacity of HIT / STAND / DOUBLE while they can't be used (the deal, the dealer's turn, DOUBLE not allowed).")]
        [Range(0f, 1f)] public float lockedOpacity = 0.45f;
    }

    /// <summary>Where the cards sit and how they move. Positions are in screen pixels (1920x1080).</summary>
    [Serializable]
    public class CardMotion
    {
        public Vector2 cardSize = new(225.5f, 312f);

        [Tooltip("Center of the player's hand (its middle card).")]
        public Vector2 playerCenter = new(962f, 856f);

        [Tooltip("Center of the dealer's hand. The dealer's arc is the player's, mirrored.")]
        public Vector2 dealerCenter = new(962f, 216f);

        [Header("Arc")]
        [Tooltip("Radius of the arc the cards sit on. Smaller = a rounder fan.")]
        public float radius = 815f;

        [Tooltip("Degrees between two cards.")]
        public float stepAngle = 13.5f;

        [Tooltip("Most degrees from the first card to the last: a big hand squeezes its steps to fit.")]
        public float maxSpread = 60f;

        [Header("Deal")]
        [Tooltip("Where a new card flies in from (off the right edge).")]
        public Vector2 dealFrom = new(2200f, 540f);

        [Tooltip("Extra tilt of a new card when it starts flying, in degrees.")]
        public float dealSpin = 25f;

        [Tooltip("A new card flying to its place. Keep it at or under GameConfig's deal delay.")]
        public TweenSettings deal = new(0.22f, Ease.OutExpo, useUnscaledTime: true);

        [Tooltip("The cards already in the hand moving over to make room.")]
        public TweenSettings respace = new(0.15f, Ease.OutCubic, useUnscaledTime: true);

        [Header("Clear")]
        [Tooltip("The cards whip off by this much when the table clears.")]
        public Vector2 clearOffset = new(-1400f, 0f);

        [Tooltip("Extra tilt while they whip off, in degrees.")]
        public float clearSpin = -25f;

        public TweenSettings clear = new(0.18f, Ease.InExpo, useUnscaledTime: true);

        [Tooltip("The dealer's face-down card flipping face up. Keep Turn 0.5 and Card Tilt 0. The total updates halfway through.")]
        public FlipMotion holeFlip = new()
        {
            cardTilt = 0f, turn = 0.5f,
            timing = new TweenSettings(0.3f, Ease.InOutQuad, useUnscaledTime: true), lift = 18f, stretch = 0.08f,
        };
    }

    /// <summary>The money counters roll to their new value instead of jumping.</summary>
    [Serializable]
    public class MoneyMotion
    {
        [Tooltip("The wallet going down (a bet, a double).")]
        public TweenSettings walletDrain = new(0.6f, Ease.OutCubic, useUnscaledTime: true);

        [Tooltip("The wallet going up (a win, a push, a shatter payout). Keep it under GameConfig's resolve delay.")]
        public TweenSettings walletFill = new(0.8f, Ease.OutCubic, useUnscaledTime: true);

        [Tooltip("The vault filling (a lost hand).")]
        public TweenSettings vaultFill = new(0.8f, Ease.OutCubic, useUnscaledTime: true);

        [Tooltip("The vault emptying (a shatter). On a shatter the wallet waits for it, so drain + wallet fill must fit the shatter delay.")]
        public TweenSettings vaultDrain = new(0.45f, Ease.InQuad, useUnscaledTime: true);
    }
}
