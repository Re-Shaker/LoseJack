using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

// PrimeTween's UI Toolkit transform tweens take VisualElement.transform, which Unity 6 marks obsolete (it still works).
#pragma warning disable CS0618

namespace LoseJack.UI
{
    /// <summary>
    /// Runs idle loops (IdleLoop) on UI parts.
    /// Each part gets a wrapper element, and the loops move the wrapper, so they never fight
    /// the part's own enter/exit tweens. Call Dispose to put the parts back where they were.
    /// </summary>
    public class IdleRunner
    {
        private readonly VisualElement[] parts, wrappers;
        private readonly List<Tween> tweens = new();

        /// <param name="parts">The parts, indexed by the part enum. Null entries are skipped.</param>
        public IdleRunner(VisualElement[] parts)
        {
            this.parts = parts;
            wrappers = new VisualElement[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;

                // Same rect as the parent, so the part keeps its position inside it.
                var wrapper = new VisualElement { pickingMode = PickingMode.Ignore };
                wrapper.style.position = Position.Absolute;
                wrapper.style.left = 0f;
                wrapper.style.top = 0f;
                wrapper.style.width = Length.Percent(100f);
                wrapper.style.height = Length.Percent(100f);

                VisualElement parent = parts[i].parent;
                parent.Insert(parent.IndexOf(parts[i]), wrapper);
                wrapper.Add(parts[i]);
                wrappers[i] = wrapper;
            }
        }

        /// <summary>(Re)starts the loops.</summary>
        public void Play<TPart>(IdleLoop<TPart>[] loops) where TPart : Enum
        {
            Stop();
            foreach (VisualElement w in wrappers) // a loop removed since the last Play must not leave its part off-rest
            {
                if (w == null) continue;
                w.style.translate = new Translate(0f, 0f);
                w.style.rotate = new Rotate(new Angle(0f, AngleUnit.Degree));
                w.style.scale = new Scale(Vector2.one);
            }

            foreach (IdleLoop<TPart> loop in loops)
            {
                VisualElement w = wrappers[Convert.ToInt32(loop.part)];
                if (w == null) continue;
                if (loop.kind != IdleKind.Offset) // offset ignores the pivot, so it must not overwrite the other loops' one
                    w.style.transformOrigin = new TransformOrigin(Length.Percent(loop.pivot.x), Length.Percent(loop.pivot.y));

                float a = loop.amount.x;
                Vector3 offset = loop.amount;
                Tween tween = loop.kind switch
                {
                    IdleKind.Rotation => Tween.Rotation(w.transform, new TweenSettings<Quaternion>(
                        Quaternion.Euler(0f, 0f, -a), Quaternion.Euler(0f, 0f, a), loop.timing)),
                    IdleKind.Offset => Tween.Position(w.transform, new TweenSettings<Vector3>(-offset, offset, loop.timing)),
                    _ => Tween.Scale(w.transform, new TweenSettings<Vector3>(Vector3.one * (1f - a), Vector3.one * (1f + a), loop.timing)),
                };
                tween.elapsedTimeTotal = loop.phase * 2f * loop.timing.duration; // a full loop is two swings
                tweens.Add(tween);
            }
        }

        /// <summary>Stops the loops (the parts stay where they are).</summary>
        public void Stop()
        {
            foreach (Tween tween in tweens) tween.Stop();
            tweens.Clear();
        }

        /// <summary>Stops the loops and puts every part back in its old place.</summary>
        public void Dispose()
        {
            Stop();
            for (int i = 0; i < parts.Length; i++)
            {
                if (wrappers[i] == null) continue;
                VisualElement parent = wrappers[i].parent;
                if (parent != null) parent.Insert(parent.IndexOf(wrappers[i]), parts[i]);
                wrappers[i].RemoveFromHierarchy();
            }
        }
    }
}
