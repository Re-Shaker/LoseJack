using System;
using System.Linq;
using LoseJack.Core;
using LoseJack.Deck;
using LoseJack.Economy;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>
    /// The game table HUD imported from Figma (TableBoard.uxml): totals, money, vault, the action buttons and the cards.
    /// It only listens to GameManager / VaultEconomy events and calls GameManager; all motion comes from a GameHudAnimation asset.
    /// Betting shows BET and ALL IN (BET opens the 75% / 50% / 25% chips, ALL IN is hold-to-confirm); once the bet is placed
    /// they leave and HIT / STAND / DOUBLE come in, usable on the player's turn. The entrance plays as the transition reveals the table.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        private static readonly int[] ChipPercents = { 75, 50, 25 };

        [SerializeField] private GameManager gameManager;

        [Tooltip("Motion of the whole HUD. Required.")]
        [SerializeField] private GameHudAnimation animations;

        [Tooltip("The card images. Required.")]
        [SerializeField] private CardArt cardArt;

        private VisualElement frame, betGroup, actionGroup, chipGroup, dealerBox, playerBox;
        private readonly VisualElement[] parts = new VisualElement[Enum.GetValues(typeof(HudPart)).Length];
        private ActionButton bet, allIn, hit, stand, doubleDown;
        private ActionButton[] chips, buttons;
        private Label[] dealerTotal, playerTotal;
        private HandView dealerHand, playerHand;
        private MoneyCounter wallet, vault;
        private RandomMover[] stripes;
        private Sequence entrance, actionMotion, chipMotion;
        private Tween dealerPop, playerPop;
        private bool ready, entered, enterWhenReady, betShown, chipsOpen, subscribed, started;

        private VaultEconomy Economy => gameManager.VaultEconomy;

        private void OnEnable()
        {
            if (!gameManager || !animations || !cardArt)
            {
                Debug.LogError("GameHud: assign the GameManager, a GameHudAnimation and a CardArt asset.", this);
                return;
            }
            if (Economy == null)
            {
                Debug.LogError("GameHud: the GameManager has no economy (is its GameConfig assigned?).", this);
                return;
            }

            var document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            root.Clear();
            document.visualTreeAsset.CloneTree(root);

            // The Figma connector gives elements no names, so they are found by position.
            // If the layer order of the Figma frame changes, update these lookups.
            //   frame
            //   [0] background: [0] felt, [1] stripes (8)    [1]-[4] lightning column    [5] back arrow
            //   [6] dealer total / [7] player total: [0]-[3] plates, [4] "DEALER"/"PLAYER", [5] number (shadow Label, Label), [6] "TOTAL"
            //   [8][0] action stack: [0] [1] backdrop, [2] HIT / DOUBLE / STAND, [3] BET / ALL IN / chips (75% 50% 25%)
            //          each button: white slab, dark slab, label image; each chip: slab, label image
            //   [9]-[14] cards drawn in Figma (removed: the hands replace them)
            //   [15] money: [2] shadow Label, [3] Label    [16] vault: [3] shadow Label, [4] Label
            frame = root.childCount > 0 ? root[0] : null;
            if (!LayoutMatches())
            {
                Debug.LogError("GameHud: TableBoard.uxml doesn't match the expected layout (17 layers: background, lightning, " +
                               "back arrow, 2 totals, the action stack, 6 cards, money, vault).", this);
                frame = null;
                return;
            }

            // Laid out once, invisibly, before setup; it stays invisible until the entrance.
            frame.style.opacity = 0f;
            frame.RegisterCallbackOnce<GeometryChangedEvent>(_ => Setup());
            ready = false;
            entered = false;
            enterWhenReady = started; // turned off and on again: the entrance replays (Start only runs once)

            gameManager.StateChanged += OnStateChanged;
            gameManager.BetPlaced += OnBetPlaced;
            gameManager.TableCleared += OnTableCleared;
            gameManager.CardDealt += OnCardDealt;
            gameManager.HoleCardRevealed += OnHoleCardRevealed;
            Economy.Changed += OnEconomyChanged;
            subscribed = true;
        }

        private void Setup()
        {
            if (frame == null) return;
            VisualElement[] f = frame.Children().ToArray();
            frame.style.overflow = Overflow.Hidden; // the background and the lightning hang off-screen
            frame.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);

            VisualElement stack = f[8][0];
            actionGroup = stack[2];
            betGroup = stack[3];
            chipGroup = betGroup[2];

            parts[(int)HudPart.Stripes] = f[0][1];
            parts[(int)HudPart.Lightning] = Wrap(f[1], f[2], f[3], f[4]);
            parts[(int)HudPart.BackButton] = f[5];
            parts[(int)HudPart.DealerBadge] = f[6];
            parts[(int)HudPart.PlayerBadge] = f[7];
            parts[(int)HudPart.MoneyBadge] = f[15];
            parts[(int)HudPart.VaultBadge] = f[16];
            parts[(int)HudPart.Backdrop] = Wrap(stack[0], stack[1]);
            parts[(int)HudPart.Bet] = betGroup[0];
            parts[(int)HudPart.AllIn] = betGroup[1];
            parts[(int)HudPart.Chip75] = chipGroup[0];
            parts[(int)HudPart.Chip50] = chipGroup[1];
            parts[(int)HudPart.Chip25] = chipGroup[2];
            parts[(int)HudPart.Hit] = actionGroup[0];
            parts[(int)HudPart.Double] = actionGroup[1];
            parts[(int)HudPart.Stand] = actionGroup[2];

            // Buttons take the pointer on a box fitted to their slant (HitBox); chips on their label.
            ButtonMotion b = animations.buttons;
            bet = new ActionButton(betGroup[0], HitArea(HudPart.Bet, betGroup[0]), b);
            bet.Clicked += ToggleChips;
            allIn = new ActionButton(betGroup[1], HitArea(HudPart.AllIn, betGroup[1]), b, hold: true);
            allIn.Clicked += () => gameManager.PlaceBet(0, true);
            chips = new ActionButton[3];
            for (int i = 0; i < 3; i++)
            {
                int percent = ChipPercents[i];
                chips[i] = new ActionButton(chipGroup[i], chipGroup[i][1], b);
                chips[i].Clicked += () => gameManager.PlaceBetPercent(percent);
            }
            hit = new ActionButton(actionGroup[0], HitArea(HudPart.Hit, actionGroup[0]), b);
            hit.Clicked += gameManager.Hit;
            doubleDown = new ActionButton(actionGroup[1], HitArea(HudPart.Double, actionGroup[1]), b);
            doubleDown.Clicked += gameManager.DoubleDown;
            stand = new ActionButton(actionGroup[2], HitArea(HudPart.Stand, actionGroup[2]), b);
            stand.Clicked += gameManager.Stand;
            buttons = new[] { bet, allIn, hit, stand, doubleDown }.Concat(chips).ToArray();

            dealerBox = f[6][5];
            playerBox = f[7][5];
            dealerTotal = new[] { (Label)dealerBox[0], (Label)dealerBox[1] };
            playerTotal = new[] { (Label)playerBox[0], (Label)playerBox[1] };
            wallet = new MoneyCounter((Label)f[15][2], (Label)f[15][3]);
            vault = new MoneyCounter((Label)f[16][3], (Label)f[16][4]);

            // The six cards drawn in Figma only show the layout. The hands go on a layer in their place in the draw order.
            for (int i = 9; i <= 14; i++) f[i].RemoveFromHierarchy();
            VisualElement cardLayer = FullFrame();
            frame.Insert(frame.IndexOf(f[15]), cardLayer);
            dealerHand = new HandView(cardLayer, cardArt, animations.cards, dealer: true);
            playerHand = new HandView(cardLayer, cardArt, animations.cards, dealer: false);
            dealerHand.TotalChanged += () => ShowTotal(dealerTotal, dealerBox, dealerHand.Total, ref dealerPop);
            playerHand.TotalChanged += () => ShowTotal(playerTotal, playerBox, playerHand.Total, ref playerPop);

            stripes = f[0][1].Children().Select(s => new RandomMover(s, animations.stripes)).ToArray();

            SetTotal(dealerTotal, 0);
            SetTotal(playerTotal, 0);
            wallet.Set(Economy.Wallet);
            vault.Set(Economy.VaultAmount);
            betShown = gameManager.CurrentState != GameState.PlayerTurn && gameManager.CurrentState != GameState.Dealing;
            ShowGroup();

            ready = true;
            if (enterWhenReady) PlayEntrance();
        }

        private void Start()
        {
            started = true;
            // Arrived from the menu: the wipe is still covering the screen, so the entrance starts as it reveals the table.
            // Played directly (no wipe running): open with the transition's reveal, or at once without a transition.
            TransitionScreen transition = TransitionScreen.Instance;
            if (transition && transition.IsPlaying) transition.Revealing += OnRevealing;
            else if (transition) transition.Reveal(PlayEntrance);
            else PlayEntrance();
        }

        private void OnRevealing()
        {
            TransitionScreen.Instance.Revealing -= OnRevealing;
            PlayEntrance();
        }

        private void OnDisable()
        {
            if (TransitionScreen.Instance) TransitionScreen.Instance.Revealing -= OnRevealing;
            if (subscribed)
            {
                gameManager.StateChanged -= OnStateChanged;
                gameManager.BetPlaced -= OnBetPlaced;
                gameManager.TableCleared -= OnTableCleared;
                gameManager.CardDealt -= OnCardDealt;
                gameManager.HoleCardRevealed -= OnHoleCardRevealed;
                Economy.Changed -= OnEconomyChanged;
                subscribed = false;
            }
            if (ready)
            {
                entrance.Stop();
                actionMotion.Stop();
                chipMotion.Stop();
                dealerPop.Stop();
                playerPop.Stop();
                foreach (RandomMover m in stripes) m.Stop();
                foreach (ActionButton button in buttons) button.Reset(); // also cancels an ALL IN hold, so it can't fire later
            }
            frame = null;
            ready = false;
        }

        /// <summary>Shows the HUD with its entrance (waits for the setup if it hasn't run yet).</summary>
        public void PlayEntrance()
        {
            if (frame == null) return;
            if (!ready)
            {
                enterWhenReady = true;
                return;
            }
            enterWhenReady = false;
            entered = false;
            RefreshButtons();

            entrance.Stop();
            foreach (VisualElement part in parts) ToRest(part);
            frame.style.opacity = 1f;
            foreach (RandomMover m in stripes) m.Play();
            entrance = UIMotion.Play(animations.enter, parts);
            entrance.OnComplete(this, h =>
            {
                h.entered = true;
                h.RefreshButtons();
            });
        }

        private void OnStateChanged(GameState state)
        {
            if (!ready) return;
            if (state == GameState.Betting) SwapActions(betting: true);
            RefreshButtons();
        }

        private void OnBetPlaced(int amount, bool isAllIn)
        {
            if (ready) SwapActions(betting: false);
        }

        private void OnTableCleared()
        {
            if (!ready) return;
            dealerHand.Clear();
            playerHand.Clear();
        }

        private void OnCardDealt(CardData card, bool toDealer, bool faceUp)
        {
            if (ready) (toDealer ? dealerHand : playerHand).Add(card, faceUp);
        }

        private void OnHoleCardRevealed()
        {
            if (ready) dealerHand.RevealHidden();
        }

        // The counters remember what they last showed, so the change tells which way the money went.
        // A shatter (vault down, wallet up) empties the vault first, then fills the wallet.
        private void OnEconomyChanged()
        {
            if (!ready) return;
            MoneyMotion m = animations.money;
            int w = Economy.Wallet, v = Economy.VaultAmount;
            bool shatter = v < vault.Target && w > wallet.Target;
            if (v != vault.Target) vault.RollTo(v, v > vault.Target ? m.vaultFill : m.vaultDrain);
            if (w != wallet.Target)
            {
                TweenSettings timing = w < wallet.Target ? m.walletDrain : m.walletFill;
                if (shatter) timing.startDelay += m.vaultDrain.startDelay + m.vaultDrain.duration;
                wallet.RollTo(w, timing);
            }
            RefreshButtons(); // DOUBLE depends on the wallet
        }

        // The shown group leaves, then the other one comes in.
        private void SwapActions(bool betting)
        {
            if (betShown == betting) return;
            betShown = betting;
            actionMotion.Stop();
            chipMotion.Stop();
            RefreshButtons();
            actionMotion = UIMotion.Play(betting ? animations.actionsOut : animations.betOut, parts, toPose: true);
            actionMotion.OnComplete(this, h =>
            {
                h.ShowGroup();
                h.actionMotion = UIMotion.Play(h.betShown ? h.animations.betIn : h.animations.actionsIn, h.parts);
            });
        }

        // Shows only the group of betShown, at rest, with the chips closed.
        private void ShowGroup()
        {
            betGroup.style.display = betShown ? DisplayStyle.Flex : DisplayStyle.None;
            actionGroup.style.display = betShown ? DisplayStyle.None : DisplayStyle.Flex;
            chipsOpen = false;
            chipGroup.style.display = DisplayStyle.None;
            for (int p = (int)HudPart.Bet; p <= (int)HudPart.Stand; p++) ToRest(parts[p]);
            foreach (ActionButton button in buttons) button.Reset();
            hit.Locked = stand.Locked = doubleDown.Locked = false; // they come in during the deal, unlocked-looking
            RefreshButtons();
        }

        private void ToggleChips()
        {
            chipsOpen = !chipsOpen;
            chipMotion.Stop();
            if (chipsOpen)
            {
                chipGroup.style.display = DisplayStyle.Flex;
                foreach (ActionButton chip in chips) chip.Reset();
                chipMotion = UIMotion.Play(animations.chipsIn, parts);
            }
            else
            {
                chipMotion = UIMotion.Play(animations.chipsOut, parts, toPose: true);
                chipMotion.OnComplete(this, h => { if (!h.chipsOpen) h.chipGroup.style.display = DisplayStyle.None; });
            }
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            if (!ready) return;
            GameState state = gameManager.CurrentState;
            bool betting = entered && betShown && state == GameState.Betting;
            bet.Interactive = betting;
            allIn.Interactive = betting;
            foreach (ActionButton chip in chips) chip.Interactive = betting && chipsOpen;

            bool turn = entered && !betShown && state == GameState.PlayerTurn;
            hit.Interactive = turn;
            stand.Interactive = turn;
            doubleDown.Interactive = turn && gameManager.CanDoubleDown;
            if (state == GameState.Dealing) return; // during a deal they keep their look, so a Hit doesn't make them flicker
            hit.Locked = !hit.Interactive;
            stand.Locked = !stand.Interactive;
            doubleDown.Locked = !doubleDown.Interactive;
        }

        // A rotated box from the asset, added as the button's first child (the label stays last). Falls back to the dark slab.
        private VisualElement HitArea(HudPart part, VisualElement button)
        {
            HitBox box = animations.hitBoxes.FirstOrDefault(x => x.part == part);
            if (box == null) return button[1];
            var hit = new VisualElement { pickingMode = PickingMode.Position };
            hit.style.position = Position.Absolute;
            hit.style.left = box.center.x - box.size.x * 0.5f;
            hit.style.top = box.center.y - box.size.y * 0.5f;
            hit.style.width = box.size.x;
            hit.style.height = box.size.y;
            hit.style.rotate = new Rotate(new Angle(box.angle, AngleUnit.Degree));
            button.Insert(0, hit);
            return hit;
        }

        private void ShowTotal(Label[] labels, VisualElement box, int total, ref Tween pop)
        {
            if (labels[1].text == total.ToString()) return;
            SetTotal(labels, total);
            pop.Stop();
            Vector3 big = Vector3.one * animations.totalPopScale;
            pop = Tween.Scale(box.transform, new TweenSettings<Vector3>(big, Vector3.one, animations.totalPop));
        }

        private static void SetTotal(Label[] labels, int total)
        {
            foreach (Label label in labels) label.text = total.ToString();
        }

        private bool LayoutMatches()
        {
            if (frame == null || frame.childCount != 17) return false;
            if (frame[0].childCount != 2 || frame[0][1].childCount == 0) return false;
            for (int i = 6; i <= 7; i++)
                if (frame[i].childCount != 7 || frame[i][5].childCount != 2 || frame[i][5][0] is not Label || frame[i][5][1] is not Label) return false;

            if (frame[8].childCount != 1) return false;
            VisualElement stack = frame[8][0];
            if (stack.childCount != 4 || stack[2].childCount != 3 || stack[3].childCount != 3 || stack[3][2].childCount != 3) return false;
            if (stack[2].Children().Any(b => b.childCount != 3) || stack[3][0].childCount != 3 || stack[3][1].childCount != 3) return false;
            if (stack[3][2].Children().Any(c => c.childCount != 2)) return false;

            if (frame[15].childCount != 7 || frame[15][2] is not Label || frame[15][3] is not Label) return false;
            return frame[16].childCount == 6 && frame[16][3] is Label && frame[16][4] is Label;
        }

        // A full-size wrapper around the items, placed where the first one was, so they move as one part.
        private static VisualElement Wrap(params VisualElement[] items)
        {
            VisualElement wrapper = FullFrame();
            VisualElement parent = items[0].parent;
            parent.Insert(parent.IndexOf(items[0]), wrapper);
            foreach (VisualElement item in items) wrapper.Add(item);
            return wrapper;
        }

        private static VisualElement FullFrame()
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.width = Length.Percent(100f);
            element.style.height = Length.Percent(100f);
            return element;
        }

        private void ToRest(VisualElement e)
        {
            if (e == null) return;
            e.style.translate = new Translate(0f, 0f);
            e.style.rotate = new Rotate(new Angle(0f, AngleUnit.Degree));
            e.style.scale = new Scale(Vector2.one);
            if (e != parts[(int)HudPart.Stripes]) e.style.opacity = 1f; // the stripes keep their Figma opacity
        }
    }
}
