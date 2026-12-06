using System;
using System.Collections.Generic;
using System.Linq;
using LoseJack.Audio;
using LoseJack.Deck;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// One hand on the table (the player's or the dealer's), drawn in UI Toolkit. The cards fan out on an arc around the
    /// hand's center; a new card flies in from the right, lifted, leans into its slot and lands with a wobble, while the
    /// others move over. RevealHidden lifts the face-down card, holds, flips it and slaps it down.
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
            public Vector2 extra;    // reactions on top of the position (reveal lift, cheer, loss drop)
            public float tilt, scale = 1f;
            public Tween move, turn, bounce, react;
            public Sequence reveal;
        }

        /// <summary>Raised when a card lands face up, a card turns face up, or the hand clears.</summary>
        public event Action TotalChanged;

        /// <summary>Raised when a dealt card lands.</summary>
        public event Action CardLanded;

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
                position = (side < 0f ? motion.dealerDealFrom : motion.dealFrom) - center, tilt = motion.dealSpin,
                scale = motion.dealLift,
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
            {
                if (cards[i] == card) MoveToSlot(card, i, motion.deal, motion.dealTilt, lifted: true);
                else MoveToSlot(cards[i], i, motion.respace, motion.respace, lifted: false);
            }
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

        /// <summary>The cards jump one after another (a win).</summary>
        public void Cheer(float lift, float stagger, float seconds)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                Card c = cards[i];
                c.react.Stop();
                var timing = new TweenSettings(seconds, Ease.Linear, startDelay: i * stagger, useUnscaledTime: true);
                c.react = Tween.Custom(new TweenSettings<float>(0f, 1f, timing), t =>
                {
                    c.extra = new Vector2(0f, -lift * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f));
                    Apply(c);
                });
            }
        }

        /// <summary>The cards fade to opacity and drop by offset (a loss), stay so for hold seconds, then come back.</summary>
        public void Dim(float opacity, Vector2 offset, TweenSettings timing, float hold)
        {
            TweenSettings back = timing;
            back.startDelay = hold;
            foreach (Card c in cards)
            {
                c.react.Stop();
                Vector2 from = c.extra;
                float fromOpacity = c.element.resolvedStyle.opacity;
                void Set(float t)
                {
                    c.extra = Vector2.LerpUnclamped(from, offset, t);
                    c.element.style.opacity = Mathf.Lerp(fromOpacity, opacity, t);
                    Apply(c);
                }
                c.react = Tween.Custom(new TweenSettings<float>(0f, 1f, timing), Set)
                    .OnComplete(() => c.react = Tween.Custom(new TweenSettings<float>(1f, 0f, back), Set));
            }
        }

        /// <summary>The cards wind up, then whip off the table one after another, and are removed.</summary>
        public void Clear()
        {
            if (cards.Count == 0) return;
            for (int i = 0; i < cards.Count; i++)
            {
                Card c = cards[i];
                c.move.Stop();
                c.turn.Stop();
                c.bounce.Stop();
                c.react.Stop();
                c.reveal.Stop();
                Vector2 from = c.position, windup = from + motion.clearWindup, to = from + motion.clearOffset;
                float fromTilt = c.tilt, toTilt = fromTilt + motion.clearSpin;
                Sequence.Create(useUnscaledTime: true)
                    .ChainDelay(i * motion.clearStagger)
                    .Chain(Tween.Custom(new TweenSettings<float>(0f, 1f, new TweenSettings(motion.clearWindupSeconds, Ease.OutQuad, useUnscaledTime: true)), t =>
                    {
                        c.position = Vector2.LerpUnclamped(from, windup, t);
                        Apply(c);
                    }))
                    .ChainCallback(PlaySound)
                    .Chain(Tween.Custom(new TweenSettings<float>(0f, 1f, motion.clear), t =>
                    {
                        c.position = Vector2.LerpUnclamped(windup, to, t);
                        c.tilt = Mathf.LerpUnclamped(fromTilt, toTilt, t);
                        Apply(c);
                    }))
                    .ChainCallback(c.element.RemoveFromHierarchy);
            }
            cards.Clear();
            TotalChanged?.Invoke();
        }

        // Position and tilt run on their own timings (a new card's tilt overshoots its slot); a lifted card shrinks as it flies.
        private void MoveToSlot(Card card, int index, TweenSettings moveTiming, TweenSettings tiltTiming, bool lifted)
        {
            Slot(index, cards.Count, out Vector2 to, out float toTilt);
            card.move.Stop();
            card.turn.Stop();
            Vector2 from = card.position;
            float fromTilt = card.tilt, fromScale = card.scale;
            card.move = Tween.Custom(new TweenSettings<float>(0f, 1f, moveTiming), t =>
                {
                    card.position = Vector2.LerpUnclamped(from, to, t);
                    if (lifted) card.scale = Mathf.Lerp(fromScale, 1f, t);
                    Apply(card);
                })
                .OnComplete(() => Land(card));
            card.turn = Tween.Custom(new TweenSettings<float>(0f, 1f, tiltTiming), t =>
            {
                card.tilt = Mathf.LerpUnclamped(fromTilt, toTilt, t);
                Apply(card);
            });
        }

        private void Land(Card card)
        {
            if (card.landed) return;
            card.landed = true;
            Bounce(card, motion.land);
            PlaySound();
            CardLanded?.Invoke();
            if (card.flipOnLand) Flip(card);
            else if (card.faceUp) TotalChanged?.Invoke();
        }

        private void Bounce(Card card, WobbleMotion wobble)
        {
            card.bounce.Stop();
            card.bounce = Tween.Custom(new TweenSettings<float>(0f, wobble.duration, new TweenSettings(wobble.duration, Ease.Linear, useUnscaledTime: true)), t =>
            {
                card.scale = 1f + Juice.WobbleScale(wobble, t);
                Apply(card);
            });
        }

        // Lift and grow, hold (the suspense), flip (the total updates halfway), then slap down with a wobble.
        private void Flip(Card card)
        {
            card.flipped = true;
            card.bounce.Stop();
            card.react.Stop();
            CardMotion m = motion;
            float half = m.holeFlip.timing.duration * 0.5f;
            card.reveal = Sequence.Create(useUnscaledTime: true)
                .Chain(Tween.Custom(new TweenSettings<float>(0f, 1f, new TweenSettings(m.revealLiftSeconds, Ease.OutQuad, useUnscaledTime: true)), t =>
                {
                    card.extra = new Vector2(0f, -m.revealLift * t);
                    card.scale = Mathf.Lerp(1f, m.revealScale, t);
                    Apply(card);
                }))
                .ChainDelay(m.revealHold)
                .ChainCallback(() =>
                {
                    card.flip.Flip();
                    PlaySound();
                })
                .ChainDelay(half)
                .ChainCallback(() =>
                {
                    card.faceUp = true;
                    TotalChanged?.Invoke();
                })
                .ChainDelay(half)
                .Chain(Tween.Custom(new TweenSettings<float>(0f, 1f, new TweenSettings(m.revealSlapSeconds, Ease.OutExpo, useUnscaledTime: true)), t =>
                {
                    card.extra = new Vector2(0f, -m.revealLift * (1f - t));
                    card.scale = Mathf.Lerp(m.revealScale, 1f, t);
                    Apply(card);
                }))
                .ChainCallback(() => Bounce(card, m.revealLand));
        }

        private void PlaySound()
        {
            if (SoundManager.Instance) SoundManager.Instance.PlaySfx(motion.sound);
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
            Vector2 p = card.position + card.extra;
            card.element.style.translate = new Translate(p.x, p.y);
            card.element.style.rotate = new Rotate(new Angle(card.tilt, AngleUnit.Degree));
            card.element.style.scale = new Scale(Vector2.one * card.scale);
        }
    }
}
