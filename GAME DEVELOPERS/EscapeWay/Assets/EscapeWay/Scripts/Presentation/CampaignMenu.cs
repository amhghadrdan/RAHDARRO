using System;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class CampaignMenu : MonoBehaviour
    {
        private enum Screen { Maps, Stages, Characters, Shop }

        private static readonly Color[] MapColors =
        {
            new Color(.56f, 1, .60f), new Color(1, .55f, .35f), new Color(.54f, .88f, 1),
            new Color(.86f, .61f, 1), new Color(.40f, 1, .93f)
        };
        private static readonly int[] Times = { 180, 240, 300 };
        private GameSession session;
        private GameCatalog catalog;
        private GameObject panel, confirmation;
        private Action onClose, openAchievements, openSettings, returnFromShop;
        private Screen screen;
        private int stage, seconds, choice, map, newlyOpened;
        private bool shopFromPause;
        public bool IsOpen => panel != null;

        public void Open(GameSession game, GameCatalog data, Action closed, Action achievements, Action settings)
        {
            if (panel != null) return;
            session = game;
            catalog = data;
            onClose = closed;
            openAchievements = achievements;
            openSettings = settings;
            seconds = 240;
            choice = -1;
            var profile = session.Campaign.Profile;
            int selected = session.CampaignStageToSelect;
            session.CampaignStageToSelect = 0;
            newlyOpened = selected > 0 && profile.lastReward.nextStage == selected ? selected : 0;
            int savedStage = session.Campaign.ActiveMatch()?.config.campaign?.number ?? 0;
            if (selected == 0 && savedStage > 0) selected = savedStage;
            stage = profile.IsUnlocked(selected) ? selected : 1;
            while (selected == 0 && profile.IsUnlocked(stage + 1)) stage++;
            map = (int)catalog.campaign.Stage(stage).environment;
            if (selected > 0) ShowStages();
            else ShowMaps();
        }

        private CampaignStage[] StagesForMap(int environment) => catalog.campaign.stages
            .Where(item => (int)item.environment == environment).ToArray();

        private RectTransform Show(Screen next, string name, string title, string subtitle = "", string background = "Home")
        {
            RemovePanel();
            screen = next;
            UiKit.Catalog = catalog;
            var root = UiKit.ScreenPanel(transform, name, title, subtitle, background);
            panel = root.gameObject;
            return root;
        }

        private void ShowMaps()
        {
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Maps, "CampaignMaps", "دروازه‌های کمپین", $"پنج محیط • {profile.coins} سکه");
            var backdrop = root.Find("Environment/Artwork").GetComponent<RawImage>();
            var left = PortalTheme.Picture(root, "PreviousWorld", null, .02f, .419f, .217f, .697f);
            var right = PortalTheme.Picture(root, "NextWorld", null, .783f, .419f, .98f, .697f);
            var card = UiKit.PanelAt(root, "MapCard", .132f, .285f, .868f, .805f, PortalTheme.Ink);
            var art = PortalTheme.Picture(card.transform, "EnvironmentArt", null, .026f, .325f, .974f, .966f);
            var particles = UiKit.Rect(art.transform.parent, "Weather", 0, 0, 1, 1).gameObject.AddComponent<WorldMotes>();
            particles.raycastTarget = false;
            PortalTheme.Shade(card.transform, "ArtShade", .325f, .515f, new Color(.012f, .053f, .088f, .58f), Color.clear, .026f, .974f);
            var title = UiKit.Text(card.transform, "Environment", "", .05f, .20f, .95f, .33f, 55, UiKit.Gold);
            title.fontStyle = FontStyles.Bold;
            var status = UiKit.Text(card.transform, "MapState", "", .04f, .103f, .96f, .204f, 30, PortalTheme.Mist);
            var goal = UiKit.Text(card.transform, "StageRange", "", .04f, .022f, .96f, .105f, 26, PortalTheme.Mist);
            goal.enableAutoSizing = true; goal.fontSizeMin = 20; goal.fontSizeMax = 26;
            var tabs = new Button[MapColors.Length];
            var open = UiKit.ButtonAt(root, "ViewStages", "دیدن مرحله‌ها", .13f, .096f, .87f, .174f, true, 37);
            open.onClick.AddListener(OpenStages);
            void Paint(int direction)
            {
                var stages = StagesForMap(map);
                bool unlocked = profile.IsUnlocked(stages[0].number);
                var selectedArt = PortalTheme.World(stages[0].environment);
                PortalTheme.SetPicture(backdrop, selectedArt);
                backdrop.color = new Color(.48f, .61f, .66f);
                PortalTheme.SetPicture(left, PortalTheme.World((CampaignEnvironment)WrapMap(map - 1)));
                PortalTheme.SetPicture(right, PortalTheme.World((CampaignEnvironment)WrapMap(map + 1)));
                left.color = right.color = new Color(.61f, .69f, .74f);
                PortalTheme.SetPicture(art, selectedArt);
                art.color = unlocked ? Color.white : new Color(.72f, .76f, .84f);
                particles.world = map;
                particles.color = MapColors[map];
                UiKit.Accent(card, MapColors[map]);
                title.text = CampaignText.Environment(stages[0]);
                title.color = MapColors[map];
                status.text = unlocked
                    ? $"{stages.Count(item => profile.completed[item.number - 1])} از {stages.Length} مرحله تکمیل شده"
                    : $"قفل • مرحلهٔ {stages[0].number - 1} را کامل کنید";
                status.color = unlocked ? PortalTheme.Mist : UiKit.Gold;
                string destinations = string.Join(" یا ", stages.Select(CampaignText.Goal).Distinct());
                goal.text = $"مرحله‌های {stages[0].number} و {stages[stages.Length - 1].number} • مقصد: {destinations}";
                open.interactable = unlocked;
                for (int i = 0; i < tabs.Length; i++) UiKit.Select(tabs[i], i == map);
                if (direction != 0) PortalTheme.Slide(card.rectTransform, -direction);
            }

            void Browse(int direction) { map = WrapMap(map + direction); Paint(direction); }
            PortalTheme.SwipeSurface(root, "SwipeWorlds", Browse, .155f, .295f, .845f, .805f);
            CharacterPicker.Arrow(root, "MapLeft", .012f, .139f, 180, () => Browse(-1));
            CharacterPicker.Arrow(root, "MapRight", .861f, .988f, 0, () => Browse(1));
            for (int i = 0; i < tabs.Length; i++)
            {
                int id = i;
                float x = .034f + id * .188f;
                var first = StagesForMap(id)[0];
                var tab = UiKit.ButtonAt(root, "Map" + id, CampaignText.Environment(first),
                    x, .193f, x + .181f, .268f, false, 27);
                var pin = ReferenceIconGraphic.Add(tab.transform, "WorldGem", ReferenceIconGraphic.Kind.Diamond, .39f, .69f, .61f, .96f);
                PortalTheme.Place(tab.GetComponentInChildren<TMP_Text>(), .012f, .04f, .988f, .76f);
                pin.color = profile.IsUnlocked(first.number) ? MapColors[id] : UiKit.Muted;
                tab.onClick.AddListener(() =>
                {
                    if (id == map) return;
                    int direction = id.CompareTo(map);
                    map = id;
                    Paint(direction);
                });
                tabs[i] = tab;
            }
            AddBack(root, .048f, .27f, .022f, .082f);
            UiKit.ButtonAt(root, "MapBalance", "فروشگاه", .283f, .022f, .50f, .082f, false, 26)
                .onClick.AddListener(() => ShowShopFrom(ShowMaps));
            UiKit.ButtonAt(root, "MapAchievements", "دستاوردها", .513f, .022f, .733f, .082f, false, 26)
                .onClick.AddListener(() => openAchievements?.Invoke());
            UiKit.ButtonAt(root, "MapSettings", "تنظیمات", .746f, .022f, .952f, .082f, false, 26)
                .onClick.AddListener(() => openSettings?.Invoke());
            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.Place(card, wide ? .216f : .132f, .285f, wide ? .784f : .868f, .805f);
                PortalTheme.Place(left.transform.parent, wide ? .079f : .02f, .405f, wide ? .284f : .217f, .717f);
                PortalTheme.Place(right.transform.parent, wide ? .716f : .783f, .405f, wide ? .921f : .98f, .717f);
            });
            Paint(0);
        }

        private static int WrapMap(int index) => (index + MapColors.Length) % MapColors.Length;

        private void OpenStages()
        {
            var levels = StagesForMap(map);
            var unlocked = levels.LastOrDefault(item => session.Campaign.Profile.IsUnlocked(item.number));
            if (unlocked == null) return;
            if (!levels.Any(item => item.number == stage)) stage = unlocked.number;
            ShowStages();
        }

        private bool HasActiveMatch => !string.IsNullOrEmpty(session.Campaign.Profile.activeMatch);

        private void ShowStages()
        {
            var definition = catalog.campaign.Stage(stage);
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Stages, "CampaignStages", CampaignText.Environment(definition),
                HasActiveMatch ? "یک مرحلهٔ ذخیره‌شده دارید" : "مسیر کمپین");
            var world = PortalTheme.World(definition.environment);
            var background = root.Find("Environment/Artwork").GetComponent<RawImage>();
            PortalTheme.SetPicture(background, world);
            background.color = new Color(.72f, .78f, .85f);
            int saved = session.Campaign.ActiveMatch()?.config.campaign?.number ?? 0;
            Color accent = MapColors[map];
            var stages = StagesForMap(map);
            for (int i = 0; i < stages.Length; i++)
            {
                int number = stages[i].number;
                bool unlocked = profile.IsUnlocked(number);
                float x = i == 0 ? .058f : .51f;
                string state = number == saved ? "ذخیره‌شده" : number == newlyOpened ? "تازه باز شده" :
                    profile.completed[number - 1] ? "تکمیل‌شده" : unlocked ? "آمادهٔ بازی" : $"قفل تا برد مرحلهٔ {number - 1}";
                var card = UiKit.ButtonAt(root, "Stage" + number, $"مرحلهٔ {number}", x, .576f, x + .432f, .818f, false, 35);
                var header = card.GetComponentInChildren<TMP_Text>();
                PortalTheme.Place(header, .045f, .255f, .955f, .47f);
                header.fontStyle = FontStyles.Bold;
                var picture = PortalTheme.Picture(card.transform, "StageArtwork", world, .04f, .485f, .96f, .948f);
                if (!unlocked) picture.color = new Color(.54f, .62f, .68f);
                if (i == 1) picture.uvRect = new Rect(.20f, .16f, .80f, .80f);
                var stateLabel = UiKit.Text(card.transform, "StageState", state, .035f, .035f, .965f, .246f, 27,
                    unlocked ? accent : UiKit.Gold);
                stateLabel.enableAutoSizing = true; stateLabel.fontSizeMin = 18; stateLabel.fontSizeMax = 27;
                card.interactable = unlocked;
                UiKit.Select(card, number == stage);
                card.onClick.AddListener(() => { stage = number; ShowStages(); });
            }
            var detail = UiKit.PanelAt(root, "StageRules", .06f, .335f, .94f, .554f, PortalTheme.Ink);
            UiKit.Accent(detail, accent);
            var icon = UiKit.Portrait(detail.transform, "WallPreview", catalog.visuals.wallIcons[(int)definition.wallKind], .065f, .25f, .245f, .83f);
            icon.color = Color.Lerp(Color.white, accent, .45f);
            var text = UiKit.Text(detail.transform, "Details",
                $"{CampaignText.Difficulty(definition)} • مقصد {CampaignText.Goal(definition)}\n" +
                $"{CampaignText.Wall(definition)} • {definition.wallHealth} سلامت • {CampaignRules.WallCount} دیوار\n" +
                CampaignText.Effect(definition), .255f, .29f, .966f, .92f, 30);
            text.alignment = TextAlignmentOptions.MidlineRight;
            text.enableAutoSizing = true; text.fontSizeMin = 21; text.fontSizeMax = 30;
            string characters = string.Join("، ", definition.characters.Select(id => catalog.characters[id].displayName));
            var cast = UiKit.Text(detail.transform, "AllowedCharacters", characters, .055f, .053f, .945f, .265f, 25, PortalTheme.Mist);
            cast.enableAutoSizing = true; cast.fontSizeMin = 20; cast.fontSizeMax = 25;
            UiKit.Text(root, "TimeHeading", "زمان کل مرحله • نصف برای هر طرف", .06f, .273f, .94f, .323f, 28, UiKit.Gold);
            for (int i = 0; i < Times.Length; i++)
            {
                int time = Times[i];
                float x = .06f + i * .296f;
                var button = UiKit.ButtonAt(root, "StageTime" + i, $"{time / 60} دقیقه", x, .207f, x + .287f, .266f, false, 27);
                UiKit.Select(button, time == seconds);
                button.interactable = !HasActiveMatch;
                button.onClick.AddListener(() => { seconds = time; ShowStages(); });
            }
            if (HasActiveMatch)
            {
                UiKit.ButtonAt(root, "Resume", "ادامهٔ مرحله", .47f, .122f, .94f, .189f, true, 31).onClick.AddListener(() =>
                {
                    if (session.ResumeCampaign()) MatchLoading.Open(transform, catalog);
                    else UiKit.Notice(root, "ادامهٔ مرحله", "ذخیرهٔ مرحله باز نشد.", "بازگشت", null);
                });
                UiKit.ButtonAt(root, "Abandon", "ترک مرحله", .06f, .122f, .438f, .189f, false, 30).onClick.AddListener(() =>
                    Confirm("ترک مرحله؟", "مرحله بسته می‌شود و پاداشی ندارد.", "ترک مرحله", () =>
                    {
                        if (session.AbandonCampaign()) ShowStages();
                        else UiKit.Notice(root, "ذخیرهٔ مرحله", "دوباره تلاش کنید.", "بازگشت", null);
                    }));
            }
            else
                UiKit.ButtonAt(root, "Characters", "انتخاب شخصیت", .06f, .122f, .94f, .189f, true, 31).onClick.AddListener(ShowCharacters);
            AddBack(root, .06f, .48f, .029f, .096f);
            UiKit.ButtonAt(root, "Shop", "فروشگاه", .52f, .029f, .94f, .096f, false, 27)
                .onClick.AddListener(() => ShowShopFrom(ShowStages));
        }

        private void ShowCharacters()
        {
            var definition = catalog.campaign.Stage(stage);
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Characters, "CampaignCharacterSelection", "انتخاب شخصیت مرحله", "مهندس", "Characters");
            if (Array.IndexOf(definition.characters, choice) < 0) choice = definition.characters[0];
            var picker = new CharacterPicker(root, catalog, "Choice", id => choice = id,
                id => Array.IndexOf(definition.characters, id) >= 0, id =>
                {
                    int xp = profile.experience[id], tier = CampaignRules.Tier(xp);
                    return tier == 3 ? $"سطح {tier} • {xp} تجربه" :
                        $"سطح {tier} • {xp} از {CampaignRules.ExperienceForTier(tier + 1)} تجربه برای ارتقا";
                });
            picker.Show(choice, "انتخاب شخصیت مرحله");
            UiKit.Text(root, "StageContext", $"{CampaignText.Environment(definition)} • مرحلهٔ {stage} • {seconds / 60} دقیقه زمان کل",
                .06f, .122f, .94f, .18f, 25, PortalTheme.Mist);
            AddBack(root, .06f, .35f, .035f, .108f);
            UiKit.ButtonAt(root, "Start", "شروع مرحله", .39f, .035f, .94f, .108f, true, 32).onClick.AddListener(() =>
            {
                if (session.StartCampaign(stage, choice, seconds)) MatchLoading.Open(transform, catalog);
                else Confirm("شروع مرحله ممکن نشد", "مرحلهٔ ذخیره‌شده یا شرایط باز شدن مرحله را بررسی کنید.", "بازگشت", () => {});
            });
        }

        public void OpenShop(GameSession game, GameCatalog data, Action closed, bool fromPause = false)
        {
            if (panel != null) return;
            session = game;
            catalog = data;
            onClose = closed;
            shopFromPause = fromPause;
            ShowShopFrom(Close);
        }

        private void ShowShopFrom(Action back)
        {
            returnFromShop = back;
            ShowShop();
        }

        private void ShowShop(string confirmationText = "")
        {
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Shop, "CampaignShop", "فروشگاه", $"موجودی: {profile.coins} سکه", "Shop");
            string message = shopFromPause ? "آیتم خریداری‌شده با شروع یک مرحلهٔ تازه در دسترس است." : confirmationText;
            if (shopFromPause && confirmationText.Length > 0) message = confirmationText + "\n" + message;
            var purchase = UiKit.Text(root, "PurchaseStatus", message, .055f, .775f, .945f, .841f, 28, PortalTheme.Mist);
            purchase.enableAutoSizing = true; purchase.fontSizeMin = 20; purchase.fontSizeMax = 28;
            var cards = new Button[CampaignRules.StockSize];
            for (int i = 0; i < CampaignRules.StockSize; i++)
            {
                int sku = CampaignRules.ShopSku(i);
                int price = CampaignRules.Price(sku);
                float x = i % 2 == 0 ? .509f : .042f;
                float y = .629f - i / 2 * .131f;
                string unavailable = profile.stock[sku] >= CampaignRules.StockLimit ? "ظرفیت پر است" :
                    profile.coins < price ? "سکه کافی نیست" : "خرید";
                var card = UiKit.ButtonAt(root, "Product" + sku, CampaignText.Product(sku),
                    x, y, x + .449f, y + .123f, false, 28);
                cards[i] = card;
                var title = card.GetComponentInChildren<TMP_Text>();
                PortalTheme.Place(title, .295f, .731f, .977f, .98f);
                title.color = sku < CampaignRules.BombTypes ? UiKit.Gold : UiKit.Cyan;
                if (sku < CampaignRules.BombTypes)
                    UiKit.Portrait(card.transform, "ProductIcon", catalog.visuals.bombIcons[sku], .03f, .134f, .31f, .936f);
                else PortalTheme.Picture(card.transform, "ProductIcon", PortalTheme.Item((CampaignItem)sku), .026f, .134f, .31f, .936f, false);
                var effect = UiKit.Text(card.transform, "Effect", CampaignText.ProductEffect(sku), .30f, .356f, .976f, .74f, 22, PortalTheme.Mist);
                effect.enableAutoSizing = true; effect.fontSizeMin = 17; effect.fontSizeMax = 21;
                UiKit.Text(card.transform, "Stock", $"{price} سکه • موجودی: {profile.stock[sku]}", .27f, .172f, .98f, .36f, 20);
                UiKit.Text(card.transform, "PurchaseAction", unavailable, .255f, .02f, .985f, .177f, 21,
                    unavailable == "خرید" ? UiKit.Cyan : new Color(1f, .78f, .56f));
                card.interactable = unavailable == "خرید";
                card.onClick.AddListener(() =>
                    Confirm(CampaignText.Product(sku), $"{CampaignText.ProductEffect(sku)}\n{price} سکه", "خرید", () =>
                    {
                        bool bought = session.Campaign.Buy(sku);
                        ShowShop(bought ? $"{CampaignText.Product(sku)} به موجودی اضافه شد." : "خرید انجام نشد.");
                    }));
            }
            PortalTheme.Responsive(root, wide =>
            {
                for (int i = 0; i < cards.Length; i++)
                {
                    if (!wide)
                    {
                        float y = .629f - i / 2 * .131f;
                        float x = i % 2 == 0 ? .509f : .042f;
                        PortalTheme.Place(cards[i], x, y, x + .449f, y + .123f);
                        continue;
                    }
                    bool bomb = i < CampaignRules.BombTypes;
                    int slot = bomb ? i : i - CampaignRules.BombTypes;
                    int columns = bomb ? 3 : 2;
                    float left = bomb ? .042f : .602f;
                    float column = bomb ? .181f : .182f;
                    float x0 = left + slot % columns * column;
                    float bottom = .474f - slot / columns * .304f;
                    PortalTheme.Place(cards[i], x0, bottom, x0 + column - .007f, bottom + .274f);
                }
            });
            AddBack(root, .05f, .95f, .025f, .083f);
        }

        private void AddBack(Transform root, float x0, float x1, float y0, float y1) =>
            UiKit.ButtonAt(root, "Back", "بازگشت", x0, y0, x1, y1, false, 28).onClick.AddListener(Back);

        private void Confirm(string title, string message, string yes, Action accept) =>
            confirmation = UiKit.Modal(panel.transform, title, message, yes, () => { confirmation = null; accept(); },
                "بازگشت", () => confirmation = null);

        public void Back()
        {
            if (confirmation != null)
            {
                Destroy(confirmation);
                confirmation = null;
                return;
            }
            if (panel == null || GetComponentInChildren<MatchLoading>() != null) return;
            switch (screen)
            {
                case Screen.Shop: returnFromShop?.Invoke(); break;
                case Screen.Characters: ShowStages(); break;
                case Screen.Stages: ShowMaps(); break;
                default: Close(); break;
            }
        }

        private void RemovePanel()
        {
            if (panel == null) return;
            panel.SetActive(false);
            Destroy(panel);
            panel = null;
        }

        private void Close()
        {
            RemovePanel();
            shopFromPause = false;
            onClose?.Invoke();
        }
    }
}
