using System;
using System.Collections;
using System.Linq;
using EscapeWay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class CampaignMenu
    {
        private int lastRevealedStage;

        private void ShowStages()
        {
            var definition = catalog.campaign.Stage(stage);
            var profile = session.Campaign.Profile;
            var saved = session.Campaign.ActiveMatch()?.config;
            int savedStage = saved?.campaign?.number ?? 0;
            var levels = StagesForMap(map);
            string progress = savedStage > 0
                ? $"مرحلهٔ {savedStage} ذخیره شده است"
                : $"{levels.Count(level => profile.completed[level.number - 1])} از {levels.Length} مرحله تکمیل شده";
            var root = Show(Screen.Stages, "CampaignStages", CampaignText.Environment(definition), progress);
            var background = root.Find("Environment/Artwork").GetComponent<RawImage>();
            PortalTheme.SetPicture(background, CampaignArtwork.World(definition.environment));
            background.color = new Color(.53f, .60f, .65f);

            var accent = CampaignArtwork.Accent(definition.environment);
            var journey = UiKit.Rect(root, "StageJourney", .045f, .50f, .955f, .826f);
            BuildRoute(journey, savedStage);
            var pair = UiKit.Rect(journey, "Destinations", 0, 0, 1, .775f);
            var route = UiKit.Rect(pair, "StagePath", 0, .005f, 1, .225f)
                .gameObject.AddComponent<CampaignStageRoute>();
            route.raycastTarget = false;
            route.color = accent;
            route.destinationOpen = profile.IsUnlocked(levels[1].number);

            var cards = new (Button button, TMP_Text caption, RectTransform badge)[levels.Length];
            var timeButtons = new Button[Times.Length];
            var detail = UiKit.PanelAt(root, "StageRules", .055f, .25f, .945f, .492f,
                new Color(.028f, .093f, .135f, .97f));
            UiKit.Accent(detail, accent);
            var paintDetails = BuildStageRules(detail.transform, accent);

            var timeBar = UiKit.Rect(root, "StageClock", .055f, .163f, .945f, .241f);
            var timeHeading = StageLabel(timeBar, "TimeHeading", "", 0, .58f, 1, 1, 34, UiKit.Gold);

            void Refresh()
            {
                for (int i = 0; i < cards.Length; i++)
                {
                    var level = levels[i];
                    bool selected = level.number == stage;
                    UiKit.Select(cards[i].button, selected);
                    cards[i].caption.text = selected ? $"انتخاب‌شده • {CampaignText.Goal(level)}" : CampaignText.Goal(level);
                    cards[i].caption.color = selected ? accent : PortalTheme.Mist;
                }
                foreach (var node in journey.Find("CampaignRoute").GetComponentsInChildren<Button>())
                    node.GetComponent<ButtonVisualState>().SetRole(node.name == "Route" + stage
                        ? ButtonVisualState.Role.Primary : ButtonVisualState.Role.Secondary);
                route.selected = Array.FindIndex(levels, level => level.number == stage);
                route.SetVerticesDirty();
                paintDetails(stage == savedStage ? saved.campaign : catalog.campaign.Stage(stage));
                timeHeading.text = savedStage > 0 ? $"زمان کلِ مرحلهٔ ذخیره‌شدهٔ {savedStage}" : "زمان کل • نصف برای هر طرف";
                for (int i = 0; i < timeButtons.Length; i++)
                    UiKit.Select(timeButtons[i], Times[i] == (savedStage > 0 ? saved.totalSeconds : seconds));
            }

            for (int i = 0; i < levels.Length; i++)
            {
                var level = levels[i];
                int number = level.number;
                bool unlocked = profile.IsUnlocked(number);
                var state = number == savedStage ? CampaignStageEmblem.Kind.Saved :
                    profile.completed[number - 1] ? CampaignStageEmblem.Kind.Completed :
                    number == newlyOpened && unlocked ? CampaignStageEmblem.Kind.New :
                    unlocked ? CampaignStageEmblem.Kind.Ready : CampaignStageEmblem.Kind.Locked;
                cards[i] = BuildStageCard(pair, level, state, i == 0, accent);
                cards[i].button.interactable = unlocked && (savedStage == 0 || number == savedStage);
                cards[i].button.onClick.AddListener(() =>
                {
                    SelectStage(number);
                    Refresh();
                });
                if (state == CampaignStageEmblem.Kind.New && lastRevealedStage != number)
                {
                    lastRevealedStage = number;
                    StartCoroutine(RevealStageBadge(cards[i].badge));
                }
            }
            for (int i = 0; i < timeButtons.Length; i++)
            {
                int time = Times[i];
                float x = (timeButtons.Length - 1 - i) / (float)timeButtons.Length;
                var button = UiKit.ButtonAt(timeBar, "StageTime" + i, $"{time / 60} دقیقه",
                    x + .008f, 0, x + .325f, .57f, false, 33);
                button.interactable = savedStage == 0;
                button.onClick.AddListener(() => { seconds = time; Refresh(); });
                timeButtons[i] = button;
            }

            var actions = UiKit.Rect(root, "StageActions", .055f, .086f, .945f, .154f);
            if (savedStage > 0)
            {
                var resume = UiKit.ButtonAt(actions, "Resume", $"ادامهٔ مرحلهٔ {savedStage}", .39f, 0, 1, 1, true, 37);
                resume.onClick.AddListener(() =>
                {
                    if (GetComponentInChildren<MatchLoading>() != null) return;
                    if (session.ResumeCampaign()) MatchLoading.Open(transform, catalog);
                    else UiKit.Notice(root, "ادامهٔ مرحله", "ذخیرهٔ مرحله باز نشد.", "بازگشت", null);
                });
                UiKit.ButtonAt(actions, "Abandon", $"ترک مرحلهٔ {savedStage}", 0, 0, .36f, 1, false, 31).onClick.AddListener(() =>
                    Confirm("ترک مرحله؟", "مرحله بسته می‌شود و پاداشی ندارد.", "ترک مرحله", () =>
                    {
                        if (session.AbandonCampaign()) ShowStages();
                        else UiKit.Notice(root, "ذخیرهٔ مرحله", "دوباره تلاش کنید.", "بازگشت", null);
                    }));
            }
            else
                UiKit.ButtonAt(actions, "Characters", "انتخاب شخصیت", 0, 0, 1, 1, true, 37)
                    .onClick.AddListener(ShowCharacters);

            var footer = UiKit.Rect(root, "StageNavigation", .055f, .015f, .945f, .076f);
            AddBack(footer, 0, .226f, 0, 1);
            UiKit.ButtonAt(footer, "StageGuide", "راهنما", .239f, 0, .476f, 1, false, 30)
                .onClick.AddListener(() =>
                {
                    if (confirmation != null) return;
                    var current = catalog.campaign.Stage(stage);
                    confirmation = UiKit.Notice(root, "راهنمای مرحله", CampaignText.Stage(current, seconds),
                        "فهمیدم", () => confirmation = null);
                });
            UiKit.ButtonAt(footer, "Shop", "فروشگاه", .489f, 0, openSettings == null ? 1 : .723f, 1, false, 30)
                .onClick.AddListener(() => ShowShopFrom(ShowStages));
            AddSettings(footer, "StageSettings", .736f, 0, 1, 1, 30);

            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.Place(journey, .045f, wide ? .22f : .50f, wide ? .584f : .955f, .826f);
                PortalTheme.Place(detail, wide ? .618f : .055f, wide ? .329f : .25f, .945f, wide ? .826f : .492f);
                PortalTheme.Place(timeBar, wide ? .618f : .055f, wide ? .225f : .163f, .945f, wide ? .313f : .241f);
                PortalTheme.Place(actions, wide ? .618f : .055f, wide ? .117f : .086f, .945f, wide ? .209f : .154f);
                PortalTheme.Place(footer, .055f, wide ? .088f : .015f, wide ? .574f : .945f, wide ? .178f : .076f);
            });
            Refresh();
        }

        private void BuildRoute(RectTransform journey, int savedStage)
        {
            var profile = session.Campaign.Profile;
            int current = savedStage > 0 ? savedStage : Array.FindIndex(profile.completed, done => !done) + 1;
            var strip = UiKit.Rect(journey, "CampaignRoute", 0, .79f, 1, 1);
            const float width = 1f / CampaignRules.StageCount;
            for (int number = 1; number <= CampaignRules.StageCount; number++)
            {
                int target = number;
                float x = 1 - number * width;
                bool unlocked = profile.IsUnlocked(number);
                bool complete = profile.completed[number - 1];
                if (number > 1)
                    UiKit.PanelAt(strip, "Link", x + .87f * width, .46f, x + 1.13f * width, .54f,
                        unlocked ? UiKit.Cyan : UiKit.Muted, false).raycastTarget = false;
                var node = UiKit.ButtonAt(strip, "Route" + number, number.ToString(),
                    x + .045f * width, .08f, x + .955f * width, .93f, number == stage, 30);
                node.interactable = unlocked && (savedStage == 0 || number == savedStage);
                var label = node.GetComponentInChildren<TMP_Text>();
                label.margin = Vector4.zero;
                label.color = !unlocked ? UiKit.Muted : number == current ? UiKit.Gold : complete ? UiKit.Cyan : Color.white;
                if (number == current || complete)
                {
                    var mark = UiKit.Rect(node.transform, "Progress", .31f, .03f, .69f, .24f)
                        .gameObject.AddComponent<CampaignStageEmblem>();
                    mark.kind = number == current ? CampaignStageEmblem.Kind.New : CampaignStageEmblem.Kind.Completed;
                    mark.color = label.color;
                    mark.raycastTarget = false;
                }
                node.onClick.AddListener(() =>
                {
                    if (savedStage > 0 || !profile.IsUnlocked(target) || stage == target) return;
                    SelectStage(target);
                    map = (int)catalog.campaign.Stage(target).environment;
                    ShowStages();
                });
            }
        }

        private static (Button button, TMP_Text caption, RectTransform badge) BuildStageCard(
            Transform parent, CampaignStage level, CampaignStageEmblem.Kind state, bool first, Color accent)
        {
            float left = first ? .524f : .012f;
            var card = UiKit.ButtonAt(parent, "Stage" + level.number, $"مرحلهٔ {level.number}",
                left, .188f, left + .464f, 1, false, 46);
            var heading = card.transform.Find("Label").GetComponent<TMP_Text>();
            PortalTheme.Place(heading, .04f, .126f, .96f, .296f);
            heading.fontStyle = FontStyles.Bold;
            var picture = PortalTheme.Picture(card.transform, "StageArtwork",
                CampaignArtwork.Stage(level),
                .027f, .318f, .973f, .966f);
            PortalTheme.Shade(card.transform, "ArtworkShade", .315f, .505f, new Color(.018f, .057f, .080f, .86f),
                Color.clear, .028f, .972f);
            if (state == CampaignStageEmblem.Kind.Locked)
                picture.color = new Color(.72f, .75f, .78f);
            StageLabel(card.transform, "StagePlace", CampaignText.Place(level), .058f, .329f, .94f, .464f,
                31, PortalTheme.Mist).alignment = GameLanguage.ReadingMidline;

            string label;
            Color ink;
            switch (state)
            {
                case CampaignStageEmblem.Kind.Locked:
                    label = $"قفل تا برد مرحلهٔ {level.number - 1}"; ink = new Color(1f, .79f, .55f); break;
                case CampaignStageEmblem.Kind.Saved:
                    label = "ذخیره‌شده"; ink = new Color(.54f, .86f, 1f); break;
                case CampaignStageEmblem.Kind.Completed:
                    label = "تکمیل‌شده"; ink = new Color(.64f, 1f, .74f); break;
                case CampaignStageEmblem.Kind.New:
                    label = "تازه باز شده"; ink = UiKit.Gold; break;
                default:
                    label = "آمادهٔ بازی"; ink = accent; break;
            }
            var badge = UiKit.PanelAt(card.transform, "StatePlaque", .05f, .776f, .95f, .933f,
                new Color(.026f, .084f, .123f, .94f), false);
            badge.raycastTarget = false;
            var emblem = UiKit.Rect(badge.transform, "StageStateIcon", .815f, .125f, .96f, .875f)
                .gameObject.AddComponent<CampaignStageEmblem>();
            emblem.kind = state;
            emblem.color = ink;
            emblem.raycastTarget = false;
            StageLabel(badge.transform, "StageState", label, .018f, .02f, .815f, .98f, 32, ink, true);
            var caption = StageLabel(card.transform, "SelectedStage", "", .025f, .024f, .975f, .136f,
                29, PortalTheme.Mist);
            return (card, caption, badge.rectTransform);
        }

        private Action<CampaignStage> BuildStageRules(Transform parent, Color accent)
        {
            var goal = UiKit.PanelAt(parent, "GoalTile", .506f, .638f, .968f, .94f,
                new Color(.049f, .157f, .207f, .86f), false);
            goal.raycastTarget = false;
            var board = UiKit.Rect(goal.transform, "GoalDiagram", .055f, .08f, .32f, .92f)
                .gameObject.AddComponent<CampaignGoalDiagram>();
            board.color = accent;
            board.raycastTarget = false;
            StageLabel(goal.transform, "GoalHeading", "مقصد مرحله", .34f, .49f, .985f, .94f, 30, PortalTheme.Mist);
            var goalText = StageLabel(goal.transform, "Details", "", .34f, .075f, .985f, .55f, 35, accent, true);

            var wall = UiKit.PanelAt(parent, "WallTile", .032f, .638f, .49f, .94f,
                new Color(.049f, .157f, .207f, .86f), false);
            wall.raycastTarget = false;
            var wallIcon = UiKit.Portrait(wall.transform, "WallPreview", null, .025f, .07f, .355f, .93f);
            var wallText = StageLabel(wall.transform, "WallMaterial", "", .354f, .483f, .99f, .94f,
                34, UiKit.Gold, true);
            var durability = StageLabel(wall.transform, "WallHealth", "", .29f, .08f, .99f, .54f, 29, PortalTheme.Mist);

            var effectBand = UiKit.PanelAt(parent, "TerrainRule", .032f, .398f, .968f, .61f,
                new Color(.045f, .13f, .17f, .94f), false);
            effectBand.raycastTarget = false;
            var jewel = ReferenceIconGraphic.Add(effectBand.transform, "TerrainGem", ReferenceIconGraphic.Kind.Diamond,
                .912f, .29f, .966f, .71f);
            jewel.color = accent;
            var effect = StageLabel(effectBand.transform, "StageEffect", "", .027f, .06f, .904f, .94f, 33, PortalTheme.Mist);
            effect.alignment = GameLanguage.ReadingMidline;

            StageLabel(parent, "AllowedCharacters", "شخصیت‌های مجاز", .055f, .267f, .945f, .398f, 29, accent);
            var headshots = new Image[3];
            var names = new TMP_Text[3];
            for (int i = 0; i < headshots.Length; i++)
            {
                float x = .661f - i * .313f;
                var slot = UiKit.PanelAt(parent, "Cast" + i, x, .065f, x + .306f, .263f,
                    new Color(.046f, .143f, .192f, .94f), false);
                slot.raycastTarget = false;
                headshots[i] = UiKit.Portrait(slot.transform, "Portrait", null, .024f, .025f, .354f, .975f);
                names[i] = StageLabel(slot.transform, "CharacterName", "", .355f, .045f, .975f, .955f, 31, PortalTheme.Mist);
            }

            return definition =>
            {
                goalText.text = CampaignText.Goal(definition);
                board.goal = definition.goal;
                board.SetVerticesDirty();
                wallIcon.sprite = catalog.visuals.wallIcons[(int)definition.wallKind];
                wallIcon.color = Color.Lerp(Color.white, accent, .23f);
                wallText.text = CampaignText.Wall(definition);
                durability.text = $"{definition.wallHealth} سلامت • {CampaignRules.WallCount} دیوار";
                effect.text = CampaignText.Effect(definition);
                for (int i = 0; i < headshots.Length; i++)
                {
                    var character = catalog.characters[definition.characters[i]];
                    headshots[i].sprite = character.portrait;
                    names[i].text = character.displayName;
                }
            };
        }

        private static TMP_Text StageLabel(Transform parent, string name, string text, float x0, float y0,
            float x1, float y1, float size, Color color, bool bold = false)
        {
            var label = UiKit.Text(parent, name, text, x0, y0, x1, y1, size, color);
            label.enableAutoSizing = true;
            label.fontSizeMin = size - 8;
            label.fontSizeMax = size + 5;
            if (bold) label.fontStyle = FontStyles.Bold;
            return label;
        }

        private static IEnumerator RevealStageBadge(RectTransform badge)
        {
            const float duration = .6f;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (badge == null || !badge.gameObject.activeInHierarchy) yield break;
                badge.localScale = Vector3.one * (1f + .065f * Mathf.Sin(Mathf.PI * elapsed / duration));
                yield return null;
            }
            if (badge != null) badge.localScale = Vector3.one;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignStageRoute : MaskableGraphic
    {
        public bool destinationOpen;
        public int selected;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float radius = Mathf.Min(29f, rect.height * .22f);
            float y = Mathf.Lerp(rect.yMin, rect.yMax, .45f);
            var from = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, .756f), y);
            var to = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, .244f), y);
            var stone = new Color(.024f, .067f, .092f, .98f);
            var lit = Color.Lerp(color, UiKit.Cyan, .52f);
            var track = destinationOpen ? lit : new Color(.57f, .59f, .52f, .67f);
            var center = (from + to) * .5f;

            CampaignStageMesh.Line(mesh, from, to, radius * .59f, stone);
            if (destinationOpen)
                CampaignStageMesh.Line(mesh, from, to, radius * .19f, track);
            else
                for (int i = 1; i < 10; i++)
                    CampaignStageMesh.Diamond(mesh, Vector2.Lerp(from, to, i / 10f), radius * .16f, track);
            var chevron = center + Vector2.left * radius * .48f;
            CampaignStageMesh.Line(mesh, chevron, center + new Vector2(radius * .42f, radius * .64f), radius * .17f, track);
            CampaignStageMesh.Line(mesh, chevron, center + new Vector2(radius * .42f, -radius * .64f), radius * .17f, track);

            void DrawStop(Vector2 point, bool open, bool focused)
            {
                var stem = new Vector2(point.x, rect.yMax);
                CampaignStageMesh.Line(mesh, point, stem, radius * .32f, stone);
                CampaignStageMesh.Line(mesh, point, stem, radius * .095f, open ? lit : track);
                CampaignStageMesh.Diamond(mesh, point, radius * (focused ? 1.16f : .91f), stone);
                CampaignStageMesh.Diamond(mesh, point, radius * (focused ? .86f : .65f),
                    focused ? UiKit.Gold : open ? lit : track);
                CampaignStageMesh.Diamond(mesh, point + Vector2.up * radius * .10f, radius * .25f, stone);
            }

            DrawStop(from, true, selected == 0);
            DrawStop(to, destinationOpen, selected == 1);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignGoalDiagram : MaskableGraphic
    {
        public GoalRule goal;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float step = Mathf.Min(rect.width, rect.height) / 9f;
            var corner = rect.center - Vector2.one * step * 4.5f;
            var tile = new Color(.13f, .31f, .38f);
            for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
            {
                var min = corner + new Vector2(x, y) * step;
                bool destination = BoardRules.IsGoal(new Cell(x, y), 0, goal);
                CampaignStageMesh.Rectangle(mesh, min, min + Vector2.one * step * .81f, destination ? color : tile);
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignStageEmblem : MaskableGraphic
    {
        public enum Kind { Locked, Ready, Completed, Saved, New }
        public Kind kind;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float size = Mathf.Min(rect.width, rect.height);
            Vector2 Point(float x, float y) => rect.center + new Vector2(x, y) * size;
            void Stroke(Vector2 a, Vector2 b) => CampaignStageMesh.Line(mesh, a, b, size * .15f, color);
            switch (kind)
            {
                case Kind.Locked:
                    Stroke(Point(-.22f, -.06f), Point(-.22f, .29f));
                    Stroke(Point(-.22f, .29f), Point(0, .43f));
                    Stroke(Point(0, .43f), Point(.22f, .29f));
                    Stroke(Point(.22f, .29f), Point(.22f, -.06f));
                    CampaignStageMesh.Rectangle(mesh, Point(-.36f, -.37f), Point(.36f, .08f), color);
                    CampaignStageMesh.Diamond(mesh, Point(0, -.14f), size * .095f, PortalTheme.Ink);
                    break;
                case Kind.Completed:
                    Stroke(Point(-.38f, 0), Point(-.11f, -.24f));
                    Stroke(Point(-.11f, -.24f), Point(.39f, .33f));
                    break;
                case Kind.Saved:
                    CampaignStageMesh.Rectangle(mesh, Point(-.25f, -.36f), Point(.25f, .40f), color);
                    CampaignStageMesh.Triangle(mesh, Point(-.20f, -.39f), Point(.20f, -.39f), Point(0, -.15f),
                        new Color(.026f, .084f, .123f));
                    break;
                case Kind.New:
                    CampaignStageMesh.Diamond(mesh, rect.center, size * .43f, color);
                    CampaignStageMesh.Diamond(mesh, rect.center, size * .20f, new Color(1f, .93f, .69f));
                    break;
                default:
                    CampaignStageMesh.Triangle(mesh, Point(-.23f, -.37f), Point(.36f, 0), Point(-.23f, .37f), color);
                    break;
            }
        }
    }

    internal static class CampaignStageMesh
    {
        public static void Rectangle(VertexHelper mesh, Vector2 min, Vector2 max, Color color) =>
            Quad(mesh, min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y), color);

        public static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float thickness, Color color)
        {
            var offset = Vector2.Perpendicular((to - from).normalized) * (thickness * .5f);
            Quad(mesh, from + offset, from - offset, to - offset, to + offset, color);
        }

        public static void Diamond(VertexHelper mesh, Vector2 point, float radius, Color color) =>
            Quad(mesh, point + Vector2.down * radius, point + Vector2.right * radius,
                point + Vector2.up * radius, point + Vector2.left * radius, color);

        public static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
