using System.Collections;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class MatchFlowTests
    {
        private static Button Button(string name)=>Object.FindObjectsOfType<Button>().First(b=>b.name==name);
        private static void Press(string name){var b=Button(name);Assert.True(b.interactable,name);b.onClick.Invoke();}
        private static IEnumerator Wait(System.Func<bool> condition,float timeout=20)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < until) { if (condition()) yield break; yield return null; }
            var session = GameSession.Instance;
            var state = session?.Engine?.State;
            Assert.Fail($"Timed out in {SceneManager.GetActiveScene().name}, turn {state?.turn}, phase {state?.phase}, " +
                $"player {state?.activePlayer}, handoff {state?.handoverPending}, paused {session?.Paused}, busy {session?.Busy}, " +
                $"clock {session?.ClockArmed}, bot {session?.BotThinking}");
        }
        private static IEnumerator HumanOrFinish()=>Wait(()=>GameSession.Instance.Engine.State.phase==MatchPhase.Finished||(!GameSession.Instance.Busy&&GameSession.Instance.ClockArmed&&GameSession.Instance.HumanTurn&&!GameSession.Instance.Paused));
        private static IEnumerator Setup(bool arcade=false)
        {
            SceneManager.LoadScene("MainMenu");yield return null;yield return null;GameSession.Instance.Saves.Clear();
            Press("StartSetup"); Press("ViewStages");Press(arcade?"Arcade":"Competitive");Press("CharactersNext");Press("CharactersNext");Press("StartingPlayer");Press("StartMatch");yield return HumanOrFinish();
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            if(GameSession.Instance!=null){GameSession.Instance.Saves.Clear();Object.Destroy(GameSession.Instance.gameObject);}if(GameAudio.Instance!=null)Object.Destroy(GameAudio.Instance.gameObject);
            foreach(var d in Object.FindObjectsOfType<DeviceDiagnostics>())Object.Destroy(d.gameObject);yield return null;
        }
        private IEnumerator Complete(bool arcade)
        {
            yield return Setup(arcade);var session=GameSession.Instance;int first=session.Engine.State.config.firstPlayer;
            for(int i=0;i<80&&session.Engine.State.phase!=MatchPhase.Finished;i++)
            {
                yield return HumanOrFinish();var s=session.Engine.State;if(s.phase==MatchPhase.Finished)break;
                if(s.phase==MatchPhase.AwaitRoll){Press("Move");yield return HumanOrFinish();}
                var path=BoardRules.GoalPath(s,0,false);Assert.NotNull(path);Assert.Greater(path.Count,0);
                var ui=Object.FindObjectOfType<SoloMatchPresenter>();var screen=ui.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(path[0]));ui.Tap(screen);
                yield return HumanOrFinish();
            }
            Assert.AreEqual(MatchPhase.Finished,session.Engine.State.phase);Assert.AreEqual("goal",session.Engine.State.finishReason);
            yield return Wait(()=>Object.FindObjectsOfType<Button>().Any(b=>b.name=="Accept"));Press("Accept");yield return null;
            Assert.AreEqual(1-first,session.Engine.State.config.firstPlayer);Assert.AreEqual(3,session.Engine.State.config.rulesVersion);Assert.True(session.Engine.State.config.solo);
        }
        [UnityTest]public IEnumerator CompetitiveMenuToResultAndReplay(){yield return Complete(false);}
        [UnityTest]public IEnumerator ArcadeMenuToResultAndReplay(){yield return Complete(true);}
        [UnityTest]
        public IEnumerator MovesAreImmediateAndEquipmentStillRequiresAValidTarget()
        {
            yield return Setup(true);
            var session = GameSession.Instance;
            Press("Move");
            yield return HumanOrFinish();
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            var board = presenter.board;
            var state = session.Engine.State;
            board.cameraRig.Sample(true, Vector3.zero, 0, Vector3.zero);

            presenter.Tap(board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(new Cell(1, 4))));
            Assert.IsNull(GameObject.Find("Confirm"));
            var destination = new Cell(4, 1);
            var point = board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(destination));
            int actions = state.telemetry.actions;
            presenter.Tap(point);
            presenter.Tap(point);
            Assert.AreEqual(destination, state.players[0].position);
            Assert.AreEqual(actions + 1, state.telemetry.actions);
            Assert.IsNull(GameObject.Find("Confirm"));
            yield return HumanOrFinish();

            Press("Wall");
            Assert.That(GameObject.Find("PickerActiveTime"), Is.Not.Null);
            Press("WallType0");
            Assert.False(Button("Confirm").interactable);
            Assert.False(Button("Rotate").interactable);
            Vector3 anchor = new Vector3(-.5f, .16f, -.5f);
            presenter.Tap(board.boardCamera.WorldToScreenPoint(anchor));
            Assert.True(Button("Rotate").interactable);
            Press("Rotate");
            Press("Confirm");
            yield return HumanOrFinish();

            var wall = state.walls.First(w => w.owner == 0 && w.Alive);
            int health = wall.health;
            state.players[0].bombsRemaining = 2;
            yield return Wait(() => Button("Bomb").interactable);
            Press("Bomb");
            Assert.That(GameObject.Find("PickerActiveTime"), Is.Not.Null);
            Press("BombType0");
            Vector3 wallPoint = board.boardCamera.WorldToScreenPoint(board.WallAimPoint(wall.id));
            presenter.Tap(wallPoint);
            Assert.True(Button("Confirm").interactable);
            Assert.That(GameObject.Find("FriendlyBlast"), Is.Not.Null);
            Assert.That(GameObject.Find("BombPreview").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText, Does.Contain(health.ToString()));
            presenter.Tap(board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(new Cell(1, 1))));
            Assert.False(Button("Confirm").interactable);
            Assert.That(GameObject.Find("FriendlyBlast"), Is.Null);
            Assert.That(GameObject.Find("BombPreview"), Is.Null);
            presenter.Tap(wallPoint);
            Press("Confirm");
            yield return HumanOrFinish();
            Assert.That(wall.health, Is.LessThan(health));
            Assert.That(state.players[0].bombsRemaining, Is.EqualTo(1));

            Assert.IsNull(GameObject.Find("Pause"));
            double remaining = state.players[0].secondsLeft;
            Press("Shop");
            yield return new WaitForSecondsRealtime(.18f);
            Assert.False(session.Paused);
            Assert.Less(state.players[0].secondsLeft, remaining);
            Press("Back");
            Press("Settings");
            remaining = state.players[0].secondsLeft;
            yield return new WaitForSecondsRealtime(.18f);
            Assert.Less(state.players[0].secondsLeft, remaining);
            Press("CloseSettings");
        }
        [UnityTest]
        public IEnumerator ShopKeepsBotPlayingAndClosesOnTimeout()
        {
            yield return Setup();
            var session = GameSession.Instance;
            var state = session.Engine.State;
            Assert.True(session.Send(CommandKind.Move, BoardRules.GoalPath(state, 0, false)[0]).accepted);
            Press("Shop");
            yield return HumanOrFinish();
            Assert.AreEqual(3, state.turn);
            Assert.NotNull(GameObject.Find("CampaignShop"));
            state.players[0].secondsLeft = .02;
            yield return Wait(() => state.phase == MatchPhase.Finished);
            Assert.IsNull(GameObject.Find("MatchShop"));
            Assert.AreEqual(1, state.winner);
        }

        [UnityTest]public IEnumerator FasterCompetitiveRoundTripReturnsHumanControlWithinTwoSeconds()
        {
            yield return Setup();var session=GameSession.Instance;var state=session.Engine.State;
            float start=Time.realtimeSinceStartup;
            Assert.True(session.Send(CommandKind.Move,BoardRules.GoalPath(state,0,false)[0]).accepted);
            yield return HumanOrFinish();
            float elapsed=Time.realtimeSinceStartup-start;
            Assert.AreEqual(3,state.turn);Assert.Less(elapsed,1.8f,"Move, bot search and camera return must not create long dead time");
            Debug.Log("ESCAPE_PACING competitiveRoundTripSeconds="+elapsed.ToString("F3"));
        }
        [UnityTest]public IEnumerator OpeningArcadeDiceSetBothQuotasAndReturnControlPromptly()
        {
            yield return Setup(true);var state=GameSession.Instance.Engine.State;float start=Time.realtimeSinceStartup;
            var dice=Object.FindObjectOfType<SoloBoardView>().physicalDice;
            Press("Move");
            Assert.AreEqual(1,state.telemetry.rolls);
            int humanQuota=Mathf.Abs(state.die1-state.die2);
            for(int roll=1;roll<=2;roll++)
            {
                yield return Wait(()=>state.telemetry.rolls==roll&&dice.IsRolling,2f);
                yield return Wait(()=>state.telemetry.rolls==roll&&dice.Visible&&!dice.IsRolling,2f);
                float settled=Time.realtimeSinceStartup;
                yield return Wait(()=>state.telemetry.rolls!=roll||!dice.Visible||dice.IsRolling,2f);
                Assert.GreaterOrEqual(Time.realtimeSinceStartup-settled,.9f,"Opening roll "+roll+" must remain visible after settling");
            }
            yield return HumanOrFinish();
            float elapsed=Time.realtimeSinceStartup-start;
            Assert.Less(elapsed,4.5f,"Both opening rolls and their result holds should finish promptly");
            Assert.AreEqual(2,state.telemetry.rolls);Assert.AreEqual(1,state.turn);
            Assert.AreEqual(MatchPhase.Acting,state.phase);Assert.False(state.IsOpeningBombRoll);
            Assert.AreEqual(humanQuota,state.players[0].bombsRemaining);
            Assert.AreEqual(Mathf.Abs(state.die1-state.die2),state.players[1].bombsRemaining);
            Assert.False(dice.Visible);
            Assert.AreEqual(state.die1,dice.FaceUpValue(0));
            Assert.AreEqual(state.die2,dice.FaceUpValue(1));
            Debug.Log("ESCAPE_PACING arcadeOpeningRollSeconds="+elapsed.ToString("F3"));
        }
        [UnityTest]public IEnumerator AnimationRejectsRepeatAndPauseFreezesBothClockAndMovement()
        {
            yield return Setup();var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var state=session.Engine.State;
            var yaw=ui.board.boardCamera.transform.rotation;var initialCameraPoint=ui.board.boardCamera.transform.position;var path=BoardRules.GoalPath(state,0,false);
            Assert.True(session.Send(CommandKind.Move,path[0]).accepted);Assert.False(session.Send(CommandKind.Move,path[0]).accepted);
            yield return new WaitForSecondsRealtime(.12f);session.SetPaused(true);var point=ui.board.pawns[0].transform.position;var cameraPoint=ui.board.boardCamera.transform.position;var cameraAngle=ui.board.boardCamera.transform.rotation;double a=state.players[0].secondsLeft,b=state.players[1].secondsLeft;
            Assert.Greater(Vector3.Distance(initialCameraPoint,cameraPoint),.01f,"Camera should follow the step");Assert.AreEqual(yaw,cameraAngle,"Camera rotation must stay straight during actions");
            yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(point,ui.board.pawns[0].transform.position);Assert.AreEqual(cameraPoint,ui.board.boardCamera.transform.position);Assert.AreEqual(cameraAngle,ui.board.boardCamera.transform.rotation);Assert.AreEqual(a,state.players[0].secondsLeft);Assert.AreEqual(b,state.players[1].secondsLeft);
            session.SetPaused(false);yield return HumanOrFinish();Assert.AreEqual(yaw,ui.board.boardCamera.transform.rotation);Assert.AreEqual(3,state.turn);
        }
        [UnityTest]public IEnumerator EveryCellAnchorAndFrontWallVolumeProjectCorrectlyAtBothPortraitRatios()
        {
            yield return Setup();var session=GameSession.Instance;session.SetPaused(true);var board=Object.FindObjectOfType<SoloBoardView>();
            var w=new WallState {id=1,owner=0,x=3,y=3,kind=WallKind.Iron,health=150};session.Engine.State.walls.Add(w);session.Engine.State.players[0].wallsLeft--;session.Engine.State.players[0].wallInventory[0]--;board.Sync(session.Engine.State);
            foreach(int height in new[]{1920,2400})
            {
                float h=Mathf.Min(Screen.height,Screen.width*height/1080f),width=h*1080/height;board.Refit(Screen.width,Screen.height,new Rect(0,0,width,h));
                board.cameraRig.Sample(true,Vector3.zero,0,Vector3.zero);
                for(int y=0;y<9;y++)for(int x=0;x<9;x++){var p=board.boardCamera.WorldToScreenPoint(new Vector3(x-4,.16f,y-4));Assert.True(board.TryCell(p,out var cell));Assert.AreEqual(new Cell(x,y),cell);}
                for(int y=0;y<8;y++)for(int x=0;x<8;x++){var p=board.boardCamera.WorldToScreenPoint(new Vector3(x-3.5f,.16f,y-3.5f));Assert.True(board.TryAnchor(p,out var cell));Assert.AreEqual(new Cell(x,y),cell);}
                var center=board.boardCamera.WorldToScreenPoint(board.WallAimPoint(1));Assert.AreEqual(1,board.PickWall(center));
                foreach(float x in new[]{-5.25f,5.25f})foreach(float z in new[]{-5.25f,5.25f}){var p=board.boardCamera.WorldToViewportPoint(new Vector3(x,.17f,z));Assert.That(p.x,Is.InRange(.01f,.99f));Assert.That(p.y,Is.InRange(.235f,.88f));}
            }
        }
        [UnityTest]public IEnumerator CharactersFaceTheirGoalThenFaceActualWalkingDirection()
        {
            yield return Setup();var board=Object.FindObjectOfType<SoloBoardView>();Assert.Greater(Vector3.Dot(board.pawns[0].FacingDirection,Vector3.forward),.999f);Assert.Greater(Vector3.Dot(board.pawns[1].FacingDirection,Vector3.back),.999f);
            Assert.True(GameSession.Instance.Send(CommandKind.Move,new Cell(3,0)).accepted);yield return new WaitForSecondsRealtime(.1f);
            Assert.Greater(Vector3.Dot(board.pawns[0].FacingDirection,Vector3.left),.999f);Assert.Greater(Vector3.Dot(board.pawns[1].FacingDirection,Vector3.back),.999f);
        }
        [UnityTest]public IEnumerator OverviewToggleAndPanPreserveTurnAndFreezeDuringPause()
        {
            yield return Setup();var session=GameSession.Instance;var board=Object.FindObjectOfType<SoloBoardView>();var s=session.Engine.State;
            Assert.False(board.cameraRig.Overview);int turn=s.turn,walls=s.players[0].wallsLeft;
            Press("Overview");Assert.True(session.Busy);Assert.False(session.ClockArmed);
            double bank=s.players[0].secondsLeft;Assert.False(session.Send(CommandKind.Move,new Cell(4,1)).accepted);
            yield return new WaitForSecondsRealtime(.12f);session.SetPaused(true);var point=board.boardCamera.transform.position;var angle=board.boardCamera.transform.rotation;
            yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(point,board.boardCamera.transform.position);Assert.AreEqual(angle,board.boardCamera.transform.rotation);Assert.AreEqual(bank,s.players[0].secondsLeft);
            session.SetPaused(false);yield return HumanOrFinish();Assert.True(board.cameraRig.Overview);Assert.AreEqual(turn,s.turn);Assert.AreEqual(walls,s.players[0].wallsLeft);
            Assert.That(s.players[0].secondsLeft,Is.EqualTo(bank).Within(.08));
            var stable=board.boardCamera.transform.position;yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(stable,board.boardCamera.transform.position,"Planning camera must settle for reliable taps");
            Press("Overview");yield return HumanOrFinish();Assert.False(board.cameraRig.Overview);
            var before=board.boardCamera.transform.position;var center=board.boardCamera.pixelRect.center;board.cameraRig.Pan(center,center+new Vector2(40,15));Assert.Greater(Vector3.Distance(before,board.boardCamera.transform.position),.01f);
            var cell=new Cell(4,0);var screen=board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(cell));Assert.True(board.TryCell(screen,out var picked));Assert.AreEqual(cell,picked);
            Assert.AreEqual(turn,s.turn);Assert.AreEqual(walls,s.players[0].wallsLeft);
        }
        [UnityTest]public IEnumerator PinchZoomChangesOnlyTheViewAndReleaseCannotSelectOrMoveAPawn()
        {
            yield return Setup();var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var rig=ui.board.cameraRig;var camera=ui.board.boardCamera;
            Vector2 Point(float x)=>camera.ViewportToScreenPoint(new Vector3(x,.55f,0));
            string before=JsonUtility.ToJson(session.Engine.State);float size=camera.orthographicSize;
            Assert.True(ui.BeginPinch(Point(.44f),Point(.56f)));
            ui.UpdatePinch(Point(.34f),Point(.66f));Assert.Less(camera.orthographicSize,size);
            ui.EndPinch();ui.Tap(camera.WorldToScreenPoint(SoloBoardView.Position(new Cell(4,1))));
            Assert.False(ui.GetComponentsInChildren<Button>(true).First(b=>b.name=="Confirm").gameObject.activeInHierarchy);
            Assert.AreEqual(before,JsonUtility.ToJson(session.Engine.State),"Pinch/release must not submit or select a gameplay action");
            yield return null;size=camera.orthographicSize;
            Assert.True(ui.BeginPinch(Point(.34f),Point(.66f)));ui.UpdatePinch(Point(.43f),Point(.57f));ui.EndPinch();
            Assert.Greater(camera.orthographicSize,size);Assert.That(camera.transform.forward.x,Is.EqualTo(0).Within(.00001f));
            session.SetPaused(true);float zoom=rig.ZoomScale;Assert.False(ui.BeginPinch(Point(.4f),Point(.6f)));Assert.False(rig.SetZoomScale(.5f));Assert.AreEqual(zoom,rig.ZoomScale);
        }
        [UnityTest]public IEnumerator ZoomButtonsAndOverviewPreservePickingAndIgnoreUiAndDicePinches()
        {
            yield return Setup(true);var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var board=ui.board;var rig=board.cameraRig;
            Vector2 Point(float x)=>board.boardCamera.ViewportToScreenPoint(new Vector3(x,.55f,0));
            int turn=session.Engine.State.turn;long command=session.Engine.State.lastCommandId;int walls=session.Engine.State.players[0].wallsLeft;
            float original=rig.ZoomScale;Press("ZoomIn");Assert.Less(rig.ZoomScale,original);float close=rig.ZoomScale;
            Press("Overview");yield return HumanOrFinish();Assert.AreEqual(1,rig.ZoomScale);
            Press("Overview");yield return HumanOrFinish();Assert.AreEqual(close,rig.ZoomScale);
            Press("ZoomOut");Assert.Greater(rig.ZoomScale,close);
            var cell=new Cell(4,1);var screen=board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(cell));
            Assert.True(board.TryCell(screen,out var picked));Assert.AreEqual(cell,picked);
            Vector2 dicePoint=board.boardCamera.ViewportToScreenPoint(board.physicalDice.ViewportAnchor);
            Assert.False(ui.BeginPinch(dicePoint,Point(.4f)));ui.EndPinch();
            Vector2 button=RectTransformUtility.WorldToScreenPoint(null,Button("Move").transform.position);
            Assert.False(ui.BeginPinch(button,Point(.6f)));ui.EndPinch();
            Assert.AreEqual(turn,session.Engine.State.turn);Assert.AreEqual(command,session.Engine.State.lastCommandId);Assert.AreEqual(walls,session.Engine.State.players[0].wallsLeft);Assert.AreEqual(0,session.Engine.State.telemetry.rolls);
        }
        [UnityTest]public IEnumerator MovingForwardAtTheBoardEdgeKeepsTheGoalVisibleAtMaximumZoom()
        {
            yield return Setup();var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var board=ui.board;
            var start=new Cell(8,6);session.Engine.State.players[0].position=start;board.pawns[0].transform.position=SoloBoardView.Position(start);
            board.cameraRig.SetZoomScale(ImmersiveBoardCamera.MinZoomScale);board.cameraRig.FollowHuman(board.pawns[0].transform.position);
            Assert.True(session.Send(CommandKind.Move,new Cell(8,7)).accepted);
            // Zoom remains available while the robot responds; it does not submit another command.
            float zoom=board.cameraRig.ZoomScale;Press("ZoomOut");Assert.Greater(board.cameraRig.ZoomScale,zoom);Press("ZoomIn");
            yield return HumanOrFinish();Assert.AreEqual(new Cell(8,7),session.Engine.State.players[0].position);
            var forward=board.boardCamera.WorldToViewportPoint(SoloBoardView.Position(new Cell(8,8)));
            Assert.True(ImmersiveBoardCamera.PlayableRegion.Contains(forward));Assert.That(board.boardCamera.transform.forward.x,Is.EqualTo(0).Within(.00001f));
        }
        [UnityTest]public IEnumerator AngleControlPreservesZoomAndRulesAndWorksWhileTheBotResponds()
        {
            yield return Setup();var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var rig=ui.board.cameraRig;
            Assert.AreEqual("زاویه 78 درجه",Button("CameraAngle").GetComponentInChildren<RTLTMPro.RTLTextMeshPro>().OriginalText);
            Press("ZoomIn");float zoom=rig.ZoomScale;string before=JsonUtility.ToJson(session.Engine.State);
            Press("CameraAngle");Assert.True(rig.AngledView);Assert.That(ui.board.boardCamera.transform.eulerAngles.x,Is.EqualTo(45).Within(.001f));
            Assert.AreEqual("زاویه 45 درجه",Button("CameraAngle").GetComponentInChildren<RTLTMPro.RTLTextMeshPro>().OriginalText);
            Assert.AreEqual(zoom,rig.ZoomScale);Assert.AreEqual(before,JsonUtility.ToJson(session.Engine.State));
            var cell=new Cell(4,1);Assert.True(ui.board.TryCell(ui.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(cell)),out var picked));Assert.AreEqual(cell,picked);
            Assert.True(session.Send(CommandKind.Move,cell).accepted);Press("CameraAngle");Assert.False(rig.AngledView);Press("CameraAngle");
            yield return HumanOrFinish();Assert.That(ui.board.boardCamera.transform.eulerAngles.x,Is.EqualTo(45).Within(.001f));Assert.AreEqual(zoom,rig.ZoomScale);
            Press("Shop");yield return new WaitForSecondsRealtime(.12f);Assert.False(Button("CameraAngle").IsInteractable());Press("Back");
        }
        [UnityTest]public IEnumerator TopScoresUpdateWhileClockTextIsUnchangedFreezeOnPauseAndShowFinalBonus()
        {
            yield return Setup();var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var state=session.Engine.State;
            var human=ui.GetComponentsInChildren<RTLTMPro.RTLTextMeshPro>().First(t=>t.name=="HumanScore");
            var robot=ui.GetComponentsInChildren<RTLTMPro.RTLTextMeshPro>().First(t=>t.name=="RobotScore");
            var clock=ui.GetComponentsInChildren<TMPro.TMP_Text>().First(t=>t.name=="Clock"&&t.transform.parent.name=="Human");
            session.SetPaused(true);state.players[0].secondsLeft=60;yield return new WaitForSecondsRealtime(.12f);
            Assert.AreEqual("امتیاز شما: 390",human.OriginalText);string time=clock.text;
            state.players[0].secondsLeft=59.9;yield return new WaitForSecondsRealtime(.12f);
            Assert.AreEqual(time,clock.text);Assert.AreEqual("امتیاز شما: 388",human.OriginalText);
            string score=human.OriginalText;yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(score,human.OriginalText);
            session.SetPaused(false);Assert.True(session.Send(CommandKind.Resign).accepted);
            Assert.AreEqual("امتیاز شما: "+state.scores[0],human.OriginalText);Assert.AreEqual("امتیاز ربات: "+state.scores[1],robot.OriginalText);Assert.GreaterOrEqual(state.scores[1],300);
            var panel = (RectTransform)human.transform.parent;
            var area = Rect.MinMaxRect(panel.anchorMin.x, panel.anchorMin.y, panel.anchorMax.x, panel.anchorMax.y);
            Assert.That(area.Overlaps(ui.board.cameraRig.PlayableViewport), Is.False);
            yield return Wait(()=>ui.HasModal); // Let the result presentation finish before destroying the session.
        }
        [UnityTest]public IEnumerator RestoreStartsImmediatelyAndKeepsFixedHumanView()
        {
            yield return Setup();var session=GameSession.Instance;session.SetPaused(true);double bank=session.Engine.State.players[0].secondsLeft;Assert.True(session.Resume());
            SceneManager.LoadScene("Match");
            yield return null;
            yield return HumanOrFinish();
            Assert.False(session.Paused);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.Less(session.Engine.State.players[0].secondsLeft, bank);
            Assert.Greater(Vector3.Dot(Object.FindObjectOfType<SoloBoardView>().pawns[0].FacingDirection,Vector3.forward),.999f);
        }
        [UnityTest]public IEnumerator ArcadeRollAndEquipmentPreviewsDoNotConsumeInventoryOnCancel()
        {
            yield return Setup(true);var state=GameSession.Instance.Engine.State;Press("Move");yield return HumanOrFinish();
            Assert.AreEqual(1,state.stepsLeft);Assert.AreEqual(0,state.players[0].charge);
            int quota=state.players[0].bombsRemaining;Assert.That(quota,Is.InRange(0,5));
            Press("Wall");Press("WallType1");
            Assert.False(Button("Rotate").interactable);
            var presenter = Object.FindFirstObjectByType<SoloMatchPresenter>();
            presenter.Tap(presenter.board.boardCamera.WorldToScreenPoint(new Vector3(-.5f, .16f, -.5f)));
            Press("Rotate");Press("ColumnPlus");Press("Cancel");
            Assert.AreEqual(1,state.turn);Assert.AreEqual(6,state.players[0].wallsLeft);
            Assert.AreEqual(quota,state.players[0].bombsRemaining);Assert.IsEmpty(state.walls);
        }
        [UnityTest]public IEnumerator PhysicalDiceTapUsesOneAuthoritativeRollAndPausesWithoutClockCost()
        {
            yield return Setup(true);var session=GameSession.Instance;var ui=Object.FindObjectOfType<SoloMatchPresenter>();var dice=ui.board.physicalDice;var state=session.Engine.State;
            Assert.True(dice.Visible);Assert.AreEqual(MatchPhase.AwaitRoll,state.phase);Assert.True(state.IsOpeningBombRoll);
            var point=ui.board.boardCamera.ViewportToScreenPoint(new Vector3(dice.ViewportAnchor.x,dice.ViewportAnchor.y,0));
            ui.Tap(point);ui.Tap(point);Assert.True(session.Busy);Assert.AreEqual(1,state.telemetry.rolls);
            Assert.AreEqual(1,state.openingBombRollsRemaining);Assert.AreEqual(1,state.activePlayer);
            yield return new WaitForSecondsRealtime(.15f);session.SetPaused(true);
            var a=dice.DieTransform(0).localRotation;var b=dice.DieTransform(1).localPosition;double bank=state.players[0].secondsLeft;
            Assert.True(dice.IsRolling);yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(a,dice.DieTransform(0).localRotation);Assert.AreEqual(b,dice.DieTransform(1).localPosition);Assert.AreEqual(bank,state.players[0].secondsLeft);
            session.SetPaused(false);yield return HumanOrFinish();Assert.False(dice.IsRolling);
            Assert.AreEqual(state.die1,dice.FaceUpValue(0));Assert.AreEqual(state.die2,dice.FaceUpValue(1));
            Assert.AreEqual(2,state.telemetry.rolls);Assert.AreEqual(1,state.turn);
            Assert.AreEqual(MatchPhase.Acting,state.phase);Assert.False(state.IsOpeningBombRoll);Assert.AreEqual(0,state.activePlayer);
            ui.Tap(point);Assert.AreEqual(2,state.telemetry.rolls);Assert.AreEqual(1,state.turn);
            session.SetPaused(true);
            foreach(int height in new[]{1920,2400})
            {
                float h=Mathf.Min(Screen.height,Screen.width*height/1080f),w=h*1080/height;
                ui.board.Refit(Screen.width,Screen.height,new Rect(0,0,w,h));ui.board.cameraRig.Sample(true,Vector3.zero,0,Vector3.zero);
                for(int x=0;x<9;x++)for(int y=0;y<9;y++)
                {
                    var cell=ui.board.boardCamera.WorldToScreenPoint(SoloBoardView.Position(new Cell(x,y)));
                    Assert.False(dice.ContainsScreenPoint(cell),"Physical dice must not steal any overview cell touch");
                }
            }
        }
        [UnityTest]public IEnumerator BotIdentityCancellationAndOldPresentationCannotSubmitCommands()
        {
            yield return Setup();var session=GameSession.Instance;var c=session.Engine.State.config.Copy();c.firstPlayer=1;session.NewMatch(c);var s=session.Engine.State;session.BeginPresentedTurn(s.matchId,s.turn,1);
            Assert.False(session.Send(CommandKind.Move,new Cell(4,7)).accepted);var decision=new BotDecision {matchId=s.matchId,turn=s.turn,player=1,command=new MatchCommand {kind=CommandKind.Move,target=new Cell(4,7)}};
            int epoch=session.BotEpoch;session.SetPaused(true);Assert.False(session.AcceptBotDecision(decision,epoch));session.SetPaused(false);Assert.False(session.AcceptBotDecision(decision,epoch));
            string old=s.matchId;session.NewMatch(c);Assert.False(session.BeginPresentedTurn(old,1,1));Assert.True(session.Engine.State.handoverPending);Assert.False(session.ClockArmed);
        }
    }
}
