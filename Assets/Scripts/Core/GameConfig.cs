using System;
using UnityEngine;

namespace LoseJack.Core
{
    /// <summary>Every tunable number of a run: quotas, rules and pacing. One asset, assigned on GameManager.</summary>
    [CreateAssetMenu(menuName = "LoseJack/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Serializable]
        public struct Quota
        {
            [Tooltip("Wallet needed to clear this quota.")]
            public int target;
            [Tooltip("Vault amount at the start of the quota and after each shatter.")]
            public int vaultSeed;
        }

        [Header("Run")]
        public int startWallet = 200;
        public int handsPerQuota = 10;
        public Quota[] quotas =
        {
            new Quota { target = 1000, vaultSeed = 0 },
            new Quota { target = 10000, vaultSeed = 0 },
            new Quota { target = 100000, vaultSeed = 0 },
        };

        [Header("Rules")]
        [Tooltip("Smallest bet step: quick bets round to it.")]
        public int minBet = 10;
        [Tooltip("The dealer draws until reaching this total.")]
        public int dealerStandsOn = 17;
        [Tooltip("Between hands, the deck reshuffles when fewer cards than this are left.")]
        public int reshuffleBelow = 12;
        [Tooltip("A lost hand puts bet x this into the vault.")]
        public int lossDepositMultiplier = 2;
        [Tooltip("Vault multiplier when winning with exactly 21.")]
        public int exact21Multiplier = 1;
        [Tooltip("Vault multiplier when winning All-In.")]
        public int allInMultiplier = 3;

        [Header("Pacing (seconds)")]
        [Tooltip("Pause after each card of the opening deal.")]
        public float dealDelay = 0.22f;
        [Tooltip("Pause after a Hit card, while Hit/Stand are locked.")]
        public float hitDelay = 0.25f;
        [Tooltip("Pause after the dealer's hidden card flips.")]
        public float revealDelay = 0.45f;
        [Tooltip("Pause after each dealer draw.")]
        public float dealerDrawDelay = 0.4f;
        [Tooltip("Hold on a normal result (win, loss, push) before the next bet.")]
        public float resolveDelay = 0.85f;
        [Tooltip("Hold on a shatter result.")]
        public float shatterDelay = 1.5f;
        [Tooltip("Hold on Quota Cleared before the next quota starts.")]
        public float quotaClearDelay = 1.8f;
    }
}
