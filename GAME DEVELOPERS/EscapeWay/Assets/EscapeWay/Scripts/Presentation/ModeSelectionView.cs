using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal sealed class ModeSelectionView
    {
        private static readonly Color Ice = new Color(.30f, .92f, 1);
        private static readonly Color Warm = new Color(1f, .79f, .32f);
        private static readonly Color Light = new Color(.91f, .97f, 1);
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
            var baseColor = Root.gameObject.AddComponent<Image>();
            baseColor.color = PortalTheme.Ink;
            Artwork(Root, "Courtyard", 0, -.09f, 1, 1, cover: true);
            Artwork(Root, "Logo", .066f, .799f, .934f, .985f);

            var heading = Plate(Root, "HeadingPlate", .235f, .722f, .765f, .794f);
            Display(heading, "Heading", "انتخاب حالت", .052f, .37f, .948f, .953f, 47, Warm);
            Display(heading, "Scope", "دوئل آفلاین با ربات • کمپین", .06f, .064f, .94f, .42f, 22, Light);

            int arcadeWalls = catalog.balance.CreateConfig(MatchMode.Arcade).initialWalls;
            int competitiveWalls = catalog.balance.CreateConfig(MatchMode.Competitive).initialWalls;
            Arcade = Card("Arcade", "آرکید", "تاس آغاز برای سهمیهٔ بمب",
                $"{arcadeWalls} دیوار برای هر نفر • هدف: لبهٔ مقابل", .553f, new Color(.34f, .85f, 1));
            Competitive = Card("Competitive", "رقابتی", "حرکت و دیوارگذاری، بدون تاس و بمب",
                $"{competitiveWalls} دیوار برای هر نفر • هدف: لبهٔ مقابل", .387f, new Color(.34f, .90f, 1));
            Campaign = Card("Campaign", "کمپین", "تاس آغاز برای سهمیهٔ بمب",
                $"{CampaignRules.WallCount} دیوار • هدف: لبهٔ مقابل یا مرکز", .221f, new Color(.45f, .90f, .95f));

            QuickStart = Control(Root, "QuickStart", .232f, .111f, .768f, .19f, primary: true);
            ReferenceIconGraphic.Add(QuickStart.transform, "Play", ReferenceIconGraphic.Kind.Play, .058f, .185f, .222f, .81f).color = Warm;
            Display(QuickStart.transform, "Label", "شروع سریع", .231f, .40f, .947f, .923f, 38, Color.white);
            Display(QuickStart.transform, "Defaults", $"آرکید • {duration} برای هر نفر", .215f, .092f, .958f, .47f, 23, Light);
            Back = Footer("Back", "بازگشت", .065f, .384f);
            ReferenceIconGraphic.Add(Back.transform, "Direction", ReferenceIconGraphic.Kind.Arrow, .10f, .24f, .282f, .76f, 180).color = Ice;
            Back.GetComponentInChildren<TMP_Text>().rectTransform.anchorMin = new Vector2(.27f, .12f);
            Help = Footer("Help", "راهنما", .403f, .626f);
            Sound = Footer("Sound", "صدا روشن", .645f, .935f);
            speaker = ReferenceIconGraphic.Add(Sound.transform, "Speaker", ReferenceIconGraphic.Kind.Sound, .083f, .24f, .296f, .76f);
            Sound.GetComponentInChildren<TMP_Text>().rectTransform.anchorMin = new Vector2(.29f, .12f);
            PortalTheme.Responsive(Root, wide =>
            {
                var cards = new[] { Arcade, Competitive, Campaign };
                for (int i = 0; i < cards.Length; i++)
                {
                    var card = cards[i];
                    float x = .647f - .302f * i;
                    float y = .553f - .166f * i;
                    PortalTheme.Place(card, wide ? x : .065f, wide ? .294f : y,
                        wide ? x + .272f : .935f, wide ? .702f : y + .151f);
                    var art = card.transform.Find(card.name + "Slot");
                    if (art != null) PortalTheme.Place(art, wide ? .10f : .043f, wide ? .360f : .085f,
                        wide ? .90f : .407f, .931f);
                    PortalTheme.Place(card.transform.Find("Label"), wide ? .048f : .419f, wide ? .242f : .585f,
                        .972f, wide ? .398f : .907f);
                    PortalTheme.Place(card.transform.Find("Mechanics"), wide ? .048f : .398f, wide ? .118f : .309f,
                        .978f, wide ? .252f : .566f);
                    PortalTheme.Place(card.transform.Find("Rules"), wide ? .048f : .394f, wide ? .025f : .115f,
                        .981f, wide ? .135f : .346f);
                }
                PortalTheme.Place(QuickStart, wide ? .34f : .232f, .111f, wide ? .66f : .768f, .19f);
            });
        }

        public void SetMuted(bool muted)
        {
            speaker.kind = muted ? ReferenceIconGraphic.Kind.Mute : ReferenceIconGraphic.Kind.Sound;
            speaker.SetVerticesDirty();
            UiKit.Label(Sound, muted ? "صدا خاموش" : "صدا روشن");
        }

        private Button Card(string name, string title, string mechanics, string rules, float y, Color crest)
        {
            var card = Control(Root, name, .065f, y, .935f, y + .151f);
            card.GetComponent<ModePlateGraphic>().crest = crest;
            Artwork(card.transform, name, .043f, .085f, .407f, .931f);
            Display(card.transform, "Label", title, .419f, .585f, .972f, .907f, 51, Warm);
            Display(card.transform, "Mechanics", mechanics, .398f, .309f, .978f, .566f, 31, Light);
            Display(card.transform, "Rules", rules, .394f, .115f, .981f, .346f, 27, new Color(.69f, .88f, .98f));
            return card;
        }

        private Button Footer(string name, string label, float min, float max)
        {
            var control = Control(Root, name, min, .031f, max, .096f);
            Display(control.transform, "Label", label, .075f, .12f, .94f, .88f, 30, Light);
            return control;
        }

        private static TMP_Text Display(Transform parent, string name, string value, float x0, float y0, float x1, float y1, float size, Color tint)
        {
            var label = UiKit.Text(parent, name, value, x0, y0, x1, y1, size, tint);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .72f;
            label.fontSizeMax = size;
            label.margin = Vector4.zero;
            label.outlineWidth = .12f;
            label.outlineColor = new Color32(9, 27, 55, 190);
            return label;
        }

        private static RectTransform Plate(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var rect = UiKit.Rect(parent, name, x0, y0, x1, y1);
            rect.gameObject.AddComponent<ModePlateGraphic>().raycastTarget = false;
            return rect;
        }

        private static Button Control(Transform parent, string name, float x0, float y0, float x1, float y1, bool primary = false)
        {
            var rect = Plate(parent, name, x0, y0, x1, y1);
            var plate = rect.GetComponent<ModePlateGraphic>();
            plate.primary = primary;
            plate.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var colors = button.colors;
            colors.highlightedColor = new Color(.89f, 1, 1);
            colors.selectedColor = new Color(.80f, .96f, 1);
            colors.pressedColor = new Color(.47f, .65f, .83f);
            colors.disabledColor = new Color(.53f, .62f, .69f, .77f);
            colors.fadeDuration = .07f;
            button.colors = colors;
            return button;
        }

        private static void Artwork(Transform parent, string name, float x0, float y0, float x1, float y1, bool cover = false)
        {
            var art = Resources.Load<Texture2D>("ModeSelection/" + name);
            if (art == null) return;
            var slot = UiKit.Rect(parent, name + "Slot", x0, y0, x1, y1);
            if (cover) slot.gameObject.AddComponent<RectMask2D>();
            var area = UiKit.Rect(slot, name + "Art", 0, 0, 1, 1);
            var image = area.gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.raycastTarget = false;
            var fit = area.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)art.width / art.height;
            fit.aspectMode = cover ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.FitInParent;
        }
    }
}
