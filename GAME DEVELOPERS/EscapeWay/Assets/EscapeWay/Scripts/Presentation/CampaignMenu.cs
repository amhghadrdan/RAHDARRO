using System;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class CampaignMenu : MonoBehaviour
    {
        private GameSession session;
        private GameCatalog catalog;
        private GameObject panel, confirmation;
        private Action onClose, openAchievements, openSettings, returnFromShop;
        private int stage, seconds, choice=-1;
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
            stage = 1;
            choice = -1;
            while (session.Campaign.Profile.IsUnlocked(stage + 1)) stage++;
            ShowMaps();
        }

        private void ShowMaps()
        {
            if (catalog.mapArt == null)
            {
                ShowStages();
                return;
            }

            var picture = OpenPicture("CampaignMaps", catalog.mapArt);
            var activeStage = catalog.campaign.Stage(stage);
            float[] positions = { .071f, .236f, .424f, .613f, .780f };
            float[] widths = { .166f, .177f, .181f, .163f, .151f };
            var balance = ReferencePicture.Wallet(picture, catalog.mapArt, new Rect(.097f, .057f, .058f, .040f));
            ReferencePicture.UpdateValue(balance, session.Campaign.Profile.coins.ToString(), "1250");
            for (int i = 0; i < positions.Length; i++)
            {
                int map = i;
                int availableStage = LatestUnlockedStage(map);
                var card = ReferencePicture.Hit(picture, "Map" + map,
                    new Rect(positions[i], .363f, widths[i], .390f), () =>
                    {
                        stage = availableStage;
                        ShowStages();
                    });
                card.interactable = availableStage > 0;
                UpdateMapLock(picture, map, card.interactable);
            }

            ReferencePicture.Hit(picture, "Back", new Rect(.398f, .827f, .202f, .117f), Back);
            ReferencePicture.Hit(picture, "MapLeft", new Rect(.006f, .496f, .063f, .131f), () => SelectAdjacentMap((int)activeStage.environment, -1));
            ReferencePicture.Hit(picture, "MapRight", new Rect(.936f, .496f, .058f, .131f), () => SelectAdjacentMap((int)activeStage.environment, 1));
            ReferencePicture.Hit(picture, "MapBalance", new Rect(.023f, .030f, .187f, .090f), () => ShowShopFrom(ShowMaps));
            ReferencePicture.Hit(picture, "MapAchievements", new Rect(.818f, .023f, .086f, .108f), () => openAchievements?.Invoke());
            ReferencePicture.Hit(picture, "MapSettings", new Rect(.904f, .023f, .078f, .108f), () => openSettings?.Invoke());
        }

        private RectTransform OpenPicture(string screen, Sprite sprite)
        {
            RemovePanel();
            var picture = ReferencePicture.Create(transform, screen, sprite);
            panel = picture.parent.gameObject;
            return picture;
        }

        private int LatestUnlockedStage(int environment)
        {
            var unlocked = Array.FindLast(catalog.campaign.stages,
                candidate => (int)candidate.environment == environment && session.Campaign.Profile.IsUnlocked(candidate.number));
            return unlocked == null ? 0 : unlocked.number;
        }

        private void SelectAdjacentMap(int origin, int direction)
        {
            const int count = 5;
            for (int distance = 1; distance <= count; distance++)
            {
                int env = (origin + count + direction * distance) % count;
                int available = LatestUnlockedStage(env);
                if (available == 0) continue;
                stage = available;
                ShowStages();
                return;
            }
        }

        private void UpdateMapLock(Transform picture, int map, bool unlocked)
        {
            var art = catalog.mapArt;
            var lockIcon = new Rect(.309f, .688f, .028f, .056f);
            if (map == 2 && !unlocked)
            {
                ReferencePicture.Patch(picture, "IceLock", art, lockIcon, new Rect(.500f, .688f, .028f, .056f));
            }
            else if (unlocked && (map == 1 || map >= 3))
            {
                float x = map == 1 ? .309f : map == 3 ? .690f : .858f;
                ReferencePicture.Patch(picture, "UnlockedMap", art,
                    new Rect(x + .030f, .688f, .028f, .056f), new Rect(x, .688f, .028f, .056f));
            }
        }

        private bool Display(GameObject prefab, string screen)
        {
            RemovePanel();
            if (prefab == null)
            {
                Close();
                Debug.LogError($"Missing editable campaign prefab for {screen}.");
                return false;
            }
            panel = Instantiate(prefab, transform, false);
            Button("Back").onClick.AddListener(Back);
            return true;
        }

        private Button Button(string name) => panel.transform.Find(name).GetComponent<Button>();
        private TMP_Text Label(string name) => panel.transform.Find(name).GetComponent<TMP_Text>();
        private bool HasActiveMatch => !string.IsNullOrEmpty(session.Campaign.Profile.activeMatch);

        private void ShowStages()
        {
            if (!Display(catalog.campaignStagesUI, "stages")) return;
            for (int i = 1; i <= CampaignRules.StageCount; i++)
            {
                int selected = i;
                Button("Stage" + i).onClick.AddListener(() => { stage = selected; RefreshStages(); });
            }
            Button("Time").onClick.AddListener(() => { seconds = seconds >= 300 ? 180 : seconds + 60; RefreshStages(); });
            Button("Characters").onClick.AddListener(ShowCharacters);
            Button("Shop").onClick.AddListener(() => ShowShopFrom(ShowStages));
            Button("Resume").onClick.AddListener(() =>
            {
                if (session.ResumeCampaign()) MatchLoading.Open(transform, catalog);
                else Label("Status").text = "ادامهٔ مرحله ممکن نشد";
            });
            Button("Abandon").onClick.AddListener(() =>
                Confirm("ترک مرحله؟", "مرحله بسته می‌شود و پاداشی ندارد.", "ترک مرحله", () =>
                {
                    if (session.AbandonCampaign()) RefreshStages();
                    else Label("Status").text = "ذخیره ممکن نشد؛ دوباره تلاش کنید";
                }));
            for (int i = 0; i < 5; i++) Button("Map" + i).gameObject.SetActive(false);
            RefreshStages();
        }

        private void RefreshStages()
        {
            var profile = session.Campaign.Profile;
            for (int i = 1; i <= CampaignRules.StageCount; i++)
            {
                var button = Button("Stage" + i);
                button.interactable = profile.IsUnlocked(i);
                string state = profile.completed[i - 1] ? "تکمیل" : button.interactable ? "باز" : "قفل";
                UiKit.Label(button, $"{i} • {CampaignText.Environment(catalog.campaign.Stage(i))} • {state}");
                button.image.color = stage == i ? new Color(.65f,1,.65f) : Color.white;
            }
            Label("Details").text = CampaignText.Stage(catalog.campaign.Stage(stage), seconds);
            Label("Status").text = profile.completed[9] ? $"کمپین تکمیل شد • {profile.coins} سکه" : $"موجودی: {profile.coins} سکه";
            UiKit.Label(Button("Time"), $"{seconds / 60} دقیقه");
            Button("Resume").gameObject.SetActive(HasActiveMatch);
            Button("Abandon").gameObject.SetActive(HasActiveMatch);
            Button("Characters").interactable = !HasActiveMatch;
        }

        private void ShowCharacters()
        {
            if (catalog.characterSelectArt == null)
            {
                Debug.LogError("Missing campaign character selection artwork.");
                return;
            }

            var definition = catalog.campaign.Stage(stage);
            var art = catalog.characterSelectArt;
            var picture = OpenPicture("CampaignCharacterSelection", art);
            if (Array.IndexOf(definition.characters, choice) < 0) choice = definition.characters[0];
            var selection = new ReferenceCharacterSelection(picture, art);
            selection.Select(choice);
            var balance = ReferencePicture.Wallet(picture, art, new Rect(.087f, .043f, .066f, .036f));
            ReferencePicture.UpdateValue(balance, session.Campaign.Profile.coins.ToString(), "1250");

            void Choose(int character)
            {
                choice = character;
                selection.Select(choice);
            }

            for (int id = 0; id < catalog.characters.Length; id++)
            {
                int character = id;
                int option = Array.IndexOf(definition.characters, character);
                var card = new Rect(.101f + character * .202f, .309f, .186f, .437f);
                if (option >= 0)
                    ReferencePicture.Hit(picture, "Choice" + option, card, () => Choose(character));
                else
                    ReferencePicture.Patch(picture, "UnavailableCharacter", art, card, card).color = new Color(.75f, .75f, .75f);
            }

            void Cycle(int direction)
            {
                int index = Array.IndexOf(definition.characters, choice);
                int count = definition.characters.Length;
                Choose(definition.characters[(index + direction + count) % count]);
            }

            ReferencePicture.Hit(picture, "CharacterLeft", new Rect(.024f, .462f, .069f, .151f), () => Cycle(-1));
            ReferencePicture.Hit(picture, "CharacterRight", new Rect(.906f, .462f, .069f, .151f), () => Cycle(1));
            ReferencePicture.Hit(picture, "CharacterBalance", new Rect(.022f, .012f, .19f, .095f), () => ShowShopFrom(ShowCharacters));
            ReferencePicture.Hit(picture, "Start", new Rect(.356f, .812f, .287f, .151f), () =>
            {
                if (session.StartCampaign(stage, choice, seconds)) MatchLoading.Open(transform, catalog);
                else Confirm("شروع مرحله ممکن نشد", "", "باشه", () => {});
            });
        }

        public void OpenShop(GameSession game, GameCatalog data, Action closed)
        {
            if (panel != null) return;
            session = game;
            catalog = data;
            onClose = closed;
            ShowShopFrom(Close);
        }

        private void ShowShopFrom(Action back)
        {
            returnFromShop = back;
            ShowShop();
        }

        private void ShowShop()
        {
            if (!Display(catalog.campaignShopUI, "shop")) return;
            for (int i = 0; i < CampaignRules.StockSize; i++)
            {
                int sku = CampaignRules.ShopSku(i);
                Button("Product" + sku).onClick.AddListener(()=>{
                    var p=session.Campaign.Profile;
                    string t=$"{CampaignText.ProductEffect(sku)}\nقیمت: {CampaignRules.Price(sku)} سکه";
                    if(p.coins<CampaignRules.Price(sku)||p.stock[sku]>=CampaignRules.StockLimit)
                    {
                        t+=p.coins<CampaignRules.Price(sku)?"\nموجودی کافی نیست":"\nظرفیت این آیتم پر است";
                        Confirm(CampaignText.Product(sku),t,"باشه",()=>{});
                    }
                    else Confirm(CampaignText.Product(sku),t,"خرید",()=>{
                        bool b=session.Campaign.Buy(sku);
                        RefreshShop();
                        if(!b)Label("Status").text="خرید انجام نشد";
                    });
                });
            }
            RefreshShop();
        }

        private void RefreshShop()
        {
            var profile = session.Campaign.Profile;
            Label("Status").text = $"موجودی: {profile.coins} سکه";
            for (int sku = 0; sku < CampaignRules.StockSize; sku++)
            {
                var button = Button("Product" + sku);
                UiKit.Label(button, $"{CampaignText.Product(sku)} × {profile.stock[sku]}\n{CampaignRules.Price(sku)} سکه");
                button.interactable = true;
                bool can=profile.coins>=CampaignRules.Price(sku)&&profile.stock[sku]<CampaignRules.StockLimit;
                button.image.color=can?Color.white:new Color(.76f,.83f,.93f);
            }
        }

        private void Confirm(string title, string message, string yes, Action accept) =>
            confirmation = UiKit.Modal(panel.transform, title, message, yes, () => { confirmation = null; accept(); },
                "بازگشت", () => confirmation = null);

        public void Back()
        {
            if (confirmation != null) { Destroy(confirmation); confirmation = null; return; }
            if (panel == null) return;
            if (catalog.campaignShopUI != null && panel.name.StartsWith(catalog.campaignShopUI.name, StringComparison.Ordinal))
                returnFromShop?.Invoke();
            else if (panel.name == "CampaignCharacterSelection") ShowStages();
            else if (panel.name == "CampaignMaps" || catalog.mapArt == null) Close();
            else ShowMaps();
        }

        private void RemovePanel()
        {
            if (panel != null)
            {
                panel.SetActive(false);
                Destroy(panel);
            }
            panel = null;
        }

        private void Close()
        {
            RemovePanel();
            onClose?.Invoke();
        }
    }
}
