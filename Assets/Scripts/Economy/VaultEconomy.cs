namespace LoseJack.Economy
{
    public class VaultEconomy
    {
        private const int HandsPerQuota = 10;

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
    }
}