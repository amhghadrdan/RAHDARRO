using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal static class ReferencePicture
    {
        public static RectTransform Create(Transform parent, string name, Sprite sprite)
        {
            var backdrop = UiKit.Rect(parent, name, 0, 0, 1, 1);
            backdrop.gameObject.AddComponent<Image>().color = Color.black;
            var frame = UiKit.Rect(backdrop, "Picture", 0, 0, 1, 1);
            var image = frame.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            Show(image, sprite);
            return frame;
        }

        public static void Show(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            var fitter = image.GetComponent<AspectRatioFitter>() ?? image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        // All rectangles are relative to the supplied picture, measured from its top left.
        public static void Place(RectTransform element, Rect bounds)
        {
            element.anchorMin = new Vector2(bounds.xMin, 1 - bounds.yMax);
            element.anchorMax = new Vector2(bounds.xMax, 1 - bounds.yMin);
            element.offsetMin = element.offsetMax = Vector2.zero;
        }

        public static Button Hit(Transform frame, string name, Rect bounds, UnityEngine.Events.UnityAction click)
        {
            var rect = UiKit.Rect(frame, name, 0, 0, 1, 1);
            Place(rect, bounds);
            var target = rect.gameObject.AddComponent<Image>();
            target.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(click);
            return button;
        }

        public static RawImage Patch(Transform parent, string name, Sprite source, Rect sample, Rect bounds)
        {
            var rect = UiKit.Rect(parent, name, 0, 0, 1, 1);
            Place(rect, bounds);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            Read(image, source, sample);
            return image;
        }

        public static void Read(RawImage image, Sprite source, Rect sample)
        {
            var area = source.rect;
            image.texture = source.texture;
            image.uvRect = new Rect(
                (area.x + sample.x * area.width) / source.texture.width,
                (area.y + (1 - sample.yMax) * area.height) / source.texture.height,
                sample.width * area.width / source.texture.width,
                sample.height * area.height / source.texture.height);
        }

        public static TMP_Text Value(Transform frame, string name, Sprite source, Rect bounds, Rect background,
            string initial, float scale = .8f, bool persian = false, Color? color = null)
        {
            var patch = Patch(frame, name + "Background", source, background, bounds);
            var text = UiKit.Text(patch.transform, name, initial, 0, 0, 1, 1, 20, color, persian);
            text.margin = Vector4.zero;
            text.fontStyle = FontStyles.Bold;
#if UNITY_6000_0_OR_NEWER
            text.textWrappingMode = TextWrappingModes.NoWrap;
#else
            text.enableWordWrapping = false;
#endif
            text.overflowMode = TextOverflowModes.Truncate;
            float textHeight = scale * 1.3f;
            Place(text.rectTransform, new Rect(0, (1 - textHeight) * .5f, 1, textHeight));
            text.enableAutoSizing = true;
            text.fontSizeMin = 1;
            text.fontSizeMax = 180;
            return text;
        }

        public static TMP_Text Wallet(Transform frame, Sprite artwork, Rect bounds)
        {
            var blank = new Rect(bounds.xMax, bounds.y, .014f, bounds.height);
            return Value(frame, "CoinValue", artwork, bounds, blank, "", .90f);
        }

        public static void UpdateValue(TMP_Text label, string value, string printed)
        {
            label.text = value;
            label.transform.parent.gameObject.SetActive(value != printed);
        }
    }

    internal sealed class ReferenceCharacterSelection
    {
        private static readonly Rect Marker = new Rect(.157f, .222f, .077f, .096f);
        private static readonly Vector2[] ArrowOutline =
        {
            new Vector2(.175f, .225f), new Vector2(.213f, .225f),
            new Vector2(.218f, .234f), new Vector2(.218f, .258f),
            new Vector2(.224f, .258f), new Vector2(.231f, .266f),
            new Vector2(.232f, .277f), new Vector2(.195f, .317f),
            new Vector2(.159f, .278f), new Vector2(.159f, .267f),
            new Vector2(.165f, .258f), new Vector2(.171f, .258f),
            new Vector2(.172f, .234f)
        };
        private static Sprite arrow, cleanSky;
        private readonly Image background, marker;

        public ReferenceCharacterSelection(Transform frame, Sprite art)
        {
            if (arrow == null || arrow.texture != art.texture)
            {
                arrow = SliceArrow(art, Marker);
                cleanSky = SliceArrow(art, new Rect(.237f, Marker.y, .008f, Marker.height));
            }
            background = AddSlice(frame, "ArrowBackground", cleanSky);
            marker = AddSlice(frame, "SelectionArrow", arrow);
            Select(0);
        }

        public void Select(int selected)
        {
            background.gameObject.SetActive(selected != 0);
            marker.gameObject.SetActive(selected != 0);
            var position = Marker;
            position.x += selected * .202f;
            ReferencePicture.Place(marker.rectTransform, position);
        }

        private static Image AddSlice(Transform parent, string name, Sprite art)
        {
            var rect = UiKit.Rect(parent, name, 0, 0, 1, 1);
            ReferencePicture.Place(rect, Marker);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = art;
            image.useSpriteMesh = true;
            image.raycastTarget = false;
            return image;
        }

        private static Sprite SliceArrow(Sprite art, Rect sample)
        {
            var original = art.rect;
            var pixels = new Rect(original.x + sample.x * original.width,
                original.y + (1 - sample.yMax) * original.height,
                sample.width * original.width, sample.height * original.height);
            var sprite = Sprite.Create(art.texture, pixels, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            var vertices = new Vector2[ArrowOutline.Length + 1];
            var indices = new ushort[ArrowOutline.Length * 3];
            vertices[0] = ScalePoint(new Vector2(.195f, .271f), pixels.size);
            for (int i = 0; i < ArrowOutline.Length; i++)
            {
                vertices[i + 1] = ScalePoint(ArrowOutline[i], pixels.size);
                indices[i * 3 + 1] = (ushort)(i + 1);
                indices[i * 3 + 2] = (ushort)((i + 1) % ArrowOutline.Length + 1);
            }
            sprite.OverrideGeometry(vertices, indices);
            return sprite;
        }

        private static Vector2 ScalePoint(Vector2 point, Vector2 size)
        {
            float x = Mathf.InverseLerp(Marker.xMin, Marker.xMax, point.x);
            float y = Mathf.InverseLerp(Marker.yMin, Marker.yMax, point.y);
            return Vector2.Scale(new Vector2(x, 1 - y), size);
        }
    }
}
