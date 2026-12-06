using System;
using System.Collections.Generic;
using System.Linq;
using LoseJack.Deck;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// One hand on the table (the player's or the dealer's), drawn in UI Toolkit. The cards fan out on an arc around the
    /// hand's center; a new card flies in from the right while the others move over. RevealHidden flips the face-down card.
    /// Total counts only cards that have landed face up, so the number never shows a card before the player sees it.
    /// </summary>
    public class HandView
    {
        private class Card
        {
            public CardData data;
            public VisualElement element;
            public CardFlip flip; // only on a face-down card
            public bool faceUp, landed, flipped, flipOnLand;
            public Vector2 position; // offset from the hand's center
            public float tilt;
            public Tween move, reveal;
        }

        /// <summary>Raised when a card lands face up, a card turns face up, or the hand clears.</summary>
        public event Action TotalChanged;

        private readonly VisualElement layer;
        private readonly CardArt art;
        private readonly CardMotion motion;
        private readonly float side; // 1: the player's hand, its sides dip down; -1: the dealer's, mirrored
        private readonly List<Card> cards = new();

        public HandView(VisualElement layer, CardArt art, CardMotion motion, bool dealer)
        {
            this.layer = layer;
            this.art = art;
            this.motion = motion;
            side = dealer ? -1f : 1f;
        }

        public int Total => DeckManager.EvaluateHand(cards.Where(c => c.landed && c.faceUp).Select(c => c.data).ToList());

        private Vector2 Center => side < 0f ? motion.dealerCenter : motion.playerCenter;

        public void Add(CardData data, bool faceUp)
        {
            Vector2 size = motion.cardSize, center = Center;
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.left = center.x - size.x * 0.5f;
            element.style.top = center.y - size.y * 0.5f;
            element.style.width = size.x;
            element.style.height = size.y;
            VisualElement face = MenuButton.FillImage(art.Face(data));
            element.Add(face);

            var card = new Card
            {
                data = data, element = element, faceUp = faceUp,
                position = motion.dealFrom - center, tilt = motion.dealSpin,
            };
            if (!faceUp)
            {
                VisualElement back = MenuButton.FillImage(art.back);
                element.Add(back);
                card.flip = new CardFlip(element, back, face, 0f, motion.holeFlip); // shows the back; a flip swaps to the face
            }
            Apply(card);
            layer.Add(element); // later cards draw on top
            cards.Add(card);

            for (int i = 0; i < cards.Count; i++)
                MoveToSlot(cards[i], i, cards[i] == card ? motion.deal : motion.respace);
        }

        /// <summary>Flips the face-down card(s) face up; one still flying flips when it lands.</summary>
        public void RevealHidden()
        {
            foreach (Card card in cards)
            {
                if (card.flip == null || card.flipped || card.flipOnLand) continue;
                if (card.landed) Flip(card);
                else card.flipOnLand = true;
            }
        }

        /// <summary>The cards whip off the table and are removed.</summary>
        public void Clear()
        {
            if (cards.Count == 0) return;
            foreach (Card card in cards)
            {
                card.move.Stop();
                card.reveal.Stop();
                Card c = card;
                Vector2 from = c.position, to = from + motion.clearOffset;
                float fromTilt = c.tilt, toTilt = fromTilt + motion.clearSpin;
                Tween.Custom(new TweenSettings<float>(0f, 1f, motion.clear), t =>
                    {
                        c.position = Vector2.LerpUnclamped(from, to, t);
                        c.tilt = Mathf.LerpUnclamped(fromTilt, toTilt, t);
                        Apply(c);
                    })
                    .OnComplete(c.element.RemoveFromHierarchy);
            }
            cards.Clear();
            TotalChanged?.Invoke();
        }

        private void MoveToSlot(Card card, int index, TweenSettings timing)
        {
            Slot(index, cards.Count, out Vector2 to, out float toTilt);
            card.move.Stop();
            Vector2 from = card.position;
            float fromTilt = card.tilt;
            card.move = Tween.Custom(new TweenSettings<float>(0f, 1f, timing), t =>
                {
                    card.position = Vector2.LerpUnclamped(from, to, t);
                    card.tilt = Mathf.LerpUnclamped(fromTilt, toTilt, t);
                    Apply(card);
                })
                .OnComplete(() => Land(card));
        }

        private void Land(Card card)
        {
            if (card.landed) return;
            card.landed = true;
            if (card.flipOnLand) Flip(card);
            else if (card.faceUp) TotalChanged?.Invoke();
        }

        private void Flip(Card card)
        {
            card.flipped = true;
            card.flip.Flip();
            card.reveal = Tween.Delay(motion.holeFlip.timing.duration * 0.5f, () =>
            {
                card.faceUp = true;
                TotalChanged?.Invoke();
            }, useUnscaledTime: true);
        }

        // Card i of n on an arc of motion.radius: centered on the hand, motion.stepAngle apart (squeezed to fit maxSpread).
        private void Slot(int i, int n, out Vector2 position, out float tilt)
        {
            float step = n > 1 ? Mathf.Min(motion.stepAngle, motion.maxSpread / (n - 1)) : 0f;
            float angle = (i - (n - 1) * 0.5f) * step;
            float rad = angle * Mathf.Deg2Rad;
            position = new Vector2(motion.radius * Mathf.Sin(rad), side * motion.radius * (1f - Mathf.Cos(rad)));
            tilt = side * angle;
        }

        private static void Apply(Card card)
        {
            card.element.style.translate = new Translate(card.position.x, card.position.y);
            card.element.style.rotate = new Rotate(new Angle(card.tilt, AngleUnit.Degree));
        }
    }
}
