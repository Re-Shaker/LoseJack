namespace LoseJack.Economy
{
    public class VaultEconomy
    {
        private const int HandsPerQuota = 10;
        private int quotaVaultSeed;

        public int Wallet { get; private set; }
        public int CurrentBet { get; private set; }
        public int VaultAmount { get; private set; }
        public int QuotaIndex { get; private set; }
        public int CurrentQuotaTarget { get; private set; }
        public int HandsLeft { get; private set; }
        public int ConsecutiveLosses { get; private set; }
        public int LossStreak { get; private set; }
        public bool IsAllIn { get; private set; }
        public int BiggestSingleShatter { get; set; }

        public void SetupQuota(int index)
        {
            int target;
            int vaultSeed;

            switch (index)
            {
                case 0:
                    target = 1000;
                    vaultSeed = 100;
                    Wallet = 200;
                    break;
                case 1:
                    target = 10000;
                    vaultSeed = 500;
                    break;
                case 2:
                    target = 100000;
                    vaultSeed = 2500;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(index));
            }

            QuotaIndex = index;
            CurrentQuotaTarget = target;
            quotaVaultSeed = vaultSeed;
            VaultAmount = vaultSeed;
            HandsLeft = HandsPerQuota;
            CurrentBet = 0;
            ConsecutiveLosses = 0;
            LossStreak = 0;
            IsAllIn = false;
            BiggestSingleShatter = 0;
        }

        public void CommitBet(int amount, bool allIn)
        {
            int bet = amount < 0 ? 0 : amount;
            if (bet > Wallet)
            {
                bet = Wallet;
            }

            Wallet -= bet;
            CurrentBet = bet;
            IsAllIn = allIn;
        }

        public void ConsumeHand()
        {
            if (HandsLeft <= 0)
            {
                throw new System.InvalidOperationException("No hands remain in the current quota.");
            }

            HandsLeft--;
        }

        public void CreditWallet(long amount)
        {
            if (amount < 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(amount));
            }

            Wallet = amount > int.MaxValue - (long)Wallet
                ? int.MaxValue
                : Wallet + (int)amount;
        }

        public void ApplyLossDeposit()
        {
            long deposit = (long)CurrentBet * 2;
            long newVaultAmount = VaultAmount + deposit;
            VaultAmount = newVaultAmount > int.MaxValue ? int.MaxValue : (int)newVaultAmount;
            ConsecutiveLosses++;
            LossStreak++;
            CurrentBet = 0;
            IsAllIn = false;
        }

        public void ApplyPushRefund()
        {
            Wallet += CurrentBet;
            CurrentBet = 0;
            IsAllIn = false;
        }

        public void ResolveSafeWin()
        {
            CurrentBet = 0;
            IsAllIn = false;
            LossStreak = 0;
        }

        public int CalculateShatterPayout(bool isExact21)
        {
            if (!isExact21 && !IsAllIn)
            {
                return 0;
            }

            int payout = CalculatePayout(GetShatterMultiplier(false));
            if (payout > BiggestSingleShatter)
            {
                BiggestSingleShatter = payout;
            }

            VaultAmount = quotaVaultSeed;
            LossStreak = 0;
            CurrentBet = 0;
            IsAllIn = false;
            return payout;
        }

        public void ResetStreak()
        {
            LossStreak = 0;
        }

        public int GetProjectedShatter(bool assumeAllIn)
        {
            return CalculatePayout(GetShatterMultiplier(assumeAllIn));
        }

        private long GetShatterMultiplier(bool assumeAllIn)
        {
            return (assumeAllIn || IsAllIn ? 3L : 1L) + LossStreak;
        }

        private int CalculatePayout(long multiplier)
        {
            long payout = (long)VaultAmount * multiplier;
            return payout > int.MaxValue ? int.MaxValue : (int)payout;
        }
    }
}