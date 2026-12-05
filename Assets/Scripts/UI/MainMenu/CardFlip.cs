using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// Flips the A card in the title sideways now and then (MainMenuAnimation.flip).
    /// UI Toolkit can't rotate in 3D, so the flip squashes the card's width; the "A" hides while the back faces out.
    /// </summary>
    public class CardFlip
    {
        private readonly VisualElement tilt, squash;
        private readonly VisualElement face;
        private readonly MainMenuAnimation anim;
        private float timer;
        private Tween flip;

        /// <param name="card">The A card group: the card images and the "A" Label.</param>
        /// <param name="face">The "A" (Label or image). It hides while the card's back faces out.</param>
        /// <param name="firstDelay">Seconds before the first flip.</param>
        public CardFlip(VisualElement card, VisualElement face, float firstDelay, MainMenuAnimation anim)
        {
            this.face = face;
            this.anim = anim;
            timer = firstDelay;

            // The card art is drawn tilted, so squashing scale.x directly would skew it.
            // tilt > squash > untilt > card: the squash then runs along the card's own width.
            float angle = anim.flip.cardTilt;
            tilt = Layer(angle);
            squash = Layer(0f);
            VisualElement untilt = Layer(-angle);
            while (card.childCount > 0) untilt.Add(card[0]);
            card.Add(tilt);
            tilt.Add(squash);
            squash.Add(untilt);
        }

        /// <summary>Counts down to the next flip. Call every frame with unscaled delta time.</summary>
        public void Tick(float deltaTime)
        {
            timer -= deltaTime;
            if (timer > 0f) return;
            FlipMotion f = anim.flip;
            timer = f.timing.duration + Random.Range(f.interval.x, f.interval.y);
            flip.Stop();
            flip = Tween.Custom(new TweenSettings<float>(0f, 2f * Mathf.PI, f.timing), Apply);
        }

        public void Stop()
        {
            flip.Stop();
            Apply(0f);
        }

        // theta 0..2pi: a full turn. cos gives the visible width, sin(theta/2) the lift (highest mid-flip).
        private void Apply(float theta)
        {
            FlipMotion f = anim.flip;
            float width = Mathf.Cos(theta);
            float up = Mathf.Sin(theta * 0.5f);
            squash.style.scale = new Scale(new Vector2(Mathf.Abs(width), 1f + f.stretch * up));
            tilt.style.translate = new Translate(0f, -f.lift * up);
            face.style.visibility = width >= 0f ? Visibility.Visible : Visibility.Hidden;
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
