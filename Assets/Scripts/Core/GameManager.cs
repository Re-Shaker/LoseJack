using System;
using System.Collections;
using System.Collections.Generic;
using LoseJack.Deck;
using LoseJack.Economy;
using UnityEngine;

namespace LoseJack.Core
{
    /// <summary>
    /// Runs the blackjack hands of a run. The UI calls StartRun / PlaceBet / Hit / Stand and listens to the events;
    /// money lives in VaultEconomy (its Changed event). Pacing comes from GameConfig.
    /// Runs before other scripts so VaultEconomy exists when views subscribe in OnEnable.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [Tooltip("Start a run as soon as the scene starts. Off: wait for StartRun().")]
        [SerializeField] private bool startOnPlay = true;

        private GameState currentState = GameState.GameOver;
        private DeckManager deckManager;
        private VaultEconomy vaultEconomy;
        private readonly List<CardData> playerHand = new List<CardData>();
        private readonly List<CardData> dealerHand = new List<CardData>();
        private bool dealerHoleCardFaceUp;

        public event Action<GameState> StateChanged;
        public event Action<int, bool> BetPlaced;              // bet, all-in
        public event Action TableCleared;                     // hands emptied: remove the cards
        public event Action<CardData, bool, bool> CardDealt;  // card, to the dealer, face up
        public event Action HoleCardRevealed;                 // the dealer's second card turned face up
        public event Action<HandResult> HandResolved;
        public event Action<int> QuotaCleared;                // index of the cleared quota
        public event Action<bool> RunEnded;                   // victory

        public GameState CurrentState => currentState;
        public bool IsVictory { get; private set; }
        public VaultEconomy VaultEconomy => vaultEconomy;
        public IReadOnlyList<CardData> PlayerHand => playerHand;
        public IReadOnlyList<CardData> DealerHand => dealerHand;
        public bool DealerHoleCardFaceUp => dealerHoleCardFaceUp;

        /// <summary>Double down is allowed on the player's first two cards, if the wallet can match the bet (never after All-In).</summary>
        public bool CanDoubleDown => currentState == GameState.PlayerTurn && playerHand.Count == 2
                                     && vaultEconomy.CurrentBet > 0 && vaultEconomy.Wallet >= vaultEconomy.CurrentBet;

