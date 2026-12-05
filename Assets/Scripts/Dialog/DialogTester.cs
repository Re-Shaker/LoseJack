using UnityEngine;
using UnityEngine.InputSystem;

namespace LoseJack.Dialog
{
    /// <summary>Test scene helper: plays a sequence on start. Press R to replay it.</summary>
    public class DialogTester : MonoBehaviour
    {
        [SerializeField] private DialogSystem dialog;
        [SerializeField] private DialogSequence sequence;

        private void OnEnable() => dialog.Ended += OnEnded;
        private void OnDisable() => dialog.Ended -= OnEnded;

        private void Start() => dialog.Play(sequence);

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                dialog.Play(sequence);
        }

        private void OnEnded() => Debug.Log("Dialog finished. Press R to replay.");
    }
}
