using System.Collections.Generic;
using System.Text;
using LoseJack.Core;
using LoseJack.Deck;
using TMPro;
using UnityEngine;

public class GameplayTestHUD : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private TMP_Text dealerText;
    [SerializeField] private TMP_Text vaultText;
    [SerializeField] private TMP_Text playerText;
    [SerializeField] private TMP_Text logText;

    private GameState lastState = (GameState)(-1);
    private readonly Queue<string> logLines = new();

    private int lastVault = -1;
    private int lastWallet = -1;

    // ===== Dipanggil dari OnClick tombol =====
    public void OnStartClicked() => gameManager.StartRun();

    // Parameter int diisi di Inspector: 25, 50, 75
    public void OnQuickBet(int percent)
    {
        int wallet = gameManager.VaultEconomy.Wallet;
        int amount = Mathf.RoundToInt(wallet * percent / 100f / 10f) * 10; // bulatkan ke $10
        amount = Mathf.Clamp(amount, 10, wallet);
        Log($"Bet {percent}% = ${amount}");
        gameManager.PlaceBet(amount, false);
    }

    public void OnAllInClicked()
    {
        Log("ALL-IN!");
        gameManager.PlaceBet(0, true); // nanti diganti hold 0.5s
    }

    public void OnHitClicked() => gameManager.OnHitClicked();
    public void OnStandClicked() => gameManager.OnStandClicked();

    // ===== Tampilan =====
    private void Update()
    {
        if (gameManager == null) return;
        var eco = gameManager.VaultEconomy;
        var state = gameManager.CurrentState;

        if (lastVault >= 0)
        {
            if (eco.VaultAmount > lastVault) Log($"Vault +${eco.VaultAmount - lastVault} (loss deposit)");
            else if (eco.VaultAmount < lastVault) Log($"SHATTER! Vault {lastVault} -> {eco.VaultAmount} | Wallet {lastWallet} -> {eco.Wallet}");
        }
        lastVault = eco.VaultAmount;
        lastWallet = eco.Wallet;

        if (state != lastState)
        {
            Log($"State -> {state} | Wallet ${eco.Wallet} | HandsLeft {eco.HandsLeft}");
            if (state == GameState.GameOver)
                Log(gameManager.IsVictory ? "*** VICTORY ***" : "*** GAME OVER ***");
            lastState = state;
        }

        infoText.text =
            $"State: {state}\n" +
            $"Quota {eco.QuotaIndex + 1}/3  Target: ${eco.CurrentQuotaTarget}\n" +
            $"Wallet: ${eco.Wallet}   Bet: ${eco.CurrentBet}   AllIn: {eco.IsAllIn}\n" +
            $"Hands Left: {eco.HandsLeft}";

        vaultText.text =
            $"VAULT: ${eco.VaultAmount}\n" +
            $"Streak: +{eco.LossStreak}x\n" +
            $"Shatter 21: ${eco.GetProjectedShatter(false)}\n" +
            $"Shatter ALL-IN: ${eco.GetProjectedShatter(true)}";

        dealerText.text = "DEALER: " + HandToString(gameManager.DealerHand, hideSecond: !gameManager.DealerHoleCardFaceUp);
        playerText.text = "PLAYER: " + HandToString(gameManager.PlayerHand, false);
    }

    private static string HandToString(IReadOnlyList<CardData> hand, bool hideSecond)
    {
        if (hand.Count == 0) return "-";
        var sb = new StringBuilder();
        for (int i = 0; i < hand.Count; i++)
        {
            sb.Append(hideSecond && i == 1 ? "[?]" : $"[{GetCardLabel(hand[i])}]");
            sb.Append(' ');
        }
        if (hideSecond)
            sb.Append($"= {DeckManager.EvaluateHand(new List<CardData> { hand[0] })}+?");
        else
            sb.Append($"= {DeckManager.EvaluateHand(new List<CardData>(hand))}");
        return sb.ToString();
    }

    private static string GetCardLabel(CardData card)
    {
        string rank = card.rank switch
        {
            1 => "A",
            11 => "J",
            12 => "Q",
            13 => "K",
            _ => card.rank.ToString()
        };
        string suit = card.suit switch
        {
            Suit.Hearts => "\u2665",
            Suit.Diamonds => "\u2666",
            Suit.Clubs => "\u2663",
            Suit.Spades => "\u2660",
            _ => ""
        };
        return $"{rank}{suit}";
    }

    private void Log(string msg)
    {
        logLines.Enqueue(msg);
        while (logLines.Count > 12) logLines.Dequeue();
        logText.text = string.Join("\n", logLines);
    }
}