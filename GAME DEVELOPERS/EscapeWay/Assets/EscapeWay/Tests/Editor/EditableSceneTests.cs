using System.Linq;
using System.IO;
using EscapeWay.Editor;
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
        // Render the saved edit-time hierarchy, without entering Play or constructing a game session.
        public static void CapturePreviews()
        {
            const string output="Builds/UIDesignPreview";Directory.CreateDirectory(output);
            foreach(int height in new[]{960,1200})for(int screen=0;screen<8;screen++)
            {
                string label=screen==7?"Match":UIDesignWorkspace.Screens[screen];
                var scene=EditorSceneManager.OpenScene(screen==7?UIDesignWorkspace.Root+"/Scenes/Match.unity":UIDesignWorkspace.ScenePath);
                if(screen<7)
                {
                    foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<Canvas>()!=null)
                        root.SetActive(root.name==(screen<4?"MenuPreview":label+"Preview"));
                    var menu=Object.FindObjectOfType<MenuPresenter>();if(menu!=null)menu.PreviewPage(screen);
                }
                var canvas=Object.FindObjectOfType<Canvas>();
                var camera=new GameObject("EditTimeCapture").AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;
                camera.transform.position=new Vector3(0,0,-50);camera.nearClipPlane=.1f;camera.farClipPlane=10;
                camera.cullingMask=1<<31;camera.backgroundColor=UiKit.Navy;
                camera.clearFlags=screen==7?CameraClearFlags.Depth:CameraClearFlags.SolidColor;
                var old=RenderTexture.active;var rt=new RenderTexture(540,height,24);var pixels=new Texture2D(540,height,TextureFormat.RGB24,false);
                try
                {
                    rt.Create();camera.targetTexture=rt;camera.aspect=540f/height;
                    if(screen==7)
                    {
                        var world=Object.FindObjectOfType<SoloBoardView>().boardCamera;
                        world.targetTexture=rt;world.aspect=540f/height;world.Render();world.targetTexture=null;
                    }
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                    foreach(var child in canvas.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
                    Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
                    pixels.ReadPixels(new Rect(0,0,540,height),0,0);pixels.Apply();
                    File.WriteAllBytes(output+"/"+label.Replace(" ","-")+"-"+height+".png",pixels.EncodeToPNG());
                }
                finally
                {
                    camera.targetTexture=null;RenderTexture.active=old;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(pixels);Object.DestroyImmediate(camera.gameObject);
                }
            }
            EditorSceneManager.OpenScene(UIDesignWorkspace.ScenePath);Debug.Log("ESCAPE_EDIT_TIME_PREVIEWS_READY");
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
