using System;
using System.Threading;
using System.Threading.Tasks;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeWay.Application
{
    public sealed class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }
        public GameCatalog catalog;
        public bool bootstrap;
        public MatchEngine Engine { get; private set; }
        public bool ShowCampaignOnMenu { get; set; }
        public int CampaignStageToSelect { get; set; }
        public CampaignStore Campaign { get; private set; }
        public MatchSaveStore Saves { get; private set; }
        private int duelExperience;
        public bool HasDuelWin => duelExperience > 0;
        public int Experience => (int)Math.Min(int.MaxValue, (long)duelExperience + Campaign.Profile.AccountExperience);
        public int Level => PlayerProgression.LevelForExperience(Experience);
        public int BestScore => Math.Max(history.BestScore, Campaign.Profile.bestScore);
        public bool HasSavedMatch => LoadSavedMatch() != null;
        public bool Paused { get; private set; }
        public bool Busy { get; set; }
        public bool ClockArmed { get; set; }
        public bool RestoredSession { get; private set; }
        public event Action<CommandResult> Changed;
        private double lastTick, lastSave;
        private long commandId;
        private MatchHistoryStore history;
        private string recordedMatchId;
        private string saveDirectory;
        public bool CampaignPreview { get; private set; }
        private CancellationTokenSource botCancellation;
        private Task<BotDecision> botTask;
        private int botEpoch, taskEpoch;
        public bool BotThinking => botTask!=null;
        public BotDecision LastBotDecision { get; private set; }
        public bool HumanTurn => Engine!=null && (!Engine.State.config.solo || Engine.State.activePlayer==0);
        public void CancelBot()
        {
            botEpoch++;botCancellation?.Cancel();botCancellation?.Dispose();botCancellation=null;botTask=null;
        }
        private void UpdateBot()
        {
            if(Engine==null||!Engine.State.config.solo||Engine.State.activePlayer!=1||Paused||Busy||!ClockArmed||Engine.State.handoverPending||Engine.State.phase==MatchPhase.Finished)return;
            if(botTask==null)
            {
                var snapshot=MatchSnapshots.Copy(Engine.State);botCancellation?.Dispose();botCancellation=new CancellationTokenSource();var token=botCancellation.Token;taskEpoch=botEpoch;
                botTask=Task.Run(()=>{try{return new OfflineBot().Decide(snapshot,MatchPacing.BotDecisionMilliseconds,token);}catch(OperationCanceledException){return null;}},token);return;
            }
            if(!botTask.IsCompleted)return;
            var task=botTask;botTask=null;int epoch=taskEpoch;
            if(task.IsCanceled||task.IsFaulted){if(task.Exception!=null)Debug.LogException(task.Exception);return;}
            var decision=task.Result;
            if(decision==null||epoch!=botEpoch||!AcceptBotDecision(decision,epoch))return;
        }
        public bool AcceptBotDecision(BotDecision decision,int epoch)
        {
            var s=Engine?.State;
            if(decision?.command==null||s==null||epoch!=botEpoch||!s.config.solo||s.activePlayer!=1||decision.player!=1||decision.matchId!=s.matchId||decision.turn!=s.turn||Paused||Busy||!ClockArmed)return false;
            LastBotDecision=decision;var c=decision.command;
            return SendAs(true,c.kind,c.target,c.wallId,c.orientation,c.wallKind,c.bombKind,c.item).accepted;
        }
        public int BotEpoch => botEpoch;
        public void SuspendForPresentation() { Tick(); Busy=true; ClockArmed=false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            saveDirectory = UnityEngine.Application.persistentDataPath;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string testDirectory = System.Environment.GetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR");
            if (!string.IsNullOrWhiteSpace(testDirectory)) saveDirectory = System.IO.Path.GetFullPath(testDirectory);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android shared/FUSE storage disallows the hard link used by
            // File.Replace backups. Private app storage supports atomic replace.
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var files = activity.Call<AndroidJavaObject>("getFilesDir")) saveDirectory = files.Call<string>("getAbsolutePath");
#endif
            Saves = new MatchSaveStore(saveDirectory,version:3); history = new MatchHistoryStore(saveDirectory);
            Campaign = new CampaignStore(saveDirectory);
            duelExperience = history.ReadExperience();
            lastTick = Time.realtimeSinceStartupAsDouble;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if UNITY_EDITOR
            UnityEngine.Application.runInBackground = !string.IsNullOrWhiteSpace(testDirectory);
