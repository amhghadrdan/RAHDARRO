using System;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceSettings : MonoBehaviour
    {
        public Slider music,effects;
        public Toggle vibration;
        public Button[] quality;
        [SerializeField] private MenuCharacter characterView;
        public MenuCharacter Character => characterView;
        [SerializeField] private RectTransform area;
        private Action closed;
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
            music=Volume("MusicVolume",.611f,GameAudio.Instance==null?.55f:GameAudio.Instance.Muted?0:GameAudio.Instance.MusicVolume);
            effects=Volume("EffectsVolume",.542f,GameAudio.Instance==null?.9f:GameAudio.Instance.Muted?0:GameAudio.Instance.EffectsVolume);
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
            closed=onClosed;characterView.Configure(catalog.visuals,character,"Idle");
            music.SetValueWithoutNotify(GameAudio.Instance==null?.55f:GameAudio.Instance.Muted?0:GameAudio.Instance.MusicVolume);
            effects.SetValueWithoutNotify(GameAudio.Instance==null?.9f:GameAudio.Instance.Muted?0:GameAudio.Instance.EffectsVolume);
            float lastMusic=music.value,lastEffects=effects.value;
            void SaveAudio(float value){if(!UnityEngine.Application.isPlaying||GameAudio.Instance==null||Mathf.Approximately(lastMusic,music.value)&&Mathf.Approximately(lastEffects,effects.value))return;lastMusic=music.value;lastEffects=effects.value;if(GameAudio.Instance.Muted)GameAudio.Instance.Toggle();GameAudio.Instance.SetVolumes(music.value,effects.value);}
            music.onValueChanged.AddListener(SaveAudio);effects.onValueChanged.AddListener(SaveAudio);
            var track=vibration.GetComponent<Image>();var thumb=vibration.transform.Find("Thumb").GetComponent<Image>();
            void PaintVibration(bool value){track.color=value?new Color(.35f,1,.025f):new Color(.055f,.12f,.24f);thumb.rectTransform.anchorMin=new Vector2(value?.55f:.03f,.03f);thumb.rectTransform.anchorMax=new Vector2(value?.97f:.45f,.97f);}
            vibration.SetIsOnWithoutNotify(GamePreferences.Vibration);PaintVibration(vibration.isOn);
            vibration.onValueChanged.AddListener(value=>{GamePreferences.SetVibration(value);PaintVibration(value);if(value)GamePreferences.Pulse();});
            void PaintQuality(){for(int i=0;i<3;i++)quality[i].GetComponent<Image>().color=i==GamePreferences.Graphics?new Color(0,.66f,1):new Color(.03f,.12f,.29f);}
            for(int i=0;i<quality.Length;i++){int choice=i;quality[i].onClick.AddListener(()=>{GamePreferences.SetGraphics(choice);PaintQuality();});}
            PaintQuality();
            area.Find("Language").GetComponent<Button>().onClick.AddListener(()=>{var box=UiKit.Modal(area,"زبان بازی","فارسی","انتخاب فارسی",null,"بازگشت");box.name="LanguageSelection";});
            area.Find("CloseSettings").GetComponent<Button>().onClick.AddListener(Back);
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
