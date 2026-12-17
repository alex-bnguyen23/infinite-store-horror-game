using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InfiniteStore
{
    // Focus tick on hover or gamepad selection, confirm on click. Added to every menu button by GameUI.
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [Tooltip("Off for buttons whose action already has its own sound (Resume).")]
        public bool confirmOnClick = true;

        void Awake() => GetComponent<Button>().onClick.AddListener(OnClick);

        public void OnPointerEnter(PointerEventData eventData) => Focus();
        public void OnSelect(BaseEventData eventData) => Focus();

        void Focus()
        {
            if (GameAudio.Instance != null && GetComponent<Button>().interactable) GameAudio.Instance.PlayFocus();
        }

        void OnClick()
        {
            if (confirmOnClick && GameAudio.Instance != null) GameAudio.Instance.PlayConfirm();
        }
    }
}
