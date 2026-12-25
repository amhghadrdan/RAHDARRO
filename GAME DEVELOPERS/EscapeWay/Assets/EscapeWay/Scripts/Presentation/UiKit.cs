using EscapeWay.Infrastructure;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace EscapeWay.Presentation
{
    public static class UiKit
    {
        public static readonly Color Navy = new Color(.025f, .065f, .115f);
        public static readonly Color Panel = new Color(.055f, .14f, .22f, .97f);
        public static readonly Color Cyan = new Color(.18f, .84f, 1);
        public static readonly Color Gold = new Color(1, .72f, .30f);
        public static readonly Color Muted = new Color(.55f, .72f, .8f);
        public static GameCatalog Catalog;

        public static RectTransform Rect(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false); t.anchorMin = new Vector2(x0, y0); t.anchorMax = new Vector2(x1, y1);
            t.offsetMin = t.offsetMax = Vector2.zero; return t;
        }
        public static Image PanelAt(Transform parent, string name, float x0, float y0, float x1, float y1, Color color, bool outline = true)
        {
            var r = Rect(parent, name, x0, y0, x1, y1); var image = r.gameObject.AddComponent<Image>();
            image.sprite = Catalog.panelSprite; image.type = Image.Type.Sliced; image.color = color;
            if(outline)
            {
                var frame=Rect(r,"MetalBezel",0,0,1,1).gameObject.AddComponent<MetalFrameGraphic>(); frame.raycastTarget=false;
                frame.accent=color.r>color.b?Gold:Cyan;
            }
            return image;
        }
        public static TMP_Text Text(Transform parent, string name, string value, float x0, float y0, float x1, float y1, float size = 34, Color? color = null, bool rtl = true)
        {
            var r = Rect(parent, name, x0, y0, x1, y1);
            TMP_Text text = rtl ? (TMP_Text)r.gameObject.AddComponent<RTLTextMeshPro>() : r.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Catalog.font; text.fontSize = size; text.alignment = TextAlignmentOptions.Center;
            text.color = color ?? Color.white; text.raycastTarget = false;
#if UNITY_6000_0_OR_NEWER
            text.textWrappingMode = TMPro.TextWrappingModes.Normal;
#else
            text.enableWordWrapping = true;
#endif
            text.overflowMode = TextOverflowModes.Truncate;
            text.margin = new Vector4(6, 0, 6, 0);
            if (rtl && UnityEngine.Application.isPlaying)
            {
                text.enableAutoSizing = true;
                text.fontSizeMin = Mathf.Min(size, Mathf.Max(14, size * .58f));
                text.fontSizeMax = size;
            }
            if (text is RTLTextMeshPro right) { right.Farsi = true; right.PreserveNumbers = true; }
            text.text = value; return text;
        }
        public static Button ButtonAt(Transform parent, string name, string label, float x0, float y0, float x1, float y1, bool primary = false, float size = 32)
        {
            bool runtime = UnityEngine.Application.isPlaying;
            var image = PanelAt(parent, name, x0, y0, x1, y1, Color.white, !runtime);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.84f, 1, .95f); colors.pressedColor = new Color(.58f, .76f, .73f);
            colors.selectedColor = new Color(.78f, 1, .90f); colors.fadeDuration = .06f;
            colors.disabledColor = new Color(.75f, .79f, .80f); button.colors = colors;
            if (runtime) ButtonVisualState.SetFace(image, primary);
            else if(Catalog.buttonSprite!=null)
            {
                image.sprite=Catalog.buttonSprite;
                image.color=primary?new Color(.8f,1,.72f):Color.white;
                image.transform.Find("MetalBezel").gameObject.SetActive(false);
            }
            else
            {
                image.color=primary?new Color(.11f,.19f,.25f):Panel;
                if(primary)image.GetComponentInChildren<MetalFrameGraphic>().SetAccent(Gold);
            }
            var t=Text(image.transform, "Label", label, .06f, .06f, .94f, .94f, size, Color.white);
            t.enableAutoSizing=true;
            t.fontSizeMin=Mathf.Max(14, size * .56f);
            t.fontSizeMax=size;
            image.gameObject.AddComponent<ButtonVisualState>();
            if (runtime) Select(button, false, primary);
            return button;
        }
        public static Button ActionButton(Transform parent,string name,string label,Sprite icon,float x0,float y0,float x1,float y1)
        {
            var button=ButtonAt(parent,name,label,x0,y0,x1,y1,false,31);
            var text=button.GetComponentInChildren<TMP_Text>().rectTransform; text.anchorMin=new Vector2(.05f,.05f); text.anchorMax=new Vector2(.95f,.34f);
            Portrait(button.transform,"ActionIcon",icon,.20f,.32f,.80f,.93f); return button;
        }
        public static void Accent(Image image,Color value)
        { var frame=image.GetComponentInChildren<MetalFrameGraphic>(); if(frame!=null) frame.SetAccent(value); }
        public static void Label(Button button, string text) { button.GetComponentInChildren<TMP_Text>(true).text = text; }
        public static void Select(Button button, bool selected, bool primary = false)
        {
            button.image.color = selected ? new Color(.66f, 1f, .84f) :
                primary ? new Color(1f, .96f, .77f) : new Color(.91f, .97f, 1f);
            if (UnityEngine.Application.isPlaying && button.TryGetComponent<ButtonVisualState>(out var state))
                state.SetSelected(selected);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = selected ? Cyan : primary ? Gold : Color.white;
        }

        public static void Square(Transform control)
        {
            var rect = (RectTransform)control;
            var slot = Rect(rect.parent, control.name + "Slot", rect.anchorMin.x, rect.anchorMin.y, rect.anchorMax.x, rect.anchorMax.y);
            slot.SetSiblingIndex(rect.GetSiblingIndex());
            rect.SetParent(slot, false);
            var fit = control.GetComponent<AspectRatioFitter>();
            if (fit == null) fit = control.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1;
        }

        public static RectTransform ScreenPanel(Transform parent, string name, string title, string subtitle = "", string background = "Home")
        {
            var root = PanelAt(parent, name, 0, 0, 1, 1, PortalTheme.Ink, false).rectTransform;
            root.GetComponent<Image>().sprite = null;
            PortalTheme.Background(root, background);
            PortalTheme.Shade(root, "TopVignette", .66f, 1, Color.clear, new Color(.02f, .105f, .18f, .87f));
            PortalTheme.Shade(root, "FootVignette", 0, .38f, new Color(.014f, .055f, .10f, .93f), Color.clear);
            PortalTheme.Title(root, title);
            if (!string.IsNullOrEmpty(subtitle))
            {
                var pill = PanelAt(root, "SubtitlePlate", .165f, .844f, .835f, .89f, PortalTheme.Ink, false);
                pill.raycastTarget = false;
                var text = Text(root, "Subtitle", subtitle, .17f, .844f, .83f, .89f, 30, PortalTheme.Mist);
                text.enableAutoSizing = true; text.fontSizeMin = 22; text.fontSizeMax = 30;
            }
            PortalTheme.Entrance(root, 0);
            return root;
        }

        public static RawImage ArtCrop(Transform parent, string name, Sprite art, Rect region, float x0, float y0, float x1, float y1)
        {
            var image = PortalTheme.Picture(parent, name, art == null ? null : art.texture, x0, y0, x1, y1, false);
            if (art == null) return image;
            var r = art.textureRect;
            image.uvRect = new Rect((r.x + region.x * r.width) / art.texture.width,
                (r.y + region.y * r.height) / art.texture.height,
                region.width * r.width / art.texture.width, region.height * r.height / art.texture.height);
            PortalTheme.Fit(image, (r.width * region.width) / (r.height * region.height), false);
            return image;
        }
        public static Image Portrait(Transform parent, string name, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            var image = Rect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<Image>(); image.sprite = sprite;
            image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        public static RectTransform CreateCanvas(string name)
        {
            var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = 0;
            canvas.gameObject.AddComponent<PortalCanvas>();
            var safe = Rect(canvas.transform, "SafeArea", 0, 0, 1, 1); safe.gameObject.AddComponent<SafeAreaFitter>();
            Rect(canvas.transform, "Stars", 0, 0, 1, 1).gameObject.AddComponent<StarGraphic>().raycastTarget = false;
            safe.SetAsLastSibling(); return safe;
        }
        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
        public static GameObject Modal(Transform parent, string title, string description, string accept, System.Action action, string cancel = "بازگشت", System.Action onCancel = null)
            => PortalDialog.Confirm(parent, title, description, accept, action, cancel, onCancel);
        public static GameObject Notice(Transform parent, string title, string description, string action, System.Action closed)
        {
            var dialog = new PortalDialog(parent, "Notice", title, ReferenceIconGraphic.Kind.Diamond, Gold, true);
            dialog.Description(description);
            return dialog.CloseAction(action, closed);
        }
        public static Camera BackgroundCamera()
        {
            var camera = new GameObject("BackgroundCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Navy; camera.cullingMask = 0; camera.depth = -10; return camera;
        }
    }
}
