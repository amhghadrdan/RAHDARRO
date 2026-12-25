using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public static class CampaignText
    {
        private static readonly string[] Environments = { "جنگل", "آتشفشان", "یخی", "شهر سایه", "نئونی" };
        private static readonly string[] Effects = {
            "ورود به خانه‌های سنگی ممکن نیست.",
            "خانه‌های داغ در دورهای زوج بسته‌اند.",
            "جای خانه‌های بسته در آغاز دور سوم عوض می‌شود.",
            "پورتال شما را به خانهٔ نشان‌داده‌شده منتقل می‌کند.",
            "ورود به تله ممکن است نوبت بعدی را بگیرد."
        };
        private static readonly string[] Walls = { "معمولی", "آهنی", "جادویی", "الماسی" };
        private static readonly string[] Places =
        {
            "گذرگاه آبگیر", "آبراه سنگی", "پل گدازه", "حیاط کوره‌ها", "گردنهٔ یخی",
            "رصدخانهٔ بلور", "بام فانوس‌ها", "باغ مهتاب", "چهارراه انرژی", "سکوی منشور"
        };
        private static readonly string[] Products = {
            "بمب معمولی", "بمب آجری", "بمب گیاهی", "بمب جادویی", "بمب طلایی", "بمب نفوذی",
            "سپر انرژی", "پورتال", "تعمیر", "شوک الکتریکی"
        };

        public static string Product(int sku) => Products[sku];
        public static string ProductEffect(int sku)
        {
            if (sku < CampaignRules.BombTypes) return $"آسیب به یک دیوار: {CampaignRules.DamagePercent((BombKind)sku)}٪ سلامت اولیه";
            switch ((CampaignItem)sku)
            {
                case CampaignItem.Shield: return "محافظت از مهره یا دیوار تا نوبت بعدی شما";
                case CampaignItem.Portal: return "انتقال به خانهٔ باز تا فاصلهٔ دو خانه";
                case CampaignItem.Repair: return "بازسازی یک دیوار خودی؛ یک‌بار در مسابقه";
                default: return "حریف نوبت بعدی را از دست می‌دهد";
            }
        }

        public static string Environment(CampaignStage stage) => Environments[(int)stage.environment];
        public static string Place(CampaignStage stage) => Places[stage.number - 1];
        public static string Goal(CampaignStage stage) => stage.goal == GoalRule.Center ? "مرکز صفحه" : "لبهٔ مقابل";
        public static string Effect(CampaignStage stage) => Effects[(int)stage.environment];
        public static string Wall(CampaignStage stage) => $"دیوار {Walls[(int)stage.wallKind]}";
        public static string Difficulty(CampaignStage stage) => stage.number <= 4 ? "مبتدی" : stage.number <= 6 ? "متوسط" : "سخت";
        public static string Stage(CampaignStage stage, int seconds) =>
            $"مرحلهٔ {stage.number} • {Environment(stage)} • {Difficulty(stage)}\n" +
            $"{Effect(stage)}\n" +
            "حرکت عادی: یک خانهٔ مجاور در هر نوبت\n" +
            $"مقصد: {Goal(stage)} • زمان کل {seconds / 60} دقیقه • {CampaignRules.WallCount} {Wall(stage)} ({stage.wallHealth} سلامت)";
    }

    public static class CampaignScreenLayout
    {
        public static bool FitShopBomb(Button button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (Mathf.Abs(label.rectTransform.anchorMax.y - .34f) > .001f) return false;
            label.rectTransform.anchorMax = new Vector2(.95f, .47f);
            label.fontSize = 25;
            var icon = (RectTransform)button.transform.Find("ActionIcon");
            icon.anchorMin = new Vector2(.20f, .49f);
            return true;
        }

        public static GameObject Build(Transform parent, string screen, GameCatalog catalog)
        {
            UiKit.Catalog = catalog;
            var panel = UiKit.PanelAt(parent, screen, 0, 0, 1, 1, UiKit.Navy, false);
            var root = panel.transform;
            string title = screen == "CampaignStages" ? "مراحل" : screen == "CampaignCharacters" ? "انتخاب شخصیت" :
                screen == "CampaignShop" ? "فروشگاه" : "نتیجهٔ مرحله";
            UiKit.Text(root, "Heading", title, .04f, .90f, .96f, .98f, 50, UiKit.Gold);
            UiKit.Text(root, "Status", screen == "CampaignShop" ? "موجودی: 30 سکه" : "", .05f, .84f, .95f, .90f, 28, UiKit.Cyan);
            UiKit.ButtonAt(root, "Back", screen == "CampaignResult" ? "مراحل" : "بازگشت", .06f, .025f, .94f, .085f, false, 29);

            if (screen == "CampaignStages")
            {
                for (int i = 0; i < CampaignRules.StageCount; i++)
                {
                    float x = i % 2 == 0 ? .51f : .05f;
                    float y = .76f - i / 2 * .09f;
                    var stage = catalog.campaign.Stage(i + 1);
                    UiKit.ButtonAt(root, "Stage" + (i + 1), $"{i + 1} • {CampaignText.Environment(stage)}", x, y, x + .44f, y + .074f, false, 28);
                }
                UiKit.Text(root, "Details", CampaignText.Stage(catalog.campaign.Stage(1), 240), .05f, .24f, .95f, .39f, 25);
                UiKit.ButtonAt(root, "Time", "۴ دقیقه", .05f, .16f, .28f, .225f, false, 26);
                UiKit.ButtonAt(root, "Shop", "فروشگاه", .30f, .16f, .54f, .225f, false, 26);
                UiKit.ButtonAt(root, "Characters", "انتخاب شخصیت", .56f, .16f, .95f, .225f, true, 26);
                UiKit.ButtonAt(root, "Resume", "ادامهٔ مرحله", .50f, .095f, .95f, .15f, false, 25);
                UiKit.ButtonAt(root, "Abandon", "ترک مرحله", .05f, .095f, .48f, .15f, false, 25);
            }
            else if (screen == "CampaignCharacters")
            {
                UiKit.Text(root, "Details", CampaignText.Stage(catalog.campaign.Stage(1), 240), .07f, .73f, .93f, .85f, 26);
                for (int i = 0; i < 3; i++)
                {
                    float y = .56f - i * .15f;
                    var button = UiKit.ButtonAt(root, "Choice" + i, catalog.characters[i].displayName + "\nسطح ۱", .07f, y, .93f, y + .13f, false, 31);
                    var text = button.GetComponentInChildren<TMP_Text>().rectTransform;
                    text.anchorMin = new Vector2(.23f, .08f);
                    UiKit.Portrait(button.transform, "Portrait", catalog.characters[i].portrait, .03f, .08f, .24f, .92f);
                }
                UiKit.ButtonAt(root, "Shop", "فروشگاه", .07f, .12f, .44f, .20f, false, 28);
                UiKit.ButtonAt(root, "Start", "شروع مرحله", .48f, .12f, .93f, .20f, true, 31);
            }
            else if (screen == "CampaignShop")
            {
                for (int i = 0; i < CampaignRules.StockSize; i++)
                {
                    int sku = CampaignRules.ShopSku(i);
                    float x = i % 2 == 0 ? .51f : .05f;
                    float y = .69f - i / 2 * .135f;
                    string name = $"{CampaignText.Product(sku)} × ۰\n{CampaignRules.Price(sku)} سکه";
                    if (sku < CampaignRules.BombTypes)
                        FitShopBomb(UiKit.ActionButton(root, "Product" + sku, name, catalog.visuals.bombIcons[sku], x, y, x + .44f, y + .12f));
                    else UiKit.ButtonAt(root, "Product" + sku, name, x, y, x + .44f, y + .12f, false, 27);
                }
            }
            else
            {
                UiKit.Text(root, "Details", "پیروزی در مرحلهٔ ۱\n100 تجربه • 30 سکه\nمرحلهٔ ۲ باز شد", .08f, .38f, .92f, .74f, 40);
                UiKit.ButtonAt(root, "Continue", "مرحلهٔ بعد", .13f, .13f, .87f, .22f, true, 35);
            }
            return panel.gameObject;
        }
    }
}
