using System;
using System.Collections.Generic;
using System.Linq;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>
    /// One main menu button. On hover the bars swap to their hover version, the label turns dark, both slam in bigger and more tilted,
    /// and the hover group appears; each of its shapes keeps easing to a new random pose. Leaving swaps the normal bars back,
    /// and they and the label ease from the hover pose back to rest.
    /// Layout: [0] bar group (red bar, black bar), optional hover group, then the Label.
    /// </summary>
    public class MenuButton
    {
        public event Action<MenuButton> Hovered, Unhovered, Clicked;

        /// <summary>The bar group. It never moves, so it is what the light aims at.</summary>
        public VisualElement Bars { get; }

        /// <summary>The hover group from Figma, or null if this button has none.</summary>
        public VisualElement HoverGroup { get; private set; }

        public Label Label { get; }

        /// <summary>Off during the entrance: hover and click do nothing.</summary>
        public bool Interactive { get; set; }

        private readonly MainMenuAnimation anim;
        private readonly VisualElement[] bars, hoverBars; // bars: kept here because the idle runner later wraps them
        private VisualElement[] shapes;
        private Tween[] shapeTweens;
        private float restTilt;
        private Color restColor;
        private bool hovered;
        private readonly List<Tween> slams = new();

        /// <param name="hoverBarImages">Hover version of each bar (back, front), drawn over it on hover.</param>
        public MenuButton(VisualElement root, Texture2D[] hoverBarImages, MainMenuAnimation anim)
        {
            this.anim = anim;
            Bars = root[0];
            Label = (Label)root[root.childCount - 1];
            if (root.childCount > 2) SetHoverGroup(root[1], root[1]);

            bars = Bars.Children().ToArray();
            hoverBars = new VisualElement[bars.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                hoverBars[i] = FillImage(i < hoverBarImages.Length ? hoverBarImages[i] : null);
                hoverBars[i].style.visibility = Visibility.Hidden;
                bars[i].Add(hoverBars[i]); // a child of the bar, so it moves with it
            }

            // Only the root takes the pointer. It never moves, so the growing label can't make the hover flicker.
            root.pickingMode = PickingMode.Position;
            root.RegisterCallback<PointerEnterEvent>(_ => Enter());
            root.RegisterCallback<PointerLeaveEvent>(_ => Leave());
            root.RegisterCallback<ClickEvent>(_ => { if (Interactive) Clicked?.Invoke(this); });
        }

        /// <summary>Sets the element shown on hover, and the one whose children (or itself, if it has none) move.</summary>
        public void SetHoverGroup(VisualElement shown, VisualElement shapeRoot)
        {
            HoverGroup = shown;
            shown.style.visibility = Visibility.Hidden;
            shapes = shapeRoot.childCount > 0 ? shapeRoot.Children().ToArray() : new[] { shapeRoot };
            shapeTweens = new Tween[shapes.Length];
        }

        /// <summary>Reads the label's rest tilt and color. Call once the layout is resolved.</summary>
        public void CaptureRest()
        {
            restTilt = Label.resolvedStyle.rotate.angle.ToDegrees();
            restColor = Label.resolvedStyle.color;
        }

        public void Stop()
        {
            foreach (Tween t in slams) t.Stop();
            slams.Clear();
            if (shapes == null) return;
            for (int i = 0; i < shapes.Length; i++)
            {
                shapeTweens[i].Stop();
                Pose.Rest.ApplyTo(shapes[i]);
            }
        }

        private void Enter()
        {
            if (!Interactive || hovered) return;
            hovered = true;
            HoverMotion h = anim.hover;
            Stop();
            foreach (VisualElement bar in bars) SetPose(bar, Vector3.one, 0f); // in case a release was cut short

            Label.style.color = h.textColor;
            for (int i = 0; i < hoverBars.Length; i++) ShowHoverBar(i, true);
            if (HoverGroup != null)
            {
                HoverGroup.style.visibility = Visibility.Visible;
                for (int i = 0; i < shapes.Length; i++) MoveShape(i, Pose.Rest);
            }

            Slam(Label, restTilt, h.slamScale, h.slamTilt, h.scale, h.tilt);
            foreach (VisualElement bar in hoverBars) Slam(bar, 0f, h.barSlamScale, h.barSlamTilt, h.barScale, h.barTilt);

            Hovered?.Invoke(this);
        }

        private void Leave()
        {
            if (!hovered) return;
            hovered = false;
            Stop();

            Label.style.color = restColor;
            Release(Label, Label, restTilt);
            for (int i = 0; i < hoverBars.Length; i++)
            {
                ShowHoverBar(i, false);
                Release(bars[i], hoverBars[i], 0f); // the normal bar starts where its hover version was
                SetPose(hoverBars[i], Vector3.one, 0f);
            }
            if (HoverGroup != null) HoverGroup.style.visibility = Visibility.Hidden;

            Unhovered?.Invoke(this);
        }

        // Swaps a bar for its hover version. The bar's own image is made clear rather than hidden, so its child stays visible.
        private void ShowHoverBar(int i, bool on)
        {
            hoverBars[i].style.visibility = on ? Visibility.Visible : Visibility.Hidden;
            bars[i].style.unityBackgroundImageTintColor = on ? new StyleColor(Color.clear) : new StyleColor(StyleKeyword.Null);
        }

        // Oversized and over-tilted on the first frame, then settles into the hover pose. Tilts are added to restTilt.
        private void Slam(VisualElement element, float restTilt, float slamScale, float slamTilt, float scale, float tilt)
        {
            TweenSettings settle = anim.hover.settle;
            Quaternion from = Quaternion.Euler(0f, 0f, restTilt + slamTilt);
            element.style.scale = new Scale(Vector2.one * slamScale);
            element.style.rotate = new Rotate(new Angle(restTilt + slamTilt, AngleUnit.Degree));
            slams.Add(Tween.Scale(element.transform, new TweenSettings<Vector3>(Vector3.one * slamScale, Vector3.one * scale, settle)));
            slams.Add(Tween.Rotation(element.transform, new TweenSettings<Quaternion>(from, Quaternion.Euler(0f, 0f, restTilt + tilt), settle)));
        }

        // Eases an element from the pose of poseFrom back to rest (scale 1, rest tilt).
        private void Release(VisualElement element, VisualElement poseFrom, float restTilt)
        {
            TweenSettings back = anim.hover.release;
            Vector3 scale = poseFrom.style.scale.value.value;
            // Read the tilt from the matrix: the style stores it as angle + axis, so its angle alone loses the sign.
            Quaternion tilt = poseFrom.transform.matrix.rotation;
            element.style.scale = new Scale(scale);
            element.style.rotate = tilt;
            slams.Add(Tween.Scale(element.transform, new TweenSettings<Vector3>(scale, Vector3.one, back)));
            slams.Add(Tween.Rotation(element.transform, new TweenSettings<Quaternion>(tilt, Quaternion.Euler(0f, 0f, restTilt), back)));
        }

        private static void SetPose(VisualElement element, Vector3 scale, float tilt)
        {
            element.style.scale = new Scale(scale);
            element.style.rotate = new Rotate(new Angle(tilt, AngleUnit.Degree));
        }

        // Eases one shape from its last pose to a new random one, then starts the next move from there.
        // Each shape picks its own pose and duration, so the shapes never move in step.
        private void MoveShape(int i, Pose from)
        {
            HoverMotion h = anim.hover;
            VisualElement shape = shapes[i];
            var to = new Pose
            {
                scale = new Vector2(Random.Range(h.jitterScaleX.x, h.jitterScaleX.y), Random.Range(h.jitterScaleY.x, h.jitterScaleY.y)),
                rotation = Random.Range(-h.jitterRotation, h.jitterRotation),
                offset = new Vector2(Random.Range(-h.jitterOffset.x, h.jitterOffset.x), Random.Range(-h.jitterOffset.y, h.jitterOffset.y)),
            };
            var timing = new TweenSettings(Random.Range(h.jitterDuration.x, h.jitterDuration.y), h.jitterEase, useUnscaledTime: true);
            shapeTweens[i] = Tween.Custom(0f, 1f, timing, t => Pose.Lerp(from, to, t).ApplyTo(shape))
                                  .OnComplete(() => MoveShape(i, to));
        }

        /// <summary>A full-size image child (scale-to-fit), ignoring the pointer.</summary>
        public static VisualElement FillImage(Texture2D image)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.width = Length.Percent(100f);
            element.style.height = Length.Percent(100f);
            element.style.backgroundImage = new StyleBackground(image);
            element.style.backgroundPositionX = BackgroundPropertyHelper.ConvertScaleModeToBackgroundPosition(ScaleMode.ScaleToFit);
            element.style.backgroundPositionY = BackgroundPropertyHelper.ConvertScaleModeToBackgroundPosition(ScaleMode.ScaleToFit);
            element.style.backgroundRepeat = BackgroundPropertyHelper.ConvertScaleModeToBackgroundRepeat(ScaleMode.ScaleToFit);
            element.style.backgroundSize = BackgroundPropertyHelper.ConvertScaleModeToBackgroundSize(ScaleMode.ScaleToFit);
            return element;
        }

        private struct Pose
        {
            public Vector2 scale, offset;
            public float rotation;

            public static readonly Pose Rest = new() { scale = Vector2.one };

            public static Pose Lerp(Pose a, Pose b, float t) => new()
            {
                scale = Vector2.LerpUnclamped(a.scale, b.scale, t),
                offset = Vector2.LerpUnclamped(a.offset, b.offset, t),
                rotation = Mathf.LerpUnclamped(a.rotation, b.rotation, t),
            };

            public void ApplyTo(VisualElement element)
            {
                element.style.scale = new Scale(scale);
                element.style.rotate = new Rotate(new Angle(rotation, AngleUnit.Degree));
                element.style.translate = new Translate(offset.x, offset.y);
            }
        }
    }
}
