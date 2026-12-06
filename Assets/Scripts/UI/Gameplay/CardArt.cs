using LoseJack.Deck;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>
    /// The card images. Each suit lists 13 faces, A to K (index = rank - 1).
    /// A missing face uses a placeholder: a Club uses the Spade of the same rank, and A/J/Q/K use the 10 of their suit.
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Card Art", fileName = "CardArt")]
    public class CardArt : ScriptableObject
    {
        [Tooltip("A, 2-10, J, Q, K. Empty slots use a placeholder.")]
        public Texture2D[] hearts = new Texture2D[13];
        public Texture2D[] diamonds = new Texture2D[13];
        public Texture2D[] clubs = new Texture2D[13];
        public Texture2D[] spades = new Texture2D[13];

        [Tooltip("The back of a face-down card.")]
        public Texture2D back;

        public Texture2D Face(CardData card)
        {
            Suit alt = card.suit == Suit.Clubs ? Suit.Spades : card.suit;
            return First(Get(card.suit, card.rank), Get(alt, card.rank), Get(card.suit, 10), Get(alt, 10), back);
        }

        private Texture2D Get(Suit suit, int rank)
        {
            Texture2D[] row = suit switch
            {
                Suit.Hearts => hearts,
                Suit.Diamonds => diamonds,
                Suit.Clubs => clubs,
                _ => spades,
            };
            int i = rank - 1;
            return row != null && i >= 0 && i < row.Length ? row[i] : null;
        }

        private static Texture2D First(params Texture2D[] options)
        {
            foreach (Texture2D t in options)
                if (t) return t;
            return null;
        }
    }
}
