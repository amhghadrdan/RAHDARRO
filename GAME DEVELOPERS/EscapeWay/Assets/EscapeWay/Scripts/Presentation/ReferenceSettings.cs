using System;
using System.Collections;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceSettings : MonoBehaviour
    {
        public Slider music, effects;
        public GameObject[] tabs;
        public Sprite[] art;
        public Button[] input, quality;
        public Button musicSwitch, effectsSwitch, reverse, targets, master;
        public TMP_Text musicPercent, effectsPercent;
        public Toggle vibration;
        [SerializeField] private MenuCharacter characterView;
        [SerializeField] private RectTransform area;
        public MenuCharacter Character => characterView;

        private static readonly string[] TabNames = { "عمومی", "صدا", "کنترل" };
        private Button[] tabButtons;
        private ReferenceIconGraphic masterIcon;
        private Image vibrationFace;
        private Action closed;
        private GameObject popup;
        private int currentTab = -1;
        private bool closingFromKeyboard;

        public static ReferenceSettings Open(Transform parent, GameCatalog catalog, int character, Action closed = null)
        {
            UiKit.Catalog = catalog;
            if (!UnityEngine.Application.isPlaying && catalog.settingsUI != null)
            {
                var preview = Instantiate(catalog.settingsUI, parent, false).GetComponent<ReferenceSettings>();
                if (preview.Character != null) preview.Character.Configure(catalog.visuals, character, "Idle");
                return preview;
            }
            if (UnityEngine.Application.isPlaying) GameAudio.Ensure(catalog);
            var view = UiKit.ScreenPanel(parent, "ReferenceSettings", "تنظیمات", "تغییرها همان لحظه ذخیره می‌شوند", "Settings")
                .gameObject.AddComponent<ReferenceSettings>();
            view.closed = closed;
            view.area = (RectTransform)view.transform;
            view.Build(catalog, character);
            if (UnityEngine.Application.isPlaying) view.gameObject.AddComponent<PortalFocusScope>().Capture(view.tabButtons[0]);
            return view;
        }

        private void Build(GameCatalog catalog, int character)
        {
            tabs = new GameObject[TabNames.Length];
            tabButtons = new Button[TabNames.Length];
            var environment = area.Find("Environment");
            var glass = UiKit.PanelAt(area, "OptionsGlass", .064f, .179f, .936f, .818f, new Color(.033f, .107f, .15f));
            glass.raycastTarget = false;
            UiKit.Accent(glass, UiKit.Gold);
            PortalTheme.Shade(glass.transform, "ReflectedLight", .48f, .98f, Color.clear, new Color(.14f, .34f, .40f, .40f), .015f, .985f);
            var tabRail = UiKit.Rect(glass.transform, "TabRail", .035f, .828f, .965f, .974f);
            var divider = UiKit.Rect(glass.transform, "TabDivider", .044f, .802f, .956f, .807f).gameObject.AddComponent<Image>();
            divider.color = new Color(.42f, .63f, .62f, .64f);
            divider.raycastTarget = false;
            var tabIcons = new[] { ReferenceIconGraphic.Kind.Gear, ReferenceIconGraphic.Kind.Sound, ReferenceIconGraphic.Kind.Arrow };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                float x = .677f - i * .338f;
                tabButtons[i] = UiKit.ButtonAt(tabRail, "Tab" + i, TabNames[i], x, 0, x + .322f, 1, false, 37);
                PortalTheme.Place(tabButtons[i].GetComponentInChildren<TMP_Text>(), .075f, .06f, .716f, .94f);
                ReferenceIconGraphic.Add(tabButtons[i].transform, "TabIcon", tabIcons[i], .705f, .26f, .91f, .74f).color = UiKit.Gold;
                tabButtons[i].onClick.AddListener(() => ShowTab(index));
                tabs[i] = UiKit.Rect(glass.transform, TabNames[i], .042f, .037f, .958f, .777f).gameObject;
            }

            BuildGeneral(tabs[0].transform);
            BuildSound(tabs[1].transform);
            BuildControls(tabs[2].transform);
            var reset = UiKit.ButtonAt(area, "Reset", "بازنشانی تنظیمات", .064f, .075f, .546f, .143f, false, 31);
            reset.onClick.AddListener(ConfirmReset);
            var close = UiKit.ButtonAt(area, "CloseSettings", "بستن تنظیمات", .567f, .075f, .936f, .143f, true, 34);
            close.onClick.AddListener(Back);
            characterView = ReferenceSkin.Character(area, catalog.visuals, character, "Idle", .046f, .135f, .378f, .795f);
            PortalTheme.Responsive(area, wide =>
            {
                characterView.gameObject.SetActive(wide);
                if (environment != null) PortalTheme.Place(environment, 0, 0, wide ? .545f : 1f, 1);
                PortalTheme.Place(glass, wide ? .386f : .064f, .179f, wide ? .958f : .936f, .818f);
                PortalTheme.Place(reset, wide ? .386f : .064f, .075f, wide ? .706f : .546f, .143f);
                PortalTheme.Place(close, wide ? .725f : .567f, .075f, wide ? .958f : .936f, .143f);
            });
            ShowTab(0);
        }

        private void BuildGeneral(Transform general)
        {
            var graphics = Row(general, "Graphics", .622f, .977f);
            RowLabel(graphics, "QualityLabel", "کیفیت گرافیک", .43f, .595f, .96f, .914f);
            quality = new Button[3];
            string[] levels = { "کم", "متوسط", "زیاد" };
            for (int i = 0; i < quality.Length; i++)
            {
                int level = i;
                float x = .660f - .306f * i;
                quality[i] = UiKit.ButtonAt(graphics, "Quality" + i, levels[i], x, .10f, x + .295f, .518f, false, 34);
                quality[i].onClick.AddListener(() => { GamePreferences.SetGraphics(level); Paint(); });
            }
            var vibrationRow = Row(general, "VibrationRow", .342f, .573f);
            RowLabel(vibrationRow, "VibrationLabel", "لرزش گوشی", .43f, .10f, .96f, .90f);
            vibrationFace = UiKit.PanelAt(vibrationRow, "Vibration", .045f, .15f, .37f, .85f, UiKit.Panel, false);
            vibration = vibrationFace.gameObject.AddComponent<FacetedToggle>();
            vibration.targetGraphic = vibrationFace;
            if (UnityEngine.Application.isPlaying) ButtonVisualState.SetFace(vibrationFace);
            UiKit.Text(vibration.transform, "VibrationValue", "", .04f, .08f, .96f, .92f, 35);
            vibration.SetIsOnWithoutNotify(GamePreferences.Vibration);
            vibration.onValueChanged.AddListener(value => { GamePreferences.SetVibration(value); Paint(); if (value) GamePreferences.Pulse(); });

            var languageRow = Row(general, "LanguageRow", .063f, .295f);
            RowLabel(languageRow, "LanguageLabel", "زبان بازی", .43f, .10f, .96f, .90f);
            var language = UiKit.ButtonAt(languageRow, "Language", GameLanguage.IsEnglish ? "English" : "فارسی",
                .045f, .15f, .37f, .85f, false, 35);
            language.onClick.AddListener(() =>
            {
                if (popup != null) return;
                var dialog = new PortalDialog(area, "LanguageSelection", "زبان بازی", ReferenceIconGraphic.Kind.Diamond, UiKit.Cyan);
                dialog.Description("انتخاب زبان");
                void Select(bool english)
                {
                    popup = null;
                    GameLanguage.Choose(english);
                    UiKit.Label(language, english ? "English" : "فارسی");
                }
                popup = dialog.TwoActions("فارسی", () => Select(false), "English", () => Select(true));
            });
        }

        private void BuildSound(Transform sound)
        {
            master = UiKit.ButtonAt(sound, "Master", "", 0, .797f, 1, .985f, false, 35);
            masterIcon = ReferenceIconGraphic.Add(master.transform, "Speaker", ReferenceIconGraphic.Kind.Sound, .735f, .235f, .895f, .765f);
            PortalTheme.Place(master.GetComponentInChildren<TMP_Text>(), .10f, .06f, .737f, .94f);
            master.onClick.AddListener(() => { GameAudio.Instance.Toggle(); Paint(); });
            music = Volume(sound, "MusicVolume", "موسیقی", .416f, out musicPercent, out musicSwitch);
            effects = Volume(sound, "EffectsVolume", "جلوه‌های صوتی", .039f, out effectsPercent, out effectsSwitch);
            var audio = GameAudio.Instance;
            music.SetValueWithoutNotify(audio == null ? GameAudio.DefaultMusicVolume : audio.MusicVolume);
            effects.SetValueWithoutNotify(audio == null ? GameAudio.DefaultEffectsVolume : audio.EffectsVolume);
            music.onValueChanged.AddListener(_ => SaveVolume());
            effects.onValueChanged.AddListener(_ => SaveVolume());
            musicSwitch.onClick.AddListener(() => music.value = music.value > 0 ? 0 : GameAudio.Instance.LastMusicVolume);
            effectsSwitch.onClick.AddListener(() => effects.value = effects.value > 0 ? 0 : GameAudio.Instance.LastEffectsVolume);
        }

        private void BuildControls(Transform controls)
        {
            RowLabel(controls, "InputLabel", "روش حرکت روی میدان", .10f, .882f, .96f, .993f);
            input = new Button[3];
            string[] methods = { "کشیدن روی میدان", "فلش‌های روی صفحه", "کج‌کردن گوشی" };
            for (int i = 0; i < methods.Length; i++)
            {
                int id = i;
                float y = .750f - .128f * i;
                bool available = id != 2 || SystemInfo.supportsAccelerometer;
                input[i] = UiKit.ButtonAt(controls, "Input" + i,
                    available ? methods[i] : methods[i] + " • حسگر در دسترس نیست", 0, y, 1, y + .111f, false, 32);
                input[i].interactable = available;
                if (!available)
                {
                    PortalTheme.Place(input[i].GetComponentInChildren<TMP_Text>(), .055f, .06f, .87f, .94f);
                    ReferenceIconGraphic.Add(input[i].transform, "SensorLock", ReferenceIconGraphic.Kind.Lock,
                        .875f, .24f, .95f, .78f).color = UiKit.Muted;
                }
                input[i].onClick.AddListener(() => Option("moveInput", id));
            }
            reverse = UiKit.ButtonAt(controls, "Reverse", "", 0, .333f, 1, .444f, false, 30);
            reverse.onClick.AddListener(() => Option("reversePan", GamePreferences.Reverse ? 0 : 1));
            targets = UiKit.ButtonAt(controls, "Targets", "", 0, .205f, 1, .316f, false, 30);
            targets.onClick.AddListener(() => Option("showTargets", GamePreferences.Targets ? 0 : 1));
            var device = Row(controls, "SupportedInput", .006f, .168f);
            string pointers = Input.touchSupported && Input.mousePresent ? "ماوس و لمس" : Input.touchSupported ? "لمس" : "ماوس";
            RowLabel(device, "PointerStatus", "ورودی میدان • " + pointers, .027f, .525f, .956f, .967f, 27);
            RowLabel(device, "KeyboardStatus", "صفحه‌کلید • جهت‌ها در منو، تأیید با اینتر، بازگشت با اسکیپ",
                .027f, .046f, .956f, .506f, 26, PortalTheme.Mist);
        }

        private static RectTransform Row(Transform parent, string name, float bottom, float top)
        {
            var row = UiKit.PanelAt(parent, name, 0, bottom, 1, top, new Color(.038f, .155f, .195f));
            row.raycastTarget = false;
            UiKit.Accent(row, new Color(.34f, .69f, .67f));
            return row.rectTransform;
        }

        private static void RowLabel(Transform parent, string name, string title, float x0, float y0, float x1, float y1,
            float size = 38, Color? color = null)
        {
            var label = UiKit.Text(parent, name, title, x0, y0, x1, y1, size, color ?? UiKit.Gold);
            label.alignment = GameLanguage.ReadingEdge;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .72f;
            label.fontSizeMax = size;
        }

        private static Slider Volume(Transform parent, string name, string title, float bottom, out TMP_Text value, out Button toggle)
        {
            var row = Row(parent, name + "Row", bottom, bottom + .342f);
            RowLabel(row, "VolumeLabel", title, .403f, .59f, .959f, .94f);
            value = UiKit.Text(row, "Percent", "", .048f, .075f, .246f, .54f, 41, UiKit.Cyan, false);
            value.fontStyle = FontStyles.Bold;
            toggle = UiKit.ButtonAt(row, name + "Switch", "", .05f, .568f, .333f, .90f, false, 31);
            var hit = UiKit.Rect(row, name, .259f, .08f, .95f, .548f);
            hit.gameObject.AddComponent<Image>().color = Color.clear;
            var slider = hit.gameObject.AddComponent<Slider>();
            var rail = UiKit.PanelAt(hit, "Track", .05f, .368f, .95f, .632f, new Color(.012f, .043f, .077f), false);
            rail.raycastTarget = false;
            var fill = UiKit.Rect(rail.transform, "Fill", 0, 0, 1, 1);
            PortalTheme.Shade(fill, "Signal", 0, 1, new Color(.10f, .46f, .55f), new Color(.46f, 1f, .83f));
            var range = UiKit.Rect(hit, "HandleArea", .05f, .10f, .95f, .90f);
            var knob = UiKit.Portrait(range, "Handle", UiKit.Catalog.circleSprite, 0, 0, 0, 1);
            knob.rectTransform.sizeDelta = new Vector2(48, 0);
            knob.color = new Color(1f, .77f, .41f);
            knob.raycastTarget = true;
            ReferenceIconGraphic.Add(knob.transform, "CrystalCore", ReferenceIconGraphic.Kind.Diamond, .20f, .20f, .80f, .80f).color = new Color(.20f, .46f, .47f);
            slider.fillRect = fill;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            return slider;
        }

        private void ShowTab(int tab)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].SetActive(i == tab);
                UiKit.Select(tabButtons[i], i == tab);
            }
            if (currentTab != tab) PortalTheme.Entrance((RectTransform)tabs[tab].transform, 5);
            currentTab = tab;
            Paint();
        }

        public void PreviewTab(int tab)
        {
            if (UnityEngine.Application.isPlaying || tabs == null || tab < 0 || tab >= tabs.Length) return;
            if (tabButtons != null) ShowTab(tab);
            else
            {
                area.GetComponent<Image>().sprite = art[tab];
                for (int i = 0; i < tabs.Length; i++) tabs[i].SetActive(i == tab);
            }
        }

        private void SaveVolume(bool force = false)
        {
            music.SetValueWithoutNotify(Mathf.RoundToInt(music.value * 100) / 100f);
            effects.SetValueWithoutNotify(Mathf.RoundToInt(effects.value * 100) / 100f);
            var audio = GameAudio.Instance;
            if (audio != null && (force || music.value != audio.MusicVolume || effects.value != audio.EffectsVolume))
                audio.SetVolumes(music.value, effects.value);
            Paint();
        }

        private static string Flag(bool on) => on ? "روشن" : "خاموش";

        private void Paint()
        {
            bool muted = GameAudio.Instance != null && GameAudio.Instance.Muted;
            masterIcon.kind = muted ? ReferenceIconGraphic.Kind.Mute : ReferenceIconGraphic.Kind.Sound;
            masterIcon.color = muted ? UiKit.Gold : UiKit.Cyan;
            masterIcon.SetVerticesDirty();
            UiKit.Label(master, muted ? "بی‌صدا • فعال" : "صدای کل • روشن");
            UiKit.Select(master, !muted);
            musicPercent.text = $"{Mathf.RoundToInt(music.value * 100)}%";
            effectsPercent.text = $"{Mathf.RoundToInt(effects.value * 100)}%";
            UiKit.Label(musicSwitch, Flag(music.value > 0));
            UiKit.Label(effectsSwitch, Flag(effects.value > 0));
            UiKit.Select(musicSwitch, music.value > 0);
            UiKit.Select(effectsSwitch, effects.value > 0);
            UiKit.Label(reverse, "کشیدن معکوس دوربین • " + Flag(GamePreferences.Reverse));
            UiKit.Label(targets, "نمایش خانه‌های مجاز • " + Flag(GamePreferences.Targets));
            UiKit.Select(reverse, GamePreferences.Reverse);
            UiKit.Select(targets, GamePreferences.Targets);
            vibrationFace.color = vibration.isOn ? new Color(.52f, 1, 1) : Color.white;
            vibration.GetComponentInChildren<TMP_Text>().text = Flag(vibration.isOn);
            for (int i = 0; i < quality.Length; i++) UiKit.Select(quality[i], i == GamePreferences.Graphics);
            for (int i = 0; i < input.Length; i++) UiKit.Select(input[i], i == GamePreferences.MoveInput);
        }

        private void Option(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
            Paint();
        }

        private void ConfirmReset()
        {
            if (popup != null) return;
            popup = PortalDialog.Confirm(area, "بازنشانی تنظیمات؟",
                "صدا، لرزش، کیفیت تصویر، روش حرکت، جهت افقی دوربین و نمایش هدف‌ها به مقدار اولیه برمی‌گردند.",
                "بازنشانی", ResetPreferences, "بازگشت", () => popup = null, ReferenceIconGraphic.Kind.Gear, caution: true);
        }

        private void ResetPreferences()
        {
            popup = null;
            PlayerPrefs.SetInt("reversePan", 0);
            PlayerPrefs.SetInt("showTargets", 1);
            PlayerPrefs.SetInt("moveInput", 1);
            vibration.SetIsOnWithoutNotify(true);
            GamePreferences.SetVibration(true);
            GamePreferences.SetGraphics(1);
            if (GameAudio.Instance.Muted) GameAudio.Instance.Toggle();
            music.SetValueWithoutNotify(GameAudio.DefaultMusicVolume);
            effects.SetValueWithoutNotify(GameAudio.DefaultEffectsVolume);
            SaveVolume(force: true);
        }

        public void Back()
        {
            if (popup != null)
            {
                popup.SetActive(false);
                Destroy(popup);
                popup = null;
                return;
            }
            gameObject.SetActive(false);
            Destroy(gameObject);
            closed?.Invoke();
        }

        private void Update()
        {
            if (!closingFromKeyboard && Input.GetKeyDown(KeyCode.Escape) && transform.parent.GetComponent<MenuPresenter>() == null)
                StartCoroutine(BackAfterInput());
        }

        private IEnumerator BackAfterInput()
        {
            // Keep the settings panel visible to the match presenter for the rest of this input frame.
            closingFromKeyboard = true;
            yield return null;
            closingFromKeyboard = false;
            Back();
        }
    }
}
