using System;
using UnityEngine;

namespace LoseJack.Dialog
{
    /// <summary>A conversation: lines played in order by the DialogSystem.</summary>
    [CreateAssetMenu(menuName = "LoseJack/Dialog Sequence", fileName = "DialogSequence")]
    public class DialogSequence : ScriptableObject
    {
        public DialogLine[] lines;
    }

    [Serializable]
    public class DialogLine
    {
        public DialogSpeaker speaker;

        [TextArea(2, 5)]
        public string text;
    }
}
