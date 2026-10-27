using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class BoardCameraTests
    {
        private GameObject root;
        private Camera camera;
        private ImmersiveBoardCamera rig;
        private BoardPresentationSettings settings;
        [SetUp] public void Setup()
        {
            root=new GameObject("StraightCameraTest");
            camera=root.AddComponent<Camera>();camera.orthographic=true;camera.aspect=.45f;
            settings=Object.Instantiate(AssetDatabase.LoadAssetAtPath<BoardPresentationSettings>("Assets/EscapeWay/Settings/BoardPresentationImmersive.asset"));
            rig=root.AddComponent<ImmersiveBoardCamera>();rig.Initialize(camera,settings,new Vector3(0,.17f,-4));
        }
        [TearDown] public void Cleanup(){Object.DestroyImmediate(root);Object.DestroyImmediate(settings);}
        [TestCase(.5625f,false)] [TestCase(.45f,false)] [TestCase(.5625f,true)] [TestCase(.45f,true)]
        public void HorizontalAlignmentStaysStraightDuringActionsAndOverview(float aspect,bool angled)
        {
            rig.Refit(aspect);rig.SetAngledView(angled);
            foreach(bool overview in new[]{false,true})foreach(float weight in new[]{0f,.3f,1f})foreach(float x in new[]{-4f,0f,4f}) {
                rig.Sample(overview,new Vector3(0,.7f,-2),weight,new Vector3(x,.17f,3));
                Assert.Greater(Vector3.Dot(camera.transform.right,Vector3.right),.99999f,"No horizontal camera rotation is permitted");
                Assert.That(camera.transform.forward.x,Is.EqualTo(0).Within(.00001f));
                Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(angled?45:78).Within(.001f));
            }
        }
        [Test] public void FollowingAnIdlePawnImmediatelyReframesTheForwardRoute()
        {
            rig.Sample(false,new Vector3(0,.7f,-2),0,Vector3.zero);var before=camera.transform.position;
            rig.FollowHuman(new Vector3(0,.17f,2));
            Assert.Greater(Vector3.Distance(before,camera.transform.position),1,"An idle follow must apply without waiting for an action animation");
        }
        [TestCase(.5625f,false)] [TestCase(.45f,false)] [TestCase(.5625f,true)] [TestCase(.45f,true)]
        public void EveryPawnPositionKeepsItsBodyAndThreeForwardRowsClearOfTheHud(float aspect,bool angled)
        {
            rig.Refit(aspect);rig.SetAngledView(angled);
            foreach(float scale in new[]{ImmersiveBoardCamera.MinZoomScale,ImmersiveBoardCamera.DefaultZoomScale,ImmersiveBoardCamera.MaxZoomScale})
            for(int x=0;x<9;x++)for(int row=0;row<9;row++) {
                var human=SoloBoardView.Position(new EscapeWay.Domain.Cell(x,row));rig.SetZoomScale(scale);rig.FollowHuman(human);
                rig.FocusAction(new Vector3(-4,.17f,4),1);rig.Advance(1);
                Visible(human);Visible(human+Vector3.up*settings.pawnHeight);
                for(int ahead=1;ahead<=3&&row+ahead<9;ahead++)Visible(SoloBoardView.Position(new EscapeWay.Domain.Cell(x,row+ahead)));
            }
        }
        [Test] public void SwitchingAngleRetainsUserZoomPanAndOverviewSelection()
        {
            rig.SetZoomScale(.6f);rig.SetAngledView(true);
            Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(45).Within(.001f));Assert.AreEqual(.6f,rig.ZoomScale);
            var a=camera.ViewportToScreenPoint(new Vector3(.5f,.55f,0));
            rig.Pan(a,a+new Vector3(40,15,0));
            rig.SetOverview(true);rig.Advance(1);rig.SetAngledView(false);
            Assert.True(rig.Overview);Assert.AreEqual(1,rig.ZoomScale);
            rig.SetOverview(false);rig.Advance(1);Assert.AreEqual(.6f,rig.ZoomScale);
            Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(78).Within(.001f));
        }
        private void Visible(Vector3 world)
        {
            var p=camera.WorldToViewportPoint(world);var region=ImmersiveBoardCamera.PlayableRegion;
            Assert.Greater(p.z,0);
            Assert.That(p.x,Is.InRange(region.xMin,region.xMax),world+" horizontal coverage");
            Assert.That(p.y,Is.InRange(region.yMin,region.yMax),world+" forward route behind HUD");
        }
        [Test] public void ZoomLimitsOverviewAndManualPanRemainIndependentOfHorizontalRotation()
        {
            float original=camera.orthographicSize;
            Assert.True(rig.SetZoomScale(-100));Assert.AreEqual(ImmersiveBoardCamera.MinZoomScale,rig.ZoomScale);
            Assert.Less(camera.orthographicSize,original);Assert.False(rig.SetZoomScale(float.NaN));
            Assert.False(rig.ZoomBy(float.PositiveInfinity));Assert.False(rig.ZoomBy(0));
            float near=rig.ZoomScale;rig.SetOverview(true);rig.Advance(1);Assert.AreEqual(1,rig.ZoomScale);
            rig.SetOverview(false);rig.Advance(1);Assert.AreEqual(near,rig.ZoomScale);
            var a=camera.ViewportToScreenPoint(new Vector3(.5f,.55f,0));
            var b=camera.ViewportToScreenPoint(new Vector3(.6f,.6f,0));rig.Pan(a,b);
            Assert.AreEqual(near,rig.ZoomScale);Assert.That(camera.transform.forward.x,Is.EqualTo(0).Within(.00001f));
            Assert.True(rig.SetZoomScale(100));Assert.AreEqual(1,rig.ZoomScale);Assert.True(rig.Overview);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ActualPawnSilhouetteDoesNotHideTheForwardCellCenter(int character)
        {
            var catalog=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsImmersive.asset");
            var pawn=new GameObject("ForwardSilhouette").AddComponent<RiggedPawnPresentation>();pawn.transform.SetParent(root.transform,false);
            pawn.Build(catalog,character);pawn.transform.position=new Vector3(0,.17f,0);pawn.Face(Vector3.forward);rig.FollowHuman(pawn.transform.position);
            foreach(string pose in new[]{"Idle","Walk"})foreach(float phase in new[]{0f,.25f,.65f}) {
                pawn.Sample(pose,phase);float top=float.NegativeInfinity;
                foreach(var skin in pawn.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                    top=Mathf.Max(top,camera.WorldToViewportPoint(skin.bounds.max).y);
                float forward=camera.WorldToViewportPoint(pawn.transform.position+Vector3.forward).y;
                Assert.Greater(forward,top,"Forward cell center must be above the visible "+character+" pawn in "+pose);
            }
        }
    }
}
