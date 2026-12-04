using System;
using System.Collections;
using EscapeWay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal static class PortalTheme
    {
        private static readonly string[] Worlds = { "Forest", "Volcano", "Ice", "Shadow", "Neon" };
        private static readonly string[] Items = { "Shield", "Portal", "Repair", "Shock" };
        public static readonly Color Ink = new Color(.028f, .103f, .144f);
        public static readonly Color Mist = new Color(.79f, .91f, .96f);

        public static Texture2D Texture(string name) => Resources.Load<Texture2D>("PortalTheme/" + name);
        public static Texture2D World(CampaignEnvironment world) => Texture(Worlds[(int)world]);
        public static Texture2D Item(CampaignItem item) => Texture(Items[(int)item - CampaignRules.BombTypes]);

        public static RawImage Picture(Transform parent, string name, Texture texture,
            float x0 = 0, float y0 = 0, float x1 = 1, float y1 = 1, bool cover = true)
        {
            var slot = UiKit.Rect(parent, name, x0, y0, x1, y1);
            slot.gameObject.AddComponent<RectMask2D>();
            var image = UiKit.Rect(slot, "Artwork", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            SetPicture(image, texture, cover);
            return image;
        }

        public static void SetPicture(RawImage image, Texture texture, bool cover = true)
        {
            image.texture = texture;
            image.color = texture == null ? Color.clear : Color.white;
            if (texture == null) return;
            Fit(image, (float)texture.width / texture.height, cover);
        }

        public static void Fit(RawImage image, float ratio, bool cover)
        {
            var fit = image.GetComponent<AspectRatioFitter>();
            if (fit == null) fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = cover ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = ratio;
        }

        public static RawImage Background(Transform parent, string name)
        {
            var artwork = Texture(name) ?? Resources.Load<Texture2D>("ModeSelection/Courtyard");
            var art = Picture(parent, "Environment", artwork);
            art.transform.parent.SetAsFirstSibling();
            return art;
        }

        public static void Shade(Transform parent, string name, float y0, float y1, Color bottom, Color top, float x0 = 0, float x1 = 1)
        {
            var graphic = UiKit.Rect(parent, name, x0, y0, x1, y1).gameObject.AddComponent<PortalShade>();
            graphic.bottom = bottom;
            graphic.color = top;
            graphic.raycastTarget = false;
        }

        public static void Title(Transform root, string value)
        {
            var plate = UiKit.Rect(root, "TitleStone", .105f, .895f, .895f, .973f).gameObject.AddComponent<ModePlateGraphic>();
            plate.raycastTarget = false;
            plate.crest = UiKit.Gold;
            var depth = UiKit.Text(root, "TitleDepth", value, .13f, .897f, .87f, .966f, 60, new Color(.31f, .17f, .06f));
            depth.enableAutoSizing = true; depth.fontSizeMin = 29; depth.fontSizeMax = 60;
            var front = UiKit.Text(root, "Heading", value, .13f, .901f, .87f, .971f, 60, new Color(1f, .91f, .63f));
            front.enableAutoSizing = true; front.fontSizeMin = 29; front.fontSizeMax = 60;
            front.fontStyle = FontStyles.Bold;
            depth.fontStyle = FontStyles.Bold;
        }

        public static void ChangeTitle(Transform root, string value)
        {
            root.Find("Heading").GetComponent<TMP_Text>().text = value;
            var depth = root.Find("TitleDepth");
            if (depth != null) depth.GetComponent<TMP_Text>().text = value;
        }

        public static void Logo(Transform root, float x0, float y0, float x1, float y1) =>
            Picture(root, "Logo", Resources.Load<Texture2D>("ModeSelection/Logo"), x0, y0, x1, y1, false);

        public static void Entrance(RectTransform target, float pixels = 14)
        {
            if (!UnityEngine.Application.isPlaying || !target.gameObject.activeInHierarchy) return;
            var motion = target.GetComponent<PortalMotion>();
            if (motion == null) motion = target.gameObject.AddComponent<PortalMotion>();
            motion.Animate(Vector2.up * pixels, .18f);
        }

        public static void Slide(RectTransform target, int direction)
        {
            if (!target.gameObject.activeInHierarchy) return;
            var motion = target.GetComponent<PortalMotion>();
            if (motion == null) motion = target.gameObject.AddComponent<PortalMotion>();
            motion.Animate(Vector2.right * direction * Mathf.Min(170, target.rect.width * .22f), .27f);
        }

        public static RectTransform SwipeSurface(Transform parent, string name, Action<int> browse,
            float x0, float y0, float x1, float y1)
        {
            var rect = UiKit.Rect(parent, name, x0, y0, x1, y1);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            rect.gameObject.AddComponent<PortalSwipe>().browse = browse;
            return rect;
        }

        public static void Responsive(Transform parent, Action<bool> reflow)
        {
            var layout = parent.gameObject.AddComponent<PortalLayout>();
            layout.reflow = reflow;
            layout.Refresh();
        }

        public static void Place(Component element, float x0, float y0, float x1, float y1)
        {
            var rect = (RectTransform)element.transform;
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PortalShade : MaskableGraphic
    {
        public Color bottom;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            mesh.AddVert(new Vector2(r.xMin, r.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMin), bottom, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    internal sealed class PortalMotion : MonoBehaviour
    {
        private Coroutine transition;
        private RectTransform rect;
        private CanvasGroup face;
        private Vector2 rest;

        public void Animate(Vector2 offset, float duration)
        {
            if (transition != null) StopCoroutine(transition);
            else
            {
                rect = (RectTransform)transform;
                rest = rect.anchoredPosition;
                face = GetComponent<CanvasGroup>();
            }
            transition = StartCoroutine(Travel(offset, duration));
        }

        private IEnumerator Travel(Vector2 offset, float duration)
        {
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / duration);
                rect.anchoredPosition = rest + (1 - t) * offset;
                face.alpha = Mathf.Lerp(.90f, 1, t);
                yield return null;
            }
            ResetPose();
        }

        private void OnDisable()
        {
            if (transition != null) StopCoroutine(transition);
            ResetPose();
        }

        private void ResetPose()
        {
            if (rect != null) rect.anchoredPosition = rest;
            if (face != null) face.alpha = 1;
            transition = null;
        }
    }

    internal sealed class PortalSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<int> browse;
        public void OnBeginDrag(PointerEventData eventData) { }
        public void OnDrag(PointerEventData eventData) { }
        public void OnEndDrag(PointerEventData eventData)
        {
            Vector2 drag = eventData.position - eventData.pressPosition;
            if (Mathf.Abs(drag.x) > Mathf.Max(30, Screen.width * .045f) && Mathf.Abs(drag.x) > Mathf.Abs(drag.y))
                browse(drag.x < 0 ? 1 : -1);
        }
    }

    internal sealed class PortalLayout : MonoBehaviour
    {
        public Action<bool> reflow;
        private bool? wide;
        private void OnEnable() { wide = null; Refresh(); }
        private void LateUpdate() => Refresh();
        public void Refresh()
        {
            bool next = Screen.width > Screen.height * 1.16f;
            if (next == wide || reflow == null) return;
            wide = next;
            reflow(next);
        }
    }

    internal sealed class PortalCanvas : MonoBehaviour
    {
        private CanvasScaler scaler;
        private void Awake() => scaler = GetComponent<CanvasScaler>();
        private void Update()
        {
            float blend = Mathf.InverseLerp(.58f, 1.16f, (float)Screen.width / Mathf.Max(1f, Screen.height));
            scaler.matchWidthOrHeight = blend;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WorldMotes : MaskableGraphic
    {
        public int world;
        private static readonly Vector2[] Drift =
        {
            new Vector2(.08f, -.12f), new Vector2(.05f, .22f), new Vector2(.04f, -.15f),
            new Vector2(.18f, .025f), new Vector2(.27f, .09f)
        };
        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            Vector2 speed = Drift[world];
            for (int i = 0; i < 15; i++)
            {
                float t = Time.unscaledTime * (.82f + .036f * i);
                float phase = Mathf.Repeat(i * .317f + t * speed.x, 1);
                float free = Mathf.Repeat(i * .697f + t * speed.y, 1);
                var p = new Vector2(r.xMin + r.width * phase, r.yMin + r.height * free);
                float size = 2.6f + (i % 5) * 1.8f;
                float softness = world == 3 ? 5 : 1;
                var tint = color;
                tint.a *= (world == 3 ? .20f : .52f) * Mathf.Sin(Mathf.PI * phase) * Mathf.Sin(Mathf.PI * free);
                int first = mesh.currentVertCount;
                mesh.AddVert(p + new Vector2(-size * softness, 0), tint, Vector2.zero);
                mesh.AddVert(p + new Vector2(0, size), tint, Vector2.zero);
                mesh.AddVert(p + new Vector2(size * softness, world == 4 ? size : 0), tint, Vector2.zero);
                mesh.AddVert(p + new Vector2(0, -size), tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
