using System.Collections.Generic;
using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class CharacterAnimationTests
    {
        private static readonly string[] Actions={"Idle","Walk","Interact","Throw","Win","Lose"};
        private static IEnumerable<TestCaseData> EveryCharacterAndPresentation()
        {
            foreach(string presentation in new[]{"V04","Immersive"})for(int character=0;character<4;character++)
                yield return new TestCaseData(presentation,character).SetName("{m}_"+presentation+"_"+character);
        }
        private static RiggedPawnPresentation Create(string presentation,int character)
        {
            var pawn=new GameObject("AnimationMechanicsTest").AddComponent<RiggedPawnPresentation>();
            pawn.Build(AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssets"+presentation+".asset"),character);
            pawn.transform.position=new Vector3(2,.17f,-3);pawn.transform.localScale=new Vector3(1.2f,1.3f,1.1f);
            return pawn;
        }
        private static Transform Bone(RiggedPawnPresentation pawn,string name)=>pawn.model.GetComponentsInChildren<Transform>().First(t=>t.name==name);
        private static void SamePosition(Vector3 expected,Vector3 actual,string message)=>Assert.That(Vector3.Distance(expected,actual),Is.LessThan(.00002f),message);

        [TestCaseSource(nameof(EveryCharacterAndPresentation))]
        public void EveryActionKeepsTheActorAndSkeletonOnTheirAuthoritativeBoardPosition(string presentation,int character)
        {
            var pawn=Create(presentation,character);
            try
            {
                var root=Bone(pawn,"Root");var position=pawn.transform.position;
                foreach(var direction in new[]{Vector3.forward,Vector3.right,Vector3.back,Vector3.left})
                {
                    pawn.Face(direction);var rotation=pawn.transform.rotation;pawn.Sample("Idle",0);var origin=root.position;
                    foreach(string action in Actions)for(int sample=0;sample<=16;sample++)
                    {
                        pawn.Sample(action,sample/16f);
                        SamePosition(position,pawn.transform.position,action+" must not translate the game piece");
                        Assert.That(Mathf.Abs(Quaternion.Dot(rotation,pawn.transform.rotation)),Is.EqualTo(1).Within(.00001f),action+" must not change the requested facing");
                        Assert.That(root.position.x,Is.EqualTo(origin.x).Within(.00002f),action+" skeleton must not drift sideways");
                        Assert.That(root.position.z,Is.EqualTo(origin.z).Within(.00002f),action+" skeleton must not move forwards/backwards");
                    }
                }
            }
            finally{Object.DestroyImmediate(pawn.gameObject);}
        }

        [TestCaseSource(nameof(EveryCharacterAndPresentation))]
        public void VictoryLiftsBothFeetVerticallyAndLandsAtTheSamePosition(string presentation,int character)
        {
            var pawn=Create(presentation,character);
            try
            {
                pawn.Face(new Vector3(.6f,0,-1));var feet=new[]{Bone(pawn,"Foot_L"),Bone(pawn,"Foot_R")};
                pawn.Sample("Win",0);var ground=feet.Select(t=>t.position).ToArray();
                pawn.Sample("Win",.25f);
                for(int side=0;side<feet.Length;side++)
                {
                    var delta=feet[side].position-ground[side];
                    Assert.That(delta.y,Is.GreaterThan(.08f),"The actual feet must leave the ground in a victory jump");
                    Assert.That(Mathf.Abs(delta.x)+Mathf.Abs(delta.z),Is.LessThan(.00004f),"A jump must rise vertically even when facing diagonally");
                }
                foreach(float phase in new[]{.5f,.75f,1f})
                {
                    pawn.Sample("Win",phase);
                    for(int side=0;side<feet.Length;side++)SamePosition(ground[side],feet[side].position,"Both feet must land on the original floor position");
                }
            }
            finally{Object.DestroyImmediate(pawn.gameObject);}
        }

        [TestCaseSource(nameof(EveryCharacterAndPresentation))]
        public void IdleBreathingMovesOnlyTheChestVerticallyAndLeavesFeetPlanted(string presentation,int character)
        {
            var pawn=Create(presentation,character);
            try
            {
                pawn.Face(Vector3.left);var chest=Bone(pawn,"Chest");var feet=new[]{Bone(pawn,"Foot_L"),Bone(pawn,"Foot_R")};
                pawn.Sample("Idle",0);var origin=chest.position;var floor=feet.Select(t=>t.position).ToArray();float low=origin.y,high=origin.y;
                for(int sample=0;sample<=16;sample++)
                {
                    pawn.Sample("Idle",sample/16f);low=Mathf.Min(low,chest.position.y);high=Mathf.Max(high,chest.position.y);
                    Assert.That(chest.position.x,Is.EqualTo(origin.x).Within(.00002f));
                    Assert.That(chest.position.z,Is.EqualTo(origin.z).Within(.00002f),"Breathing must not rock the torso forwards/backwards");
                    for(int side=0;side<feet.Length;side++)SamePosition(floor[side],feet[side].position,"Idle breathing must not move the feet");
                }
                Assert.That(high-low,Is.InRange(.006f,.025f),"Breathing must remain visible and subtle at either presentation size");
            }
            finally{Object.DestroyImmediate(pawn.gameObject);}
        }

        [TestCaseSource(nameof(EveryCharacterAndPresentation))]
        public void SamplingAnyActionIsIndependentOfEarlierActionsAndManualPoseOffsets(string presentation,int character)
        {
            var pawn=Create(presentation,character);
            try
            {
                var bones=pawn.model.GetComponentsInChildren<Transform>(true);var hips=Bone(pawn,"Hips");
                foreach(string action in Actions.Concat(new[]{"MissingClip"}))
                {
                    pawn.Sample(action,.37f);var positions=bones.Select(t=>t.localPosition).ToArray();var rotations=bones.Select(t=>t.localRotation).ToArray();var scales=bones.Select(t=>t.localScale).ToArray();
                    for(int repeat=0;repeat<4;repeat++)
                    {
                        pawn.Sample("Win",.25f);pawn.Sample("Throw",.8f);
                        hips.localPosition+=new Vector3(.02f,-.03f,.01f);hips.localRotation*=Quaternion.Euler(23,-11,17);
                        pawn.Sample(action,.37f);
                        for(int i=0;i<bones.Length;i++)
                        {
                            SamePosition(positions[i],bones[i].localPosition,action+" must reset historical offsets on "+bones[i].name);
                            Assert.That(Mathf.Abs(Quaternion.Dot(rotations[i],bones[i].localRotation)),Is.EqualTo(1).Within(.00001f),action+" pose must not accumulate rotations on "+bones[i].name);
                            SamePosition(scales[i],bones[i].localScale,action+" pose must preserve imported scale");
                        }
                    }
                }
            }
            finally{Object.DestroyImmediate(pawn.gameObject);}
        }
    }
}
