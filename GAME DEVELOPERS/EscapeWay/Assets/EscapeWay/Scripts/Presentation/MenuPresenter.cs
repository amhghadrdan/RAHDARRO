using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class MenuPresenter : MonoBehaviour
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
        private CampaignMenu campaignMenu;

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
            foreach (string name in new[] { "GameTitle", "Subtitle", "Footer", "Back", "Help", "Sound" })
                transform.Find(name).gameObject.SetActive(false);
            campaignMenu.Open(session, catalog, () => ShowPage(1));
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
            UiKit.Catalog = catalog; UiKit.EnsureEventSystem(); session = GameSession.Ensure(catalog); GameAudio.Ensure(catalog);
            GamePreferences.ApplyGraphics();
            if(settingsButton==null)settingsButton=transform.Find("ReferenceStart/PortraitComposition/Settings")?.GetComponent<Button>();
            if(menuCharacter==null)menuCharacter=GetComponentInChildren<MenuCharacter>(true);
            firstCharacter = Mathf.Clamp(PlayerPrefs.GetInt("character1", 0), 0, 3); secondCharacter = Mathf.Clamp(PlayerPrefs.GetInt("character2", 0), 0, 3);
            secondsPerPlayer = catalog.balance.secondsPerPlayer;
            arcadeButton.GetComponentInChildren<TMP_Text>(true).text = ArcadeLabel;
            for (int i = 0; i < 4; i++)
            {
                int choice = i; playerOneChoices[i].onClick.AddListener(() => { firstCharacter = choice; PlayerPrefs.SetInt("character1",choice);PlayerPrefs.Save();Refresh(); });
                playerTwoChoices[i].onClick.AddListener(() => { secondCharacter = choice;PlayerPrefs.SetInt("character2",choice);PlayerPrefs.Save();Refresh(); });
            }
            startButton.onClick.AddListener(() => ShowPage(1));
            competitiveButton.onClick.AddListener(() => { mode = MatchMode.Competitive; ShowPage(2); });
            arcadeButton.onClick.AddListener(() => { mode = MatchMode.Arcade; ShowPage(2); });
            charactersNext.onClick.AddListener(() => ShowPage(3));
            pages[3].transform.Find("StartMatch").GetComponent<Button>().onClick.AddListener(StartRequested);
            resumeButton.onClick.AddListener(() => { if (session.Resume()) SceneManager.LoadScene("Match"); else Refresh(); });
            timeButton.onClick.AddListener(() => { secondsPerPlayer = secondsPerPlayer == 120 ? 180 : secondsPerPlayer == 180 ? 300 : 120; Refresh(); });
            firstButton.onClick.AddListener(() => { starting = starting == 1 ? -1 : starting + 1; Refresh(); });
            configurationBack.onClick.AddListener(() => ShowPage(page - 1));
            helpButton.onClick.AddListener(() => modal = UiKit.Modal(transform, "قانون روشن و برابر", HelpText(mode, true), "فهمیدم", () => modal = null, "بستن", () => modal = null));
            soundButton.onClick.AddListener(() => { GameAudio.Instance.Toggle(); Refresh(); });
            if(settingsButton!=null)settingsButton.onClick.AddListener(OpenSettings);
            var campaignButton = pages[1].transform.Find("Campaign")?.GetComponent<Button>();
            if (campaignButton != null) campaignButton.onClick.AddListener(OpenCampaign);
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
            const string shared = "هر نوبت: یک خانهٔ مجاور یا یک دیوار.\nپرش و عبور از مهرهٔ حریف ممنوع است.\nبه هر خانه از لبهٔ مقابل برسید تا برنده شوید.\nدیوار نباید آخرین مسیر هیچ‌کس را ببندد.\nدوربین از دید شما ثابت است؛ حریف ربات آفلاین است.\n";
            if (mode == MatchMode.Competitive) return shared + "رقابتی: بدون تاس و بمب؛ همهٔ شخصیت‌ها برابرند.";
            if (useOpeningBombQuota)
                return shared + "آرکید: پیش از شروع نوبت‌ها، هر بازیکن یک بار دو تاس می‌ریزد. اختلاف آن‌ها تعداد بمب‌های اوست.\nهر استفاده، یک بمب و یک نوبت مصرف می‌کند.";
            return shared + "آرکید: تاس فقط شارژ می‌دهد، نه حرکت.\nبمب‌ها ۲ تا ۵ شارژ هزینه دارند و نوبت را مصرف می‌کنند.\nقدرت بمب برای هر دو بازیکن یکسان است.";
        }
        private void ShowPage(int value) { page = Mathf.Clamp(value, 0, 3); for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page); Refresh(); }
        public void PreviewPage(int value)
        {
            if(UnityEngine.Application.isPlaying)return;
            menuCharacter=GetComponentInChildren<MenuCharacter>(true);
            secondsPerPlayer=catalog.balance.secondsPerPlayer;ShowPage(value);
        }
        private void Refresh()
        {
            if(menuCharacter!=null)menuCharacter.Configure(catalog.visuals,firstCharacter,"Idle");
            bool setup=page>0;
            transform.Find("GameTitle").gameObject.SetActive(setup);transform.Find("Subtitle").gameObject.SetActive(setup);
            helpButton.gameObject.SetActive(setup);soundButton.gameObject.SetActive(setup);summary.gameObject.SetActive(setup);
            for (int i = 0; i < 4; i++)
            {
                playerOneChoices[i].GetComponent<Image>().color = i == firstCharacter ? new Color(.1f, .37f, .47f) : UiKit.Panel;
                playerTwoChoices[i].GetComponent<Image>().color = i == secondCharacter ? new Color(.38f, .25f, .11f) : UiKit.Panel;
            }
            playerOneLabel.text = "شما • " + catalog.characters[firstCharacter].displayName;
            playerTwoLabel.text = "ربات • " + catalog.characters[secondCharacter].displayName;
            UiKit.Label(timeButton, "زمان هر بازیکن: " + secondsPerPlayer + " ثانیه");
            UiKit.Label(firstButton, starting < 0 ? "شروع‌کننده: تصادفی" : "شروع‌کننده: " + (starting==0?"شما":"ربات"));
            modeDescription.text = (mode == MatchMode.Competitive ? "رقابتی • بدون شانس و قدرت شخصیت" : "آرکید • ۳ دیوار معمولی + ۳ ویژه؛ ۶ نوع بمب") + "\nمقصد: لبهٔ مقابل\n" + (mode==MatchMode.Arcade?"۶":"۹") + " دیوار برای هر نفر • بدون پرش";
            UiKit.Label(soundButton, GameAudio.Instance!=null&&GameAudio.Instance.Muted ? "صدا: خاموش" : "صدا: روشن");
            resumeButton.gameObject.SetActive(session!=null&&session.HasSavedMatch); configurationBack.gameObject.SetActive(page > 0);
            if (setup)
            {
                int experience = session==null?0:session.Experience;
                int level = PlayerProgression.LevelForExperience(experience);
                summary.text = $"سطح {level} از {PlayerProgression.MaxLevel} • تجربه {experience}";
            }
        }
        private void OpenSettings()
        {
            if(modal!=null)return;
            pages[page].SetActive(false);
            modal=ReferenceSettings.Open(transform,catalog,firstCharacter,()=>{modal=null;pages[page].SetActive(true);Refresh();}).gameObject;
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
            session.NewMatch(config, trackProgression: true); SceneManager.LoadScene("Match");
        }
        private void Update() { if (Input.GetKeyDown(KeyCode.Escape)) { if (campaignMenu != null && campaignMenu.IsOpen) { campaignMenu.Back(); return; } if (modal != null) { var settings=modal.GetComponent<ReferenceSettings>();if(settings!=null){settings.Back();return;}Destroy(modal); modal = null;pages[page].SetActive(true);Refresh(); } else ShowPage(page - 1); } }
    }
}
