using System;
using System.Linq;
using LoseJack.Audio;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// The main menu imported from Figma (Main-Menu.uxml): entrance, idle card drift, button hover,
    /// the A card flip and the light, all timed by a MainMenuAnimation asset.
    /// Raises NewGameClicked and SettingsClicked; LOAD has no function yet.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuScreen : MonoBehaviour
    {
        [Tooltip("Motion of the whole menu. Required.")]
        [SerializeField] private MainMenuAnimation animations;

        [Tooltip("Hover version of the button bars (Figma's WhiteHover): back bar, then front bar. They replace the bars on hover.")]
        [SerializeField] private Texture2D[] hoverBars;

        [Tooltip("The shapes of NEW's hover group as separate images, bottom first, so each can move on its own. " +
                 "Used while the Figma hover group imports as one image; ignored once it imports as separate layers.")]
        [SerializeField] private Texture2D[] hoverShapes;

        public event Action NewGameClicked;
        public event Action SettingsClicked;

        private VisualElement frame;
        private readonly VisualElement[] parts = new VisualElement[Enum.GetValues(typeof(MenuPart)).Length];
        private MenuButton newGame, settings, load;
        private MenuButton[] buttons;
        private VisualElement aCard;
        private VisualElement aFace;
        private IdleRunner idle;
        private Sequence entrance;
        private MenuLight spot;
        private CardFlip flip;

        private void OnEnable()
        {
            if (!animations)
            {
                Debug.LogError("MainMenuScreen: assign a MainMenuAnimation asset.", this);
                return;
            }
            if (hoverBars == null || hoverBars.Length < 2 || !hoverBars[0] || !hoverBars[1])
                Debug.LogError("MainMenuScreen: assign both Hover Bars (back, front), or the bars disappear on hover.", this);

            // Start from a fresh copy of the UXML: the setup below re-parents elements.
            var document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            root.Clear();
            document.visualTreeAsset.CloneTree(root);

            // The Figma connector gives elements no names, so they are found by position.
            // If the layer order of the Figma frame changes, update these lookups.
            //   frame
            //   [0] shadow (bottom-left card)   [1] [2] shadows (bottom-right card)   [3] shadow (top-left card)
            //   [4] card bottom-right   [5] card bottom-left   [6] shadow (top card)   [7] card top
            //   [8] A card group: card images, then the "A" (a Label, or an image if rasterized)   [9] card top-left   [10] light
            //   [11] NEW  [12] SETTINGS  [13] LOAD: each [0] bar group (red bar, black bar), optional hover group, the Label
            //   [14] "LoseJ" Label   [15] "CK" Label
            frame = root.childCount > 0 ? root[0] : null;
            if (!LayoutMatches())
            {
                Debug.LogError("MainMenuScreen: the menu UXML doesn't match the expected layout " +
                               "(4 cards with shadows, the A card group, the light, 3 buttons, 2 title Labels).", this);
                frame = null;
                return;
            }

            VisualElement[] f = frame.Children().ToArray();
            frame.style.overflow = Overflow.Hidden; // the cards hang off-screen (Figma clipping is off so they import whole)
            frame.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore); // only the buttons take the pointer

            // Each card moves with its shadow: both go into one wrapper, at the card's place in the draw order.
            parts[(int)MenuPart.CardBottomLeft] = Group(f[0], f[5]);
            parts[(int)MenuPart.CardBottomRight] = Group(f[1], f[2], f[4]);
            parts[(int)MenuPart.CardTopLeft] = Group(f[3], f[9]);
            parts[(int)MenuPart.CardTop] = Group(f[6], f[7]);
            parts[(int)MenuPart.TitleLeft] = f[14];
            parts[(int)MenuPart.TitleRight] = f[15];
            parts[(int)MenuPart.ACard] = aCard = f[8];
            aFace = f[8][f[8].childCount - 1];
            if (aFace is Label a) a.style.unityTextAlign = TextAnchor.MiddleLeft; // Figma centers the "A" vertically; the import drops it

            if (f[11].childCount > 2) SplitHoverGroup(f[11][1]); // before the buttons read their hover group

            newGame = AddButton(f[11], MenuPart.NewBack);
            settings = AddButton(f[12], MenuPart.SettingsBack);
            load = AddButton(f[13], MenuPart.LoadBack);
            buttons = new[] { newGame, settings, load };

            spot = new MenuLight(f[10], frame, animations);
            idle = new IdleRunner(parts); // after the lookups: it wraps every part in a container

            idle.Play(animations.idle);
            frame.RegisterCallbackOnce<GeometryChangedEvent>(_ => OnFirstLayout());
        }

        private void OnDisable()
        {
            if (frame == null) return;
            entrance.Stop();
            idle.Stop();
            foreach (MenuButton b in buttons) b.Stop();
            spot.Stop();
            flip?.Reset(0f);
            flip = null;
            frame = null;
        }

        private void Update()
        {
            if (frame == null) return;
            flip?.Tick(Time.unscaledDeltaTime);
        }

        // Setup that needs sizes and resolved styles.
        private void OnFirstLayout()
        {
            if (frame == null) return;
            foreach (MenuButton b in buttons) b.CaptureRest();

            // Buttons without a hover group of their own get a copy of NEW's (same size), centered on their label.
            if (newGame.HoverGroup != null)
                foreach (MenuButton b in buttons)
                    if (b.HoverGroup == null) CopyHoverGroup(newGame, b);
        }

        /// <summary>
        /// Plays the entrance, turns on the light and restarts the A card's flip timer. The buttons react once it ends.
        /// MainMenuFlow calls it as a transition reveals the menu: on start, and on the way back from Settings.
        /// </summary>
        public void PlayEntrance()
        {
            if (frame == null) return;
            entrance.Stop();
            SetInteractive(false);
            if (flip != null) // a replay: the clicked button kept its hover look under the cover
                foreach (MenuButton b in buttons) b.Reset();

            entrance = UIMotion.Play(animations.enter, parts);
            entrance.OnComplete(this, s => s.SetInteractive(true));
            spot.Appear();
            float firstFlip = entrance.durationTotal + animations.flip.firstDelay;
            if (flip == null) flip = new CardFlip(aCard, aFace, null, firstFlip, animations.flip);
            else flip.Reset(firstFlip);
        }

        private MenuButton AddButton(VisualElement root, MenuPart back)
        {
            var button = new MenuButton(root, hoverBars ?? Array.Empty<Texture2D>(), animations.hover);
            parts[(int)back] = button.Bars[0];          // red bar
            parts[(int)back + 1] = button.Bars[1];      // black bar
            parts[(int)back + 2] = button.Label;
            button.Hovered += b =>
            {
                spot.Aim(b.Bars);
                SoundManager.PlayUi(UISound.Hover);
            };
            button.Unhovered += _ => spot.Release();
            button.Clicked += OnClicked;
            return button;
        }

        private void OnClicked(MenuButton button)
        {
            SoundManager.PlayUi(UISound.Click);
            if (button == newGame) NewGameClicked?.Invoke();
            else if (button == settings) SettingsClicked?.Invoke();
            // LOAD: no function yet.
        }

        private void SetInteractive(bool on)
        {
            foreach (MenuButton b in buttons) b.Interactive = on;
        }

        private bool LayoutMatches()
        {
            if (frame == null || frame.childCount != 16) return false;
            if (frame[8].childCount < 2) return false;
            if (frame[14] is not Label || frame[15] is not Label) return false;
            for (int i = 11; i <= 13; i++)
            {
                VisualElement b = frame[i];
                if (b.childCount < 2 || b[0].childCount != 2 || b[b.childCount - 1] is not Label) return false;
            }
            return true;
        }

        // A full-screen wrapper holding the items, placed where the last item (the card) was.
        private VisualElement Group(params VisualElement[] items)
        {
            var group = new VisualElement { pickingMode = PickingMode.Ignore };
            group.style.position = Position.Absolute;
            group.style.left = 0f;
            group.style.top = 0f;
            group.style.width = Length.Percent(100f);
            group.style.height = Length.Percent(100f);
            frame.Insert(frame.IndexOf(items[^1]), group);
            foreach (VisualElement item in items) group.Add(item);
            return group;
        }

        // Copies the source button's hover group behind the target's label, at the same offset from the label's center.
        private void CopyHoverGroup(MenuButton source, MenuButton target)
        {
            Rect group = source.HoverGroup.layout;
            Rect sourceLabel = source.Label.layout;
            Rect label = target.Label.layout;
            Vector2 center = label.center + (group.center - sourceLabel.center);
            Vector2 size = animations.hover.copySize;

            var holder = new VisualElement { pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = center.x - group.width / 2f;
            holder.style.top = center.y - group.height / 2f;
            holder.style.width = group.width;
            holder.style.height = group.height;
            holder.style.scale = new Scale(size);

            VisualElement copy = Copy(source.HoverGroup);
            copy.style.left = 0f;
            copy.style.top = 0f;
            holder.Add(copy);

            VisualElement root = target.Bars.parent;
            root.Insert(root.IndexOf(target.Bars) + 1, holder); // above the bars, below the label
            target.SetHoverGroup(holder, copy);
        }

        // Replaces a one-image hover group with one child per shape image, so each shape can move on its own.
        private void SplitHoverGroup(VisualElement group)
        {
            if (group.childCount > 0 || hoverShapes == null || hoverShapes.Length == 0) return;
            group.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            foreach (Texture2D shape in hoverShapes)
                if (shape) group.Add(MenuButton.FillImage(shape));
        }

        private static VisualElement Copy(VisualElement source)
        {
            IResolvedStyle s = source.resolvedStyle;
            var copy = new VisualElement { pickingMode = PickingMode.Ignore };
            copy.style.position = Position.Absolute;
            copy.style.left = source.layout.x;
            copy.style.top = source.layout.y;
            copy.style.width = source.layout.width;
            copy.style.height = source.layout.height;
            copy.style.backgroundImage = s.backgroundImage;
            copy.style.backgroundPositionX = s.backgroundPositionX;
            copy.style.backgroundPositionY = s.backgroundPositionY;
            copy.style.backgroundRepeat = s.backgroundRepeat;
            copy.style.backgroundSize = s.backgroundSize;
            copy.style.unityBackgroundImageTintColor = s.unityBackgroundImageTintColor;
            copy.style.rotate = s.rotate;
            copy.style.opacity = s.opacity;
            foreach (VisualElement child in source.Children()) copy.Add(Copy(child));
            return copy;
        }
    }
}
