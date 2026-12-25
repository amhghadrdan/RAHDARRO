using System;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EscapeWay.Presentation
{
    public sealed partial class CampaignMenu : MonoBehaviour
    {
        private enum Screen { Maps, Stages, Characters, Shop }

        private static readonly int[] Times = { 180, 240, 300 };
        private GameSession session;
        private GameCatalog catalog;
        private GameObject panel, confirmation;
        private Action onClose, openAchievements, openSettings, returnFromShop;
        private Screen screen;
        private readonly int[] selectedStages = new int[Enum.GetValues(typeof(CampaignEnvironment)).Length];
        private GameSession campaignPositionSession;
        private Action cancelConfirmation;
        private int stage, seconds, choice, map, newlyOpened;
        private bool shopInMatch;
        private Action<int> selectMap;
        public int SelectedMap => map;
        private bool DuelAvailable(int index) => PlayerProgression.CanEnterDuel(index, session.Level);
        private bool MapAvailable(CampaignStage first) => session.Campaign.Profile.IsUnlocked(first.number) ||
            DuelAvailable((int)first.environment);
        public bool IsOpen => panel != null;

        public void Open(GameSession game, GameCatalog data, Action closed, Action achievements, Action settings, Action<int> select = null, int selectedMap = -1)
        {
            if (panel != null) return;
            session = game;
            catalog = data;
            onClose = closed;
            openAchievements = achievements;
            openSettings = settings;
            selectMap = select;

            var profile = game.Campaign.Profile;
            int requestedStage = game.CampaignStageToSelect;
            game.CampaignStageToSelect = 0;
            var saved = game.Campaign.ActiveMatch()?.config;
            var previous = game.Engine?.State.config;
            if (campaignPositionSession != game)
            {
                campaignPositionSession = game;
                Array.Clear(selectedStages, 0, selectedStages.Length);
                var latest = catalog.campaign.stages.Last(item => profile.IsUnlocked(item.number));
                stage = latest.number;
                map = (int)(saved?.campaign?.environment ?? latest.environment);
                seconds = 240;
                choice = -1;
                lastRevealedStage = 0;
            }

            newlyOpened = profile.lastReward.nextStage;
            if (!profile.IsUnlocked(newlyOpened) || profile.completed[newlyOpened - 1]) newlyOpened = 0;

            if (selectMap != null)
            {
                if (selectedMap >= 0) map = selectedMap;
                ShowMaps();
                return;
            }

            if (selectedMap >= 0) map = selectedMap;
            int target = requestedStage;
            if (saved?.campaign != null && (int)saved.campaign.environment == map) target = saved.campaign.number;
            if (profile.IsUnlocked(target))
            {
                SelectStage(target);
                map = (int)catalog.campaign.Stage(stage).environment;
                var match = saved ?? previous;
                if (match?.campaign != null && (saved != null || requestedStage > 0))
                {
                    if (Array.IndexOf(Times, match.totalSeconds) >= 0) seconds = match.totalSeconds;
                    if (match.characters != null && match.characters.Length > 0) choice = match.characters[0];
                }
                ShowStages();
                return;
            }
            OpenStages();
        }

        private void SelectStage(int number)
        {
            stage = number;
            selectedStages[(int)catalog.campaign.Stage(number).environment] = number;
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

        private void OpenStages()
        {
            var profile = session.Campaign.Profile;
            var levels = StagesForMap(map);
            var unlocked = levels.LastOrDefault(item => profile.IsUnlocked(item.number));
            if (unlocked == null) return;
            int remembered = selectedStages[map];
            if (remembered == 0 && levels.Any(item => item.number == stage)) remembered = stage;
            SelectStage(profile.IsUnlocked(remembered) ? remembered : unlocked.number);
            ShowStages();
        }

        private void ShowCharacters()
        {
            var definition = catalog.campaign.Stage(stage);
            var profile = session.Campaign.Profile;
            if (Array.IndexOf(definition.characters, choice) < 0) choice = definition.characters[0];
            var root = Show(Screen.Characters, "CampaignCharacterSelection", "انتخاب شخصیت مرحله",
                catalog.characters[choice].displayName, "Characters");
            var picker = new CharacterPicker(root, catalog, "Choice", id => choice = id,
                id => Array.IndexOf(definition.characters, id) >= 0, id =>
                {
                    int xp = profile.experience[id], tier = CampaignRules.Tier(xp);
                    return tier == 3 ? $"سطح شخصیت {tier} • {xp} تجربه" :
                        $"سطح شخصیت {tier} • {xp} از {CampaignRules.ExperienceForTier(tier + 1)} تجربه برای ارتقا";
                });
            picker.Show(choice, "انتخاب شخصیت مرحله");
            UiKit.Text(root, "StageContext", $"{CampaignText.Environment(definition)} • مرحلهٔ {stage} • {seconds / 60} دقیقه زمان کل",
                .06f, .122f, .94f, .18f, 25, PortalTheme.Mist);
            AddBack(root, .06f, .35f, .035f, .108f);
            UiKit.ButtonAt(root, "Start", "شروع مرحله", .39f, .035f, .94f, .108f, true, 32).onClick.AddListener(() =>
            {
                if (GetComponentInChildren<MatchLoading>() != null) return;
                if (session.StartCampaign(stage, choice, seconds)) MatchLoading.Open(transform, catalog);
                else Confirm("شروع مرحله ممکن نشد", "مرحلهٔ ذخیره‌شده یا شرایط باز شدن مرحله را بررسی کنید.", "بازگشت", () => {});
            });
        }

        private void AddBack(Transform root, float x0, float x1, float y0, float y1) =>
            UiKit.ButtonAt(root, "Back", "بازگشت", x0, y0, x1, y1, false, 28).onClick.AddListener(Back);

        private void AddSettings(Transform parent, string name, float x0, float y0, float x1, float y1, float size)
        {
            if (openSettings == null) return;
            var settings = UiKit.ButtonAt(parent, name, "تنظیمات", x0, y0, x1, y1, false, size);
            settings.GetComponent<ButtonVisualState>().SetRole(ButtonVisualState.Role.White);
            settings.GetComponentInChildren<TMPro.TMP_Text>().color = PortalTheme.Ink;
            settings.onClick.AddListener(() => OpenOverlay(openSettings));
        }

        private void OpenOverlay(Action open)
        {
            if (open == null) return;
            open();
            // Give the overlay keyboard focus before the next navigation event reaches the menu beneath it.
            var close = transform.Find("ReferenceSettings/CloseSettings") ?? transform.Find("ModalOverlay/Dialog/Cancel");
            EventSystem.current?.SetSelectedGameObject(close == null ? null : close.gameObject);
        }

        private void Confirm(string title, string message, string yes, Action accept, Action canceled = null)
        {
            if (confirmation != null) return;
            cancelConfirmation = canceled;
            var owner = panel;
            GameObject dialog = null;
            bool IsCurrent() => owner != null && owner.activeInHierarchy && dialog != null && confirmation == dialog;
            confirmation = dialog = UiKit.Modal(panel.transform, title, message, yes, () =>
            {
                if (!IsCurrent()) return;
                confirmation = null;
                cancelConfirmation = null;
                accept();
            }, "بازگشت", () =>
            {
                if (!IsCurrent()) return;
                confirmation = null;
                cancelConfirmation = null;
                canceled?.Invoke();
            });
            var cancel = confirmation.transform.Find("Dialog/Cancel").gameObject;
            EventSystem.current?.SetSelectedGameObject(cancel);
        }

        public void Back()
        {
            if (confirmation != null)
            {
                confirmation.SetActive(false);
                Destroy(confirmation);
                confirmation = null;
                var canceled = cancelConfirmation;
                cancelConfirmation = null;
                canceled?.Invoke();
                return;
            }
            if (panel == null || GetComponentInChildren<MatchLoading>() != null) return;
            switch (screen)
            {
                case Screen.Shop: returnFromShop?.Invoke(); break;
                case Screen.Characters: ShowStages(); break;
                case Screen.Stages: Close(); break;
                default: Close(); break;
            }
        }

        private void RemovePanel()
        {
            if (panel == null) return;
            panel.SetActive(false);
            Destroy(panel);
            panel = null;
            confirmation = null;
            cancelConfirmation = null;
        }

        private void Close()
        {
            RemovePanel();
            shopInMatch = false;
            onClose?.Invoke();
        }
    }
}
