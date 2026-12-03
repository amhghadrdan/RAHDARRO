using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class MenuPresenter
    {
        private void BuildHome()
        {
            var home = UiKit.Rect(transform, "HomeLive", 0, 0, 1, 1);
            var background = PortalTheme.Background(home, "Home");
            PortalTheme.Shade(home, "TopShade", .66f, 1, Color.clear, new Color(.028f, .11f, .20f, .65f));
            PortalTheme.Shade(home, "GroundShade", 0, .53f, new Color(.017f, .079f, .105f, .96f), Color.clear);

            var aura = UiKit.Rect(home, "PortalLight", .32f, .39f, .68f, .72f).gameObject.AddComponent<PortalLight>();
            aura.raycastTarget = false;
            PortalTheme.Logo(home, .13f, .718f, .87f, .937f);
            var shadow = UiKit.Rect(home, "ContactShadow", .095f, .181f, .464f, .23f).gameObject.AddComponent<PortalLight>();
            shadow.raycastTarget = false;
            shadow.shadow = true;
            menuCharacter = ReferenceSkin.Character(home, catalog.visuals, firstCharacter, "Idle", .03f, .189f, .53f, .607f);

            var wallet = UiKit.ButtonAt(home, "Wallet", "", .047f, .931f, .252f, .98f, false, 32);
            coins = wallet.GetComponentInChildren<TMPro.TMP_Text>();
            PortalTheme.Place(coins, .25f, .06f, .99f, .95f);
            AddIcon(wallet, ReferenceIconGraphic.Kind.Diamond, UiKit.Gold, 0, .033f, .25f);
            settingsButton = UiKit.ButtonAt(home, "Settings", "", .85f, .914f, .967f, .984f);
            UiKit.Square(settingsButton.transform);
            AddIcon(settingsButton, ReferenceIconGraphic.Kind.Gear, PortalTheme.Mist, 0, .19f, .81f);
            achievements = UiKit.ButtonAt(home, "Achievements", "", .722f, .914f, .84f, .984f);
            UiKit.Square(achievements.transform);
            AddIcon(achievements, ReferenceIconGraphic.Kind.Star, UiKit.Gold, 0, .18f, .82f);

            var actions = UiKit.Rect(home, "MainActions", .45f, .196f, .945f, .5f);
            startButton = UiKit.ButtonAt(actions, "StartSetup", "شروع بازی", .035f, .71f, .995f, .99f, true, 48);
            PortalTheme.Place(startButton.GetComponentInChildren<TMPro.TMP_Text>(), .18f, .04f, .98f, .96f);
            AddIcon(startButton, ReferenceIconGraphic.Kind.Play, new Color(.94f, 1, .77f), 0, .045f, .23f);
            resumeButton = UiKit.ButtonAt(actions, "ResumeMatch", "ادامهٔ مسابقه", .035f, .477f, .995f, .683f, false, 35);
            shop = UiKit.ButtonAt(actions, "Shop", "فروشگاه", .035f, .247f, .995f, .453f, false, 34);
            AddIcon(shop, ReferenceIconGraphic.Kind.Bag, UiKit.Gold, 0, .057f, .24f);
            stats = UiKit.ButtonAt(actions, "Stats", "آمار بازیکن", .035f, .015f, .995f, .223f, false, 32);
            AddIcon(stats, ReferenceIconGraphic.Kind.Bars, UiKit.Cyan, 0, .06f, .23f);
            PortalTheme.Place(stats.GetComponentInChildren<TMPro.TMP_Text>(), .20f, .03f, .99f, .97f);
            PortalTheme.Place(shop.GetComponentInChildren<TMPro.TMP_Text>(), .20f, .03f, .99f, .97f);

            var footer = UiKit.Rect(home, "FooterLinks", .055f, .047f, .945f, .124f);
            guide = UiKit.ButtonAt(footer, "Guide", "راهنما", .686f, 0, 1, 1, false, 31);
            credits = UiKit.ButtonAt(footer, "Credits", "سازندگان", .343f, 0, .657f, 1, false, 31);
            exit = UiKit.ButtonAt(footer, "Exit", "خروج", 0, 0, .314f, 1, false, 31);

            PortalTheme.Responsive(home, wide =>
            {
                var art = PortalTheme.Texture(wide ? "HomeWide" : "Home");
                if (art != null) PortalTheme.SetPicture(background, art);
                PortalTheme.Place(menuCharacter, wide ? .09f : .03f, .189f, wide ? .477f : .53f, wide ? .711f : .607f);
                PortalTheme.Place(shadow, wide ? .165f : .095f, .181f, wide ? .402f : .464f, .23f);
                PortalTheme.Place(actions, wide ? .546f : .45f, .196f, wide ? .88f : .945f, wide ? .597f : .5f);
                PortalTheme.Place(footer, wide ? .224f : .055f, .047f, wide ? .776f : .945f, .124f);
            });
            PortalTheme.Entrance(actions);
            UseSetupPage(0, home);
        }

        private static void AddIcon(Button button, ReferenceIconGraphic.Kind kind, Color color, float angle, float x0, float x1)
        {
            ReferenceIconGraphic.Add(button.transform, "Symbol", kind, x0, .22f, x1, .78f, angle).color = color;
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
