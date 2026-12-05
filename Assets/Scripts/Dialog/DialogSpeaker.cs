using UnityEngine;

namespace LoseJack.Dialog
{
    /// <summary>A character who speaks in dialog: name tag text, portrait and portrait shadow.</summary>
    [CreateAssetMenu(menuName = "LoseJack/Dialog Speaker", fileName = "DialogSpeaker")]
    public class DialogSpeaker : ScriptableObject
    {
        public string speakerName;
        public Texture2D portrait;

        [Tooltip("Black shadow drawn behind the portrait. Leave empty for no shadow.")]
        public Texture2D shadow;
    }
}
