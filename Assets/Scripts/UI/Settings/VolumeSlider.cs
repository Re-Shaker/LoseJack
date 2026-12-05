using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// One volume slider of the settings screen. Drag anywhere on the bar to set the value (0-1).
    /// The knob slides along the slanted track. The red fill is drawn only up to a slanted line through the knob,
    /// so it keeps its Figma shape; the knob hides the cut. Hovering the bar slams the knob bigger (KnobMotion).
    /// Layout: [0] red bar, [1] black bar, [2] slider group: [0] track (Max), [1] fill (Current), [2] knob (SliderEnd).
    /// Create it once the layout is resolved: it reads positions and images.
    /// </summary>
    public class VolumeSlider
    {
        public event Action<VolumeSlider> Changed;

        public float Value { get; private set; } = 1f;

        /// <summary>Off while the screen opens or closes: hover and drag do nothing. Turning it off ends a drag.</summary>
        public bool Interactive
        {
            get => interactive;
            set
            {
                interactive = value;
                if (!value && dragging) root.ReleasePointer(dragPointer);
                else if (value && hovered && !dragging) Enter(); // the pointer was already on the bar
            }
        }

        private readonly VisualElement root, group, fill, knob;
        private readonly KnobMotion motion;
        private readonly Vector2 travel, knobCenter;
        private readonly float lean; // horizontal shift of the cut per pixel up
        private readonly Texture2D fillTexture;
        private readonly Rect fillUv; // the fill image's part of its texture (0-1)
        private Vector2 knobOffset;
        private static readonly ushort[] QuadIndices = { 0, 1, 2, 0, 2, 3 };
        private float knobScale = 1f, knobTilt;
        private bool interactive, hovered, dragging;
        private int dragPointer;
        private Tween knobTween;

        /// <param name="travel">How far the knob moves from 0 to 1, in pixels (along the track).</param>
        /// <param name="edgeAngle">The knob's slant, in degrees from vertical (clockwise). The fill is cut at this angle.</param>
        public VolumeSlider(VisualElement root, KnobMotion motion, Vector2 travel, float edgeAngle)
        {
            this.root = root;
            this.motion = motion;
            this.travel = travel;
            lean = Mathf.Tan(edgeAngle * Mathf.Deg2Rad);
            group = root[2];
            fill = group[1];
            knob = group[2];
            knobCenter = knob.layout.center; // the knob's rest place (value 1), in the group
            knob.style.transformOrigin = new TransformOrigin(Length.Percent(50f), Length.Percent(50f));

            // The fill draws its image itself, cut at the knob. It needs a PNG (Texture or Sprite).
            Background image = fill.resolvedStyle.backgroundImage;
            if (image.sprite)
            {
                fillTexture = image.sprite.texture;
                Rect r = image.sprite.textureRect;
                fillUv = new Rect(r.x / fillTexture.width, r.y / fillTexture.height, r.width / fillTexture.width, r.height / fillTexture.height);
            }
            else
            {
                fillTexture = image.texture;
                fillUv = new Rect(0f, 0f, 1f, 1f);
            }
            if (fillTexture)
            {
                fill.style.backgroundImage = new StyleBackground(StyleKeyword.None);
                fill.generateVisualContent += DrawFill;
            }
            else Debug.LogError("VolumeSlider: the fill (Current) image isn't a PNG, so it can't follow the knob. Rasterize it in Figma.");

            // The black bar is the hit area: the bar roots overlap each other, the bars don't.
            // Pointer events from it bubble up to the root, which handles them.
            root[1].pickingMode = PickingMode.Position;
            root.RegisterCallback<PointerEnterEvent>(_ => Enter());
            root.RegisterCallback<PointerLeaveEvent>(_ => Leave());
            root.RegisterCallback<PointerDownEvent>(OnDown);
            root.RegisterCallback<PointerMoveEvent>(OnMove);
            root.RegisterCallback<PointerUpEvent>(OnUp);
            root.RegisterCallback<PointerCaptureOutEvent>(_ => EndDrag());
        }

        /// <summary>Sets the value without raising Changed.</summary>
        public void SetValue(float value)
        {
            Value = Mathf.Clamp01(value);
            knobOffset = -(1f - Value) * travel;
            knob.style.translate = new Translate(knobOffset.x, knobOffset.y);
            fill.MarkDirtyRepaint();
        }

        /// <summary>Stops the knob motion and ends any hover or drag.</summary>
        public void Stop()
        {
            knobTween.Stop();
            ApplyKnob(1f, 0f);
            hovered = false;
            dragging = false;
        }

        // The fill image on a quad that ends at the slanted line through the knob's center.
        private void DrawFill(MeshGenerationContext context)
        {
            if (!fillTexture) return;
            float w = fill.layout.width, h = fill.layout.height;
            if (w <= 0f || h <= 0f) return;
            Vector2 c = knobCenter + knobOffset - fill.layout.position; // knob center, in the fill
            float top = Mathf.Clamp(c.x + c.y * lean, 0f, w);
            float bottom = Mathf.Clamp(c.x - (h - c.y) * lean, 0f, w);

            MeshWriteData mesh = context.Allocate(4, 6, fillTexture);
            Vertex Corner(float x, float y)
            {
                return new Vertex
                {
                    position = new Vector3(x, y, Vertex.nearZ),
                    tint = Color.white,
                    uv = new Vector2(fillUv.x + fillUv.width * x / w, fillUv.y + fillUv.height * (1f - y / h)),
                };
            }
            mesh.SetAllVertices(new[] { Corner(0f, 0f), Corner(top, 0f), Corner(bottom, h), Corner(0f, h) });
            mesh.SetAllIndices(QuadIndices);
        }

        private void Enter()
        {
            hovered = true;
            if (!Interactive || dragging) return;
            KnobMotion m = motion;
            PoseKnob(m.slamScale, m.slamTilt, m.scale, m.tilt, m.settle);
        }

        private void Leave()
        {
            hovered = false;
            if (dragging || knobScale == 1f && knobTilt == 0f) return;
            PoseKnob(knobScale, knobTilt, 1f, 0f, motion.release);
        }

        private void OnDown(PointerDownEvent e)
        {
            if (!Interactive || e.button != 0) return;
            dragging = true;
            dragPointer = e.pointerId;
            root.CapturePointer(e.pointerId);
            PoseKnob(knobScale, knobTilt, motion.dragScale, motion.dragTilt, motion.grab);
            SetFromPointer(e.position);
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (dragging && root.HasPointerCapture(e.pointerId)) SetFromPointer(e.position);
        }

        private void OnUp(PointerUpEvent e)
        {
            if (!dragging) return;
            hovered = root[1].worldBound.Contains(e.position); // Leave events wait while the pointer is captured
            root.ReleasePointer(e.pointerId); // raises PointerCaptureOut, which ends the drag
        }

        // From the drag pose to the hover pose (still on the bar) or to rest.
        private void EndDrag()
        {
            if (!dragging) return;
            dragging = false;
            if (hovered) PoseKnob(knobScale, knobTilt, motion.scale, motion.tilt, motion.settle);
            else PoseKnob(knobScale, knobTilt, 1f, 0f, motion.release);
        }

        // The knob's center follows the pointer along the track.
        private void SetFromPointer(Vector2 panelPosition)
        {
            float x = group.WorldToLocal(panelPosition).x;
            float value = Mathf.Clamp01(1f + (x - knobCenter.x) / travel.x);
            if (Mathf.Approximately(value, Value)) return;
            SetValue(value);
            Changed?.Invoke(this);
        }

        private void PoseKnob(float fromScale, float fromTilt, float toScale, float toTilt, TweenSettings timing)
        {
            knobTween.Stop();
            ApplyKnob(fromScale, fromTilt);
            knobTween = Tween.Custom(new TweenSettings<float>(0f, 1f, timing),
                t => ApplyKnob(Mathf.LerpUnclamped(fromScale, toScale, t), Mathf.LerpUnclamped(fromTilt, toTilt, t)));
        }

        private void ApplyKnob(float scale, float tilt)
        {
            knobScale = scale;
            knobTilt = tilt;
            knob.style.scale = new Scale(Vector2.one * scale);
            knob.style.rotate = new Rotate(new Angle(tilt, AngleUnit.Degree));
        }
    }
}
