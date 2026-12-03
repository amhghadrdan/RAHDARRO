using EscapeWay.Infrastructure;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(RawImage))]
    public sealed class MenuCharacter : MonoBehaviour
    {
        public VisualAssetCatalog visuals;
        [Range(0,3)] public int character;
        public string pose="Idle";
        public RiggedPawnPresentation Actor {get;private set;}
        public int RenderedCharacter=>Actor==null?-1:Actor.character;
        private GameObject stage;
        private Camera camera;
        private RenderTexture texture;
        private bool review;
        private int stageLayer;
        private static int stages;
        private static Material portraitSurface;
        private float elapsed;
        private float reaction;
        private Canvas canvas;
        private Bounds frame;
        private static readonly Dictionary<(VisualAssetCatalog, int, string), Bounds> frames = new Dictionary<(VisualAssetCatalog, int, string), Bounds>();
        private static readonly float[] Turns = { -.22f, .41f, -.34f, .29f };
        private readonly List<Vector3> bakedVertices=new List<Vector3>();
        private Light[] otherLights;
        public void Configure(VisualAssetCatalog catalog,int index,string action)
        {
            bool change=visuals!=catalog||character!=index||pose!=action;
            visuals=catalog;character=Mathf.Clamp(index,0,3);pose=action;
            if(!UnityEngine.Application.isPlaying&&!review&&catalog!=null)
            {
                // A serialized portrait is visible before Play and survives a fresh Windows import.
                var portrait=catalog.characterPortraits[character];var image=GetComponent<RawImage>();
                image.texture=portrait!=null?portrait.texture:null;image.raycastTarget=false;
            }
            if(isActiveAndEnabled&&(UnityEngine.Application.isPlaying||review)&&(Actor==null||change))Rebuild();
        }
        private void OnEnable(){if(UnityEngine.Application.isPlaying&&visuals!=null)Rebuild();}
        public void RenderForReview(float seconds=.3f){review=true;if(Actor==null)Rebuild();Render(seconds);}
        private void Rebuild()
        {
            Dispose();if(visuals==null)return;elapsed=0;
            reaction = 0;
            var image=GetComponent<RawImage>();image.raycastTarget=false;
            if (portraitSurface == null)
            {
                var shader = Resources.Load<Shader>("PortalTheme/PortraitSurface");
                if (shader != null) portraitSurface = new Material(shader) { name = "Smooth portrait edges" };
            }
            if (portraitSurface != null) image.material = portraitSurface;
            canvas = GetComponentInParent<Canvas>();
            int slot=++stages;stageLayer=24+slot%6;
            stage=new GameObject("SelectedCharacterStage_"+character);stage.transform.position=new Vector3(1000+slot*10,1000,1000);
            Actor=new GameObject("UserCharacter_"+character).AddComponent<RiggedPawnPresentation>();Actor.transform.SetParent(stage.transform,false);Actor.Build(visuals,character);
            Actor.Face(new Vector3(.25f,0,-1));
            foreach(var t in Actor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=stageLayer;
            foreach(var renderer in Actor.GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;}
            MeasureFrame();
            SamplePose(0);
            // Headless logic tests still instantiate the selected model; raster previews use the OpenGL capture job.
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            var cameraObject=new GameObject("CharacterCamera");cameraObject.transform.SetParent(stage.transform,false);camera=cameraObject.AddComponent<Camera>();
            camera.orthographic=true;camera.cullingMask=1<<stageLayer;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.nearClipPlane=.01f;camera.farClipPlane=20;camera.allowHDR=false;camera.enabled=false;
            Light("Key",new Vector3(35,-30,0),new Color(.84f,.94f,1),1.12f);
            Light("WarmRim",new Vector3(15,140,0),new Color(1,.72f,.42f),.75f);
            var lights=new List<Light>();foreach(var light in FindObjectsOfType<Light>())if(light.type==LightType.Directional&&!light.transform.IsChildOf(stage.transform))lights.Add(light);otherLights=lights.ToArray();
            // Runtime rendering starts in LateUpdate, after scene activation has
            // finished. Camera.Render inside OnEnable can invalidate the loader's
            // graphics context while a menu scene is being restored.
            if(!UnityEngine.Application.isPlaying)Render(0);
        }
        private void Light(string name,Vector3 angles,Color color,float intensity)
        {
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(stage.transform,false);light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(angles);light.color=color;light.intensity=intensity;light.cullingMask=1<<stageLayer;light.shadows=LightShadows.None;
        }
        private float Phase(float seconds)
        {
            float duration=pose=="Idle"?2.8f:pose=="Walk"?.9f:1.1f;
            return pose=="Idle"||pose=="Walk"?Mathf.Repeat(seconds,duration)/duration:Mathf.Clamp01(seconds/duration);
        }
        public void ReactToSelection() => reaction = .57f;

        private void SamplePose(float seconds)
        {
            Actor.Sample(pose, Phase(seconds));
            float pulse = reaction > 0 ? Mathf.Sin((1 - reaction / .57f) * Mathf.PI) : 0;
            var turn = Turns[character] * pulse;
            Actor.Face(new Vector3(.255f + turn, 0, -1));
            Actor.transform.localPosition = Vector3.up * (pulse * pulse) * (character == 2 ? .11f : .038f);
        }
        private static readonly Quaternion ViewRotation=Quaternion.Euler(4,0,0);
        private void MeasureFrame()
        {
            // Measure the actual skinned mesh across the entire pose once. Neither
            // breathing nor a jump may move the camera or change the character size.
            var key = (visuals, character, pose);
            if (!review && frames.TryGetValue(key, out frame)) return;
            var mesh=new Mesh();bool first=true;var inverse=Quaternion.Inverse(ViewRotation);
            try {
                for(int sample=0;sample<=12;sample++) {
                    Actor.Sample(pose,sample/12f);
                    foreach(var skin in Actor.model.GetComponentsInChildren<SkinnedMeshRenderer>()) {
                        // The FBX renderer carries a scale of 100. Request
                        // renderer-local vertices before TransformPoint applies it.
                        skin.BakeMesh(mesh,true);mesh.GetVertices(bakedVertices);
                        foreach(var vertex in bakedVertices) {
                            var point=inverse*(skin.transform.TransformPoint(vertex)-stage.transform.position);
                            if(first){frame=new Bounds(point,Vector3.zero);first=false;}else frame.Encapsulate(point);
                        }
                    }
                }
            } finally {if(UnityEngine.Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);bakedVertices.Clear();}
            if(first)frame=new Bounds(Vector3.up*visuals.presentation.pawnHeight*.5f,Vector3.one*visuals.presentation.pawnHeight);
            else if (!review) frames[key] = frame;
        }
        private void Render(float seconds)
        {
            if(Actor==null)return;
            SamplePose(seconds);
            if(camera==null||GetComponent<RawImage>().color.a==0)return;
            var rect=((RectTransform)transform).rect;
            float aspect=rect.height>1&&rect.width>1?rect.width/rect.height:2f/3;
            int height = review ? 960 : Mathf.Clamp(Mathf.RoundToInt(rect.height * (canvas == null ? 1 : canvas.scaleFactor) / 32) * 32, 192, 768);
            int width=Mathf.Clamp(Mathf.RoundToInt(height*aspect),96,1024);
            if(texture==null||texture.width!=width||texture.height!=height) {
                ReleaseTexture();
                texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="SelectedCharacterPreview"};texture.Create();camera.targetTexture=texture;GetComponent<RawImage>().texture=texture;
            }
            camera.aspect=aspect;camera.orthographicSize=Mathf.Max(frame.extents.y,frame.extents.x/aspect)*1.09f;
            camera.transform.rotation=ViewRotation;
            camera.transform.position=stage.transform.position+ViewRotation*new Vector3(frame.center.x,frame.center.y,frame.min.z-4);
            var masks=new int[otherLights.Length];
            for(int i=0;i<otherLights.Length;i++)if(otherLights[i]!=null){masks[i]=otherLights[i].cullingMask;otherLights[i].cullingMask&=~(1<<stageLayer);}
            try{camera.Render();}finally{for(int i=0;i<otherLights.Length;i++)if(otherLights[i]!=null)otherLights[i].cullingMask=masks[i];}
        }
        private void LateUpdate(){if(Actor!=null){elapsed+=Time.unscaledDeltaTime;reaction=Mathf.Max(0,reaction-Time.unscaledDeltaTime);Render(elapsed);}}
        private void OnDisable(){Dispose();}
        private void OnDestroy(){Dispose();}
        private void Dispose()
        {
            if(camera!=null)camera.targetTexture=null;
            var image=GetComponent<RawImage>();
            if(image!=null&&image.texture==texture)image.texture=null;
            ReleaseTexture();
            if(stage!=null){if(UnityEngine.Application.isPlaying){stage.SetActive(false);Destroy(stage);}else DestroyImmediate(stage);stage=null;}
            Actor=null;camera=null;
        }
        private void ReleaseTexture()
        {
            if(texture==null)return;
            if(camera!=null)camera.targetTexture=null;
            if(RenderTexture.active==texture)RenderTexture.active=null;
            texture.Release();if(UnityEngine.Application.isPlaying)Destroy(texture);else DestroyImmediate(texture);texture=null;
        }
    }
}
