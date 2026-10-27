using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [ExecuteAlways,RequireComponent(typeof(RawImage))]
    public sealed class ReferenceBackdrop : MonoBehaviour
    {
        private Vector2 last;
        private void OnEnable(){Apply();}
        private void OnRectTransformDimensionsChange(){Apply();}
        private void Update(){if(((RectTransform)transform).rect.size!=last)Apply();}
        private void Apply()
        {
            var rect=((RectTransform)transform).rect;last=rect.size;if(rect.width<1||rect.height<1)return;
            float artWidth=Mathf.Min(rect.width,rect.height*9f/16),artHeight=artWidth*16/9;
            float x=rect.width/artWidth,y=rect.height/artHeight;
            GetComponent<RawImage>().uvRect=new Rect((1-x)*.5f,(1-y)*.5f,x,y);
        }
    }
}
