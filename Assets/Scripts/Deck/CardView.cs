using UnityEngine;

namespace LoseJack.Deck
{
    public class CardView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer frontRenderer;
        [SerializeField] private SpriteRenderer backRenderer;

        public CardData Data { get; private set; }

        public void SetupCard(CardData data, Sprite faceSprite)
        {
            Data = data;
            frontRenderer.sprite = faceSprite;
        }

        public void ShowFace(bool faceUp)
        {
            frontRenderer.enabled = faceUp;
            backRenderer.enabled = !faceUp;
        }
    }
}