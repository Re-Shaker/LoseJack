using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// A dollar amount shown by two Labels (the red shadow copy and the white one). RollTo counts to the new value
    /// over time, starting from the number on screen. A number wider than its Figma box shrinks to fit.
    /// </summary>
    public class MoneyCounter
    {
        private readonly Label shadow, main;
        private float shown;
        private Tween roll;

        /// <summary>Raised when a roll reaches its value.</summary>
        public event Action Finished;

        /// <summary>The value it shows or is rolling to.</summary>
        public int Target { get; private set; }

        public MoneyCounter(Label shadow, Label main)
        {
            this.shadow = shadow;
            this.main = main;
            foreach (Label l in new[] { shadow, main })
            {
                l.style.transformOrigin = new TransformOrigin(Length.Percent(0f), Length.Percent(50f)); // shrinks toward its left edge
                l.style.whiteSpace = WhiteSpace.NoWrap; // a fixed-width Figma box (TARGET) would wrap "$1,000" onto a second line; Fit shrinks it instead
            }
        }

        /// <summary>Shows the value at once.</summary>
        public void Set(int value)
        {
            roll.Stop();
            Target = value;
            Show(value);
        }

        public void RollTo(int value, TweenSettings timing)
        {
            roll.Stop();
            Target = value;
            roll = Tween.Custom(new TweenSettings<float>(shown, value, timing), Show).OnComplete(() => Finished?.Invoke());
        }

        private void Show(float value)
        {
            shown = value;
            string text = $"${Mathf.RoundToInt(value):N0}";
            if (main.text == text) return;
            bool longer = text.Length != main.text.Length;
            shadow.text = text;
            main.text = text;
            if (!longer) return; // only a new digit or comma changes the width enough to matter
            Fit(shadow);
            Fit(main);
        }

        private static void Fit(Label label)
        {
            float box = label.layout.width;
            if (!(box > 0f)) return; // not laid out yet
            float width = label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            label.style.scale = new Scale(Vector2.one * (width > box ? box / width : 1f));
        }
    }
}
