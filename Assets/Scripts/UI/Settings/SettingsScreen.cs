using System;
using System.Linq;
using LoseJack.Audio;
using PrimeTween;
using UnityEngine;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// The settings screen imported from Figma (Setting.uxml): the three volume sliders, BACK and CONFIRM.
    /// Hidden until Open(). Dragging a slider changes the volume at once; CONFIRM saves it, BACK puts the old volumes back.
    /// All motion comes from a SettingsAnimation asset. Raises Closed once it has closed.
    /// If something listens to CloseClicked, BACK and CONFIRM only raise it and that listener closes the screen
    /// (the main menu does it under the card transition); otherwise the screen closes itself with its exit.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SettingsScreen : MonoBehaviour
    {
        private static readonly VolumeChannel[] Channels = { VolumeChannel.Master, VolumeChannel.Bgm, VolumeChannel.Sfx };

        [Tooltip("Motion of the whole screen. Required.")]
        [SerializeField] private SettingsAnimation animations;

        [Header("Sliders (match the Figma art)")]
        [Tooltip("How far the knob moves from volume 0 to volume 1, in pixels, along the slanted track.")]
        [SerializeField] private Vector2 knobTravel = new(358f, -14.5f);

        [Tooltip("The knob's slant in degrees from vertical. The red fill is cut at this angle.")]
        [SerializeField] private float fillEdgeAngle = 35f;

        public event Action Closed;

        /// <summary>BACK (false) or CONFIRM (true) was clicked. The listener must call Close(keep).</summary>
        public event Action<bool> CloseClicked;

        public bool IsOpen { get; private set; }

        private VisualElement frame;
        private readonly VisualElement[] parts = new VisualElement[Enum.GetValues(typeof(SettingsPart)).Length];
        private MenuButton back, confirm;
        private VolumeSlider[] sliders;
        private RandomMover[] movers;
        private CardFlip card;
        private Sequence motion;
        private readonly float[] openVolumes = new float[3];
        private bool closing;
        private bool ready, openWhenReady;

        private void OnEnable()
        {
            if (!animations)
            {
                Debug.LogError("SettingsScreen: assign a SettingsAnimation asset.", this);
                return;
            }

            var document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            root.Clear();
            document.visualTreeAsset.CloneTree(root);

            // The Figma connector gives elements no names, so they are found by position.
            // If the layer order of the Figma frame changes, update these lookups.
            //   frame
            //   [0] fill   [1] stripes (8)   [2] pink edge panel   [3] black panel
            //   [4] CONFIRM: [0] bars (red, black), the Label
            //   [5] BACK: [0] bars, [1] hover bars (red, white), the Label
            //   [6] [7] [8] Master / BGM / VFX bars: [0] red bar, [1] black bar, [2] slider (track, fill, knob)
            //   [9] bottom strip   [10] "SETTINGS"   [11] [12] [13] Master / BGM / VFX labels
            //   [14] "Sound Setting" header: white box, red box, text   [15] card front   [16] card back
            frame = root.childCount > 0 ? root[0] : null;
            if (!LayoutMatches())
            {
                Debug.LogError("SettingsScreen: the settings UXML doesn't match the expected layout " +
                               "(stripes, panels, CONFIRM, BACK with hover bars, 3 sliders, header, 2 card sides).", this);
                frame = null;
                return;
            }

            // Positions, tilts and images from the UXML can only be read once the layout is resolved,
            // so the screen is laid out once, invisibly, before it is set up and hidden.
            frame.style.opacity = 0f;
            frame.RegisterCallbackOnce<GeometryChangedEvent>(_ => Setup());
            ready = false;
            openWhenReady = false;
            IsOpen = false;
        }

        private void Setup()
        {
            if (frame == null) return;
            VisualElement[] f = frame.Children().ToArray();
            frame.style.overflow = Overflow.Hidden; // the stripes hang off-screen
            frame.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            frame.pickingMode = PickingMode.Position; // blocks the screen underneath

            // BACK's hover bars become the hover version of both buttons' bars.
            VisualElement hoverBars = f[5][1];
            Texture2D[] hoverImages = hoverBars.Children().Select(Image).ToArray();
            if (hoverImages.Any(i => !i)) Debug.LogError("SettingsScreen: BACK's hover bars have no image, so the buttons show no hover bars.", this);
            hoverBars.RemoveFromHierarchy();
            back = AddButton(f[5], SettingsPart.Back, hoverImages);
            confirm = AddButton(f[4], SettingsPart.Confirm, hoverImages);
            back.CaptureRest();
            confirm.CaptureRest();

            sliders = new VolumeSlider[3];
            for (int i = 0; i < 3; i++)
            {
                VolumeChannel channel = Channels[i];
                sliders[i] = new VolumeSlider(f[6 + i], animations.knob, knobTravel, fillEdgeAngle);
                sliders[i].Changed += s => { if (SoundManager.Instance) SoundManager.Instance.SetVolume(channel, s.Value, save: false); };
            }

            parts[(int)SettingsPart.Fill] = f[0];
            parts[(int)SettingsPart.Stripes] = f[1];
            parts[(int)SettingsPart.EdgePanel] = f[2];
            parts[(int)SettingsPart.Panel] = f[3];
            parts[(int)SettingsPart.MasterBar] = f[6];
            parts[(int)SettingsPart.BgmBar] = f[7];
            parts[(int)SettingsPart.SfxBar] = f[8];
            parts[(int)SettingsPart.BottomStrip] = f[9];
            parts[(int)SettingsPart.Title] = f[10];
            parts[(int)SettingsPart.MasterLabel] = f[11];
            parts[(int)SettingsPart.BgmLabel] = f[12];
            parts[(int)SettingsPart.SfxLabel] = f[13];
            parts[(int)SettingsPart.Header] = f[14];

            // The card back sits on top in Figma, so it is the side shown first.
            VisualElement cardGroup = Group(f[15], f[16]);
            parts[(int)SettingsPart.Card] = cardGroup;
            card = new CardFlip(cardGroup, f[16], f[15], 0f, animations.flip);

            movers = f[1].Children().Select(s => new RandomMover(s, animations.stripes)).ToArray();

            frame.style.display = DisplayStyle.None;
            frame.style.opacity = 1f;
            ready = true;
            if (openWhenReady) Open();
        }

        private void OnDisable()
        {
            if (frame == null) return;
            motion.Stop();
            if (ready) StopIdle();
            frame = null;
            IsOpen = false;
        }

        private void Update()
        {
            if (IsOpen && !closing) card.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>Shows the screen with its entrance. Does nothing if it is already open.</summary>
        public void Open()
        {
            if (frame == null || IsOpen) return;
            if (!ready)
            {
                openWhenReady = true;
                return;
            }
            openWhenReady = false;
            IsOpen = true;
            closing = false;
            motion.Stop();
            SetInteractive(false);
            frame.style.display = DisplayStyle.Flex;

            for (int i = 0; i < 3; i++)
            {
                openVolumes[i] = SoundManager.Instance ? SoundManager.Instance.GetVolume(Channels[i]) : 1f;
                sliders[i].SetValue(openVolumes[i]);
            }

            foreach (VisualElement part in parts) ToRest(part);
            foreach (RandomMover m in movers) m.Play();
            motion = UIMotion.Play(animations.enter, parts);
            card.Reset(motion.durationTotal + animations.flip.firstDelay);
            motion.OnComplete(this, s => s.SetInteractive(true));
        }

        /// <summary>Closes the screen with its exit. keep: save the slider volumes; otherwise put the old ones back. instant: hide at once, no exit.</summary>
        public void Close(bool keep, bool instant = false)
        {
            if (frame == null || !IsOpen || closing) return;
            closing = true;
            SetInteractive(false);
            ApplyVolumes(keep);

            motion.Stop();
            if (instant)
            {
                Hide();
                return;
            }
            motion = UIMotion.Play(animations.exit, parts, toPose: true);
            motion.OnComplete(this, s => s.Hide());
        }

        private void Hide()
        {
            frame.style.display = DisplayStyle.None;
            StopIdle();
            IsOpen = false;
            Closed?.Invoke();
        }

        private void StopIdle()
        {
            foreach (RandomMover m in movers) m.Stop();
            foreach (VolumeSlider s in sliders) s.Stop();
            back.Reset(); // a clicked button keeps its hover look through the exit, then snaps back while hidden
            confirm.Reset();
            card.Reset(0f);
        }

        private MenuButton AddButton(VisualElement root, SettingsPart part, Texture2D[] hoverImages)
        {
            var button = new MenuButton(root, hoverImages, animations.hover);
            parts[(int)part] = root;
            button.Hovered += _ => SoundManager.PlayUi(UISound.Hover);
            button.Clicked += OnClicked;
            return button;
        }

        private void OnClicked(MenuButton button)
        {
            bool keep = button == confirm;
            if (CloseClicked != null)
            {
                // The listener closes the screen later (under its transition): no second click until then,
                // and BACK puts the old volumes back now, so its sound plays at the restored volume.
                SetInteractive(false);
                if (!keep) ApplyVolumes(false);
                CloseClicked(keep);
            }
            else Close(keep); // first, so BACK's sound plays at the restored volume
            SoundManager.PlayUi(keep ? UISound.Click : UISound.Back);
        }

        // keep: save the slider volumes; otherwise put the volumes from Open back (unsaved).
        private void ApplyVolumes(bool keep)
        {
            if (!SoundManager.Instance) return;
            for (int i = 0; i < 3; i++)
                SoundManager.Instance.SetVolume(Channels[i], keep ? sliders[i].Value : openVolumes[i], save: keep);
        }

        private void SetInteractive(bool on)
        {
            back.Interactive = on;
            confirm.Interactive = on;
            foreach (VolumeSlider s in sliders) s.Interactive = on;
        }

        private bool LayoutMatches()
        {
            if (frame == null || frame.childCount != 17) return false;
            if (frame[1].childCount == 0) return false;
            if (frame[4].childCount != 2 || frame[4][0].childCount != 2 || frame[4][1] is not Label) return false;
            if (frame[5].childCount != 3 || frame[5][0].childCount != 2 || frame[5][1].childCount != 2 || frame[5][2] is not Label) return false;
            for (int i = 6; i <= 8; i++)
                if (frame[i].childCount != 3 || frame[i][2].childCount != 3) return false;
            return frame[14].childCount == 3;
        }

        // A wrapper around the items, sized to fit them all, placed where the first item was.
        private VisualElement Group(params VisualElement[] items)
        {
            Rect bounds = items[0].layout;
            foreach (VisualElement item in items)
            {
                Rect r = item.layout;
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin),
                                         Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax));
            }

            var group = new VisualElement { pickingMode = PickingMode.Ignore };
            group.style.position = Position.Absolute;
            group.style.left = bounds.x;
            group.style.top = bounds.y;
            group.style.width = bounds.width;
            group.style.height = bounds.height;
            frame.Insert(frame.IndexOf(items[0]), group);
            foreach (VisualElement item in items)
            {
                Rect r = item.layout;
                item.style.left = r.x - bounds.x;
                item.style.top = r.y - bounds.y;
                group.Add(item);
            }
            return group;
        }

        private static Texture2D Image(VisualElement e)
        {
            Background b = e.resolvedStyle.backgroundImage;
            return b.texture ? b.texture : b.sprite ? b.sprite.texture : null;
        }


        private static void ToRest(VisualElement e)
        {
            if (e == null) return;
            e.style.translate = new Translate(0f, 0f);
            e.style.rotate = new Rotate(new Angle(0f, AngleUnit.Degree));
            e.style.scale = new Scale(Vector2.one);
            e.style.opacity = 1f;
        }
    }
}
