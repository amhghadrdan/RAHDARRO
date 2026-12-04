using System;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class CampaignMenu
    {
        private static readonly Color Brass = new Color(.98f, .74f, .40f);
        private static readonly Color Glass = new Color(.49f, .95f, .89f);
        private static readonly Color PurchaseGreen = new Color(.70f, 1f, .74f);
        // The shared 512 × 512 bomb sprites leave different amounts of transparent space around each model.
        private static readonly Rect[] BombDisplayAreas =
        {
            new Rect(103, 77, 306, 376), new Rect(96, 78, 320, 324), new Rect(104, 83, 332, 208),
            new Rect(119, 74, 240, 267), new Rect(128, 78, 253, 373), new Rect(89, 77, 324, 325)
        };

        private sealed class ShopProduct
        {
            public int Sku;
            public Button Button;
            public TMP_Text Label, Stock, Action;
            public Image Stamp;

            public bool IsBomb => Sku < CampaignRules.BombTypes;
        }

        private bool shopItemsSelected;
        private int selectedShopSku = -1;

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
            selectedShopSku = -1;
            ShowShop();
        }

        private void ShowShop()
        {
            var root = Show(Screen.Shop, "CampaignShop", "فروشگاه", "کیف سکه", "Shop");
            var backdrop = root.Find("Environment/Artwork").GetComponent<RawImage>();

            var wallet = root.Find("Subtitle").GetComponent<TMP_Text>();
            wallet.color = Brass;
            wallet.fontStyle = FontStyles.Bold;
            wallet.fontSizeMax = 36;
            var walletPlate = root.Find("SubtitlePlate").GetComponent<Image>();
            walletPlate.color = new Color(.12f, .075f, .055f, .94f);

            var bombsTab = UiKit.ButtonAt(root, "ShopBombs", "بمب‌ها", .51f, .778f, .952f, .833f, false, 32);
            var itemsTab = UiKit.ButtonAt(root, "ShopItems", "ابزارها", .048f, .778f, .49f, .833f, false, 32);
            var bombsHeading = ShopLabel(root, "BombShelfHeading", "بمب‌ها", 43, Brass, .449f, .825f, .952f, .885f);
            var itemsHeading = ShopLabel(root, "ItemShelfHeading", "ابزارها", 43, Glass, .048f, .825f, .431f, .885f);
            bombsHeading.fontStyle = itemsHeading.fontStyle = FontStyles.Bold;
            var bombsHint = ShopLabel(root, "BombShelfHint", "سهمیهٔ بمب از تاس آغازین می‌آید",
                29, PortalTheme.Mist, .048f, .737f, .952f, .775f);
            var itemsHint = ShopLabel(root, "ItemShelfHint", "ابزارها را در نوبت خود به کار ببرید",
                29, PortalTheme.Mist, .048f, .737f, .952f, .775f);

            var bombShelf = UiKit.Rect(root, "BombShelf", .048f, .19f, .952f, .737f);
            var itemShelf = UiKit.Rect(root, "ItemShelf", .048f, .19f, .952f, .737f);
            var purchase = ShopLabel(root, "PurchaseStatus", "", 35, PurchaseGreen, .048f, .128f, .952f, .181f);
            var nextStage = ShopLabel(root, "Activation", "", 29, PortalTheme.Mist, .058f, .088f, .942f, .128f);
            purchase.fontStyle = FontStyles.Bold;

            var products = new ShopProduct[CampaignRules.StockSize];
            int lastPurchase = -1;
            for (int i = 0; i < products.Length; i++)
            {
                int sku = CampaignRules.ShopSku(i);
                var shelf = sku < CampaignRules.BombTypes ? bombShelf : itemShelf;
                var product = CreateShopProduct(shelf, sku);
                products[i] = product;
                product.Button.onClick.AddListener(() => BuyProduct(product));
            }

            void RefreshStock()
            {
                var profile = session.Campaign.Profile;
                wallet.text = $"کیف سکه • {profile.coins} سکه";
                foreach (var product in products)
                {
                    int sku = product.Sku;
                    string unavailable = ShopUnavailable(profile, sku);
                    product.Stock.text = $"موجودی {profile.stock[sku]}";
                    product.Action.text = unavailable ?? "خرید";
                    product.Action.color = unavailable == null ? PurchaseGreen : Brass;
                    product.Button.interactable = unavailable == null;
                    product.Stamp.gameObject.SetActive(sku == lastPurchase);
                    bool selected = sku == selectedShopSku;
                    UiKit.Select(product.Button, selected);
                    product.Button.image.color = selected
                        ? new Color(.70f, 1f, .82f)
                        : product.IsBomb ? new Color(1f, .79f, .51f) : new Color(.69f, .94f, .98f);
                    product.Label.color = product.IsBomb ? Brass : Glass;
                }
                nextStage.text = shopFromPause || !string.IsNullOrEmpty(profile.activeMatch) || lastPurchase >= 0
                    ? "خریدها با شروع مرحلهٔ تازهٔ کمپین در دسترس‌اند."
                    : "";
            }

            void BuyProduct(ShopProduct product)
            {
                int sku = product.Sku;
                if (confirmation != null || ShopUnavailable(session.Campaign.Profile, sku) != null) return;
                selectedShopSku = sku;
                shopItemsSelected = !product.IsBomb;
                RefreshStock();

                int price = CampaignRules.Price(sku);
                void RestoreFocus()
                {
                    var tab = product.IsBomb ? bombsTab : itemsTab;
                    var target = product.Button.isActiveAndEnabled && product.Button.interactable
                        ? product.Button.gameObject
                        : tab.isActiveAndEnabled ? tab.gameObject : root.Find("Back").gameObject;
                    FocusShop(target);
                }

                Confirm(CampaignText.Product(sku),
                    $"{CampaignText.ProductEffect(sku)}\n{ShopUse(sku)}\n{price} سکه", "خرید", () =>
                    {
                        bool bought = session.Campaign.Buy(sku);
                        if (bought) lastPurchase = sku;
                        purchase.text = bought
                            ? $"{CampaignText.Product(sku)} به موجودی اضافه شد."
                            : ShopUnavailable(session.Campaign.Profile, sku) ?? "خرید انجام نشد. دوباره تلاش کنید.";
                        purchase.color = bought ? PurchaseGreen : Brass;
                        RefreshStock();
                        RestoreFocus();
                    }, RestoreFocus);

                var dialog = confirmation.transform.Find("Dialog");
                var accept = dialog.Find("Accept").GetComponent<Button>();
                var cancel = dialog.Find("Cancel").GetComponent<Button>();
                accept.navigation = ShopDialogNavigation(cancel);
                cancel.navigation = ShopDialogNavigation(accept);
                FocusShop(cancel.gameObject);
            }

            void ChooseShelf(bool items)
            {
                shopItemsSelected = items;
                bombShelf.gameObject.SetActive(!items);
                itemShelf.gameObject.SetActive(items);
                bombsHint.gameObject.SetActive(!items);
                itemsHint.gameObject.SetActive(items);
                UiKit.Select(bombsTab, !items);
                UiKit.Select(itemsTab, items);
            }
            bombsTab.onClick.AddListener(() => ChooseShelf(false));
            itemsTab.onClick.AddListener(() => ChooseShelf(true));

            AddBack(root, .253f, .747f, .024f, .079f);
            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.SetPicture(backdrop, wide ? CampaignArtwork.Shop : CampaignArtwork.ShopPortrait);
                backdrop.color = new Color(.90f, .86f, .81f);
                bombsTab.gameObject.SetActive(!wide);
                itemsTab.gameObject.SetActive(!wide);
                bombsHeading.gameObject.SetActive(wide);
                itemsHeading.gameObject.SetActive(wide);
                if (wide)
                {
                    bombShelf.gameObject.SetActive(true);
                    itemShelf.gameObject.SetActive(true);
                    bombsHint.gameObject.SetActive(true);
                    itemsHint.gameObject.SetActive(true);
                }
                else ChooseShelf(shopItemsSelected);

                PortalTheme.Place(walletPlate, wide ? .790f : .226f, wide ? .899f : .845f,
                    wide ? .952f : .774f, wide ? .964f : .892f);
                PortalTheme.Place(wallet, wide ? .792f : .230f, wide ? .900f : .845f,
                    wide ? .950f : .770f, wide ? .963f : .892f);
                PortalTheme.Place(root.Find("TitleStone"), wide ? .261f : .105f, .895f, wide ? .739f : .895f, .973f);
                PortalTheme.Place(root.Find("TitleDepth"), wide ? .27f : .13f, .897f, wide ? .73f : .87f, .966f);
                PortalTheme.Place(root.Find("Heading"), wide ? .27f : .13f, .901f, wide ? .73f : .87f, .971f);

                PortalTheme.Place(bombsHint, wide ? .449f : .048f, wide ? .786f : .737f,
                    .952f, wide ? .822f : .775f);
                PortalTheme.Place(itemsHint, .048f, wide ? .786f : .737f,
                    wide ? .431f : .952f, wide ? .822f : .775f);
                PortalTheme.Place(bombShelf, wide ? .449f : .048f, .19f, .952f, wide ? .783f : .737f);
                PortalTheme.Place(itemShelf, .048f, .19f, wide ? .431f : .952f, wide ? .783f : .737f);
                int bombIndex = 0;
                int itemIndex = 0;
                foreach (var product in products)
                {
                    if (product.IsBomb) PlaceShopSlot(product.Button, bombIndex++, wide ? 3 : 2, wide ? 2 : 3);
                    else PlaceShopSlot(product.Button, itemIndex++, 2, 2);
                }

                var eventSystem = EventSystem.current;
                var selected = eventSystem == null ? null : eventSystem.currentSelectedGameObject;
                if (confirmation == null && eventSystem != null &&
                    (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(root)))
                    FocusShop(wide ? root.Find("Back").gameObject : (shopItemsSelected ? itemsTab : bombsTab).gameObject);
            });
            RefreshStock();
        }

        private ShopProduct CreateShopProduct(Transform shelf, int sku)
        {
            bool bomb = sku < CampaignRules.BombTypes;
            var accent = bomb ? Brass : Glass;
            var button = UiKit.ButtonAt(shelf, "Product" + sku, CampaignText.Product(sku), 0, 0, 1, 1, false, 39);
            var root = button.transform;
            var name = root.Find("Label").GetComponent<TMP_Text>();
            PortalTheme.Place(name, .03f, .416f, .97f, .552f);
            name.fontStyle = FontStyles.Bold;

            var mount = UiKit.Rect(root, "DisplayMount", .05f, .52f, .95f, .96f).gameObject.AddComponent<CampaignShopMount>();
            mount.IsBomb = bomb;
            mount.color = accent;
            mount.raycastTarget = false;
            if (bomb)
            {
                var icon = catalog.visuals.bombIcons[sku];
                if (icon != null && !icon.packed && icon.rect.size == Vector2.one * 512 && icon.name == "Bomb_" + sku)
                {
                    var area = BombDisplayAreas[sku];
                    var texture = icon.texture;
                    var image = PortalTheme.Picture(root, "ProductIcon", texture, .20f, .590f, .80f, .950f, false);
                    var point = icon.rect.position + area.position;
                    image.uvRect = new Rect(point.x / texture.width, point.y / texture.height,
                        area.width / texture.width, area.height / texture.height);
                    PortalTheme.Fit(image, area.width / area.height, false);
                }
                else UiKit.Portrait(root, "ProductIcon", icon, .13f, .554f, .87f, .955f);
            }
            else
                PortalTheme.Picture(root, "ProductIcon", PortalTheme.Item((CampaignItem)sku), .13f, .554f, .87f, .955f, false);

            string effect = CampaignText.ProductEffect(sku);
            ShopLabel(root, "Effect", bomb ? effect : effect + "\n" + ShopUseHint((CampaignItem)sku),
                28, PortalTheme.Mist, .041f, .243f, .959f, .419f);
            var stock = ShopLabel(root, "Stock", "", 27, PortalTheme.Mist, .495f, .141f, .974f, .258f);
            ShopLabel(root, "Price", $"{CampaignRules.Price(sku)} سکه", 29, Brass, .024f, .141f, .493f, .258f);
            PortalTheme.Shade(root, "CounterEdge", .015f, .14f,
                new Color(.014f, .046f, .063f, .88f), new Color(.047f, .13f, .16f, .75f), .047f, .953f);
            var action = ShopLabel(root, "PurchaseAction", "", 29, PurchaseGreen, .055f, .018f, .945f, .137f);
            action.fontStyle = FontStyles.Bold;
            var stamp = UiKit.PanelAt(root, "PurchaseStamp", .61f, .822f, .968f, .945f,
                new Color(.07f, .30f, .18f, .98f), false);
            stamp.raycastTarget = false;
            ReferenceIconGraphic.Add(stamp.transform, "Seal", ReferenceIconGraphic.Kind.Diamond, .07f, .16f, .23f, .84f).color = PurchaseGreen;
            ShopLabel(stamp.transform, "Stamped", "خرید شد", 23, PurchaseGreen, .21f, 0, .98f, 1);
            stamp.gameObject.SetActive(false);

            return new ShopProduct { Sku = sku, Button = button, Label = name, Stock = stock, Action = action, Stamp = stamp };
        }

        private static void PlaceShopSlot(Button card, int index, int columns, int rows)
        {
            const float gutter = .024f;
            float width = (1 - (columns - 1) * gutter) / columns;
            float height = (1 - (rows - 1) * gutter) / rows;
            float right = 1 - index % columns * (width + gutter);
            float top = 1 - index / columns * (height + gutter);
            PortalTheme.Place(card, right - width, top - height, right, top);
        }

        private static TMP_Text ShopLabel(Transform root, string name, string value, float size, Color color,
            float x0, float y0, float x1, float y1)
        {
            var label = UiKit.Text(root, name, value, x0, y0, x1, y1, size, color);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(17, size - 7);
            label.fontSizeMax = size;
            return label;
        }

        private static string ShopUnavailable(CampaignProfile profile, int sku)
        {
            if (profile.stock[sku] >= CampaignRules.StockLimit) return "ظرفیت پر است";
            return profile.coins < CampaignRules.Price(sku) ? "سکه کافی نیست" : null;
        }

        private static string ShopUse(int sku)
        {
            if (sku < CampaignRules.BombTypes) return "برای دیوار سالم و با سهمیهٔ بمب";
            switch ((CampaignItem)sku)
            {
                case CampaignItem.Shield: return "برای مهرهٔ خودتان یا یک دیوار سالم خودی";
                case CampaignItem.Portal: return "خانهٔ مقصد باید خالی باشد و مسیرهای صفحه باز بمانند.";
                case CampaignItem.Repair: return "در جای قبلی یک دیوار تخریب‌شدهٔ خودی";
                default: return "حریف نباید سپر یا نوبت‌ازدست‌رفته داشته باشد.";
            }
        }

        private static string ShopUseHint(CampaignItem item)
        {
            switch (item)
            {
                case CampaignItem.Shield: return "برای مهره یا دیوار سالم خودی";
                case CampaignItem.Portal: return "با حفظ مسیرِ هر دو طرف";
                case CampaignItem.Repair: return "به شرط بازماندن مسیر";
                default: return "حریفِ بدون سپر و بدون شوک";
            }
        }

        private static Navigation ShopDialogNavigation(Button other) => new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = other,
            selectOnRight = other
        };

        private static void FocusShop(GameObject target)
        {
            var events = EventSystem.current;
            if (events != null && !events.alreadySelecting) events.SetSelectedGameObject(target);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignShopMount : MaskableGraphic
    {
        public bool IsBomb;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;

            var rim = color;
            var dark = new Color(.02f, .044f, .055f);
            var lit = Color.Lerp(dark, rim, .44f);
            var stone = Color.Lerp(dark, rim, .18f);
            Vector2 Point(float x, float y) => new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color bottom, Color top)
            {
                int index = mesh.currentVertCount;
                mesh.AddVert(a, bottom, Vector2.zero);
                mesh.AddVert(b, bottom, Vector2.zero);
                mesh.AddVert(c, top, Vector2.zero);
                mesh.AddVert(d, top, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
            void Shadow(float x, float y, float width, float height, float opacity)
            {
                int index = mesh.currentVertCount;
                mesh.AddVert(Point(x, y), new Color(0, 0, 0, opacity), Vector2.zero);
                const int segments = 20;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * (2 * Mathf.PI / segments);
                    mesh.AddVert(Point(x + Mathf.Cos(angle) * width, y + Mathf.Sin(angle) * height), Color.clear, Vector2.zero);
                    if (i > 0) mesh.AddTriangle(index, index + i, index + i + 1);
                }
            }

            Shadow(.5f, .092f, .47f, .092f, .79f);
            if (IsBomb)
            {
                Quad(Point(.045f, .135f), Point(.955f, .135f), Point(.815f, .285f), Point(.185f, .285f), lit, stone);
                Quad(Point(.045f, .075f), Point(.955f, .075f), Point(.955f, .135f), Point(.045f, .135f), dark, lit);
                Quad(Point(.098f, .134f), Point(.902f, .134f), Point(.894f, .146f), Point(.106f, .146f), rim, lit);
                Shadow(.5f, .209f, .34f, .071f, .91f);
            }
            else
            {
                var pane = new Color(rim.r, rim.g, rim.b, .12f);
                Quad(Point(.22f, .178f), Point(.78f, .178f), Point(.63f, .93f), Point(.37f, .93f), pane, Color.clear);
                Quad(Point(.10f, .112f), Point(.90f, .112f), Point(.717f, .29f), Point(.283f, .29f), rim, stone);
                Quad(Point(.10f, .112f), Point(.22f, .049f), Point(.78f, .049f), Point(.90f, .112f), lit, stone);
                Shadow(.5f, .178f, .3f, .072f, .76f);
            }
        }
    }
}
