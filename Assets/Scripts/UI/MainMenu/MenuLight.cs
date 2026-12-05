using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>
    /// The main menu light beam (MainMenuAnimation.spotlight): off at rest, fades in and swings
    /// around its off-screen source to aim at the hovered button.
    /// </summary>
    public class MenuLight
    {
        private readonly VisualElement beam, screen;
        private readonly MainMenuAnimation anim;
        private Tween fade, turn;

        /// <param name="beam">The light element.</param>
        /// <param name="screen">The 1920x1080 frame the light source is measured in.</param>
        public MenuLight(VisualElement beam, VisualElement screen, MainMenuAnimation anim)
        {
            this.beam = beam;
            this.screen = screen;
            this.anim = anim;
            beam.style.opacity = 0f;
        }

        /// <summary>Snaps back to rest and fades in to dim (when the menu opens).</summary>
        public void Appear()
        {
            LightMotion s = anim.spotlight;
            Stop();
            beam.transform.rotation = Quaternion.identity; // it may still point at the button clicked before
            fade = Tween.VisualElementOpacity(beam, new TweenSettings<float>(0f, s.dimOpacity, s.appear));
        }

        /// <summary>Brightens and swings to point at the target's center.</summary>
        public void Aim(VisualElement target)
        {
            LightMotion s = anim.spotlight;
            Vector2 source = SetPivot();
            Vector2 to = screen.WorldToLocal(target.worldBound.center) - source;
            float degrees = Mathf.DeltaAngle(0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - s.restAngle);
            Go(s.onOpacity, degrees, s.turnOn, s.swing);
        }

        /// <summary>Dims and swings back to rest.</summary>
        public void Release()
        {
            LightMotion s = anim.spotlight;
            TweenSettings back = s.swing;
            back.startDelay = s.turnOff.startDelay;
            Go(s.dimOpacity, 0f, s.turnOff, back);
        }

        public void Stop()
        {
            fade.Stop();
            turn.Stop();
        }

        private void Go(float opacity, float degrees, TweenSettings fadeTiming, TweenSettings turnTiming)
        {
            Stop();
            if (!Mathf.Approximately(beam.style.opacity.value, opacity))
                fade = Tween.VisualElementOpacity(beam, new TweenSettings<float>(opacity, fadeTiming));
            if (Quaternion.Angle(beam.transform.matrix.rotation, Quaternion.Euler(0f, 0f, degrees)) > 0.01f)
                turn = Tween.Rotation(beam.transform, new TweenSettings<Quaternion>(Quaternion.Euler(0f, 0f, degrees), turnTiming));
        }

        // The beam turns around its source, which lies outside the element: the pivot is in pixels from its top-left.
        private Vector2 SetPivot()
        {
            Vector2 source = anim.spotlight.source;
            Vector2 pivot = source - beam.layout.position;
            beam.style.transformOrigin = new TransformOrigin(pivot.x, pivot.y);
            return source;
        }
    }
}
