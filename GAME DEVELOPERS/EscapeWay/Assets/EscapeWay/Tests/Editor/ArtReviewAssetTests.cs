using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class ArtReviewAssetTests
    {
        private static VisualAssetCatalog Catalog=>AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
        [Test] public void ReviewUsesPreparedRuntimeAssetsAndFortyDegreeCamera()
        {
            var c=Catalog;Assert.That(c,Is.Not.Null);Assert.That(c.presentation.elevation,Is.EqualTo(40));
            Assert.That(c.characters.Length,Is.EqualTo(4));Assert.That(c.walls.Length,Is.EqualTo(4));Assert.That(c.bombs.Length,Is.EqualTo(6));
            Assert.That(c.clips.Length,Is.EqualTo(24));Assert.That(c.environment,Is.Not.Null);
            Assert.That(c.characterPortraits.All(p=>p!=null)&&c.wallIcons.All(p=>p!=null)&&c.bombIcons.All(p=>p!=null),Is.True);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void SkeletalWalkDeformsLimbsAndKeepsHatRigid(int character)
        {
            var c=Catalog;var obj=new GameObject("RigTest").AddComponent<RiggedPawnPresentation>();var before=new Mesh();var after=new Mesh();
            try
            {
                obj.Build(c,character);var skin=obj.model.GetComponentInChildren<SkinnedMeshRenderer>();Assert.That(skin,Is.Not.Null);
                Assert.That(skin.bones.Length,Is.GreaterThanOrEqualTo(14));
                foreach(string action in new[]{"Idle","Walk","Interact","Throw","Win","Lose"}) Assert.That(c.Clip(character,action),Is.Not.Null);
                var thigh=obj.model.GetComponentsInChildren<Transform>().First(t=>t.name=="Thigh_L");
                obj.Sample("Walk",0);var angle=thigh.localRotation;skin.BakeMesh(before);
                obj.Sample("Walk",.25f);skin.BakeMesh(after);
                Assert.That(Quaternion.Angle(angle,thigh.localRotation),Is.GreaterThan(10));
                var a=before.vertices;var b=after.vertices;Assert.That(a.Length,Is.EqualTo(b.Length));
                Assert.That(Enumerable.Range(0,a.Length).Count(i=>Vector3.Distance(a[i],b[i])>.005f),Is.GreaterThan(100));
                int head=System.Array.FindIndex(skin.bones,t=>t.name=="Head");var weights=skin.sharedMesh.boneWeights;
                var indices=Enumerable.Range(0,weights.Length).Where(i=>weights[i].boneIndex0==head&&weights[i].weight0>.999f).ToArray();
                Assert.That(indices.Length,Is.GreaterThan(10));int first=indices[0],last=indices[indices.Length-1];
                Assert.That(Vector3.Distance(a[first],a[last]),Is.EqualTo(Vector3.Distance(b[first],b[last])).Within(.001f));
                var elbow=obj.model.GetComponentsInChildren<Transform>().First(t=>t.name=="Forearm_R");
                obj.Sample("Throw",0);var handStart=elbow.position;obj.Sample("Throw",.55f);
                Assert.That(Vector3.Distance(handStart,elbow.position),Is.GreaterThan(.04f),"Throw must swing the arm, not only twist it");
            }
            finally{Object.DestroyImmediate(obj.gameObject);Object.DestroyImmediate(before);Object.DestroyImmediate(after);}
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void WallGeometryFitsFullThreeDimensionalSelectionVolume(int type)
        {
            var obj=Object.Instantiate(Catalog.walls[type]);
            try
            {
                var renderers=obj.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                Assert.That(bounds.size.x,Is.EqualTo(1.9f).Within(.015f));Assert.That(bounds.size.y,Is.EqualTo(.85f).Within(.015f));
                Assert.That(bounds.size.z,Is.EqualTo(.32f).Within(.015f));Assert.That(bounds.min.y,Is.EqualTo(0).Within(.01f));
            }
            finally{Object.DestroyImmediate(obj);}
        }
        [TestCase(1920)] [TestCase(2400)]
        public void FullArenaAndCharactersStayBetweenTheTwoHudCards(int height)
        {
            var obj=new GameObject("FramingTest").AddComponent<ArtReviewPresenter>();obj.catalog=Catalog;
            try
            {
                obj.Build(1080,height);var arena=obj.transform.Find("SharedGameArena");
                var renderers=arena.GetComponentsInChildren<Renderer>().Concat(obj.GetComponentsInChildren<RiggedPawnPresentation>().SelectMany(p=>p.GetComponentsInChildren<Renderer>()));
                foreach(var renderer in renderers)
                {
                    var bounds=renderer.bounds;
                    foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                    {
                        var p=obj.worldCamera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
                        Assert.That(p.x,Is.InRange(.015f,.985f));Assert.That(p.y,Is.InRange(.305f,height==2400?.705f:.79f));
                    }
                }
            }
            finally{Object.DestroyImmediate(obj.gameObject);}
        }
    }
}
