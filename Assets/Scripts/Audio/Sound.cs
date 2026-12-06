using UnityEngine;

namespace LoseJack.Audio
{
    /// <summary>A clip with its own volume and pitch, played by SoundManager as music or a sound effect.</summary>
    [CreateAssetMenu(menuName = "LoseJack/Sound", fileName = "Sound")]
    public class Sound : ScriptableObject
    {
        public AudioClip clip;

        [Tooltip("Volume of this clip before the player's volume settings.")]
        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("Base pitch. 1 is normal.")]
        [Range(0.1f, 3f)] public float pitch = 1f;

        [Tooltip("Sound effects only: each play shifts the pitch by a random amount up to this, up or down (0.05 = 5%).")]
        [Range(0f, 0.5f)] public float pitchVariation;

        [Tooltip("Seconds into the clip where playback starts (0 = from the beginning). Looping music still loops back to 0.")]
        [Min(0f)] public float startTime;
    }
}
