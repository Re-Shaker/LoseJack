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

        public GameState CurrentState => currentState;
        public DeckManager DeckManager => deckManager;
        public VaultEconomy VaultEconomy => vaultEconomy;
        public IReadOnlyList<CardData> PlayerHand => playerHand;
        public IReadOnlyList<CardData> DealerHand => dealerHand;
        public IReadOnlyList<CardView> ActiveCardViews => activeCardViews;

        private void Awake()
        {
            deckManager = new DeckManager();
            vaultEconomy = new VaultEconomy();
            RefreshButtonLocks();
        }

        public void StartRun()
        {
            vaultEconomy.SetupQuota(0);
            playerHand.Clear();
            dealerHand.Clear();
            ClearCardViews();
            SetState(GameState.Betting);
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
                Debug.LogWarning("Cannot place a bet with an empty wallet.", this);
                return;
            }

            int bet = isAllIn ? wallet : Mathf.Clamp(amount, 0, wallet);
            if (bet <= 0)
            {
                Debug.LogWarning("Bet amount must be greater than zero.", this);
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
        }

        public void SetState(GameState state)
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