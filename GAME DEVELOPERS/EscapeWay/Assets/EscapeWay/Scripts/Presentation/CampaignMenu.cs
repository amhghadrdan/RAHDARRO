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
        private Action onClose;
        private int stage, seconds;
        private bool shopFromCharacters;
        public bool IsOpen => panel != null;

        public void Open(GameSession game, GameCatalog data, Action closed)
        {
            if (panel != null) return;
            session = game;
            catalog = data;
            onClose = closed;
            seconds = 240;
            stage = 1;
            while (session.Campaign.Profile.IsUnlocked(stage + 1)) stage++;
            ShowStages();
        }

        private bool Display(GameObject prefab, string screen)
        {
            if (panel != null) { panel.SetActive(false); Destroy(panel); }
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
            Button("Shop").onClick.AddListener(() => { shopFromCharacters = false; ShowShop(); });
            Button("Resume").onClick.AddListener(() =>
            {
                if (session.ResumeCampaign()) SceneManager.LoadScene("Match");
                else Label("Status").text = "ادامهٔ مرحله ممکن نشد";
            });
            Button("Abandon").onClick.AddListener(() =>
                Confirm("ترک مرحله؟", "مرحله بسته می‌شود و پاداشی ندارد.", "ترک مرحله", () =>
                {
                    if (session.AbandonCampaign()) RefreshStages();
                    else Label("Status").text = "ذخیره ممکن نشد؛ دوباره تلاش کنید";
                }));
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
                button.image.color = stage == i ? new Color(.10f, .33f, .42f) : UiKit.Panel;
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
            if (!Display(catalog.campaignCharactersUI, "characters")) return;
            var definition = catalog.campaign.Stage(stage);
            Label("Details").text = CampaignText.Stage(definition, seconds);
            int selected = definition.characters[0];
            void Paint()
            {
                for (int i = 0; i < definition.characters.Length; i++)
                {
                    int id = definition.characters[i];
                    int xp = session.Campaign.Profile.experience[id];
                    var card = Button("Choice" + i);
                    string next = xp < 200 ? " از 200" : xp < 500 ? " از 500" : " • بیشینه";
                    UiKit.Label(card, $"{catalog.characters[id].displayName}\nسطح {CampaignRules.Tier(xp)} • تجربه {xp}{next}");
                    card.image.color = id == selected ? new Color(.10f, .33f, .42f) : UiKit.Panel;
                    card.transform.Find("Portrait").GetComponent<Image>().sprite = catalog.characters[id].portrait;
                }
            }
            for (int i = 0; i < definition.characters.Length; i++)
            {
                int id = definition.characters[i];
                Button("Choice" + i).onClick.AddListener(() => { selected = id; Paint(); });
            }
            Button("Shop").onClick.AddListener(() => { shopFromCharacters = true; ShowShop(); });
            Button("Start").onClick.AddListener(() =>
            {
                if (session.StartCampaign(stage, selected, seconds)) SceneManager.LoadScene("Match");
                else Label("Status").text = "شروع مرحله ممکن نشد";
            });
            Paint();
        }

        private void ShowShop()
        {
            if (!Display(catalog.campaignShopUI, "shop")) return;
            for (int i = 0; i < CampaignRules.StockSize; i++)
            {
                int sku = CampaignRules.ShopSku(i);
                Button("Product" + sku).onClick.AddListener(() => Confirm(
                    CampaignText.Product(sku), $"{CampaignText.ProductEffect(sku)}\nقیمت: {CampaignRules.Price(sku)} سکه", "خرید",
                    () => { bool bought = session.Campaign.Buy(sku); RefreshShop(); if (!bought) Label("Status").text = "خرید انجام نشد"; }));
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
                button.interactable = profile.coins >= CampaignRules.Price(sku) && profile.stock[sku] < CampaignRules.StockLimit;
            }
        }

        private void Confirm(string title, string message, string yes, Action accept) =>
            confirmation = UiKit.Modal(panel.transform, title, message, yes, () => { confirmation = null; accept(); },
                "بازگشت", () => confirmation = null);

        public void Back()
        {
            if (confirmation != null) { Destroy(confirmation); confirmation = null; return; }
            if (panel == null) return;
            if (panel.name.StartsWith(catalog.campaignShopUI.name, StringComparison.Ordinal) && shopFromCharacters) ShowCharacters();
            else if (!panel.name.StartsWith(catalog.campaignStagesUI.name, StringComparison.Ordinal)) ShowStages();
            else Close();
        }

        private void Close()
        {
            if (panel != null) Destroy(panel);
            panel = null;
            onClose?.Invoke();
        }
    }

}
