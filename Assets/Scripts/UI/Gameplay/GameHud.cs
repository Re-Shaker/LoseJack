using System;
using System.Collections.Generic;
using System.Linq;
using LoseJack.Audio;
using LoseJack.Core;
using LoseJack.Deck;
using LoseJack.Economy;
using PrimeTween;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>
    /// The game table HUD imported from Figma (TableBoard.uxml): totals, money, vault, lose streak, target, the action buttons
    /// and the cards. It only listens to GameManager / VaultEconomy events and calls GameManager; all motion comes from a
    /// GameHudAnimation asset. Betting shows BET and ALL IN (BET opens the 75% / 50% / 25% chips, ALL IN is hold-to-confirm);
    /// once the bet is placed they leave and HIT / STAND / DOUBLE come in, usable on the player's turn. The entrance plays as
    /// the transition reveals the table. Each hand's result plays a reaction (stamps, wobbles, a table shake), and the
    /// badges idle (Juice).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        private static readonly int[] ChipPercents = { 75, 50, 25 };

        // A readout: its body (stamped, shaken) and its red shadow number (lags behind, trembles).
        private class Badge
        {
            public Juice body, shadow;

            public void Stamp(StampMotion stamp, KickMotion lag)
            {
                body.Stamp(stamp);
                shadow.Kick(lag);
            }
        }

        [SerializeField] private GameManager gameManager;

        [Tooltip("Motion of the whole HUD. Required.")]
        [SerializeField] private GameHudAnimation animations;

        [Tooltip("The card images. Required.")]
        [SerializeField] private CardArt cardArt;

        [Tooltip("Scene the back arrow (top left) loads under the transition. It must be in Build Settings.")]
        [SerializeField] private string menuScene = "MainMenu";

        private VisualElement frame, betGroup, actionGroup, chipGroup;
        private readonly VisualElement[] parts = new VisualElement[Enum.GetValues(typeof(HudPart)).Length];
        private ActionButton back, bet, allIn, hit, stand, doubleDown;
        private ActionButton[] chips, buttons;
        private Label[] dealerTotal, playerTotal, streakLabels;
        private HandView dealerHand, playerHand;
        private MoneyCounter wallet, vault, target;
        private RandomMover[] stripes;
        private Juice table;
        private Badge dealerBadge, playerBadge, moneyBadge, vaultBadge, streakBadge, targetBadge;
        private readonly Dictionary<HudPart, Juice> partJuice = new();
        private readonly List<Juice> juices = new();
        private readonly Dictionary<Label, Color> totalColors = new(); // the totals' own colors, put back after a bust flash
        private Sequence entrance, actionMotion, inMotion, chipMotion, reaction;
        private Tween swapIn;
        private int streakShown;
        private float nextBeat;
        private bool ready, entered, enterWhenReady, betShown, chipsOpen, subscribed, started, leaving;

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
            //   [8]-[13] cards drawn in Figma (removed: the hands replace them)
            //   [14] money: [2] shadow Label, [3] Label    [15] vault: [0]-[2] star, [3] shadow Label, [4] Label
            //   [16][0] action stack: [0] [1] backdrop, [2] HIT / DOUBLE / STAND, [3] BET / ALL IN / chips (75% 50% 25%)
            //           each button: white slab, dark slab, label image; each chip: slab, label image
            //   [17] lose streak: [2] shadow Label, [3] Label    [18] target: [2] shadow Label, [3] Label
            frame = root.childCount > 0 ? root[0] : null;
            if (!LayoutMatches())
            {
                Debug.LogError("GameHud: TableBoard.uxml doesn't match the expected layout (19 layers: background, lightning, " +
                               "back arrow, 2 totals, 6 cards, money, vault, the action stack, lose streak, target).", this);
                frame = null;
                return;
            }

            // Laid out once, invisibly, before setup; it stays invisible until the entrance.
            frame.style.opacity = 0f;
            frame.RegisterCallbackOnce<GeometryChangedEvent>(_ => Setup());
            ready = false;
            entered = false;
            leaving = false;
            enterWhenReady = started; // turned off and on again: the entrance replays (Start only runs once)

            gameManager.StateChanged += OnStateChanged;
            gameManager.BetPlaced += OnBetPlaced;
            gameManager.TableCleared += OnTableCleared;
            gameManager.CardDealt += OnCardDealt;
            gameManager.HoleCardRevealed += OnHoleCardRevealed;
            gameManager.HandResolved += OnHandResolved;
            Economy.Changed += OnEconomyChanged;
            subscribed = true;
        }

        private void Setup()
        {
            if (frame == null) return;
            VisualElement[] f = frame.Children().ToArray();
            frame.style.overflow = Overflow.Hidden; // the background and the lightning hang off-screen
            frame.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);

            // Pivots of the badges (pixels inside each badge), read before anything is re-parented.
            Vector2 dealerPivot = PivotOf(f[6][5], f[6]), playerPivot = PivotOf(f[7][5], f[7]), moneyPivot = PivotOf(f[14][3], f[14]);
            Vector2 vaultPivot = PivotOf(f[15][0], f[15]), streakPivot = PivotOf(f[17][3], f[17]), targetPivot = PivotOf(f[18][3], f[18]);

            VisualElement stack = f[16][0];
            actionGroup = stack[2];
            betGroup = stack[3];
            chipGroup = betGroup[2];

            parts[(int)HudPart.Stripes] = f[0][1];
            parts[(int)HudPart.Lightning] = Wrap(f[1], f[2], f[3], f[4]);
            VisualElement backRoot = WrapBox(f[5]);
            parts[(int)HudPart.BackButton] = backRoot;
            parts[(int)HudPart.DealerBadge] = f[6];
            parts[(int)HudPart.PlayerBadge] = f[7];
            parts[(int)HudPart.MoneyBadge] = f[14];
            parts[(int)HudPart.VaultBadge] = f[15];
            parts[(int)HudPart.StreakBadge] = f[17];
            parts[(int)HudPart.TargetBadge] = f[18];
            parts[(int)HudPart.Backdrop] = Wrap(stack[0], stack[1]);
            parts[(int)HudPart.Bet] = betGroup[0];
            parts[(int)HudPart.AllIn] = betGroup[1];
            parts[(int)HudPart.Chip75] = chipGroup[0];
            parts[(int)HudPart.Chip50] = chipGroup[1];
            parts[(int)HudPart.Chip25] = chipGroup[2];
            parts[(int)HudPart.Hit] = actionGroup[0];
            parts[(int)HudPart.Double] = actionGroup[1];
            parts[(int)HudPart.Stand] = actionGroup[2];

            // Buttons take the pointer on a box fitted to their slant (HitBox); chips on their label; back arrow on its fixed wrapper.
            ButtonMotion b = animations.buttons;
            back = new ActionButton(backRoot, backRoot, b, clickSound: UISound.Back);
            back.Clicked += BackToMenu;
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
            buttons = new[] { back, bet, allIn, hit, stand, doubleDown }.Concat(chips).ToArray();

            VisualElement dealerBox = f[6][5], playerBox = f[7][5];
            dealerTotal = new[] { (Label)dealerBox[0], (Label)dealerBox[1] };
            playerTotal = new[] { (Label)playerBox[0], (Label)playerBox[1] };
            streakLabels = new[] { (Label)f[17][2], (Label)f[17][3] };
            totalColors[dealerTotal[1]] = dealerTotal[1].resolvedStyle.color;
            totalColors[playerTotal[1]] = playerTotal[1].resolvedStyle.color;
            Label walletShadow = (Label)f[14][2], vaultShadow = (Label)f[15][3], targetShadow = (Label)f[18][2];
            wallet = new MoneyCounter(walletShadow, (Label)f[14][3]);
            vault = new MoneyCounter(vaultShadow, (Label)f[15][4]);
            target = new MoneyCounter(targetShadow, (Label)f[18][3]);
            ReadoutMotion readouts = animations.readouts;
            wallet.Finished += () => moneyBadge.body.Wobble(readouts.rollEnd);
            vault.Finished += () => vaultBadge.body.Wobble(readouts.rollEnd);

            // The six cards drawn in Figma only show the layout. The hands go on a layer in their place in the draw order.
            for (int i = 8; i <= 13; i++) f[i].RemoveFromHierarchy();
            VisualElement cardLayer = FullFrame();
            frame.Insert(frame.IndexOf(f[14]), cardLayer);
            dealerHand = new HandView(cardLayer, cardArt, animations.cards, dealer: true);
            playerHand = new HandView(cardLayer, cardArt, animations.cards, dealer: false);
            dealerHand.TotalChanged += () => ShowTotal(dealerTotal, dealerBadge, dealerHand.Total);
            playerHand.TotalChanged += () =>
            {
                ShowTotal(playerTotal, playerBadge, playerHand.Total);
                RefreshButtons(); // a bust locks HIT / STAND / DOUBLE
            };
            dealerHand.CardLanded += () => table.Shake(animations.cardLandTrauma, animations.shake);
            playerHand.CardLanded += () => table.Shake(animations.cardLandTrauma, animations.shake);

            // Juice layers (from here on, look elements up by reference, not by position: the wrappers move them).
            // Each badge part gets an inner wrapper (its idle and reactions; the entrance moves the part itself),
            // each shadow number its own wrapper (it lags and trembles), each total its number box. The whole table goes in
            // one wrapper that shakes, inside the frame that clips it.
            juices.Clear();
            partJuice.Clear();
            AddPartJuice(HudPart.DealerBadge, dealerPivot);
            AddPartJuice(HudPart.PlayerBadge, playerPivot);
            AddPartJuice(HudPart.MoneyBadge, moneyPivot);
            AddPartJuice(HudPart.VaultBadge, vaultPivot);
            AddPartJuice(HudPart.StreakBadge, streakPivot);
            AddPartJuice(HudPart.TargetBadge, targetPivot);
            AddPartJuice(HudPart.Lightning, null);
            dealerBadge = new Badge { body = AddJuice(dealerBox), shadow = AddJuice(Wrap(dealerTotal[0])) };
            playerBadge = new Badge { body = AddJuice(playerBox), shadow = AddJuice(Wrap(playerTotal[0])) };
            moneyBadge = new Badge { body = partJuice[HudPart.MoneyBadge], shadow = AddJuice(Wrap(walletShadow)) };
            vaultBadge = new Badge { body = partJuice[HudPart.VaultBadge], shadow = AddJuice(Wrap(vaultShadow)) };
            streakBadge = new Badge { body = partJuice[HudPart.StreakBadge], shadow = AddJuice(Wrap(streakLabels[0])) };
            targetBadge = new Badge { body = partJuice[HudPart.TargetBadge], shadow = AddJuice(Wrap(targetShadow)) };
            table = AddJuice(Wrap(frame.Children().ToArray()));
            foreach (HudIdle loop in animations.idle)
                if (partJuice.TryGetValue(loop.part, out Juice juice)) juice.Breathe(loop.motion);

            stripes = f[0][1].Children().Select(s => new RandomMover(s, animations.stripes)).ToArray();

            SetTotal(dealerTotal, 0);
            SetTotal(playerTotal, 0);
            wallet.Set(Economy.Wallet);
            vault.Set(Economy.VaultAmount);
            target.Set(Economy.CurrentQuotaTarget);
            streakShown = -1;
            ShowStreak(Economy.LossStreak, animate: false);

            betShown = gameManager.CurrentState != GameState.PlayerTurn && gameManager.CurrentState != GameState.Dealing;
            betGroup.style.display = DisplayStyle.None;
            actionGroup.style.display = DisplayStyle.None;
            ShowGroup(betShown ? betGroup : actionGroup);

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

        // The back arrow: loads the menu under the transition, or at once without one. Ignored while a wipe plays.
        private void BackToMenu()
        {
            if (string.IsNullOrEmpty(menuScene)) return;
            TransitionScreen transition = TransitionScreen.Instance;
            if (transition && transition.IsPlaying) return;
            leaving = true;
            back.Interactive = false;
            if (!transition || !transition.Play(menuScene)) SceneManager.LoadScene(menuScene);
        }

        private void OnRevealing()
        {
            TransitionScreen.Instance.Revealing -= OnRevealing;
            PlayEntrance();
        }

        private void Update()
        {
            if (!ready) return;
            foreach (Juice juice in juices) juice.Tick();

            // Close to the target, it beats like a heart.
            ReadoutMotion r = animations.readouts;
            if (entered && target.Target > 0 && wallet.Target >= r.heartbeatFrom * target.Target && Time.unscaledTime >= nextBeat)
            {
                targetBadge.body.Stamp(r.heartbeat);
                nextBeat = Time.unscaledTime + r.beatSeconds;
            }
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
                gameManager.HandResolved -= OnHandResolved;
                Economy.Changed -= OnEconomyChanged;
                subscribed = false;
            }
            if (ready)
            {
                entrance.Stop();
                actionMotion.Stop();
                inMotion.Stop();
                swapIn.Stop();
                chipMotion.Stop();
                reaction.Stop();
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
            leaving = false;
            back.Reset();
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
            if (!ready) return;
            if (isAllIn) table.Shake(animations.allInTrauma, animations.shake);
            SwapActions(betting: false);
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

        // Money changes outside a hand's result: a bet or a double (the wallet drains), a new quota (target, vault, streak).
        // A result's changes come with HandResolved right after (the state is Resolving), which plays them in order.
        private void OnEconomyChanged()
        {
            if (!ready) return;
            RefreshButtons(); // DOUBLE depends on the wallet
            if (gameManager.CurrentState == GameState.Resolving) return;

            MoneyMotion m = animations.money;
            int w = Economy.Wallet, v = Economy.VaultAmount;
            RollVault(v, v > vault.Target ? m.vaultFill : m.vaultDrain);
            RollWallet(w, w < wallet.Target ? m.walletDrain : m.walletFill);
            if (Economy.CurrentQuotaTarget != target.Target)
            {
                target.Set(Economy.CurrentQuotaTarget);
                targetBadge.Stamp(animations.readouts.targetChange, animations.results.shadowLag);
            }
            ShowStreak(Economy.LossStreak, animate: true);
        }

        // The table reacts to the result, then the money moves. A loss feeds the vault (it gulps) and the streak slams up;
        // a shatter squashes the vault, bursts it, drains it, then fills the wallet.
        private void OnHandResolved(HandResult result)
        {
            if (!ready) return;
            ResultMotion m = animations.results;
            MoneyMotion money = animations.money;
            int w = Economy.Wallet, v = Economy.VaultAmount, streak = Economy.LossStreak;
            reaction.Stop();
            reaction = Sequence.Create(useUnscaledTime: true);

            switch (result.Outcome)
            {
                case HandOutcome.Push:
                    dealerBadge.body.Kick(m.pushNudge, -1f);
                    playerBadge.body.Kick(m.pushNudge);
                    RollWallet(w, money.walletFill);
                    break;

                case HandOutcome.Loss:
                    if (result.PlayerTotal <= 21) dealerBadge.Stamp(m.lossDealer, m.shadowLag); // a bust already shook
                    playerHand.Dim(m.lossCardOpacity, m.lossCardDrop, m.lossCards, m.lossCardHold);
                    table.Shake(m.lossTrauma, animations.shake);
                    reaction.InsertCallback(m.lossToVault, () =>
                    {
                        vaultBadge.Stamp(m.vaultGulp, m.shadowLag);
                        vaultBadge.body.Wobble(m.vaultWobble);
                        RollVault(v, money.vaultFill);
                    });
                    reaction.InsertCallback(m.lossToVault + m.vaultToStreak, () => ShowStreak(streak, animate: true));
                    RollWallet(w, money.walletFill);
                    break;

                case HandOutcome.Win:
                    playerBadge.Stamp(m.win, m.shadowLag);
                    partJuice[HudPart.PlayerBadge].Kick(m.winBadgeKick);
                    playerHand.Cheer(m.cheerLift, m.cheerStagger, m.cheerSeconds);
                    table.Shake(m.winTrauma, animations.shake);
                    reaction.InsertCallback(m.winToMoney, () => RollWallet(w, money.walletFill));
                    ShowStreak(streak, animate: true);
                    break;

                case HandOutcome.Shatter:
                    playerBadge.Stamp(m.shatterTotal, m.shadowLag);
                    playerHand.Cheer(m.cheerLift, m.cheerStagger, m.cheerSeconds);
                    vaultBadge.body.Stamp(m.shatterSquash);
                    float burst = m.shatterSquash.hold + m.shatterSquash.settle;
                    reaction.InsertCallback(burst, () =>
                    {
                        vaultBadge.Stamp(m.shatterBurst, m.shadowLag);
                        vaultBadge.body.Wobble(m.shatterWobble);
                        table.Shake(result.WasAllIn ? m.allInShatterTrauma : m.shatterTrauma, animations.shake);
                        RollVault(v, money.vaultDrain);
                        ShowStreak(streak, animate: true); // the streak was spent on the payout
                    });
                    reaction.InsertCallback(burst + money.vaultDrain.startDelay + money.vaultDrain.duration, () => RollWallet(w, money.walletFill));
                    break;
            }
        }

        private void RollWallet(int value, TweenSettings timing)
        {
            if (value == wallet.Target) return;
            wallet.RollTo(value, timing);
            moneyBadge.body.Stamp(animations.readouts.rollStart);
        }

        private void RollVault(int value, TweenSettings timing)
        {
            if (value != vault.Target) vault.RollTo(value, timing);
        }

        // Up: the number slams in and the table shakes. Back to 0: the badge collapses and pops back.
        // From ReadoutMotion.trembleFrom on, the red shadow trembles harder with each step.
        private void ShowStreak(int streak, bool animate)
        {
            if (streak == streakShown) return;
            bool up = streak > streakShown;
            streakShown = streak;
            foreach (Label label in streakLabels) label.text = $"x{streak}";

            ReadoutMotion r = animations.readouts;
            if (animate && up)
            {
                streakBadge.Stamp(r.streakUp, animations.results.shadowLag);
                table.Shake(r.streakTrauma * streak, animations.shake);
            }
            else if (animate) streakBadge.body.Stamp(r.streakReset);

            float tremble = streak >= r.trembleFrom ? Mathf.Min(r.trembleMax, r.trembleBase + r.tremblePerStep * (streak - r.trembleFrom)) : 0f;
            streakBadge.shadow.Tremble(tremble, r.trembleStep);
        }

        // The shown group leaves; shortly before it's gone (swapOverlap), the other one comes in.
        private void SwapActions(bool betting)
        {
            if (betShown == betting) return;
            betShown = betting;
            actionMotion.Stop();
            inMotion.Stop();
            swapIn.Stop();
            chipMotion.Stop();
            RefreshButtons();
            VisualElement leaving = betting ? actionGroup : betGroup;
            actionMotion = UIMotion.Play(betting ? animations.actionsOut : animations.betOut, parts, toPose: true);
            actionMotion.OnComplete(leaving, g => g.style.display = DisplayStyle.None);
            float inAt = Mathf.Max(0f, actionMotion.durationTotal - animations.swapOverlap);
            swapIn = Tween.Delay(this, inAt, h =>
            {
                h.ShowGroup(h.betShown ? h.betGroup : h.actionGroup);
                h.inMotion = UIMotion.Play(h.betShown ? h.animations.betIn : h.animations.actionsIn, h.parts);
            }, useUnscaledTime: true);
        }

        // Shows a group at rest with its buttons reset: the chips closed, or HIT / STAND / DOUBLE locked-looking
        // (they unlock with a punch when the player's turn starts).
        private void ShowGroup(VisualElement group)
        {
            group.style.display = DisplayStyle.Flex;
            bool bets = group == betGroup;
            int first = bets ? (int)HudPart.Bet : (int)HudPart.Hit, last = bets ? (int)HudPart.Chip25 : (int)HudPart.Stand;
            for (int p = first; p <= last; p++) ToRest(parts[p]);
            if (bets)
            {
                chipsOpen = false;
                chipGroup.style.display = DisplayStyle.None;
                foreach (ActionButton button in chips.Append(bet).Append(allIn)) button.Reset();
            }
            else
            {
                foreach (ActionButton button in new[] { hit, stand, doubleDown })
                {
                    button.Reset();
                    button.Locked = true;
                }
            }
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
            back.Interactive = entered && !leaving && gameManager.CurrentState != GameState.GameOver;
            GameState state = gameManager.CurrentState;
            bool betting = entered && betShown && state == GameState.Betting;
            bet.Interactive = betting;
            allIn.Interactive = betting;
            foreach (ActionButton chip in chips) chip.Interactive = betting && chipsOpen;

            bool turn = entered && !betShown && state == GameState.PlayerTurn;
            hit.Interactive = turn;
            stand.Interactive = turn;
            doubleDown.Interactive = turn && gameManager.CanDoubleDown;
            // During a deal they keep their look, so a Hit doesn't make them flicker; after a bust they fade at once.
            if (state == GameState.Dealing && playerHand.Total <= 21) return;
            int unlocked = 0;
            foreach (ActionButton button in new[] { hit, stand, doubleDown })
            {
                bool locked = !button.Interactive;
                if (button.Locked && !locked) button.Punch(unlocked++ * animations.buttons.unlockStagger);
                button.Locked = locked;
            }
        }

        // A rotated box from the asset, added as the button's first child (the label stays last). Falls back to the dark slab.
        private VisualElement HitArea(HudPart part, VisualElement button)
        {
            HitBox box = animations.hitBoxes.FirstOrDefault(x => x.part == part);
            if (box == null) return button[1];
            var hitBox = new VisualElement { pickingMode = PickingMode.Position };
            hitBox.style.position = Position.Absolute;
            hitBox.style.left = box.center.x - box.size.x * 0.5f;
            hitBox.style.top = box.center.y - box.size.y * 0.5f;
            hitBox.style.width = box.size.x;
            hitBox.style.height = box.size.y;
            hitBox.style.rotate = new Rotate(new Angle(box.angle, AngleUnit.Degree));
            if (animations.showHitBoxes) hitBox.style.backgroundColor = new Color(0f, 1f, 0f, 0.35f);
            button.Insert(0, hitBox);
            return hitBox;
        }

        // A total changes: it's stamped; over 21 it also shakes and flashes red.
        private void ShowTotal(Label[] labels, Badge badge, int total)
        {
            if (labels[1].text == total.ToString()) return;
            SetTotal(labels, total);
            badge.Stamp(animations.readouts.totalChange, animations.results.shadowLag);
            if (total <= 21) return;
            ResultMotion m = animations.results;
            badge.body.Shake(1f, m.bustShake);
            Label number = labels[1];
            Color own = totalColors[number];
            number.style.color = m.bustTint;
            // Back to its own color (clearing the style would also drop the white set in the UXML).
            Tween.Delay(number, m.bustTintSeconds, l => l.style.color = own, useUnscaledTime: true);
        }

        private static void SetTotal(Label[] labels, int total)
        {
            foreach (Label label in labels) label.text = total.ToString();
        }

        private bool LayoutMatches()
        {
            if (frame == null || frame.childCount != 19) return false;
            if (frame[0].childCount != 2 || frame[0][1].childCount == 0) return false;
            for (int i = 6; i <= 7; i++)
                if (frame[i].childCount != 7 || frame[i][5].childCount != 2 || frame[i][5][0] is not Label || frame[i][5][1] is not Label) return false;

            if (frame[16].childCount != 1) return false;
            VisualElement stack = frame[16][0];
            if (stack.childCount != 4 || stack[2].childCount != 3 || stack[3].childCount != 3 || stack[3][2].childCount != 3) return false;
            if (stack[2].Children().Any(b => b.childCount != 3) || stack[3][0].childCount != 3 || stack[3][1].childCount != 3) return false;
            if (stack[3][2].Children().Any(c => c.childCount != 2)) return false;

            if (frame[14].childCount != 7 || frame[14][2] is not Label || frame[14][3] is not Label) return false;
            if (frame[15].childCount != 6 || frame[15][3] is not Label || frame[15][4] is not Label) return false;
            if (frame[17].childCount != 5 || frame[17][2] is not Label || frame[17][3] is not Label) return false;
            return frame[18].childCount == 7 && frame[18][2] is Label && frame[18][3] is Label;
        }

        // The center of an element in pixels inside space (call before re-parenting anything: it reads the current layout).
        private static Vector2 PivotOf(VisualElement e, VisualElement space) => space.WorldToLocal(e.worldBound.center);

        // The part's children go in a full-size wrapper with a Juice (pivot in pixels inside the part; null: the center).
        private void AddPartJuice(HudPart part, Vector2? pivot)
        {
            VisualElement p = parts[(int)part];
            partJuice[part] = AddJuice(Wrap(p.Children().ToArray()), pivot);
        }

        private Juice AddJuice(VisualElement element, Vector2? pivot = null)
        {
            var juice = new Juice(element, pivot);
            juices.Add(juice);
            return juice;
        }

        // A wrapper with the item's resolved box, placed where it was, with the item filling it (so the wrapper can move or take the pointer while the item animates inside).
        private static VisualElement WrapBox(VisualElement item)
        {
            VisualElement parent = item.parent;
            Rect r = item.layout, p = parent.layout;
            var wrapper = new VisualElement { pickingMode = PickingMode.Ignore };
            wrapper.style.position = Position.Absolute;
            if (p.width > 0f && p.height > 0f)
            {
                wrapper.style.left = Length.Percent(r.x / p.width * 100f);
                wrapper.style.top = Length.Percent(r.y / p.height * 100f);
                wrapper.style.width = Length.Percent(r.width / p.width * 100f);
                wrapper.style.height = Length.Percent(r.height / p.height * 100f);
            }
            else
            {
                wrapper.style.left = r.x;
                wrapper.style.top = r.y;
                wrapper.style.width = r.width;
                wrapper.style.height = r.height;
            }
            parent.Insert(parent.IndexOf(item), wrapper);
            item.style.position = Position.Absolute;
            item.style.left = 0f;
            item.style.top = 0f;
            item.style.right = StyleKeyword.Auto;
            item.style.bottom = StyleKeyword.Auto;
            item.style.width = Length.Percent(100f);
            item.style.height = Length.Percent(100f);
            wrapper.Add(item);
            return wrapper;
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
