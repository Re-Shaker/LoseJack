using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// Flips a card sideways now and then (FlipMotion). Used by the main menu's A card and the settings card.
    /// UI Toolkit can't rotate in 3D, so the flip squashes the card's width. While the card's back faces out,
    /// the face hides and the other side (if any) shows.
    /// </summary>
    public class CardFlip
    {
        private readonly VisualElement tilt, squash;
        private readonly VisualElement face, otherSide;
        private readonly FlipMotion motion;
        private float timer;
        private float turned; // turns done so far (a half turn shows the other side)
        private Tween flip;

        /// <param name="card">The card group: everything in it flips.</param>
        /// <param name="face">Shown at rest; hidden while the back faces out.</param>
        /// <param name="otherSide">Shown while the back faces out, or null (main menu: the card's own art is its back).</param>
        /// <param name="firstDelay">Seconds before the first flip.</param>
        public CardFlip(VisualElement card, VisualElement face, VisualElement otherSide, float firstDelay, FlipMotion motion)
        {
            this.face = face;
            this.otherSide = otherSide;
            this.motion = motion;
            timer = firstDelay;

            // The card art is drawn tilted, so squashing scale.x directly would skew it.
            // tilt > squash > untilt > card: the squash then runs along the card's own width.
            float angle = motion.cardTilt;
            tilt = Layer(angle);
            squash = Layer(0f);
            VisualElement untilt = Layer(-angle);
            while (card.childCount > 0) untilt.Add(card[0]);
            card.Add(tilt);
            tilt.Add(squash);
            squash.Add(untilt);
            Apply(0f, 0f);
        }

        /// <summary>Counts down to the next flip. Call every frame with unscaled delta time.</summary>
        public void Tick(float deltaTime)
        {
            timer -= deltaTime;
            if (timer > 0f) return;
            timer = motion.timing.duration + Random.Range(motion.interval.x, motion.interval.y);
            Flip();
        }

        /// <summary>Flips once now (FlipMotion.turn: a half turn swaps the sides).</summary>
        public void Flip()
        {
            flip.Stop();
            float start = turned;
            turned += motion.turn;
            flip = Tween.Custom(new TweenSettings<float>(0f, 1f, motion.timing), t => Apply(start, t));
        }

        /// <summary>Stops, shows the face, and waits this many seconds before the next flip.</summary>
        public void Reset(float delay)
        {
            flip.Stop();
            turned = 0f;
            timer = delay;
            Apply(0f, 0f);
        }

        // start: turns done before this flip; t: 0..1 through it. cos gives the visible width, sin(t*pi) the lift (highest mid-flip).
        private void Apply(float start, float t)
        {
            FlipMotion f = motion;
            float width = Mathf.Cos((start + t * f.turn) * 2f * Mathf.PI);
            float up = Mathf.Sin(t * Mathf.PI);
            squash.style.scale = new Scale(new Vector2(Mathf.Abs(width), 1f + f.stretch * up));
            tilt.style.translate = new Translate(0f, -f.lift * up);
            face.style.visibility = width >= 0f ? Visibility.Visible : Visibility.Hidden;
            if (otherSide != null) otherSide.style.visibility = width >= 0f ? Visibility.Hidden : Visibility.Visible;
        }

        private static VisualElement Layer(float degrees)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = 0f;
            layer.style.top = 0f;
            layer.style.width = Length.Percent(100f);
            layer.style.height = Length.Percent(100f);
            layer.style.rotate = new Rotate(new Angle(degrees, AngleUnit.Degree));
            return layer;
        }
    }
}
