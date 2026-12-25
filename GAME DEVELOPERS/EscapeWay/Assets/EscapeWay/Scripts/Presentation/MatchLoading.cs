using System;
using System.Collections;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class MatchLoading : MonoBehaviour
    {
        private const string MatchScene = "Match";
        private const string MenuScene = "MainMenu";
        private const float PreloadReady = .9f;
        private const float CrossingDuration = .27f;
        private static readonly Color Night = new Color(.018f, .039f, .063f);
        private static readonly Color[] WorldLight =
        {
            new Color(.56f, 1, .60f), new Color(1, .55f, .35f), new Color(.54f, .88f, 1),
            new Color(.86f, .61f, 1), new Color(.40f, 1, .93f)
        };

        private RectTransform fill;
        private TMP_Text progressValue;
        private TMP_Text status;
        private RawImage artwork;
        private Image glass, curtain;
        private GameObject errorDialog;
        private AsyncOperation operation;
        private Color accent;

        public static void Open(Transform parent, GameCatalog catalog)
        {
            if (parent.GetComponentInChildren<MatchLoading>() != null) return;
            UiKit.Catalog = catalog;
            var page = UiKit.PanelAt(parent, "MatchLoading", 0, 0, 1, 1, Night, false);
            page.sprite = null;
            var loading = page.gameObject.AddComponent<MatchLoading>();
            var session = GameSession.Instance;
            loading.Build(session?.Engine?.State.config, session?.RestoredSession == true);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void Build(MatchConfig config, bool restored)
        {
            var stage = config?.IsCampaign == true ? config.campaign : null;
            bool arcade = config?.mode == MatchMode.Arcade;
            var world = stage?.environment;
            if (world == null && config != null && config.arenaId > 0) world = (CampaignEnvironment)(config.arenaId - 1);
            var texture = world.HasValue ? PortalTheme.World(world.Value) : PortalTheme.Texture("Loading");
            texture = texture != null ? texture : PortalTheme.Texture("Home");
            accent = stage != null ? WorldLight[(int)stage.environment] : arcade ? UiKit.Gold : UiKit.Cyan;

            var background = PortalTheme.Picture(transform, "Environment", texture);
            background.color = new Color(.24f, .29f, .34f);
            PortalTheme.Shade(transform, "SkyShade", .59f, 1, Color.clear, Night);
            PortalTheme.Shade(transform, "GroundShade", 0, .54f, Night, Color.clear);

            var gate = UiKit.Rect(transform, "LoadingFrame", .055f, .304f, .945f, .836f);
            var frame = gate.gameObject.AddComponent<LoadingGateGraphic>();
            frame.color = accent;
            frame.raycastTarget = false;
            var aperture = UiKit.Rect(gate, "Aperture", .066f, .084f, .934f, .916f);
            var silhouette = aperture.gameObject.AddComponent<LoadingGateGraphic>();
            silhouette.aperture = true;
            silhouette.raycastTarget = false;
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var destinationArt = stage == null ? texture : CampaignArtwork.Stage(stage) ?? texture;
            artwork = PortalTheme.Picture(aperture, "ArenaArtwork", destinationArt);
            PortalTheme.Shade(aperture, "Reflection", 0, .35f, new Color(.026f, .081f, .12f, .62f), Color.clear);
            var motes = UiKit.Rect(aperture, "PortalMotes", 0, 0, 1, 1).gameObject.AddComponent<WorldMotes>();
            motes.color = accent;
            motes.world = (int)world.GetValueOrDefault();
            motes.raycastTarget = false;
            glass = Flat(aperture, "PortalGlass", accent, .075f);

            PortalTheme.Title(transform, "گذر به میدان");
            var context = UiKit.Rect(transform, "Destination", .08f, .173f, .92f, .300f);
            string destination = stage != null
                ? $"مرحلهٔ {stage.number} • {CampaignText.Environment(stage)}"
                : arcade ? "دوئل آرکید" : "دوئل رقابتی";
            if (stage == null && config?.solo == false) destination = arcade ? "آرکید دونفره" : "رقابتی دونفره";
            if (config == null) destination = "";
            var title = FitText(context, "DestinationTitle", destination, .01f, .50f, .99f, .99f, 59, accent);
            title.fontStyle = FontStyles.Bold;
            string duration = config == null ? "" : stage != null
                ? $"زمان کل مرحله {FormatDuration(config.totalSeconds)}"
                : $"زمان هر نفر {FormatDuration(config.totalSeconds / 2)}";
            if (restored) duration = "ادامهٔ ذخیره • " + duration;
            FitText(context, "DestinationDetail", duration, .025f, .07f, .975f, .47f, 32, PortalTheme.Mist);

            var progress = UiKit.Rect(transform, "TravelProgress", .09f, .065f, .91f, .158f);
            status = FitText(progress, "LoadingStatus", "در حال آماده‌سازی میدان", .19f, .52f, 1, .98f, 29, PortalTheme.Mist);
            status.alignment = GameLanguage.ReadingMidline;
            progressValue = FitText(progress, "LoadingValue", "", 0, .52f, .21f, .98f, 32, accent, false);
            progressValue.alignment = TextAlignmentOptions.MidlineLeft;
            var track = UiKit.PanelAt(progress, "EmptyTrack", 0, .13f, 1, .42f, Night);
            track.raycastTarget = false;
            UiKit.Accent(track, accent);
            var well = UiKit.Rect(track.transform, "Well", .023f, .22f, .977f, .78f);
            fill = UiKit.Rect(well, "Fill", 0, 0, 0, 1);
            PortalTheme.Shade(fill, "GoldEnergy", 0, 1, Color.Lerp(accent, Night, .39f), Color.Lerp(accent, Color.white, .34f));
            curtain = Flat(transform, "TransitionCurtain", Night, 0);

            PortalTheme.Responsive(transform, wide =>
            {
                PortalTheme.Place(gate, wide ? .065f : .055f, wide ? .144f : .304f, wide ? .565f : .945f, .836f);
                PortalTheme.Place(context, wide ? .60f : .08f, wide ? .432f : .173f, .92f, wide ? .692f : .300f);
                PortalTheme.Place(progress, wide ? .60f : .09f, wide ? .25f : .065f, .91f, wide ? .36f : .158f);
            });
            SetProgress(0);
        }

        private IEnumerator Start()
        {
            yield return null;
            yield return Load();
        }

        private IEnumerator Load()
        {
            SetProgress(0);
            status.text = "در حال آماده‌سازی میدان";
            operation = BeginPreload();
            if (operation == null)
            {
                ShowError();
                yield break;
            }

            operation.allowSceneActivation = false;
            while (!operation.isDone && operation.progress < PreloadReady)
            {
                SetProgress(operation.progress / PreloadReady);
                yield return null;
            }
            if (operation.isDone && operation.progress < PreloadReady)
            {
                ShowError();
                yield break;
            }
            SetProgress(1);
            status.text = "ورود به میدان";

            float began = Time.unscaledTime;
            for (float elapsed = 0; elapsed < CrossingDuration; elapsed = Time.unscaledTime - began)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / CrossingDuration);
                artwork.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 1.27f, t);
                SetAlpha(glass, Mathf.Lerp(.075f, .56f, t));
                SetAlpha(curtain, Mathf.InverseLerp(.30f, .96f, t));
                yield return null;
            }
            SetAlpha(curtain, 1);
            LoadingSceneReveal.Activate(operation, Night);
        }

        private static AsyncOperation BeginPreload()
        {
            if (GameSession.Instance?.Engine?.State.config == null ||
                !UnityEngine.Application.CanStreamedLevelBeLoaded(MatchScene)) return null;
            try
            {
                return SceneManager.LoadSceneAsync(MatchScene, LoadSceneMode.Single);
            }
            catch (Exception exception) when (exception is UnityException || exception is ArgumentException || exception is InvalidOperationException)
            {
                Debug.LogWarning(exception.Message);
                return null;
            }
        }

        private void ShowError()
        {
            status.text = "آماده‌سازی انجام نشد";
            GameAudio.Instance?.Play("error");
            errorDialog = PortalDialog.Confirm(transform, "ورود به میدان ممکن نشد",
                "می‌توانید دوباره تلاش کنید یا به منوی اصلی برگردید.", "تلاش دوباره", Retry, "بازگشت", ReturnToMenu,
                ReferenceIconGraphic.Kind.Home, accent);
        }

        private void Retry()
        {
            errorDialog = null;
            EventSystem.current?.SetSelectedGameObject(null);
            StartCoroutine(Load());
        }

        private void ReturnToMenu()
        {
            if (errorDialog != null && errorDialog.activeSelf)
            {
                errorDialog.SetActive(false);
                Destroy(errorDialog);
            }
            errorDialog = null;
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(MenuScene))
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            var session = GameSession.Instance;
            var config = session?.Engine?.State.config;
            var stage = config?.IsCampaign == true ? config.campaign : null;
            if (stage != null)
            {
                session.ShowCampaignOnMenu = true;
                session.CampaignStageToSelect = stage.number;
            }
            SceneManager.LoadScene(MenuScene);
        }

        private void Update()
        {
            if (errorDialog != null && Input.GetKeyDown(KeyCode.Escape)) ReturnToMenu();
        }

        private void OnDestroy()
        {
            // Release Unity's async queue if the loading page disappears before the handoff.
            if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
        }

        private void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            fill.gameObject.SetActive(value > 0);
            fill.anchorMax = new Vector2(value, 1);
            int percent = value >= 1 ? 100 : Mathf.FloorToInt(value * 100);
            progressValue.text = $"{percent}%";
        }

        private static string FormatDuration(int seconds)
        {
            if (seconds % 60 == 0) return $"{seconds / 60} دقیقه";
            if (seconds < 60) return $"{seconds} ثانیه";
            return $"{seconds / 60} دقیقه و {seconds % 60} ثانیه";
        }

        private static TMP_Text FitText(Transform parent, string name, string value,
            float x0, float y0, float x1, float y1, float size, Color tint, bool rtl = true)
        {
            var text = UiKit.Text(parent, name, value, x0, y0, x1, y1, size, tint, rtl);
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Min(23, size);
            text.fontSizeMax = size;
            return text;
        }

        private static Image Flat(Transform parent, string name, Color tint, float alpha)
        {
            var image = UiKit.Rect(parent, name, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = tint;
            SetAlpha(image, alpha);
            return image;
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            var tint = graphic.color;
            tint.a = alpha;
            graphic.color = tint;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class LoadingGateGraphic : MaskableGraphic
    {
        private const int CrownSegments = 24;
        private const int EdgeCount = CrownSegments + 3;
        public bool aperture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (aperture)
            {
                Fill(mesh, rect, Color.white);
                return;
            }

            var shadow = rect;
            shadow.y -= rect.height * .027f;
            Fill(mesh, shadow, new Color(.008f, .018f, .027f, .94f));
            Fill(mesh, rect, new Color(.050f, .084f, .116f));
            Rim(mesh, rect, Inset(rect, .014f, .018f), Color.Lerp(color, new Color(.18f, .20f, .23f), .60f));
            Rim(mesh, Inset(rect, .014f, .018f), Inset(rect, .051f, .063f), Color.Lerp(color, new Color(.050f, .083f, .116f), .78f));
            Rim(mesh, Inset(rect, .051f, .063f), Inset(rect, .067f, .085f), Color.Lerp(color, Color.white, .22f));

            var crest = new Vector2(rect.center.x, rect.yMax - rect.height * .020f);
            float size = Mathf.Min(rect.width, rect.height) * .058f;
            Diamond(mesh, crest, size, new Color(.049f, .092f, .128f));
            Diamond(mesh, crest, size * .71f, color);
            Diamond(mesh, crest, size * .32f, Color.Lerp(color, Color.white, .68f));
        }

        private static Rect Inset(Rect rect, float x, float y) =>
            new Rect(rect.xMin + rect.width * x, rect.yMin + rect.height * y,
                rect.width * (1 - 2 * x), rect.height * (1 - 2 * y));

        private static Vector2 Edge(Rect rect, int index)
        {
            if (index == 0) return new Vector2(rect.xMin, rect.yMin);
            if (index == 1) return new Vector2(rect.xMax, rect.yMin);
            float angle = Mathf.PI * (index - 2) / CrownSegments;
            return new Vector2(rect.center.x + Mathf.Cos(angle) * rect.width * .5f,
                rect.yMin + rect.height * (.55f + Mathf.Sin(angle) * .45f));
        }

        private static void Fill(VertexHelper mesh, Rect rect, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(rect.center, tint, Vector2.zero);
            for (int i = 0; i < EdgeCount; i++)
                mesh.AddVert(Edge(rect, i), tint, Vector2.zero);
            for (int i = 0; i < EdgeCount; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % EdgeCount);
        }

        private static void Rim(VertexHelper mesh, Rect outside, Rect inside, Color tint)
        {
            for (int i = 0; i < EdgeCount; i++)
            {
                int next = (i + 1) % EdgeCount;
                float light = i >= 2 && i < EdgeCount - 1 ? .13f : 0;
                Quad(mesh, Edge(outside, i), Edge(outside, next), Edge(inside, next), Edge(inside, i), Color.Lerp(tint, Color.white, light));
            }
        }

        private static void Diamond(VertexHelper mesh, Vector2 center, float size, Color tint) =>
            Quad(mesh, center + Vector2.left * size * .72f, center + Vector2.down * size,
                center + Vector2.right * size * .72f, center + Vector2.up * size, tint);

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }

    internal sealed class LoadingSceneReveal : MonoBehaviour
    {
        public static void Activate(AsyncOperation operation, Color tint)
        {
            var root = new GameObject("PortalSceneReveal", typeof(Canvas));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var curtain = UiKit.Rect(root.transform, "Curtain", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            curtain.raycastTarget = false;
            curtain.color = tint;
            operation.allowSceneActivation = true;
            var reveal = root.AddComponent<LoadingSceneReveal>();
            reveal.StartCoroutine(reveal.Fade(operation, curtain));
        }

        private IEnumerator Fade(AsyncOperation operation, Image curtain)
        {
            yield return operation;
            yield return null;
            var tint = curtain.color;
            const float duration = .19f;
            float began = Time.unscaledTime;
            for (float elapsed = 0; elapsed < duration; elapsed = Time.unscaledTime - began)
            {
                tint.a = 1 - Mathf.SmoothStep(0, 1, elapsed / duration);
                curtain.color = tint;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
