using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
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
        private Button[] timeChoices, starterChoices;
        private int[] timeOptions;
        private readonly Image[] setupPortraits = new Image[2];
        private readonly TMP_Text[] setupNames = new TMP_Text[2];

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
        }

        private void BackSetup()
        {
            if (page == 2 && pickingOpponent) ShowPage(2);
            else ShowPage(page - 1, page == 3);
        }

        private void OpenStart()
        {
            ShowPage(1);
        }

        private bool HasCampaignSave => !string.IsNullOrEmpty(session.Campaign.Profile.activeMatch);

        private void ResumeSavedGame()
        {
            void Load(bool campaign)
            {
                modal = null;
                bool resumed = campaign ? session.ResumeCampaign() : session.Resume();
                if (resumed) MatchLoading.Open(transform, catalog);
                else modal = UiKit.Notice(transform, "ادامهٔ بازی", "ذخیرهٔ بازی باز نشد.", "بازگشت", () => { modal = null; Refresh(); });
            }

            if (session.HasSavedMatch && HasCampaignSave)
                modal = UiKit.Modal(transform, "ادامهٔ بازی", "یک مسابقه و یک مرحلهٔ کمپین ذخیره شده‌اند.",
                    "ادامهٔ دوئل", () => Load(false), "ادامهٔ مرحله", () => Load(true));
            else Load(HasCampaignSave);
        }

        private void BuildSetupPages()
        {
            int defaultSeconds = catalog.balance.secondsPerPlayer;
            modeSelection = new ModeSelectionView(transform, catalog, Duration(defaultSeconds));
            UseSetupPage(1, modeSelection.Root);
            modeSelection.QuickStart.onClick.AddListener(() =>
            {
                mode = MatchMode.Arcade;
                secondsPerPlayer = defaultSeconds;
                starting = 0;
                StartRequested();
            });
            arcadeButton = modeSelection.Arcade;
            competitiveButton = modeSelection.Competitive;

            var characters = ReplacePage(2, "انتخاب شخصیت شما", "مهندس", "Characters");
            characterSelection = new CharacterPicker(characters, catalog, "Character", SelectCharacter);
            playerOneChoices = playerTwoChoices = characterSelection.Cards;
            charactersNext = UiKit.ButtonAt(characters, "CharactersNext", "انتخاب ربات", .40f, .045f, .94f, .112f, true, 31);

            var setup = ReplacePage(3, "تنظیم مسابقه", "دوئل آفلاین با ربات", "Settings");
            var sides = UiKit.PanelAt(setup, "MatchCast", .06f, .692f, .94f, .82f, PortalTheme.Ink);
            for (int i = 0; i < setupPortraits.Length; i++)
            {
                float x = i * .50f;
                setupPortraits[i] = UiKit.Portrait(sides.transform, "SidePortrait" + i, catalog.characters[i].portrait, x + .012f, .10f, x + .19f, .926f);
                setupNames[i] = UiKit.Text(sides.transform, "SideName" + i, "", x + .187f, .07f, x + .492f, .93f, 27,
                    i == 0 ? UiKit.Cyan : UiKit.Gold);
                setupNames[i].enableAutoSizing = true; setupNames[i].fontSizeMin = 18; setupNames[i].fontSizeMax = 27;
            }
            var rules = UiKit.PanelAt(setup, "RulesPanel", .06f, .544f, .94f, .679f, PortalTheme.Ink);
            modeDescription = UiKit.Text(rules.transform, "ModeRules", "", .05f, .09f, .95f, .92f, 35, UiKit.Cyan);
            modeDescription.enableAutoSizing = true; modeDescription.fontSizeMin = 24; modeDescription.fontSizeMax = 35;
            var timeHeading = UiKit.Text(setup, "TimeHeading", "زمان هر نفر", .06f, .48f, .94f, .533f, 34, UiKit.Gold);
            timeOptions = defaultSeconds == 180 || defaultSeconds == 300
                ? new[] { 120, 180, 300 } : new[] { defaultSeconds, 180, 300 };
            timeChoices = new Button[timeOptions.Length];
            starterChoices = new Button[3];
            var firstHeading = UiKit.Text(setup, "FirstHeading", "شروع‌کننده", .06f, .327f, .94f, .381f, 34, UiKit.Gold);
            string[] starters = { "شما", "ربات", "تصادفی" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                float x = .65f - i * .292f;
                timeChoices[i] = UiKit.ButtonAt(setup, i == 1 ? "Time" : "TimeChoice" + i, Duration(timeOptions[i]),
                    x, .399f, x + .284f, .468f, false, 29);
                timeChoices[i].onClick.AddListener(() => { secondsPerPlayer = timeOptions[index]; Refresh(); });
                starterChoices[i] = UiKit.ButtonAt(setup, i == 0 ? "StartingPlayer" : "StarterChoice" + i, starters[i],
                    x, .248f, x + .284f, .316f, false, 29);
                starterChoices[i].onClick.AddListener(() => { starting = index == 2 ? -1 : index; Refresh(); });
            }
            var ready = UiKit.ButtonAt(setup, "StartMatch", "شروع مسابقه", .06f, .135f, .94f, .222f, true, 41);
            PortalTheme.Responsive(setup, wide =>
            {
                PortalTheme.Place(sides, .06f, wide ? .255f : .692f, wide ? .364f : .94f, .82f);
                PortalTheme.Place(rules, wide ? .392f : .06f, .544f, .94f, wide ? .82f : .679f);
                PortalTheme.Place(timeHeading, wide ? .392f : .06f, .48f, .94f, .533f);
                PortalTheme.Place(firstHeading, wide ? .392f : .06f, .327f, .94f, .381f);
                PortalTheme.Place(ready, wide ? .392f : .06f, .135f, .94f, .222f);
                for (int i = 0; i < 3; i++)
                {
                    float x = wide ? .762f - i * .183f : .65f - i * .292f;
                    float width = wide ? .172f : .284f;
                    PortalTheme.Place(timeChoices[i], x, .399f, x + width, .468f);
                    PortalTheme.Place(starterChoices[i], x, .248f, x + width, .316f);
                }
                for (int i = 0; i < setupPortraits.Length; i++)
                {
                    float x = i * .50f;
                    PortalTheme.Place(setupPortraits[i], x + .012f, wide ? .22f : .10f, x + (wide ? .485f : .19f), .926f);
                    PortalTheme.Place(setupNames[i], x + (wide ? .025f : .187f), .07f, x + .492f, wide ? .224f : .93f);
                }
            });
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

        private static string Duration(int seconds) => seconds % 60 == 0 ? $"{seconds / 60} دقیقه" : $"{seconds} ثانیه";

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
            var config = catalog.balance.CreateConfig(mode);
            setupPortraits[0].sprite = catalog.characters[firstCharacter].portrait;
            setupPortraits[1].sprite = catalog.characters[secondCharacter].portrait;
            setupNames[0].text = "شما\n" + catalog.characters[firstCharacter].displayName;
            setupNames[1].text = "ربات\n" + catalog.characters[secondCharacter].displayName;
            modeDescription.text = (mode == MatchMode.Arcade ? "آرکید • تاس آغاز برای سهمیهٔ بمب" : "رقابتی • بدون تاس و بمب")
                + $"\nمقصد: لبهٔ مقابل\n{config.initialWalls} دیوار برای هر نفر • یک حرکت یا دیوار در هر نوبت";
            for (int i = 0; i < timeChoices.Length; i++)
            {
                UiKit.Select(timeChoices[i], timeOptions[i] == secondsPerPlayer);
                UiKit.Select(starterChoices[i], starting == (i == 2 ? -1 : i));
            }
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
            var p=session.Campaign.Profile;
            int n=System.Array.FindAll(p.completed,x=>x).Length;
            string t=$"اولین پیروزی: {(session.Experience>0||n>0?"انجام شد":"در انتظار")}\nپنج مرحله: {Mathf.Min(n,5)} از 5\nپایان کمپین: {n} از 10";
            modal=UiKit.Modal(transform,"دستاوردها",t,"آمار",OpenStats,"بازگشت",()=>modal=null);
        }
        private void OpenStats()
        {
            var profile = session.Campaign.Profile;
            int stages = System.Array.FindAll(profile.completed, done => done).Length;
            string text = $"مراحل کامل‌شده: {stages} از ۱۰\nسکه: {profile.coins}\nتجربهٔ مسابقه: {session.Experience}\nسطح: {PlayerProgression.LevelForExperience(session.Experience)}";
            modal = UiKit.Modal(transform, "آمار بازیکن", text, "سازندگان", OpenCredits, "بازگشت", () => modal = null);
        }

        private void OpenShop()
        {
            pages[page].SetActive(false);
            if (campaignMenu == null) campaignMenu = gameObject.AddComponent<CampaignMenu>();
            campaignMenu.OpenShop(session, catalog, () => { pages[page].SetActive(true); Refresh(); });
        }

        private void OpenCredits()
        {
            modal = UiKit.Notice(transform, "سازندگان",
                "تیم Beyond\nمحمد متین روزبهانی\nعلی صابری\nامیرحسین قدردان\nنیایش دنیادیده\nآرزو کاظملو",
                "بازگشت", () => modal = null);
        }

        private void OpenRules()
        {
            string rules = page == 3 ? HelpText(mode, mode == MatchMode.Arcade) :
                "دوئل آفلاین با ربات\nآرکید: تاس آغاز سهمیهٔ بمب را تعیین می‌کند.\nرقابتی: یک حرکت یا دیوار در هر نوبت، بدون تاس و بمب.\n\nکمپین: هدف و اثر زمین برای هر مرحله روی کارت آن دیده می‌شود.";
            modal = UiKit.Notice(transform, "راهنمای بازی", rules, "فهمیدم", () => modal = null);
        }

        private void ClosePanel()
        {
            Destroy(modal);
            modal = null;
        }

        private void ConfirmQuit()
        {
            modal = UiKit.Modal(transform, "خروج از بازی؟", "", "خروج", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                UnityEngine.Application.Quit();
#endif
            }, "بازگشت", () => modal = null);
        }

        private void OpenSettings()
        {
            if(modal!=null)return;
            bool fromCampaign = campaignMenu != null && campaignMenu.IsOpen;
            if (!fromCampaign) pages[page].SetActive(false);
            modal = ReferenceSettings.Open(transform, catalog, firstCharacter, () =>
            {
                modal = null;
                if (!fromCampaign) { pages[page].SetActive(true); Refresh(); }
            }).gameObject;
        }
        private void StartRequested()
        {
            if (modal != null) return;
            if (session.HasSavedMatch) modal = UiKit.Modal(transform, "مسابقهٔ تازه؟", "مسابقهٔ ناتمام جایگزین می‌شود.", "شروع تازه", Begin, "بازگشت", () => modal = null);
            else Begin();
        }
        private void Begin()
        {
            var config = catalog.balance.CreateConfig(mode); config.rulesVersion=3;config.solo=true; config.totalSeconds = secondsPerPlayer * 2;
            config.useOpeningBombQuota = mode == MatchMode.Arcade;
            config.firstPlayer = starting < 0 ? Random.Range(0, 2) : starting; config.characters = new[] { firstCharacter, secondCharacter };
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
