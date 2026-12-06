using System;
using System.Linq;
using LoseJack.Audio;
using LoseJack.Core;
using PrimeTween;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// The result screen imported from Figma: the lose screen (LOSEFINAL.uxml) or, with Victory on, the win screen (WINFINAL.uxml).
    /// Both layouts share this class and one ResultAnimation; only the element lookup differs. Hidden until the run ends
    /// with its result (GameManager.RunEnded(false) for lose, RunEnded(true) for win); then it opens under the transition with its entrance: the final score (the wallet) rolls up, and the high score
    /// (saved in PlayerPrefs) is shown. REPLAY reloads this scene, BACK loads the main menu. All motion comes from a ResultAnimation asset.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ResultScreen : MonoBehaviour
    {
        private const string HighScoreKey = "LoseJack.HighScore";

        [Tooltip("Raises RunEnded. Required.")]
        [SerializeField] private GameManager gameManager;

        [Tooltip("Motion of the whole screen. Required.")]
        [SerializeField] private ResultAnimation animations;

        [Tooltip("Music (OST) that replaces the game music when the screen opens, and loops. " +
                 "REPLAY and BACK then switch to their scene's music.")]
        [SerializeField] private Sound music;

        [Tooltip("The scene BACK loads (in Build Settings).")]
        [SerializeField] private string menuScene = "MainMenu";

        [Tooltip("Off: the lose screen (LOSEFINAL layout, opens when the run is lost). On: the win screen (WINFINAL layout, opens when the run is won).")]
        [SerializeField] private bool victory;

        private VisualElement frame;
        private readonly VisualElement[] parts = new VisualElement[Enum.GetValues(typeof(ResultPart)).Length];
        private Label[] scores; // final shadow, final white, high shadow, high white
        private MenuButton replay, back;
        private MoneyCounter finalScore, highScore;
        private Juice finalJuice, highJuice, frontJuice, backJuice;
        private Juice[] juices;
        private RandomMover[] movers;
        private Sequence motion;
        private Tween openTimer;
        private int final, best;
        private bool ready, shown;

        private void OnEnable()
        {
            if (!animations || !gameManager)
            {
                Debug.LogError("ResultScreen: assign the GameManager and a ResultAnimation asset.", this);
                return;
            }

            var document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            root.Clear();
            if (document.visualTreeAsset) document.visualTreeAsset.CloneTree(root);

            frame = root.childCount > 0 ? root[0] : null;
            if (frame == null || !(victory ? FindWin(frame.Children().ToArray()) : FindLose(frame.Children().ToArray())))
            {
                Debug.LogError(victory
                    ? "ResultScreen: the win UXML doesn't match the expected layout (18 layers: RESULT, panels, BACK, REPLAY, VICTORY, " +
                      "2 card groups, FINAL/HIGH SCORE slab shadows and slabs, FINAL/HIGH SCORE text, 4 score labels)."
                    : "ResultScreen: the lose UXML doesn't match the expected layout (20 layers: RESULT, panels, HIGH SCORE slabs and labels, " +
                      "4 score labels, BACK, REPLAY, FINAL SCORE slabs and text, 2 cards, LOSE).", this);
                frame = null;
                return;
            }

            // Positions and tilts from the UXML can only be read once the layout is resolved, so the screen is laid out
            // hidden (a hidden element is neither drawn nor picked) and set up then.
            frame.style.visibility = Visibility.Hidden;
            frame.RegisterCallbackOnce<GeometryChangedEvent>(_ => Setup());
            ready = false;
            shown = false;
            gameManager.RunEnded += OnRunEnded;
        }

        private void Setup()
        {
            if (frame == null) return;
            frame.style.overflow = Overflow.Hidden; // the RESULT texture and the panels hang off-screen
            frame.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            frame.pickingMode = PickingMode.Position; // blocks the table underneath

            Texture2D[] hoverImages = animations.hoverBars ?? Array.Empty<Texture2D>();
            if (hoverImages.Length < 2 || hoverImages.Any(i => !i))
                Debug.LogError("ResultScreen: the ResultAnimation asset needs 2 hover bar images (back, front), or the buttons show no hover bars.", this);
            replay = AddButton(ResultPart.Replay, hoverImages);
            back = AddButton(ResultPart.Back, hoverImages);

            // Each score's shadow and white label move and stamp as one group.
            parts[(int)ResultPart.FinalScore] = Group(scores[0], scores[1]);
            parts[(int)ResultPart.HighScore] = Group(scores[2], scores[3]);
            finalScore = Counter(scores[0], scores[1], animations.finalScoreWidth);
            highScore = Counter(scores[2], scores[3], animations.highScoreWidth);
            finalScore.Finished += () => finalJuice.Stamp(animations.scoreStamp);

            // Each card sits in a wrapper that flies in and wobbles, while the card inside drifts.
            VisualElement front = parts[(int)ResultPart.CardFront], backCard = parts[(int)ResultPart.CardBack];
            parts[(int)ResultPart.CardFront] = Group(front);
            parts[(int)ResultPart.CardBack] = Group(backCard);

            finalJuice = new Juice(parts[(int)ResultPart.FinalScore]);
            highJuice = new Juice(parts[(int)ResultPart.HighScore]);
            frontJuice = new Juice(parts[(int)ResultPart.CardFront]);
            backJuice = new Juice(parts[(int)ResultPart.CardBack]);
            juices = new[] { finalJuice, highJuice, frontJuice, backJuice };

            movers = new[]
            {
                new RandomMover(parts[(int)ResultPart.Result], animations.result),
                new RandomMover(front, animations.cards),
                new RandomMover(backCard, animations.cards),
            };
            ready = true;
        }

        private void OnDisable()
        {
            if (frame == null) return;
            gameManager.RunEnded -= OnRunEnded;
            openTimer.Stop();
            motion.Stop();
            if (ready)
            {
                foreach (RandomMover m in movers) m.Stop();
                replay.Stop();
                back.Stop();
                finalScore.Set(finalScore.Target); // stops the roll
            }
            frame = null;
        }

        private void Update()
        {
            if (!shown || juices == null) return;
            foreach (Juice j in juices) j.Tick();
        }

        private void OnRunEnded(bool won)
        {
            if (won != victory || shown) return;
            shown = true;
            final = Mathf.Max(0, gameManager.VaultEconomy.Wallet);
            best = Mathf.Max(PlayerPrefs.GetInt(HighScoreKey, 0), final);
            PlayerPrefs.SetInt(HighScoreKey, best);
            PlayerPrefs.Save();

            if (animations.openDelay > 0f) openTimer = Tween.Delay(this, animations.openDelay, s => s.Open(), useUnscaledTime: true);
            else Open();
        }

        private void Open()
        {
            if (frame == null || !ready) return;
            TransitionScreen transition = TransitionScreen.Instance;
            if (transition && transition.Play(Cover, Reveal)) return;
            Cover();
            Reveal();
        }

        // Under the transition: shows the screen with every part at its entrance pose (or at rest with Reduced Motion).
        private void Cover()
        {
            if (frame == null || !ready) return;
            bool reduced = TransitionScreen.ReducedMotion;
            frame.style.visibility = Visibility.Visible;
            SetInteractive(false);
            if (music && SoundManager.Instance) SoundManager.Instance.PlayMusic(music);
            finalScore.Set(reduced ? final : 0);
            highScore.Set(best);
            if (reduced) return;

            ResultAnimation a = animations;
            motion = UIMotion.Play(a.enter, parts);
            motion.InsertCallback(StartOf(ResultPart.FinalScore), this, s => s.finalScore.RollTo(s.final, s.animations.scoreRoll));
            motion.InsertCallback(EndOf(ResultPart.HighScore), this, s => s.highJuice.Stamp(s.animations.highStamp));
            motion.InsertCallback(EndOf(ResultPart.CardFront), this, s => s.frontJuice.Wobble(s.animations.cardLand));
            motion.InsertCallback(EndOf(ResultPart.CardBack), this, s => s.backJuice.Wobble(s.animations.cardLand));
            motion.OnComplete(this, s => s.SetInteractive(true));
            motion.isPaused = true; // Reveal starts it
        }

        // As the transition reveals the screen: plays the entrance and starts the idle drift.
        private void Reveal()
        {
            if (frame == null) return;
            if (TransitionScreen.ReducedMotion || !motion.isAlive)
            {
                SetInteractive(true);
                return;
            }
            foreach (RandomMover m in movers) m.Play();
            motion.isPaused = false;
        }

        private MenuButton AddButton(ResultPart part, Texture2D[] hoverImages)
        {
            var button = new MenuButton(parts[(int)part], hoverImages, animations.hover);
            button.CaptureRest();
            button.Hovered += _ => SoundManager.PlayUi(UISound.Hover);
            button.Clicked += OnClicked;
            return button;
        }

        private void OnClicked(MenuButton button)
        {
            TransitionScreen transition = TransitionScreen.Instance;
            if (transition && transition.IsPlaying) return; // e.g. the Reduced Motion fade is still leaving
            SetInteractive(false);
            bool again = button == replay;
            SoundManager.PlayUi(again ? UISound.Click : UISound.Back);
            string scene = again ? SceneManager.GetActiveScene().name : menuScene;
            if (!transition || !transition.Play(scene)) SceneManager.LoadScene(scene);
        }

        private void SetInteractive(bool on)
        {
            replay.Interactive = on;
            back.Interactive = on;
        }

        // A score's label pair, with a fixed box so a wide number shrinks to fit instead of running off-screen.
        private static MoneyCounter Counter(Label shadow, Label main, float width)
        {
            shadow.style.width = width;
            main.style.width = width;
            return new MoneyCounter(shadow, main);
        }

        private float StartOf(ResultPart part)
        {
            PartMotion<ResultPart> m = animations.enter.FirstOrDefault(e => e.part.Equals(part));
            return m == null ? 0f : m.move.startDelay;
        }

        private float EndOf(ResultPart part)
        {
            PartMotion<ResultPart> m = animations.enter.FirstOrDefault(e => e.part.Equals(part));
            return m == null ? 0f : m.move.startDelay + m.move.duration;
        }

        // The Figma connector gives elements no names, so both layouts are found by position, here and only here.
        // If the layer order of a Figma frame changes, update its lookup. Parts a layout lacks stay null (nothing moves them).
        // Each lookup fills parts (the cards and buttons unwrapped; Setup wraps them) and scores.

        // LOSEFINAL: [0] RESULT texture   [1] white panel   [2] black panel   [3] [4] HIGH SCORE slab (back, front)
        //   [5] [6] "HIGH SCORE" (shadow, white)   [7] final score shadow   [8] high score shadow
        //   [9] final score   [10] high score   [11] BACK: bars (red, black), Label   [12] REPLAY: same
        //   [13] [14] FINAL SCORE slab (back, front)   [15] [16] "FINAL SCORE" images (back, front)
        //   [17] card front   [18] card back   [19] "LOSE"
        private bool FindLose(VisualElement[] f)
        {
            if (f.Length != 20 || !IsButton(f[11]) || !IsButton(f[12])) return false;
            for (int i = 5; i <= 10; i++)
                if (f[i] is not Label) return false;
            Array.Clear(parts, 0, parts.Length);
            Put(ResultPart.Result, f[0]);
            Put(ResultPart.WhitePanel, f[1]);
            Put(ResultPart.BlackPanel, f[2]);
            Put(ResultPart.HighSlabBack, f[3]);
            Put(ResultPart.HighSlab, f[4]);
            Put(ResultPart.HighLabelShadow, f[5]);
            Put(ResultPart.HighLabel, f[6]);
            Put(ResultPart.Back, f[11]);
            Put(ResultPart.Replay, f[12]);
            Put(ResultPart.FinalSlabBack, f[13]);
            Put(ResultPart.FinalSlab, f[14]);
            Put(ResultPart.FinalTextBack, f[15]);
            Put(ResultPart.FinalText, f[16]);
            Put(ResultPart.CardFront, f[17]);
            Put(ResultPart.CardBack, f[18]);
            Put(ResultPart.Title, f[19]);
            scores = new[] { (Label)f[7], (Label)f[9], (Label)f[8], (Label)f[10] };
            return true;
        }

        // WINFINAL: [0] RESULT texture   [1] white panel   [2] black panel   [3] BACK: bars (red, black), Label   [4] REPLAY: same
        //   [5] "VICTORY"   [6] [7] cards (left, right; groups of vector layers)   [8] [9] FINAL / HIGH SCORE slab shadows
        //   [10] [11] FINAL / HIGH SCORE slabs   [12] "FINAL SCORE" image   [13] "HIGH SCORE" image
        //   [14] [15] final / high score shadow   [16] [17] final / high score
        private bool FindWin(VisualElement[] f)
        {
            if (f.Length != 18 || !IsButton(f[3]) || !IsButton(f[4])) return false;
            for (int i = 14; i <= 17; i++)
                if (f[i] is not Label) return false;
            Array.Clear(parts, 0, parts.Length);
            Put(ResultPart.Result, f[0]);
            Put(ResultPart.WhitePanel, f[1]);
            Put(ResultPart.BlackPanel, f[2]);
            Put(ResultPart.Back, f[3]);
            Put(ResultPart.Replay, f[4]);
            Put(ResultPart.Title, f[5]);
            Put(ResultPart.CardFront, f[6]);
            Put(ResultPart.CardBack, f[7]);
            Put(ResultPart.FinalSlabBack, f[8]);
            Put(ResultPart.HighSlabBack, f[9]);
            Put(ResultPart.FinalSlab, f[10]);
            Put(ResultPart.HighSlab, f[11]);
            Put(ResultPart.FinalText, f[12]);
            Put(ResultPart.HighLabel, f[13]);
            scores = new[] { (Label)f[14], (Label)f[16], (Label)f[15], (Label)f[17] };
            return true;
        }

        private void Put(ResultPart part, VisualElement element) => parts[(int)part] = element;

        // A button group: the bars group (2 bars) and its Label.
        private static bool IsButton(VisualElement e) => e.childCount == 2 && e[0].childCount == 2 && e[1] is Label;

        // A wrapper around the items, sized to fit them all, placed where the first item was.
        // Each item keeps its size, and its right/bottom are cleared, so items placed by percentages (the win cards) stay as they were.
        private VisualElement Group(params VisualElement[] items)
        {
            Rect bounds = items[0].layout;
            foreach (VisualElement item in items)
            {
                Rect r = item.layout;
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin),
                                         Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax));
            }

            var group = new VisualElement { pickingMode = PickingMode.Ignore };
            group.style.position = Position.Absolute;
            group.style.left = bounds.x;
            group.style.top = bounds.y;
            group.style.width = bounds.width;
            group.style.height = bounds.height;
            frame.Insert(frame.IndexOf(items[0]), group);
            foreach (VisualElement item in items)
            {
                Rect r = item.layout;
                item.style.left = r.x - bounds.x;
                item.style.top = r.y - bounds.y;
                item.style.right = StyleKeyword.Auto;
                item.style.bottom = StyleKeyword.Auto;
                item.style.width = r.width;
                item.style.height = r.height;
                group.Add(item);
            }
            return group;
        }
    }
}
