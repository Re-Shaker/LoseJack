namespace LoseJack.Deck
{
    public struct CardData
    {
        public Suit suit;
        public int rank;

        public int GetBaseValue()
        {
            if (rank == 1)
            {
                return 11;
            }

            return rank >= 10 ? 10 : rank;
        }
    }
}