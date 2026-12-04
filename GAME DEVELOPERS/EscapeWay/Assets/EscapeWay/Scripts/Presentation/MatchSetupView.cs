using System;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static EscapeWay.Presentation.ModeSelectionView;

namespace EscapeWay.Presentation
{
    internal sealed class MatchSetupView
    {
        private readonly GameCatalog catalog;
        private readonly Image[] portraits = new Image[2];
        private readonly TMP_Text[] names = new TMP_Text[2];
        private readonly Button[] timeChoices = new Button[3];
        private readonly Button[] starterChoices = new Button[3];
        private readonly int[] timeOptions;
        private readonly RectTransform arcadeArt;
        private readonly RectTransform competitiveArt;
        private readonly ModePlateGraphic rulesPlate;
        private readonly TMP_Text rulesHeading;
        private readonly TMP_Text objective;

        public RectTransform Root { get; }
        public TMP_Text ModeRules { get; }

        public MatchSetupView(Transform parent, string name, GameCatalog catalog, Func<int, string> duration,
            Action<int> selectTime, Action<int> selectStarter)
        {
            this.catalog = catalog;
            int defaultSeconds = catalog.balance.secondsPerPlayer;
            timeOptions = defaultSeconds == 180 || defaultSeconds == 300
                ? new[] { 120, 180, 300 } : new[] { defaultSeconds, 180, 300 };

            Root = UiKit.Rect(parent, name, 0, 0, 1, 1);
            Background(Root);
            var title = Plate(Root, "HeadingPlate", .15f, .872f, .85f, .963f, Gold, ModePlateGraphic.Face.Heading);
            Display(title, "Heading", "تنظیم مسابقه", .08f, .078f, .92f, .965f, 60, Gold);
            var subtitle = Display(Root, "Subtitle", "دوئل آفلاین با ربات", .17f, .825f, .83f, .872f, 32, Pale);

            var rules = Plate(Root, "RulesPanel", .065f, .632f, .935f, .815f, CompetitiveAccent, ModePlateGraphic.Face.Card);
            rulesPlate = rules.GetComponent<ModePlateGraphic>();
            var stage = UiKit.Rect(rules, "Stage", .030f, .072f, .40f, .937f);
            var light = stage.gameObject.AddComponent<ModeArtLight>();
            light.color = CompetitiveAccent;
            light.raycastTarget = false;
            ModeArtwork(stage, Illustration.Arcade, .02f, .03f, .98f, .97f);
            ModeArtwork(stage, Illustration.Competitive, .02f, .03f, .98f, .97f);
            arcadeArt = (RectTransform)stage.Find("ArcadeSlot");
            competitiveArt = (RectTransform)stage.Find("CompetitiveSlot");
            rulesHeading = Display(rules, "ModeName", "", .405f, .66f, .935f, .94f, 48, Gold);
            ModeRules = Display(rules, "ModeRules", "", .405f, .438f, .935f, .658f, 33, Pale);
            objective = Display(rules, "Objective", "", .40f, .13f, .935f, .416f, 30, Pale, bold: false);

            var sides = UiKit.Rect(Root, "MatchCast", .065f, .475f, .935f, .615f);
            BuildSide(sides, 0, .51f, .996f, "شما", CompetitiveAccent);
            BuildSide(sides, 1, .004f, .49f, "ربات", ArcadeAccent);

            var choices = Plate(Root, "ChoicesPanel", .065f, .231f, .935f, .457f, CompetitiveAccent, ModePlateGraphic.Face.Panel);
            var timeHeading = Display(choices, "TimeHeading", "زمان هر نفر", .075f, .796f, .925f, .939f, 37, Gold);
            var firstHeading = Display(choices, "FirstHeading", "شروع‌کننده", .075f, .354f, .925f, .507f, 37, Gold);
            timeHeading.alignment = firstHeading.alignment = TextAlignmentOptions.MidlineRight;
            string[] starters = { "شما", "ربات", "تصادفی" };
            for (int i = 0; i < timeOptions.Length; i++)
            {
                int time = timeOptions[i];
                int starter = i == 2 ? -1 : i;
                float x = .644f - i * .286f;
                timeChoices[i] = UiKit.ButtonAt(choices, i == 1 ? "Time" : "TimeChoice" + i, duration(time),
                    x, .553f, x + .272f, .784f, false, 34);
                timeChoices[i].onClick.AddListener(() => selectTime(time));
                starterChoices[i] = UiKit.ButtonAt(choices, i == 0 ? "StartingPlayer" : "StarterChoice" + i, starters[i],
                    x, .104f, x + .272f, .335f, false, 34);
                starterChoices[i].onClick.AddListener(() => selectStarter(starter));
            }

            var ready = Control(Root, "StartMatch", .065f, .13f, .935f, .214f, Gold, ModePlateGraphic.Face.Utility, true);
            ReferenceIconGraphic.Add(ready.transform, "Play", ReferenceIconGraphic.Kind.Play, .168f, .24f, .258f, .76f).color = Gold;
            Display(ready.transform, "Label", "شروع مسابقه", .285f, .07f, .81f, .93f, 52, Pale);

            PortalTheme.Responsive(Root, wide =>
            {
                PortalTheme.Place(title, wide ? .33f : .15f, .872f, wide ? .67f : .85f, .963f);
                PortalTheme.Place(subtitle, wide ? .33f : .17f, .825f, wide ? .67f : .83f, .872f);
                PortalTheme.Place(rules, wide ? .082f : .065f, wide ? .156f : .632f, wide ? .454f : .935f, .815f);
                PortalTheme.Place(stage, wide ? .09f : .030f, wide ? .349f : .072f, wide ? .91f : .40f, .937f);
                PortalTheme.Place(rulesHeading, wide ? .09f : .405f, wide ? .23f : .66f, .935f, wide ? .37f : .94f);
                PortalTheme.Place(ModeRules, wide ? .085f : .405f, wide ? .163f : .438f, .935f, wide ? .245f : .658f);
                PortalTheme.Place(objective, wide ? .085f : .40f, wide ? .045f : .13f, .935f, wide ? .166f : .416f);
                PortalTheme.Place(sides, wide ? .478f : .065f, wide ? .644f : .475f, wide ? .918f : .935f, wide ? .815f : .615f);
                PortalTheme.Place(choices, wide ? .478f : .065f, wide ? .271f : .231f, wide ? .918f : .935f, wide ? .624f : .457f);
                PortalTheme.Place(ready, wide ? .478f : .065f, wide ? .156f : .13f, wide ? .918f : .935f, wide ? .249f : .214f);
            });
        }

