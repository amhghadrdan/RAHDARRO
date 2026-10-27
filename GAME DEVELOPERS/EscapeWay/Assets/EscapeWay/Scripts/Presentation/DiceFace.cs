using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class DiceFace : MonoBehaviour
    {
        public int face = 1;
        private int last = -1;
        private static readonly Vector2[] Points = { new Vector2(.24f, .76f), new Vector2(.76f, .76f), new Vector2(.24f, .5f),
            new Vector2(.5f, .5f), new Vector2(.76f, .5f), new Vector2(.24f, .24f), new Vector2(.76f, .24f) };
        public void SetFace(int value)
        {
            if (last == value && transform.childCount == 7) return; last = face = value;
            if (transform.childCount == 0)
            {
                for (int i = 0; i < 7; i++)
                {
                    var p = Points[i]; var pip = UiKit.Rect(transform, "Pip" + i, p.x - .07f, p.y - .07f, p.x + .07f, p.y + .07f).gameObject.AddComponent<Image>();
                    pip.sprite = UiKit.Catalog.circleSprite; pip.color = UiKit.Navy; pip.raycastTarget = false;
                }
            }
            int[][] enabled = { new int[0], new[] { 3 }, new[] { 0, 6 }, new[] { 0, 3, 6 }, new[] { 0, 1, 5, 6 }, new[] { 0, 1, 3, 5, 6 }, new[] { 0, 1, 2, 4, 5, 6 } };
            for (int i = 0; i < 7; i++) transform.GetChild(i).gameObject.SetActive(System.Array.IndexOf(enabled[Mathf.Clamp(value, 0, 6)], i) >= 0);
        }
    }
}
