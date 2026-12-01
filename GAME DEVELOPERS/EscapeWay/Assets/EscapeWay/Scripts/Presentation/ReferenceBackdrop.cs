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
            var i=GetComponent<RawImage>();
            if(i.texture==null)return;
            float a=(float)i.texture.width/i.texture.height;
            float b=rect.width/rect.height;
            float x=Mathf.Min(1,b/a), y=Mathf.Min(1,a/b);
            i.uvRect=new Rect((1-x)*.5f,(1-y)*.5f,x,y);
        }
    }
}
