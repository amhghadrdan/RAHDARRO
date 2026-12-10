using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class MenuPresenter : MonoBehaviour
    {
        private const string ArcadeLabel = "آرکید • پیش‌فرض\nسهمیهٔ بمب با تاس آغاز";
        public GameCatalog catalog;
        public GameObject[] pages;
        public Button startButton, resumeButton, timeButton, firstButton, helpButton, soundButton;
        public Button competitiveButton, arcadeButton, charactersNext, configurationBack;
        public Button[] playerOneChoices, playerTwoChoices;
        public TMP_Text playerOneLabel, playerTwoLabel, summary, modeDescription;
        private int firstCharacter, secondCharacter, secondsPerPlayer = 120, starting = -1, page;
        private MatchMode mode=MatchMode.Arcade;
        private GameSession session;
        private GameObject modal;
        private MenuCharacter menuCharacter;
        private Button settingsButton;
        public Button stats, shop, guide, credits, exit, achievements;
        public TMP_Text coins;
        private CampaignMenu campaignMenu;
        private bool pickingOpponent;
        private CharacterPicker characterSelection;
        private ModeSelectionView modeSelection;
        private MatchSetupView matchSetup;

        public void BuildLayout(GameCatalog data)
        {
            catalog = data; UiKit.Catalog = data; pages = new GameObject[4];
            var stars=transform.parent.Find("Stars");if(stars!=null)stars.gameObject.SetActive(false);
            UiKit.Text(transform, "GameTitle", "راه در رو", .06f, .86f, .94f, .97f, 90, UiKit.Gold);
            UiKit.Text(transform, "Subtitle", "مبارزه با ربات آفلاین • یک تصمیم در هر نوبت", .04f, .80f, .96f, .86f, 29, UiKit.Muted);
            var home=ReferenceSkin.Create(transform,"ReferenceStart","Start");pages[0]=home.parent.gameObject;
            for (int i = 1; i < 4; i++) pages[i] = UiKit.Rect(transform, "SetupPage" + i, 0, .13f, 1, .79f).gameObject;
            Transform p = home;
            menuCharacter=ReferenceSkin.Character(p,catalog.visuals,0,"Idle",.02f,.19f,.55f,.61f);
            startButton = ReferenceSkin.HotButton(p,"StartSetup","",.27f,.073f,.72f,.181f);
            var play=UiKit.Rect(startButton.transform,"PlayIcon",.39f,.18f,.63f,.82f).gameObject.AddComponent<PlayTriangleGraphic>();play.color=Color.white;play.raycastTarget=false;
            resumeButton = UiKit.ButtonAt(p,"ResumeMatch","ادامهٔ مسابقه",.33f,.018f,.68f,.057f,false,23);
            settingsButton=UiKit.ButtonAt(p,"Settings","",.86f,.017f,.975f,.078f,false,37);
            var cog=UiKit.Rect(settingsButton.transform,"Gear",.20f,.20f,.80f,.80f).gameObject.AddComponent<ReferenceIconGraphic>();cog.kind=ReferenceIconGraphic.Kind.Gear;cog.color=Color.white;cog.raycastTarget=false;
            p = pages[1].transform;
            UiKit.Text(p, "Heading", "۱. انتخاب حالت", .06f, .83f, .94f, .98f, 48, UiKit.Gold);
            competitiveButton = UiKit.ButtonAt(p, "Competitive", "رقابتی\nبدون تاس؛ شخصیت‌ها هم‌قدرت", .07f, .19f, .93f, .45f, false, 35);
            arcadeButton = UiKit.ButtonAt(p, "Arcade", ArcadeLabel, .07f, .52f, .93f, .77f, true, 34);
            FitModeButtons(competitiveButton, arcadeButton);
            AddCampaignButton((RectTransform)p);
            p = pages[2].transform;
            UiKit.Text(p, "Heading", "۲. انتخاب ظاهر شخصیت‌ها", .04f, .88f, .96f, .99f, 43, UiKit.Gold);
            playerTwoChoices = BuildPlayerCard(p, 1, .49f, .85f, out playerTwoLabel);
            playerOneChoices = BuildPlayerCard(p, 0, .10f, .46f, out playerOneLabel);
            charactersNext = UiKit.ButtonAt(p, "CharactersNext", "تنظیم مسابقه", .12f, -.02f, .88f, .075f, true, 32);
            p = pages[3].transform;
            UiKit.Text(p, "Heading", "۳. تنظیم مسابقه", .04f, .83f, .96f, .99f, 47, UiKit.Gold);
            modeDescription = UiKit.Text(p, "ModeRules", "", .06f, .58f, .94f, .82f, 33, UiKit.Cyan);
            timeButton = UiKit.ButtonAt(p, "Time", "", .08f, .42f, .92f, .55f, false, 32);
            firstButton = UiKit.ButtonAt(p, "StartingPlayer", "", .08f, .25f, .92f, .38f, false, 32);
            UiKit.ButtonAt(p, "StartMatch", "شروع مسابقه", .08f, .04f, .92f, .20f, true, 42);
            summary = UiKit.Text(transform, "Footer", "", .04f, .10f, .96f, .14f, 24, UiKit.Muted);
            configurationBack = UiKit.ButtonAt(transform, "Back", "بازگشت", .05f, .025f, .32f, .08f, false, 28);
            helpButton = UiKit.ButtonAt(transform, "Help", "راهنما", .37f, .025f, .64f, .08f, false, 28);
            soundButton = UiKit.ButtonAt(transform, "Sound", "صدا", .69f, .025f, .95f, .08f, false, 25);
            for(int i=1;i<pages.Length;i++)pages[i].SetActive(false);
            transform.Find("GameTitle").gameObject.SetActive(false);transform.Find("Subtitle").gameObject.SetActive(false);
            configurationBack.gameObject.SetActive(false);helpButton.gameObject.SetActive(false);soundButton.gameObject.SetActive(false);summary.gameObject.SetActive(false);
        }
        public static void FitModeButtons(Button competitive, Button arcade)
        {
            Placement(competitive, .15f, .34f);
            Placement(arcade, .37f, .56f);
        }

        private static void Placement(Button button, float lower, float upper)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(rect.anchorMin.x, lower);
            rect.anchorMax = new Vector2(rect.anchorMax.x, upper);
        }

        public static Button AddCampaignButton(RectTransform page)
            => UiKit.ButtonAt(page, "Campaign", "مراحل • پنج محیط", .07f, .59f, .93f, .78f, true, 34);

        private void OpenCampaign()
        {
            if (catalog.campaign == null) return;
            if (campaignMenu == null) campaignMenu = gameObject.AddComponent<CampaignMenu>();
            foreach (var view in pages) view.SetActive(false);
            configurationBack.gameObject.SetActive(false);
            helpButton.gameObject.SetActive(false);
            soundButton.gameObject.SetActive(false);
            campaignMenu.Open(session, catalog, () => ShowPage(1), OpenAchievements, OpenSettings);
        }

        private Button[] BuildPlayerCard(Transform parent, int player, float y0, float y1, out TMP_Text label)
        {
            var card = UiKit.PanelAt(parent, "Player" + player + "Selection", .045f, y0, .955f, y1, UiKit.Panel);
            label = UiKit.Text(card.transform, "PlayerLabel", "", .04f, .785f, .96f, .98f, 30, player == 0 ? UiKit.Cyan : UiKit.Gold);
            var buttons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                float x = .025f + .243f * i;
                var button = UiKit.ButtonAt(card.transform, "Character" + i, "", x, .065f, x + .222f, .765f);
                DestroyImmediate(button.GetComponentInChildren<TMP_Text>().gameObject);
                UiKit.Portrait(button.transform, "Portrait", catalog.characters[i].portrait, .04f, .25f, .96f, 1.02f);
                UiKit.Text(button.transform, "Name", catalog.characters[i].displayName, .02f, .02f, .98f, .24f, 25); buttons[i] = button;
            }
            return buttons;
        }
        private void Start()
        {
            UiKit.Catalog = catalog;
            UiKit.EnsureEventSystem();
            session = GameSession.Ensure(catalog);
            GameAudio.Ensure(catalog);
            GamePreferences.ApplyGraphics();
            firstCharacter = Mathf.Clamp(PlayerPrefs.GetInt("character1", 0), 0, catalog.characters.Length - 1);
            secondCharacter = Mathf.Clamp(PlayerPrefs.GetInt("character2", 0), 0, catalog.characters.Length - 1);
            secondsPerPlayer = catalog.balance.secondsPerPlayer;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas.GetComponent<PortalCanvas>() == null) canvas.gameObject.AddComponent<PortalCanvas>();
            BuildHome();
            BuildSetupPages();
            startButton.onClick.AddListener(OpenStart);
            competitiveButton.onClick.AddListener(() => { mode = MatchMode.Competitive; ShowPage(2); });
            arcadeButton.onClick.AddListener(() => { mode = MatchMode.Arcade; ShowPage(2); });
            charactersNext.onClick.AddListener(() => ShowPage(pickingOpponent ? 3 : 2, !pickingOpponent));
            pages[3].transform.Find("StartMatch").GetComponent<Button>().onClick.AddListener(StartRequested);
            resumeButton.onClick.AddListener(ResumeSavedGame);
            configurationBack.onClick.AddListener(BackSetup);
            helpButton.onClick.AddListener(OpenRules);
            soundButton.onClick.AddListener(() => { GameAudio.Instance.Toggle(); Refresh(); });
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (stats != null)
            {
                stats.onClick.AddListener(OpenStats);
                achievements.onClick.AddListener(OpenAchievements);
                coins.GetComponentInParent<Button>(true).onClick.AddListener(OpenShop);
                shop.onClick.AddListener(OpenShop);
                guide.onClick.AddListener(OpenRules);
                credits.onClick.AddListener(OpenCredits);
                exit.onClick.AddListener(ConfirmQuit);
            }
            modeSelection.Campaign.onClick.AddListener(OpenCampaign);
            modeSelection.Back.onClick.AddListener(BackSetup);
            modeSelection.Help.onClick.AddListener(OpenRules);
            modeSelection.Sound.onClick.AddListener(() => { GameAudio.Instance.Toggle(); Refresh(); });
            if (session.ShowCampaignOnMenu)
            {
                session.ShowCampaignOnMenu = false;
                OpenCampaign();
            }
            else ShowPage(0);
            Debug.Log("ESCAPE_MENU_READY");
        }

        public static string HelpText(MatchMode mode, bool useOpeningBombQuota = false)
        {
            const string shared = "در هر نوبت یک خانه حرکت کنید یا یک دیوار بگذارید.\nبه لبهٔ مقابل برسید تا برنده شوید.\nپرش از روی مهره و بستن آخرین مسیر ممنوع است.\n";
            if (mode == MatchMode.Competitive) return shared + "رقابتی: بدون تاس و بمب؛ همهٔ شخصیت‌ها برابرند.";
            if (useOpeningBombQuota)
                return shared + "اختلاف دو تاس آغاز، سهمیهٔ بمب را تعیین می‌کند.\nهر بار استفاده از بمب یک سهمیه و یک نوبت مصرف می‌کند.";
            return shared + "تاس شارژ بمب می‌دهد. بمب شارژ و یک نوبت مصرف می‌کند.";
        }

        private void ShowPage(int value, bool opponent = false)
        {
            bool animate = page != value || pickingOpponent != opponent;
            page = Mathf.Clamp(value, 0, pages.Length - 1);
            pickingOpponent = opponent;
            for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);
            Refresh();
            if (animate) PortalTheme.Entrance((RectTransform)pages[page].transform, 0);
            var events = EventSystem.current;
            if (events != null && (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.activeInHierarchy))
            {
                var focus = page switch { 0 => startButton, 1 => arcadeButton, 2 => charactersNext, _ => timeButton };
                if (focus != null && focus.isActiveAndEnabled) events.SetSelectedGameObject(focus.gameObject);
            }
        }

        private void BackSetup()
        {
            if (page == 2 && pickingOpponent) ShowPage(2);
            else ShowPage(page - 1, page == 3);
        }

        private void OpenStart()
        {
            GameAudio.Instance?.Play("start");
            ShowPage(1);
        }

        private bool HasCampaignSave => !string.IsNullOrEmpty(session.Campaign.Profile.activeMatch);

        private void ResumeSavedGame()
        {
            if (modal != null) return;
            void Load(bool campaign)
            {
                modal = null;
                bool resumed = campaign ? session.ResumeCampaign() : session.Resume();
                if (resumed) MatchLoading.Open(transform, catalog);
                else
                {
                    var failed = new PortalDialog(transform, "Notice", "ادامهٔ بازی", ReferenceIconGraphic.Kind.Home, UiKit.Gold);
                    failed.Description("ذخیرهٔ بازی باز نشد.");
                    modal = failed.CloseAction("بازگشت", () => { modal = null; Refresh(); });
                }
            }

            if (session.HasSavedMatch && HasCampaignSave)
            {
                var selection = new PortalDialog(transform, "ResumeSelection", "ادامهٔ بازی", ReferenceIconGraphic.Kind.Play, UiKit.Cyan);
                Detail(selection.Content, "ResumeContext", "دو ذخیرهٔ آمادهٔ ادامه", 0, .66f, 1, .99f, 34, PortalTheme.Mist);
                modal = selection.Choose("ادامهٔ دوئل", () => Load(false), "ادامهٔ مرحله", () => Load(true), () => modal = null);
            }
            else Load(HasCampaignSave);
        }

        private void BuildSetupPages()
        {
            int defaultSeconds = catalog.balance.secondsPerPlayer;
            modeSelection = new ModeSelectionView(transform, catalog, Duration(defaultSeconds));
            UseSetupPage(1, modeSelection.Root);
            modeSelection.QuickStart.onClick.AddListener(() => StartRequested(MatchMode.Arcade, defaultSeconds, 0));
            arcadeButton = modeSelection.Arcade;
            competitiveButton = modeSelection.Competitive;

            var characters = ReplacePage(2, "انتخاب شخصیت شما", "مهندس", "Characters");
            characterSelection = new CharacterPicker(characters, catalog, "Character", SelectCharacter);
            playerOneChoices = playerTwoChoices = characterSelection.Cards;
            charactersNext = UiKit.ButtonAt(characters, "CharactersNext", "انتخاب ربات", .40f, .045f, .94f, .112f, true, 31);

            matchSetup = new MatchSetupView(transform, pages[3].name + "Live", catalog, Duration,
                seconds => { secondsPerPlayer = seconds; Refresh(); },
                starter => { starting = starter; Refresh(); });
            UseSetupPage(3, matchSetup.Root);
            modeDescription = matchSetup.ModeRules;
            if (configurationBack != null) configurationBack.gameObject.SetActive(false);
            if (helpButton != null) helpButton.gameObject.SetActive(false);
            if (soundButton != null) soundButton.gameObject.SetActive(false);
            configurationBack = UiKit.ButtonAt(transform, "Back", "بازگشت", .06f, .045f, .35f, .112f, false, 29);
            helpButton = UiKit.ButtonAt(transform, "Help", "راهنما", .363f, .045f, .65f, .112f, false, 29);
            soundButton = UiKit.ButtonAt(transform, "Sound", "", .662f, .045f, .94f, .112f, false, 27);
            summary.gameObject.SetActive(false);
        }

        private RectTransform ReplacePage(int index, string title, string subtitle, string background = "Home")
        {
            var root = UiKit.ScreenPanel(transform, pages[index].name + "Live", title, subtitle, background);
            UseSetupPage(index, root);
            return root;
        }

        private void UseSetupPage(int index, RectTransform replacement)
        {
            var previous = pages[index];
            previous.SetActive(false);
            Destroy(previous);
            pages[index] = replacement.gameObject;
            replacement.gameObject.SetActive(false);
        }

        private static string Duration(int seconds) => seconds % 60 == 0
            ? $"{ModeSelectionView.PersianDigits(seconds / 60)} دقیقه"
            : $"{ModeSelectionView.PersianDigits(seconds)} ثانیه";

        private void SelectCharacter(int id)
        {
            if (pickingOpponent) secondCharacter = id;
            else firstCharacter = id;
            PlayerPrefs.SetInt(pickingOpponent ? "character2" : "character1", id);
            PlayerPrefs.Save();
        }

        public void PreviewPage(int value)
        {
            if (UnityEngine.Application.isPlaying) return;
            ShowPage(value);
        }

        private void Refresh()
        {
            if (characterSelection == null) return;
            if (menuCharacter != null && page == 0) menuCharacter.Configure(catalog.visuals, firstCharacter, "Idle");
            if (coins != null) coins.text = session.Campaign.Profile.coins.ToString();

            characterSelection.Show(pickingOpponent ? secondCharacter : firstCharacter,
                pickingOpponent ? "انتخاب شخصیت ربات" : "انتخاب شخصیت شما");
            UiKit.Label(charactersNext, pickingOpponent ? "تنظیم مسابقه" : "انتخاب ربات");
            matchSetup.Refresh(catalog.balance.CreateConfig(mode), firstCharacter, secondCharacter, secondsPerPlayer, starting);
            configurationBack.gameObject.SetActive(page >= 2);
            helpButton.gameObject.SetActive(page == 3);
            soundButton.gameObject.SetActive(page == 3);
            bool muted = GameAudio.Instance.Muted;
            modeSelection.SetMuted(muted);
            UiKit.Label(soundButton, muted ? "صدا: خاموش" : "صدا: روشن");
            bool duelSave = session.HasSavedMatch;
            bool campaignSave = HasCampaignSave;
            resumeButton.gameObject.SetActive(duelSave || campaignSave);
            UiKit.Label(resumeButton, duelSave && campaignSave ? "ادامهٔ بازی" : campaignSave ? "ادامهٔ مرحله" : "ادامهٔ مسابقه");
        }

        private void OpenAchievements()
        {
            if (modal != null) return;
            int stages = CompletedStages();
            var dialog = new PortalDialog(transform, "AchievementsPanel", "دستاوردها", ReferenceIconGraphic.Kind.Star, UiKit.Gold, true);
            Achievement(dialog.Content, "FirstWin", "اولین پیروزی", session.Experience > 0 || stages > 0 ? 1 : 0, 1, .685f);
            Achievement(dialog.Content, "FiveStages", "پنج مرحله", Mathf.Min(stages, 5), 5, .352f);
            Achievement(dialog.Content, "FullCampaign", "پایان کمپین", stages, CampaignRules.StageCount, .019f);
            modal = dialog.TwoActions("آمار", () => { modal = null; OpenStats(); }, "بازگشت", () => modal = null);
        }

        private void OpenStats()
        {
            if (modal != null) return;
            var profile = session.Campaign.Profile;
            var dialog = new PortalDialog(transform, "PlayerStats", "آمار بازیکن", ReferenceIconGraphic.Kind.Bars, UiKit.Cyan, true);
            Metric(dialog.Content, "Level", "سطح", PlayerProgression.LevelForExperience(session.Experience).ToString(), .518f, .52f, UiKit.Gold);
            Metric(dialog.Content, "Experience", "تجربهٔ مسابقه", session.Experience.ToString(), 0, .52f, UiKit.Cyan);
            Metric(dialog.Content, "Stages", "مراحل کامل‌شده", $"{CompletedStages()} / {CampaignRules.StageCount}", .518f, .013f, UiKit.Cyan);
            Metric(dialog.Content, "Coins", "سکه", profile.coins.ToString(), 0, .013f, UiKit.Gold);
            modal = dialog.TwoActions("سازندگان", () => { modal = null; OpenCredits(); }, "بازگشت", () => modal = null);
        }

        private void OpenShop()
        {
            pages[page].SetActive(false);
            if (campaignMenu == null) campaignMenu = gameObject.AddComponent<CampaignMenu>();
            campaignMenu.OpenShop(session, catalog, () => { pages[page].SetActive(true); Refresh(); });
        }

        private void OpenCredits()
        {
            if (modal != null) return;
            var dialog = new PortalDialog(transform, "CreditsPanel", "سازندگان", ReferenceIconGraphic.Kind.Diamond, UiKit.Gold, true);
            var wordmark = UiKit.Text(dialog.Content, "Team", "BEYOND", .14f, .733f, .86f, .995f, 64, UiKit.Gold, false);
            wordmark.fontStyle = FontStyles.Bold;
            wordmark.characterSpacing = 8;
            string[] members = { "محمد متین روزبهانی", "علی صابری", "امیرحسین قدردان", "نیایش دنیادیده", "آرزو کاظملو" };
            var plaque = UiKit.PanelAt(dialog.Content, "TeamRoster", .04f, .003f, .96f, .715f, new Color(.029f, .11f, .144f));
            plaque.raycastTarget = false;
            for (int i = 0; i < members.Length; i++)
            {
                float y = .783f - i * .184f;
                var name = UiKit.Text(plaque.transform, "Name" + i, members[i], .085f, y, .915f, y + .169f, 36, PortalTheme.Mist);
                name.enableAutoSizing = true;
                name.fontSizeMin = 23;
                name.fontSizeMax = 36;
            }
            modal = dialog.CloseAction("بازگشت", () => modal = null);
        }

        private void OpenRules()
        {
            if (modal != null) return;
            var dialog = new PortalDialog(transform, "RulesPanel", "راهنمای بازی", ReferenceIconGraphic.Kind.Back, UiKit.Cyan, true);
            GuideRow(dialog.Content, "Goal", "مقصد", "مهره را به لبهٔ مقابل برسانید.", ReferenceIconGraphic.Kind.Star, .755f);
            GuideRow(dialog.Content, "Turn", "نوبت", "یک خانه حرکت کنید یا دیوار بگذارید. برای هر دو مهره مسیری باز بماند.",
                ReferenceIconGraphic.Kind.Arrow, .505f);
            if (page == 3 && mode == MatchMode.Arcade)
            {
                GuideRow(dialog.Content, "Arcade", "تاس آغاز", "اختلاف دو تاس سهمیهٔ بمب را تعیین می‌کند.", ReferenceIconGraphic.Kind.Dice, .255f);
                GuideRow(dialog.Content, "Bomb", "بمب", "هر بمب یک سهمیه و یک نوبت مصرف می‌کند.", ReferenceIconGraphic.Kind.Diamond, .005f);
            }
            else if (page == 3)
            {
                GuideRow(dialog.Content, "Competitive", "رقابتی", "دو مهره توان برابر دارند. در هر نوبت حرکت یا دیوار را انتخاب کنید.",
                    ReferenceIconGraphic.Kind.Bars, .255f);
                GuideRow(dialog.Content, "Route", "خانهٔ مجاور", "مسیر از روی دیوار یا خانهٔ اشغال‌شده عبور نمی‌کند.",
                    ReferenceIconGraphic.Kind.Back, .005f);
            }
            else
            {
                GuideRow(dialog.Content, "Duel", "دوئل", "تاس آغاز در آرکید سهمیهٔ بمب می‌دهد. رقابتی بدون تاس و بمب است.",
                    ReferenceIconGraphic.Kind.Dice, .255f);
                GuideRow(dialog.Content, "Campaign", "کمپین", "کارت هر مرحله هدف و اثر زمین را نشان می‌دهد.",
                    ReferenceIconGraphic.Kind.Diamond, .005f);
            }
            modal = dialog.CloseAction("فهمیدم", () => modal = null);
        }

        private int CompletedStages() => System.Array.FindAll(session.Campaign.Profile.completed, done => done).Length;

        private static TMP_Text Detail(Transform parent, string name, string text, float x0, float y0, float x1, float y1,
            float size, Color tint)
        {
            var detail = UiKit.Text(parent, name, text, x0, y0, x1, y1, size, tint);
            detail.alignment = TextAlignmentOptions.Right;
            detail.enableAutoSizing = true;
            detail.fontSizeMin = size * .72f;
            detail.fontSizeMax = size;
            return detail;
        }

        private static void Metric(Transform parent, string name, string label, string value, float x, float y, Color accent)
        {
            var tile = UiKit.PanelAt(parent, name, x, y, x + .482f, y + .472f, new Color(.037f, .139f, .178f));
            tile.raycastTarget = false;
            UiKit.Accent(tile, accent);
            var amount = UiKit.Text(tile.transform, "Value", value, .045f, .32f, .955f, .93f, 62, accent, false);
            amount.fontStyle = FontStyles.Bold;
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 34;
            amount.fontSizeMax = 62;
            var caption = Detail(tile.transform, "Label", label, .03f, .048f, .97f, .34f, 33, PortalTheme.Mist);
            caption.alignment = TextAlignmentOptions.Center;
        }

        private static void Achievement(Transform parent, string name, string title, int progress, int total, float y)
        {
            bool earned = progress >= total;
            Color accent = earned ? UiKit.Gold : UiKit.Muted;
            var row = UiKit.PanelAt(parent, name, 0, y, 1, y + .293f, new Color(.033f, .129f, .165f));
            row.raycastTarget = false;
            UiKit.Accent(row, accent);
            ReferenceIconGraphic.Add(row.transform, "Seal", ReferenceIconGraphic.Kind.Star, .83f, .21f, .965f, .79f).color = accent;
            Detail(row.transform, "Name", title, .25f, .49f, .81f, .94f, 37, PortalTheme.Mist);
            var status = Detail(row.transform, "Progress", earned ? "کامل شد" : $"{progress} از {total}", .035f, .49f, .34f, .92f, 28, accent);
            status.alignment = TextAlignmentOptions.Left;
            var track = UiKit.PanelAt(row.transform, "Track", .06f, .233f, .80f, .33f, new Color(.012f, .043f, .069f), false);
            track.raycastTarget = false;
            if (progress > 0)
                PortalTheme.Shade(track.transform, "ProgressFill", 0, 1, new Color(.15f, .43f, .44f), earned ? UiKit.Gold : UiKit.Cyan,
                    0, (float)progress / total);
        }

        private static void GuideRow(Transform parent, string name, string title, string body, ReferenceIconGraphic.Kind icon, float y)
        {
            var row = UiKit.PanelAt(parent, name, 0, y, 1, y + .227f, new Color(.033f, .118f, .155f), false);
            row.raycastTarget = false;
            ReferenceIconGraphic.Add(row.transform, "Symbol", icon, .855f, .18f, .964f, .82f).color = UiKit.Gold;
            Detail(row.transform, "Name", title, .035f, .555f, .832f, .963f, 34, UiKit.Gold);
            Detail(row.transform, "Body", body, .04f, .031f, .832f, .55f, 29, PortalTheme.Mist);
        }

        private void ClosePanel()
        {
            modal.SetActive(false);
            Destroy(modal);
            modal = null;
        }

        private void ConfirmQuit()
        {
            if (modal != null) return;
            modal = PortalDialog.Confirm(transform, "خروج از بازی؟", "می‌خواهید بازی را ببندید؟", "خروج", () =>
            {
                modal = null;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                UnityEngine.Application.Quit();
#endif
            }, "بازگشت", () => modal = null, ReferenceIconGraphic.Kind.Exit, new Color(1f, .63f, .37f), caution: true);
        }

        private void OpenSettings()
        {
            if (modal != null) return;
            bool fromCampaign = campaignMenu != null && campaignMenu.IsOpen;
            bool resumeHomePortrait = menuCharacter != null && menuCharacter.isActiveAndEnabled;
            if (resumeHomePortrait) menuCharacter.gameObject.SetActive(false);
            modal = ReferenceSettings.Open(transform, catalog, firstCharacter, () =>
            {
                modal = null;
                if (resumeHomePortrait) menuCharacter.gameObject.SetActive(true);
                if (!fromCampaign) Refresh();
            }).gameObject;
        }
        private void StartRequested() => StartRequested(mode, secondsPerPlayer, starting);

        private void StartRequested(MatchMode selectedMode, int selectedSeconds, int selectedStarter)
        {
            if (modal != null) return;
            void BeginSelection() => Begin(selectedMode, selectedSeconds, selectedStarter);
            if (session.HasSavedMatch)
                modal = PortalDialog.Confirm(transform, "مسابقهٔ تازه؟", "مسابقهٔ ناتمام جایگزین می‌شود.",
                    "شروع تازه", BeginSelection, "بازگشت", () => modal = null, caution: true);
            else BeginSelection();
        }

        private void Begin(MatchMode selectedMode, int selectedSeconds, int selectedStarter)
        {
            modal = null;
            var config = catalog.balance.CreateConfig(selectedMode);
            config.rulesVersion = 3;
            config.solo = true;
            config.totalSeconds = selectedSeconds * 2;
            config.useOpeningBombQuota = selectedMode == MatchMode.Arcade;
            config.firstPlayer = selectedStarter < 0 ? Random.Range(0, 2) : selectedStarter;
            config.characters = new[] { firstCharacter, secondCharacter };
            PlayerPrefs.SetInt("character1", firstCharacter); PlayerPrefs.SetInt("character2", secondCharacter); PlayerPrefs.Save();
            session.NewMatch(config, trackProgression: true); MatchLoading.Open(transform, catalog);
        }
        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape) || GetComponentInChildren<MatchLoading>() != null) return;
            if (modal != null)
            {
                var settings = modal.GetComponent<ReferenceSettings>();
                if (settings != null) { settings.Back(); return; }
                ClosePanel();
                if (campaignMenu == null || !campaignMenu.IsOpen) ShowPage(page);
                return;
            }
            if (campaignMenu != null && campaignMenu.IsOpen) { campaignMenu.Back(); return; }
            if (page == 0) ConfirmQuit();
            else BackSetup();
        }
    }
}
