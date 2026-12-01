using System.IO;
using System.Linq;
using System.Collections.Generic;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Editor
{
    public static class UIDesignWorkspace
    {
        public const string Root="Assets/EscapeWay";
        public const string ScenePath=Root+"/Scenes/UIDesign.unity";
        public const string UIPath=Root+"/Prefabs/UI";
        public static readonly string[] Screens={"Home","Mode","Characters","Match setup","Settings","Victory","Defeat","CampaignStages","CampaignCharacters","CampaignShop","CampaignResult","Pause","Loading","Rules","Credits"};

        [MenuItem("Escape Way/Tools/Prepare editable scenes and prefabs")]
        public static void Prepare()
        {
            if(!UnityEngine.Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(UIPath);Directory.CreateDirectory(Root+"/Art/DesignerGenerated");AssetDatabase.Refresh();
            var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>(Root+"/Settings/GameCatalog.asset");UiKit.Catalog=catalog;
            // Upgrade existing content in place. Re-running this command preserves authored layouts.
            EditorSceneManager.OpenScene(Root+"/Scenes/MainMenu.unity");
            var menu=Object.FindObjectOfType<MenuPresenter>();
            foreach(var actor in menu.GetComponentsInChildren<MenuCharacter>(true))actor.Configure(catalog.visuals,actor.character,actor.pose);
            menu.PreviewPage(0);
            PrefabUtility.SaveAsPrefabAssetAndConnect(menu.GetComponentInParent<Canvas>().gameObject,Root+"/Prefabs/MainMenuUI.prefab",InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

            if(catalog.settingsUI==null||catalog.victoryUI==null||catalog.defeatUI==null)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var safe=UiKit.CreateCanvas("TemplateCanvas");
                if(catalog.settingsUI==null)catalog.settingsUI=SaveTemplate(ReferenceSettings.Open(safe,catalog,0).gameObject,"Settings");
                foreach(bool won in new[]{true,false})
                {
                    if((won?catalog.victoryUI:catalog.defeatUI)!=null)continue;
                    var state=Snapshot(catalog);state.phase=MatchPhase.Finished;state.winner=won?0:1;state.finishReason=won?"goal":"timeout";
                    state.players[0].secondsLeft=102;state.scores[0]=MatchScoring.Breakdown(state,0).Total;
                    var prefab=SaveTemplate(ReferenceResults.Open(safe,catalog,state,null,null).gameObject,won?"Victory":"Defeat");
                    if(won)catalog.victoryUI=prefab;else catalog.defeatUI=prefab;
                }
                EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            }

            EditorSceneManager.OpenScene(Root+"/Scenes/Match.unity");
            var presenter=Object.FindObjectOfType<SoloMatchPresenter>();
            if(presenter.board==null)BuildMatch(presenter,catalog);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            if(!File.Exists(ScenePath))CreateDesignScene(catalog);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("ESCAPE_UI_DESIGN_READY");
        }
        public static MatchState Snapshot(GameCatalog catalog)
        {
            var config=catalog.balance.CreateConfig(MatchMode.Arcade);config.rulesVersion=3;config.solo=true;config.firstPlayer=0;config.useOpeningBombQuota=true;
            return new MatchEngine(config).State;
        }
        public static void BuildMatch(SoloMatchPresenter presenter,GameCatalog catalog)
        {
            presenter.catalog=catalog;var state=Snapshot(catalog);
            presenter.board=new GameObject("Arena").AddComponent<SoloBoardView>();presenter.board.transform.SetParent(presenter.transform,false);
            presenter.board.Build(catalog.visuals,state);presenter.board.Refit(1080,1920,new Rect(0,0,1080,1920));presenter.board.physicalDice.Refit();
            presenter.BuildLayout(state);
            // Temporary meshes/materials must become real assets before saving a prefab or scene.
            PersistResources(presenter.gameObject);
            PrefabUtility.SaveAsPrefabAssetAndConnect(presenter.gameObject,Root+"/Prefabs/V04/SoloMatch.prefab",InteractionMode.AutomatedAction);
        }
        private static GameObject SaveTemplate(GameObject source,string name)
        {
            source.name=name;var prefab=PrefabUtility.SaveAsPrefabAsset(source,UIPath+"/"+name+".prefab");Object.DestroyImmediate(source);return prefab;
        }
        private static void CreateDesignScene(GameCatalog catalog)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);UiKit.BackgroundCamera();UiKit.EnsureEventSystem();
            var menu=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/MainMenuUI.prefab"));menu.name="MenuPreview";
            foreach(var entry in new[]{catalog.settingsUI,catalog.victoryUI,catalog.defeatUI,catalog.campaignStagesUI,catalog.campaignCharactersUI,catalog.campaignShopUI,catalog.campaignResultUI,catalog.pauseUI,catalog.loadingUI,catalog.rulesUI,catalog.creditsUI})
            {
                if (entry == null) continue;
                var safe=UiKit.CreateCanvas(entry.name+"Preview");safe.parent.Find("Stars").gameObject.SetActive(false);
                PrefabUtility.InstantiatePrefab(entry,safe);safe.parent.gameObject.SetActive(false);
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),ScenePath);
        }
        private static void PersistResources(GameObject root)
        {
            Directory.CreateDirectory(Root+"/Art/DesignerGenerated");AssetDatabase.Refresh();
            var saved=new Dictionary<Object,Object>();
            foreach(var component in root.GetComponentsInChildren<Component>(true))
            {
                if(component==null)continue;
                var serialized=new SerializedObject(component);var property=serialized.GetIterator();
                while(property.Next(true))
                {
                    if(property.propertyType!=SerializedPropertyType.ObjectReference)continue;
                    var source=property.objectReferenceValue;
                    if(!(source is Mesh)&&!(source is Material)||source==null||EditorUtility.IsPersistent(source))continue;
                    if(!saved.TryGetValue(source,out var asset))
                    {
                        string name=string.Concat(source.name.Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_'));
                        string path=Root+"/Art/DesignerGenerated/"+name+(source is Material?".mat":".asset");
                        asset=AssetDatabase.LoadAssetAtPath<Object>(path);
                        if(asset==null){asset=Object.Instantiate(source);asset.name=source.name;AssetDatabase.CreateAsset(asset,path);}
                        else {EditorUtility.CopySerialized(source,asset);EditorUtility.SetDirty(asset);}
                        saved.Add(source,asset);
                    }
                    property.objectReferenceValue=asset;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }
    }

    public sealed class UIDesignWindow : EditorWindow
    {
        private int screen, settingsTab, resultCharacter;
        [MenuItem("Escape Way/UI Design", false, 0)]
        public static void Open()
        {
            if(File.Exists(UIDesignWorkspace.ScenePath)&&SceneManager.GetActiveScene().path!=UIDesignWorkspace.ScenePath)
                OpenScene(UIDesignWorkspace.ScenePath);
            var window = GetWindow<UIDesignWindow>("UI Design");
            if (SceneManager.GetActiveScene().path == UIDesignWorkspace.ScenePath) window.ShowScreen();
        }
        private void OnGUI()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                EditorGUILayout.LabelField("Choose a screen", EditorStyles.boldLabel);
                for (int first = 0; first < UIDesignWorkspace.Screens.Length; first += 2)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        for (int index = first; index < Mathf.Min(first + 2, UIDesignWorkspace.Screens.Length); index++)
                        {
                            if (!GUILayout.Button(UIDesignWorkspace.Screens[index].Replace("Campaign", "Campaign "))) continue;
                            screen = index;
                            ShowScreen();
                        }

                        if (first + 1 == UIDesignWorkspace.Screens.Length && GUILayout.Button("Match"))
                        {
                            OpenScene(UIDesignWorkspace.Root + "/Scenes/Match.unity");
                            var presenter = Object.FindObjectOfType<SoloMatchPresenter>();
                            if (presenter != null) Selection.activeGameObject = presenter.gameObject;
                        }
                    }
                }

                if (screen == 4)
                {
                    int next = GUILayout.Toolbar(settingsTab, new[] { "General", "Audio", "Controls" });
                    if (next != settingsTab) { settingsTab = next; ShowScreen(); }
                }
                if (screen == 5 || screen == 6)
                {
                    int next = EditorGUILayout.Popup("Character", resultCharacter, new[] { "Engineer", "Warrior", "Wizard", "King" });
                    if (next != resultCharacter) { resultCharacter = next; ShowScreen(); }
                }
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox("Edit in Scene view. F frames the selection and T activates the Rect Tool. Use 9:16 in Game view.", MessageType.Info);
                if (GUILayout.Button("Select shared prefab"))
                {
                    string path = SceneManager.GetActiveScene().path.EndsWith("/Match.unity", System.StringComparison.Ordinal)
                        ? UIDesignWorkspace.Root + "/Prefabs/V04/SoloMatch.prefab"
                        : screen < 4
                            ? UIDesignWorkspace.Root + "/Prefabs/MainMenuUI.prefab"
                            : UIDesignWorkspace.UIPath + "/" + UIDesignWorkspace.Screens[screen] + ".prefab";
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    EditorGUIUtility.PingObject(Selection.activeObject);
                }
            }
        }
        private static void OpenScene(string path)
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(path);
        }
        private void ShowScreen()
        {
            if(SceneManager.GetActiveScene().path!=UIDesignWorkspace.ScenePath)
            {
                OpenScene(UIDesignWorkspace.ScenePath);if(SceneManager.GetActiveScene().path!=UIDesignWorkspace.ScenePath)return;
            }
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if(root.GetComponent<Canvas>()==null)continue;
                bool visible = root.name == (screen < 4 ? "MenuPreview" : UIDesignWorkspace.Screens[screen] + "Preview");
                if (root.activeSelf != visible)
                {
                    Undo.RecordObject(root, "Preview UI screen");
                    root.SetActive(visible);
                }

                if (visible) Selection.activeGameObject = root.transform.Find("SafeArea").GetChild(0).gameObject;
            }
            var menu=Object.FindObjectOfType<MenuPresenter>();
            if(menu!=null)
            {
                if (!menu.pages[screen].activeSelf)
                {
                    Undo.RegisterFullObjectHierarchyUndo(menu.gameObject, "Preview menu page");
                    menu.PreviewPage(screen);
                }
                Selection.activeGameObject = menu.pages[screen];
            }
            var settings = Object.FindObjectOfType<ReferenceSettings>();
            if (settings != null)
            {
                Undo.RegisterFullObjectHierarchyUndo(settings.gameObject, "Preview settings tab");
                settings.PreviewTab(settingsTab);
            }
            var result = Object.FindObjectOfType<ReferenceResults>();
            if (result != null)
            {
                Undo.RegisterFullObjectHierarchyUndo(result.gameObject, "Preview result character");
                var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(UIDesignWorkspace.Root + "/Settings/GameCatalog.asset");
                result.PreviewCharacter(catalog, resultCharacter, screen == 5);
            }
            Canvas.ForceUpdateCanvases();SceneView.RepaintAll();
        }
    }

    [InitializeOnLoad]
    public static class UIDesignWelcome
    {
        static UIDesignWelcome()
        {
            EditorApplication.delayCall+=()=>
            {
                if(UnityEngine.Application.isBatchMode||EditorApplication.isPlayingOrWillChangePlaymode||SessionState.GetBool("EscapeWay.UIWelcome",false))return;
                SessionState.SetBool("EscapeWay.UIWelcome",true);
                if(string.IsNullOrEmpty(SceneManager.GetActiveScene().path)&&!SceneManager.GetActiveScene().isDirty&&File.Exists(UIDesignWorkspace.ScenePath))
                {EditorSceneManager.OpenScene(UIDesignWorkspace.ScenePath);UIDesignWindow.Open();}
            };
        }
    }
}
