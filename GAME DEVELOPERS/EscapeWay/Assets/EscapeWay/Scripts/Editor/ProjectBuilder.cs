using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace EscapeWay.Editor
{
    public static class ProjectBuilder
    {
        private const string Root = "Assets/EscapeWay";
        private static readonly string[] Models = { "Character_Engineer", "Character_Warrior", "Character_Wizard", "Character_King", "Arena_Neon", "Wall_Neon_A", "Wall_Neon_B" };
        private static readonly string[] CharacterNames = { "مهندس", "جنگجو", "جادوگر", "پادشاه" };

        [MenuItem("Escape Way/Legacy/V03/Generate historical project assets and scenes")]
        public static void Generate()
        {
            EnsureEssentials(); AssetDatabase.Refresh(); ConfigureImports();
            var catalog = Asset<GameCatalog>(Root + "/Settings/GameCatalog.asset");
            catalog.balance = Asset<MatchBalance>(Root + "/Settings/MatchBalance.asset");
            catalog.presentation=Asset<BoardPresentationSettings>(Root+"/Settings/BoardPresentation.asset");
            EditorUtility.SetDirty(catalog.presentation);
            catalog.moveIcon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/UI/Icon_Move.png");
            catalog.wallIcon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/UI/Icon_Wall.png");
            catalog.bombIcon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/UI/Icon_Bomb.png");
            catalog.bombModel=BuildBomb();
            catalog.panelSprite = MakeSprite("RoundedPanel", false); catalog.circleSprite = MakeSprite("Circle", true);
            catalog.font = BuildFont();
            var models = new Dictionary<string, GameObject>(); var materials = new List<Material>();
            foreach (string name in Models)
            {
                var material = BuildMaterial(name); materials.Add(material);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Art/Models/" + name + ".fbx");
                if (source == null) throw new Exception("Missing prepared model: " + name);
                // FBX has an intrinsic axis rotation. An identity wrapper keeps
                // fitting/facing in Unity world axes without replacing that rotation.
                var obj = new GameObject(name);
                var imported = UnityEngine.Object.Instantiate(source, obj.transform); imported.name = "ImportedMesh";
                foreach (var r in obj.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = material; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
                models[name] = PrefabUtility.SaveAsPrefabAsset(obj, Root + "/Prefabs/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(obj);
            }
            catalog.characterMaterials = materials.Take(4).ToArray(); catalog.arenaMaterial = materials[4]; catalog.wallMaterial = materials[6];
            catalog.characters = new CharacterDefinition[4];
            for (int i = 0; i < 4; i++)
            {
                var c = Asset<CharacterDefinition>(Root + "/Settings/" + Models[i] + ".asset");
                c.id = Models[i]; c.displayName = CharacterNames[i]; c.bombDamage = catalog.balance.arcadeBombDamage; c.model = models[Models[i]];
                c.portrait = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/UI/" + Models[i] + "_Portrait.png");
                c.modelEuler = Vector3.zero; EditorUtility.SetDirty(c); catalog.characters[i] = c;
            }
            catalog.arenaModel = models["Arena_Neon"]; catalog.wallModelA = models["Wall_Neon_A"]; catalog.wallModelB = models["Wall_Neon_B"];
            catalog.music = Audio("Music"); catalog.roll = Audio("Roll"); catalog.move = Audio("Move"); catalog.wall = Audio("Wall");
            catalog.bomb = Audio("Bomb"); catalog.repair = Audio("Repair"); catalog.turn = Audio("Turn"); catalog.win = Audio("Win"); catalog.error = Audio("Error");
            UiKit.Catalog = catalog; EditorUtility.SetDirty(catalog); EditorUtility.SetDirty(catalog.balance); AssetDatabase.SaveAssets();

            var pawn = new GameObject("Pawn", typeof(PawnView)); var pawnPrefab = PrefabUtility.SaveAsPrefabAsset(pawn, Root + "/Prefabs/Pawn.prefab"); UnityEngine.Object.DestroyImmediate(pawn);
            var wall = new GameObject("Wall", typeof(WallView)); var wallPrefab = PrefabUtility.SaveAsPrefabAsset(wall, Root + "/Prefabs/Wall.prefab"); UnityEngine.Object.DestroyImmediate(wall);
            var boardObject = new GameObject("Arena", typeof(BoardView)); var board = boardObject.GetComponent<BoardView>();
            board.BuildStatic(catalog); board.pawnPrefab = pawnPrefab; board.wallPrefab = wallPrefab;
            PersistGeneratedMaterials(boardObject);
            var arenaPrefab = PrefabUtility.SaveAsPrefabAsset(boardObject, Root + "/Prefabs/Arena.prefab"); UnityEngine.Object.DestroyImmediate(boardObject);
            var menuSafe = UiKit.CreateCanvas("MainMenuUI"); var menu = menuSafe.gameObject.AddComponent<MenuPresenter>(); menu.BuildLayout(catalog);
            var menuCanvas = menuSafe.parent.gameObject;
            var menuPrefab = PrefabUtility.SaveAsPrefabAsset(menuCanvas, Root + "/Prefabs/MainMenuUI.prefab"); UnityEngine.Object.DestroyImmediate(menuCanvas);
            var matchSafe = UiKit.CreateCanvas("MatchUI"); var match = matchSafe.gameObject.AddComponent<MatchPresenter>(); match.BuildLayout(catalog);
            PrefabUtility.SaveAsPrefabAsset(match.firstDie.gameObject, Root + "/Prefabs/Dice.prefab");
            var matchCanvas = matchSafe.parent.gameObject;
            var matchPrefab = PrefabUtility.SaveAsPrefabAsset(matchCanvas, Root + "/Prefabs/MatchUI.prefab"); UnityEngine.Object.DestroyImmediate(matchCanvas);

            var bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var session = new GameObject("GameSession").AddComponent<GameSession>(); session.catalog = catalog; session.bootstrap = true;
            EditorSceneManager.SaveScene(bootstrap, Root + "/Scenes/Bootstrap.unity");
            var mainMenu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiKit.BackgroundCamera().gameObject.AddComponent<AudioListener>(); UiKit.EnsureEventSystem();
            PrefabUtility.InstantiatePrefab(menuPrefab); AddDiagnostics();
            EditorSceneManager.SaveScene(mainMenu, Root + "/Scenes/MainMenu.unity");
            var matchScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting(); UiKit.BackgroundCamera().gameObject.AddComponent<AudioListener>(); UiKit.EnsureEventSystem();
            var arena = (GameObject)PrefabUtility.InstantiatePrefab(arenaPrefab);
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(matchPrefab);
            ui.GetComponentInChildren<MatchPresenter>().board = arena.GetComponent<BoardView>(); AddDiagnostics();
            EditorSceneManager.SaveScene(matchScene, Root + "/Scenes/Match.unity");
            EditorBuildSettings.scenes = new[] { "Bootstrap", "MainMenu", "Match" }.Select(name => new EditorBuildSettingsScene(Root + "/Scenes/" + name + ".unity", true)).ToArray();
            ConfigurePlayer(); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(Root + "/Scenes/Bootstrap.unity");
            Debug.Log("ESCAPE_GENERATE_SUCCESS");
        }
        private static void AddDiagnostics()
        {
            new GameObject("DeviceDiagnostics").AddComponent<DeviceDiagnostics>();
        }
        private static void ConfigureLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.48f, .57f, .66f);
            RenderSettings.fog = false; RenderSettings.skybox = null;
        }
        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        private static void EnsureEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return;
            var package = Directory.GetDirectories("Library/PackageCache", "com.unity.textmeshpro@*").First();
            AssetDatabase.ImportPackage(package + "/Package Resources/TMP Essential Resources.unitypackage", false);
        }
        private static void ConfigureImports()
        {
            foreach (string name in Models)
            {
                string path = Root + "/Art/Models/" + name + ".fbx";
                var model = AssetImporter.GetAtPath(path) as ModelImporter;
                if (model == null) throw new Exception("Model not imported: " + path);
                model.materialImportMode = ModelImporterMaterialImportMode.None; model.importAnimation = false;
                model.importCameras = false; model.importLights = false; model.isReadable = name.StartsWith("Arena");
                model.meshCompression = ModelImporterMeshCompression.Off; model.importNormals = ModelImporterNormals.Import;
                model.importTangents = ModelImporterTangents.CalculateMikk; model.SaveAndReimport();
            }
            foreach (string path in Directory.GetFiles(Root + "/Art", "*.png", SearchOption.AllDirectories))
            {
                var texture = (TextureImporter)AssetImporter.GetAtPath(path);
                bool portrait = path.Contains("/UI/"), normal = path.Contains("_Normal"), data = normal || path.Contains("MetallicSmoothness") || path.Contains("Occlusion");
                texture.textureType = portrait ? TextureImporterType.Sprite : normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                texture.sRGBTexture = !data; texture.mipmapEnabled = !portrait; texture.alphaIsTransparency = portrait;
                texture.maxTextureSize = portrait ? 512 : path.Contains("Wall_") ? 1024 : 2048;
                texture.textureCompression = TextureImporterCompression.CompressedHQ;
                var platform = texture.GetPlatformTextureSettings("Android"); platform.overridden = true; platform.name = "Android";
                platform.format = TextureImporterFormat.ASTC_6x6; platform.maxTextureSize = texture.maxTextureSize;
                texture.SetPlatformTextureSettings(platform); texture.SaveAndReimport();
            }
            foreach (string path in Directory.GetFiles(Root + "/Audio", "*.wav"))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path); var settings = importer.defaultSampleSettings;
                settings.loadType = path.Contains("Music") ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = .65f;
                importer.defaultSampleSettings = settings; importer.forceToMono = true; importer.SaveAndReimport();
            }
        }
        private static Sprite MakeSprite(string name, bool circle)
        {
            string path = Root + "/Art/UI/" + name + ".png";
            const int size = 128; var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = circle ? x - 63.5f : Mathf.Max(0, Mathf.Abs(x - 63.5f) - 43);
                float dy = circle ? y - 63.5f : Mathf.Max(0, Mathf.Abs(y - 63.5f) - 43);
                float radius = circle ? 62 : 20; float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[x + y * size] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite;
            importer.spriteBorder = circle ? Vector4.zero : new Vector4(25, 25, 25, 25); importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static TMP_FontAsset BuildFont()
        {
            string path = Root + "/Art/Fonts/Vazirmatn-Bold-SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/Vazirmatn-Bold.ttf");
            var asset = TMP_FontAsset.CreateFontAsset(font, 64, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            asset.name = "Vazirmatn Bold SDF";
            var chars = new System.Text.StringBuilder();
            for (int i = 32; i < 127; i++) chars.Append((char)i);
            for (int i = 0x600; i <= 0x6ff; i++) chars.Append((char)i);
            for (int i = 0xfb50; i <= 0xfdff; i++) chars.Append((char)i);
            for (int i = 0xfe70; i <= 0xfeff; i++) chars.Append((char)i);
            chars.Append("•٪ٔ‌–…"); asset.TryAddCharacters(chars.ToString(), out string missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(asset, path);
            foreach (var atlas in asset.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset); EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
            Debug.Log("ESCAPE_FONT glyphs=" + asset.characterTable.Count); return asset;
        }
        private static Material BuildMaterial(string name)
        {
            string path = Root + "/Art/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
            Texture2D Map(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/" + name + "_" + suffix + ".png");
            material.SetTexture("_MainTex", Map("BaseColor")); material.SetColor("_Color", Color.white);
            material.SetTexture("_BumpMap", Map("Normal")); material.SetFloat("_BumpScale", .6f); material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", Map("MetallicSmoothness")); material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetTexture("_OcclusionMap", Map("Occlusion")); material.SetFloat("_OcclusionStrength", .55f);
            material.SetFloat("_GlossMapScale", .55f); material.SetFloat("_Glossiness", .4f);
            if (!name.StartsWith("Character")) { material.EnableKeyword("_EMISSION"); material.SetTexture("_EmissionMap", Map("BaseColor")); material.SetColor("_EmissionColor", Color.white * .18f); }
            EditorUtility.SetDirty(material); return material;
        }
        private static GameObject BuildBomb()
        {
            string path=Root+"/Art/Models/Bomb_Arcade.fbx";
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;
            if(importer==null) throw new Exception("Run prepare_presentation.py first");
            importer.materialImportMode=ModelImporterMaterialImportMode.None; importer.importAnimation=false; importer.SaveAndReimport();
            var root=new GameObject("Bomb_Arcade"); UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())
            {
                bool body=renderer.name.Contains("BombBody"),fuse=renderer.name.Contains("Sphere");
                string id=body?"Bomb_Metal":fuse?"Bomb_Fuse":"Bomb_Brass", matPath=Root+"/Art/Materials/"+id+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if(material==null) { material=new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material,matPath); }
                material.color=body?new Color(.045f,.075f,.11f):fuse?new Color(1,.24f,.025f):new Color(.85f,.48f,.12f);
                material.SetFloat("_Metallic",body?.8f:.55f); material.SetFloat("_Glossiness",.65f);
                if(fuse) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor",new Color(1,.18f,.01f)*2); }
                renderer.sharedMaterial=material; EditorUtility.SetDirty(material);
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/Bomb_Arcade.prefab"); UnityEngine.Object.DestroyImmediate(root); return prefab;
        }
        private static AudioClip Audio(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + name + ".wav");
        private static void PersistGeneratedMaterials(GameObject root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh))) continue;
                string path = Root + "/Art/Models/" + mesh.name + ".asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (saved == null) { AssetDatabase.CreateAsset(mesh, path); saved = mesh; }
                filter.sharedMesh = saved;
            }
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (material == null || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(material))) continue;
                string path = Root + "/Art/Materials/" + material.name + ".mat";
                var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (saved == null) { AssetDatabase.CreateAsset(material, path); saved = material; }
                else EditorUtility.CopySerialized(material, saved);
                renderer.sharedMaterial = saved;
            }
        }
        public static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Beyond"; PlayerSettings.productName = "راه در رو"; PlayerSettings.bundleVersion = "0.4.6";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.beyond.escapeway");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.bundleVersionCode = 10; PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard_2_0);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 }); PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.Android.optimizedFramePacing = true; PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.stripEngineCode = true; QualitySettings.antiAliasing = 2; QualitySettings.shadowDistance = 40; QualitySettings.shadowCascades = 0;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            string tools = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache/escapeway/tools/android");
            UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = tools + "/OpenJDK";
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = tools + "/SDK";
            UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = tools + "/NDK";
        }
        [MenuItem("Escape Way/2. Build Android APK")]
        public static void BuildAndroid()
        {
            ConfigurePlayer(); EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Directory.CreateDirectory("Builds/Android");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), target = BuildTarget.Android,
                locationPathName = "Builds/Android/EscapeWay-MVP.apk", options = BuildOptions.Development });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Android build failed: " + report.summary.result);
            File.Copy("Builds/Android/EscapeWay-MVP.apk", "Builds/Android/EscapeWay-"+PlayerSettings.bundleVersion+".apk", true);
            File.WriteAllText("Builds/Android/build-summary.txt", "Result: " + report.summary.result + "\nBytes: " + report.summary.totalSize + "\nTime: " + report.summary.totalTime);
            Debug.Log("ESCAPE_ANDROID_BUILD_SUCCESS " + report.summary.totalSize);
        }
    }
}
