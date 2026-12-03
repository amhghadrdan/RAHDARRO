using System;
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
            return view;
        }

        private void Build(GameCatalog catalog, int character)
        {
            tabs = new GameObject[TabNames.Length];
            tabButtons = new Button[TabNames.Length];
            var glass = UiKit.PanelAt(area, "OptionsGlass", .050f, .205f, .950f, .718f, PortalTheme.Ink);
            glass.raycastTarget = false;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                float x = .646f - i * .29f;
                tabButtons[i] = UiKit.ButtonAt(area, "Tab" + i, TabNames[i], x, .731f, x + .284f, .807f, false, 32);
                tabButtons[i].onClick.AddListener(() => ShowTab(index));
                tabs[i] = UiKit.Rect(area, TabNames[i], .066f, .211f, .934f, .711f).gameObject;
            }

            var general = tabs[0].transform;
            UiKit.Text(general, "QualityLabel", "کیفیت گرافیک", 0, .86f, 1, .99f, 34, UiKit.Gold);
            quality = new Button[3];
            string[] levels = { "کم", "متوسط", "زیاد" };
            for (int i = 0; i < quality.Length; i++)
            {
                int level = i;
                float x = .68f - .34f * i;
                quality[i] = UiKit.ButtonAt(general, "Quality" + i, levels[i], x, .689f, x + .32f, .825f, false, 29);
                quality[i].onClick.AddListener(() => { GamePreferences.SetGraphics(level); Paint(); });
            }
            var vibrationRow = UiKit.PanelAt(general, "VibrationRow", 0, .425f, 1, .59f, UiKit.Panel);
            UiKit.Text(vibrationRow.transform, "VibrationLabel", "لرزش گوشی", .44f, .10f, .96f, .90f, 30);
            vibrationFace = UiKit.PanelAt(vibrationRow.transform, "Vibration", .055f, .13f, .40f, .87f, UiKit.Panel, false);
            vibration = vibrationFace.gameObject.AddComponent<Toggle>();
            vibration.targetGraphic = vibrationFace;
            if (UnityEngine.Application.isPlaying) ButtonVisualState.SetFace(vibrationFace);
            UiKit.Text(vibration.transform, "VibrationValue", "", .04f, .08f, .96f, .92f, 26);
            vibration.SetIsOnWithoutNotify(GamePreferences.Vibration);
            vibration.onValueChanged.AddListener(value => { GamePreferences.SetVibration(value); Paint(); if (value) GamePreferences.Pulse(); });

            UiKit.ButtonAt(general, "Language", "زبان • فارسی", 0, .212f, 1, .37f, false, 29).onClick.AddListener(() =>
            {
                popup = UiKit.Notice(area, "زبان بازی", "فارسی", "بازگشت", () => popup = null);
                popup.name = "LanguageSelection";
            });

            var sound = tabs[1].transform;
            master = UiKit.ButtonAt(sound, "Master", "", 0, .83f, 1, .99f, false, 32);
            masterIcon = ReferenceIconGraphic.Add(master.transform, "Speaker", ReferenceIconGraphic.Kind.Sound, .07f, .20f, .21f, .80f);
            master.GetComponentInChildren<TMP_Text>().rectTransform.anchorMin = new Vector2(.19f, .06f);
            master.onClick.AddListener(() => { GameAudio.Instance.Toggle(); Paint(); });
            music = Volume(sound, "MusicVolume", "موسیقی", .45f, out musicPercent, out musicSwitch);
            effects = Volume(sound, "EffectsVolume", "جلوه‌های صوتی", .09f, out effectsPercent, out effectsSwitch);
            var audio = GameAudio.Instance;
            music.SetValueWithoutNotify(audio == null ? GameAudio.DefaultMusicVolume : audio.MusicVolume);
            effects.SetValueWithoutNotify(audio == null ? GameAudio.DefaultEffectsVolume : audio.EffectsVolume);
            music.onValueChanged.AddListener(_ => SaveVolume());
            effects.onValueChanged.AddListener(_ => SaveVolume());
            musicSwitch.onClick.AddListener(() => music.value = music.value > 0 ? 0 : GameAudio.Instance.LastMusicVolume);
            effectsSwitch.onClick.AddListener(() => effects.value = effects.value > 0 ? 0 : GameAudio.Instance.LastEffectsVolume);

            var controls = tabs[2].transform;
            UiKit.Text(controls, "InputLabel", "کنترل حرکت", 0, .87f, 1, .99f, 34, UiKit.Gold);
            input = new Button[3];
            string[] methods = { "سوایپ روی میدان", "فلش‌های جهت", "کج‌کردن گوشی" };
            for (int i = 0; i < methods.Length; i++)
            {
                int id = i;
                float y = .730f - .146f * i;
                bool available = id != 2 || SystemInfo.supportsAccelerometer;
                input[i] = UiKit.ButtonAt(controls, "Input" + i,
                    available ? methods[i] : methods[i] + " • حسگر در دسترس نیست", 0, y, 1, y + .125f, false, 28);
                input[i].interactable = available;
                input[i].onClick.AddListener(() => Option("moveInput", id));
            }
            reverse = UiKit.ButtonAt(controls, "Reverse", "", 0, .202f, 1, .338f, false, 27);
            reverse.onClick.AddListener(() => Option("reversePan", GamePreferences.Reverse ? 0 : 1));
            targets = UiKit.ButtonAt(controls, "Targets", "", 0, .049f, 1, .181f, false, 27);
            targets.onClick.AddListener(() => Option("showTargets", GamePreferences.Targets ? 0 : 1));
            var reset = UiKit.ButtonAt(area, "Reset", "بازنشانی تنظیمات", .06f, .111f, .94f, .182f, false, 29);
            reset.onClick.AddListener(ConfirmReset);
            var close = UiKit.ButtonAt(area, "CloseSettings", "بستن", .06f, .026f, .94f, .095f, true, 31);
            close.onClick.AddListener(Back);
            characterView = ReferenceSkin.Character(area, catalog.visuals, character, "Idle", .042f, .188f, .287f, .714f);
            PortalTheme.Responsive(area, wide =>
            {
                characterView.gameObject.SetActive(wide);
                PortalTheme.Place(glass, wide ? .31f : .05f, .205f, .95f, .718f);
                for (int i = 0; i < tabs.Length; i++)
                {
                    float x = wide ? .733f - i * .211f : .646f - i * .29f;
                    PortalTheme.Place(tabButtons[i], x, .731f, x + (wide ? .197f : .284f), .807f);
                    PortalTheme.Place(tabs[i].transform, wide ? .327f : .066f, .211f, .934f, .711f);
                }
                PortalTheme.Place(reset, wide ? .327f : .06f, .111f, .94f, .182f);
                PortalTheme.Place(close, wide ? .327f : .06f, .026f, .94f, .095f);
            });
            ShowTab(0);
        }

        private static Slider Volume(Transform parent, string name, string title, float bottom, out TMP_Text value, out Button toggle)
        {
            var row = UiKit.PanelAt(parent, name + "Row", 0, bottom, 1, bottom + .302f, UiKit.Panel);
            UiKit.Text(row.transform, "VolumeLabel", title, .43f, .65f, .97f, .94f, 28, UiKit.Gold);
            value = UiKit.Text(row.transform, "Percent", "", .047f, .09f, .212f, .53f, 29, UiKit.Cyan, false);
            toggle = UiKit.ButtonAt(row.transform, name + "Switch", "", .055f, .633f, .34f, .92f, false, 26);
            var hit = UiKit.Rect(row.transform, name, .229f, .11f, .944f, .61f);
            hit.gameObject.AddComponent<Image>().color = Color.clear;
            var slider = hit.gameObject.AddComponent<Slider>();
            var rail = UiKit.PanelAt(hit, "Track", .05f, .36f, .95f, .64f, new Color(.022f,.075f,.13f), false);
            rail.raycastTarget = false;
            var fill = UiKit.Rect(rail.transform, "Fill", 0, 0, 1, 1);
            PortalTheme.Shade(fill, "Signal", 0, 1, new Color(.16f,.53f,.67f), new Color(.42f,1f,.89f));
            var range = UiKit.Rect(hit, "HandleArea", .05f, .06f, .95f, .94f);
            var knob = UiKit.Portrait(range, "Handle", UiKit.Catalog.circleSprite, 0, 0, 0, 1);
            knob.rectTransform.sizeDelta = new Vector2(32, 0);
            knob.color = UiKit.Gold;
            knob.raycastTarget = true;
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

        private void SaveVolume()
        {
            music.SetValueWithoutNotify(Mathf.RoundToInt(music.value * 100) / 100f);
            effects.SetValueWithoutNotify(Mathf.RoundToInt(effects.value * 100) / 100f);
            GameAudio.Instance?.SetVolumes(music.value, effects.value);
            Paint();
        }

        private static string Flag(bool on) => on ? "روشن" : "خاموش";

        private void Paint()
        {
            bool muted = GameAudio.Instance != null && GameAudio.Instance.Muted;
            masterIcon.kind = muted ? ReferenceIconGraphic.Kind.Mute : ReferenceIconGraphic.Kind.Sound;
            masterIcon.SetVerticesDirty();
            UiKit.Label(master, muted ? "صدای کل: قطع" : "صدای کل: روشن");
            UiKit.Select(master, !muted);
            musicPercent.text = $"{Mathf.RoundToInt(music.value * 100)}%";
            effectsPercent.text = $"{Mathf.RoundToInt(effects.value * 100)}%";
            UiKit.Label(musicSwitch, Flag(music.value > 0));
            UiKit.Label(effectsSwitch, Flag(effects.value > 0));
            UiKit.Select(musicSwitch, music.value > 0);
            UiKit.Select(effectsSwitch, effects.value > 0);
            UiKit.Label(reverse, "معکوس کشیدن افقی دوربین: " + Flag(GamePreferences.Reverse));
            UiKit.Label(targets, "نمایش خانه‌های مجاز: " + Flag(GamePreferences.Targets));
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
            popup = UiKit.Modal(area, "بازنشانی تنظیمات؟",
                "صدا، لرزش، کیفیت تصویر، روش حرکت، جهت افقی دوربین و نمایش هدف‌ها به مقدار اولیه برمی‌گردند.",
                "بازنشانی", () =>
                {
                    popup = null;
                    if (GameAudio.Instance.Muted) GameAudio.Instance.Toggle();
                    music.SetValueWithoutNotify(GameAudio.DefaultMusicVolume);
                    effects.SetValueWithoutNotify(GameAudio.DefaultEffectsVolume);
                    vibration.isOn = true;
                    GamePreferences.SetGraphics(1);
                    Option("reversePan", 0);
                    Option("showTargets", 1);
                    Option("moveInput", 1);
                    SaveVolume();
                }, "بازگشت", () => popup = null);
        }

        public void Back()
        {
            if (popup != null) { Destroy(popup); popup = null; return; }
            gameObject.SetActive(false);
            Destroy(gameObject);
            closed?.Invoke();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && transform.parent.GetComponent<MenuPresenter>() == null) Back();
        }
    }
}
