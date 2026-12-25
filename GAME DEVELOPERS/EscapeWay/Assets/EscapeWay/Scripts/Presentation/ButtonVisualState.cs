using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public sealed class ButtonVisualState : MonoBehaviour, ICanvasRaycastFilter
    {
        internal enum Role { Secondary, Primary, Compact, Danger, Selected, Locked, White }

        private const int Size = 112;
        private const int Border = 31;
        private static readonly Sprite[] Faces = new Sprite[7];
        private Button button;
        private Role role;
        private bool selected;

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (button != null) return;
            button = GetComponent<Button>();
            var image = button.image;
            if (image == null || image.sprite == null) return;
            if (TryRole(image.sprite, out var initial)) role = initial;
            else if (image.sprite.texture.isReadable) image.alphaHitTestMinimumThreshold = .15f;
        }

        public static void SetFace(Image image, bool primary = false) =>
            ApplyFace(image, primary ? Role.Primary : Role.Secondary);

        internal void SetRole(Role value)
        {
            EnsureInitialized();
            if (role == value) return;
            role = value;
            RefreshFace();
        }

        internal void SetSelected(bool value)
        {
            if (selected == value) return;
            selected = value;
            RefreshFace();
        }

        private void LateUpdate() => RefreshFace();

        private void RefreshFace()
        {
            EnsureInitialized();
            var image = button.image;
            if (image == null || !TryRole(image.sprite, out var current)) return;
            var next = !button.interactable ? Role.Locked : selected ? Role.Selected : role;
            if (current != next) ApplyFace(image, next);
        }

        private static bool TryRole(Sprite sprite, out Role role)
        {
            int index = sprite != null ? System.Array.IndexOf(Faces, sprite) : -1;
            role = (Role)index;
            return index >= 0;
        }

        private static void ApplyFace(Image image, Role style)
        {
            int index = (int)style;
            if (Faces[index] == null) Faces[index] = CreateFace(style);
            image.sprite = Faces[index];
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
        }

        private static float Chamfer(Role style) => style switch
        {
            Role.Primary => 22, Role.Compact => 16, Role.Danger => 20, _ => 18
        };

        private static float BodyDistance(float x, float y, Role style)
        {
            float side = Mathf.Min(x, Size - x) - 2;
            float top = Size - y - 2;
            float bottom = y - 8;
            return Mathf.Min(Mathf.Min(side, Mathf.Min(top, bottom)),
                Mathf.Min(side + top - Chamfer(style), side + bottom - Chamfer(style) * .71f) * .707f);
        }

        private static Sprite CreateFace(Role style)
        {
            var (baseColor, lit, alloy) = style switch
            {
                Role.White => (new Color(.82f,.90f,.96f), Color.white, new Color(.98f,.80f,.48f)),
                Role.Primary => (new Color(.022f,.21f,.134f), new Color(.20f,.52f,.265f), new Color(.98f,.69f,.31f)),
                Role.Compact => (new Color(.028f,.105f,.165f), new Color(.14f,.28f,.36f), new Color(.59f,.69f,.56f)),
                Role.Danger => (new Color(.20f,.077f,.065f), new Color(.40f,.185f,.13f), new Color(.86f,.55f,.34f)),
                Role.Selected => (new Color(.034f,.19f,.186f), new Color(.11f,.43f,.40f), new Color(.98f,.80f,.37f)),
                Role.Locked => (new Color(.076f,.098f,.12f), new Color(.20f,.236f,.25f), new Color(.38f,.43f,.43f)),
                _ => (new Color(.023f,.109f,.178f), new Color(.13f,.30f,.39f), new Color(.46f,.68f,.71f))
            };
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                { name = style + " bevel", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float edge = BodyDistance(x + .5f, y + .5f, style);
                float shadow = BodyDistance(x + .5f, y + 5.5f, style);
                if (edge < -.5f)
                {
                    pixels[y * Size + x] = new Color(.009f, .022f, .027f, Mathf.SmoothStep(0, .74f, (shadow + 1) * .4f));
                    continue;
                }

                float height = (y + .5f) / Size;
                float bevel = Mathf.SmoothStep(.49f, 1.14f, height);
                Color fill = Color.Lerp(baseColor, lit, height * height);
                Color outer = new Color(.023f, .056f, .060f);
                Color rail = alloy * bevel;
                Color recess = Color.Lerp(baseColor * .61f, alloy, .14f);
                Color inner = Color.Lerp(baseColor, alloy, height * .42f + .18f);
                Color result = edge < 2 ? outer : edge < 5 ? rail : edge < 8 ? recess : edge < 10 ? inner : fill;
                if (edge is >= 4 and < 11 && Mathf.Min(x, Size - x) < 16 && height > .28f && height < .72f)
                    result = Color.Lerp(result, alloy, style == Role.Primary || style == Role.Selected ? .62f : .26f);
                result.a = Mathf.Clamp01(edge + .64f);
                pixels[y * Size + x] = result;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * Border);
        }

        internal static bool Contains(RectTransform transform, Vector2 screenPoint, Camera camera)
        {
            var image = transform.GetComponent<Image>();
            bool themed = TryRole(image != null ? image.sprite : null, out var style);
            return Contains(transform, screenPoint, camera, image, themed ? style : Role.Secondary);
        }

        private static bool Contains(RectTransform transform, Vector2 screenPoint, Camera camera, Image image, Role style)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(transform, screenPoint, camera, out var point)) return false;
            var rect = image != null ? image.GetPixelAdjustedRect() : transform.rect;
            if (!rect.Contains(point) || rect.width <= 0 || rect.height <= 0) return false;
            float pixelsPerUnit = image != null ? image.pixelsPerUnit * image.pixelsPerUnitMultiplier : 1;
            float x = ToSpriteSpace(point.x - rect.xMin, rect.width, pixelsPerUnit);
            float y = ToSpriteSpace(point.y - rect.yMin, rect.height, pixelsPerUnit);
            return BodyDistance(x, y, style) >= 0;
        }

        private static float ToSpriteSpace(float position, float length, float pixelsPerUnit)
        {
            float edge = Mathf.Min(Border / pixelsPerUnit, length * .5f);
            if (position <= edge) return position / edge * Border;
            if (position >= length - edge) return Size - (length - position) / edge * Border;
            return Mathf.Lerp(Border, Size - Border, (position - edge) / (length - 2 * edge));
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera) =>
            button.image == null || !TryRole(button.image.sprite, out var style) ||
            Contains((RectTransform)transform, screenPoint, camera, button.image, style);
    }

    internal sealed class FacetedToggle : Toggle, ICanvasRaycastFilter
    {
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera) =>
            ButtonVisualState.Contains((RectTransform)transform, screenPoint, camera);
    }
}
