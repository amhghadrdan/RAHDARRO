using System.Collections.Generic;
using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class PawnDirectionTests
    {
        private static VisualAssetCatalog Catalog=>AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
        private static readonly Vector3[] Directions={Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
        private static IEnumerable<TestCaseData> EveryCharacterAndBoardDirection()
        {
            var names=new[]{"Engineer","Warrior","Wizard","King"};
            for(int character=0;character<4;character++)for(int direction=0;direction<4;direction++)
                yield return new TestCaseData(character,direction).SetName("{m}_"+names[character]+"_"+direction);
        }

        [TestCaseSource(nameof(EveryCharacterAndBoardDirection))]
        public void ActualToeGeometryFacesTheRequestedBoardDirection(int character,int direction)
        {
            var pawn=new GameObject("ToeGeometryDirectionTest").AddComponent<RiggedPawnPresentation>();
            try
            {
                pawn.Build(Catalog,character);pawn.Face(Directions[direction]);pawn.Sample("Idle",0);
                var front=float.NegativeInfinity;var back=float.PositiveInfinity;int footVertices=0;
                foreach(var skin in pawn.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var feet=Enumerable.Range(0,skin.bones.Length).Where(i=>skin.bones[i].name=="Foot_L"||skin.bones[i].name=="Foot_R").ToArray();
                    var baked=new Mesh();
                    try
                    {
                        skin.BakeMesh(baked,true);var vertices=baked.vertices;var weights=skin.sharedMesh.boneWeights;
                        for(int i=0;i<weights.Length;i++)
                        {
                            if(weights[i].weight0<.99f||!feet.Contains(weights[i].boneIndex0))continue;
                            var ankle=skin.bones[weights[i].boneIndex0].position;
                            float projection=Vector3.Dot(skin.transform.TransformPoint(vertices[i])-ankle,Directions[direction]);
                            front=Mathf.Max(front,projection);back=Mathf.Min(back,projection);footVertices++;
                        }
                    }
                    finally{Object.DestroyImmediate(baked);}
                }
                Assert.That(footVertices,Is.GreaterThan(20),"Must check the real weighted shoe mesh, not a facing property");
                Assert.That(front+back,Is.GreaterThan(.015f),"Toe extent must exceed heel extent along the requested world direction");
                var rootRotation=pawn.transform.rotation;pawn.Face(Vector3.zero);
                Assert.That(Quaternion.Angle(rootRotation,pawn.transform.rotation),Is.LessThan(.001f));
            }
            finally{Object.DestroyImmediate(pawn.gameObject);}
        }

        [TestCaseSource(nameof(EveryCharacterAndBoardDirection))]
        public void WalkKneesFlexBackwardAndSkeletonCannotTranslateTheGamePiece(int character,int direction)
        {
            var pawn=new GameObject("WalkMechanicsTest").AddComponent<RiggedPawnPresentation>();
            try
            {
                pawn.Build(Catalog,character);pawn.transform.position=new Vector3(2,.15f,-3);pawn.Face(Directions[direction]);
                var bones=pawn.model.GetComponentsInChildren<Transform>().Where(t=>t.name=="Root"||t.name.StartsWith("Thigh_")||t.name.StartsWith("Shin_")||t.name.StartsWith("Foot_")).ToDictionary(t=>t.name,t=>t);
                pawn.Sample("Walk",0);var root=bones["Root"];var bindRoot=root.position;var authoritativePosition=pawn.transform.position;
                var baselineFeet=new[]{bones["Foot_L"].position.y,bones["Foot_R"].position.y};
                bool[] kneeBent={false,false},forwardFootLifted={false,false};
                for(int sample=1;sample<=16;sample++)
                {
                    pawn.Sample("Walk",sample/16f);
                    Assert.That(Vector3.Distance(authoritativePosition,pawn.transform.position),Is.LessThan(.00001f),"Animation must not move the domain-owned piece root");
                    Assert.That(root.position.x,Is.EqualTo(bindRoot.x).Within(.0001f));
                    Assert.That(root.position.z,Is.EqualTo(bindRoot.z).Within(.0001f),"Authored local-Z bob must not become forward/backward translation");
                    Assert.That(root.position.y,Is.GreaterThanOrEqualTo(bindRoot.y-.0001f));
                    for(int side=0;side<2;side++)
                    {
                        string suffix=side==0?"L":"R";
                        var hip=bones["Thigh_"+suffix].position;var knee=bones["Shin_"+suffix].position;var ankle=bones["Foot_"+suffix].position;
                        float bend=Vector3.Dot(Vector3.Cross((knee-hip).normalized,(ankle-knee).normalized),pawn.transform.right);
                        Assert.That(bend,Is.GreaterThanOrEqualTo(-.015f),"Knees must not hyperextend toward the toes during forward swing");
                        kneeBent[side]|=bend>.15f;
                        forwardFootLifted[side]|=Vector3.Dot(ankle-hip,Directions[direction])>.025f&&ankle.y>baselineFeet[side]+.008f;
                    }
                }
                Assert.That(kneeBent.All(value=>value),Is.True,"Both legs need a genuine bent-knee recovery phase");
                Assert.That(forwardFootLifted.All(value=>value),Is.True,"Both feet must lift during a forward recovery phase");
                pawn.Sample("Idle",0);
                Assert.That(Vector3.Distance(authoritativePosition,pawn.transform.position),Is.LessThan(.00001f));
            }
            finally{Object.DestroyImmediate(pawn.gameObject);}
        }
    }
}
