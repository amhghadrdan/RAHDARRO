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
            text.color = color ?? Color.white; text.raycastTarget = false; text.textWrappingMode = TMPro.TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis; text.margin = new Vector4(8, 0, 8, 0);
            if (text is RTLTextMeshPro right) { right.Farsi = true; right.PreserveNumbers = true; }
            text.text = value; return text;
        }
        public static Button ButtonAt(Transform parent, string name, string label, float x0, float y0, float x1, float y1, bool primary = false, float size = 32)
        {
            var image = PanelAt(parent, name, x0, y0, x1, y1, primary ? Gold : Panel);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.82f, 1, 1); colors.pressedColor = new Color(.52f, .75f, .8f);
            colors.disabledColor = Color.white; button.colors = colors;
            if(Catalog.buttonSprite!=null)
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
            t.fontSizeMin=Mathf.Max(18,size-12);
            t.fontSizeMax=size;
            image.gameObject.AddComponent<ButtonVisualState>();
            if (UnityEngine.Application.isPlaying) Select(button, false, primary);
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
            button.image.color = selected ? new Color(.52f, 1f, 1f) :
                primary ? new Color(1f, .90f, .54f) : new Color(.73f, .86f, 1f);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = selected ? Cyan : primary ? Gold : Color.white;
        }

        public static void Square(Transform control)
        {
            var rect = (RectTransform)control;
            var slot = Rect(rect.parent, control.name + "Slot", rect.anchorMin.x, rect.anchorMin.y, rect.anchorMax.x, rect.anchorMax.y);
            slot.SetSiblingIndex(rect.GetSiblingIndex());
            rect.SetParent(slot, false);
            var fit = control.GetComponent<AspectRatioFitter>() ?? control.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }

        public static RectTransform ScreenPanel(Transform parent, string name, string title, string subtitle = "")
        {
            var root = PanelAt(parent, name, 0, 0, 1, 1, Navy, false).rectTransform;
            root.GetComponent<Image>().sprite = null;
            Text(root, "Heading", title, .055f, .90f, .945f, .975f, 59, Gold);
            if (!string.IsNullOrEmpty(subtitle)) Text(root, "Subtitle", subtitle, .06f, .842f, .94f, .895f, 29, Muted);
            var rule = PanelAt(root, "HeaderRule", .34f, .831f, .66f, .834f, Cyan, false);
            rule.raycastTarget = false;
            return root;
        }

        public static RawImage ArtCrop(Transform parent, string name, Sprite art, Rect region, float x0, float y0, float x1, float y1)
        {
            var image = Rect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            if (art == null) { image.color = Color.clear; return image; }
            image.texture = art.texture;
            var r = art.textureRect;
            image.uvRect = new Rect((r.x + region.x * r.width) / art.texture.width,
                (r.y + region.y * r.height) / art.texture.height,
                region.width * r.width / art.texture.width, region.height * r.height / art.texture.height);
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
            var safe = Rect(canvas.transform, "SafeArea", 0, 0, 1, 1); safe.gameObject.AddComponent<SafeAreaFitter>();
            Rect(canvas.transform, "Stars", 0, 0, 1, 1).gameObject.AddComponent<StarGraphic>().raycastTarget = false;
            safe.SetAsLastSibling(); return safe;
        }
        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
        public static GameObject Modal(Transform parent, string title, string description, string accept, System.Action action, string cancel = "بازگشت", System.Action onCancel = null)
        {
            var overlay = PanelAt(parent, "ModalOverlay", 0, 0, 1, 1, new Color(0, .015f, .04f, .92f), false).gameObject;
            var box = PanelAt(overlay.transform, "Dialog", .07f, .29f, .93f, .75f, Panel);
            Text(box.transform, "Title", title, .05f, .76f, .95f, .94f, 48, Gold);
            Text(box.transform, "Description", description, .06f, .28f, .94f, .74f, 31);
            var a = ButtonAt(box.transform, "Accept", accept, .08f, .055f, .49f, .22f, true, 30);
            var c = ButtonAt(box.transform, "Cancel", cancel, .53f, .055f, .92f, .22f, false, 30);
            a.onClick.AddListener(() => { Object.Destroy(overlay); action?.Invoke(); });
            c.onClick.AddListener(() => { Object.Destroy(overlay); onCancel?.Invoke(); });
            return overlay;
        }
        public static GameObject Notice(Transform parent, string title, string description, string action, System.Action closed)
        {
            var overlay = PanelAt(parent, "Notice", 0, 0, 1, 1, new Color(0, .015f, .04f, .94f), false).gameObject;
            var box = PanelAt(overlay.transform, "Dialog", .05f, .24f, .95f, .79f, Panel);
            Text(box.transform, "Title", title, .06f, .79f, .94f, .94f, 43, Gold);
            var detail = Text(box.transform, "Description", description, .075f, .25f, .925f, .77f, 31);
            detail.enableAutoSizing = true; detail.fontSizeMin = 23; detail.fontSizeMax = 31;
            ButtonAt(box.transform, "Close", action, .15f, .075f, .85f, .20f, true, 28).onClick.AddListener(() =>
            {
                Object.Destroy(overlay);
                closed?.Invoke();
            });
            return overlay;
        }
        public static Camera BackgroundCamera()
        {
            var camera = new GameObject("BackgroundCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Navy; camera.cullingMask = 0; camera.depth = -10; return camera;
        }
    }
}
