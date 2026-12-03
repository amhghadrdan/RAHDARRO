using UnityEngine;
using UnityEngine.UI;
namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(Button),typeof(CanvasGroup))]
    public sealed class ButtonVisualState : MonoBehaviour, ICanvasRaycastFilter
    {
        private const int Corner = 20;
        private static Sprite face;
        private static Sprite crest;
        private Button button;
        private CanvasGroup group;

        private void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            var image = button.image;
            if (image != null && image.sprite != null && image.sprite != face && image.sprite != crest && image.sprite.texture.isReadable)
                image.alphaHitTestMinimumThreshold = .15f;
        }

        public static void SetFace(Image image, bool primary = false)
        {
            if (face == null) face = CreateFace(false);
            if (primary && crest == null) crest = CreateFace(true);
            image.sprite = primary ? crest : face;
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
        }

        private static Sprite CreateFace(bool primary)
        {
            const int size = 144;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = primary ? "Gilded verdigris glass" : "Glacial blue glass", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var deep = primary ? new Color(.037f, .24f, .19f) : new Color(.043f, .141f, .251f);
            var light = primary ? new Color(.15f, .47f, .29f) : new Color(.116f, .324f, .44f);
            var metal = primary ? new Color(.87f, .60f, .23f) : new Color(.25f, .62f, .76f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float left = Mathf.Min(x, size - 1 - x) + .5f;
                float bottom = Mathf.Min(y, size - 1 - y) + .5f;
                float edge = Mathf.Min(left, bottom, (left + bottom - Corner) * .707f);
                float depth = y / (size - 1f);
                Color color = Color.Lerp(deep, light, depth);
                if (edge < 11)
                {
                    if (edge < 2) color = new Color(.016f, .049f, .082f);
                    else if (edge < 6) color = Color.Lerp(metal * .46f, metal * 1.17f, depth);
                    else if (edge < 8) color = Color.Lerp(deep, metal, .27f);
                    else color = Color.Lerp(deep, metal, depth * .51f + .11f);
                }
                color.a = Mathf.Clamp01(edge + .5f);
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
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
            button.image == null || (button.image.sprite != face && button.image.sprite != crest) ||
            Contains((RectTransform)transform, screenPoint, camera);

        private void LateUpdate() => group.alpha = button.interactable ? 1 : .94f;
    }
}
