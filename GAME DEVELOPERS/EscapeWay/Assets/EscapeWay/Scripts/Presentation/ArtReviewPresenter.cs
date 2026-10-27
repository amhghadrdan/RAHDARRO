using System.Collections.Generic;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public enum ArtReviewScreen { Match,Walls,Bombs,Characters }
    public sealed class ArtReviewPresenter : MonoBehaviour
    {
        public VisualAssetCatalog catalog;
        public ArtReviewScreen screen;
        public string pose="Idle";
        public Camera worldCamera,uiCamera;
        public Canvas canvas;
        public bool animate=true;
        private readonly List<RiggedPawnPresentation> actors=new List<RiggedPawnPresentation>();
        private WallPresentationV4 targetWall;
        private GameObject flyingBomb;
        private ImpactPresentationV4 impact;
        private TMP_Text caption;
        private float elapsed;
        private Vector3 origin;
        public void Build(int width,int height)
        {
            UiKit.Catalog=catalog.ui;
            UiKit.EnsureEventSystem();
            QualitySettings.antiAliasing=2;QualitySettings.shadowDistance=40;QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.pixelLightCount=2;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.61f,.70f);RenderSettings.skybox=null;RenderSettings.fog=false;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflection=catalog.environment;RenderSettings.reflectionIntensity=1;
            worldCamera=new GameObject("ReviewWorldCamera").AddComponent<Camera>();worldCamera.transform.SetParent(transform,false);
            worldCamera.orthographic=true;worldCamera.clearFlags=CameraClearFlags.SolidColor;worldCamera.backgroundColor=UiKit.Navy;
            worldCamera.cullingMask=~(1<<31);worldCamera.nearClipPlane=.1f;worldCamera.farClipPlane=100;
            float elevation=catalog.presentation.elevation*Mathf.Deg2Rad,yaw=catalog.presentation.baseYaw*Mathf.Deg2Rad;
            var offset=new Vector3(Mathf.Sin(yaw)*Mathf.Cos(elevation),Mathf.Sin(elevation),-Mathf.Cos(yaw)*Mathf.Cos(elevation))*24;
            worldCamera.transform.position=offset;worldCamera.transform.LookAt(Vector3.zero);
            worldCamera.aspect=(float)width/height;
            var key=new GameObject("KeyLight").AddComponent<Light>();key.transform.SetParent(transform,false);key.type=LightType.Directional;
            key.transform.rotation=Quaternion.Euler(48,-35,0);key.color=new Color(1,.94f,.84f);key.intensity=1.05f;key.shadows=LightShadows.Soft;key.shadowStrength=.45f;key.shadowBias=.025f;
            var fill=new GameObject("CoolFill").AddComponent<Light>();fill.transform.SetParent(transform,false);fill.type=LightType.Directional;
            fill.transform.rotation=Quaternion.Euler(32,145,0);fill.intensity=.48f;fill.color=new Color(.65f,.82f,1);
            var safe=UiKit.CreateCanvas("ArtReviewUI");safe.parent.SetParent(transform,false);canvas=safe.GetComponentInParent<Canvas>();
            var stars=canvas.transform.Find("Stars");if(stars!=null) stars.gameObject.SetActive(false);
            uiCamera=new GameObject("ReviewUICamera").AddComponent<Camera>();uiCamera.transform.SetParent(transform,false);
            uiCamera.transform.position=new Vector3(0,0,-50);uiCamera.orthographic=true;uiCamera.cullingMask=1<<31;uiCamera.clearFlags=CameraClearFlags.Depth;uiCamera.depth=10;
            uiCamera.nearClipPlane=.1f;uiCamera.farClipPlane=10;uiCamera.aspect=(float)width/height;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=uiCamera;canvas.planeDistance=1;
            UiKit.Text(safe,"Title","راه در رو",.05f,.947f,.75f,.995f,54,UiKit.Cyan);
            UiKit.Text(safe,"ReviewTag","بازبینی ظاهر 0.4",.55f,.947f,.98f,.99f,22,UiKit.Gold);
            if(screen==ArtReviewScreen.Match) BuildMatch(safe,width,height);
            else BuildGallery(safe,width,height);
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=31;
            SampleFrame(pose,.25f);
        }
        private void BuildMatch(RectTransform safe,int width,int height)
        {
            Instantiate(catalog.arena,transform).name="SharedGameArena";
            float extentX=0,extentY=0;
            var inverse=Quaternion.Inverse(worldCamera.transform.rotation);
            foreach(float x in new[]{-5.35f,5.35f})foreach(float y in new[]{-1.3f,1.85f})foreach(float z in new[]{-5.35f,5.35f})
            {var p=inverse*new Vector3(x,y,z);extentX=Mathf.Max(extentX,Mathf.Abs(p.x));extentY=Mathf.Max(extentY,Mathf.Abs(p.y));}
            worldCamera.orthographicSize=Mathf.Max(extentX/(worldCamera.aspect*.93f),extentY/.52f)*1.025f;
            worldCamera.transform.position-=worldCamera.transform.up*worldCamera.orthographicSize*.08f;
            Card(safe,"Robot",3,.835f,.94f,"ربات آفلاین • پادشاه","02:00","7 دیوار • شارژ 5/5");
            Card(safe,"Human",2,.155f,.265f,"شما • جادوگر","02:00","7 دیوار • شارژ 5/5");
            UiKit.Text(safe,"Turn","آرکید • نوبت شما",.05f,.795f,.95f,.83f,28,UiKit.Gold);
            if(height>width*1.9f&&catalog.wallIcons!=null&&catalog.wallIcons.Length==4)
                for(int i=0;i<4;i++)
                {
                    var slot=UiKit.PanelAt(safe,"Inventory_"+i,.045f+i*.232f,.708f,.258f+i*.232f,.792f,UiKit.Panel);
                    UiKit.Portrait(slot.transform,"Icon",catalog.wallIcons[i],.08f,.28f,.92f,.98f);
                    UiKit.Text(slot.transform,"Count",catalog.wallNames[i]+" × "+new[]{5,1,0,1}[i],.03f,.01f,.97f,.30f,22,UiKit.Muted);
                }
            caption=UiKit.Text(safe,"Caption","نمونهٔ نمایشی با منابع واقعی بازی",.05f,.273f,.95f,.302f,26,UiKit.Gold);
            UiKit.Text(safe,"Footnote","پیش از اتصال قواعد جدید و ربات",.05f,.001f,.95f,.025f,20,UiKit.Muted);
            var a=UiKit.ActionButton(safe,"ReviewWalk","قدم‌زدن",catalog.characterPortraits!=null&&catalog.characterPortraits.Length>2?catalog.characterPortraits[2]:catalog.ui.moveIcon,.045f,.035f,.33f,.14f);
            var b=UiKit.ActionButton(safe,"ReviewThrow","پرتاب بمب",catalog.bombIcons!=null&&catalog.bombIcons.Length>0?catalog.bombIcons[0]:catalog.ui.bombIcon,.355f,.035f,.64f,.14f);
            var c=UiKit.ActionButton(safe,"ReviewBreak","تخریب دیوار",catalog.wallIcons!=null&&catalog.wallIcons.Length>0?catalog.wallIcons[0]:catalog.ui.wallIcon,.665f,.035f,.955f,.14f);
            a.onClick.AddListener(()=>StartPose("Walk"));b.onClick.AddListener(()=>StartPose("Throw"));c.onClick.AddListener(()=>StartPose("Destroy"));
            var hero=new GameObject("HumanVisual").AddComponent<RiggedPawnPresentation>();hero.transform.SetParent(transform,false);hero.Build(catalog,2);hero.transform.position=new Vector3(0,.17f,-3);hero.transform.rotation=Quaternion.Euler(0,180,0);actors.Add(hero);origin=hero.transform.position;
            var bot=new GameObject("RobotVisual").AddComponent<RiggedPawnPresentation>();bot.transform.SetParent(transform,false);bot.Build(catalog,3);bot.transform.position=new Vector3(0,.17f,3);actors.Add(bot);
            Ring(hero.transform,catalog.cyan);Ring(bot.transform,catalog.gold);
            var places=new[]{new Vector3(-2.5f,.16f,-1.5f),new Vector3(1.5f,.16f,.5f),new Vector3(-.5f,.16f,-.5f),new Vector3(-2.5f,.16f,1.5f)};
            for(int i=0;i<4;i++)
            {
                var wall=new GameObject("WallVisual_"+i).AddComponent<WallPresentationV4>();wall.transform.SetParent(transform,false);wall.Build(catalog,i);wall.transform.position=places[i];wall.transform.rotation=Quaternion.Euler(0,i%2==0?0:90,0);
                if(i==0) targetWall=wall;
            }
            flyingBomb=Instantiate(catalog.bombs[0],transform);flyingBomb.transform.localScale=Vector3.one*.55f;flyingBomb.SetActive(false);
            impact=new GameObject("SharedImpactEffect").AddComponent<ImpactPresentationV4>();impact.transform.SetParent(transform,false);impact.transform.position=targetWall.transform.position+Vector3.up*.35f;impact.Build(catalog);impact.gameObject.SetActive(false);
            for(int i=0;i<9;i++)
            {
                BoardView.Cube(transform,"HumanGoal",new Vector3(i-4,.157f,4),new Vector3(.84f,.012f,.055f),catalog.gold);
                BoardView.Cube(transform,"RobotGoal",new Vector3(i-4,.157f,-4),new Vector3(.84f,.012f,.055f),catalog.cyan);
            }
        }
        private void Card(Transform parent,string id,int character,float low,float high,string name,string clock,string resources)
        {
            var panel=UiKit.PanelAt(parent,id,.045f,low,.955f,high,UiKit.Panel);UiKit.Accent(panel,id=="Human"?UiKit.Cyan:UiKit.Gold);
            var portrait=catalog.characterPortraits!=null&&catalog.characterPortraits.Length>character?catalog.characterPortraits[character]:catalog.ui.characters[character].portrait;
            UiKit.Portrait(panel.transform,"Portrait",portrait,.02f,.06f,.20f,.94f);
            UiKit.Text(panel.transform,"Name",name,.21f,.61f,.97f,.96f,30);
            UiKit.Text(panel.transform,"Clock",clock,.23f,.10f,.57f,.61f,50,id=="Human"?UiKit.Cyan:UiKit.Gold);
            UiKit.Text(panel.transform,"Resources",resources,.58f,.15f,.97f,.60f,25,UiKit.Muted);
        }
        private void Ring(Transform actor,Material material)
        {
            var line=new GameObject("PlayerIdentityRing").AddComponent<LineRenderer>();line.transform.SetParent(actor,false);line.useWorldSpace=false;line.loop=true;line.positionCount=48;line.widthMultiplier=.035f;line.sharedMaterial=material;
            for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;line.SetPosition(i,new Vector3(Mathf.Sin(a)*.38f,.018f,Mathf.Cos(a)*.38f));}
        }
        private void BuildGallery(RectTransform safe,int width,int height)
        {
            bool bombs=screen==ArtReviewScreen.Bombs,characters=screen==ArtReviewScreen.Characters;
            int count=bombs?6:4,rows=bombs?3:2;worldCamera.orthographicSize=5.4f;worldCamera.aspect=(float)width/height;
            UiKit.Text(safe,"GalleryTitle",bombs?"شش بمب آمادهٔ اجرا":characters?"شخصیت‌ها با اسکلت و انیمیشن":"چهار دیوار حجمی",.05f,.88f,.95f,.94f,38,UiKit.Gold);
            for(int i=0;i<count;i++)
            {
                int row=i/2,col=i%2;float step=.79f/rows,top=.865f-row*step,bottom=top-step+.02f;
                float x0=.035f+col*.48f,x1=x0+.45f;
                var panel=UiKit.PanelAt(safe,"AssetSlot_"+i,x0,bottom,x1,top,new Color(0,0,0,0));panel.enabled=false;
                UiKit.Text(panel.transform,"Name",characters?catalog.ui.characters[i].displayName:bombs?catalog.bombNames[i]:catalog.wallNames[i],.03f,.05f,.97f,.20f,31,UiKit.Gold);
                UiKit.Text(panel.transform,"Description",characters?"راه‌رفتن واقعی • اسکلت مشترک":bombs?new[]{"آسیب مستقیم","ضربهٔ سنگین","اثر گیاهی","انفجار جادویی","قدرت طلایی","نفوذ در دفاع"}[i]:new[]{"بدنهٔ فلزی","زره آهنی","سپر جادویی","کریستال الماسی"}[i],.02f,.00f,.98f,.07f,20,UiKit.Muted);
                var position=worldCamera.ViewportToWorldPoint(new Vector3((x0+x1)/2,bottom+step*.38f,24));
                if(characters)
                {
                    var actor=new GameObject("Rigged_"+i).AddComponent<RiggedPawnPresentation>();actor.transform.SetParent(transform,false);actor.Build(catalog,i);actor.transform.position=position;actor.transform.localScale=Vector3.one*1.55f;actor.transform.rotation=Quaternion.Euler(0,-30,0);actors.Add(actor);
                }
                else
                {
                    var obj=Instantiate(bombs?catalog.bombs[i]:catalog.walls[i],transform);obj.transform.position=position;obj.transform.localScale=Vector3.one*(bombs?1.8f:1.05f);
                    obj.transform.rotation=Quaternion.Euler(0,bombs?-20:10,0);
                }
            }
            UiKit.Text(safe,"Footer","مدل‌ها و متریال‌های مشترک با صحنهٔ مسابقه",.03f,.015f,.97f,.05f,23,UiKit.Muted);
        }
        private void StartPose(string value){pose=value;elapsed=0;}
        public void SampleFrame(string action,float time)
        {
            pose=action;
            foreach(var actor in actors) actor.Sample(screen==ArtReviewScreen.Characters?"Walk":"Idle",time);
            if(screen!=ArtReviewScreen.Match) return;
            var hero=actors[0];hero.transform.position=origin;
            hero.Sample(action=="Destroy"||action=="Damage"?"Throw":action,Mathf.Clamp01(time));
            if(action=="Walk")hero.transform.position=origin+Vector3.forward*Mathf.Clamp01(time);
            flyingBomb.SetActive(action=="Throw");
            if(action=="Throw")
            {
                float t=Mathf.Clamp01(time);flyingBomb.transform.position=Vector3.Lerp(hero.ThrowOrigin()+Vector3.up*.15f,targetWall.transform.position+Vector3.up*.45f,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*1.1f;
                flyingBomb.transform.rotation=Quaternion.Euler(t*150,20,t*90);
            }
            if(action=="Damage")targetWall.SetDamage(.5f);
            if(action=="Destroy") {targetWall.SampleDestruction(time*.7f);impact.gameObject.SetActive(true);impact.Sample(time*.7f);}
            else impact.gameObject.SetActive(false);
            caption.text=action=="Walk"?"قدم‌زدن با تغییر واقعی اندام‌ها":action=="Throw"?"پرتاب مدل واقعی بمب":action=="Damage"?"ترک و سلامت دیوار آسیب‌دیده":action=="Destroy"?"تخریب مش دیوار و انفجار بمب":"میدان حجمی • نمای ثابت 40 درجه";
        }
        private void Start()
        {
            // Recreate transient animation/preview bindings after scene deserialization.
            foreach(Transform child in transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            actors.Clear();Build(Screen.width,Screen.height);
            if(FindObjectOfType<AudioListener>()==null)worldCamera.gameObject.AddComponent<AudioListener>();
        }
        private void Update()
        {
            if(!animate||worldCamera==null)return;elapsed+=Time.deltaTime;
            if(pose=="Destroy"||pose=="Damage")SampleFrame(pose,Mathf.Min(.8f,elapsed));
            else SampleFrame(pose,pose=="Walk"||pose=="Throw"?Mathf.Clamp01(elapsed/.4f):Mathf.Repeat(elapsed,.8f)/.8f);
        }
    }
}
