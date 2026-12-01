using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class AssetValidationTests
    {
        [Test] public void ImportedForegroundAudioRetainsPeakHeadroomAndImmediateAttack()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            foreach(var clip in new[]{catalog.move,catalog.wall,catalog.bomb,catalog.start,catalog.win,catalog.lose,catalog.impact}) {
                Assert.NotNull(clip);Assert.True(clip.LoadAudioData());
                var samples=new float[clip.samples*clip.channels];Assert.True(clip.GetData(samples,0),clip.name);
                float peak=samples.Max(v=>Mathf.Abs(v));
                Assert.That(peak,Is.GreaterThan(.1f).And.LessThan(.72f),clip.name);
                Assert.True(samples.Take(Mathf.Min(samples.Length,clip.frequency*clip.channels/8)).Any(v=>Mathf.Abs(v)>.025f),clip.name+" should be audible in its first 125ms");
                Debug.Log("ESCAPE_MIX_PEAK clip="+clip.name+" peak="+peak.ToString("F3"));
            }
        }
        [Test] public void SavedCatalogHasFourCompleteCharactersAndPersianFont()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            Assert.That(catalog, Is.Not.Null); Assert.That(catalog.characters.Length, Is.EqualTo(4));
            Assert.That(catalog.font, Is.Not.Null); Assert.That(catalog.font.material.shader, Is.Not.Null);
            foreach (var character in catalog.characters) { Assert.That(character.model, Is.Not.Null); Assert.That(character.portrait, Is.Not.Null); }
            Assert.That(catalog.arenaModel, Is.Not.Null); Assert.That(catalog.wallModelA, Is.Not.Null); Assert.That(catalog.wallModelB, Is.Not.Null);
        }
        [TestCase("Character_Engineer", 30000)] [TestCase("Character_Warrior", 30000)] [TestCase("Character_Wizard", 30000)]
        [TestCase("Character_King", 30000)] [TestCase("Arena_Neon", 40000)] [TestCase("Wall_Neon_A", 3000)] [TestCase("Wall_Neon_B", 3000)]
        public void ImportedMeshesStayWithinMobileTriangleBudgets(string name, int budget)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath("Assets/EscapeWay/Art/Models/" + name + ".fbx").OfType<Mesh>().ToArray();
            Assert.That(meshes.Length, Is.GreaterThan(0)); long triangles = meshes.Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(i => (long)m.GetIndexCount(i) / 3));
            Assert.That(triangles, Is.LessThanOrEqualTo(budget)); Assert.That(triangles, Is.GreaterThan(100));
        }
        [Test] public void BootstrapMenuAndMatchAreTheEnabledBuildScenes()
        {
            var names = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToArray();
            Assert.That(names, Is.EqualTo(new[] { "Bootstrap", "MainMenu", "Match" }));
        }
        [TestCase("Arena")] [TestCase("Pawn")] [TestCase("Wall")] [TestCase("Dice")] [TestCase("MainMenuUI")] [TestCase("MatchUI")]
        [TestCase("UI/Settings")] [TestCase("UI/Victory")] [TestCase("UI/Defeat")] [TestCase("UI/Pause")]
        [TestCase("UI/Rules")] [TestCase("UI/Credits")] [TestCase("UI/Loading")]
        [TestCase("UI/CampaignStages")] [TestCase("UI/CampaignCharacters")] [TestCase("UI/CampaignShop")] [TestCase("UI/CampaignResult")]
        [TestCase("V04/SoloMatch")]
        public void EditablePrefabsHaveNoMissingScripts(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EscapeWay/Prefabs/" + name + ".prefab"); Assert.That(prefab, Is.Not.Null);
            foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true)) Assert.That(component, Is.Not.Null);
        }
        [Test] public void SettingsTabsAndAllCharacterResultsCanBePreviewedInEditMode()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            Assert.That(catalog.characters.All(c => c.defeat != null), Is.True);
            Assert.That(catalog.characters.Select(c => c.defeat).Distinct().Count(), Is.EqualTo(4));
            var settings = Object.Instantiate(catalog.settingsUI).GetComponent<ReferenceSettings>();
            var result = Object.Instantiate(catalog.defeatUI).GetComponent<ReferenceResults>();
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    settings.PreviewTab(i);
                    Assert.That(settings.tabs.Count(tab => tab.activeSelf), Is.EqualTo(1));
                    Assert.That(settings.tabs[i].activeSelf, Is.True);
                    Assert.That(settings.transform.Find("PortraitComposition").GetComponent<Image>().sprite, Is.SameAs(settings.art[i]));
                }
                for (int i = 0; i < 4; i++)
                {
                    result.PreviewCharacter(catalog, i, false);
                    Assert.That(result.transform.Find("PortraitComposition").GetComponent<Image>().sprite, Is.SameAs(catalog.characters[i].defeat));
                    Assert.That(result.Character.character, Is.EqualTo(i));
                }
                var loading = catalog.loadingUI.transform.Find("Frame");
                Assert.That(loading.GetComponent<Image>().sprite.name, Is.EqualTo("Loading"));
                Assert.That(loading.GetComponent<AspectRatioFitter>().aspectRatio, Is.EqualTo(1672f / 941f));
            }
            finally { Object.DestroyImmediate(settings.gameObject); Object.DestroyImmediate(result.gameObject); }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void PawnFittingAndFacingPreserveTheImportedUpAxis(int index)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            var root = new GameObject("PawnAxisTest"); var material = BoardView.Flat("TestHalo", Color.cyan);
            try
            {
                var view = root.AddComponent<PawnView>(); view.Configure(catalog.characters[index], 0, material); view.Face(Vector3.right);
                var renderers = root.transform.Find("CharacterModel").GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                Assert.That(bounds.size.y, Is.GreaterThan(1.2f)); Assert.That(bounds.size.y, Is.GreaterThan(Mathf.Max(bounds.size.x, bounds.size.z)));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(material); }
        }
        [Test] public void ArenaFittingUsesWorldAxesAndKeepsItsTopAtZero()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            var parent = new GameObject("ArenaAxisTest"); var model = Object.Instantiate(catalog.arenaModel, parent.transform);
            try
            {
                BoardView.Fit(model, new Vector3(10.3f, .95f, 10.3f), true);
                var rs = model.GetComponentsInChildren<Renderer>(); var bounds = rs[0].bounds; foreach (var r in rs) bounds.Encapsulate(r.bounds);
                Assert.That(bounds.size.y, Is.EqualTo(.95f).Within(.02f)); Assert.That(bounds.max.y, Is.EqualTo(0).Within(.02f));
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
