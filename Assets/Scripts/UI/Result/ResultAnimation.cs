using PrimeTween;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>
    /// The parts of the result screens (lose and win) that move in. FinalScore and HighScore are each a value's shadow + white label pair.
    /// FinalTextBack and HighLabelShadow exist only in the lose layout (the win layout's texts are single images).
    /// </summary>
    public enum ResultPart
    {
        Result, WhitePanel, BlackPanel,
        HighSlabBack, HighSlab, HighLabelShadow, HighLabel, HighScore,
        FinalSlabBack, FinalSlab, FinalTextBack, FinalText, FinalScore,
        CardFront, CardBack, Title, Replay, Back,
    }

    /// <summary>
    /// Motion of the result screens (lose and win share it): the entrance, the score roll and stamps, button hover and the idle drift.
    /// Edit it in Play mode to tune it live.
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Result Animation", fileName = "ResultAnimation")]
    public class ResultAnimation : ScriptableObject
    {
        private static readonly Vector2 Center = new(50f, 50f);
        private const float Cut = 0.02f; // a fade this short reads as a cut

        [Tooltip("Seconds (unscaled) between the end of the run and the transition to this screen.")]
        public float openDelay = 0.6f;

        [Tooltip("The screen opens as the transition reveals it. Each part starts at its pose and moves to rest. " +
                 "The final score rolls up when its part starts, the high score stamps when its part lands, each card wobbles when it lands, " +
                 "and the buttons react once it all ends.")]
        public PartMotion<ResultPart>[] enter =
        {
            // The panels slam in from the right.
            UIMotion.Part(ResultPart.WhitePanel, Center, new(520f, -60f), 8f, Vector2.one, 1f, 0f, 0.16f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.BlackPanel, Center, new(520f, -60f), 8f, Vector2.one, 1f, 0.03f, 0.16f, Ease.OutExpo, Cut),
            // The cards fly in from the lower left.
            UIMotion.Part(ResultPart.CardFront, Center, new(-700f, 300f), -25f, Vector2.one, 0f, 0.05f, 0.22f, Ease.OutCubic, Cut),
            UIMotion.Part(ResultPart.CardBack, Center, new(-700f, 300f), -25f, Vector2.one, 0f, 0.11f, 0.22f, Ease.OutCubic, Cut),
            // The title (LOSE / VICTORY) stamps.
            UIMotion.Part(ResultPart.Title, Center, Vector2.zero, -8f, new(1.6f, 1.6f), 0f, 0.1f, 0.14f, Ease.OutBack, Cut),
            // FINAL SCORE slides in from the left, then its value cuts in and rolls up.
            UIMotion.Part(ResultPart.FinalSlabBack, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.18f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.FinalSlab, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.18f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.FinalTextBack, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.21f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.FinalText, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.21f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.FinalScore, Center, Vector2.zero, 0f, Vector2.one, 0f, 0.26f, 0.1f, Ease.OutExpo, Cut),
            // HIGH SCORE slides in from the left: slab, label, value.
            UIMotion.Part(ResultPart.HighSlabBack, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.34f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.HighSlab, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.34f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.HighLabelShadow, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.37f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.HighLabel, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.37f, 0.12f, Ease.OutExpo, Cut),
            UIMotion.Part(ResultPart.HighScore, Center, new(-400f, 0f), 0f, Vector2.one, 0f, 0.4f, 0.12f, Ease.OutExpo, Cut),
            // The buttons slide in from the right.
            UIMotion.Part(ResultPart.Replay, Center, new(300f, 0f), 0f, Vector2.one, 0f, 0.45f, 0.14f, Ease.OutBack, Cut),
            UIMotion.Part(ResultPart.Back, Center, new(300f, 0f), 0f, Vector2.one, 0f, 0.51f, 0.14f, Ease.OutBack, Cut),
        };

        [Header("Buttons")]
        [Tooltip("REPLAY and BACK hover: the same motion as the settings buttons.")]
        public HoverMotion hover = new();

        [Tooltip("Hover version of each button bar (back, front), drawn over it on hover: the white bars of the settings BACK button.")]
        public Texture2D[] hoverBars = new Texture2D[2];

        [Header("Scores")]
        [Tooltip("Width of the final score's box in pixels. A wider number shrinks to fit. Read when the screen sets up.")]
        public float finalScoreWidth = 600f;

        [Tooltip("Width of the high score's box in pixels. A wider number shrinks to fit. Read when the screen sets up.")]
        public float highScoreWidth = 240f;

        [Tooltip("The final score rolls from 0 to the wallet. Its start is the FinalScore part's start. Keep Use Unscaled Time.")]
        public TweenSettings scoreRoll = new(0.6f, Ease.OutQuart, useUnscaledTime: true);

        [Tooltip("The final score stamps when its roll lands.")]
        public StampMotion scoreStamp = new(1.25f, -4f, 0.04f, 0.16f, Ease.OutBack);

        [Tooltip("The high score stamps when its part lands.")]
        public StampMotion highStamp = new(1.2f, -3f, 0.03f, 0.14f, Ease.OutBack);

        [Tooltip("Each card wobbles when it lands.")]
        public WobbleMotion cardLand = new(0.04f, 2f, 0.3f);

        [Header("Idle motion while open")]
        [Tooltip("The RESULT texture keeps gliding to a new random offset around its place, each move starting where the last ended.")]
        public RandomMotion result = new()
        {
            offset = new(20f, 20f),
            moveSeconds = new(2.5f, 4f), moveEase = Ease.InOutSine,
        };

        [Tooltip("Each card keeps drifting to a new random offset and tilt around its place.")]
        public RandomMotion cards = new()
        {
            offset = new(12f, 12f), rotation = 3f,
            moveSeconds = new(2f, 3.5f), moveEase = Ease.InOutSine,
        };
    }
}