        private int PlayerTotal => DeckManager.EvaluateHand(playerHand);
        private int DealerTotal => DeckManager.EvaluateHand(dealerHand);

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError("GameManager: assign a GameConfig asset in the Inspector.", this);
                enabled = false;
                return;
            }

            deckManager = new DeckManager(config.reshuffleBelow);
            vaultEconomy = new VaultEconomy(config);
        }

        private void Start()
        {
            if (startOnPlay)
            {
                StartRun();
            }
        }

        /// <summary>Starts (or restarts, even mid-hand) a run from quota 1.</summary>
        public void StartRun()
        {
            StopAllCoroutines();
            IsVictory = false;
            ClearTable();
            vaultEconomy.StartQuota(0);
            SetState(GameState.Betting);
        }

        /// <summary>Bets a percentage of the wallet, rounded to GameConfig.minBet.</summary>
        public void PlaceBetPercent(int percent)
        {
            int wallet = vaultEconomy.Wallet;
            long steps = (long)Math.Round(wallet * (percent / 100.0) / config.minBet);
            int amount = (int)Math.Min(steps * config.minBet, wallet);
            PlaceBet(Math.Max(amount, Math.Min(config.minBet, wallet)), false);
        }

        /// <summary>Only allIn makes the bet All-In (it bets the whole wallet).</summary>
        public void PlaceBet(int amount, bool allIn)
        {
            if (currentState != GameState.Betting)
            {
                return;
            }

            int wallet = vaultEconomy.Wallet;
            int bet = allIn ? wallet : Math.Min(amount, wallet);
            if (bet <= 0)
            {
                Debug.LogWarning($"GameManager: can't bet {amount} with a wallet of {wallet}.", this);
                return;
            }

            vaultEconomy.CommitBet(bet, allIn);
            BetPlaced?.Invoke(bet, allIn);
            StartCoroutine(DealRoutine());
        }

        public void Hit()
        {
            if (currentState == GameState.PlayerTurn)
            {
                StartCoroutine(HitRoutine());
            }
        }

        /// <summary>Doubles the bet, deals exactly one more card, then the dealer plays.</summary>
        public void DoubleDown()
        {
            if (CanDoubleDown)
            {
                vaultEconomy.DoubleBet();
                StartCoroutine(HitRoutine(true));
            }
        }

        public void Stand()
        {
            if (currentState == GameState.PlayerTurn)
            {
                StartCoroutine(DealerRoutine());
            }
        }

        private IEnumerator DealRoutine()
        {
            SetState(GameState.Dealing);
            ClearTable();
            deckManager.ShuffleIfLow();

            DealCard(false, true);
            yield return new WaitForSeconds(config.dealDelay);
            DealCard(true, true);
            yield return new WaitForSeconds(config.dealDelay);
            DealCard(false, true);
            yield return new WaitForSeconds(config.dealDelay);
            DealCard(true, false);
            yield return new WaitForSeconds(config.dealDelay);

            if (PlayerTotal == 21)
            {
                RevealHoleCard();
                yield return new WaitForSeconds(config.revealDelay);
                yield return StartCoroutine(ResolveRoutine());
                yield break;
            }

            SetState(GameState.PlayerTurn);
        }

        private IEnumerator HitRoutine(bool thenStand = false)
        {
            SetState(GameState.Dealing); // locks Hit/Stand while the card lands
            DealCard(false, true);
            yield return new WaitForSeconds(config.hitDelay);

            int total = PlayerTotal;
            if (total > 21)
            {
                RevealHoleCard();
                yield return new WaitForSeconds(config.revealDelay);
                yield return StartCoroutine(ResolveRoutine());
            }
            else if (total == 21)
            {
                yield return StartCoroutine(DealerRoutine());
            }
            else if (thenStand)
            {
                yield return StartCoroutine(DealerRoutine());
            }
            else
            {
                SetState(GameState.PlayerTurn);
            }
        }

        private IEnumerator DealerRoutine()
        {
            SetState(GameState.DealerTurn);
            RevealHoleCard();
            yield return new WaitForSeconds(config.revealDelay);

            while (DealerTotal < config.dealerStandsOn)
            {
                DealCard(true, true);
                yield return new WaitForSeconds(config.dealerDrawDelay);
            }

            yield return StartCoroutine(ResolveRoutine());
        }

        private IEnumerator ResolveRoutine()
        {
            SetState(GameState.Resolving);
            HandResult result = SettleHand();
            HandResolved?.Invoke(result);
            yield return new WaitForSeconds(result.Outcome == HandOutcome.Shatter ? config.shatterDelay : config.resolveDelay);

            bool won = result.Outcome == HandOutcome.Win || result.Outcome == HandOutcome.Shatter;
            bool quotaMet = vaultEconomy.Wallet >= vaultEconomy.CurrentQuotaTarget;
            // A carried-over wallet above the target clears on a win, or when the hands run out (never on a loss mid-quota).
            if (quotaMet && (won || vaultEconomy.HandsLeft <= 0))
            {
                SetState(GameState.QuotaClear);
                QuotaCleared?.Invoke(vaultEconomy.QuotaIndex);
                yield return new WaitForSeconds(config.quotaClearDelay);

                if (vaultEconomy.IsLastQuota)
                {
                    EndRun(true);
                    yield break;
                }

                ClearTable();
                vaultEconomy.StartQuota(vaultEconomy.QuotaIndex + 1);
                SetState(GameState.Betting);
                yield break;
            }

            if (vaultEconomy.Wallet <= 0 || vaultEconomy.HandsLeft <= 0)
            {
                EndRun(false);
                yield break;
            }

            SetState(GameState.Betting);
        }

        private HandResult SettleHand()
        {
            int playerTotal = PlayerTotal;
            int dealerTotal = DealerTotal;
            bool playerBust = playerTotal > 21;
            bool playerWon = !playerBust && (dealerTotal > 21 || playerTotal > dealerTotal);

            HandOutcome outcome;
            if (!playerBust && playerTotal == dealerTotal)
            {
                outcome = HandOutcome.Push;
            }
            else if (!playerWon)
            {
                outcome = HandOutcome.Loss;
            }
            else if ((playerTotal == 21 || vaultEconomy.IsAllIn) && vaultEconomy.VaultAmount > 0)
            {
                // An empty vault has nothing to shatter: it's a normal win.
                outcome = HandOutcome.Shatter;
            }
            else
            {
                outcome = HandOutcome.Win;
            }

            int bet = vaultEconomy.CurrentBet;
            bool wasAllIn = vaultEconomy.IsAllIn;
            int vaultBefore = vaultEconomy.VaultAmount;
            int multiplier = vaultEconomy.GetShatterMultiplier(false);
            int walletBefore = vaultEconomy.Wallet;

            vaultEconomy.Settle(outcome);

            return new HandResult(outcome, playerTotal, dealerTotal, bet, wasAllIn, vaultBefore, multiplier,
                vaultEconomy.Wallet - walletBefore);
        }

        private void DealCard(bool toDealer, bool faceUp)
        {
            CardData card = deckManager.DrawCard();
            (toDealer ? dealerHand : playerHand).Add(card);
            CardDealt?.Invoke(card, toDealer, faceUp);
        }

        private void RevealHoleCard()
        {
            if (dealerHoleCardFaceUp)
            {
                return;
            }

            dealerHoleCardFaceUp = true;
            HoleCardRevealed?.Invoke();
        }

        private void ClearTable()
        {
            playerHand.Clear();
            dealerHand.Clear();
            dealerHoleCardFaceUp = false;
            TableCleared?.Invoke();
        }

        private void EndRun(bool victory)
        {
            IsVictory = victory;
            SetState(GameState.GameOver);
            RunEnded?.Invoke(victory);
        }

        private void SetState(GameState state)
        {
            currentState = state;
            StateChanged?.Invoke(state);
        }
    }
}
