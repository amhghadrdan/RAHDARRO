using System.Linq;
using System.IO;
using System.Reflection;
using EscapeWay.Editor;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class EditableSceneTests
    {
        [TestCase(0)]
        [TestCase(25)]
        [TestCase(100)]
        public void LoadingPercentChangesOnlyTheLiveFillAndValue(int percent)
        {
            var root = new GameObject("LoadingTest", typeof(RectTransform), typeof(Canvas));
            try
            {
                var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(UIDesignWorkspace.Root + "/Settings/GameCatalog.asset");
                MatchLoading.Open(root.transform, catalog);
                var loading = root.GetComponentInChildren<MatchLoading>();
                var illustration = loading.transform.Find("LoadingFrame/Aperture/ArenaArtwork/Artwork").GetComponent<RawImage>();
                var fit = illustration.GetComponent<AspectRatioFitter>();
                var picture = illustration.texture;
                var fill = (RectTransform)loading.transform.Find("TravelProgress/EmptyTrack/Well/Fill");
                typeof(MatchLoading).GetMethod("SetProgress", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(loading, new object[] { percent / 100f });
                Assert.That(fill.anchorMax.x, Is.EqualTo(percent / 100f));
                Assert.That(fill.gameObject.activeSelf, Is.EqualTo(percent != 0));
                Assert.That(loading.transform.Find("TravelProgress/LoadingValue").GetComponent<TMPro.TMP_Text>().text, Is.EqualTo(percent + "%"));
                Assert.That(illustration.texture, Is.SameAs(picture));
                Assert.That(fit.aspectRatio, Is.EqualTo((float)picture.width / picture.height));
            }
            finally { Object.DestroyImmediate(root); }
        }

        // Render the saved edit-time hierarchy, without entering Play or constructing a game session.
        public static void CapturePreviews()
        {
            const string output="Builds/UIDesignPreview";Directory.CreateDirectory(output);
            foreach(int height in new[]{960,1200})for(int screen=0;screen<=UIDesignWorkspace.Screens.Length;screen++)
            {
                string label=screen==UIDesignWorkspace.Screens.Length?"Match":UIDesignWorkspace.Screens[screen];
                var scene=EditorSceneManager.OpenScene(screen==UIDesignWorkspace.Screens.Length?UIDesignWorkspace.Root+"/Scenes/Match.unity":UIDesignWorkspace.ScenePath);
                if(screen<UIDesignWorkspace.Screens.Length)
                {
                    foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<Canvas>()!=null)
                        root.SetActive(root.name==(screen<4?"MenuPreview":label+"Preview"));
                    var menu=Object.FindObjectOfType<MenuPresenter>();if(menu!=null)menu.PreviewPage(screen);
                }
                var board = Object.FindObjectOfType<SoloBoardView>();
                CaptureFrame(output+"/"+label.Replace(" ","-")+"-"+height+".png", height, board == null ? null : board.boardCamera);
            }
            for (int level = 1; level <= CampaignRules.StageCount; level++)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(UIDesignWorkspace.Root + "/Settings/GameCatalog.asset");
                var stage = catalog.campaign.Stage(level);
                var config = CampaignRules.CreateMatch(stage, stage.characters[0], 240, 12345, new int[CampaignRules.StockSize], 1);
                var state = new MatchEngine(config).State;
                var presenter = new GameObject("CampaignPreview").AddComponent<SoloMatchPresenter>();
                presenter.catalog = catalog;
                presenter.board = new GameObject("Arena").AddComponent<SoloBoardView>();
                presenter.board.transform.SetParent(presenter.transform, false);
                presenter.board.Build(catalog.visuals, state);
                presenter.BuildLayout(state);
                foreach (int height in new[] { 960, 1200 })
                {
                    presenter.board.Refit(540,height,new Rect(0,0,540,height));
                    presenter.board.physicalDice.Refit();
                    CaptureFrame(output + $"/Campaign-{level:00}-{height}.png", height, presenter.board.boardCamera);
                }
            }
            EditorSceneManager.OpenScene(UIDesignWorkspace.ScenePath);Debug.Log("ESCAPE_EDIT_TIME_PREVIEWS_READY");
        }
        private static void CaptureFrame(string path, int height, Camera world)
        {
            var canvas=Object.FindObjectOfType<Canvas>();
            var mode = canvas.renderMode;
            var existingCamera = canvas.worldCamera;
            var plane = canvas.planeDistance;
            var camera=new GameObject("EditTimeCapture").AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;
            camera.transform.position=new Vector3(0,0,-50);camera.nearClipPlane=.1f;camera.farClipPlane=10;
            camera.cullingMask=1<<31;camera.backgroundColor=UiKit.Navy;
            camera.clearFlags=world!=null?CameraClearFlags.Depth:CameraClearFlags.SolidColor;
            var old=RenderTexture.active;var rt=new RenderTexture(540,height,24);var pixels=new Texture2D(540,height,TextureFormat.RGB24,false);
            try
            {
                rt.Create();camera.targetTexture=rt;camera.aspect=540f/height;
                if(world!=null)
                {
                    world.targetTexture=rt;world.aspect=540f/height;world.Render();world.targetTexture=null;
                }
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                foreach(var child in canvas.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
                pixels.ReadPixels(new Rect(0,0,540,height),0,0);pixels.Apply();
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = mode; canvas.worldCamera = existingCamera; canvas.planeDistance = plane;
                camera.targetTexture=null;RenderTexture.active=old;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(pixels);Object.DestroyImmediate(camera.gameObject);
            }
        }

        [TestCase("MainMenu")]
        [TestCase("Match")]
        [TestCase("UIDesign")]
        public void SavedScenesContainVisibleEditableContentAndPersistentVisualResources(string name)
        {
            var scene=EditorSceneManager.OpenScene("Assets/EscapeWay/Scenes/"+name+".unity",OpenSceneMode.Additive);
            try
            {
                var roots=scene.GetRootGameObjects();
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)).Count(),Is.GreaterThan(0),"UI must exist before Play");
                foreach(var root in roots)
                {
                    foreach(var component in root.GetComponentsInChildren<Component>(true))Assert.That(component,Is.Not.Null,"Missing script in "+name);
                    foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        Assert.That(filter.sharedMesh,Is.Not.Null,filter.name);
                        Assert.That(EditorUtility.IsPersistent(filter.sharedMesh),Is.True,"Mesh must survive a clean import: "+filter.name);
                    }
                    foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
                        foreach(var material in renderer.sharedMaterials)
                        {
                            Assert.That(material,Is.Not.Null,renderer.name);
                            Assert.That(EditorUtility.IsPersistent(material),Is.True,"Material must survive a clean import: "+renderer.name);
                        }
                }
                if(name=="Match")
                {
                    var presenter=roots.SelectMany(r=>r.GetComponentsInChildren<SoloMatchPresenter>(true)).Single();
                    Assert.That(presenter.board,Is.Not.Null);Assert.That(presenter.board.boardCamera,Is.Not.Null);
                    Assert.That(presenter.board.pawns.All(p=>p!=null&&p.model!=null),Is.True);
                    Assert.That(presenter.GetComponentsInChildren<Button>(true).Length,Is.GreaterThan(10));
                    Assert.That(presenter.board.physicalDice.DieTransform(0),Is.Not.Null);
                }
            }
            finally {EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
