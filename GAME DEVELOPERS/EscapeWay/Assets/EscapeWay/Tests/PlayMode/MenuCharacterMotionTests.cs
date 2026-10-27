using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class MenuCharacterMotionTests
    {
        private static readonly string[] Actions={"Idle","Walk","Interact","Throw","Win","Lose"};
        private static readonly float[] Samples={0,.087f,.19f,.28f,.43f,.61f,.79f,.93f,1.08f};
        private readonly List<GameObject> previews=new List<GameObject>();
        private MenuPresenter menu;
        private int quality;

        [UnitySetUp] public IEnumerator Setup()
        {
            quality=QualitySettings.GetQualityLevel();
            SceneManager.LoadScene("MainMenu");yield return null;yield return null;
            menu=Object.FindObjectOfType<MenuPresenter>();Assert.That(menu,Is.Not.Null);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            foreach(var preview in previews)if(preview!=null)Object.Destroy(preview);
            previews.Clear();
            foreach(var actor in Object.FindObjectsOfType<MenuCharacter>())Object.Destroy(actor.gameObject);
            foreach(var settings in Object.FindObjectsOfType<ReferenceSettings>())Object.Destroy(settings.gameObject);
            foreach(var result in Object.FindObjectsOfType<ReferenceResults>())Object.Destroy(result.gameObject);
            if(GameSession.Instance!=null)Object.Destroy(GameSession.Instance.gameObject);
            if(GameAudio.Instance!=null)Object.Destroy(GameAudio.Instance.gameObject);
            foreach(var diagnostic in Object.FindObjectsOfType<DeviceDiagnostics>())Object.Destroy(diagnostic.gameObject);
            QualitySettings.SetQualityLevel(quality,true);yield return null;
        }

        private MenuCharacter Preview(int character=0,string action="Idle")
        {
            var root=new GameObject("MenuMotionTestPreview",typeof(RectTransform),typeof(RawImage));
            previews.Add(root);root.transform.SetParent(menu.transform,false);
            var rect=(RectTransform)root.transform;rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.sizeDelta=new Vector2(317,483);
            var preview=root.AddComponent<MenuCharacter>();preview.Configure(menu.catalog.visuals,character,action);return preview;
        }

        private static Transform Bone(MenuCharacter preview,string name)=>preview.Actor.model.GetComponentsInChildren<Transform>().Single(t=>t.name==name);
        private static GameObject[] ActiveStages()=>Object.FindObjectsOfType<Transform>().Where(t=>t.parent==null&&t.name.StartsWith("SelectedCharacterStage_")).Select(t=>t.gameObject).ToArray();
        private static void SamePosition(Vector3 expected,Vector3 actual,string message)=>Assert.That(Vector3.Distance(expected,actual),Is.LessThan(.0002f),message);

        private sealed class Pose
        {
            private readonly Transform[] bones;
            private readonly Vector3[] positions,scales;
            private readonly Quaternion[] rotations;
            public Pose(MenuCharacter preview)
            {
                bones=preview.Actor.model.GetComponentsInChildren<Transform>(true);
                positions=bones.Select(t=>t.localPosition).ToArray();scales=bones.Select(t=>t.localScale).ToArray();rotations=bones.Select(t=>t.localRotation).ToArray();
            }
            public void AssertUnchanged(string message)
            {
                for(int i=0;i<bones.Length;i++)
                {
                    SamePosition(positions[i],bones[i].localPosition,message+" position "+bones[i].name);
                    SamePosition(scales[i],bones[i].localScale,message+" scale "+bones[i].name);
                    Assert.That(Mathf.Abs(Quaternion.Dot(rotations[i],bones[i].localRotation)),Is.EqualTo(1).Within(.000001f),message+" rotation "+bones[i].name);
                }
            }
        }

        [UnityTest] public IEnumerator EveryCharacterAndPoseStaysAnchoredAndInsideAConstantCameraFrame()
        {
            var preview=Preview();var mesh=new Mesh();var vertices=new List<Vector3>();
            try
            {
                for(int character=0;character<4;character++)foreach(string action in Actions)
                {
                    string context=character+" "+action;Assert.That(menu.catalog.visuals.Clip(character,action),Is.Not.Null,context);
                    preview.Configure(menu.catalog.visuals,character,action);preview.RenderForReview(0);
                    var actorPosition=preview.Actor.transform.position;var facing=preview.Actor.transform.rotation;var root=Bone(preview,"Root");var rootPosition=root.position;
                    Assert.That(preview.Actor.FacingDirection.z,Is.LessThan(-.8f),"The visible face must look toward the UI camera");
                    Assert.That(Mathf.Abs(preview.Actor.FacingDirection.x),Is.GreaterThan(.05f),"The menu portrait should keep its three-quarter facing");
                    var camera=preview.Actor.transform.parent.GetComponentInChildren<Camera>();
                    if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)Assert.That(camera,Is.Not.Null,context);
                    var cameraPosition=camera==null?Vector3.zero:camera.transform.position;var cameraRotation=camera==null?Quaternion.identity:camera.transform.rotation;float size=camera==null?0:camera.orthographicSize;
                    float duration=action=="Idle"?2.8f:action=="Walk"?.9f:1.1f;
                    foreach(float phase in Samples)
                    {
                        preview.RenderForReview(phase*duration);
                        SamePosition(actorPosition,preview.Actor.transform.position,context+" actor must remain anchored");
                        Assert.That(Mathf.Abs(Quaternion.Dot(facing,preview.Actor.transform.rotation)),Is.EqualTo(1).Within(.000001f),context+" facing must remain fixed");
                        Assert.That(root.position.x,Is.EqualTo(rootPosition.x).Within(.0002f),context+" must not drift sideways");
                        Assert.That(root.position.z,Is.EqualTo(rootPosition.z).Within(.0002f),context+" must not rock forwards/backwards");
                        if(camera==null)continue;
                        Assert.That(camera.transform.position,Is.EqualTo(cameraPosition),context+" must not follow the animated pose");
                        Assert.That(camera.transform.rotation,Is.EqualTo(cameraRotation));Assert.That(camera.orthographicSize,Is.EqualTo(size),context+" must not zoom while animating");
                        var rect=((RectTransform)preview.transform).rect;var texture=preview.GetComponent<RawImage>().texture;
                        Assert.That(texture,Is.Not.Null);Assert.That((float)texture.width/texture.height,Is.EqualTo(rect.width/rect.height).Within(1f/texture.height),"Texture pixels must preserve the UI portrait proportions");
                        if(phase==0)AssertVisiblePixels((RenderTexture)texture,context);
                        var minimum=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);var maximum=new Vector3(float.MinValue,float.MinValue,float.MinValue);int count=0;
                        foreach(var skin in preview.Actor.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);
                            foreach(var vertex in vertices)
                            {
                                var point=camera.WorldToViewportPoint(skin.transform.TransformPoint(vertex));minimum=Vector3.Min(minimum,point);maximum=Vector3.Max(maximum,point);count++;
                            }
                        }
                        Assert.That(count,Is.GreaterThan(0),context+" must contain actual skinned geometry");
                        Assert.That(minimum.x,Is.GreaterThanOrEqualTo(0),context+" clips at the left edge");Assert.That(maximum.x,Is.LessThanOrEqualTo(1),context+" clips at the right edge");
                        Assert.That(minimum.y,Is.GreaterThanOrEqualTo(0),context+" clips at the feet");Assert.That(maximum.y,Is.LessThanOrEqualTo(1),context+" clips at the head or hands");
                        Assert.That(minimum.z,Is.GreaterThan(camera.nearClipPlane));Assert.That(maximum.z,Is.LessThan(camera.farClipPlane));
                    }
                }
            }
            finally{Object.Destroy(mesh);}
            yield return null;
        }

        [UnityTest] public IEnumerator OpeningAPortraitStartsAtItsOwnFirstFrameAndAdvancesContinuously()
        {
            yield return new WaitForSecondsRealtime(.37f);
            var preview=Preview();var opening=new Pose(preview);
            preview.RenderForReview(0);opening.AssertUnchanged("Opening must show the first idle frame");
            for(int frame=1;frame<=3;frame++)
            {
                preview.SendMessage("LateUpdate");var actual=new Pose(preview);
                preview.RenderForReview(frame*Time.unscaledDeltaTime);actual.AssertUnchanged("The first animation frames must depend on local elapsed time");
            }
            preview.RenderForReview(1.7f);preview.gameObject.SetActive(false);preview.gameObject.SetActive(true);
            opening=new Pose(preview);preview.RenderForReview(0);opening.AssertUnchanged("Reopening must reset the portrait's local clock");
        }

        [UnityTest] public IEnumerator BothResultViewsPlayOnceAndHoldTheirFinalPoseForEveryCharacter()
        {
            foreach(bool won in new[]{true,false})for(int character=0;character<4;character++)
            {
                var state=new MatchEngine(new MatchConfig()).State;state.config.characters[0]=character;state.phase=MatchPhase.Finished;state.winner=won?0:1;state.finishReason="goal";
                var view=ReferenceResults.Open(menu.transform,menu.catalog,state,null,null);var preview=view.Character;
                Assert.That(preview.RenderedCharacter,Is.EqualTo(character));Assert.That(preview.pose,Is.EqualTo(won?"Win":"Lose"));AssertInsideComposition(preview);
                preview.RenderForReview(1.1f);var settled=new Pose(preview);
                foreach(float seconds in new[]{1.21f,2.19f,4.8f}){preview.RenderForReview(seconds);settled.AssertUnchanged("A finished result must hold its final pose, without replaying");}
                Object.Destroy(view.gameObject);yield return null;
            }
        }

        [UnityTest] public IEnumerator RepeatedSettingsNavigationKeepsOneActiveStageAndAVisibleIdleCharacter()
        {
            var home=menu.GetComponentInChildren<MenuCharacter>();Assert.That(home.pose,Is.EqualTo("Idle"));Assert.That(ActiveStages().Length,Is.EqualTo(1));
            int selected=home.RenderedCharacter;
            for(int visit=0;visit<4;visit++)
            {
                Object.FindObjectsOfType<Button>().Single(button=>button.name=="Settings").onClick.Invoke();yield return null;
                var settings=Object.FindObjectOfType<ReferenceSettings>();Assert.That(settings,Is.Not.Null);Assert.That(settings.Character.RenderedCharacter,Is.EqualTo(selected));Assert.That(settings.Character.pose,Is.EqualTo("Idle"));AssertInsideComposition(settings.Character);
                Assert.That(ActiveStages(),Is.EquivalentTo(new[]{settings.Character.Actor.transform.parent.gameObject}),"Settings navigation must dispose the hidden home portrait stage");
                settings.Back();yield return null;yield return null;
                home=menu.GetComponentInChildren<MenuCharacter>();Assert.That(home.RenderedCharacter,Is.EqualTo(selected));
                Assert.That(ActiveStages(),Is.EquivalentTo(new[]{home.Actor.transform.parent.gameObject}),"Closing settings must leave only the home portrait stage");
            }
        }

        private static void AssertInsideComposition(MenuCharacter preview)
        {
            var rect=(RectTransform)preview.transform;
            Assert.That(rect.anchorMin.x,Is.InRange(0f,1f));Assert.That(rect.anchorMin.y,Is.InRange(0f,1f));Assert.That(rect.anchorMax.x,Is.InRange(0f,1f));Assert.That(rect.anchorMax.y,Is.InRange(0f,1f));
            var parent=(RectTransform)rect.parent;var corners=new Vector3[4];rect.GetWorldCorners(corners);
            foreach(var corner in corners)Assert.That(parent.rect.Contains((Vector2)parent.InverseTransformPoint(corner)),Is.True,"The complete portrait rect must remain within its composition");
        }

        private static void AssertVisiblePixels(RenderTexture texture,string context)
        {
            var previous=RenderTexture.active;var pixels=new Texture2D(texture.width,texture.height,TextureFormat.ARGB32,false);
            try
            {
                RenderTexture.active=texture;pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();
                var colors=pixels.GetPixels32();int visible=0;
                foreach(var color in colors)if(color.a>25)visible++;
                Assert.That((float)visible/colors.Length,Is.InRange(.05f,.80f),context+" must render a visible, fully framed character into its transparent portrait texture");
            }
            finally{RenderTexture.active=previous;Object.Destroy(pixels);}
        }
    }
}
