using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using EscapeWay.Application;
using EscapeWay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    // Development APK only: local telemetry and deterministic device-test fixtures.
    // No network endpoint, debug controls, or test routes are exposed in the UI.
    public sealed class DeviceDiagnostics : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Serializable] private sealed class Control { public string name, path, text; public float x, y, width, height; public bool enabled; }
        [Serializable] private sealed class WallPoint { public int id; public float screenX, screenY; }
        [Serializable] private sealed class BoardPoint { public int x, y; public float screenX, screenY; }
        [Serializable] private sealed class Telemetry
        {
            public string scene, mode; public int viewPlayer; public float cameraYaw; public bool transitioning, clockArmed, botThinking; public int botEpoch; public double botDecisionMs; public Vector3[] facing; public double uptime; public int width, height; public bool busy, paused, modal;
            public Vector3 cameraPosition; public float cameraElevation, cameraOrthographicSize, cameraActionWeight;
            public bool cameraOverview, cameraMoving, diceVisible, diceRolling;
            public int dice1, dice2, diceTop1, diceTop2;
            public float diceScreenX,diceScreenY;
            public Vector3[] pawnPositions, pawnModelForward;
            public MatchState match; public List<Control> controls = new List<Control>();
            public List<BoardPoint> cells = new List<BoardPoint>(), anchors = new List<BoardPoint>();
            public List<WallPoint> wallTargets=new List<WallPoint>();
        }
        [Serializable] private sealed class Performance
        { public int frames; public double seconds, meanFps, p95FrameMs, p99FrameMs, maxFrameMs; public long managedBytes; public int framesOver33ms, framesOver50ms; }
        private static DeviceDiagnostics instance;
        private double nextWrite, nextPerformance, started;
        private readonly List<float> frameTimes = new List<float>(60000);
        private double frameSeconds;
        private void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool requested = false;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
                    requested = intent.Call<bool>("getBooleanExtra", "escape_diagnostics", false) || !string.IsNullOrEmpty(intent.Call<string>("getStringExtra", "escape_scenario"));
            }
            catch (Exception) { }
            if (!requested) { enabled = false; Destroy(gameObject); return; }
#endif
            if (instance != null) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject); started = Time.realtimeSinceStartupAsDouble;
        }
        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1);
#if UNITY_ANDROID && !UNITY_EDITOR
            string scenario = null;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = activity.Call<AndroidJavaObject>("getIntent")) scenario = intent.Call<string>("getStringExtra", "escape_scenario");
            }
            catch (Exception e) { Debug.LogWarning("Device fixture intent: " + e.Message); }
            if (!string.IsNullOrEmpty(scenario)) PrepareScenario(scenario);
