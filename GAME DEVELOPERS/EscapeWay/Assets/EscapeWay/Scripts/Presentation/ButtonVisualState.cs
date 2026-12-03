using UnityEngine;
using UnityEngine.UI;
namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(Button),typeof(CanvasGroup))]
    public sealed class ButtonVisualState : MonoBehaviour, ICanvasRaycastFilter
    {
        private const int Corner = 16;
        private static Sprite face;
        private Button button;
        private CanvasGroup group;

        private void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            if (button.image != null) SetFace(button.image);
            var bezel = transform.Find("MetalBezel");
            if (bezel != null) bezel.gameObject.SetActive(false);
        }

        public static void SetFace(Image image)
        {
            if (face == null) face = CreateFace();
            image.sprite = face;
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
        }

        private static Sprite CreateFace()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Beveled button", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var deep = new Color(.035f, .13f, .23f);
            var light = new Color(.18f, .59f, .76f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float left = Mathf.Min(x, size - 1 - x) + .5f;
                float bottom = Mathf.Min(y, size - 1 - y) + .5f;
                float edge = Mathf.Min(left, bottom, (left + bottom - Corner) * .707f);
                Color color = Color.Lerp(deep, light, Mathf.Clamp01((4 - edge) / 3));
                if (y > size - 10 && edge > 2) color = Color.Lerp(color, light, .24f);
                color.a = Mathf.Clamp01(edge + .5f);
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        }

        internal static bool Contains(RectTransform transform, Vector2 screenPoint, Camera camera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(transform, screenPoint, camera, out var point))
                return false;
            var rect = transform.rect;
            float corner = Mathf.Min(Corner, Mathf.Min(rect.width, rect.height) * .4f);
            float x = Mathf.Min(point.x - rect.xMin, rect.xMax - point.x);
            float y = Mathf.Min(point.y - rect.yMin, rect.yMax - point.y);
            return x >= 0 && y >= 0 && x + y >= corner;
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera) =>
            Contains((RectTransform)transform, screenPoint, camera);

        private void LateUpdate() => group.alpha = button.interactable ? 1 : .58f;
    }
}
