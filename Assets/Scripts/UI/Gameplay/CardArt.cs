using LoseJack.Deck;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>
    /// The card images. Each suit lists 13 faces, A to K (index = rank - 1).
    /// Falls back to <see cref="back"/> if a slot is unassigned.
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Card Art", fileName = "CardArt")]
    public class CardArt : ScriptableObject
    {
        [Tooltip("A, 2-10, J, Q, K.")]
        public Texture2D[] hearts = new Texture2D[13];
        public Texture2D[] diamonds = new Texture2D[13];
        public Texture2D[] clubs = new Texture2D[13];
        public Texture2D[] spades = new Texture2D[13];

        [Tooltip("The back of a face-down card.")]
        public Texture2D back;

        public Texture2D Face(CardData card)
        {
            Texture2D face = Get(card.suit, card.rank);
            return face ? face : back;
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
    }
}
