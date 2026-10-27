using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EscapeWay.Tests
{
    public sealed class GameplayCharacterMotionTests
    {
#if UNITY_EDITOR
        private GameSession session;
        private SoloBoardView board;
        private MatchState State=>session.Engine.State;
        private static Transform Bone(RiggedPawnPresentation pawn,string name)=>pawn.model.GetComponentsInChildren<Transform>().First(t=>t.name==name);

        [UnitySetUp] public IEnumerator Setup()
        {
            SceneManager.LoadScene("MainMenu");yield return null;yield return null;
            var menu=Object.FindObjectOfType<MenuPresenter>();menu.gameObject.SetActive(false);
            var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            session=GameSession.Ensure(catalog);
            session.NewMatch(new MatchConfig {rulesVersion=3,solo=true,characters=new[]{0,1}});
            session.Busy=true;session.ClockArmed=false;
            board=new GameObject("GameplayMotionTestBoard").AddComponent<SoloBoardView>();
            board.Build(catalog.visuals,State);board.enabled=false;
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(board!=null)Object.Destroy(board.gameObject);
            if(session!=null){session.Saves.Clear();Object.Destroy(session.gameObject);}
            if(GameAudio.Instance!=null)Object.Destroy(GameAudio.Instance.gameObject);
            foreach(var diagnostics in Object.FindObjectsOfType<DeviceDiagnostics>())Object.Destroy(diagnostics.gameObject);
            yield return null;
        }

        [UnityTest] public IEnumerator IdleClockResumesFromTheHeldPoseAndDoesNotUseTimeSpentPaused()
        {
            // Drive the actual board Update once per chosen frame so the expected
            // pose depends only on active elapsed time, including after a long pause.
            board.enabled=false;
            var reference=new GameObject("ExpectedIdlePose").AddComponent<RiggedPawnPresentation>();
            reference.Build(board.catalog,0);
            try
            {
                float activeTime=0;
                for(int frame=0;frame<6;frame++)
                {
                    yield return null;activeTime+=Time.unscaledDeltaTime;board.SendMessage("Update");
                }
                var chest=Bone(board.pawns[0],"Chest");
                var held=chest.localPosition;var heldRotation=chest.localRotation;
                session.SetPaused(true);
                yield return new WaitForSecondsRealtime(.41f);board.SendMessage("Update");
                Assert.AreEqual(held,chest.localPosition);Assert.AreEqual(heldRotation,chest.localRotation);
                session.SetPaused(false);activeTime+=Time.unscaledDeltaTime;board.SendMessage("Update");
                reference.Sample("Idle",Mathf.Repeat(activeTime,.8f)/.8f);
                Assert.That(Vector3.Distance(Bone(reference,"Chest").localPosition,chest.localPosition),Is.LessThan(.0000001f),"Resuming must advance by one active frame, without jumping over paused time");
                Assert.That(Quaternion.Angle(Bone(reference,"Chest").localRotation,chest.localRotation),Is.LessThan(.001f));
            }
            finally{Object.Destroy(reference.gameObject);}
        }

        [UnityTest] public IEnumerator TheWaitingPawnKeepsBreathingWhileTheOtherPawnMoves()
        {
            board.enabled=true;
            var waiting=board.pawns[1];var chest=Bone(waiting,"Chest");
            var before=chest.localPosition;var position=waiting.transform.position;var facing=waiting.transform.rotation;
            var animation=board.StartCoroutine(board.Play(new MatchEvent {kind="move",player=0,path=new List<Cell>{new Cell(4,1)}},State));
            yield return new WaitForSecondsRealtime(.13f);
            Assert.That(Vector3.Distance(before,chest.localPosition),Is.GreaterThan(.000001f),"An action must not freeze the other character's idle animation");
            Assert.AreEqual(position,waiting.transform.position);Assert.AreEqual(facing,waiting.transform.rotation);
            yield return animation;
            Assert.AreEqual(SoloBoardView.Position(new Cell(4,1)),board.pawns[0].transform.position);
        }

        [UnityTest] public IEnumerator AStepBlendsItsTurnWithoutTeleportingAndReachesTheExactTarget()
        {
            board.enabled=true;
            var pawn=board.pawns[0];var from=pawn.transform.position;var facing=pawn.transform.rotation;
            var animation=board.StartCoroutine(board.Play(new MatchEvent {kind="move",player=0,path=new List<Cell>{new Cell(3,0)}},State));
            Assert.AreEqual(from,pawn.transform.position,"The initial sample must show the start of the step");
            Assert.That(Quaternion.Angle(facing,pawn.transform.rotation),Is.LessThan(.001f),"Turning starts from the visible facing instead of snapping to the destination");
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(Vector3.Dot(pawn.FacingDirection,Vector3.left),Is.GreaterThan(.999f));
            Assert.That(pawn.transform.position.x,Is.InRange(-1f,0f));
            Assert.That(pawn.transform.position.y,Is.EqualTo(from.y).Within(.00001f));
            Assert.That(pawn.transform.position.z,Is.EqualTo(from.z).Within(.00001f));
            yield return animation;
            Assert.AreEqual(SoloBoardView.Position(new Cell(3,0)),pawn.transform.position);
            Assert.AreEqual(new Cell(4,0),State.players[0].position,"Sampling a visual event must not mutate the domain position");
        }

        [UnityTest] public IEnumerator PausingBeforeAThrowFreezesItsFacingAndPreventsProjectileCreation()
        {
            board.enabled=true;
            State.walls.Add(new WallState {id=123,owner=1,x=2,y=2,kind=WallKind.Standard,health=100});board.Sync(State);
            var pawn=board.pawns[0];var facing=pawn.transform.rotation;var position=pawn.transform.position;
            session.SetPaused(true);
            var animation=board.StartCoroutine(board.Play(new MatchEvent {kind="bomb",player=0,wallId=123,bombKind=BombKind.Standard},State));
            yield return new WaitForSecondsRealtime(.16f);
            Assert.AreEqual(facing,pawn.transform.rotation);Assert.AreEqual(position,pawn.transform.position);
            Assert.That(board.transform.Find("FlyingBomb"),Is.Null);
            session.SetPaused(false);
            float until=Time.realtimeSinceStartup+1;
            while(board.transform.Find("FlyingBomb")==null&&Time.realtimeSinceStartup<until)yield return null;
            var bomb=board.transform.Find("FlyingBomb");Assert.That(bomb,Is.Not.Null);
            Assert.That(Vector3.Distance(bomb.position,pawn.ThrowOrigin()),Is.LessThan(.6f),"A projectile must begin at the throwing arm");
            session.SetPaused(true);var held=bomb.position;var arm=Bone(pawn,"UpperArm_R").localRotation;
            yield return new WaitForSecondsRealtime(.16f);
            Assert.AreEqual(held,bomb.position);Assert.AreEqual(arm,Bone(pawn,"UpperArm_R").localRotation);
            session.SetPaused(false);yield return animation;
            Assert.AreEqual(position,pawn.transform.position);
        }

        [UnityTest] public IEnumerator ResultsBlendFromTheCurrentPoseAndKeepBothCharactersOnTheirCells()
        {
            board.enabled=true;
            var arm=Bone(board.pawns[1],"UpperArm_R");var initialArm=arm.localRotation;
            var positions=board.pawns.Select(p=>p.transform.position).ToArray();
            var roots=board.pawns.Select(p=>Bone(p,"Root")).ToArray();
            var rootPositions=roots.Select(root=>root.position).ToArray();
            var animation=board.StartCoroutine(board.Result(0));
            Assert.That(Quaternion.Angle(initialArm,arm.localRotation),Is.LessThan(.001f),"The loss pose must blend from the last visible pose");
            for(int frame=0;frame<12;frame++)
            {
                yield return null;
                for(int player=0;player<2;player++)
                {
                    Assert.AreEqual(positions[player],board.pawns[player].transform.position);
                    Assert.That(roots[player].position.x,Is.EqualTo(rootPositions[player].x).Within(.0001f));
                    Assert.That(roots[player].position.z,Is.EqualTo(rootPositions[player].z).Within(.0001f),"Victory motion may jump vertically while remaining anchored to the cell");
                }
            }
            yield return animation;
        }
#endif
    }
}