#else
            UnityEngine.Application.runInBackground = false;
#endif
            UnityEngine.Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }
        private void Start() { if (bootstrap) SceneManager.LoadScene("MainMenu"); }
        public static GameSession Ensure(GameCatalog catalog)
        {
            if (Instance != null) return Instance;
            var obj = new GameObject("GameSession"); var session = obj.AddComponent<GameSession>(); session.catalog = catalog; return session;
        }
        public void NewMatch(MatchConfig config, IDiceSource dice = null, bool trackProgression = false)
        {
            if (Engine?.State.phase == MatchPhase.Finished && recordedMatchId != Engine.State.matchId)
                Save(false);
            if (trackProgression && config.solo)
            {
                duelExperience = Math.Max(duelExperience, history.ReadExperience());
                config = config.Copy();
                config.progressionLevel = PlayerProgression.LevelForExperience(Experience);
            }
            CampaignPreview = false;
            CancelBot(); Saves=new MatchSaveStore(saveDirectory,version:config.rulesVersion); RestoredSession=false; Engine = new MatchEngine(config, dice); commandId = 0; Paused = Busy = ClockArmed = false;
            lastTick = Time.realtimeSinceStartupAsDouble; Saves.Save(Engine.State);
        }
        public bool StartCampaign(int stageNumber, int character, int seconds, int? seed = null, IDiceSource dice = null)
        {
            var profile = Campaign.Profile;
            if (!profile.IsUnlocked(stageNumber) || Campaign.ActiveMatch() != null || catalog.campaign == null) return false;
            var stage = catalog.campaign.Stage(stageNumber);
            if (System.Array.IndexOf(stage.characters, character) < 0 || (seconds != 180 && seconds != 240 && seconds != 300)) return false;
            var config = CampaignRules.CreateMatch(stage, character, seconds, seed ?? UnityEngine.Random.Range(0, int.MaxValue),
                profile.stock, CampaignRules.Tier(profile.experience[character]));
            var engine = new MatchEngine(config, dice);
            if (!Campaign.Start(engine.State)) return false;
            ActivateCampaign(engine, false);
            return true;
        }

        public bool Buy(int sku, bool inMatch)
        {
            if (!inMatch) return Campaign.Buy(sku);
            Tick();
            var state = Engine?.State;
            if (state == null || state.phase == MatchPhase.Finished || CampaignPreview) return false;
            return Campaign.Buy(sku, state.config.IsCampaign ? state : null);
        }

        public bool ResumeCampaign()
        {
            var active = Campaign.ActiveMatch();
            if (active == null) return false;
            ActivateCampaign(new MatchEngine(active), true);
            return true;
        }

        public bool AbandonCampaign()
        {
            if (!Campaign.Abandon()) return false;
            if (Engine?.State.config.IsCampaign == true)
            {
                CancelBot();
                Engine = null;
                ClockArmed = false;
            }
            return true;
        }

#if UNITY_EDITOR
        public void StartCampaignPreview(int stageNumber)
        {
            var stage = catalog.campaign.Stage(stageNumber);
            var stock = new int[CampaignRules.StockSize];
            for (int i = 0; i < stock.Length; i++) stock[i] = 2;
            var config = CampaignRules.CreateMatch(stage, stage.characters[0], 240, 12345, stock, 1);
            ActivateCampaign(new MatchEngine(config), false);
            CampaignPreview = true;
        }
