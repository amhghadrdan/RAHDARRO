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

        private static readonly Rect[] MapArt =
        {
            new Rect(.084f, .373f, .133f, .204f), new Rect(.263f, .375f, .126f, .219f),
            new Rect(.447f, .382f, .137f, .227f), new Rect(.635f, .381f, .127f, .209f),
            new Rect(.803f, .380f, .112f, .198f)
        };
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
        private int stage, seconds, choice, map;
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
            stage = profile.IsUnlocked(selected) ? selected : 1;
            while (selected == 0 && profile.IsUnlocked(stage + 1)) stage++;
            map = (int)catalog.campaign.Stage(stage).environment;
            if (selected > 0) ShowStages();
            else ShowMaps();
        }

        private CampaignStage[] StagesForMap(int environment) => catalog.campaign.stages
            .Where(item => (int)item.environment == environment).ToArray();

        private RectTransform Show(Screen next, string name, string title, string subtitle = "")
        {
            RemovePanel();
            screen = next;
            UiKit.Catalog = catalog;
            var root = UiKit.ScreenPanel(transform, name, title, subtitle);
            panel = root.gameObject;
            return root;
        }

        private void ShowMaps()
        {
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Maps, "CampaignMaps", "انتخاب محیط", $"کمپین • {profile.coins} سکه");
            var stages = StagesForMap(map);
            bool unlocked = profile.IsUnlocked(stages[0].number);
            var card = UiKit.PanelAt(root, "MapCard", .166f, .25f, .834f, .795f, UiKit.Panel);
            UiKit.Accent(card, unlocked ? MapColors[map] : UiKit.Muted);
            var art = UiKit.ArtCrop(card.transform, "EnvironmentArt", catalog.mapArt, MapArt[map], .033f, .33f, .967f, .965f);
            if (!unlocked) art.color = new Color(.46f, .51f, .65f);
            UiKit.Text(card.transform, "Environment", CampaignText.Environment(stages[0]), .03f, .22f, .97f, .33f, 42,
                unlocked ? MapColors[map] : UiKit.Muted);
            string state = unlocked
                ? $"{stages.Count(item => profile.completed[item.number - 1])} از {stages.Length} مرحله تکمیل شده"
                : $"قفل • مرحلهٔ {stages[0].number - 1} را کامل کنید";
            UiKit.Text(card.transform, "MapState", state, .03f, .10f, .97f, .21f, 27, unlocked ? UiKit.Cyan : UiKit.Gold);
            UiKit.Text(card.transform, "StageRange", $"مرحله‌های {stages[0].number} تا {stages[stages.Length - 1].number}",
                .03f, .024f, .97f, .106f, 23, UiKit.Muted);

            CharacterPicker.Arrow(root, "MapLeft", .014f, .151f, 180, () => BrowseMap(-1));
            CharacterPicker.Arrow(root, "MapRight", .849f, .986f, 0, () => BrowseMap(1));
            for (int i = 0; i < MapArt.Length; i++)
            {
                int id = i;
                float x = .05f + id * .181f;
                var first = StagesForMap(id)[0];
                var tab = UiKit.ButtonAt(root, "Map" + id, CampaignText.Environment(first),
                    x, .178f, x + .176f, .234f, false, 24);
                UiKit.Select(tab, id == map);
                if (!profile.IsUnlocked(first.number))
                    tab.GetComponentInChildren<TMP_Text>().color = UiKit.Muted;
                tab.onClick.AddListener(() => SelectMap(id));
            }

            var open = UiKit.ButtonAt(root, "ViewStages", "دیدن مرحله‌ها", .05f, .095f, .95f, .16f, true, 34);
            open.interactable = unlocked;
            open.onClick.AddListener(() => SelectMap(map));
            AddBack(root, .05f, .285f, .025f, .081f);
            UiKit.ButtonAt(root, "MapBalance", "فروشگاه", .297f, .025f, .52f, .081f, false, 24)
                .onClick.AddListener(() => ShowShopFrom(ShowMaps));
            UiKit.ButtonAt(root, "MapAchievements", "دستاوردها", .532f, .025f, .752f, .081f, false, 24)
                .onClick.AddListener(() => openAchievements?.Invoke());
            UiKit.ButtonAt(root, "MapSettings", "تنظیمات", .764f, .025f, .95f, .081f, false, 24)
                .onClick.AddListener(() => openSettings?.Invoke());
        }

        private void BrowseMap(int direction)
        {
            map = (map + direction + MapArt.Length) % MapArt.Length;
            ShowMaps();
        }

        private void SelectMap(int selection)
        {
            map = selection;
            var unlocked = StagesForMap(map).LastOrDefault(item => session.Campaign.Profile.IsUnlocked(item.number));
            if (unlocked == null) { ShowMaps(); return; }
            stage = unlocked.number;
            ShowStages();
        }

        private bool HasActiveMatch => !string.IsNullOrEmpty(session.Campaign.Profile.activeMatch);

        private void ShowStages()
        {
            var definition = catalog.campaign.Stage(stage);
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Stages, "CampaignStages", CampaignText.Environment(definition),
                HasActiveMatch ? "یک مرحلهٔ ذخیره‌شده دارید" : $"کمپین • {profile.coins} سکه");
            var stages = StagesForMap(map);
            for (int i = 0; i < stages.Length; i++)
            {
                int number = stages[i].number;
                bool unlocked = profile.IsUnlocked(number);
                float y = .695f - i * .104f;
                string state = profile.completed[number - 1] ? "تکمیل شده" : unlocked ? "باز" : $"قفل تا برد در مرحلهٔ {number - 1}";
                var card = UiKit.ButtonAt(root, "Stage" + number, $"مرحلهٔ {number} • {state}", .061f, y, .939f, y + .09f, false, 31);
                card.interactable = unlocked;
                UiKit.Select(card, number == stage);
                card.onClick.AddListener(() => { stage = number; ShowStages(); });
            }
            var detail = UiKit.PanelAt(root, "StageRules", .06f, .328f, .94f, .574f, UiKit.Panel);
            var text = UiKit.Text(detail.transform, "Details", CampaignText.Stage(definition, seconds), .048f, .07f, .952f, .93f, 28);
            text.enableAutoSizing = true; text.fontSizeMin = 22; text.fontSizeMax = 28;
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
            var root = Show(Screen.Characters, "CampaignCharacterSelection", "انتخاب شخصیت شما", "مهندس");
            if (Array.IndexOf(definition.characters, choice) < 0) choice = definition.characters[0];
            var picker = new CharacterPicker(root, catalog, "Choice", id => choice = id,
                id => Array.IndexOf(definition.characters, id) >= 0, id => $"سطح {CampaignRules.Tier(profile.experience[id])}");
            picker.Show(choice, "انتخاب شخصیت شما");
            UiKit.Text(root, "StageContext", $"{CampaignText.Environment(definition)} • مرحلهٔ {stage} • {seconds / 60} دقیقه زمان کل",
                .06f, .122f, .94f, .18f, 25, UiKit.Muted);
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
            var root = Show(Screen.Shop, "CampaignShop", "فروشگاه", $"موجودی: {profile.coins} سکه");
            string message = shopFromPause ? "خرید برای شروع مرحلهٔ بعدی قابل استفاده است." : confirmationText;
            if (shopFromPause && confirmationText.Length > 0) message = confirmationText + "\n" + message;
            UiKit.Text(root, "PurchaseStatus", message, .05f, .735f, .95f, .822f, 24, UiKit.Cyan);
            for (int i = 0; i < CampaignRules.StockSize; i++)
            {
                int sku = CampaignRules.ShopSku(i);
                int price = CampaignRules.Price(sku);
                float x = i % 2 == 0 ? .509f : .042f;
                float y = .612f - i / 2 * .127f;
                string unavailable = profile.stock[sku] >= CampaignRules.StockLimit ? "ظرفیت پر است" :
                    profile.coins < price ? "سکه کافی نیست" : "خرید";
                var card = UiKit.ButtonAt(root, "Product" + sku, CampaignText.Product(sku),
                    x, y, x + .449f, y + .119f, false, 26);
                var title = card.GetComponentInChildren<TMP_Text>();
                title.rectTransform.anchorMin = new Vector2(.01f, .73f);
                title.rectTransform.anchorMax = new Vector2(.99f, .99f);
                title.color = UiKit.Gold;
                var effect = UiKit.Text(card.transform, "Effect", CampaignText.ProductEffect(sku), .025f, .34f, .975f, .74f, 21, UiKit.Muted);
                effect.enableAutoSizing = true; effect.fontSizeMin = 17; effect.fontSizeMax = 21;
                UiKit.Text(card.transform, "Stock", $"{price} سکه • موجودی: {profile.stock[sku]}", .02f, .16f, .98f, .35f, 20);
                UiKit.Text(card.transform, "PurchaseAction", unavailable, .02f, .01f, .98f, .17f, 19, UiKit.Cyan);
                card.interactable = unavailable == "خرید";
                card.onClick.AddListener(() =>
                    Confirm(CampaignText.Product(sku), $"{CampaignText.ProductEffect(sku)}\n{price} سکه", "خرید", () =>
                    {
                        bool bought = session.Campaign.Buy(sku);
                        ShowShop(bought ? $"{CampaignText.Product(sku)} به موجودی اضافه شد." : "خرید انجام نشد.");
                    }));
            }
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
