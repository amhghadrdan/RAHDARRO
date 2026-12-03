using System;
using System.Collections.Generic;
using System.IO;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Editor
{
    public static class ReferenceUiBuilder
    {
        [MenuItem("Escape Way/Design/Refresh Character Portraits")]
        public static void RefreshCharacterPortraits()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            string[] names = { "Engineer", "Warrior", "Wizard", "King" };
            const string folder = "Assets/EscapeWay/Art/UI";
            for (int i = 0; i < names.Length; i++)
            {
                var root = new GameObject("PortraitRender", typeof(RectTransform));
                ((RectTransform)root.transform).sizeDelta = new Vector2(640, 640);
                var actor = root.AddComponent<MenuCharacter>();
                var previous = RenderTexture.active;
                Texture2D pixels = null;
                try
                {
                    actor.Configure(catalog.visuals, i, "Idle");
                    actor.RenderForReview();
                    var target = (RenderTexture)root.GetComponent<UnityEngine.UI.RawImage>().texture;
                    if (target == null) throw new InvalidOperationException("Character portraits require a graphics device.");
                    RenderTexture.active = target;
                    pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    pixels.Apply();
                    string path = $"{folder}/Character_{names[i]}_Portrait.png";
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    catalog.characters[i].portrait = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    catalog.visuals.characterPortraits[i] = catalog.characters[i].portrait;
                    EditorUtility.SetDirty(catalog.characters[i]);
                }
                finally
                {
                    RenderTexture.active = previous;
                    if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            EditorUtility.SetDirty(catalog.visuals);
            AssetDatabase.SaveAssets();
        }

        private const string Output="Documentation/CharacterMotion046";
        [Serializable] private sealed class Shot {public string file,screen;public int character,renderedCharacter,width,height,total;}
        [Serializable] private sealed class Report {public List<Shot> shots=new List<Shot>();}
        [MenuItem("Escape Way/Tools/Reference UI/Prepare assets and main menu")]
        public static void Prepare()
        {
            foreach(string name in new[]{"Start","Settings","Defeat","Victory"}) {
                string path="Assets/EscapeWay/Resources/ReferenceUI/"+name+".png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;importer.alphaIsTransparency=false;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            UiKit.Catalog=catalog;UiKit.BackgroundCamera().gameObject.AddComponent<AudioListener>();UiKit.EnsureEventSystem();
            var safe=UiKit.CreateCanvas("MainMenuUI");var menu=safe.gameObject.AddComponent<MenuPresenter>();menu.BuildLayout(catalog);
            foreach(var text in safe.GetComponentsInChildren<TMPro.TMP_Text>(true)){text.font=catalog.font;text.fontSharedMaterial=catalog.font.material;}
            PrefabUtility.SaveAsPrefabAssetAndConnect(safe.parent.gameObject,"Assets/EscapeWay/Prefabs/MainMenuUI.prefab",InteractionMode.AutomatedAction);
            new GameObject("DeviceDiagnostics").AddComponent<DeviceDiagnostics>();
            EditorSceneManager.SaveScene(scene,"Assets/EscapeWay/Scenes/MainMenu.unity");AssetDatabase.SaveAssets();
            Debug.Log("ESCAPE_REFERENCE_UI_PREPARED");
        }
        [MenuItem("Escape Way/Tools/Reference UI/Capture all screens and characters")]
        public static void Capture()
        {
            Directory.CreateDirectory(Output);var report=new Report();
            foreach(string screen in new[]{"Start","Settings","Victory","Defeat"})for(int character=0;character<4;character++)CaptureOne(report,screen,character,1920);
            foreach(string screen in new[]{"Start","Settings","Victory","Defeat"})CaptureOne(report,screen,2,2400);
            File.WriteAllText(Output+"/Preview.json",JsonUtility.ToJson(report,true));Debug.Log("ESCAPE_REFERENCE_UI_PREVIEWS_COMPLETE");
        }
        [MenuItem("Escape Way/Tools/Reference UI/Prepare and capture character review")]
        public static void PrepareAndCapture(){Prepare();Capture();}
        private static void CaptureOne(Report report,string screen,int character,int height)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");UiKit.Catalog=catalog;
            var safe=UiKit.CreateCanvas("ReferenceReview");safe.parent.Find("Stars").gameObject.SetActive(false);
            MenuCharacter actor;int total=0;
            if(screen=="Start") {
                var menu=safe.gameObject.AddComponent<MenuPresenter>();menu.BuildLayout(catalog);actor=menu.GetComponentInChildren<MenuCharacter>();actor.Configure(catalog.visuals,character,"Idle");
                menu.resumeButton.gameObject.SetActive(false);
            } else if(screen=="Settings")actor=ReferenceSettings.Open(safe,catalog,character).Character;
            else {
                var state=Fixture(catalog,character,screen=="Victory");var result=ReferenceResults.Open(safe,catalog,state,null,null);actor=result.Character;total=result.DisplayedTotal;
            }
            var canvas=safe.GetComponentInParent<Canvas>();var camera=new GameObject("ReferenceUICamera").AddComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-50);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=UiKit.Navy;camera.cullingMask=1<<31;camera.nearClipPlane=.1f;camera.farClipPlane=10;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            var old=RenderTexture.active;var rt=new RenderTexture(1080,height,24){antiAliasing=2};var png=new Texture2D(1080,height,TextureFormat.RGB24,false);
            string file=screen.ToLowerInvariant()+"-character-"+character+"-"+height+".png";
            try {
                rt.Create();camera.targetTexture=rt;camera.aspect=1080f/height;Canvas.ForceUpdateCanvases();actor.RenderForReview();Canvas.ForceUpdateCanvases();camera.Render();
                RenderTexture.active=rt;png.ReadPixels(new Rect(0,0,1080,height),0,0);png.Apply();File.WriteAllBytes(Output+"/"+file,png.EncodeToPNG());
                report.shots.Add(new Shot {file=file,screen=screen,character=character,renderedCharacter=actor.RenderedCharacter,width=1080,height=height,total=total});
            } finally {camera.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(png);}
        }
        private static MatchState Fixture(GameCatalog catalog,int character,bool victory)
        {
            var state=new MatchEngine(catalog.balance.CreateConfig(MatchMode.Competitive)).State;state.config.characters[0]=character;
            state.players[0].position=new Cell(4,8);state.players[1].position=new Cell(0,8);state.players[0].secondsLeft=102;state.players[0].wallsLeft=2;state.players[0].wallInventory[0]=2;
            for(int i=0;i<7;i++)state.walls.Add(new WallState {id=i+1,owner=0,x=(i%4)*2,y=(i/4)*2,kind=WallKind.Standard,health=100});
            state.phase=MatchPhase.Finished;state.winner=victory?0:1;state.finishReason=victory?"goal":"timeout";state.handoverPending=false;state.stepsLeft=0;
            for(int i=0;i<2;i++)state.scores[i]=MatchScoring.Breakdown(state,i).Total;
            return state;
        }
    }
}
