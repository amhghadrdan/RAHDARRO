using UnityEngine;
using UnityEngine.UI;
namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(Button),typeof(CanvasGroup))]
    public sealed class ButtonVisualState : MonoBehaviour
    {
        private Button button; private CanvasGroup group;
        private void Awake() { button=GetComponent<Button>(); group=GetComponent<CanvasGroup>(); }
        private void LateUpdate() { group.alpha=button.interactable?1:.68f; }
    }
}