#endif

        private void ActivateCampaign(MatchEngine engine, bool restored)
        {
            CancelBot();
            CampaignPreview = false;
            Engine = engine;
            RestoredSession = restored;
            commandId = engine.State.lastCommandId;
            Paused = Busy = ClockArmed = false;
            lastTick = lastSave = Time.realtimeSinceStartupAsDouble;
        }

        private MatchState LoadSavedMatch()
        {
            var state = Saves.Load();
            return state != null && !history.Contains(state.matchId) ? state : null;
        }
        public bool Resume()
        {
            CancelBot(); var state = LoadSavedMatch(); if (state == null) return false;
            CampaignPreview = false;
            RestoredSession=true; Engine = new MatchEngine(state); commandId = state.lastCommandId;
            Paused = Busy = ClockArmed = false; lastTick = Time.realtimeSinceStartupAsDouble; Save(); return true;
        }
        public bool BeginPresentedTurn(string matchId, int turn, int player)
        {
            if(Engine==null||Paused||Engine.State.matchId!=matchId||Engine.State.turn!=turn||Engine.State.activePlayer!=player||Engine.State.phase==MatchPhase.Finished) return false;
            if(ClockArmed&&!Busy&&!Engine.State.handoverPending) return false;
            Busy=false;
            if(Engine.State.handoverPending&&!Send(CommandKind.Ready).accepted) return false;
            lastTick=Time.realtimeSinceStartupAsDouble; ClockArmed=true; Save(); return true;
        }
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        public void SetPaused(bool paused) { Tick(); if(paused)CancelBot(); Paused = paused; lastTick = Time.realtimeSinceStartupAsDouble; Save(); }
#endif
        private void Update() { Tick(); UpdateBot(); }
        private void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble, delta = now - lastTick; lastTick = now;
            if (Engine == null || Paused || Busy || !ClockArmed || Engine.State.phase == MatchPhase.Finished) return;
            if (Engine.AdvanceClock(delta))
            {
                Save(); Changed?.Invoke(new CommandResult { accepted = true, events = { new MatchEvent { kind = "finish", player = Engine.State.winner } } });
            }
            if (now - lastSave >= 3) { Save(); lastSave = now; }
        }
        public CommandResult Send(CommandKind kind, Cell target = default(Cell), int wallId = -1, WallOrientation orientation = WallOrientation.Horizontal, WallKind wallKind = WallKind.Standard, BombKind bombKind = BombKind.Standard, CampaignItem item = CampaignItem.Shield)
            => SendAs(false,kind,target,wallId,orientation,wallKind,bombKind,item);
        private CommandResult SendAs(bool bot,CommandKind kind,Cell target,int wallId,WallOrientation orientation,WallKind wallKind,BombKind bombKind,CampaignItem item)
        {
            Tick();
            if (Engine == null || Paused || Busy || (!ClockArmed && kind != CommandKind.Ready)) return CommandResult.Rejected("لطفاً صبر کنید");
            var s = Engine.State;
            if(s.config.solo && kind!=CommandKind.Ready && ((bot && s.activePlayer!=1)||(!bot && s.activePlayer!=0)))return CommandResult.Rejected("نوبت ربات است");
            var previous = s.config.IsCampaign ? MatchSnapshots.Copy(s) : null;
            var result = Engine.Execute(new MatchCommand
            {
                id = ++commandId, player = s.activePlayer, turn = s.turn, kind = kind,
                target = target, wallId = wallId, orientation = orientation, wallKind = wallKind, bombKind = bombKind, item = item
            });
            if (result.accepted)
            {
                if (previous != null && !CampaignPreview && !Campaign.Save(s))
                {
                    Engine.RestoreCampaign(previous);
                    return CommandResult.Rejected("ذخیرهٔ مرحله ممکن نشد؛ دوباره تلاش کنید");
                }
                if (previous == null) Save(false);
                if (kind == CommandKind.Bomb) GamePreferences.Pulse();
                if (kind != CommandKind.Ready) Changed?.Invoke(result);
            }
            return result;
        }
        public bool Save(bool? running = null)
        {
            if (Engine == null) return false;
            var state = Engine.State;
            if (state.config.IsCampaign)
                return CampaignPreview || Campaign.Save(state);
            if (state.phase == MatchPhase.Finished && recordedMatchId != state.matchId)
            {
                // Commit the result before the save store removes the active snapshot.
                if (!history.Record(state)) return false;
                duelExperience = Math.Max(duelExperience, history.ReadExperience());
                recordedMatchId = state.matchId;
            }
            return Saves.Save(state, running ?? (!Paused && !Busy && ClockArmed && !state.handoverPending));
        }
        private void OnApplicationPause(bool paused)
        {
            if (Engine == null || Engine.State.phase == MatchPhase.Finished) return;
            if (paused) Save();
            else Tick();
        }
        private void OnApplicationQuit() { CancelBot(); Save(); }
        private void OnDestroy() { CancelBot(); if(Instance==this)Instance=null; }
    }
}
