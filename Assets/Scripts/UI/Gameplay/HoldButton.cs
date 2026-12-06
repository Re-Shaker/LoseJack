using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LoseJack.UI
{
    /// <summary>
    /// Hold-to-confirm for a uGUI Button: Held fires the moment the hold reaches holdDuration, without waiting for
    /// release. Releasing or leaving early cancels. Use Held instead of the Button's OnClick (a click would skip the hold);
    /// the Button stays for its interactable lock and tint.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float holdDuration = 0.5f;
        [Tooltip("Optional: an Image with Image Type Filled. Fills 0 to 1 while held.")]
        [SerializeField] private Image fill;
        [Tooltip("Fires once when the hold completes.")]
        [SerializeField] private UnityEvent held = new UnityEvent();

        private Button button;
        private bool holding;
        private float elapsed;

        private void Awake()
        {
            button = GetComponent<Button>();
            SetFill(0f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Pointer events still arrive on a non-interactable button, so check it here.
            if (eventData.button != PointerEventData.InputButton.Left || !button.IsInteractable())
            {
                return;
            }

            holding = true;
            elapsed = 0f;
        }

        public void OnPointerUp(PointerEventData eventData) => Cancel();
        public void OnPointerExit(PointerEventData eventData) => Cancel();
        private void OnDisable() => Cancel();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                Cancel();
            }
        }

        private void Update()
        {
            if (!holding)
            {
                return;
            }

            if (!button.IsInteractable())
            {
                Cancel();
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            SetFill(elapsed / holdDuration);
            if (elapsed >= holdDuration)
            {
                Cancel();
                held.Invoke();
            }
        }

        private void Cancel()
        {
            holding = false;
            SetFill(0f);
        }

        private void SetFill(float amount)
        {
            if (fill != null)
            {
                fill.fillAmount = Mathf.Clamp01(amount);
            }
        }
    }
}
