using System;
using System.Linq;
using LoseJack.Audio;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace LoseJack.UI
{
    /// <summary>
    /// One action button of the game HUD (BET, ALL IN, a % chip, HIT, STAND, DOUBLE, back arrow). Layout: optional slabs, then the visual last.
    /// Only the hit element takes the pointer. On hover the label slams in bigger and tilted, like the menu buttons.
    /// A hold button fires once held for ButtonMotion.holdSeconds (the label grows and shakes meanwhile; letting go early cancels);
    /// any other button fires on click (the label squashes, then punches). On hover the slabs split apart, the front one lagging.
    /// </summary>
    public class ActionButton
    {
        public event Action Clicked;

        private readonly VisualElement root, label;
        private readonly VisualElement[] slabs; // back to front (everything but the hit box and the label)
        private readonly Tween[] slabMoves;
        private readonly Vector2[] slabAt;
        private readonly ButtonMotion motion;
        private readonly bool hold;
        private readonly UISound clickSound;
        private bool interactive, locked, hovered, pointerInside;
        private float scale = 1f, tilt; // the label's pose now
        private Tween pose, holding, press;

        public ActionButton(VisualElement root, VisualElement hit, ButtonMotion motion, bool hold = false, UISound clickSound = UISound.Click)
        {
            this.root = root;
            this.motion = motion;
            this.hold = hold;
            this.clickSound = clickSound;
            label = root[root.childCount - 1];
            slabs = root.Children().Where(c => c != label && c != hit).ToArray();
            slabMoves = new Tween[slabs.Length];
            slabAt = new Vector2[slabs.Length];

            hit.pickingMode = PickingMode.Position;
            hit.RegisterCallback<PointerEnterEvent>(_ =>
            {
                pointerInside = true;
                Enter();
            });
            // A button that appears or resets under a still pointer gets no enter event: any move inside it hovers it.
            hit.RegisterCallback<PointerMoveEvent>(_ =>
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

        /// <summary>Snaps the label and slabs back to rest (no hover).</summary>
        public void Reset()
        {
            pose.Stop();
            holding.Stop();
            press.Stop();
            hovered = false;
            pointerInside = false; // a hidden button gets no leave event
            SetPose(1f, 0f, Vector2.zero);
            for (int i = 0; i < slabs.Length; i++)
            {
                slabMoves[i].Stop();
                SetSlab(i, Vector2.zero);
            }
        }

        /// <summary>The label punches from ButtonMotion.unlockScale back to its pose, after delay seconds (HIT / STAND / DOUBLE unlocking).</summary>
        public void Punch(float delay)
        {
            pose.Stop();
            pose = Tween.Delay(this, delay, b =>
            {
                b.SetPose(b.motion.unlockScale, b.tilt, Vector2.zero);
                b.PoseTo(b.hovered ? b.motion.scale : 1f, b.hovered ? b.motion.tilt : 0f, b.motion.settle);
            }, useUnscaledTime: true);
        }

        private void Enter()
        {
            if (!interactive || hovered) return;
            hovered = true;
            SoundManager.PlayUi(UISound.Hover);
            SetPose(motion.slamScale, motion.slamTilt, Vector2.zero);
            PoseTo(motion.scale, motion.tilt, motion.settle);
            MoveSlabs(true, motion.settle);
        }

        private void Leave()
        {
            CancelHold();
            if (!hovered) return;
            hovered = false;
            if (!press.isAlive) PoseTo(1f, 0f, motion.release); // a click usually locks the button: let its punch finish first
            MoveSlabs(false, motion.release);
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
            SoundManager.PlayUi(clickSound);
            if (!hold) Press();
            Clicked?.Invoke();
        }

        // The label squashes, then punches and settles back to its pose.
        private void Press()
        {
            pose.Stop();
            press.Stop();
            SetPose(motion.pressScale, tilt, Vector2.zero);
            press = Tween.Delay(this, motion.pressSeconds, b =>
            {
                b.SetPose(b.motion.pressPunch, b.tilt, Vector2.zero);
                b.PoseTo(b.hovered ? b.motion.scale : 1f, b.hovered ? b.motion.tilt : 0f, b.motion.settle);
            }, useUnscaledTime: true);
        }

        // Hover: the back slab and the front slab(s) shift apart, the front ones a little later. Off: back together.
        private void MoveSlabs(bool apart, TweenSettings timing)
        {
            for (int i = 0; i < slabs.Length; i++)
            {
                int index = i;
                Vector2 from = slabAt[i], to = !apart ? Vector2.zero : i == 0 ? motion.backSlabShift : motion.frontSlabShift;
                TweenSettings t = timing;
                if (apart && i > 0) t.startDelay += motion.slabLag;
                slabMoves[i].Stop();
                slabMoves[i] = Tween.Custom(new TweenSettings<float>(0f, 1f, t), p => SetSlab(index, Vector2.LerpUnclamped(from, to, p)));
            }
        }

        private void SetSlab(int i, Vector2 offset)
        {
            slabAt[i] = offset;
            slabs[i].style.translate = new Translate(offset.x, offset.y);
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
