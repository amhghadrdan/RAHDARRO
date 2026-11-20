using System;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceResults : MonoBehaviour
    {
        [SerializeField] private MenuCharacter characterView;
        [SerializeField] private RectTransform area;
        public MenuCharacter Character => characterView;
        public int DisplayedTotal {get;private set;}
        public static ReferenceResults Open(Transform parent,GameCatalog catalog,MatchState state,Action replay,Action menu,int? experience=null)
        {
            UiKit.Catalog=catalog;bool won=state.winner==0;
            var prefab=won?catalog.victoryUI:catalog.defeatUI;
            if(prefab!=null)
            {
                var saved=Instantiate(prefab,parent,false).GetComponent<ReferenceResults>();
                saved.Bind(catalog,state,replay,menu,experience);return saved;
            }
            var area=ReferenceSkin.Create(parent,"ReferenceResult",won?"Victory":"Defeat");
            var view=area.parent.gameObject.AddComponent<ReferenceResults>();view.Build(area,catalog,state,replay,menu,experience);return view;
        }
        private void Build(RectTransform area,GameCatalog catalog,MatchState state,Action replay,Action menu,int? experience)
        {
            this.area=area;
            bool won=state.winner==0;DisplayedTotal=MatchScoring.Current(state,0);
            if(won) {
                var score=MatchScoring.Breakdown(state,0);
                UiKit.Text(area,"VictoryMessage","راه رو بستی، دیوارها رو منفجر کردی\nو تا آخر مسیر رو حفظ کردی!",.34f,.627f,.72f,.678f,24,UiKit.Muted);
                ScoreRow(area,"Time","زمان",state.config.scoringVersion==1?"هر ثانیه = 2 امتیاز":"امتیاز زمان ذخیره‌شده",(score.seconds/60).ToString("00")+":"+(score.seconds%60).ToString("00"),score.timePoints,.575f);
                ScoreRow(area,"RemainingWalls","دیوارهای باقی‌مانده","هر دیوار = 30 امتیاز",score.remainingWalls.ToString(),score.remainingWallPoints,.505f);
                ScoreRow(area,"HealthyWalls","دیوارهای سالم","هر دیوار = 10 امتیاز",score.healthyWalls.ToString(),score.healthyWallPoints,.435f);
                ScoreRow(area,"WinBonus","امتیاز برد",state.config.scoringVersion==1?"برد = 300 امتیاز":"برد = 1000 امتیاز","",score.winPoints,.365f);
                UiKit.Text(area,"TotalLabel","مجموع امتیاز",.405f,.257f,.61f,.307f,31,Color.white);
                var total=UiKit.Text(area,"TotalScore",DisplayedTotal.ToString(),.63f,.253f,.76f,.313f,58,Color.white,false);total.fontStyle=FontStyles.Bold;total.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectDistance=new Vector2(2,-3);
                var progress=UiKit.Text(area,"WinExperience","",.34f,.211f,.76f,.251f,24,UiKit.Gold);
                progress.enableAutoSizing=true;progress.fontSizeMin=18;progress.fontSizeMax=24;
                var next=ReferenceSkin.HotButton(area,"Accept","ادامه",.35f,.146f,.70f,.208f,39);ReferenceSkin.ButtonIcon(next,ReferenceIconGraphic.Kind.Play);
                UiKit.ButtonAt(area,"Cancel","منوی اصلی",.69f,.035f,.94f,.076f,false,24);
                characterView=ReferenceSkin.Character(area,catalog.visuals,state.config.characters[0],"Win",.015f,.055f,.30f,.36f);
            } else {
                string message=state.finishReason=="timeout"?"زمانت تموم شد...\nاما نگران نباش، دفعهٔ بعد قوی‌تر برمی‌گردی!":"این بار رقیب زودتر به مقصد رسید...\nاما نگران نباش، دفعهٔ بعد قوی‌تر برمی‌گردی!";
                UiKit.Text(area,"DefeatMessage",message,.20f,.612f,.80f,.683f,29,UiKit.Muted);
                var again=ReferenceSkin.HotButton(area,"Accept","دوباره تلاش کن",.29f,.522f,.72f,.591f,37);ReferenceSkin.ButtonIcon(again,ReferenceIconGraphic.Kind.Back);
                var home=ReferenceSkin.HotButton(area,"Cancel","منوی اصلی",.32f,.446f,.69f,.497f,32);ReferenceSkin.ButtonIcon(home,ReferenceIconGraphic.Kind.Home);
                characterView=ReferenceSkin.Character(area,catalog.visuals,state.config.characters[0],"Lose",.025f,.035f,.40f,.34f);
            }
            Bind(catalog,state,replay,menu,experience);
        }
        private void Bind(GameCatalog catalog,MatchState state,Action replay,Action menu,int? experience)
        {
            bool won=state.winner==0;DisplayedTotal=MatchScoring.Current(state,0);
            characterView.Configure(catalog.visuals,state.config.characters[0],won?"Win":"Lose");
            if(won)
            {
                var score=MatchScoring.Breakdown(state,0);
                SetText("TimeRule",state.config.scoringVersion==1?"هر ثانیه = 2 امتیاز":"امتیاز زمان ذخیره‌شده");
                SetText("WinBonusRule",state.config.scoringVersion==1?"برد = 300 امتیاز":"برد = 1000 امتیاز");
                SetText("TimeCount",(score.seconds/60).ToString("00")+":"+(score.seconds%60).ToString("00"));SetText("TimePoints","+"+score.timePoints);
                SetText("RemainingWallsCount",score.remainingWalls.ToString());SetText("RemainingWallsPoints","+"+score.remainingWallPoints);
                SetText("HealthyWallsCount",score.healthyWalls.ToString());SetText("HealthyWallsPoints","+"+score.healthyWallPoints);
                SetText("WinBonusPoints","+"+score.winPoints);SetText("TotalScore",DisplayedTotal.ToString());
                var progress=area.Find("WinExperience").GetComponent<TMP_Text>();
                progress.gameObject.SetActive(experience.HasValue&&state.config.progressionLevel>0);
                if(progress.gameObject.activeSelf)
                {
                    int level=PlayerProgression.LevelForExperience(experience.Value);
                    string levelLabel=level>state.config.progressionLevel?"ارتقا به سطح":"سطح";
                    progress.text=$"{PlayerProgression.ExperiencePerWin} تجربهٔ برد • {levelLabel} {level}";
                }
            }
            else SetText("DefeatMessage",state.finishReason=="timeout"?"زمانت تموم شد...\nاما نگران نباش، دفعهٔ بعد قوی‌تر برمی‌گردی!":"این بار رقیب زودتر به مقصد رسید...\nاما نگران نباش، دفعهٔ بعد قوی‌تر برمی‌گردی!");
            area.Find("Accept").GetComponent<UnityEngine.UI.Button>().onClick.AddListener(()=>replay?.Invoke());
            area.Find("Cancel").GetComponent<UnityEngine.UI.Button>().onClick.AddListener(()=>menu?.Invoke());
        }
        private void SetText(string name,string value)=>area.Find(name).GetComponent<TMP_Text>().text=value;
        private static void ScoreRow(Transform area,string name,string title,string description,string count,int points,float center)
        {
            UiKit.Text(area,name+"Label",title,.367f,center-.006f,.60f,center+.023f,27,Color.white);
            UiKit.Text(area,name+"Rule",description,.36f,center-.029f,.60f,center-.004f,15,UiKit.Muted);
            UiKit.Text(area,name+"Count",count,.603f,center-.023f,.693f,center+.023f,25,Color.white,false);
            var pointsText=UiKit.Text(area,name+"Points","+"+points,.69f,center-.023f,.767f,center+.023f,24,Color.white,false);pointsText.enableAutoSizing=true;pointsText.fontSizeMin=18;pointsText.fontSizeMax=24;
            var star=UiKit.Rect(area,name+"Star",.77f,center-.012f,.802f,center+.012f).gameObject.AddComponent<ReferenceIconGraphic>();star.kind=ReferenceIconGraphic.Kind.Star;star.color=UiKit.Gold;star.raycastTarget=false;
        }
    }
}
