using System.Collections.Generic;
using LoseJack.Core;
using LoseJack.Deck;
using LoseJack.Economy;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The gameplay HUD and table. Buttons call the On...Clicked methods; everything shown is refreshed from
/// GameManager / VaultEconomy events (no per-frame polling).
/// </summary>
public class GameplayView : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private CardView cardPrefab;
    [SerializeField] private Transform cardsRoot;
    [Tooltip("52 sprite. Urutan: Hearts A-K, Diamonds A-K, Clubs A-K, Spades A-K")]
    [SerializeField] private Sprite[] cardFaceSprites = new Sprite[52];

    [Header("Buttons")]
    [Tooltip("Usable only while betting.")]
    [SerializeField] private List<Button> betButtons = new List<Button>();
    [Tooltip("Hit / Stand: usable only on the player's turn.")]
    [SerializeField] private List<Button> playerButtons = new List<Button>();

    [Header("Top Bar")]
    [SerializeField] private TMP_Text quotaText;
    [SerializeField] private Slider quotaSlider;
    [SerializeField] private float quotaSliderDuration = 0.4f;
    [SerializeField] private Ease quotaSliderEase = Ease.OutCubic;
    [SerializeField] private TMP_Text handsText;
    [SerializeField] private TMP_Text streakText;

    [Header("Hands")]
    [SerializeField] private TMP_Text dealerTotalText;
    [SerializeField] private TMP_Text playerTotalText;

    [Header("Vault")]
    [SerializeField] private Image vaultImage;
    [SerializeField] private Sprite vaultIntact;
    [SerializeField] private Sprite vaultCracked;
    [Tooltip("The vault shows cracked once it holds this fraction of the quota target.")]
    [SerializeField, Range(0f, 1f)] private float vaultCrackedAt = 0.5f;
    [SerializeField] private TMP_Text vaultAmountText;
    [SerializeField] private TMP_Text projectedText;
    [Tooltip("Shown instead of the projected shatter while the vault is empty.")]
    [SerializeField, TextArea] private string emptyVaultText = "VAULT EMPTY\nLOSE TO FILL IT";

    [Header("Bottom Dock")]
    [SerializeField] private TMP_Text walletText;

    [Header("Layout")]
    [SerializeField] private float cardSpacing = 1.1f;
    [SerializeField] private float dealerY = 1.9f;
    [SerializeField] private float playerY = -1.9f;

    private readonly List<CardView> dealerViews = new List<CardView>();
    private readonly List<CardView> playerViews = new List<CardView>();
    private Tween quotaSliderTween;

    // ===== Dipanggil dari OnClick tombol =====
    public void OnStartClicked() => gameManager.StartRun();
    public void OnQuickBet(int percent) => gameManager.PlaceBetPercent(percent);
    public void OnAllInClicked() => gameManager.PlaceBet(0, true);
    public void OnHitClicked() => gameManager.Hit();
    public void OnStandClicked() => gameManager.Stand();

    private void OnEnable()
    {
        if (gameManager == null || gameManager.VaultEconomy == null)
        {
            Debug.LogError("GameplayView: needs an enabled GameManager with a GameConfig.", this);
            return;
        }

        gameManager.StateChanged += OnStateChanged;
        gameManager.TableCleared += OnTableCleared;
        gameManager.CardDealt += OnCardDealt;
        gameManager.HoleCardRevealed += RefreshTotals;
        gameManager.HoleCardRevealed += RevealHoleCard;
        gameManager.VaultEconomy.Changed += OnEconomyChanged;

        OnStateChanged(gameManager.CurrentState);
        OnEconomyChanged();
        RefreshTotals();
    }

    private void OnDisable()
    {
        quotaSliderTween.Stop();
        if (gameManager == null || gameManager.VaultEconomy == null)
        {
            return;
        }

        gameManager.StateChanged -= OnStateChanged;
        gameManager.TableCleared -= OnTableCleared;
        gameManager.CardDealt -= OnCardDealt;
        gameManager.HoleCardRevealed -= RefreshTotals;
        gameManager.HoleCardRevealed -= RevealHoleCard;
        gameManager.VaultEconomy.Changed -= OnEconomyChanged;
    }

    private void OnStateChanged(GameState state)
    {
        SetInteractable(betButtons, state == GameState.Betting);
        SetInteractable(playerButtons, state == GameState.PlayerTurn);
    }

    private void OnEconomyChanged()
    {
        VaultEconomy eco = gameManager.VaultEconomy;

        quotaText.text = $"${eco.Wallet:N0} / ${eco.CurrentQuotaTarget:N0}";
        float progress = eco.CurrentQuotaTarget > 0 ? Mathf.Clamp01((float)eco.Wallet / eco.CurrentQuotaTarget) : 0f;
        quotaSliderTween.Stop();
        quotaSliderTween = Tween.Custom(this, quotaSlider.value, progress, quotaSliderDuration,
            (view, value) => view.quotaSlider.value = value, quotaSliderEase);

        handsText.text = $"HANDS {eco.HandsLeft}/{eco.HandsPerQuota}";
        streakText.text = $"STREAK +{eco.LossStreak}x";
        streakText.gameObject.SetActive(eco.LossStreak > 0);

        vaultAmountText.text = $"${eco.VaultAmount:N0}";
        projectedText.text = eco.VaultAmount <= 0
            ? emptyVaultText
            : $"SHATTER FOR ${eco.GetProjectedShatter(false):N0}\n" +
              $"ALL-IN SHATTER: ${eco.GetProjectedShatter(true):N0}!";
        bool cracked = eco.CurrentQuotaTarget > 0 && eco.VaultAmount >= eco.CurrentQuotaTarget * vaultCrackedAt;
        vaultImage.sprite = cracked ? vaultCracked : vaultIntact;

        walletText.text = $"${eco.Wallet:N0}";
    }

    private void OnTableCleared()
    {
        ClearRow(dealerViews);
        ClearRow(playerViews);
        RefreshTotals();
    }

    private void OnCardDealt(CardData card, bool toDealer, bool faceUp)
    {
        CardView view = Instantiate(cardPrefab, cardsRoot);
        view.SetupCard(card, GetFaceSprite(card));
        view.ShowFace(faceUp);

        List<CardView> row = toDealer ? dealerViews : playerViews;
        row.Add(view);
        LayoutRow(row, toDealer ? dealerY : playerY);
        RefreshTotals();
    }

    private void RevealHoleCard()
    {
        if (dealerViews.Count > 1)
        {
            dealerViews[1].ShowFace(true);
        }
    }

    private void RefreshTotals()
    {
        IReadOnlyList<CardData> player = gameManager.PlayerHand;
        IReadOnlyList<CardData> dealer = gameManager.DealerHand;

        playerTotalText.text = player.Count == 0 ? "" : DeckManager.EvaluateHand(player).ToString();
        if (dealer.Count == 0)
        {
            dealerTotalText.text = "";
        }
        else if (!gameManager.DealerHoleCardFaceUp && dealer.Count > 1)
        {
            dealerTotalText.text = $"{dealer[0].GetBaseValue()} + ?";
        }
        else
        {
            dealerTotalText.text = DeckManager.EvaluateHand(dealer).ToString();
        }
    }

    private void LayoutRow(List<CardView> row, float y)
    {
        for (int i = 0; i < row.Count; i++)
        {
            float x = (i - (row.Count - 1) * 0.5f) * cardSpacing;
            row[i].transform.localPosition = new Vector3(x, y, 0f);
        }
    }

    private static void ClearRow(List<CardView> row)
    {
        foreach (CardView view in row)
        {
            if (view != null)
            {
                Destroy(view.gameObject);
            }
        }

        row.Clear();
    }

    private static void SetInteractable(List<Button> buttons, bool interactable)
    {
        foreach (Button button in buttons)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }
    }

    private Sprite GetFaceSprite(CardData data)
    {
        int index = (int)data.suit * 13 + (data.rank - 1);
        if (index < 0 || index >= cardFaceSprites.Length || cardFaceSprites[index] == null)
        {
            Debug.LogWarning($"Sprite kartu tidak ditemukan: {data.suit} rank {data.rank} (index {index})", this);
            return null;
        }

        return cardFaceSprites[index];
    }
}
