using System.IO;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Editor
{
    public static class CampaignAssetBuilder
    {
        public static readonly string[] Screens = { "CampaignStages", "CampaignCharacters", "CampaignShop", "CampaignResult" };
        private const string Root = UIDesignWorkspace.Root;

        [MenuItem("Escape Way/Tools/Prepare Campaign UI")]
        public static void Prepare()
        {
            if (!UnityEngine.Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(Root + "/Settings/GameCatalog.asset");
            if (catalog.campaign == null)
            {
                const string path = Root + "/Settings/CampaignCatalog.asset";
                catalog.campaign = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(path);
                if (catalog.campaign == null)
                {
                    catalog.campaign = ScriptableObject.CreateInstance<CampaignCatalog>();
                    AssetDatabase.CreateAsset(catalog.campaign, path);
                }
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(Root + "/Settings/GameCatalog.asset");
            Directory.CreateDirectory(UIDesignWorkspace.UIPath);
            AssetDatabase.Refresh();
            var template = UiKit.CreateCanvas("CampaignTemplate");
            catalog.campaignStagesUI = EnsurePrefab(catalog, template, Screens[0]);
            catalog.campaignCharactersUI = EnsurePrefab(catalog, template, Screens[1]);
            catalog.campaignShopUI = EnsurePrefab(catalog, template, Screens[2]);
            catalog.campaignResultUI = EnsurePrefab(catalog, template, Screens[3]);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            string menuPath = Root + "/Prefabs/MainMenuUI.prefab";
            var menu = PrefabUtility.LoadPrefabContents(menuPath);
            try
            {
                var presenter = menu.GetComponentInChildren<MenuPresenter>(true);
                var page = (RectTransform)presenter.pages[1].transform;
                bool added = page.Find("Campaign") == null;
                if (added)
                {
                    UiKit.Catalog = catalog;
                    MenuPresenter.FitModeButtons(presenter.competitiveButton, presenter.arcadeButton);
                    MenuPresenter.AddCampaignButton(page);
                }
                if (FixDefaultFonts(page.Find("Campaign").gameObject, catalog) || added)
                    PrefabUtility.SaveAsPrefabAsset(menu, menuPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(menu); }

            string matchPath = Root + "/Prefabs/V04/SoloMatch.prefab";
            var match = PrefabUtility.LoadPrefabContents(matchPath);
            try
            {
                var safe = (RectTransform)match.transform.Find("MatchUI/SafeArea");
                bool added = safe.Find("CampaignItems") == null;
                if (added)
                {
                    UiKit.Catalog = catalog;
                    SoloMatchPresenter.AddCampaignControls(safe);
                }
                bool fixedItems = FixDefaultFonts(safe.Find("CampaignItems").gameObject, catalog);
                bool fixedPass = FixDefaultFonts(safe.Find("CampaignPass").gameObject, catalog);
                if (added || fixedItems || fixedPass) PrefabUtility.SaveAsPrefabAsset(match, matchPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(match); }

            var scene = EditorSceneManager.OpenScene(UIDesignWorkspace.ScenePath);
            bool changed = false;
            for (int i = 0; i < Screens.Length; i++)
            {
                string preview = Screens[i] + "Preview";
                if (System.Array.Exists(scene.GetRootGameObjects(), root => root.name == preview)) continue;
                var safe = UiKit.CreateCanvas(preview);
                safe.parent.Find("Stars").gameObject.SetActive(false);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIDesignWorkspace.UIPath + "/" + Screens[i] + ".prefab");
                PrefabUtility.InstantiatePrefab(prefab, safe);
                safe.parent.gameObject.SetActive(false);
                changed = true;
            }
            if (changed) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("ESCAPE_CAMPAIGN_ASSETS_READY");
        }

        private static bool FixDefaultFonts(GameObject root, GameCatalog catalog)
        {
            bool changed = false;
            foreach (var text in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (text.font != null && text.font != TMPro.TMP_Settings.defaultFontAsset) continue;
                text.font = catalog.font;
                text.fontSharedMaterial = catalog.font.material;
                EditorUtility.SetDirty(text);
                changed = true;
            }
            return changed;
        }

        private static GameObject EnsurePrefab(GameCatalog catalog, RectTransform parent, string name)
        {
            string path = UIDesignWorkspace.UIPath + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool modified = FixDefaultFonts(root, catalog);
                    if (name == "CampaignShop")
                        for (int sku = 0; sku < Domain.CampaignRules.BombTypes; sku++)
                            modified |= CampaignScreenLayout.FitShopBomb(root.transform.Find("Product" + sku).GetComponent<Button>());
                    if (modified) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                return existing;
            }
            var layout = CampaignScreenLayout.Build(parent, name, catalog);
            foreach (var text in layout.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                text.font = catalog.font;
                text.fontSharedMaterial = catalog.font.material;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(layout, path);
            Object.DestroyImmediate(layout);
            return prefab;
        }
    }
}
