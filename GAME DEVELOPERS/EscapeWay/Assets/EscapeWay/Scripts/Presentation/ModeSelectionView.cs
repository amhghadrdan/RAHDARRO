using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal sealed class ModeSelectionView
    {
        internal enum Illustration { Arcade, Competitive, Campaign }
        internal static readonly Color ArcadeAccent = new Color(1f, .73f, .35f);
        internal static readonly Color CompetitiveAccent = new Color(.41f, .89f, .82f);
        internal static readonly Color CampaignAccent = new Color(.78f, .64f, 1f);
        internal static readonly Color Gold = new Color(1f, .87f, .57f);
        internal static readonly Color Pale = new Color(.90f, .95f, .96f);
        private readonly ReferenceIconGraphic speaker;

        public RectTransform Root { get; }
        public Button Arcade { get; }
        public Button Competitive { get; }
        public Button Campaign { get; }
        public Button QuickStart { get; }
        public Button Back { get; }
        public Button Help { get; }
        public Button Sound { get; }

        public ModeSelectionView(Transform parent, GameCatalog catalog, string duration)
        {
            Root = UiKit.Rect(parent, "ModeSelection", 0, 0, 1, 1);
            Background(Root);
            PortalTheme.Logo(Root, .27f, .881f, .73f, .979f);
            var logo = Root.Find("Logo");
            var heading = Plate(Root, "HeadingPlate", .19f, .777f, .81f, .867f, Gold, ModePlateGraphic.Face.Heading);
            Display(heading, "Heading", "انتخاب حالت", .08f, .07f, .92f, .96f, 61, Gold);

            int arcadeWalls = catalog.balance.CreateConfig(MatchMode.Arcade).initialWalls;
            int competitiveWalls = catalog.balance.CreateConfig(MatchMode.Competitive).initialWalls;
            Arcade = Card(Illustration.Arcade, "آرکید", "تاس آغاز برای سهمیهٔ بمب",
                $"{PersianDigits(arcadeWalls)} دیوار برای هر نفر", "تنظیم دوئل", .588f, ArcadeAccent);
            Competitive = Card(Illustration.Competitive, "رقابتی", "حرکت و دیوارگذاری",
                $"{PersianDigits(competitiveWalls)} دیوار • بدون تاس و بمب", "تنظیم دوئل", .407f, CompetitiveAccent);
            Campaign = Card(Illustration.Campaign, "کمپین", "دروازهٔ جهان‌ها",
                "پنج محیط • هدف وابسته به مرحله", "انتخاب مرحله", .226f, CampaignAccent);

            QuickStart = Control(Root, "QuickStart", .21f, .111f, .79f, .198f, Gold, ModePlateGraphic.Face.Utility, true);
            ReferenceIconGraphic.Add(QuickStart.transform, "Play", ReferenceIconGraphic.Kind.Play, .086f, .23f, .21f, .77f).color = Gold;
            Display(QuickStart.transform, "Label", "شروع سریع", .25f, .43f, .92f, .92f, 44, Pale);
            Display(QuickStart.transform, "Defaults", $"آرکید • {duration} برای هر نفر", .25f, .11f, .92f, .48f, 27, Pale, bold: false);

            Back = Footer("Back", "بازگشت", .065f, .329f);
            ReferenceIconGraphic.Add(Back.transform, "Direction", ReferenceIconGraphic.Kind.Arrow, .10f, .26f, .26f, .74f).color = CompetitiveAccent;
            Back.GetComponentInChildren<TMP_Text>().rectTransform.anchorMin = new Vector2(.27f, .12f);
            Help = Footer("Help", "راهنما", .365f, .635f);
            Sound = Footer("Sound", "صدا روشن", .67f, .935f);
            speaker = ReferenceIconGraphic.Add(Sound.transform, "Speaker", ReferenceIconGraphic.Kind.Sound, .084f, .24f, .27f, .76f);
            Sound.GetComponentInChildren<TMP_Text>().rectTransform.anchorMin = new Vector2(.29f, .12f);

            var cards = new[] { Arcade, Competitive, Campaign };
            PortalTheme.Responsive(Root, wide =>
            {
                PortalTheme.Place(logo, wide ? .433f : .27f, wide ? .892f : .881f, wide ? .567f : .73f, .979f);
                PortalTheme.Place(heading, wide ? .356f : .19f, wide ? .795f : .777f, wide ? .644f : .81f, wide ? .884f : .867f);
                for (int i = 0; i < cards.Length; i++)
                {
                    float x = .632f - .264f * i;
                    float y = .588f - .181f * i;
                    LayoutCard(cards[i], wide, x, y);
                }
                PortalTheme.Place(QuickStart, wide ? .359f : .21f, .111f, wide ? .641f : .79f, wide ? .204f : .198f);
                PortalTheme.Place(Back, wide ? .104f : .065f, .033f, wide ? .226f : .329f, .094f);
                PortalTheme.Place(Help, wide ? .439f : .365f, .033f, wide ? .561f : .635f, .094f);
                PortalTheme.Place(Sound, wide ? .774f : .67f, .033f, wide ? .896f : .935f, .094f);
            });
        }

        public void SetMap(CampaignStage first, int level, CampaignProfile profile, CampaignStage saved)
        {
            int index = (int)first.environment;
            Root.Find("HeadingPlate/Heading").GetComponent<TMP_Text>().text = $"انتخاب حالت • {CampaignText.Environment(first)}";
            bool duel = PlayerProgression.CanEnterDuel(index, level);
            QuickStart.gameObject.SetActive(duel);
            foreach (var button in new[] { Arcade, Competitive })
            {
                button.interactable = duel;
                button.transform.Find("Command/Action").GetComponent<TMP_Text>().text =
                    duel ? "تنظیم دوئل" : $"سطح {PlayerProgression.RequiredLevel(index)}";
            }
            bool resumeElsewhere = saved != null && saved.environment != first.environment;
            Campaign.interactable = !resumeElsewhere && profile.IsUnlocked(first.number);
            Campaign.transform.Find("Mechanics").GetComponent<TMP_Text>().text = CampaignText.Environment(first);
            Campaign.transform.Find("Rules").GetComponent<TMP_Text>().text = resumeElsewhere
                ? $"ابتدا مرحلهٔ {saved.number} را تمام کنید" : Campaign.interactable
                ? $"مرحله‌های {first.number} و {first.number + 1}" : $"پس از برد مرحلهٔ {first.number - 1}";
            Campaign.transform.Find("Command/Action").GetComponent<TMP_Text>().text = Campaign.interactable ? "انتخاب مرحله" : "قفل";
        }

        public void SetMuted(bool muted)
        {
            speaker.kind = muted ? ReferenceIconGraphic.Kind.Mute : ReferenceIconGraphic.Kind.Sound;
            speaker.SetVerticesDirty();
            UiKit.Label(Sound, muted ? "صدا خاموش" : "صدا روشن");
        }

        private Button Card(Illustration illustration, string title, string mechanics, string rules, string action, float y, Color crest)
        {
            var card = Control(Root, illustration.ToString(), .065f, y, .935f, y + .169f, crest, ModePlateGraphic.Face.Card);
            var stage = UiKit.Rect(card.transform, "Stage", .030f, .072f, .434f, .937f);
            var light = stage.gameObject.AddComponent<ModeArtLight>();
            light.color = crest;
            light.raycastTarget = false;
            ModeArtwork(stage, illustration, .025f, .045f, .975f, .955f);
            Display(card.transform, "Label", title, .45f, .60f, .935f, .94f, 62, Pale);
            Display(card.transform, "Mechanics", mechanics, .45f, .404f, .935f, .61f, 37, crest);
            Display(card.transform, "Rules", rules, .45f, .229f, .935f, .426f, 31, Pale, bold: false);
            var command = UiKit.Rect(card.transform, "Command", .60f, .062f, .935f, .217f);
            Display(command, "Action", action, .18f, .02f, .99f, .98f, 30, crest);
            ReferenceIconGraphic.Add(command, "Direction", ReferenceIconGraphic.Kind.Arrow, .03f, .28f, .16f, .72f, 180).color = crest;
            return card;
        }

        private static void LayoutCard(Button card, bool wide, float x, float y)
        {
            PortalTheme.Place(card, wide ? x : .065f, wide ? .233f : y, wide ? x + .264f - .016f : .935f, wide ? .771f : y + .169f);
            var root = card.transform;
            PortalTheme.Place(root.Find("Stage"), wide ? .069f : .030f, wide ? .355f : .072f, wide ? .931f : .434f, .937f);
            PortalTheme.Place(root.Find("Label"), wide ? .08f : .45f, wide ? .233f : .60f, wide ? .92f : .935f, wide ? .397f : .94f);
            PortalTheme.Place(root.Find("Mechanics"), wide ? .075f : .45f, wide ? .168f : .404f, wide ? .925f : .935f, wide ? .267f : .61f);
            PortalTheme.Place(root.Find("Rules"), wide ? .075f : .45f, wide ? .104f : .229f, wide ? .925f : .935f, wide ? .193f : .426f);
            PortalTheme.Place(root.Find("Command"), wide ? .293f : .60f, wide ? .035f : .062f, wide ? .707f : .935f, wide ? .111f : .217f);
            var alignment = wide ? TextAlignmentOptions.Center : GameLanguage.ReadingMidline;
            root.Find("Label").GetComponent<TMP_Text>().alignment = alignment;
            root.Find("Mechanics").GetComponent<TMP_Text>().alignment = alignment;
            root.Find("Rules").GetComponent<TMP_Text>().alignment = alignment;
        }

        private Button Footer(string name, string label, float min, float max)
        {
            var control = Control(Root, name, min, .033f, max, .094f, CompetitiveAccent, ModePlateGraphic.Face.Utility);
            Display(control.transform, "Label", label, .075f, .12f, .94f, .88f, 30, Pale);
            return control;
        }

        internal static TMP_Text Display(Transform parent, string name, string value,
            float x0, float y0, float x1, float y1, float size, Color tint, bool bold = true)
        {
            var label = UiKit.Text(parent, name, value, x0, y0, x1, y1, size, tint);
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .54f;
            label.fontSizeMax = size;
            label.margin = Vector4.zero;
            return label;
        }

        internal static RectTransform Plate(Transform parent, string name, float x0, float y0, float x1, float y1,
            Color crest, ModePlateGraphic.Face face)
        {
            var rect = UiKit.Rect(parent, name, x0, y0, x1, y1);
            var plate = rect.gameObject.AddComponent<ModePlateGraphic>();
            plate.face = face;
            plate.crest = crest;
            plate.raycastTarget = false;
            return rect;
        }

        internal static Button Control(Transform parent, string name, float x0, float y0, float x1, float y1,
            Color crest, ModePlateGraphic.Face face, bool primary = false)
        {
            var rect = Plate(parent, name, x0, y0, x1, y1, crest, face);
            var plate = rect.GetComponent<ModePlateGraphic>();
            plate.primary = primary;
            plate.raycastTarget = true;
            var button = rect.gameObject.AddComponent<ModeButton>();
            button.targetGraphic = plate;
            return button;
        }

        internal static void Background(RectTransform root)
        {
            root.gameObject.AddComponent<Image>().color = PortalTheme.Ink;
            var portrait = Resources.Load<Texture2D>("ModeSelection/Courtyard");
            var landscape = PortalTheme.Texture("HomeWide");
            var image = PortalTheme.Picture(root, "Courtyard", portrait);
            PortalTheme.Shade(root, "TopShade", .55f, 1, Color.clear, new Color(.014f, .04f, .081f, .75f));
            PortalTheme.Shade(root, "FootShade", 0, .60f, new Color(.017f, .035f, .058f, .79f), Color.clear);
            PortalTheme.Responsive(image.transform.parent, wide =>
            {
                PortalTheme.SetPicture(image, wide && landscape != null ? landscape : portrait);
                if (image.texture != null) image.color = new Color(.66f, .71f, .75f);
            });
        }

        internal static void ModeArtwork(Transform parent, Illustration illustration, float x0, float y0, float x1, float y1)
        {
            string key = illustration == Illustration.Competitive ? "CompetitiveRoute" : illustration.ToString();
            var texture = Resources.Load<Texture2D>("ModeSelection/" + key);
            var image = PortalTheme.Picture(parent, illustration + "Slot", texture, x0, y0, x1, y1, false);
            var effect = UiKit.Rect(image.transform, "Energy", 0, 0, 1, 1).gameObject.AddComponent<ModeArtEffect>();
            effect.illustration = illustration;
            effect.raycastTarget = false;
        }

        internal static string PersianDigits(int number)
        {
            const string digits = "۰۱۲۳۴۵۶۷۸۹";
            var text = number.ToString(System.Globalization.CultureInfo.InvariantCulture).ToCharArray();
            for (int i = 0; i < text.Length; i++)
                if (text[i] >= '0' && text[i] <= '9') text[i] = digits[text[i] - '0'];
            return new string(text);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ModeArtLight : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            ModeArtEffect.Glow(mesh, rect.center + Vector2.down * rect.height * .11f,
                rect.size * new Vector2(.46f, .38f), new Color(0, .015f, .028f, .82f));
            Color tint = color * new Color(.62f, .74f, .80f, .51f);
            ModeArtEffect.Glow(mesh, rect.center + Vector2.up * rect.height * .12f, rect.size * new Vector2(.49f, .53f), tint);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ModeArtEffect : MaskableGraphic
    {
        public ModeSelectionView.Illustration illustration;
        private int frame;
        private static readonly Vector2[] Route =
        {
            new Vector2(.532f, .220f), new Vector2(.569f, .309f), new Vector2(.629f, .418f),
            new Vector2(.641f, .474f), new Vector2(.604f, .515f), new Vector2(.498f, .577f),
            new Vector2(.476f, .627f), new Vector2(.476f, .769f)
        };

        private void Update()
        {
            int next = (int)(Time.unscaledTime * 30f);
            if (next == frame) return;
            frame = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float time = Time.unscaledTime;
            Vector2 Point(float x, float y) => rect.min + Vector2.Scale(rect.size, new Vector2(x, y));
            float size = Mathf.Min(rect.width, rect.height);
            if (illustration == ModeSelectionView.Illustration.Arcade)
            {
                Glow(mesh, Point(.851f, .884f), new Vector2(.093f, .097f) * size,
                    new Color(1f, .65f, .24f, .24f + .12f * Mathf.Sin(time * 4f)));
                for (int i = 0; i < 4; i++)
                {
                    float progress = Mathf.Repeat(time * .62f + i * .24f, 1f);
                    Vector2 center = Point(.847f + .065f * progress * Mathf.Cos(i * 2.4f),
                        .882f + .088f * progress * Mathf.Sin(i * 2.4f));
                    Glow(mesh, center, Vector2.one * size * .024f * (1f - progress), new Color(1, .84f, .43f, .8f));
                }
                return;
            }

            if (illustration == ModeSelectionView.Illustration.Competitive)
            {
                float phase = Mathf.Repeat(time * .32f, 1f);
                float step = phase * (Route.Length - 1);
                int index = (int)step;
                var location = Vector2.Lerp(Route[index], Route[index + 1], step - index);
                Glow(mesh, Point(location.x, location.y), Vector2.one * size * .032f,
                    new Color(.74f, 1f, 1f, .72f * Mathf.Sin(phase * Mathf.PI)));
                return;
            }

            for (int i = 0; i < 9; i++)
            {
                float phase = Mathf.Repeat(time * .31f + i * .116f, 1f);
                float turn = phase * 7.1f + i * 2.4f;
                Vector2 center = Point(.502f + Mathf.Cos(turn) * .080f * phase,
                    .568f + Mathf.Sin(turn) * .126f * phase);
                Color tint = new Color(.69f, .97f, 1f, Mathf.Sin(phase * Mathf.PI) * .85f);
                Glow(mesh, center, Vector2.one * size * (.014f + .016f * phase), tint);
            }
        }

        internal static void Glow(VertexHelper mesh, Vector2 center, Vector2 extent, Color tint)
        {
            const int segments = 16;
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            tint.a = 0;
            for (int i = 0; i < segments; i++)
            {
                float angle = 2 * Mathf.PI * i / segments;
                mesh.AddVert(center + Vector2.Scale(extent, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))), tint, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % segments);
        }
    }
}
