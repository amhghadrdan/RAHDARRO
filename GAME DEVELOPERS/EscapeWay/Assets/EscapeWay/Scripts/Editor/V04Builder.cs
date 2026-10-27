using System;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeWay.Editor
{
    public static class V04Builder
    {
        [MenuItem("Escape Way/V04/3. Generate playable solo game")]
        public static void Generate()
        {
            var root="Assets/EscapeWay";
            var ui=AssetDatabase.LoadAssetAtPath<GameCatalog>(root+"/Settings/GameCatalog.asset");
            var art=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(root+"/Settings/VisualAssetsImmersive.asset")
                ??AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(root+"/Settings/VisualAssetsV04.asset");
            ui.hideFlags=HideFlags.DontUnloadUnusedAsset;art.hideFlags=HideFlags.DontUnloadUnusedAsset;
            ui.visuals=art;ui.presentation=art.presentation;
            ui.start=Audio("Start");ui.impact=Audio("Impact");ui.lose=Audio("Lose");ui.move=Audio("Footsteps");ui.wall=Audio("PlaceWall");ui.bomb=Audio("Explosion");ui.win=Audio("Win");
            for(int i=0;i<4;i++){ui.characters[i].portrait=art.characterPortraits[i];EditorUtility.SetDirty(ui.characters[i]);}
            EditorUtility.SetDirty(ui);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var bootstrap=new GameObject("GameSession").AddComponent<GameSession>();bootstrap.catalog=ui;bootstrap.bootstrap=true;
            EditorSceneManager.SaveScene(scene,root+"/Scenes/Bootstrap.unity");
            scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            UiKit.Catalog=ui;UiKit.BackgroundCamera().gameObject.AddComponent<AudioListener>();UiKit.EnsureEventSystem();
            var safe=UiKit.CreateCanvas("MainMenuUI");var menu=safe.gameObject.AddComponent<MenuPresenter>();menu.BuildLayout(ui);
            PrefabUtility.SaveAsPrefabAsset(safe.parent.gameObject,root+"/Prefabs/MainMenuUI.prefab");
            new GameObject("DeviceDiagnostics").AddComponent<DeviceDiagnostics>();
            EditorSceneManager.SaveScene(scene,root+"/Scenes/MainMenu.unity");
            scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var presenter=new GameObject("SoloMatch").AddComponent<SoloMatchPresenter>();presenter.catalog=ui;
            PrefabUtility.SaveAsPrefabAsset(presenter.gameObject,root+"/Prefabs/V04/SoloMatch.prefab");
            new GameObject("DeviceDiagnostics").AddComponent<DeviceDiagnostics>();
            EditorSceneManager.SaveScene(scene,root+"/Scenes/Match.unity");
            EditorBuildSettings.scenes=new[]{"Bootstrap","MainMenu","Match"}.Select(n=>new EditorBuildSettingsScene(root+"/Scenes/"+n+".unity",true)).ToArray();
            ProjectBuilder.ConfigurePlayer();ui.hideFlags=HideFlags.None;art.hideFlags=HideFlags.None;EditorUtility.SetDirty(ui);AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(root+"/Scenes/Bootstrap.unity");Debug.Log("ESCAPE_V04_GAME_READY");
        }
        private static AudioClip Audio(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EscapeWay/Art/V04/Audio/"+name+".mp3");
    }
}
