using System;
using System.Collections;
using LoseJack.Audio;
using PrimeTween;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace LoseJack.UI
{
    /// <summary>
    /// Persona 5–style multi-layered diagonal stinger transition drawn procedurally in UI Toolkit:
    /// two sheared full-screen slabs (lead color, then chase color 0.09s behind) sweep across the viewport,
    /// guaranteeing 100% edge-to-edge coverage at any aspect ratio while scenes load or screens swap underneath.
    /// Play(scene) loads that scene behind the wipe; Play(covered, revealing) swaps screens inside a scene;
    /// Reveal(revealing) opens a scene: it starts on black and plays the whole wipe over it.
    /// Raises Finished once the wipe is gone. One instance lives across scenes, created on startup from Resources/Transition.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class TransitionScreen : MonoBehaviour
    {
        private const float VerticalOverscan = 4f;
        private const float HorizontalMargin = 8f;
        private static readonly ushort[] SingleQuadIndices = { 0, 1, 2, 0, 2, 3 };
        private static readonly ushort[] DoubleQuadIndices = { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };

        public static TransitionScreen Instance { get; private set; }

        /// <summary>Runtime accessibility toggle that swaps the diagonal wipe for a smooth fade.</summary>
        public static bool ReducedMotion { get; set; }

        [Tooltip("Timing, shear angle, and colors of the diagonal wipe. Required.")]
        [SerializeField] private TransitionAnimation animations;

        public event Action Finished;

        /// <summary>Raised as the wipe starts uncovering the screen (with the revealing callback), also after Play(scene) loads a scene.</summary>
        public event Action Revealing;

        public bool IsPlaying { get; private set; }

        private VisualElement overlay;
        private Sequence motion;
        private Coroutine running;

        private bool useFade;
        private bool showLead;
        private bool showChase;
        private bool showBackdrop; // full black under the slabs, so an opening wipe slashes across black, not the screen
        private float leadProgress;
        private float chaseProgress;
        private float fadeAlpha;

        private readonly Vertex[] singleQuad = new Vertex[4];
        private readonly Vertex[] doubleQuad = new Vertex[8];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateOnStartup()
        {
            var prefab = Resources.Load<TransitionScreen>("Transition");
            if (prefab) Instantiate(prefab).name = prefab.name;
            else Debug.LogError("TransitionScreen: no prefab at Resources/Transition, so there are no transitions.");
        }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (!animations)
            {
                Debug.LogError("TransitionScreen: assign a TransitionAnimation asset.", this);
                return;
            }

            var document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            root.Clear();

            overlay = new VisualElement { name = "transition-wipe" };
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0f;
            overlay.style.top = 0f;
            overlay.style.right = 0f;
            overlay.style.bottom = 0f;
            overlay.style.overflow = Overflow.Hidden;
            overlay.pickingMode = PickingMode.Position; // blocks clicks on the screen underneath while playing
            overlay.style.display = DisplayStyle.None;
            overlay.generateVisualContent += DrawWipe;
            root.Add(overlay);

            IsPlaying = false;
        }

        private void OnDisable()
        {
            if (running != null)
            {
                StopCoroutine(running);
                running = null;
            }
            motion.Stop();
            showBackdrop = false;
            if (overlay != null)
            {
                overlay.generateVisualContent -= DrawWipe;
                overlay = null;
            }
            IsPlaying = false;
        }

        /// <summary>
        /// Plays the transition. scene: a scene (in Build Settings) to load once the screen is fully covered;
        /// the wipe exits once both the hold and scene load finish. Null or empty: just plays the wipe.
        /// reverse: flips the default sweep direction. Returns false (and does nothing) while already playing or broken.
        /// </summary>
        public bool Play(string scene = null, bool reverse = false)
        {
            if (overlay == null || IsPlaying) return false;
            running = StartCoroutine(Run(scene, null, null, animations.hold, reverse));
            return true;
        }

        /// <summary>
        /// Plays the transition with the quick hold, to swap screens inside a scene. covered runs once the screen
        /// is 100% covered; revealing runs as the trailing edge begins uncovering. reverse flips the default sweep
        /// direction. Either callback can be null. Returns false (and runs neither) while already playing or broken.
        /// </summary>
        public bool Play(Action covered, Action revealing, bool reverse = false)
        {
            if (overlay == null || IsPlaying) return false;
            running = StartCoroutine(Run(null, covered, revealing, animations.quickHold, reverse));
            return true;
        }

        /// <summary>
        /// Opens a scene: the screen starts black (call it before the first frame, e.g. from Start), the wipe slashes
        /// across it with openingHold, and revealing runs as it starts uncovering. No wipe sound (WebGL audio is locked
        /// before the first click). If it can't play (already playing, no asset), revealing runs at once.
        /// </summary>
        public void Reveal(Action revealing)
        {
            if (overlay == null || IsPlaying)
            {
                revealing?.Invoke();
                return;
            }
            running = StartCoroutine(Run(null, null, revealing, animations.openingHold, false, opening: true));
        }

        private IEnumerator Run(string scene, Action covered, Action revealing, float hold, bool reverse, bool opening = false)
        {
            IsPlaying = true;
            TransitionAnimation a = animations;
            useFade = ReducedMotion || a.reducedMotion;

            if (!opening && SoundManager.Instance && a.wipeSound)
                SoundManager.Instance.PlaySfx(a.wipeSound);

            overlay.style.display = DisplayStyle.Flex;

            if (opening)
            {
                // Black from the first frame; the first frames are slow (layout, fonts, WebGL warm-up), so wait them out.
                showBackdrop = true;
                overlay.MarkDirtyRepaint();
                yield return null;
                yield return null;
            }

            if (useFade)
            {
                fadeAlpha = 0f;
                overlay.MarkDirtyRepaint();

                motion = Sequence.Create(useUnscaledTime: true)
                    .Group(Tween.Custom(new TweenSettings<float>(0f, 1f, a.reducedFade), SetFade));
                yield return motion.ToYieldInstruction();

                fadeAlpha = 1f;
                showBackdrop = false;
                overlay.MarkDirtyRepaint();

                yield return WaitWhileCovered(scene, covered, hold);

                revealing?.Invoke();
                Revealing?.Invoke();
                motion = Sequence.Create(useUnscaledTime: true)
                    .Group(Tween.Custom(new TweenSettings<float>(1f, 0f, a.reducedFade), SetFade));
                yield return motion.ToYieldInstruction();
            }
            else
            {
                float dir = (a.leftToRight ^ reverse) ? 1f : -1f;
                leadProgress = -dir;
                chaseProgress = -dir;
                showLead = true;
                showChase = true;
                overlay.MarkDirtyRepaint();

                // In: leading slab slashes in first; chasing slab follows chaseDelay behind.
                // Lead holds at 0 (full coverage) until Chase reaches 0 so there is never a gap between slabs.
                TweenSettings chaseEnter = a.enter;
                chaseEnter.startDelay += a.chaseDelay;

                motion = Sequence.Create(useUnscaledTime: true)
                    .Group(Tween.Custom(new TweenSettings<float>(-dir, 0f, a.enter), SetLead))
                    .Group(Tween.Custom(new TweenSettings<float>(-dir, 0f, chaseEnter), SetChase));
                yield return motion.ToYieldInstruction();

                // Screen is 100% opaque behind Chase: hide Lead cleanly underneath before swapping/exiting.
                showLead = false;
                showBackdrop = false;
                chaseProgress = 0f;
                overlay.MarkDirtyRepaint();

                yield return WaitWhileCovered(scene, covered, hold);

                // Out: Chase's trailing diagonal edge sweeps off-screen to reveal the new screen.
                revealing?.Invoke();
                Revealing?.Invoke();
                motion = Sequence.Create(useUnscaledTime: true)
                    .Group(Tween.Custom(new TweenSettings<float>(0f, dir, a.exit), SetChase));
                yield return motion.ToYieldInstruction();
            }

            showLead = false;
            showChase = false;
            showBackdrop = false;
            fadeAlpha = 0f;
            overlay.style.display = DisplayStyle.None;
            running = null;
            IsPlaying = false;
            Finished?.Invoke();
        }

        private static IEnumerator WaitWhileCovered(string scene, Action covered, float hold)
        {
            covered?.Invoke();
            float revealAt = Time.unscaledTime + hold;
            AsyncOperation load = string.IsNullOrEmpty(scene) ? null : SceneManager.LoadSceneAsync(scene);
            while (Time.unscaledTime < revealAt || (load != null && !load.isDone))
                yield return null;
            if (load != null) yield return null; // the new scene's first frame is slow; start the exit after it
        }

        private void SetLead(float value)
        {
            leadProgress = value;
            overlay?.MarkDirtyRepaint();
        }

        private void SetChase(float value)
        {
            chaseProgress = value;
            overlay?.MarkDirtyRepaint();
        }

        private void SetFade(float value)
        {
            fadeAlpha = value;
            overlay?.MarkDirtyRepaint();
        }

        private void DrawWipe(MeshGenerationContext context)
        {
            if (!animations || overlay == null) return;
            Rect rect = overlay.contentRect;
            float w = rect.width;
            float h = rect.height;
            if (w <= 0f || h <= 0f) return;

            if (showBackdrop)
            {
                WriteRect(singleQuad, 0, 0f, 0f, w, h, animations.chaseColor);
                MeshWriteData backdrop = context.Allocate(4, 6);
                backdrop.SetAllVertices(singleQuad);
                backdrop.SetAllIndices(SingleQuadIndices);
            }

            if (useFade)
            {
                if (fadeAlpha <= 0f) return;
                Color c = animations.chaseColor;
                c.a *= fadeAlpha;
                WriteRect(singleQuad, 0, 0f, 0f, w, h, c);
                MeshWriteData fadeMesh = context.Allocate(4, 6);
                fadeMesh.SetAllVertices(singleQuad);
                fadeMesh.SetAllIndices(SingleQuadIndices);
                return;
            }

            int slabCount = (showLead ? 1 : 0) + (showChase ? 1 : 0);
            if (slabCount == 0) return;

            float yTop = -VerticalOverscan;
            float yBot = h + VerticalOverscan;
            float spanH = h + 2f * VerticalOverscan;
            float shearX = Mathf.Tan(animations.shearAngle * Mathf.Deg2Rad) * spanH;

            // Minimum slab width guaranteeing 100% coverage at progress == 0 with zero corner leaks:
            // W_slab = W + |tan(theta)| * H_span + 2 * margin.
            float slabW = w + Mathf.Abs(shearX) + 2f * HorizontalMargin;
            float coverLeft = -Mathf.Max(0f, shearX) - HorizontalMargin;

            Vertex[] verts = slabCount == 2 ? doubleQuad : singleQuad;
            int offset = 0;

            if (showLead)
            {
                WriteShearedSlab(verts, offset, coverLeft + leadProgress * slabW, slabW, shearX, yTop, yBot, animations.leadColor);
                offset += 4;
            }
            if (showChase)
            {
                WriteShearedSlab(verts, offset, coverLeft + chaseProgress * slabW, slabW, shearX, yTop, yBot, animations.chaseColor);
            }

            MeshWriteData mesh = context.Allocate(slabCount * 4, slabCount * 6);
            mesh.SetAllVertices(verts);
            mesh.SetAllIndices(slabCount == 2 ? DoubleQuadIndices : SingleQuadIndices);
        }

        private static void WriteShearedSlab(Vertex[] verts, int offset, float xLeft, float slabW, float shearX, float yTop, float yBot, Color32 tint)
        {
            float xRight = xLeft + slabW;
            verts[offset] = new Vertex { position = new Vector3(xLeft + shearX, yTop, Vertex.nearZ), tint = tint };
            verts[offset + 1] = new Vertex { position = new Vector3(xRight + shearX, yTop, Vertex.nearZ), tint = tint };
            verts[offset + 2] = new Vertex { position = new Vector3(xRight, yBot, Vertex.nearZ), tint = tint };
            verts[offset + 3] = new Vertex { position = new Vector3(xLeft, yBot, Vertex.nearZ), tint = tint };
        }

        private static void WriteRect(Vertex[] verts, int offset, float x, float y, float w, float h, Color32 tint)
        {
            verts[offset] = new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = tint };
            verts[offset + 1] = new Vertex { position = new Vector3(x + w, y, Vertex.nearZ), tint = tint };
            verts[offset + 2] = new Vertex { position = new Vector3(x + w, y + h, Vertex.nearZ), tint = tint };
            verts[offset + 3] = new Vertex { position = new Vector3(x, y + h, Vertex.nearZ), tint = tint };
        }
    }
}
