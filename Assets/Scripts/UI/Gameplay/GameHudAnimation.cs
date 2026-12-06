using System;
using LoseJack.Audio;
using PrimeTween;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>The parts of the game HUD that move in and out.</summary>
    public enum HudPart
    {
        Stripes, Lightning, BackButton, DealerBadge, PlayerBadge, MoneyBadge, VaultBadge, StreakBadge, TargetBadge, Backdrop,
        Bet, AllIn, Chip75, Chip50, Chip25, Hit, Double, Stand,
    }

    /// <summary>
    /// Motion of the game HUD (TableBoard): the entrance, the action buttons swapping, the cards, the money counters,
    /// the totals, the reactions to each hand's result and the idle loops. Edit it in Play mode to tune it live.
    /// Most parts are full-screen groups, so their pivots are in % of the screen (the center of the button or badge);
    /// the target badge is its own box, so its pivot is in % of that box.
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Game HUD Animation", fileName = "GameHudAnimation")]
    public class GameHudAnimation : ScriptableObject
    {
        private static readonly Vector2 Center = new(50f, 50f);
        private static readonly Vector2 One = Vector2.one;
        private static readonly Vector2 DealerPivot = new(86.8f, 13.1f), TargetPivot = new(55f, 51f), MoneyPivot = new(88.5f, 59.3f);
        private static readonly Vector2 PlayerPivot = new(85.7f, 84.8f), VaultPivot = new(48.6f, 50.5f), StreakPivot = new(8.4f, 24.5f);
        private static readonly Vector2 BetPivot = new(14.35f, 65.24f), AllInPivot = new(21.05f, 81.34f);
        private static readonly Vector2 Chip75Pivot = new(6.85f, 50.64f), Chip50Pivot = new(13.25f, 49.54f), Chip25Pivot = new(18.25f, 48.64f);
        private static readonly Vector2 HitPivot = new(20.15f, 82.94f), DoublePivot = new(14.15f, 53.24f), StandPivot = new(17.05f, 72.04f);

        [Tooltip("The table opens (as the transition reveals it) in three overlapping beats: the structure, then the vault and " +
                 "the buttons, then the readouts. Each part starts at its pose and moves to rest. Buttons react once it ends.")]
        public PartMotion<HudPart>[] enter =
        {
            // Beat 1: the stripes slash in (no fade: they keep their own Figma opacity), the lightning and the backdrop slam in.
            UIMotion.Part(HudPart.Stripes, Center, new(260f, -70f), 0f, One, 1f, 0f, 0.13f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.Lightning, Center, new(460f, 0f), 0f, One, 0f, 0f, 0.18f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.Backdrop, new(0f, 100f), new(-360f, 220f), 0f, One, 0f, 0.02f, 0.16f, Ease.OutExpo, 0.03f),
            // Beat 2: the vault star is stamped onto the table (big to small, dips under 1), BET and ALL IN come in.
            UIMotion.Part(HudPart.VaultBadge, VaultPivot, Vector2.zero, -24f, new(2.1f, 2.1f), 0f, 0.11f, 0.2f, Ease.OutBack, 0.03f),
            UIMotion.Part(HudPart.Bet, BetPivot, new(-420f, 160f), -12f, One, 0f, 0.14f, 0.22f, Ease.OutBack, 0.03f),
            UIMotion.Part(HudPart.AllIn, AllInPivot, new(-380f, 200f), 8f, One, 0f, 0.18f, 0.22f, Ease.OutBack, 0.03f),
            // Beat 3: the readouts cascade down the lightning from the right; the back arrow and the lose streak come from the left.
            UIMotion.Part(HudPart.DealerBadge, DealerPivot, new(360f, -30f), 8f, One, 0f, 0.19f, 0.17f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.TargetBadge, TargetPivot, new(360f, -10f), 6f, One, 0f, 0.235f, 0.17f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.MoneyBadge, MoneyPivot, new(360f, 10f), -6f, One, 0f, 0.28f, 0.17f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.PlayerBadge, PlayerPivot, new(360f, 30f), 8f, One, 0f, 0.325f, 0.17f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.BackButton, Center, new(-280f, 0f), -8f, One, 0f, 0.19f, 0.17f, Ease.OutExpo, 0.03f),
            UIMotion.Part(HudPart.StreakBadge, StreakPivot, new(-280f, 20f), -10f, One, 0f, 0.24f, 0.17f, Ease.OutExpo, 0.03f),
        };

        [Tooltip("BET and ALL IN come back for the next bet.")]
        public PartMotion<HudPart>[] betIn =
        {
            UIMotion.Part(HudPart.Bet, BetPivot, new(-420f, 180f), -10f, One, 0f, 0f, 0.2f, Ease.OutBack, 0.03f),
            UIMotion.Part(HudPart.AllIn, AllInPivot, new(-420f, 180f), 8f, One, 0f, 0.04f, 0.2f, Ease.OutBack, 0.03f),
        };

        [Tooltip("The bet is placed: the chips, BET and ALL IN whip out (rest to pose).")]
        public PartMotion<HudPart>[] betOut =
        {
            UIMotion.Part(HudPart.Chip75, Chip75Pivot, new(-180f, 140f), 0f, new(0.5f, 0.5f), 0f, 0f, 0.11f, Ease.InExpo, 0.11f, Ease.InQuad),
            UIMotion.Part(HudPart.Chip50, Chip50Pivot, new(-180f, 140f), 0f, new(0.5f, 0.5f), 0f, 0.02f, 0.11f, Ease.InExpo, 0.11f, Ease.InQuad),
            UIMotion.Part(HudPart.Chip25, Chip25Pivot, new(-180f, 140f), 0f, new(0.5f, 0.5f), 0f, 0.04f, 0.11f, Ease.InExpo, 0.11f, Ease.InQuad),
            UIMotion.Part(HudPart.Bet, BetPivot, new(-460f, 180f), -10f, One, 0f, 0.02f, 0.13f, Ease.InExpo, 0.13f, Ease.InQuad),
            UIMotion.Part(HudPart.AllIn, AllInPivot, new(-460f, 180f), -10f, One, 0f, 0.04f, 0.13f, Ease.InExpo, 0.13f, Ease.InQuad),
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
            UIMotion.Part(HudPart.Hit, HitPivot, new(-420f, 160f), 10f, One, 0f, 0f, 0.2f, Ease.OutBack, 0.03f),
            UIMotion.Part(HudPart.Stand, StandPivot, new(-450f, 120f), -8f, One, 0f, 0.035f, 0.2f, Ease.OutBack, 0.03f),
            UIMotion.Part(HudPart.Double, DoublePivot, new(-420f, -80f), -16f, One, 0f, 0.07f, 0.22f, Ease.OutBack, 0.03f),
        };

        [Tooltip("Back to betting: HIT, STAND and DOUBLE whip out (rest to pose).")]
        public PartMotion<HudPart>[] actionsOut =
        {
            UIMotion.Part(HudPart.Double, DoublePivot, new(-460f, 160f), -10f, One, 0f, 0f, 0.13f, Ease.InExpo, 0.13f, Ease.InQuad),
            UIMotion.Part(HudPart.Stand, StandPivot, new(-460f, 160f), -10f, One, 0f, 0.02f, 0.13f, Ease.InExpo, 0.13f, Ease.InQuad),
            UIMotion.Part(HudPart.Hit, HitPivot, new(-460f, 160f), -10f, One, 0f, 0.04f, 0.13f, Ease.InExpo, 0.13f, Ease.InQuad),
        };

        [Tooltip("Seconds before the end of a group's exit that the other group starts coming in (they overlap).")]
        public float swapOverlap = 0.06f;

        [Tooltip("Each background stripe keeps gliding to a new random offset around its place, each move starting where the last ended.")]
        public RandomMotion stripes = new()
        {
            offset = new(16f, 12f),
            moveSeconds = new(2.2f, 4f), moveEase = Ease.InOutSine,
            holdSeconds = new(0.2f, 0.7f),
        };

        [Tooltip("Debug: tint the hit boxes green so you can see where each button takes the pointer. Read when the scene starts.")]
        public bool showHitBoxes;

        [Tooltip("Where BET, ALL IN, HIT, DOUBLE and STAND take the pointer: a box fitted to each one's slant (center and size in " +
                 "screen pixels, angle in degrees), covering the label's letters and its slabs, so the overlapping buttons don't take " +
                 "each other's clicks. Where boxes overlap, STAND wins over DOUBLE over HIT, and ALL IN over BET. Read when the scene starts. " +
                 "The chips take the pointer on their label.")]
        public HitBox[] hitBoxes =
        {
            new() { part = HudPart.Bet, center = new(277.2f, 738f), size = new(447.5f, 254.6f), angle = -7.5f },
            new() { part = HudPart.AllIn, center = new(404.5f, 902.3f), size = new(357.6f, 160.4f), angle = -12.5f },
            new() { part = HudPart.Hit, center = new(340.7f, 921.4f), size = new(391.6f, 181.6f), angle = -6f },
            new() { part = HudPart.Double, center = new(247.4f, 609.5f), size = new(584.3f, 145.9f), angle = -45f },
            new() { part = HudPart.Stand, center = new(320.4f, 783.9f), size = new(409.5f, 167.9f), angle = -34.5f },
        };

        public ButtonMotion buttons = new();
        public CardMotion cards = new();
        public MoneyMotion money = new();
        public ResultMotion results = new();
        public ReadoutMotion readouts = new();

        [Header("Shake")]
        [Tooltip("The whole table shakes on big moments (events add trauma, see Results). Off with Reduced Motion. " +
                 "The shake is trauma squared: 0.3 gives ~1.4px, 0.5 ~4px, 1 the full Max Offset.")]
        public ShakeMotion shake = new(16f, 0.8f, 15f, 1.8f);

        [Tooltip("Trauma when a card lands.")]
        public float cardLandTrauma = 0.3f;

        [Tooltip("Trauma when ALL IN fires.")]
        public float allInTrauma = 0.6f;

        [Header("Idle")]
        [Tooltip("Slow loops of the badges, the vault and the lightning, each with its own period so they never move in step.")]
        public HudIdle[] idle =
        {
            new() { part = HudPart.DealerBadge, motion = new() { offset = new(0f, 3f), degrees = 0.5f, period = 3.4f } },
            new() { part = HudPart.TargetBadge, motion = new() { offset = new(0f, 2.5f), degrees = 0.4f, period = 3.9f, phase = 0.3f } },
            new() { part = HudPart.MoneyBadge, motion = new() { offset = new(0f, 2.5f), degrees = 0.4f, period = 4.3f, phase = 0.6f } },
            new() { part = HudPart.PlayerBadge, motion = new() { offset = new(0f, 3f), degrees = 0.5f, period = 3.1f, phase = 0.45f } },
            new() { part = HudPart.StreakBadge, motion = new() { offset = new(2f, 2f), degrees = 1f, period = 2.7f, phase = 0.2f } },
            new() { part = HudPart.VaultBadge, motion = new() { degrees = 2f, scale = 0.02f, period = 3f, phase = 0.1f } },
            new() { part = HudPart.Lightning, motion = new() { offset = new(0f, 4f), period = 5.3f, phase = 0.8f } },
        };
    }

    /// <summary>One idle loop of one HUD part.</summary>
    [Serializable]
    public class HudIdle
    {
        public HudPart part;
        public BreatheMotion motion = new();
    }

    /// <summary>How the table reacts to each hand's result (HandResolved). Times are seconds from the result.</summary>
    [Serializable]
    public class ResultMotion
    {
        [Header("Every result")]
        [Tooltip("The red shadow number lags behind its white number when a readout is stamped (the P5 misprint).")]
        public KickMotion shadowLag = new(new(-12f, 8f), 0.03f, 0.05f, 0.13f);

        [Header("Win")]
        [Tooltip("The player total is stamped.")]
        public StampMotion win = new(1.45f, -4f, 0.06f, 0.2f, Ease.OutBack);
        [Tooltip("The player badge jolts toward the table.")]
        public KickMotion winBadgeKick = new(new(-14f, 0f), 0f, 0.05f, 0.16f);
        [Tooltip("The player's cards jump one after another: pixels up, seconds between cards, seconds per jump.")]
        public float cheerLift = 22f, cheerStagger = 0.03f, cheerSeconds = 0.28f;
        public float winTrauma = 0.5f;
        [Tooltip("Seconds before the wallet starts filling.")]
        public float winToMoney = 0.09f;

        [Header("Loss (feeds the vault)")]
        [Tooltip("The dealer total is stamped (it beat you; not on a bust).")]
        public StampMotion lossDealer = new(1.35f, 4f, 0.04f, 0.18f, Ease.OutBack);
        [Tooltip("The player's cards fade to this opacity and drop by this much.")]
        public float lossCardOpacity = 0.6f;
        public Vector2 lossCardDrop = new(0f, 18f);
        public TweenSettings lossCards = new(0.12f, Ease.OutExpo, useUnscaledTime: true);
        [Tooltip("Seconds the cards stay faded before they come back (with the same timing).")]
        public float lossCardHold = 0.6f;
        public float lossTrauma = 0.45f;
        [Tooltip("Seconds before the vault gulps the bet.")]
        public float lossToVault = 0.14f;
        [Tooltip("The vault star gulps (punch, then wobble) as it fills.")]
        public StampMotion vaultGulp = new(1.26f, 10f, 0.035f, 0.22f, Ease.OutBack);
        public WobbleMotion vaultWobble = new(0.08f, 8f, 0.4f);
        [Tooltip("Seconds after the gulp that the lose streak goes up.")]
        public float vaultToStreak = 0.24f;

        [Header("Bust")]
        [Tooltip("A total over 21 shakes and turns this color.")]
        public ShakeMotion bustShake = new(14f, 6f, 18f, 3.5f);
        public Color bustTint = new(0.816f, 0.282f, 0.322f); // #D04852
        public float bustTintSeconds = 0.4f;

        [Header("Push")]
        [Tooltip("Both totals nudge sideways (the dealer's the other way). No shake.")]
        public KickMotion pushNudge = new(new(10f, 0f), 0f, 0.06f, 0.12f);

        [Header("Shatter")]
        [Tooltip("The winning total on a shatter.")]
        public StampMotion shatterTotal = new(1.6f, -6f, 0.08f, 0.22f, Ease.OutBack);
        [Tooltip("First the vault star squashes and freezes...")]
        public StampMotion shatterSquash = new(new Vector2(1.3f, 0.7f), -6f, 0.08f, 0.06f, Ease.OutQuad);
        [Tooltip("...then bursts (starts when the squash ends) and the vault drains.")]
        public StampMotion shatterBurst = new(1.4f, 12f, 0f, 0.2f, Ease.OutBack);
        public WobbleMotion shatterWobble = new(0.1f, 10f, 0.45f);
        [Tooltip("Trauma of a shatter: exact 21, All-In.")]
        public float shatterTrauma = 0.7f, allInShatterTrauma = 1f;
    }

    /// <summary>Motion of the money, vault, lose streak and target readouts outside of the results.</summary>
    [Serializable]
    public class ReadoutMotion
    {
        [Header("Totals")]
        [Tooltip("A total changes (a card landed or flipped). Over 21 it also shakes (Results: Bust).")]
        public StampMotion totalChange = new(1.3f, 0f, 0f, 0.18f, Ease.OutBack);

        [Header("Money")]
        [Tooltip("A readout punches when its roll starts...")]
        public StampMotion rollStart = new(1.18f, 0f, 0f, 0.15f, Ease.OutQuad);
        [Tooltip("...and wobbles when it lands.")]
        public WobbleMotion rollEnd = new(0.05f, 2f, 0.3f);

        [Header("Lose streak")]
        [Tooltip("The streak goes up: the number slams in.")]
        public StampMotion streakUp = new(1.9f, -14f, 0.03f, 0.16f, Ease.OutExpo);
        [Tooltip("Trauma per step of the new streak.")]
        public float streakTrauma = 0.2f;
        [Tooltip("The streak resets: the badge collapses and pops back.")]
        public StampMotion streakReset = new(new Vector2(1.1f, 0.55f), -8f, 0f, 0.16f, Ease.OutBack);
        [Tooltip("From this streak on, the red shadow trembles: base pixels, plus per step, up to max, a new offset every step seconds.")]
        public int trembleFrom = 3;
        public float trembleBase = 1f, tremblePerStep = 0.5f, trembleMax = 4f, trembleStep = 0.05f;

        [Header("Target")]
        [Tooltip("The target changes (a new quota).")]
        public StampMotion targetChange = new(1.5f, 8f, 0.045f, 0.2f, Ease.OutBack);
        [Tooltip("Once the wallet reaches this share of the target, the target beats every beatSeconds.")]
        [Range(0f, 1f)] public float heartbeatFrom = 0.8f;
        public float beatSeconds = 0.9f;
        public StampMotion heartbeat = new(1.06f, 0f, 0f, 0.14f, Ease.OutQuad);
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
        public TweenSettings release = new(0.1f, Ease.OutCubic, useUnscaledTime: true);

        [Header("Slabs")]
        [Tooltip("On hover the slabs split apart (the P5 misprint): pixels of the back slab and of the front slab(s).")]
        public Vector2 backSlabShift = new(-5f, -2f), frontSlabShift = new(8f, 4f);

        [Tooltip("Seconds the front slab lags behind.")]
        public float slabLag = 0.025f;

        [Header("Press")]
        [Tooltip("On click the label squashes to this scale for pressSeconds, then punches to pressPunch and settles.")]
        public float pressScale = 0.9f;
        public float pressSeconds = 0.05f;
        public float pressPunch = 1.3f;

        [Header("Unlock")]
        [Tooltip("When HIT / STAND / DOUBLE unlock on your turn, their labels punch from this scale.")]
        public float unlockScale = 1.15f;

        [Tooltip("Seconds between the buttons' unlock punches.")]
        public float unlockStagger = 0.04f;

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

        [Tooltip("One sound for every card: a dealt card landing, the hole card flipping, and each card whipping off the table. " +
                 "Give it some Pitch Variation so repeats don't sound identical.")]
        public Sound sound;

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
        [Tooltip("Where a new player card flies in from (off the right edge).")]
        public Vector2 dealFrom = new(2200f, 640f);

        [Tooltip("Where a new dealer card flies in from.")]
        public Vector2 dealerDealFrom = new(2200f, 180f);

        [Tooltip("Extra tilt of a new card when it starts flying, in degrees.")]
        public float dealSpin = 25f;

        [Tooltip("A new card flying to its place. Keep it at or under GameConfig's deal delay.")]
        public TweenSettings deal = new(0.2f, Ease.OutQuart, useUnscaledTime: true);

        [Tooltip("A new card's tilt: slower than its flight and overshooting, so it leans into the landing.")]
        public TweenSettings dealTilt = new(0.26f, Ease.OutBack, useUnscaledTime: true);

        [Tooltip("A new card flies in this big (lifted off the table) and shrinks to 1 as it lands.")]
        public float dealLift = 1.12f;

        [Tooltip("A card lands with a wobble.")]
        public WobbleMotion land = new(0.06f, 0f, 0.3f);

        [Tooltip("The cards already in the hand moving over to make room.")]
        public TweenSettings respace = new(0.15f, Ease.OutCubic, startDelay: 0.03f, useUnscaledTime: true);

        [Header("Clear")]
        [Tooltip("The cards whip off by this much when the table clears.")]
        public Vector2 clearOffset = new(-1400f, 0f);

        [Tooltip("Extra tilt while they whip off, in degrees.")]
        public float clearSpin = -25f;

        public TweenSettings clear = new(0.16f, Ease.InExpo, useUnscaledTime: true);

        [Tooltip("Before whipping off, each card winds up by this much over windupSeconds; the cards leave one after another.")]
        public Vector2 clearWindup = new(16f, 0f);
        public float clearWindupSeconds = 0.05f;
        public float clearStagger = 0.025f;

        [Header("Hole card")]
        [Tooltip("The dealer's face-down card flipping face up. Keep Turn 0.5, Card Tilt 0 and Lift 0. The total updates halfway through. " +
                 "Lift + hold + flip + slap must fit GameConfig's reveal delay.")]
        public FlipMotion holeFlip = new()
        {
            cardTilt = 0f, turn = 0.5f,
            timing = new TweenSettings(0.22f, Ease.InOutQuad, useUnscaledTime: true), lift = 0f, stretch = 0.08f,
        };

        [Tooltip("Before the flip, the card lifts this many pixels and grows to revealScale, then holds (the suspense).")]
        public float revealLift = 18f;
        public float revealScale = 1.08f;
        public float revealLiftSeconds = 0.06f;
        public float revealHold = 0.06f;

        [Tooltip("After the flip, the card slaps down and wobbles.")]
        public float revealSlapSeconds = 0.1f;
        public WobbleMotion revealLand = new(0.1f, 0f, 0.3f);
    }

    /// <summary>The money counters roll to their new value instead of jumping.</summary>
    [Serializable]
    public class MoneyMotion
    {
        [Tooltip("The wallet going down (a bet, a double).")]
        public TweenSettings walletDrain = new(0.35f, Ease.OutQuart, useUnscaledTime: true);

        [Tooltip("The wallet going up (a win, a push, a shatter payout). Keep it under GameConfig's resolve delay.")]
        public TweenSettings walletFill = new(0.5f, Ease.OutQuart, useUnscaledTime: true);

        [Tooltip("The vault filling (a lost hand).")]
        public TweenSettings vaultFill = new(0.5f, Ease.OutQuart, useUnscaledTime: true);

        [Tooltip("The vault emptying (a shatter). On a shatter it starts when the star bursts and the wallet waits for it, so " +
                 "squash + drain + wallet fill must fit the shatter delay.")]
        public TweenSettings vaultDrain = new(0.45f, Ease.InQuad, useUnscaledTime: true);
    }
}
