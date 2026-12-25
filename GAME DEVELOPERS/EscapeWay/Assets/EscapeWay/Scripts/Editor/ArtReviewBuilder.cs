using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EscapeWay.Editor
{
    public static class ArtReviewBuilder
    {
        private const string Art="Assets/EscapeWay/Art/V04";
        private const string CatalogPath="Assets/EscapeWay/Settings/VisualAssetsV04.asset";
        private static readonly string[] Roles={"Engineer","Warrior","Wizard","King"};
        private static readonly string[] WallKinds={"Standard","Iron","Magic","Diamond"};
        private static readonly string[] BombKinds={"Standard","Brick","Plant","Magic","Golden","Piercing"};
        public static void Run(){Generate();Capture();}
        [Serializable] private sealed class MaterialSpec {public string name;public float[] color;public float metallic,smoothness,emission;}
        [Serializable] private sealed class MaterialList {public MaterialSpec[] materials;}
        private static T Asset<T>(string path) where T:ScriptableObject
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);if(asset!=null)return asset;
            asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);return asset;
        }
        [MenuItem("Escape Way/Tools/V04/1. Prepare approval scene")]
        public static void Generate()
        {
            Directory.CreateDirectory(Art+"/Materials");Directory.CreateDirectory(Art+"/UI");Directory.CreateDirectory("Assets/EscapeWay/Prefabs/V04");
            AssetDatabase.Refresh();
            foreach(string file in Directory.GetFiles(Art+"/Models","*.fbx"))
            {
                string path=file.Replace('\\','/');
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);bool rig=path.Contains("Rigged");
                importer.importCameras=false;importer.importLights=false;importer.isReadable=true;
                importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;
                importer.importAnimation=rig;importer.animationType=rig?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;
                if(rig)importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
                if(rig)
                {
                    var clips=importer.defaultClipAnimations;
                    foreach(var clip in clips){clip.loopTime=clip.name.EndsWith("Idle")||clip.name.EndsWith("Walk");clip.keepOriginalOrientation=true;clip.keepOriginalPositionXZ=true;clip.keepOriginalPositionY=true;clip.lockRootRotation=true;clip.lockRootPositionXZ=true;clip.lockRootHeightY=true;}
                    importer.clipAnimations=clips;importer.SaveAndReimport();
                }
            }
            foreach(string path in Directory.GetFiles(Art+"/Textures","*.png")) ImportTexture(path.Replace('\\','/'),false);
            var specs=JsonUtility.FromJson<MaterialList>(File.ReadAllText("Documentation/V04Review/MaterialDefinitions.json"));
            var materials=new Dictionary<string,Material>();
            foreach(var spec in specs.materials)
            {
                string path=Art+"/Materials/"+spec.name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}
                material.color=new Color(spec.color[0],spec.color[1],spec.color[2]);material.SetFloat("_Metallic",spec.metallic);material.SetFloat("_Glossiness",spec.smoothness);
                var color=Texture(spec.name,"BaseColor");if(color!=null){material.mainTexture=color;if(spec.name!="V04_Crystal")material.color=Color.white;}
                if(spec.name=="V04_Gold")material.color=new Color(1,.83f,.58f);
                var normal=Texture(spec.name,"Normal");if(normal!=null){material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.45f);material.EnableKeyword("_NORMALMAP");}
                var metal=Texture(spec.name,"MetallicSmoothness");if(metal!=null){material.SetTexture("_MetallicGlossMap",metal);material.EnableKeyword("_METALLICGLOSSMAP");}
                if(spec.emission>0){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(spec.color[0],spec.color[1],spec.color[2])*spec.emission);}
                EditorUtility.SetDirty(material);materials[spec.name]=material;
            }
            var catalog=Asset<VisualAssetCatalog>(CatalogPath);catalog.ui=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            catalog.presentation=Asset<BoardPresentationSettings>("Assets/EscapeWay/Settings/BoardPresentationV04.asset");
            catalog.presentation.elevation=40;catalog.presentation.baseYaw=45;catalog.presentation.wallSize=new Vector3(1.9f,.85f,.32f);catalog.presentation.lookAt=new Vector3(0,.35f,0);catalog.presentation.pawnHeight=1.5f;
            catalog.arena=Prefab("Arena_V04",materials,null);
            catalog.walls=WallKinds.Select(k=>Prefab("Wall_"+k,materials,null)).ToArray();catalog.bombs=BombKinds.Select(k=>Prefab("Bomb_"+k,materials,null)).ToArray();
            catalog.characters=Roles.Select((role,i)=>Prefab("Character_"+role+"_Rigged",materials,catalog.ui.characterMaterials[i])).ToArray();
            catalog.clips=Roles.SelectMany(role=>AssetDatabase.LoadAllAssetsAtPath(Art+"/Models/Character_"+role+"_Rigged.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview"))).ToArray();
            catalog.cyan=materials["V04_Cyan"];catalog.gold=materials["V04_Amber"];catalog.damage=materials["V04_Ember"];
            string smokePath=Art+"/Materials/V04_Smoke.mat";var smoke=AssetDatabase.LoadAssetAtPath<Material>(smokePath);
            if(smoke==null){smoke=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(smoke,smokePath);}
            smoke.color=new Color(.15f,.18f,.23f,.45f);smoke.SetFloat("_Glossiness",0);smoke.SetFloat("_Mode",2);
            smoke.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);smoke.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);smoke.SetInt("_ZWrite",0);
            smoke.EnableKeyword("_ALPHABLEND_ON");smoke.renderQueue=3000;EditorUtility.SetDirty(smoke);catalog.smoke=smoke;
            catalog.environment=BuildEnvironment();
            if(catalog.clips.Length!=24)throw new Exception("Expected 24 skeletal animation clips, found "+catalog.clips.Length);
            EditorUtility.SetDirty(catalog.presentation);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            var reviewScene=BuildScene(catalog,1080,2400,ArtReviewScreen.Match);reviewScene.animate=true;
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/EscapeWay/Scenes/ArtReview.unity");
            Debug.Log("ESCAPE_V04_REVIEW_READY clips="+catalog.clips.Length);
        }
        private static Texture2D Texture(string name,string role)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/"+name+"_"+role+".png");
        private static Cubemap BuildEnvironment()
        {
            string path=Art+"/Materials/StudioReflection.asset";var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if(cube==null){cube=new Cubemap(64,TextureFormat.RGBAHalf,true);AssetDatabase.CreateAsset(cube,path);}
            for(int face=0;face<6;face++)
            {
                var pixels=new Color[64*64];
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    float u=(x+.5f)/32-1,v=(y+.5f)/32-1;
                    Vector3 d=face==0?new Vector3(1,-v,-u):face==1?new Vector3(-1,-v,u):face==2?new Vector3(u,1,v):face==3?new Vector3(u,-1,-v):face==4?new Vector3(u,-v,1):new Vector3(-u,-v,-1);d.Normalize();
                    float top=Mathf.Clamp01(d.y*.5f+.5f),box=Mathf.Pow(Mathf.Max(0,Vector3.Dot(d,new Vector3(-.4f,.75f,-.5f).normalized)),18);
                    pixels[y*64+x]=Color.Lerp(new Color(.055f,.09f,.14f),new Color(.65f,.75f,.9f),top)+new Color(1,.94f,.82f)*box*1.1f;
                }
                cube.SetPixels(pixels,(CubemapFace)face);
            }
            cube.Apply(true,false);EditorUtility.SetDirty(cube);return cube;
        }
        private static void ImportTexture(string path,bool sprite)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);bool normal=path.Contains("_Normal");
            importer.textureType=sprite?TextureImporterType.Sprite:normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=sprite||path.Contains("BaseColor");importer.alphaIsTransparency=sprite;importer.mipmapEnabled=!sprite;importer.maxTextureSize=sprite?512:1024;
            var platform=importer.GetPlatformTextureSettings("Android");platform.name="Android";platform.overridden=true;platform.format=TextureImporterFormat.ASTC_6x6;platform.maxTextureSize=importer.maxTextureSize;importer.SetPlatformTextureSettings(platform);importer.SaveAndReimport();
        }
        private static GameObject Prefab(string name,Dictionary<string,Material> materials,Material character)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/Models/"+name+".fbx");if(source==null)throw new Exception("Missing "+name);
            var root=new GameObject(name);UnityEngine.Object.Instantiate(source,root.transform).name="ImportedModel";
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>character!=null?character:m!=null&&materials.ContainsKey(m.name)?materials[m.name]:materials["V04_Steel"]).ToArray();
                renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,"Assets/EscapeWay/Prefabs/V04/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;
        }
        private static ArtReviewPresenter BuildScene(VisualAssetCatalog catalog,int width,int height,ArtReviewScreen screen)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var review=new GameObject("ArtReview").AddComponent<ArtReviewPresenter>();review.catalog=catalog;review.screen=screen;review.animate=false;review.Build(width,height);return review;
        }
        [MenuItem("Escape Way/Tools/V04/2. Capture real Unity approval images")]
        public static void Capture()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(CatalogPath);if(catalog==null)throw new Exception("Generate the review scene first");
            catalog.hideFlags|=HideFlags.DontUnloadUnusedAsset;
            Directory.CreateDirectory("Documentation/V04Review/Images");
            CaptureIcons(catalog);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            foreach(var shot in new[]{
                new Shot("01-match-20x9",ArtReviewScreen.Match,1080,2400,"Idle",.2f),
                new Shot("02-match-16x9",ArtReviewScreen.Match,1080,1920,"Idle",.2f),
                new Shot("03-walls",ArtReviewScreen.Walls,1080,1920,"Idle",.2f),
                new Shot("04-bombs",ArtReviewScreen.Bombs,1080,2400,"Idle",.2f),
                new Shot("05-characters-walk",ArtReviewScreen.Characters,1080,1920,"Walk",.25f),
                new Shot("06-walk",ArtReviewScreen.Match,1080,2400,"Walk",.28f),
                new Shot("07-bomb-flight",ArtReviewScreen.Match,1080,2400,"Throw",.45f),
                new Shot("08-wall-damage",ArtReviewScreen.Match,1080,2400,"Damage",.7f),
                new Shot("09-wall-destruction",ArtReviewScreen.Match,1080,2400,"Destroy",.4f),
                new Shot("10-walk-detail",ArtReviewScreen.Match,1080,1080,"Walk",.28f,true),
                new Shot("11-bomb-detail",ArtReviewScreen.Match,1080,1080,"Throw",.45f,true),
                new Shot("12-damage-detail",ArtReviewScreen.Match,1080,1080,"Damage",.7f,true),
                new Shot("13-destruction-detail",ArtReviewScreen.Match,1080,1080,"Destroy",.4f,true)})
            {
                var review=BuildScene(catalog,shot.width,shot.height,shot.screen);review.SampleFrame(shot.pose,shot.time);
                if(shot.detail){review.canvas.gameObject.SetActive(false);review.worldCamera.orthographicSize=2.8f;review.worldCamera.transform.position=new Vector3(-1.1f,.75f,-2.1f)-review.worldCamera.transform.forward*24;}
                Render(review,shot.width,shot.height,"Documentation/V04Review/Images/"+shot.name+".png");
                Debug.Log("ESCAPE_V04_CAPTURE "+shot.name);
            }
            var saved=BuildScene(catalog,1080,2400,ArtReviewScreen.Match);saved.animate=true;catalog.hideFlags=HideFlags.None;EditorUtility.SetDirty(catalog);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/EscapeWay/Scenes/ArtReview.unity");AssetDatabase.SaveAssets();
            Debug.Log("ESCAPE_V04_CAPTURE_COMPLETE");
        }
        private sealed class Shot
        {
            public string name,pose;public ArtReviewScreen screen;public int width,height;public float time;public bool detail;
            public Shot(string n,ArtReviewScreen s,int w,int h,string p,float t,bool d=false){name=n;screen=s;width=w;height=h;pose=p;time=t;detail=d;}
        }
        private static void Render(ArtReviewPresenter review,int width,int height,string path)
        {
            var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){antiAliasing=2};rt.Create();
            review.worldCamera.targetTexture=rt;review.uiCamera.targetTexture=rt;review.worldCamera.aspect=(float)width/height;review.uiCamera.aspect=(float)width/height;
            Canvas.ForceUpdateCanvases();review.worldCamera.Render();review.uiCamera.Render();
            SaveTexture(rt,width,height,path);review.worldCamera.targetTexture=null;review.uiCamera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        private static void SaveTexture(RenderTexture rt,int width,int height,string path)
        {
            var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=old;
        }
        private static void CaptureIcons(VisualAssetCatalog catalog)
        {
            var groups=new[]{catalog.characters,catalog.walls};var result=new List<Sprite[]>();
            for(int group=0;group<groups.Length;group++)
            {
                var sprites=new List<Sprite>();
                for(int i=0;i<groups[group].Length;i++)
                {
                    var review=BuildScene(catalog,512,512,ArtReviewScreen.Walls);
                    foreach(var t in review.GetComponentsInChildren<Transform>().Where(t=>t.parent==review.transform&&t.name!="ReviewWorldCamera"&&t.name!="ReviewUICamera"&&t.name!="KeyLight"&&t.name!="CoolFill").ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
                    var obj=UnityEngine.Object.Instantiate(groups[group][i],review.transform);review.worldCamera.backgroundColor=Color.clear;review.worldCamera.orthographicSize=group==0?1.05f:1.15f;
                    var center=group==0?new Vector3(0,.75f,0):new Vector3(0,.42f,0);
                    review.worldCamera.transform.position=center+new Vector3(1.2f,1.1f,-3)*3;review.worldCamera.transform.LookAt(center);
                    if(group==0){var clip=catalog.Clip(i,"Idle");var animator=obj.GetComponentInChildren<Animator>();clip.SampleAnimation(animator!=null?animator.gameObject:obj,.1f);}
                    var rt=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32){antiAliasing=2};rt.Create();review.worldCamera.targetTexture=rt;review.worldCamera.aspect=1;review.worldCamera.Render();
                    string path=Art+"/UI/"+new[]{"Character","Wall"}[group]+"_"+i+".png";SaveTexture(rt,512,512,path);review.worldCamera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
                    AssetDatabase.ImportAsset(path);ImportTexture(path,true);sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));
                }
                result.Add(sprites.ToArray());
            }
            catalog.characterPortraits=result[0];catalog.wallIcons=result[1];
            // Bomb portraits are authored sprites. Recapturing the models would overwrite them.
            catalog.bombIcons = Enumerable.Range(0, BombKinds.Length)
                .Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/UI/Bomb_{i}.png")).ToArray();
        }
    }
}
