using System;
using LoseJack.Audio;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace LoseJack.UI
{
    /// <summary>
    /// One action button of the game HUD (BET, ALL IN, a % chip, HIT, STAND, DOUBLE). Layout: slabs, then the label image last.
    /// Only the hit element takes the pointer. On hover the label slams in bigger and tilted, like the menu buttons.
    /// A hold button fires once held for ButtonMotion.holdSeconds (the label grows and shakes meanwhile; letting go early cancels);
    /// any other button fires on click.
    /// </summary>
    public class ActionButton
    {
        public event Action Clicked;

        private readonly VisualElement root, label;
        private readonly ButtonMotion motion;
        private readonly bool hold;
        private bool interactive, locked, hovered, pointerInside;
        private float scale = 1f, tilt; // the label's pose now
        private Tween pose, holding;

        public ActionButton(VisualElement root, VisualElement hit, ButtonMotion motion, bool hold = false)
        {
            this.root = root;
            this.motion = motion;
            this.hold = hold;
            label = root[root.childCount - 1];

            hit.pickingMode = PickingMode.Position;
            hit.RegisterCallback<PointerEnterEvent>(_ =>
            {
                pointerInside = true;
                Enter();
            });
            hit.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                pointerInside = false;
                Leave();
            });
            hit.RegisterCallback<PointerDownEvent>(e => { if (hold && e.button == 0) StartHold(); });
            hit.RegisterCallback<PointerUpEvent>(_ => CancelHold());
            hit.RegisterCallback<ClickEvent>(_ => { if (!hold && interactive) Fire(); });
        }

        /// <summary>Off: hover, click and hold do nothing. Turning it on hovers if the pointer is already there.</summary>
        public bool Interactive
        {
            get => interactive;
            set
            {
                if (interactive == value) return;
                interactive = value;
                if (value && pointerInside) Enter();
                if (!value) Leave();
            }
        }

        /// <summary>Shows the button faded (ButtonMotion.lockedOpacity).</summary>
        public bool Locked
        {
            get => locked;
            set
            {
                locked = value;
                foreach (VisualElement child in root.Children()) child.style.opacity = value ? motion.lockedOpacity : 1f;
            }
        }

        /// <summary>Snaps the label back to rest (no hover).</summary>
        public void Reset()
        {
            pose.Stop();
            holding.Stop();
            hovered = false;
            pointerInside = false; // a hidden button gets no leave event
            SetPose(1f, 0f, Vector2.zero);
        }

        private void Enter()
        {
            if (!interactive || hovered) return;
            hovered = true;
            SoundManager.PlayUi(UISound.Hover);
            SetPose(motion.slamScale, motion.slamTilt, Vector2.zero);
            PoseTo(motion.scale, motion.tilt, motion.settle);
        }

        private void Leave()
        {
            CancelHold();
            if (!hovered) return;
            hovered = false;
            PoseTo(1f, 0f, motion.release);
        }

        private void StartHold()
        {
            if (!interactive) return;
            pose.Stop();
            holding.Stop();
            float from = scale;
            var timing = new TweenSettings(motion.holdSeconds, Ease.Linear, useUnscaledTime: true);
            holding = Tween.Custom(new TweenSettings<float>(0f, 1f, timing),
                    p => SetPose(Mathf.Lerp(from, motion.holdScale, p), tilt, Random.insideUnitCircle * (motion.holdShake * p)))
                .OnComplete(() =>
                {
                    SetPose(scale, tilt, Vector2.zero);
                    Fire();
                });
        }

        private void CancelHold()
        {
            if (!holding.isAlive) return;
            holding.Stop();
            SetPose(scale, tilt, Vector2.zero);
            if (hovered) PoseTo(motion.scale, motion.tilt, motion.release);
            else PoseTo(1f, 0f, motion.release);
        }

        private void Fire()
        {
            if (!interactive) return;
            SoundManager.PlayUi(UISound.Click);
            Clicked?.Invoke();
        }

        private void PoseTo(float toScale, float toTilt, TweenSettings timing)
        {
            pose.Stop();
            float fromScale = scale, fromTilt = tilt;
            pose = Tween.Custom(new TweenSettings<float>(0f, 1f, timing),
                t => SetPose(Mathf.LerpUnclamped(fromScale, toScale, t), Mathf.LerpUnclamped(fromTilt, toTilt, t), Vector2.zero));
        }

        private void SetPose(float s, float degrees, Vector2 shake)
        {
            scale = s;
            tilt = degrees;
            label.style.scale = new Scale(Vector2.one * s);
            label.style.rotate = new Rotate(new Angle(degrees, AngleUnit.Degree));
            label.style.translate = new Translate(shake.x, shake.y);
        }
    }
}
