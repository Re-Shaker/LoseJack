using System;
using LoseJack.Core;

namespace LoseJack.Economy
{
    /// <summary>Wallet, bet, vault and quota money. Raises Changed once after each change.</summary>
    public class VaultEconomy
    {
        private readonly GameConfig config;

        public event Action Changed;

        public int Wallet { get; private set; }
        public int CurrentBet { get; private set; }
        public bool IsAllIn { get; private set; }
        public int VaultAmount { get; private set; }
        public int LossStreak { get; private set; }
        public int QuotaIndex { get; private set; }
        public int HandsLeft { get; private set; }
        public int BiggestSingleShatter { get; private set; }

        public int HandsPerQuota => config.handsPerQuota;
        public int CurrentQuotaTarget => config.quotas[QuotaIndex].target;
        public bool IsLastQuota => QuotaIndex >= config.quotas.Length - 1;

        public VaultEconomy(GameConfig config)
        {
            this.config = config;
        }

        /// <summary>Quota 0 also resets the wallet and run stats; later quotas keep the wallet.</summary>
        public void StartQuota(int index)
        {
            if (index < 0 || index >= config.quotas.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (index == 0)
            {
                Wallet = config.startWallet;
                BiggestSingleShatter = 0;
            }

            QuotaIndex = index;
            VaultAmount = config.quotas[index].vaultSeed;
            HandsLeft = config.handsPerQuota;
            CurrentBet = 0;
            IsAllIn = false;
            LossStreak = 0;
            Changed?.Invoke();
        }

        public void CommitBet(int amount, bool allIn)
        {
            int bet = Math.Max(0, Math.Min(amount, Wallet));
            Wallet -= bet;
            CurrentBet = bet;
            IsAllIn = allIn;
            Changed?.Invoke();
        }

        /// <summary>Double down: takes the bet again from the wallet (as much as it holds) and doubles the stake.</summary>
        public void DoubleBet()
        {
            int extra = Math.Min(CurrentBet, Wallet);
            Wallet -= extra;
            CurrentBet += extra;
            Changed?.Invoke();
        }

        /// <summary>Applies the hand's outcome to the money and uses up one hand.</summary>
        public void Settle(HandOutcome outcome)
        {
            if (HandsLeft > 0)
            {
                HandsLeft--;
            }

            switch (outcome)
            {
                case HandOutcome.Push:
                    Credit(CurrentBet);
                    break;
                case HandOutcome.Loss:
                    VaultAmount = AddClamped(VaultAmount, (long)CurrentBet * config.lossDepositMultiplier);
                    LossStreak++;
                    break;
                case HandOutcome.Win:
                    Credit((long)CurrentBet * 2);
                    LossStreak = 0;
                    break;
                case HandOutcome.Shatter:
                    int payout = GetProjectedShatter(false);
                    Credit((long)CurrentBet * 2);
                    Credit(payout);
                    BiggestSingleShatter = Math.Max(BiggestSingleShatter, payout);
                    VaultAmount = config.quotas[QuotaIndex].vaultSeed;
                    LossStreak = 0;
                    break;
            }

            CurrentBet = 0;
            IsAllIn = false;
            Changed?.Invoke();
        }

        /// <summary>Vault multiplier a shatter would use now: All-In or exact 21, plus the loss streak.</summary>
        public int GetShatterMultiplier(bool assumeAllIn)
        {
            return (assumeAllIn || IsAllIn ? config.allInMultiplier : config.exact21Multiplier) + LossStreak;
        }

        public int GetProjectedShatter(bool assumeAllIn)
        {
            return AddClamped(0, (long)VaultAmount * GetShatterMultiplier(assumeAllIn));
        }

        private void Credit(long amount)
        {
            Wallet = AddClamped(Wallet, amount);
        }

        private static int AddClamped(int value, long amount)
        {
            return (int)Math.Min(int.MaxValue, value + amount);
        }
    }
}
