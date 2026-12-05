using System.Collections.Generic;
using LoseJack.Core;
using LoseJack.Deck;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameplayView : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private CardView cardPrefab;
    [SerializeField] private Transform cardsRoot;
    [Tooltip("52 sprite. Urutan: Hearts A-K, Diamonds A-K, Clubs A-K, Spades A-K")]
    [SerializeField] private Sprite[] cardFaceSprites = new Sprite[52];

    [Header("Top Bar")]
    [SerializeField] private TMP_Text quotaText;
    [SerializeField] private Slider quotaSlider;
    [SerializeField] private TMP_Text handsText;
    [SerializeField] private TMP_Text streakText;

    [Header("Hands")]
    [SerializeField] private TMP_Text dealerTotalText;
    [SerializeField] private TMP_Text playerTotalText;

    [Header("Vault")]
    [SerializeField] private Image vaultImage;
    [SerializeField] private Sprite vaultIntact;
    [SerializeField] private Sprite vaultCracked;
    [SerializeField] private TMP_Text vaultAmountText;
    [SerializeField] private TMP_Text projectedText;

    [Header("Bottom Dock")]
    [SerializeField] private TMP_Text walletText;

    [Header("Layout")]
    [SerializeField] private float cardSpacing = 1.1f;
    [SerializeField] private float dealerY = 1.9f;
    [SerializeField] private float playerY = -1.9f;

    private readonly List<CardView> dealerViews = new();
    private readonly List<CardView> playerViews = new();
    private readonly List<CardData> dealerShown = new();
    private readonly List<CardData> playerShown = new();
    private readonly List<CardData> tempHand = new();

    // ===== Dipanggil dari OnClick tombol =====
    public void OnStartClicked() => gameManager.StartRun();

    public void OnQuickBet(int percent)
    {
        int wallet = gameManager.VaultEconomy.Wallet;
        int amount = Mathf.RoundToInt(wallet * percent / 100f / 10f) * 10;
        amount = Mathf.Clamp(amount, 10, wallet);
        gameManager.PlaceBet(amount, false);
    }

    public void OnAllInClicked() => gameManager.PlaceBet(0, true);
    public void OnHitClicked() => gameManager.OnHitClicked();
    public void OnStandClicked() => gameManager.OnStandClicked();

    // ===== Tampilan =====
    private void Update()
    {
        if (gameManager == null || gameManager.VaultEconomy == null) return;
        var eco = gameManager.VaultEconomy;

        quotaText.text = $"${eco.Wallet:N0} / ${eco.CurrentQuotaTarget:N0}";
        float quotaProgress = eco.CurrentQuotaTarget > 0
            ? (float)eco.Wallet / eco.CurrentQuotaTarget
            : 0f;
        quotaSlider.value = Mathf.MoveTowards(
            quotaSlider.value,
            Mathf.Clamp01(quotaProgress),
            Time.deltaTime * 1.5f);
        handsText.text = $"HANDS {eco.HandsLeft}/10";
        streakText.text = $"STREAK +{eco.LossStreak}x";
        streakText.gameObject.SetActive(eco.LossStreak > 0);

        vaultAmountText.text = $"${eco.VaultAmount:N0}";
        projectedText.text =
            $"SHATTER FOR ${eco.GetProjectedShatter(false):N0}\n" +
            $"ALL-IN SHATTER: ${eco.GetProjectedShatter(true):N0}!";
        vaultImage.sprite = eco.VaultAmount >= eco.CurrentQuotaTarget * 0.5f ? vaultCracked : vaultIntact;

        walletText.text = $"${eco.Wallet:N0}";

        SyncRow(gameManager.DealerHand, dealerViews, dealerShown, dealerY, true);
        SyncRow(gameManager.PlayerHand, playerViews, playerShown, playerY, false);

        // Total
        playerTotalText.text = gameManager.PlayerHand.Count == 0 ? "" : GetTotal(gameManager.PlayerHand, false);
        dealerTotalText.text = gameManager.DealerHand.Count == 0 ? "" : GetTotal(gameManager.DealerHand, !gameManager.DealerHoleCardFaceUp);
    }

    private string GetTotal(IReadOnlyList<CardData> hand, bool hideHole)
    {
        tempHand.Clear();
        if (hideHole) tempHand.Add(hand[0]);
        else tempHand.AddRange(hand);
        int total = DeckManager.EvaluateHand(tempHand);
        return hideHole ? $"{total} + ?" : total.ToString();
    }

    private void SyncRow(IReadOnlyList<CardData> hand, List<CardView> views, List<CardData> shown, float y, bool isDealer)
    {
        // Rebuild kalau tangan di-reset atau isinya berubah
        bool mismatch = views.Count > hand.Count;
        for (int i = 0; !mismatch && i < views.Count; i++)
        {
            if (shown[i].rank != hand[i].rank || shown[i].suit != hand[i].suit) mismatch = true;
        }

        if (mismatch)
        {
            foreach (CardView v in views)
            {
                if (v != null) Destroy(v.gameObject);
            }
            views.Clear();
            shown.Clear();
        }

        // Spawn kartu baru
        while (views.Count < hand.Count)
        {
            CardData data = hand[views.Count];
            CardView view = Instantiate(cardPrefab, cardsRoot);
            view.SetupCard(data, GetFaceSprite(data));
            views.Add(view);
            shown.Add(data);
        }

        // Posisi dan sisi kartu
        for (int i = 0; i < views.Count; i++)
        {
            float x = (i - (views.Count - 1) * 0.5f) * cardSpacing;
            views[i].transform.localPosition = new Vector3(x, y, 0f);

            bool faceUp = !isDealer || i != 1 || gameManager.DealerHoleCardFaceUp;
            views[i].ShowFace(faceUp);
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