        public void Refresh(MatchConfig config, int firstCharacter, int secondCharacter, int secondsPerPlayer, int starting)
        {
            bool arcade = config.mode == MatchMode.Arcade;
            arcadeArt.gameObject.SetActive(arcade);
            competitiveArt.gameObject.SetActive(!arcade);
            Color accent = arcade ? ArcadeAccent : CompetitiveAccent;
            rulesPlate.crest = accent;
            rulesPlate.SetVerticesDirty();
            rulesHeading.text = arcade ? "آرکید" : "رقابتی";
            rulesHeading.color = accent;
            ModeRules.text = arcade ? "تاس آغاز برای سهمیهٔ بمب" : "بدون تاس و بمب";
            objective.text = $"{PersianDigits(config.initialWalls)} دیوار برای هر نفر • مقصد لبهٔ مقابل\nهر نوبت یک حرکت یا یک دیوار";
            SetSide(0, firstCharacter);
            SetSide(1, secondCharacter);
            for (int i = 0; i < timeOptions.Length; i++)
            {
                UiKit.Select(timeChoices[i], timeOptions[i] == secondsPerPlayer);
                UiKit.Select(starterChoices[i], starting == (i == 2 ? -1 : i));
            }
        }

        private void BuildSide(Transform parent, int side, float x0, float x1, string role, Color crest)
        {
            var plate = Plate(parent, "Side" + side, x0, 0, x1, 1, crest, ModePlateGraphic.Face.Panel);
            portraits[side] = UiKit.Portrait(plate, "SidePortrait" + side, null, .046f, .09f, .438f, .92f);
            Display(plate, "Role", role, .45f, .47f, .927f, .92f, 36, crest);
            names[side] = Display(plate, "SideName" + side, "", .449f, .10f, .927f, .475f, 30, Pale, bold: false);
        }

        private void SetSide(int side, int character)
        {
            portraits[side].sprite = catalog.characters[character].portrait;
            names[side].text = catalog.characters[character].displayName;
        }
    }
}
