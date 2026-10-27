using UnityEngine;

namespace EscapeWay.Presentation
{
    [ExecuteAlways]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect last;
        private int width, height;
        private void OnEnable() { Apply(); }
        private void Update() { if (last != Screen.safeArea || width != Screen.width || height != Screen.height) Apply(); }
        private void Apply()
        {
            if (Screen.width < 1 || Screen.height < 1) return;
            last = Screen.safeArea; width = Screen.width; height = Screen.height;
            var r = (RectTransform)transform;
            r.anchorMin = new Vector2(last.xMin / width, last.yMin / height);
            r.anchorMax = new Vector2(last.xMax / width, last.yMax / height); r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
