using TMPro;
using UnityEngine;

namespace LoseJack.Deck
{
    public class CardView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer frontRenderer;
        [SerializeField] private SpriteRenderer suitIconRenderer;
        [SerializeField] private SpriteRenderer backRenderer;
        [SerializeField] private TMP_Text rankText;

        public void SetupCard(CardData data, Sprite suitSprite)
        {
            rankText.text = GetRankLabel(data.rank);
            suitIconRenderer.sprite = suitSprite;
        }

        public void ShowFace(bool faceUp)
        {
            frontRenderer.enabled = faceUp;
            suitIconRenderer.enabled = faceUp;
            rankText.enabled = faceUp;
            backRenderer.enabled = !faceUp;
        }

        private static string GetRankLabel(int rank)
        {
            return rank switch
            {
                1 => "A",
                11 => "J",
                12 => "Q",
                13 => "K",
                _ => (global::System.String)rank.ToString(),
            };
        }
    }
}