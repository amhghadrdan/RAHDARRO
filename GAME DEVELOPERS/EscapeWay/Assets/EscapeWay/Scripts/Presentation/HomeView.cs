using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class MenuPresenter
    {
        private void BuildHome()
        {
            var home = UiKit.Rect(transform, "HomeLive", 0, 0, 1, 1);
            var courtyard = PortalCourtyard.Build(home);
            PortalTheme.Shade(home, "SkyVignette", .77f, 1, Color.clear, new Color(.02f, .07f, .12f, .55f));
            PortalTheme.Shade(home, "CourtyardVignette", 0, .47f, new Color(.015f, .047f, .051f, .86f), Color.clear);
            PortalTheme.Logo(home, .1f, .745f, .90f, .924f);
            var logo = home.Find("Logo");

            var shadow = UiKit.Rect(home, "ContactShadow", .07f, .205f, .40f, .251f).gameObject.AddComponent<PortalLight>();
            shadow.raycastTarget = false;
            shadow.shadow = true;
            menuCharacter = ReferenceSkin.Character(home, catalog.visuals, firstCharacter, "Idle", .015f, .20f, .45f, .575f);
            courtyard.Character = menuCharacter;

            var profile = UiKit.Rect(home, "PlayerBar", .026f, .925f, .704f, .986f);
            TMPro.TMP_Text Field(string name, string label, int column, Color accent)
            {
                float left = column * .25f;
                var tile = UiKit.PanelAt(profile, name, left, 0, left + .242f, 1, PortalTheme.Ink, false);
                tile.raycastTarget = false;
                var heading = UiKit.Text(tile.transform, "Heading", label, .02f, .55f, .98f, .95f, 23, PortalTheme.Mist);
                heading.enableAutoSizing = true;
                heading.fontSizeMin = 13;
                heading.fontSizeMax = 23;
                var number = UiKit.Text(tile.transform, "Value", "", .015f, .035f, .985f, .57f, 32, accent, false);
                number.enableAutoSizing = true;
                number.fontSizeMin = 12;
                number.fontSizeMax = 32;
                number.fontStyle = TMPro.FontStyles.Bold;
                return number;
            }
            accountLevel = Field("Level", "سطح", 3, UiKit.Gold);
            accountXp = Field("Experience", "تجربه", 2, UiKit.Cyan);
            accountScore = Field("Score", "بهترین امتیاز", 1, Color.white);
            coins = Field("Wallet", "سکه", 0, UiKit.Gold);
            var wallet = coins.transform.parent.gameObject.AddComponent<Button>();
            wallet.targetGraphic = wallet.GetComponent<Image>();
            wallet.image.raycastTarget = true;
            settingsButton = UiKit.ButtonAt(home, "Settings", "", .851f, .915f, .967f, .986f);
            settingsButton.GetComponent<ButtonVisualState>().SetRole(ButtonVisualState.Role.White);
            UiKit.Square(settingsButton.transform);
            AddIcon(settingsButton, ReferenceIconGraphic.Kind.Gear, PortalTheme.Ink, .19f, .81f);
            achievements = UiKit.ButtonAt(home, "Achievements", "", .720f, .915f, .836f, .986f);
            achievements.GetComponent<ButtonVisualState>().SetRole(ButtonVisualState.Role.Compact);
            UiKit.Square(achievements.transform);
            AddIcon(achievements, ReferenceIconGraphic.Kind.Star, UiKit.Gold, .19f, .81f);

            var actions = UiKit.Rect(home, "MainActions", .431f, .175f, .954f, .476f);
            startButton = UiKit.ButtonAt(actions, "StartSetup", "شروع بازی", 0, .681f, 1, 1, true, 60);
            LabelAndIcon(startButton, ReferenceIconGraphic.Kind.Play, new Color(.95f, 1, .74f));
            resumeButton = UiKit.ButtonAt(actions, "ResumeMatch", "ادامهٔ مسابقه", 0, .462f, 1, .665f, false, 39);
            LabelAndIcon(resumeButton, ReferenceIconGraphic.Kind.Arrow, UiKit.Cyan);
            shop = UiKit.ButtonAt(actions, "Shop", "فروشگاه", 0, .231f, 1, .434f, false, 39);
            LabelAndIcon(shop, ReferenceIconGraphic.Kind.Bag, UiKit.Gold);
            var secondary = actions.gameObject.AddComponent<HomeActionLayout>();
            secondary.Configure(resumeButton, shop);

            var footer = UiKit.Rect(home, "FooterLinks", .045f, .045f, .955f, .117f);
            guide = UiKit.ButtonAt(footer, "Guide", "راهنما", .684f, 0, 1, 1, false, 34);
            credits = UiKit.ButtonAt(footer, "Credits", "سازندگان", .343f, 0, .657f, 1, false, 34);
            exit = UiKit.ButtonAt(footer, "Exit", "خروج", 0, 0, .316f, 1, false, 34);
            exit.GetComponent<ButtonVisualState>().SetRole(ButtonVisualState.Role.Danger);
            LabelAndIcon(exit, ReferenceIconGraphic.Kind.Exit, new Color(.99f, .75f, .58f));

            PortalTheme.Responsive(home, wide =>
            {
                courtyard.Frame(wide);
                PortalTheme.Place(logo, wide ? .418f : .1f, wide ? .792f : .745f, wide ? .706f : .90f, wide ? .985f : .924f);
                PortalTheme.Place(menuCharacter, wide ? .12f : .015f, wide ? .17f : .20f, wide ? .437f : .45f, wide ? .662f : .575f);
                PortalTheme.Place(shadow, wide ? .189f : .084f, wide ? .166f : .195f, wide ? .36f : .382f, wide ? .215f : .241f);
                PortalTheme.Place(actions, wide ? .686f : .431f, wide ? .225f : .175f, wide ? .952f : .954f, wide ? .682f : .476f);
                PortalTheme.Place(footer, wide ? .668f : .045f, .048f, .954f, wide ? .140f : .117f);
                PortalTheme.Place(profile, .026f, wide ? .878f : .925f, wide ? .402f : .704f, .986f);
                PortalTheme.Place(settingsButton.transform.parent, wide ? .905f : .851f, wide ? .887f : .915f, .967f, .986f);
                PortalTheme.Place(achievements.transform.parent, wide ? .834f : .720f, wide ? .887f : .915f, wide ? .898f : .836f, .986f);
            });
            UseSetupPage(0, home);
        }

        private static void LabelAndIcon(Button button, ReferenceIconGraphic.Kind kind, Color color)
        {
            PortalTheme.Place(button.GetComponentInChildren<TMPro.TMP_Text>(), .208f, .045f, .967f, .975f);
            AddIcon(button, kind, color, .055f, .232f);
        }

        private static void AddIcon(Button button, ReferenceIconGraphic.Kind kind, Color color, float x0, float x1)
        {
            ReferenceIconGraphic.Add(button.transform, "Symbol", kind, x0, .245f, x1, .825f).color = color;
        }
    }

    internal sealed class HomeActionLayout : MonoBehaviour
    {
        private Button resume, shop;
        private bool? hasSave;

        public void Configure(Button resume, Button shop)
        {
            this.resume = resume;
            this.shop = shop;
        }

        private void LateUpdate()
        {
            bool visible = resume.gameObject.activeSelf;
            if (hasSave == visible) return;
            hasSave = visible;
            PortalTheme.Place(resume, 0, .344f, 1, .641f);
            PortalTheme.Place(shop, 0, visible ? .008f : .315f, 1, visible ? .305f : .624f);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PortalLight : MaskableGraphic
    {
        public bool shadow;
        private void Update()
        {
            if (!shadow) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            float time = Time.unscaledTime;
            var core = shadow ? new Color(.018f, .069f, .085f, .68f) :
                new Color(.32f, .82f, 1f, .27f + .07f * Mathf.Sin(time * 1.65f));
            Color transparent = new Color(core.r, core.g, core.b, 0);
            mesh.AddVert(bounds.center, core, Vector2.zero);
            const int sides = 48;
            for (int i = 0; i < sides; i++)
            {
                float phase = i * (2 * Mathf.PI / sides);
                mesh.AddVert(bounds.center + Vector2.Scale(new Vector2(Mathf.Sin(phase), Mathf.Cos(phase)), bounds.size * .5f),
                    transparent, Vector2.zero);
            }
            for (int i = 0; i < sides; i++) mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % sides);
            if (shadow) return;
            for (int i = 0; i < 7; i++)
            {
                float angle = time * (.29f + i * .017f) + i * 2.4f;
                var location = bounds.center + Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                    bounds.size * (.16f + .041f * i));
                float radius = 4f + Mathf.Sin(angle * 2.1f) * 2f;
                var star = new Color(.82f, .97f, 1, .53f + .29f * Mathf.Sin(angle));
                int id = mesh.currentVertCount;
                mesh.AddVert(location + Vector2.up * radius * 2, star, Vector2.zero);
                mesh.AddVert(location + Vector2.right * radius, star, Vector2.zero);
                mesh.AddVert(location + Vector2.down * radius * 2, star, Vector2.zero);
                mesh.AddVert(location + Vector2.left * radius, star, Vector2.zero);
                mesh.AddTriangle(id, id + 1, id + 2);
                mesh.AddTriangle(id, id + 2, id + 3);
            }
        }
    }
}
