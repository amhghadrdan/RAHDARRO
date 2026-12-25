using System;
using System.Collections;
using System.IO;
using EscapeWay.Application;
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
                var composition = UiKit.PanelAt(parent, "ReferenceResult", 0, 0, 1, 1, PortalTheme.Ink, false);
                composition.sprite = null;
                var live = composition.gameObject.AddComponent<ReferenceResults>();
                live.BuildLive(composition.rectTransform, catalog, state, replay, menu, experience, reward, nextStage);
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
            if (!state.config.IsCampaign || reward?.matchId != state.matchId) reward = null;
            DisplayedTotal = MatchScoring.Current(state, 0);

            var accent = won ? UiKit.Gold : new Color(.59f, .77f, 1f);
            var glass = won ? new Color(.063f, .14f, .19f, .96f) : new Color(.046f, .077f, .17f, .96f);
            PortalTheme.Background(root, won ? "Victory" : "Defeat");
            PortalTheme.Shade(root, "TitleVignette", .71f, 1, Color.clear, new Color(.017f, .049f, .10f, .92f));
            PortalTheme.Shade(root, "FootVignette", 0, .56f, new Color(.012f, .027f, .064f, .98f), Color.clear);

            var illustration = UiKit.Rect(root, "CharacterPanel", 0, 0, 1, 1);
            var light = UiKit.Rect(illustration, "PedestalAura", .04f, .01f, .96f, .80f).gameObject.AddComponent<ResultGlow>();
            light.raycastTarget = false;
            light.color = won ? new Color(1f, .69f, .23f, .42f) : new Color(.31f, .44f, .96f, .26f);
            characterView = UiKit.Rect(illustration, "SelectedCharacter", 0, .083f, 1, 1).gameObject.AddComponent<MenuCharacter>();
            characterView.SetPresentation(true, won ? .22f : .28f);
            characterView.Configure(catalog.visuals, character, won ? "Win" : "Lose");

            var nameCard = UiKit.PanelAt(illustration, "CharacterName", .25f, .015f, .75f, .159f, glass, false);
            nameCard.raycastTarget = false;
            var name = UiKit.Text(nameCard.transform, "Name", catalog.characters[character].displayName,
                .02f, .04f, .98f, .96f, 31, PortalTheme.Mist);
            Fit(name, 19, 31);

            string title = won ? "پیروزی" : "شکست";
            if (state.config.IsCampaign) title += $" در مرحلهٔ {state.config.progressionLevel}";
            var heading = UiKit.Text(root, "Heading", title, 0, 0, 1, 1, 68, accent);
            heading.fontStyle = FontStyles.Bold;
            Fit(heading, 36, 68);
            var subtitle = UiKit.Text(root, "Subtitle", FinishReason(state), 0, 0, 1, 1, 31, PortalTheme.Mist);
            Fit(subtitle, 21, 31);

            var metrics = UiKit.PanelAt(root, "MatchMetrics", 0, 0, 1, 1, glass);
            UiKit.Accent(metrics, accent);
            var divider = new Color(.58f, .74f, .85f, .22f);
            PortalTheme.Shade(metrics.transform, "ScoreDivider", .08f, .92f, divider, divider, .499f, .501f);
            Metric(metrics.transform, "TotalScore", "امتیاز شما", DisplayedTotal.ToString(), .51f, .97f, .35f, .93f, UiKit.Cyan, 47);
            Metric(metrics.transform, "RobotScore", "امتیاز ربات", MatchScoring.Current(state, 1).ToString(), .03f, .49f, .35f, .93f, new Color(.99f, .78f, .50f), 43);
            var times = UiKit.Rect(metrics.transform, "RemainingTime", .04f, .065f, .96f, .36f);
            var timeTint = new Color(.80f, .89f, .94f);
            var humanTime = UiKit.Text(times, "TimeCount", Clock(state, 0), .52f, 0, .73f, 1, 26, timeTint, false);
            var humanLabel = UiKit.Text(times, "HumanTimeLabel", "زمان شما", .73f, 0, 1, 1, 23, PortalTheme.Mist);
            var robotTime = UiKit.Text(times, "RobotTime", Clock(state, 1), 0, 0, .21f, 1, 26, timeTint, false);
            var robotLabel = UiKit.Text(times, "RobotTimeLabel", "زمان ربات", .21f, 0, .48f, 1, 23, PortalTheme.Mist);
            Fit(humanTime, 18, 26);
            Fit(humanLabel, 16, 23);
            Fit(robotTime, 18, 26);
            Fit(robotLabel, 16, 23);

            int earnedExperience = reward?.experience ?? RecordedSoloExperience(state, experience);
            var rewards = UiKit.PanelAt(root, "MatchRewards", 0, 0, 1, 1, glass, false);
            PortalTheme.Shade(rewards.transform, "RewardDivider", .14f, .86f, divider, divider, .499f, .501f);
            Metric(rewards.transform, "Experience", "تجربهٔ این بازی", "+" + earnedExperience, .51f, .98f, .05f, .95f, UiKit.Cyan, 34);
            Metric(rewards.transform, "Coins", "سکهٔ این بازی", "+" + (reward?.coins ?? 0), .02f, .49f, .05f, .95f, UiKit.Gold, 34);

            float settle = won ? .14f : .08f;
            bool showProgress = experience.HasValue && (reward != null || !state.config.IsCampaign && state.config.progressionLevel > 0);
            var progress = showProgress ? Progress(root, experience.Value, earnedExperience, reward, glass, settle + .25f) : null;
            bool hasNext = nextStage != null;
            var stageStatus = reward?.completedCampaign == true
                ? UiKit.Text(root, "CampaignComplete", "کمپین تکمیل شد", 0, 0, 1, 1, 30, UiKit.Gold)
                : reward?.nextStage > 0
                    ? UiKit.Text(root, "StageUnlocked", $"مرحلهٔ {reward.nextStage} باز شد", 0, 0, 1, 1, 29, UiKit.Gold)
                    : null;
            if (stageStatus != null) Fit(stageStatus, 22, 30);

            var actions = UiKit.Rect(root, "ResultActions", 0, 0, 1, 1);
            if (hasNext)
                UiKit.ButtonAt(actions, "Continue", "انتخاب مرحلهٔ بعد", 0, .51f, 1, 1, true, 32)
                    .onClick.AddListener(() => nextStage());
            float actionTop = hasNext ? .44f : 1;
            if (replay != null)
                UiKit.ButtonAt(actions, "Accept", won ? "بازی دوباره" : "تلاش دوباره", .518f, 0, 1, actionTop, !hasNext, 31)
                    .onClick.AddListener(() => replay());
            UiKit.ButtonAt(actions, "Cancel", state.config.IsCampaign ? "بازگشت به مراحل" : "منوی اصلی",
                0, 0, replay != null ? .482f : 1, actionTop, false, 29).onClick.AddListener(() => menu?.Invoke());

            float heroBottom = showProgress ? .474f : .415f;
            float metricsBottom = showProgress ? .319f : .264f;
            float rewardsBottom = showProgress ? .231f : .178f;
            var typography = root.GetComponentsInChildren<TMP_Text>(true);
            var fontCaps = new Vector2[typography.Length];
            for (int i = 0; i < typography.Length; i++)
                fontCaps[i] = new Vector2(typography[i].fontSizeMin, typography[i].fontSizeMax);
            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.Place(illustration, wide ? .071f : .066f, wide ? .123f : heroBottom,
                    wide ? .524f : .934f, wide ? .937f : .851f);
                PortalTheme.Place(heading, wide ? .548f : .045f, wide ? .818f : .893f, wide ? .928f : .955f, wide ? .936f : .976f);
                PortalTheme.Place(subtitle, wide ? .548f : .07f, wide ? .76f : .849f, wide ? .928f : .93f, wide ? .818f : .896f);
                PortalTheme.Place(metrics, wide ? .548f : .053f, wide ? .524f : metricsBottom,
                    wide ? .928f : .947f, wide ? .746f : heroBottom - .006f);
                PortalTheme.Place(rewards, wide ? .548f : .053f, wide ? .394f : rewardsBottom,
                    wide ? .928f : .947f, wide ? .511f : metricsBottom - .01f);
                if (progress != null)
                    PortalTheme.Place(progress, wide ? .548f : .053f, wide ? .279f : .153f, wide ? .928f : .947f, wide ? .382f : .219f);
                if (stageStatus != null)
                    PortalTheme.Place(stageStatus, wide ? .548f : .053f, wide ? .219f : .114f, wide ? .928f : .947f, wide ? .274f : .151f);
                PortalTheme.Place(actions, wide ? .548f : .053f, wide ? .07f : .021f,
                    wide ? .928f : .947f, wide ? (hasNext ? .21f : .151f) : (hasNext ? .11f : .084f));
                for (int i = 0; i < typography.Length; i++)
                {
                    float scale = wide && typography[i] != heading ? 1.43f : 1f;
                    var limits = fontCaps[i] * scale;
                    Fit(typography[i], limits.x, limits.y);
                }
            });

            StartCoroutine(FadeIn(metrics, settle, .24f));
            StartCoroutine(FadeIn(rewards, settle + .15f, .24f));
            if (stageStatus != null) StartCoroutine(FadeIn(stageStatus, settle + .39f, .22f));
            StartCoroutine(FadeIn(actions, hasNext ? settle + .43f : settle + .22f, .2f, true));
            if (won) StartCoroutine(Pulse(light, 0, .83f, .37f, .24f));
        }

        private static int RecordedSoloExperience(MatchState state, int? experience)
        {
            if (state.config.IsCampaign || state.phase != MatchPhase.Finished || state.winner != 0 ||
                state.config.progressionLevel < 1 || state.config.progressionLevel > PlayerProgression.MaxLevel ||
                experience.GetValueOrDefault() < PlayerProgression.ExperiencePerWin)
                return 0;
            var session = GameSession.Instance;
            if (session?.Engine?.State == state)
            {
                // A failed history write must not report a reward funded by a prior match's experience.
                if (!MatchHistoryStore.EarnsExperience(state)) return 0;
                string directory = Path.GetDirectoryName(session.Saves.PathName);
                if (!new MatchHistoryStore(directory).Contains(state.matchId)) return 0;
            }
            return PlayerProgression.ExperiencePerWin;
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

        private static void Fit(TMP_Text text, float minimum, float maximum)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = minimum;
            text.fontSizeMax = maximum;
#if UNITY_6000_0_OR_NEWER
            text.textWrappingMode = TextWrappingModes.NoWrap;
#else
            text.enableWordWrapping = false;
#endif
        }

        private static void Metric(Transform parent, string name, string label, string value,
            float left, float right, float bottom, float top, Color accent, float size)
        {
            float split = Mathf.Lerp(bottom, top, .56f);
            var caption = UiKit.Text(parent, name + "Label", label, left, split, right, top, 24, PortalTheme.Mist);
            var number = UiKit.Text(parent, name, value, left, bottom, right, split, size, accent, false);
            number.fontStyle = FontStyles.Bold;
            Fit(caption, 18, 24);
            Fit(number, 24, size);
        }

        private Image Progress(Transform root, int xp, int earnedExperience, CampaignReward reward, Color glass, float delay)
        {
            bool campaign = reward != null;
            int level = campaign ? reward.tier : PlayerProgression.LevelForExperience(xp);
            int previous = campaign ? reward.previousTier : PlayerProgression.LevelForExperience(xp - earnedExperience);
            bool advanced = earnedExperience > 0 && previous > 0 && level > previous;
            int max = campaign ? 3 : PlayerProgression.MaxLevel;
            int low = campaign ? CampaignRules.ExperienceForTier(level) : (level - 1) * PlayerProgression.ExperiencePerLevel;
            int high = campaign ? CampaignRules.ExperienceForTier(level + 1) : level * PlayerProgression.ExperiencePerLevel;
            var panel = UiKit.PanelAt(root, "Progress", 0, 0, 1, 1, glass, advanced);
            if (advanced)
            {
                UiKit.Accent(panel, UiKit.Gold);
                var gleam = UiKit.Rect(panel.transform, "PromotionLight", .09f, 0, .91f, 1).gameObject.AddComponent<ResultGlow>();
                gleam.color = new Color(1f, .65f, .22f, .06f);
                gleam.raycastTarget = false;
                StartCoroutine(Pulse(gleam, delay + .12f, .68f, .46f, .09f));
            }
            string display = advanced ? $"ارتقا از سطح {previous} به {level}" : $"سطح {level}";
            if (campaign) display = "شخصیت • " + display;
            if (!advanced) display += level == max ? " • بالاترین سطح" : $" • {Mathf.Max(0, high - xp)} تجربه تا سطح بعد";
            var detail = UiKit.Text(panel.transform, "Level", display, .025f, .35f, .975f, .94f, 28, advanced ? UiKit.Gold : PortalTheme.Mist);
            Fit(detail, 18, 28);
            var track = UiKit.PanelAt(panel.transform, "ProgressTrack", .06f, .14f, .94f, .28f, new Color(.018f, .034f, .065f), false);
            var fill = UiKit.Rect(track.transform, "ProgressFill", 1, 0, 1, 1);
            PortalTheme.Shade(fill, "ProgressLight", 0, 1, new Color(.19f, .46f, .56f), advanced ? UiKit.Gold : UiKit.Cyan);
            float value = level == max ? 1 : Mathf.InverseLerp(low, high, xp);
            StartCoroutine(FadeIn(panel, delay, .24f));
            StartCoroutine(Reveal(fill, value, delay + .08f, advanced ? .63f : .30f));
            return panel;
        }

        private static IEnumerator FadeIn(Component part, float delay, float duration, bool interactive = false)
        {
            var group = part.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            group.interactable = false;
            yield return new WaitForSecondsRealtime(delay);
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(0, 1, time / duration);
                if (interactive && group.alpha >= .65f) group.blocksRaycasts = group.interactable = true;
                yield return null;
            }
            group.alpha = 1;
            group.blocksRaycasts = group.interactable = interactive;
        }

        private static IEnumerator Reveal(RectTransform fill, float width, float delay, float duration)
        {
            yield return new WaitForSecondsRealtime(delay);
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                fill.anchorMin = new Vector2(Mathf.SmoothStep(1, 1 - width, time / duration), 0);
                yield return null;
            }
            fill.anchorMin = new Vector2(1 - width, 0);
        }

        private static IEnumerator Pulse(ResultGlow light, float delay, float duration, float peak, float rest)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            var tint = light.color;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                var frame = tint;
                float phase = time / duration;
                frame.a = Mathf.Lerp(Mathf.Lerp(tint.a, rest, phase), peak, Mathf.Sin(Mathf.PI * phase));
                light.color = frame;
                yield return null;
            }
            tint.a = rest;
            light.color = tint;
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

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ResultGlow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            const int segments = 32;
            const int rings = 4;
            mesh.AddVert(bounds.center, color, Vector2.zero);
            for (int ring = 1; ring <= rings; ring++)
            {
                float radius = ring / (float)rings;
                var tint = color;
                tint.a *= (1 - radius) * (1 - radius);
                for (int i = 0; i < segments; i++)
                {
                    float angle = 2 * Mathf.PI * i / segments;
                    var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    mesh.AddVert(bounds.center + Vector2.Scale(direction, bounds.size) * (.5f * radius), tint, Vector2.zero);
                }
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                mesh.AddTriangle(0, 1 + i, 1 + next);
                for (int ring = 1; ring < rings; ring++)
                {
                    int inner = 1 + (ring - 1) * segments;
                    int outer = inner + segments;
                    mesh.AddTriangle(inner + i, outer + i, outer + next);
                    mesh.AddTriangle(inner + i, outer + next, inner + next);
                }
            }
        }
    }
}
