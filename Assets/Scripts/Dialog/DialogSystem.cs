using System;
using LoseJack.UI;
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace LoseJack.Dialog
{
    /// <summary>
    /// Plays a DialogSequence in the dialog box imported from Figma (DialogFixed.uxml).
    /// Text types out; Click or Submit finishes the line, then goes to the next one.
    /// The box is animated by a DialogAnimation asset (optional: without one, show/hide is instant).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogSystem : MonoBehaviour
    {
        [Tooltip("Motion of the box. Leave empty for instant show/hide.")]
        [SerializeField] private DialogAnimation animations;

        [Header("Typing")]
        [Tooltip("Typewriter speed in characters per second. 0 shows each line instantly.")]
        [SerializeField, Min(0f)] private float charactersPerSecond = 40f;

        [Tooltip("Seconds before typing starts when the box pops (first line, speaker change), so it starts as the box lands.")]
        [SerializeField, Min(0f)] private float firstLineDelay = 0.12f;

        [Tooltip("Extra seconds after a , or ; that ends a word.")]
        [SerializeField, Min(0f)] private float commaPause = 0.1f;

        [Tooltip("Extra seconds after a . ! or ? that ends a word.")]
        [SerializeField, Min(0f)] private float sentencePause = 0.22f;

        [Tooltip("Extra seconds after each dot of an ellipsis (...).")]
        [SerializeField, Min(0f)] private float ellipsisDotPause = 0.08f;

        /// <summary>Raised when a sequence starts.</summary>
        public event Action Started;

        /// <summary>Raised when a line starts showing.</summary>
        public event Action<DialogLine> LineStarted;

        /// <summary>Raised after the last line is dismissed (the exit animation may still be playing).</summary>
        public event Action Ended;

        public bool IsPlaying => sequence != null;

        private VisualElement frame;
        private readonly VisualElement[] parts = new VisualElement[Enum.GetValues(typeof(DialogPart)).Length];
        private Label speakerName, bodyText;
        private InputAction submitAction, clickAction;
        private Sequence motion;
        private IdleRunner idle;

        private DialogSequence sequence;
        private int lineIndex;
        private int shownChars;
        private float typeTimer;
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
            //   └─ [1] box group: [0] back A, [1] back B, [2] fill, [3] nameplate group (holds the name Label), [4] text Label
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            frame = root.childCount > 0 ? root[0] : null;

            if (frame == null || frame.childCount < 2 || frame[0].childCount < 2 || frame[1].childCount < 5
                || frame[1][3].Q<Label>() == null || frame[1][4] is not Label)
            {
                Debug.LogError("DialogSystem: the dialog UXML doesn't match the expected layout " +
                               "(a portrait group with shadow + portrait, then a box group with 3 box images, " +
                               "the nameplate group and the text Label).", this);
                frame = null;
                return;
            }

            VisualElement box = frame[1];
            parts[(int)DialogPart.Shadow] = frame[0][0];
            parts[(int)DialogPart.Portrait] = frame[0][1];
            parts[(int)DialogPart.BoxBackA] = box[0];
            parts[(int)DialogPart.BoxBackB] = box[1];
            parts[(int)DialogPart.BoxFill] = box[2];
            parts[(int)DialogPart.Nameplate] = box[3];
            parts[(int)DialogPart.Text] = box[4];
            parts[(int)DialogPart.Box] = box;
            speakerName = box[3].Q<Label>();
            bodyText = (Label)box[4];
            idle = new IdleRunner(parts); // after the lookups: it wraps every part in a container

            frame.style.display = IsPlaying ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsPlaying)
            {
                DialogAnimation.ResetToRest(parts); // OnDisable may have stopped a motion half-way
                if (animations) idle.Play(animations.idle);
                ShowLine();
            }
        }

        private void OnDisable()
        {
            motion.Stop();
            idle?.Dispose(); // restore the layout, so the lookups work again on the next OnEnable
            idle = null;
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
            if (!isActiveAndEnabled) // disabled: OnEnable shows the box and the first line
            {
                Started?.Invoke();
                return;
            }
            frame.style.display = DisplayStyle.Flex;
            if (animations)
            {
                motion.Stop();
                DialogAnimation.ResetToRest(parts); // undo the last exit, even if enter no longer covers every part
                idle.Play(animations.idle);
                Animate(animations.enter);
            }
            Started?.Invoke();
            ShowLine();
        }

        /// <summary>Finishes the typing line, or moves to the next line, or ends the sequence.</summary>
        public void Advance()
        {
            if (!IsPlaying) return;

            if (shownChars < CurrentText.Length)
            {
                motion.Complete(); // a skip during the entrance must show the text at once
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
            if (animations) Animate(animations.exit, toPose: true);
            if (motion.isAlive) // hide once the exit finishes, unless a new sequence has started by then
                motion.OnComplete(this, s => { if (!s.IsPlaying) s.Hide(); });
            else
                Hide();
            Ended?.Invoke();
        }

        private void Hide()
        {
            frame.style.display = DisplayStyle.None;
            idle?.Stop(); // null while disabled
        }

        private void Update()
        {
            if (!IsPlaying) return;

            string text = CurrentText;
            if (shownChars < text.Length)
            {
                int before = shownChars;
                typeTimer -= Time.unscaledDeltaTime;
                while (typeTimer <= 0f && shownChars < text.Length)
                    typeTimer += CharacterDelay(text, shownChars++);
                if (shownChars != before) bodyText.text = text.Substring(0, shownChars);
            }

            bool pressed = submitAction.WasPressedThisFrame() || clickAction.WasPressedThisFrame();
            if (pressed && Time.frameCount != playFrame) Advance();
        }

        private void ShowLine()
        {
            DialogLine line = sequence.lines[lineIndex];
            DialogSpeaker speaker = line.speaker;

            speakerName.text = speaker ? speaker.speakerName : "";
            SetImage(parts[(int)DialogPart.Portrait], speaker ? speaker.portrait : null);
            SetImage(parts[(int)DialogPart.Shadow], speaker ? speaker.shadow : null);

            shownChars = charactersPerSecond > 0f ? 0 : line.text.Length;
            // The box pops on the first line and on a speaker change: start typing as it lands.
            bool boxPops = lineIndex == 0 || speaker != sequence.lines[lineIndex - 1].speaker;
            typeTimer = animations && boxPops ? firstLineDelay : 0f;
            bodyText.text = line.text.Substring(0, shownChars);

            if (animations && lineIndex > 0)
                Animate(speaker != sequence.lines[lineIndex - 1].speaker ? animations.speakerChange : animations.nextLine);

            LineStarted?.Invoke(line);
        }

        private void Animate(PartMotion<DialogPart>[] motions, bool toPose = false)
        {
            motion.Complete(); // finish the previous motion so parts never keep a half-way pose
            motion = UIMotion.Play(motions, parts, toPose);
        }

        /// <summary>Seconds to wait after showing text[i]: the base speed plus any punctuation pause.</summary>
        private float CharacterDelay(string text, int i)
        {
            if (charactersPerSecond <= 0f) return 0f;
            float delay = 1f / charactersPerSecond;
            char c = text[i];
            char next = i + 1 < text.Length ? text[i + 1] : ' ';

            if (c == '.' && next == '.') return delay + ellipsisDotPause;
            // No pause mid-word (1,000 or 3.5) or inside ?! runs; still pause before a closing quote.
            if (char.IsLetterOrDigit(next) || next is '.' or '!' or '?') return delay;

            return c switch
            {
                ',' or ';' => delay + commaPause,
                '.' or '!' or '?' => delay + sentencePause,
                _ => delay,
            };
        }

        private static void SetImage(VisualElement element, Texture2D image)
        {
            element.style.display = image ? DisplayStyle.Flex : DisplayStyle.None;
            if (image) element.style.backgroundImage = new StyleBackground(image);
        }
    }
}