#endif
        }
        private sealed class FixtureDice : IDiceSource { private readonly int face; private int rolls; public FixtureDice(int face) { this.face = face; } public int Next() => rolls++ < 2 ? face : 1; }
        private void PrepareScenario(string name)
        {
            var session = GameSession.Instance; if (session == null) return;
            if(name.StartsWith("v04-")){PrepareV04(name,session);return;}
            bool showcase=name.StartsWith("showcase-");
            if (name != "timeout" && name != "near-goal" && name != "arcade-bomb" && !showcase) return;
            var config = session.catalog.balance.CreateConfig((name == "arcade-bomb" || showcase) ? MatchMode.Arcade : MatchMode.Competitive);
            if (name == "timeout") config.totalSeconds = 10;
            session.NewMatch(config, new FixtureDice(6)); var state = session.Engine.State;
            if (name == "near-goal") { state.players[0].position = new Cell(4, 7); state.players[1].position = new Cell(0, 8); }
            if (name == "arcade-bomb")
            {
                state.players[0].charge = state.players[1].charge = 5;
                state.walls.Add(new WallState { id = 1, owner = 1, x = 3, y = 3, health = 100 });
                state.players[1].wallsLeft = 8;
            }
            if(showcase)
            {
                int character=int.Parse(name.Substring("showcase-".Length)); state.config.characters=new[]{character,(character+1)%4};
                state.players[0].charge=state.players[1].charge=5;
                var placed=new[]{new WallState {id=1,owner=0,x=1,y=1},new WallState{id=2,owner=1,x=5,y=2,orientation=WallOrientation.Vertical},
                    new WallState{id=3,owner=0,x=3,y=3,health=50},new WallState{id=4,owner=1,x=1,y=5,orientation=WallOrientation.Vertical},new WallState{id=5,owner=0,x=5,y=6}};
                foreach(var wall in placed) {state.walls.Add(wall); state.players[wall.owner].wallsLeft--;}
            }
            session.Save(); SceneManager.LoadScene("Match"); Debug.Log("ESCAPE_DEVICE_FIXTURE " + name);
        }
        private void PrepareV04(string name,GameSession session)
        {
            bool competitive=name=="v04-competitive"||name=="v04-timeout"||name=="v04-near-goal";
            var config=session.catalog.balance.CreateConfig(competitive?MatchMode.Competitive:MatchMode.Arcade);config.rulesVersion=3;config.solo=true;config.firstPlayer=name=="v04-botthink"?1:0;
            if(name=="v04-timeout")config.totalSeconds=10;
            config.characters=new[]{2,3};if(name.StartsWith("v04-showcase-")){int c=int.Parse(name.Substring(13));config.characters=new[]{c,(c+1)%4};}
            session.NewMatch(config,new FixtureDice(6));var s=session.Engine.State;
            if(name=="v04-near-goal"){s.players[0].position=new Cell(4,7);s.players[1].position=new Cell(0,8);}
            if(name.StartsWith("v04-bomb-")||name.StartsWith("v04-showcase-"))
            {
                s.players[0].charge=s.players[1].charge=5;
                var points=new[]{new Cell(3,3),new Cell(3,4),new Cell(5,2),new Cell(1,5)};
                for(int k=0;k<4;k++){int owner=k%2;var d=WallDefinition.Get((WallKind)k);var w=new WallState {id=k+1,owner=owner,x=points[k].x,y=points[k].y,kind=(WallKind)k,health=d.health,shield=d.shield};s.walls.Add(w);s.players[owner].wallsLeft--;s.players[owner].wallInventory[k]--;}
            }
            session.Save();SceneManager.LoadScene("Match");Debug.Log("ESCAPE_V04_DEVICE_FIXTURE "+name);
        }
        private void Update()
        {
            if (SceneManager.GetActiveScene().name == "Match" && Time.unscaledDeltaTime > 0)
            { frameTimes.Add(Time.unscaledDeltaTime); frameSeconds += Time.unscaledDeltaTime; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (now >= nextWrite) { nextWrite = now + .6; WriteTelemetry(); }
            if (now >= nextPerformance) { nextPerformance = now + 30; WritePerformance(); }
        }
        private void WriteTelemetry()
        {
            try
            {
                var session = GameSession.Instance; var presenter = FindObjectOfType<MatchPresenter>();var solo=FindObjectOfType<SoloMatchPresenter>();
                if (session?.Engine != null) session.Engine.State.telemetry.source = "diagnostics";
                var data = new Telemetry { scene = SceneManager.GetActiveScene().name, uptime = Time.realtimeSinceStartupAsDouble - started,
                    width = Screen.width, height = Screen.height, mode = presenter == null ? "Menu" : presenter.ModeName,
                    match = session == null ? null : session.Engine?.State, busy = session != null && session.Busy,
                    paused = session != null && session.Paused, modal = presenter != null && presenter.HasModal,
                    viewPlayer=presenter==null?-1:presenter.ViewPlayerId, transitioning=presenter!=null&&presenter.board.perspective.IsTransitioning,
                    cameraYaw=presenter==null?0:presenter.board.perspective.CurrentYaw, clockArmed=session!=null&&session.ClockArmed };
                foreach (var button in FindObjectsOfType<Button>())
                {
                    var rect = (RectTransform)button.transform; var corners = new Vector3[4]; rect.GetWorldCorners(corners);
                    var text = button.GetComponentInChildren<TMP_Text>();
                    string path = button.name; var parent = button.transform.parent;
                    while (parent != null) { path = parent.name + "/" + path; parent = parent.parent; }
                    data.controls.Add(new Control { name = button.name, path = path, text = text == null ? "" : text.text,
                        x = (corners[0].x + corners[2].x) / 2, y = Screen.height - (corners[0].y + corners[2].y) / 2,
                        width = corners[2].x - corners[0].x, height = corners[2].y - corners[0].y, enabled = button.interactable });
                }
                var board = presenter == null ? null : presenter.board;
                if (board != null)
                {
                    foreach(var wall in data.match.walls)
                    {
                        if(!wall.Alive) continue; var p=board.boardCamera.WorldToScreenPoint(board.WallAimPoint(wall.id));
                        data.wallTargets.Add(new WallPoint {id=wall.id,screenX=p.x,screenY=Screen.height-p.y});
                    }
                    for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++)
                    { var p = board.boardCamera.WorldToScreenPoint(BoardView.Position(new Cell(x, y))); data.cells.Add(new BoardPoint { x = x, y = y, screenX = p.x, screenY = Screen.height - p.y }); }
                    for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
                    { var p = board.boardCamera.WorldToScreenPoint(new Vector3(x - 3.5f, .16f, y - 3.5f)); data.anchors.Add(new BoardPoint { x = x, y = y, screenX = p.x, screenY = Screen.height - p.y }); }
                }
                if(solo!=null&&solo.board!=null)
                {
                    data.mode=solo.ModeName;data.modal=solo.HasModal;data.viewPlayer=0;data.transitioning=false;data.cameraYaw=solo.board.boardCamera.transform.eulerAngles.y;
                    data.botThinking=session.BotThinking;data.botEpoch=session.BotEpoch;data.botDecisionMs=session.LastBotDecision?.milliseconds??0;
                    data.facing=new[]{solo.board.pawns[0].FacingDirection,solo.board.pawns[1].FacingDirection};
                    data.pawnPositions=new[]{solo.board.pawns[0].transform.position,solo.board.pawns[1].transform.position};
                    // These imported models have native +Z fronts. Include the visible model basis
                    // as well as the movement wrapper so a reversed mesh cannot pass a direction check.
                    data.pawnModelForward=new[]{solo.board.pawns[0].model.transform.forward,solo.board.pawns[1].model.transform.forward};
                    data.cameraPosition=solo.board.boardCamera.transform.position;
                    data.cameraElevation=solo.board.boardCamera.transform.eulerAngles.x;
                    data.cameraOrthographicSize=solo.board.boardCamera.orthographicSize;
                    if(solo.board.cameraRig!=null)
                    {
                        data.cameraOverview=solo.board.cameraRig.Overview;data.cameraMoving=solo.board.cameraRig.Moving;
                        data.cameraActionWeight=solo.board.cameraRig.ActionWeight;
                    }
                    if(solo.board.physicalDice!=null)
                    {
                        var dice=solo.board.physicalDice;
                        data.diceVisible=dice.Visible;data.diceRolling=dice.IsRolling;
                        data.dice1=dice.FirstValue;data.dice2=dice.SecondValue;
                        data.diceTop1=dice.FaceUpValue(0);data.diceTop2=dice.FaceUpValue(1);
                        var diePoint=solo.board.boardCamera.WorldToScreenPoint(dice.DieTransform(0).position);
                        data.diceScreenX=diePoint.x;data.diceScreenY=Screen.height-diePoint.y;
                    }
                    foreach(var w in data.match.walls)if(w.Alive){var p=solo.board.boardCamera.WorldToScreenPoint(solo.board.WallAimPoint(w.id));data.wallTargets.Add(new WallPoint {id=w.id,screenX=p.x,screenY=Screen.height-p.y});}
                    for(int y=0;y<9;y++)for(int x=0;x<9;x++){var p=solo.board.boardCamera.WorldToScreenPoint(new Vector3(x-4,.16f,y-4));data.cells.Add(new BoardPoint {x=x,y=y,screenX=p.x,screenY=Screen.height-p.y});}
                    for(int y=0;y<8;y++)for(int x=0;x<8;x++){var p=solo.board.boardCamera.WorldToScreenPoint(new Vector3(x-3.5f,.16f,y-3.5f));data.anchors.Add(new BoardPoint {x=x,y=y,screenX=p.x,screenY=Screen.height-p.y});}
                }
                string telemetryPath = Path.Combine(DebugDirectory(), "telemetry.json");
                File.WriteAllText(telemetryPath + ".tmp", JsonUtility.ToJson(data));
                if (File.Exists(telemetryPath)) File.Replace(telemetryPath + ".tmp", telemetryPath, null); else File.Move(telemetryPath + ".tmp", telemetryPath);
            }
            catch (Exception e) { Debug.LogWarning("Telemetry: " + e.Message); }
        }
        private void WritePerformance()
        {
            if (frameTimes.Count < 10) return;
            var sorted = frameTimes.ToArray(); Array.Sort(sorted); int over33 = 0, over50 = 0;
            foreach (float frame in sorted) { if (frame > 1f / 30) over33++; if (frame > .05f) over50++; }
            var data = new Performance { frames = sorted.Length, seconds = frameSeconds, meanFps = sorted.Length / frameSeconds,
                p95FrameMs = sorted[(int)(sorted.Length * .95)] * 1000, p99FrameMs = sorted[(int)(sorted.Length * .99)] * 1000,
                maxFrameMs = sorted[sorted.Length - 1] * 1000, managedBytes = GC.GetTotalMemory(false), framesOver33ms = over33, framesOver50ms = over50 };
            File.WriteAllText(Path.Combine(DebugDirectory(), "performance.json"), JsonUtility.ToJson(data));
        }
        private static string DebugDirectory()
        {
            var testDirectory = Environment.GetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR");
            string directory = string.IsNullOrWhiteSpace(testDirectory) ? UnityEngine.Application.persistentDataPath : testDirectory;
            Directory.CreateDirectory(directory);
            return directory;
        }
        private void OnApplicationPause(bool paused) { if (paused) WritePerformance(); }
        private void OnDestroy() { if (instance == this) { WritePerformance(); instance = null; } }
#endif
    }
}
