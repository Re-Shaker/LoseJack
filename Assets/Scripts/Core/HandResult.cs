using LoseJack.Economy;

namespace LoseJack.Core
{
    /// <summary>What one hand did, raised by GameManager.HandResolved. Vault values are from before the hand changed them.</summary>
    public readonly struct HandResult
    {
        public readonly HandOutcome Outcome;
        public readonly int PlayerTotal;
        public readonly int DealerTotal;
        public readonly int Bet;
        public readonly bool WasAllIn;
        /// <summary>Vault before this hand: what shattered, or what a loss added to.</summary>
        public readonly int VaultBefore;
        /// <summary>Shatter multiplier (only meaningful when Outcome is Shatter).</summary>
        public readonly int Multiplier;
        /// <summary>Money credited to the wallet this hand: stake back, winnings and shatter payout. 0 on a loss.</summary>
        public readonly int Payout;

        public HandResult(HandOutcome outcome, int playerTotal, int dealerTotal, int bet, bool wasAllIn,
            int vaultBefore, int multiplier, int payout)
        {
            Outcome = outcome;
            PlayerTotal = playerTotal;
            DealerTotal = dealerTotal;
            Bet = bet;
            WasAllIn = wasAllIn;
            VaultBefore = vaultBefore;
            Multiplier = multiplier;
            Payout = payout;
        }
    }
}
