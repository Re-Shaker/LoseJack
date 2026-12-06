using System.Collections.Generic;
using UnityEngine;

namespace LoseJack.Deck
{
    public class DeckManager
    {
        private readonly int reshuffleBelow;
        private readonly List<CardData> shoe = new List<CardData>(52);

        public DeckManager(int reshuffleBelow)
        {
            this.reshuffleBelow = reshuffleBelow;
            RebuildAndShuffle();
        }

        /// <summary>Call between hands only: rebuilding mid-hand would put cards on the table back in the shoe.</summary>
        public void ShuffleIfLow()
        {
            if (shoe.Count < reshuffleBelow)
            {
                RebuildAndShuffle();
            }
        }

        public CardData DrawCard()
        {
            if (shoe.Count == 0)
            {
                RebuildAndShuffle();
            }

            int topIndex = shoe.Count - 1;
            CardData card = shoe[topIndex];
            shoe.RemoveAt(topIndex);
            return card;
        }

        public static int EvaluateHand(IReadOnlyList<CardData> hand)
        {
            int total = 0;
            int aceCount = 0;

            foreach (CardData card in hand)
            {
                total += card.GetBaseValue();
                if (card.rank == 1)
                {
                    aceCount++;
                }
            }

            while (total > 21 && aceCount > 0)
            {
                total -= 10;
                aceCount--;
            }

            return total;
        }

        private void RebuildAndShuffle()
        {
            shoe.Clear();
            foreach (Suit suit in System.Enum.GetValues(typeof(Suit)))
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    shoe.Add(new CardData { suit = suit, rank = rank });
                }
            }

            for (int i = shoe.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (shoe[j], shoe[i]) = (shoe[i], shoe[j]);
            }
        }
    }
}
