using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceHitFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, ICanvasRaycastFilter
    {
        private Image image;
        private Color idle;
        private void Awake()
        {
            image = GetComponent<Image>();
            idle = image.color;
            ButtonVisualState.SetFace(image);
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (GetComponent<Button>().interactable)
                image.color = idle.a > 0 ? new Color(.72f, .88f, 1, idle.a) : new Color(.60f, .88f, 1, .52f);
        }
        public void OnPointerUp(PointerEventData data){image.color=idle;}
        public void OnPointerExit(PointerEventData data){image.color=idle;}
        private void OnDisable(){if(image!=null)image.color=idle;}
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera) =>
            ButtonVisualState.Contains((RectTransform)transform, screenPoint, camera);
    }
}
