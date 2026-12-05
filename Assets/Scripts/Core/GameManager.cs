using System.Collections;
using System.Collections.Generic;
using LoseJack.Deck;
using LoseJack.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LoseJack.Core
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private List<Button> betButtons = new();
        [SerializeField] private List<Button> playerButtons = new();

        private GameState currentState = GameState.GameOver;
        private DeckManager deckManager;
        private VaultEconomy vaultEconomy;
        private readonly List<CardData> playerHand = new();
        private readonly List<CardData> dealerHand = new();
        private readonly List<CardView> activeCardViews = new();
        private bool dealerHoleCardFaceUp;

        public GameState CurrentState => currentState;
        public bool IsVictory { get; private set; }
        public DeckManager DeckManager => deckManager;
        public VaultEconomy VaultEconomy => vaultEconomy;
        public IReadOnlyList<CardData> PlayerHand => playerHand;
        public IReadOnlyList<CardData> DealerHand => dealerHand;
        public IReadOnlyList<CardView> ActiveCardViews => activeCardViews;
        public bool DealerHoleCardFaceUp => dealerHoleCardFaceUp;

        private void Awake()
        {
            deckManager = new DeckManager();
            vaultEconomy = new VaultEconomy();
            RefreshButtonLocks();
        }

        public void StartRun()
        {
            vaultEconomy.SetupQuota(0);
            IsVictory = false;
            playerHand.Clear();
            dealerHand.Clear();
            ClearCardViews();
            dealerHoleCardFaceUp = false;
            SetState(GameState.Betting);
            vaultEconomy.BiggestSingleShatter = 0;
        }

        public void PlaceBet(int amount, bool isAllIn)
        {
            if (currentState != GameState.Betting)
            {
                return;
            }

            int wallet = vaultEconomy.Wallet;
            if (wallet <= 0)
            {
                Debug.LogWarning("Dompetmu kosong bro!", this);
                return;
            }

            int bet = isAllIn ? wallet : Mathf.Clamp(amount, 0, wallet);
            if (bet <= 0)
            {
                Debug.LogWarning("Betnya lebih dari nol dong bro!", this);
                return;
            }

            int remainingWallet = wallet - bet;
            bool allIn = isAllIn || (wallet > 0 && remainingWallet <= 10);
            if (allIn)
            {
                bet = wallet;
            }

            vaultEconomy.CommitBet(bet, allIn);
            SetState(GameState.Dealing);
            StartCoroutine(DealInitialCards());
        }

        private IEnumerator DealInitialCards()
        {
            if (currentState != GameState.Dealing)
            {
                yield break;
            }

            playerHand.Clear();
            dealerHand.Clear();
            ClearCardViews();
            dealerHoleCardFaceUp = false;

            playerHand.Add(deckManager.DrawCard());
            yield return null;
            dealerHand.Add(deckManager.DrawCard());
            yield return null;
            playerHand.Add(deckManager.DrawCard());
            yield return null;
            dealerHand.Add(deckManager.DrawCard());
            yield return null;

            if (DeckManager.EvaluateHand(playerHand) == 21)
            {
                dealerHoleCardFaceUp = true;
                BeginResolution();
                yield break;
            }

            SetState(GameState.PlayerTurn);
        }

        public void OnHitClicked()
        {
            if (currentState != GameState.PlayerTurn)
            {
                return;
            }

            playerHand.Add(deckManager.DrawCard());
            int playerTotal = DeckManager.EvaluateHand(playerHand);
            if (playerTotal > 21)
            {
                dealerHoleCardFaceUp = true;
                BeginResolution();
            }
            else if (playerTotal == 21)
            {
                StartCoroutine(DealerRoutine());
            }
        }

        public void OnStandClicked()
        {
            if (currentState != GameState.PlayerTurn)
            {
                return;
            }

            StartCoroutine(DealerRoutine());
        }

        private IEnumerator DealerRoutine()
        {
            if (currentState != GameState.PlayerTurn)
            {
                yield break;
            }

            SetState(GameState.DealerTurn);
            dealerHoleCardFaceUp = true;
            while (DeckManager.EvaluateHand(dealerHand) < 17)
            {
                dealerHand.Add(deckManager.DrawCard());
                yield return null;
            }

            BeginResolution();
        }

        private void BeginResolution()
        {
            SetState(GameState.Resolving);
            ResolveHand();
        }

        private void ResolveHand()
        {
            int playerTotal = DeckManager.EvaluateHand(playerHand);
            int dealerTotal = DeckManager.EvaluateHand(dealerHand);
            bool playerBust = playerTotal > 21;

            if (!playerBust && playerTotal == dealerTotal)
            {
                vaultEconomy.ApplyPushRefund();
                SetState(GameState.Betting);
                return;
            }

            bool playerWon = !playerBust && (dealerTotal > 21 || playerTotal > dealerTotal);
            bool allInLoss = !playerWon && vaultEconomy.IsAllIn;
            bool isExact21 = playerTotal == 21;
            int betAmount = vaultEconomy.CurrentBet;
            vaultEconomy.ConsumeHand();

            if (!playerWon)
            {
                vaultEconomy.ApplyLossDeposit();
            }
            else if (isExact21 || vaultEconomy.IsAllIn)
            {
                vaultEconomy.CreditWallet((long)betAmount * 2);
                int payout = vaultEconomy.CalculateShatterPayout(isExact21);
                vaultEconomy.CreditWallet(payout);
            }
            else
            {
                vaultEconomy.CreditWallet((long)vaultEconomy.CurrentBet * 2);
                vaultEconomy.ResolveSafeWin();
            }

            if (vaultEconomy.Wallet >= vaultEconomy.CurrentQuotaTarget)
            {
                SetState(GameState.QuotaClear);
                StartCoroutine(AdvanceQuota());
                return;
            }

            if (allInLoss || vaultEconomy.Wallet <= 0 || vaultEconomy.HandsLeft <= 0)
            {
                SetState(GameState.GameOver);
                return;
            }

            SetState(GameState.Betting);
        }

        private IEnumerator AdvanceQuota()
        {
            yield return null;

            int nextQuota = vaultEconomy.QuotaIndex + 1;
            if (nextQuota > 2)
            {
                IsVictory = true;
                SetState(GameState.GameOver);
                yield break;
            }

            vaultEconomy.SetupQuota(nextQuota);
            playerHand.Clear();
            dealerHand.Clear();
            ClearCardViews();
            dealerHoleCardFaceUp = false;
            SetState(GameState.Betting);
        }

        private void SetState(GameState state)
        {
            currentState = state;
            RefreshButtonLocks();
        }

        private void RefreshButtonLocks()
        {
            SetButtonsInteractable(betButtons, currentState == GameState.Betting);
            SetButtonsInteractable(playerButtons, currentState == GameState.PlayerTurn);
        }

        private static void SetButtonsInteractable(List<Button> buttons, bool interactable)
        {
            foreach (Button button in buttons)
            {
                if (button != null)
                {
                    button.interactable = interactable;
                }
            }
        }

        private void ClearCardViews()
        {
            foreach (CardView cardView in activeCardViews)
            {
                if (cardView != null)
                {
                    Destroy(cardView.gameObject);
                }
            }

            activeCardViews.Clear();
        }
    }
}