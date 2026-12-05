using LoseJack.Audio;
using PrimeTween;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>
    /// Persona 5–style diagonal stinger wipe: a sheared crimson slab sweeps across the screen, chased closely by a
    /// sheared black slab. Once black covers the viewport, the screen swaps or loads behind it, and black's trailing
    /// diagonal edge sweeps off to reveal the new screen. Edit in Play mode to tune live.
    /// </summary>
    [CreateAssetMenu(menuName = "LoseJack/Transition Animation", fileName = "TransitionAnimation")]
    public class TransitionAnimation : ScriptableObject
    {
        [Header("Appearance")]
        [Tooltip("Leading slab color (flashes along the slanted leading edge before the chasing slab overtakes it).")]
        public Color leadColor = new(0.84f, 0.12f, 0.13f, 1f);

        [Tooltip("Chasing slab color (covers the screen during the swap/load and reveals the next screen as it exits).")]
        public Color chaseColor = Color.black;

        [Tooltip("Horizontal shear angle in degrees (positive leans '/', matching slanted menu bars).")]
        [Range(-45f, 45f)] public float shearAngle = 24f;

        [Tooltip("Default sweep direction. True sweeps left-to-right; false sweeps right-to-left.")]
        public bool leftToRight = true;

        [Header("Wipe timing")]
        [Tooltip("Seconds after the leading slab starts before the chasing slab follows it (overlapping-action delay).")]
        [Min(0f)] public float chaseDelay = 0.09f;

        [Tooltip("Timing of each slab sweeping from off-screen into full coverage. Keep Use Unscaled Time on.")]
        public TweenSettings enter = new(0.17f, Ease.OutCubic, useUnscaledTime: true);

        [Tooltip("Timing of the black slab sweeping off-screen to reveal the new screen. Keep Use Unscaled Time on.")]
        public TweenSettings exit = new(0.17f, Ease.InCubic, useUnscaledTime: true);

        [Header("Hold")]
        [Tooltip("Minimum seconds the black slab covers the screen during a scene load (also waits for LoadSceneAsync).")]
        [Min(0f)] public float hold = 0.08f;

        [Tooltip("Hold for quick in-scene screen swaps (e.g. main menu <-> settings). 0 swaps immediately with no dead pause.")]
        [Min(0f)] public float quickHold = 0f;

        [Tooltip("Hold for the opening (Reveal): the screen starts black, the wipe slashes across, holds this long, then reveals.")]
        [Min(0f)] public float openingHold = 0.12f;

        [Header("Accessibility")]
        [Tooltip("Replaces the fast diagonal sweep with a smooth fade to Chase Color and back.")]
        public bool reducedMotion;

        [Tooltip("Timing of each half of the reduced-motion fade. Keep Use Unscaled Time on.")]
        public TweenSettings reducedFade = new(0.15f, Ease.InOutQuad, useUnscaledTime: true);

        [Header("Audio (optional)")]
        [Tooltip("Optional whoosh/slash SFX played when the wipe starts.")]
        public Sound wipeSound;
    }
}
