using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    // The painted plates contain scenery and frames only; all changing data and characters stay live.
    public static class ReferenceSkin
    {
        public static RectTransform Create(Transform parent,string name,string plate)
        {
            var root=UiKit.Rect(parent,name,0,0,1,1);var fill=root.gameObject.AddComponent<Image>();fill.color=new Color(.005f,.025f,.10f);
            var sprite=Resources.Load<Sprite>("ReferenceUI/"+plate);
            var bleed=UiKit.Rect(root,"FullBleed",0,0,1,1).gameObject.AddComponent<RawImage>();bleed.texture=sprite!=null?sprite.texture:null;bleed.color=sprite!=null?Color.white:UiKit.Navy;bleed.raycastTarget=false;bleed.gameObject.AddComponent<ReferenceBackdrop>();
            var area=UiKit.Rect(root,"PortraitComposition",0,0,1,1);
            var ratio=area.gameObject.AddComponent<AspectRatioFitter>();ratio.aspectMode=AspectRatioFitter.AspectMode.FitInParent;ratio.aspectRatio=9f/16;
            var art=area.gameObject.AddComponent<Image>();art.sprite=sprite;art.color=sprite!=null?Color.white:UiKit.Navy;art.raycastTarget=false;
            return area;
        }
        public static Button HotButton(Transform parent,string name,string label,float x0,float y0,float x1,float y1,float font=40)
        {
            var rect=UiKit.Rect(parent,name,x0,y0,x1,y1);var image=rect.gameObject.AddComponent<Image>();image.color=Color.clear;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
            rect.gameObject.AddComponent<ReferenceHitFeedback>();
            if(!string.IsNullOrEmpty(label)) {
                var text=UiKit.Text(rect,"Label",label,.04f,.08f,.96f,.92f,font,Color.white);text.fontStyle=FontStyles.Bold;
                var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(.28f,.09f,0,.85f);shadow.effectDistance=new Vector2(0,-3);
            }
            return button;
        }
        public static MenuCharacter Character(Transform parent,Infrastructure.VisualAssetCatalog catalog,int character,string pose,float x0,float y0,float x1,float y1)
        {
            var actor=UiKit.Rect(parent,"SelectedCharacter",x0,y0,x1,y1).gameObject.AddComponent<MenuCharacter>();actor.Configure(catalog,character,pose);return actor;
        }
        public static void ButtonIcon(Button button,ReferenceIconGraphic.Kind kind)
        {
            var icon=UiKit.Rect(button.transform,"Icon",.09f,.23f,.26f,.77f).gameObject.AddComponent<ReferenceIconGraphic>();icon.kind=kind;icon.color=Color.white;icon.raycastTarget=false;
            var label=button.GetComponentInChildren<TMP_Text>();if(label!=null)label.rectTransform.anchorMin=new Vector2(.28f,.08f);
        }
        public static Button ControlButton(Transform parent,string name,string label,float x0,float y0,float x1,float y1,float font)
        {
            var rect=UiKit.Rect(parent,name,x0,y0,x1,y1);var image=rect.gameObject.AddComponent<Image>();image.sprite=UiKit.Catalog.panelSprite;image.type=Image.Type.Sliced;image.color=new Color(.035f,.16f,.36f);
            var outline=image.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.1f,.45f,.95f);outline.effectDistance=new Vector2(2,2);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            UiKit.Text(rect,"Label",label,.025f,.05f,.975f,.95f,font,Color.white);return button;
        }
    }
}
