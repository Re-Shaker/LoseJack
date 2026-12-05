using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace LoseJack.Dialog
{
    /// <summary>
    /// Plays a DialogSequence in the dialog box imported from Figma (DialogFixed.uxml).
    /// Text types out; Click or Submit finishes the line, then goes to the next one.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogSystem : MonoBehaviour
    {
        [Tooltip("Typewriter speed in characters per second. 0 shows each line instantly.")]
        [SerializeField, Min(0f)] private float charactersPerSecond = 40f;

        /// <summary>Raised when a sequence starts.</summary>
        public event Action Started;

        /// <summary>Raised when a line starts showing.</summary>
        public event Action<DialogLine> LineStarted;

        /// <summary>Raised after the last line is dismissed.</summary>
        public event Action Ended;

        public bool IsPlaying => sequence != null;

        private VisualElement frame, portrait, shadow;
        private Label speakerName, bodyText;
        private InputAction submitAction, clickAction;

        private DialogSequence sequence;
        private int lineIndex;
        private float shownChars;
        private int playFrame;

        private string CurrentText => sequence.lines[lineIndex].text;

        private void Awake()
        {
            submitAction = InputSystem.actions.FindAction("UI/Submit", true);
            clickAction = InputSystem.actions.FindAction("UI/Click", true);
        }

        private void OnEnable()
        {
            // The Figma connector gives elements no names, so they are found by position.
            // If the layer order of the Figma frame changes, update these lookups.
            //   frame
            //   ├─ [0] portrait group: [0] shadow, [1] portrait
            //   └─ ... 1st Label = speaker name, 2nd Label = dialog text
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            frame = root.childCount > 0 ? root[0] : null;
            var labels = root.Query<Label>().ToList();

            if (frame == null || frame.childCount < 1 || frame[0].childCount < 2 || labels.Count < 2)
            {
                Debug.LogError("DialogSystem: the dialog UXML doesn't match the expected layout " +
                               "(a portrait group with shadow + portrait first, then 2 Labels: name and text).", this);
                frame = null;
                return;
            }

            shadow = frame[0][0];
            portrait = frame[0][1];
            speakerName = labels[0];
            bodyText = labels[1];

            frame.style.display = IsPlaying ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsPlaying) ShowLine();
        }

        /// <summary>Shows the dialog box and plays the sequence from its first line.</summary>
        public void Play(DialogSequence newSequence)
        {
            if (frame == null) return; // layout error already logged
            if (newSequence == null || newSequence.lines == null || newSequence.lines.Length == 0)
            {
                Debug.LogWarning("DialogSystem: sequence is missing or empty.", this);
                return;
            }

            sequence = newSequence;
            lineIndex = 0;
            playFrame = Time.frameCount; // the click that started the dialog must not also advance it
            frame.style.display = DisplayStyle.Flex;
            Started?.Invoke();
            ShowLine();
        }

        /// <summary>Finishes the typing line, or moves to the next line, or ends the sequence.</summary>
        public void Advance()
        {
            if (!IsPlaying) return;

            if (shownChars < CurrentText.Length)
            {
                shownChars = CurrentText.Length;
                bodyText.text = CurrentText;
                return;
            }

            lineIndex++;
            if (lineIndex < sequence.lines.Length)
            {
                ShowLine();
                return;
            }

            sequence = null;
            frame.style.display = DisplayStyle.None;
            Ended?.Invoke();
        }

        private void Update()
        {
            if (!IsPlaying) return;

            string text = CurrentText;
            if (shownChars < text.Length)
            {
                shownChars += charactersPerSecond * Time.unscaledDeltaTime;
                bodyText.text = text.Substring(0, Mathf.Min((int)shownChars, text.Length));
            }

            bool pressed = submitAction.WasPressedThisFrame() || clickAction.WasPressedThisFrame();
            if (pressed && Time.frameCount != playFrame) Advance();
        }

        private void ShowLine()
        {
            DialogLine line = sequence.lines[lineIndex];
            DialogSpeaker speaker = line.speaker;

            speakerName.text = speaker ? speaker.speakerName : "";
            SetImage(portrait, speaker ? speaker.portrait : null);
            SetImage(shadow, speaker ? speaker.shadow : null);

            shownChars = charactersPerSecond > 0f ? 0f : line.text.Length;
            bodyText.text = line.text.Substring(0, (int)shownChars);

            LineStarted?.Invoke(line);
        }

        private static void SetImage(VisualElement element, Texture2D image)
        {
            element.style.display = image ? DisplayStyle.Flex : DisplayStyle.None;
            if (image) element.style.backgroundImage = new StyleBackground(image);
        }
    }
}
