using System;
using System.Collections;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class ReferenceResults : MonoBehaviour
    {
        [SerializeField] private MenuCharacter characterView;
        [SerializeField] private RectTransform area;
        public MenuCharacter Character => characterView;
        public int DisplayedTotal {get;private set;}
        public static ReferenceResults Open(Transform parent, GameCatalog catalog, MatchState state, Action replay, Action menu,
            int? experience = null, CampaignReward reward = null, Action nextStage = null)
        {
            UiKit.Catalog=catalog;bool won=state.winner==0;
            if (UnityEngine.Application.isPlaying)
            {
                string title = won ? "پیروزی" : "شکست";
                if (state.config.IsCampaign) title += $" در مرحلهٔ {state.config.progressionLevel}";
                var composition = UiKit.ScreenPanel(parent, "ReferenceResult", title, FinishReason(state), won ? "Victory" : "Defeat");
                var live = composition.gameObject.AddComponent<ReferenceResults>();
                live.BuildLive(composition, catalog, state, replay, menu, experience, reward, nextStage);
                return live;
            }
            var prefab=won?catalog.victoryUI:catalog.defeatUI;
            if(prefab!=null)
            {
                var saved=Instantiate(prefab,parent,false).GetComponent<ReferenceResults>();
                saved.Bind(catalog,state,replay,menu,experience);return saved;
            }
            var area=ReferenceSkin.Create(parent,"ReferenceResult",won?"Victory":"Defeat");
            var view=area.parent.gameObject.AddComponent<ReferenceResults>();view.Build(area,catalog,state,replay,menu,experience);return view;
        }

        private void BuildLive(RectTransform root, GameCatalog catalog, MatchState state, Action replay, Action menu,
            int? experience, CampaignReward reward, Action nextStage)
        {
            area = root;
            bool won = state.winner == 0;
            int character = state.config.characters[0];
            DisplayedTotal = MatchScoring.Current(state, 0);

            var illustration = UiKit.Rect(root, "CharacterPanel", won ? .051f : .499f, .424f, won ? .525f : .949f, .818f);
            var light = UiKit.Rect(illustration, "PedestalAura", .038f, .08f, .965f, .36f).gameObject.AddComponent<PortalLight>();
            light.raycastTarget = false;
            light.shadow = !won;
            characterView = ReferenceSkin.Character(illustration, catalog.visuals, character, won ? "Win" : "Lose",
                .02f, won ? .117f : .08f, .98f, .99f);
            var nameCard = UiKit.PanelAt(illustration, "CharacterName", .092f, .027f, .908f, .166f, PortalTheme.Ink);
            UiKit.Accent(nameCard, won ? UiKit.Gold : UiKit.Cyan);
            UiKit.Text(nameCard.transform, "Name", catalog.characters[character].displayName,
                .052f, .04f, .948f, .96f, 34, won ? UiKit.Gold : PortalTheme.Mist);

            var metrics = UiKit.PanelAt(root, "MatchMetrics", won ? .538f : .051f, .447f, won ? .949f : .481f, .805f, PortalTheme.Ink);
            UiKit.Accent(metrics, won ? UiKit.Gold : UiKit.Cyan);
            int earnedExperience = reward?.experience ??
                (won && experience.HasValue && state.config.progressionLevel > 0 ? PlayerProgression.ExperiencePerWin : 0);
            Metric(metrics.transform, "TotalScore", "امتیاز شما", DisplayedTotal.ToString(), .744f);
            Metric(metrics.transform, "RobotScore", "امتیاز ربات", MatchScoring.Current(state, 1).ToString(), .523f);
            Metric(metrics.transform, "Experience", "تجربهٔ این بازی", "+" + earnedExperience, .302f);
            Metric(metrics.transform, "Coins", "سکهٔ این بازی", "+" + (reward?.coins ?? 0), .081f);

            var times = UiKit.PanelAt(root, "RemainingTime", .051f, .354f, .949f, .426f, UiKit.Panel);
            UiKit.Text(times.transform, "HumanTimeLabel", "زمان شما", .02f, .51f, .48f, .97f, 24, UiKit.Cyan);
            UiKit.Text(times.transform, "TimeCount", Clock(state, 0), .02f, .04f, .48f, .51f, 32, UiKit.Cyan, false);
            UiKit.Text(times.transform, "RobotTimeLabel", "زمان ربات", .52f, .51f, .98f, .97f, 24, UiKit.Gold);
            UiKit.Text(times.transform, "RobotTime", Clock(state, 1), .52f, .04f, .98f, .51f, 32, UiKit.Gold, false);

            if (experience.HasValue) Progress(root, state, experience.Value, reward);
            if (reward?.completedCampaign == true)
                UiKit.Text(root, "CampaignComplete", "کمپین تکمیل شد", .06f, .173f, .94f, .222f, 32, UiKit.Gold);
            else if (reward?.nextStage > 0)
                UiKit.Text(root, "StageUnlocked", $"مرحلهٔ {reward.nextStage} باز شد", .06f, .173f, .94f, .222f, 31, UiKit.Gold);

            if (nextStage != null)
                UiKit.ButtonAt(root, "Continue", "انتخاب مرحلهٔ بعد", .053f, .106f, .947f, .169f, true, 32)
                    .onClick.AddListener(() => nextStage());
            if (replay != null)
                UiKit.ButtonAt(root, "Accept", won ? "بازی دوباره" : "تلاش دوباره", .516f, .027f, .947f, .094f,
                    nextStage == null, 31).onClick.AddListener(() => replay());
            UiKit.ButtonAt(root, "Cancel", state.config.IsCampaign ? "بازگشت به مراحل" : "منوی اصلی",
                .053f, .027f, replay != null ? .485f : .947f, .094f, false, 29).onClick.AddListener(() => menu?.Invoke());
            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.Place(illustration, won ? wide ? .094f : .051f : .499f, .424f,
                    won ? .525f : wide ? .896f : .949f, .818f);
                PortalTheme.Place(metrics, won ? .538f : wide ? .142f : .051f, .447f, won ? wide ? .855f : .949f : .481f, .805f);
                PortalTheme.Place(times, wide ? .142f : .051f, .354f, wide ? .855f : .949f, .426f);
            });
        }

        private static string FinishReason(MatchState state)
        {
            bool won = state.winner == 0;
            switch (state.finishReason)
            {
                case "timeout": return won ? "زمان ربات تمام شد" : "زمان شما تمام شد";
                case "resign": return won ? "ربات مسابقه را واگذار کرد" : "شما مسابقه را واگذار کردید";
                case "walls": return won ? "آخرین دیوار ربات از بین رفت" : "آخرین دیوار شما از بین رفت";
                case "goal":
                    string goal = state.config.goal == GoalRule.Center ? "مرکز میدان" : "لبهٔ مقابل";
                    return won ? $"شما به {goal} رسیدید" : $"ربات زودتر به {goal} رسید";
                default: return "مسابقه به پایان رسید";
            }
        }

        private static string Clock(MatchState state, int player)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)state.players[player].secondsLeft));
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private static void Metric(Transform parent, string name, string label, string value, float y)
        {
            UiKit.Text(parent, name + "Label", label, .35f, y, .97f, y + .175f, 26, UiKit.Muted);
            UiKit.Text(parent, name, value, .048f, y, .39f, y + .175f, 32, UiKit.Cyan, false);
        }

        private void Progress(Transform root, MatchState state, int xp, CampaignReward reward)
        {
            bool campaign = reward != null;
            int level = campaign ? reward.tier : PlayerProgression.LevelForExperience(xp);
            int previous = campaign ? reward.previousTier : state.config.progressionLevel;
            bool advanced = previous > 0 && level > previous;
            int max = campaign ? 3 : PlayerProgression.MaxLevel;
            int low = campaign ? CampaignRules.ExperienceForTier(level) : (level - 1) * PlayerProgression.ExperiencePerLevel;
            int high = campaign ? CampaignRules.ExperienceForTier(level + 1) : level * PlayerProgression.ExperiencePerLevel;
            var panel = UiKit.PanelAt(root, "Progress", .051f, .226f, .949f, .338f, UiKit.Panel);
            UiKit.Accent(panel, advanced ? UiKit.Gold : UiKit.Cyan);
            string display = advanced ? $"ارتقا از سطح {previous} به {level}" : $"سطح {level}";
            display += level == max ? " • بالاترین سطح" : $" • {Mathf.Max(0, high - xp)} تجربه تا سطح بعد";
            UiKit.Text(panel.transform, "Level", display, .025f, .405f, .975f, .925f, 29, advanced ? UiKit.Gold : UiKit.Cyan);
            var track = UiKit.PanelAt(panel.transform, "ProgressTrack", .05f, .16f, .95f, .345f, PortalTheme.Ink, false);
            float value = level == max ? 1 : Mathf.InverseLerp(low, high, xp);
            if (value > 0)
            {
                var fill = UiKit.Rect(track.transform, "ProgressFill", 0, 0, 0, 1);
                PortalTheme.Shade(fill, "ProgressLight", 0, 1, new Color(.32f,.63f,.63f), advanced ? UiKit.Gold : UiKit.Cyan);
                StartCoroutine(Reveal(fill, value, advanced ? .94f : .44f));
            }
        }

        private static IEnumerator Reveal(RectTransform fill, float width, float duration)
        {
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                fill.anchorMax = new Vector2(Mathf.SmoothStep(0, width, time / duration), 1);
                yield return null;
            }
            fill.anchorMax = new Vector2(width, 1);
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
            SetCharacter(catalog, state.config.characters[0], won);
            var line = area.Find("ResultLine");
            if (line != null)
            {
                int left = Mathf.CeilToInt((float)state.players[0].secondsLeft);
                string reason = state.finishReason == "timeout" ? "پایان زمان" : state.finishReason == "resign" ? "واگذاری مسابقه" :
                    state.finishReason == "walls" ? "اتمام دیوارها" : "رسیدن به مقصد";
                line.GetComponent<TMP_Text>().text = $"{reason} • زمان باقی‌مانده {left / 60:00}:{left % 60:00}";
            }
            var total = area.Find("MatchScore");
            if (total != null) total.GetComponent<TMP_Text>().text = DisplayedTotal.ToString();
            var shop = area.Find("Shop");
            if (shop != null) shop.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() =>
            {
                var store = GetComponent<CampaignMenu>() ?? gameObject.AddComponent<CampaignMenu>();
                store.OpenShop(EscapeWay.Application.GameSession.Instance, catalog, () => {});
            });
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
                progress.gameObject.SetActive(characterView.gameObject.activeSelf);
                if(experience.HasValue&&state.config.progressionLevel>0)
                {
                    int level=PlayerProgression.LevelForExperience(experience.Value);
                    string levelLabel=level>state.config.progressionLevel?"ارتقا به سطح":"سطح";
                    progress.text=$"{PlayerProgression.ExperiencePerWin} تجربهٔ برد • {levelLabel} {level}\nسکه +0";
                }
                else progress.text="تجربه +0 • سکه +0";
            }
            else SetText("DefeatMessage", state.finishReason == "timeout" ? "زمان شما تمام شد" : state.finishReason == "walls" ? "آخرین دیوار از دست رفت" : state.finishReason == "resign" ? "مسابقه واگذار شد" : "حریف زودتر به مقصد رسید");
            if (area.GetComponent<Image>().sprite != null && !characterView.gameObject.activeSelf)
                BindArtwork(state, experience);
            area.Find("Accept").GetComponent<UnityEngine.UI.Button>().onClick.AddListener(()=>replay?.Invoke());
            area.Find("Cancel").GetComponent<UnityEngine.UI.Button>().onClick.AddListener(()=>menu?.Invoke());
        }
        private void BindArtwork(MatchState state, int? experience)
        {
            var art = area.GetComponent<Image>().sprite;
            if (state.winner != 0)
            {
                bool mage = state.config.characters[0] == 2;
                float y = mage ? .695f : .703f;
                var label = ReferencePicture.Value(area, "DefeatScore", art,
                    new Rect(.499f, y, .141f, .049f), new Rect(.643f, y, .035f, .049f), "", .94f);
                ReferencePicture.UpdateValue(label, DisplayedTotal.ToString(), "1250");
                if (mage)
                {
                    ReferencePicture.Place((RectTransform)area.Find("Accept"), Rect.MinMaxRect(.337f, .771f, .699f, .900f));
                    ReferencePicture.Place((RectTransform)area.Find("Cancel"), Rect.MinMaxRect(.089f, .775f, .337f, .894f));
                    ReferencePicture.Place((RectTransform)area.Find("Shop"), Rect.MinMaxRect(.697f, .775f, .953f, .893f));
                }
                return;
            }

            var reward = EscapeWay.Application.GameSession.Instance?.Campaign.Profile.lastReward;
            bool earnedCampaignReward = state.config.IsCampaign && reward != null && reward.matchId == state.matchId;
            int xp = earnedCampaignReward ? reward.experience :
                experience.HasValue && state.config.progressionLevel > 0 ? PlayerProgression.ExperiencePerWin : 0;
            int coins = earnedCampaignReward ? reward.coins : 0;
            int before = earnedCampaignReward ? reward.previousTier : Mathf.Max(1, state.config.progressionLevel);
            int after = earnedCampaignReward ? reward.tier :
                experience.HasValue && state.config.progressionLevel > 0 ? PlayerProgression.LevelForExperience(experience.Value) : before;
            SetArtValue(art, "ExperienceValue", "+" + xp, "+250",
                new Rect(.521f, .353f, .161f, .051f), new Rect(.679f, .354f, .024f, .047f));
            SetArtValue(art, "RewardCoins", "+" + coins, "+750",
                new Rect(.523f, .471f, .162f, .054f), new Rect(.679f, .475f, .035f, .050f));
            SetArtValue(art, "PreviousLevel", "Lv. " + before, "Lv. 4",
                new Rect(.279f, .678f, .130f, .047f), new Rect(.408f, .678f, .017f, .047f));
            SetArtValue(art, "CurrentLevel", "Lv. " + after, "Lv. 5",
                new Rect(.594f, .678f, .130f, .048f), new Rect(.725f, .678f, .012f, .048f));
            if (before == after)
            {
                ReferencePicture.Value(area, "LevelHeading", art,
                    new Rect(.385f, .601f, .260f, .058f), new Rect(.665f, .601f, .026f, .058f), "سطح فعلی", .9f, true, UiKit.Gold);
            }
        }

        private void SetArtValue(Sprite art, string name, string value, string printed, Rect bounds, Rect background)
        {
            var label = ReferencePicture.Value(area, name, art, bounds, background, value, .86f);
            ReferencePicture.UpdateValue(label, value, printed);
        }

        private void SetCharacter(GameCatalog catalog, int id, bool won)
        {
            characterView.Configure(catalog.visuals, id, won ? "Win" : "Lose");
            var art = won ? catalog.winArt : catalog.characters[id].defeat;
            if (art != null) area.GetComponent<UnityEngine.UI.Image>().sprite = art;
        }
        public void PreviewCharacter(GameCatalog catalog, int id, bool won)
        {
            if (!UnityEngine.Application.isPlaying) SetCharacter(catalog, id, won);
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
