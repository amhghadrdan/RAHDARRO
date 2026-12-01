using System;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceSettings : MonoBehaviour
    {
        public Slider music,effects;
        public GameObject[] tabs;
        public Sprite[] art;
        public Button[] input;
        public Button musicSwitch, effectsSwitch, reverse, targets, master;
        public TMPro.TMP_Text musicPercent, effectsPercent;
        public Toggle vibration;
        public Button[] quality;
        [SerializeField] private MenuCharacter characterView;
        public MenuCharacter Character => characterView;
        [SerializeField] private RectTransform area;
        private Action closed;
        private VolumeArtwork musicArtwork, effectsArtwork;
        private RawImage muteMusic, muteEffects, quietVibration, reverseOn, targetsOff, inputCenter, inputMarker;
        private RawImage[] alternateQuality;
        private TMPro.TMP_Text mediumQuality;
        private static readonly Rect InputCheck = new Rect(.474f, .499f, .058f, .036f);
        public static ReferenceSettings Open(Transform parent,GameCatalog catalog,int character,Action closed=null)
        {
            UiKit.Catalog=catalog;if(UnityEngine.Application.isPlaying)GameAudio.Ensure(catalog);
            if(catalog.settingsUI!=null)
            {
                var saved=Instantiate(catalog.settingsUI,parent,false).GetComponent<ReferenceSettings>();
                saved.Bind(catalog,character,closed);return saved;
            }
            var area=ReferenceSkin.Create(parent,"ReferenceSettings","Settings");
            var view=area.parent.gameObject.AddComponent<ReferenceSettings>();view.area=area;view.Build(catalog,character,closed);return view;
        }
        private void Build(GameCatalog catalog,int character,Action closed)
        {
            RowLabel("MusicLabel","موسیقی",.611f);RowLabel("EffectsLabel","افکت‌های صوتی",.542f);
            RowLabel("VibrationLabel","ویبره",.473f);RowLabel("LanguageLabel","زبان",.405f);RowLabel("QualityLabel","کیفیت گرافیک",.335f);
            music=Volume("MusicVolume",.611f,GameAudio.Instance==null?.55f:GameAudio.Instance.MusicVolume);
            effects=Volume("EffectsVolume",.542f,GameAudio.Instance==null?.9f:GameAudio.Instance.EffectsVolume);
            var toggleRect=UiKit.Rect(area,"Vibration",.665f,.455f,.80f,.491f);
            var track=toggleRect.gameObject.AddComponent<Image>();track.sprite=catalog.panelSprite;track.type=Image.Type.Sliced;
            vibration=toggleRect.gameObject.AddComponent<Toggle>();vibration.targetGraphic=track;
            var thumb=UiKit.Rect(toggleRect,"Thumb",.55f,.03f,.97f,.97f).gameObject.AddComponent<Image>();thumb.sprite=catalog.circleSprite;thumb.color=new Color(.88f,.97f,1);thumb.raycastTarget=false;
            ReferenceSkin.ControlButton(area,"Language","فارسی  >",.58f,.386f,.80f,.425f,26);
            quality=new Button[3];string[] names={"کم","متوسط","بالا"};
            for(int i=0;i<3;i++) {
                float x=.53f+i*.09f;quality[i]=ReferenceSkin.ControlButton(area,"Quality"+i,names[i],x,.316f,x+.09f,.355f,20);
            }
            characterView=ReferenceSkin.Character(area,catalog.visuals,character,"Idle",.015f,.015f,.30f,.30f);
            var back=ReferenceSkin.HotButton(area,"CloseSettings","بازگشت",.30f,.193f,.72f,.266f,39);ReferenceSkin.ButtonIcon(back,ReferenceIconGraphic.Kind.Back);
            Bind(catalog,character,closed);
        }
        private void Bind(GameCatalog catalog,int character,Action onClosed)
        {
            closed=onClosed;
            if (characterView.gameObject.activeSelf) characterView.Configure(catalog.visuals, character, "Idle");
            bool artwork = tabs != null && tabs.Length == 3 && !characterView.gameObject.activeSelf;
            music.SetValueWithoutNotify(GameAudio.Instance==null?.55f:GameAudio.Instance.MusicVolume);
            effects.SetValueWithoutNotify(GameAudio.Instance==null?.9f:GameAudio.Instance.EffectsVolume);
            float lastMusic=music.value,lastEffects=effects.value;
            void SaveAudio(float value){if(!UnityEngine.Application.isPlaying||GameAudio.Instance==null||Mathf.Approximately(lastMusic,music.value)&&Mathf.Approximately(lastEffects,effects.value))return;lastMusic=music.value;lastEffects=effects.value;GameAudio.Instance.SetVolumes(music.value,effects.value);}
            music.onValueChanged.AddListener(SaveAudio);effects.onValueChanged.AddListener(SaveAudio);
            var track=vibration.GetComponent<Image>();var thumb=vibration.transform.Find("Thumb").GetComponent<Image>();
            void PaintVibration(bool value){track.color=value?new Color(.35f,1,.025f):new Color(.055f,.12f,.24f);thumb.rectTransform.anchorMin=new Vector2(value?.55f:.03f,.03f);thumb.rectTransform.anchorMax=new Vector2(value?.97f:.45f,.97f);}
            vibration.SetIsOnWithoutNotify(GamePreferences.Vibration);
            if (!artwork) PaintVibration(vibration.isOn);
            vibration.onValueChanged.AddListener(value =>
            {
                GamePreferences.SetVibration(value);
                if (artwork) Paint();
                else PaintVibration(value);
                if (value) GamePreferences.Pulse();
            });
            void PaintQuality()
            {
                if (artwork) Paint();
                else
                    for (int i = 0; i < quality.Length; i++)
                        quality[i].image.color = i == GamePreferences.Graphics ? new Color(.65f, 1, .65f) : Color.white;
            }
            for (int i = 0; i < quality.Length; i++)
            {
                int choice = i;
                quality[i].onClick.AddListener(() => { GamePreferences.SetGraphics(choice); PaintQuality(); });
            }
            (area.Find("General/Language") ?? area.Find("Language")).GetComponent<Button>().onClick.AddListener(()=>{var box=UiKit.Modal(area,"زبان بازی","فارسی","انتخاب فارسی",null,"بازگشت");box.name="LanguageSelection";});
            area.Find("CloseSettings").GetComponent<Button>().onClick.AddListener(Back);
            if (artwork) PrepareArtwork();
            if (tabs != null && tabs.Length > 0) BindTabs();
            PaintQuality();
        }
        private void BindTabs()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                for (int j = 0; j < tabs.Length; j++)
                    tabs[j].transform.Find("Tab" + i).GetComponent<Button>().onClick.AddListener(() => ShowTab(tab));
                tabs[i].transform.Find("Save").GetComponent<Button>().onClick.AddListener(Back);
                tabs[i].transform.Find("Reset").GetComponent<Button>().onClick.AddListener(ResetOptions);
            }
            float m=music.value>0?music.value:GameAudio.DefaultMusicVolume;
            float e=effects.value>0?effects.value:GameAudio.DefaultEffectsVolume;
            musicSwitch.onClick.AddListener(()=>{if(music.value>0){m=music.value;music.value=0;}else music.value=m;});
            effectsSwitch.onClick.AddListener(()=>{if(effects.value>0){e=effects.value;effects.value=0;}else effects.value=e;});
            master.onClick.AddListener(() => { GameAudio.Instance?.Toggle(); Paint(); });
            music.onValueChanged.AddListener(_ => Paint());
            effects.onValueChanged.AddListener(_ => Paint());
            reverse.onClick.AddListener(() => Option("reversePan", GamePreferences.Reverse ? 0 : 1));
            targets.onClick.AddListener(() => Option("showTargets", GamePreferences.Targets ? 0 : 1));
            for (int i = 0; i < input.Length; i++)
            {
                int id = i;
                input[i].interactable = i != 2 || SystemInfo.supportsAccelerometer;
                if (musicArtwork == null && i == 2 && !input[i].interactable)
                    UiKit.Label(input[i], "حرکت گوشی\nدر این دستگاه نیست");
                input[i].onClick.AddListener(() => Option("moveInput", id));
            }
            ShowTab(0);
        }

        private void Option(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
            Paint();
        }

        private void ShowTab(int tab)
        {
            SetTab(tab);
            Paint();
        }

        private void SetTab(int tab)
        {
            area.GetComponent<Image>().sprite = art[tab];
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetActive(i == tab);
        }

        public void PreviewTab(int tab)
        {
            if (!UnityEngine.Application.isPlaying && tabs != null && tab >= 0 && tab < tabs.Length) SetTab(tab);
        }

        private static string Flag(bool on) => on ? "روشن" : "خاموش";

        private void PaintSwitch(Button b,bool on)
        {
            UiKit.Label(b,Flag(on));
            b.image.color=on?new Color(.68f,1,.65f):new Color(.75f,.79f,.85f);
        }
        private void Paint()
        {
            if (musicArtwork != null)
            {
                PaintArtwork();
                return;
            }
            PaintSwitch(musicSwitch,music.value>0);
            PaintSwitch(effectsSwitch,effects.value>0);
            musicPercent.text = Mathf.RoundToInt(music.value * 100) + "%";
            effectsPercent.text = Mathf.RoundToInt(effects.value * 100) + "%";
            PaintSwitch(master,GameAudio.Instance==null || !GameAudio.Instance.Muted);
            PaintSwitch(reverse,GamePreferences.Reverse);
            PaintSwitch(targets,GamePreferences.Targets);
            for(int i=0;i<input.Length;i++)
            {
                bool selected=i==GamePreferences.MoveInput;
                input[i].image.color=selected?new Color(.65f,1,.65f):Color.white;
                input[i].transform.Find("Selected").gameObject.SetActive(selected);
            }
        }

        private void PrepareArtwork()
        {
            var general = tabs[0].transform;
            var audio = tabs[1].transform;
            var controls = tabs[2].transform;
            var graySwitch = new Rect(.653f, .617f, .211f, .058f);
            var greenSwitch = new Rect(.653f, .698f, .211f, .056f);
            muteMusic = ReferencePicture.Patch(general, "MusicOff", art[2], graySwitch, new Rect(.147f, .352f, .230f, .062f));
            muteEffects = ReferencePicture.Patch(general, "EffectsOff", art[2], graySwitch, new Rect(.147f, .438f, .230f, .062f));
            quietVibration = ReferencePicture.Patch(audio, "VibrationOff", art[2], graySwitch, new Rect(.619f, .656f, .226f, .062f));
            reverseOn = ReferencePicture.Patch(controls, "ReverseOn", art[2], greenSwitch, graySwitch);
            targetsOff = ReferencePicture.Patch(controls, "TargetsOff", art[2], graySwitch, greenSwitch);

            var middle = new Rect(.325f, .577f, .202f, .068f);
            var low = new Rect(.525f, .580f, .182f, .061f);
            var high = new Rect(.149f, .580f, .181f, .061f);
            mediumQuality = ReferencePicture.Value(general, "MediumQuality", art[0], middle,
                new Rect(.528f, .584f, .052f, .056f), "متوسط", .46f, true);
            alternateQuality = new[]
            {
                ReferencePicture.Patch(general, "LowSelected", art[0], low, low),
                ReferencePicture.Patch(general, "HighSelected", art[0], high, high)
            };
            foreach (var selection in alternateQuality) selection.color = new Color(1f, .96f, .53f);

            inputCenter = ReferencePicture.Patch(controls, "UnselectedInput", art[2], new Rect(.217f, .499f, .058f, .036f), InputCheck);
            inputMarker = ReferencePicture.Patch(controls, "SelectedInput", art[2], InputCheck, InputCheck);
            musicArtwork = new VolumeArtwork(audio, art[1], "Music", .389f, .611f, .70f);
            effectsArtwork = new VolumeArtwork(audio, art[1], "Effects", .480f, .643f, .80f);
        }

        private void PaintArtwork()
        {
            muteMusic.gameObject.SetActive(music.value == 0);
            muteEffects.gameObject.SetActive(effects.value == 0);
            quietVibration.gameObject.SetActive(!vibration.isOn);
            reverseOn.gameObject.SetActive(GamePreferences.Reverse);
            targetsOff.gameObject.SetActive(!GamePreferences.Targets);
            int graphics = GamePreferences.Graphics;
            mediumQuality.transform.parent.gameObject.SetActive(graphics != 1);
            alternateQuality[0].gameObject.SetActive(graphics == 0);
            alternateQuality[1].gameObject.SetActive(graphics == 2);
            int choice = GamePreferences.MoveInput;
            inputCenter.gameObject.SetActive(choice != 1);
            inputMarker.gameObject.SetActive(choice != 1);
            var marker = InputCheck;
            marker.x += (choice - 1) * .254f;
            ReferencePicture.Place(inputMarker.rectTransform, marker);
            musicArtwork.SetVolume(music.value);
            effectsArtwork.SetVolume(effects.value);
        }

        private sealed class VolumeArtwork
        {
            private const float StartX = .274f, Width = .467f;
            private readonly float y, originalKnobX, printed;
            private readonly RawImage oldKnob, track, fill, knob;
            private readonly TMPro.TMP_Text percent;

            public VolumeArtwork(Transform parent, Sprite source, string name, float y, float knobX, float printed)
            {
                this.y = y;
                originalKnobX = knobX;
                this.printed = printed;
                var circle = new Rect(knobX - .035f, y - .025f, .070f, .051f);
                oldKnob = ReferencePicture.Patch(parent, name + "Background", source,
                    new Rect(.681f, circle.y, .057f, circle.height), circle);
                var strip = new Rect(StartX, y - .009f, Width, .022f);
                track = ReferencePicture.Patch(parent, name + "Track", source,
                    new Rect(.705f, strip.y, .017f, strip.height), strip);
                fill = ReferencePicture.Patch(parent, name + "Fill", source,
                    new Rect(.407f, strip.y, .060f, strip.height), strip);
                knob = ReferencePicture.Patch(parent, name + "Knob", source, circle, circle);
                percent = ReferencePicture.Value(parent, name + "Value", source,
                    new Rect(.781f, y - .028f, .091f, .037f), new Rect(.782f, y + .001f, .090f, .010f), "", .87f);
            }

            public void SetVolume(float volume)
            {
                int value = Mathf.RoundToInt(volume * 100);
                bool changed = value != Mathf.RoundToInt(printed * 100);
                oldKnob.gameObject.SetActive(changed);
                knob.gameObject.SetActive(changed);
                float left = StartX + .013f;
                float right = StartX + Width - .012f;
                float position = Mathf.Clamp(StartX + Width * volume, left, right);
                float repairLeft = Mathf.Max(left, Mathf.Min(position, originalKnobX - .035f));
                float repairRight = Mathf.Min(right, Mathf.Max(position, originalKnobX + .035f));
                SetStrip(fill, changed, repairLeft, position);
                SetStrip(track, changed, position, repairRight);
                ReferencePicture.Place(knob.rectTransform, new Rect(position - .035f, y - .025f, .070f, .051f));
                ReferencePicture.UpdateValue(percent, value + "%", Mathf.RoundToInt(printed * 100) + "%");
            }

            private void SetStrip(RawImage strip, bool changed, float left, float right)
            {
                strip.gameObject.SetActive(changed && right > left);
                ReferencePicture.Place(strip.rectTransform, new Rect(left, y - .009f, right - left, .022f));
            }
        }

        private void ResetOptions()
        {
            if (GameAudio.Instance!=null && GameAudio.Instance.Muted) GameAudio.Instance.Toggle();
            music.value = GameAudio.DefaultMusicVolume;
            effects.value = GameAudio.DefaultEffectsVolume;
            vibration.isOn = true;
            quality[1].onClick.Invoke();
            Option("reversePan", 0);
            Option("showTargets", 1);
            Option("moveInput", 1);
        }

        public void Back()
        {
            var language=area.Find("LanguageSelection");if(language!=null){Destroy(language.gameObject);return;}
            Destroy(gameObject);closed?.Invoke();
        }
        private void Update(){if(Input.GetKeyDown(KeyCode.Escape)&&transform.parent.GetComponent<MenuPresenter>()==null)Back();}
        private void RowLabel(string name,string value,float center)
        {
            var label=UiKit.Text(area,name,value,.30f,center-.025f,.565f,center+.025f,29,Color.white);
            label.enableAutoSizing=true;label.fontSizeMin=23;label.fontSizeMax=29;
        }
        private Slider Volume(string name,float center,float value)
        {
            var root=UiKit.Rect(area,name,.585f,center-.018f,.80f,center+.018f);
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var trackArea=UiKit.Rect(root,"Track",0,.28f,1,.72f);
            var track=trackArea.gameObject.AddComponent<Image>();track.sprite=UiKit.Catalog.panelSprite;track.type=Image.Type.Sliced;track.color=new Color(.01f,.045f,.15f);track.raycastTarget=false;
            var slider=root.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;slider.direction=Slider.Direction.LeftToRight;
            var fill=UiKit.Rect(trackArea,"Fill",0,0,1,1).gameObject.AddComponent<Image>();fill.sprite=UiKit.Catalog.panelSprite;fill.type=Image.Type.Sliced;fill.color=new Color(0,.78f,1);fill.raycastTarget=false;
            var handleArea=UiKit.Rect(root,"HandleArea",.035f,-.14f,.965f,1.14f);
            var handle=UiKit.Rect(handleArea,"Handle",0,0,0,1).gameObject.AddComponent<Image>();handle.sprite=UiKit.Catalog.circleSprite;handle.preserveAspect=true;handle.color=new Color(.48f,.9f,1);handle.rectTransform.sizeDelta=new Vector2(43,0);
            var outline=handle.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.85f,1,1);outline.effectDistance=new Vector2(2,2);
            slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.SetValueWithoutNotify(value);
            return slider;
        }
    }
}
