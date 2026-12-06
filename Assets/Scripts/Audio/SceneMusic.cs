using UnityEngine;

namespace LoseJack.Audio
{
    /// <summary>
    /// Plays a music track through SoundManager when this scene starts.
    /// Leave the track unassigned to fade out whatever music is playing.
    /// </summary>
    public class SceneMusic : MonoBehaviour
    {
        [Tooltip("Music track to play in this scene. Empty: fade out any playing music.")]
        [SerializeField] private Sound track;

        private void Start()
        {
            if (!SoundManager.Instance) return;
            if (track) SoundManager.Instance.PlayMusic(track);
            else SoundManager.Instance.StopMusic();
        }
    }
}
