using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceHitFeedback : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        private Image image;
        private void Awake(){image=GetComponent<Image>();}
        public void OnPointerDown(PointerEventData data){if(GetComponent<Button>().interactable)image.color=new Color(.25f,.8f,1,.16f);}
        public void OnPointerUp(PointerEventData data){image.color=Color.clear;}
        public void OnPointerExit(PointerEventData data){image.color=Color.clear;}
        private void OnDisable(){if(image!=null)image.color=Color.clear;}
    }
}
