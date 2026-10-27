using System;
using System.Collections.Generic;
using System.IO;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Editor
{
    public static class ImmersiveReviewBuilder
    {
        private const string Output="Documentation/ImmersiveReview";
        private const string Settings="Assets/EscapeWay/Settings/";

        [Serializable] private class Shot
        {
            public string file;
            public bool overview;
            public int width,height,visibleCells,pickableVisibleCells,visibleAnchors,pickableVisibleAnchors;
            public float cellWidthPixels,characterHeightPixels,orthographicSize;
        }
        [Serializable] private class Report
        {
            public string source="Real Unity render, runtime SoloBoardView + SoloMatchPresenter + ImmersiveBoardCamera";
            public string scope="Shared-runtime visual fixtures and deterministic camera clip; not an Android performance/full-match test";
            public List<Shot> shots=new List<Shot>();
        }

        [MenuItem("Escape Way/Immersive/Configure runtime and capture previews")]
        public static void Capture()
        {
            Directory.CreateDirectory(Output);
            var art=Configure();
            var flags=art.hideFlags;art.hideFlags|=HideFlags.DontUnloadUnusedAsset;
            var uiFlags=art.ui.hideFlags;art.ui.hideFlags|=HideFlags.DontUnloadUnusedAsset;
            var report=new Report();
            try
            {
                CaptureOne(art,report,"01-close-20x9",1080,2400,false,"Idle",0);
                CaptureOne(art,report,"02-overview-20x9",1080,2400,true,"Idle",0);
                CaptureOne(art,report,"03-close-16x9",1080,1920,false,"Idle",0);
                CaptureOne(art,report,"04-bomb-close",1080,2400,false,"Throw",.55f);
                CaptureOne(art,report,"05-destruction-close",1080,2400,false,"Destroy",.32f);
                CaptureClip(art);
                File.WriteAllText(Output+"/Validation.json",JsonUtility.ToJson(report,true));
                File.WriteAllText(Output+"/README_FA.md",
                    "# نمای نزدیک و رابط جمع‌وجور\n\n"+
                    "مدل‌ها، نور، دوربین و UI همان کدهای متصل به مسابقهٔ اجرایی هستند. تصاویر از fixture نمایشی گرفته شده‌اند؛ " +
                    "فیلم، نمونه‌برداری تعیین‌شده از دوربین و کلیپ‌های واقعی مدل‌هاست و به معنی اجرای مسابقهٔ کامل نیست. " +
                    "قاب نزدیک بخشی از صفحه را خارج تصویر می‌برد؛ با کشیدن روی زمین جابه‌جا می‌شود و دکمهٔ کل میدان، تمام ۸۱ خانه را نشان می‌دهد. " +
                    "کاراکترها حدود ۳۷ درصد نسبت به خانه بزرگ‌تر شده‌اند؛ زاویهٔ اصلی ۵۲، افقی ۱۰ و اکشن تا ۴۵ درجه است. " +
                    "کارت‌ها و کنترل‌ها جمع‌وجور شده‌اند و تجهیزات از پنل بازشونده در دسترس‌اند. " +
                    "سلامت، سپر، موجودی و ساعت از state نمایش داده می‌شوند. در مکث، دوربین هم می‌ایستد. " +
                    "نتایج بررسی هندسه در Validation.json ثبت می‌شوند؛ آزمایش گوشی و FPS جدید در این مرحله انجام نشده است.\n");
                Debug.Log("IMMERSIVE_REVIEW_COMPLETE");
            }
            finally
            {
                art.hideFlags=flags;art.ui.hideFlags=uiFlags;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                EditorSceneManager.OpenScene("Assets/EscapeWay/Scenes/Bootstrap.unity");
            }
        }

        public static VisualAssetCatalog Configure()
        {
            var baseArt=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(Settings+"VisualAssetsV04.asset");
            var presentation=AssetDatabase.LoadAssetAtPath<BoardPresentationSettings>(Settings+"BoardPresentationImmersive.asset");
            if(presentation==null){presentation=UnityEngine.Object.Instantiate(baseArt.presentation);AssetDatabase.CreateAsset(presentation,Settings+"BoardPresentationImmersive.asset");}
            presentation.elevation=78;presentation.baseYaw=0;presentation.pawnHeight=2.05f;presentation.pawnWidth=1.40f;presentation.immersiveCamera=true;
            var art=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(Settings+"VisualAssetsImmersive.asset");
            if(art==null){art=UnityEngine.Object.Instantiate(baseArt);AssetDatabase.CreateAsset(art,Settings+"VisualAssetsImmersive.asset");}
            art.presentation=presentation;art.arena=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EscapeWay/Prefabs/V04/Arena_TowerProposal.prefab");
            if(art.arena==null)throw new InvalidOperationException("Prepared tower prefab is missing.");
            art.ui.visuals=art;art.ui.presentation=presentation;
            EditorUtility.SetDirty(presentation);EditorUtility.SetDirty(art);EditorUtility.SetDirty(art.ui);AssetDatabase.SaveAssets();
            return art;
        }

        private static MatchState Fixture()
        {
            var config=new MatchConfig {rulesVersion=3,solo=true,mode=MatchMode.Arcade,initialWalls=9,totalSeconds=240,characters=new[]{2,3}};
            var state=new MatchEngine(config).State;state.phase=MatchPhase.Acting;state.handoverPending=false;state.stepsLeft=1;state.die1=4;state.die2=5;
            state.players[0].position=new Cell(4,1);state.players[1].position=new Cell(4,7);
            state.players[0].charge=state.players[1].charge=5;
            AddWall(state,1,WallKind.Standard,1,2,WallOrientation.Horizontal);
            AddWall(state,0,WallKind.Iron,6,4,WallOrientation.Vertical);
            AddWall(state,0,WallKind.Magic,3,3,WallOrientation.Horizontal);
            AddWall(state,1,WallKind.Diamond,1,5,WallOrientation.Vertical);
            return state;
        }

        private static void AddWall(MatchState s,int owner,WallKind kind,int x,int y,WallOrientation o)
        {
            var d=WallDefinition.Get(kind);s.walls.Add(new WallState {id=s.walls.Count+1,owner=owner,kind=kind,x=x,y=y,orientation=o,health=d.health,shield=d.shield});
            s.players[owner].wallsLeft--;s.players[owner].wallInventory[(int)kind]--;
        }

        private static SoloBoardView Build(VisualAssetCatalog art,MatchState state,int width,int height,out Camera uiCamera,out Canvas canvas)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            UiKit.Catalog=art.ui;
            var board=new GameObject("Arena").AddComponent<SoloBoardView>();board.Build(art,state);
            board.Refit(width,height,new Rect(0,0,width,height));
            var hud=new GameObject("SoloMatchHUD").AddComponent<SoloMatchPresenter>();hud.catalog=art.ui;hud.board=board;hud.BuildLayout(state);
            canvas=hud.GetComponentInChildren<Canvas>();
            uiCamera=new GameObject("PreviewUICamera").AddComponent<Camera>();uiCamera.orthographic=true;uiCamera.transform.position=new Vector3(0,0,-50);
            uiCamera.cullingMask=1<<31;uiCamera.clearFlags=CameraClearFlags.Depth;uiCamera.depth=10;uiCamera.nearClipPlane=.1f;uiCamera.farClipPlane=10;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=uiCamera;canvas.planeDistance=1;
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            // No user input is executed in this static fixture. Render active-human visual states.
            foreach(var b in canvas.GetComponentsInChildren<Button>())b.interactable=true;
            return board;
        }

        private static void SetLabel(Canvas canvas,string name,string value)
        {foreach(var text in canvas.GetComponentsInChildren<TMP_Text>(true))if(text.name==name)text.text=value;}

        private static void CaptureOne(VisualAssetCatalog art,Report report,string name,int width,int height,bool overview,string pose,float phase)
        {
            var state=Fixture();var board=Build(art,state,width,height,out var uiCamera,out var canvas);
            var target=board.transform.Find("Wall_1_Standard").GetComponent<WallPresentationV4>();
            board.cameraRig.Sample(overview,new Vector3(0,.7f,-1.8f),pose=="Idle"?0:1,target.transform.position);
            GameObject bomb=null;
            if(pose!="Idle")
            {
                var hero=board.pawns[0];hero.Face(target.transform.position-hero.transform.position);hero.Sample("Throw",pose=="Throw"?phase:.95f);
                if(pose=="Throw")
                {
                    bomb=UnityEngine.Object.Instantiate(art.bombs[0],board.transform);bomb.transform.localScale=Vector3.one*.8f;
                    bomb.transform.position=Vector3.Lerp(hero.ThrowOrigin(),target.transform.position+Vector3.up*.45f,phase)+Vector3.up*Mathf.Sin(phase*Mathf.PI)*1.1f;
                }
                else
                {
                    target.SampleDestruction(phase);
                    var fx=new GameObject("Impact").AddComponent<ImpactPresentationV4>();fx.transform.SetParent(board.transform,false);fx.transform.position=target.transform.position+Vector3.up*.45f;fx.Build(art);fx.Sample(phase);
                }
            }
            SetLabel(canvas,"Caption",pose=="Idle"?"لمس برای انتخاب • کشیدن برای حرکت دوربین":pose=="Throw"?"پرتاب بمب":"تخریب دیوار");
            if(overview)UiKit.Label(Array.Find(canvas.GetComponentsInChildren<Button>(),b=>b.name=="Overview"),"نمای نزدیک");
            var shot=Inspect(board,width,height,overview);shot.file=name+".png";report.shots.Add(shot);
            Render(board.boardCamera,uiCamera,canvas,Output+"/"+shot.file,width,height);
            Debug.Log("IMMERSIVE_SHOT "+JsonUtility.ToJson(shot));
        }

        private static Shot Inspect(SoloBoardView board,int width,int height,bool overview)
        {
            var s=new Shot {width=width,height=height,overview=overview,orthographicSize=board.boardCamera.orthographicSize};
            for(int x=0;x<9;x++)for(int y=0;y<9;y++)
            {
                var world=SoloBoardView.Position(new Cell(x,y));var p=board.boardCamera.WorldToViewportPoint(world);
                if(p.x<0||p.x>1||p.y<.225f||p.y>.89f)continue;s.visibleCells++;
                var ray=board.boardCamera.ViewportPointToRay(p);var plane=new Plane(Vector3.up,new Vector3(0,.17f,0));
                if(plane.Raycast(ray,out float d)){var hit=ray.GetPoint(d);if(Mathf.FloorToInt(hit.x+4.5f)==x&&Mathf.FloorToInt(hit.z+4.5f)==y)s.pickableVisibleCells++;}
            }
            for(int x=0;x<8;x++)for(int y=0;y<8;y++)
            {
                var p=board.boardCamera.WorldToViewportPoint(new Vector3(x-3.5f,.16f,y-3.5f));
                if(p.x<0||p.x>1||p.y<.225f||p.y>.89f)continue;s.visibleAnchors++;
                if(board.TryAnchor(board.boardCamera.ViewportToScreenPoint(p),out var c)&&c.x==x&&c.y==y)s.pickableVisibleAnchors++;
            }
            var a=board.boardCamera.WorldToViewportPoint(new Vector3(0,.17f,-3));var b=board.boardCamera.WorldToViewportPoint(new Vector3(1,.17f,-3));s.cellWidthPixels=Vector2.Distance(Vector2.Scale(a,new Vector2(width,height)),Vector2.Scale(b,new Vector2(width,height)));
            var foot=board.boardCamera.WorldToViewportPoint(board.pawns[0].transform.position);var head=board.boardCamera.WorldToViewportPoint(board.pawns[0].transform.position+Vector3.up*2.05f);s.characterHeightPixels=Vector2.Distance(Vector2.Scale(foot,new Vector2(width,height)),Vector2.Scale(head,new Vector2(width,height)));
            if(s.visibleCells!=s.pickableVisibleCells||s.visibleAnchors!=s.pickableVisibleAnchors||overview&&(s.visibleCells!=81||s.visibleAnchors!=64))throw new InvalidOperationException("Camera selection geometry failed: "+JsonUtility.ToJson(s));
            return s;
        }

        private static void CaptureClip(VisualAssetCatalog art)
        {
            string frames=Output+"/Frames";Directory.CreateDirectory(frames);
            var state=Fixture();var board=Build(art,state,540,1200,out var uiCamera,out var canvas);
            var target=board.transform.Find("Wall_1_Standard").GetComponent<WallPresentationV4>();
            var hero=board.pawns[0];var start=hero.transform.position;var finish=start+Vector3.forward;
            var bomb=UnityEngine.Object.Instantiate(art.bombs[0],board.transform);bomb.transform.localScale=Vector3.one*.8f;bomb.SetActive(false);
            var fx=new GameObject("Impact").AddComponent<ImpactPresentationV4>();fx.transform.SetParent(board.transform,false);fx.transform.position=target.transform.position+Vector3.up*.45f;fx.Build(art);fx.gameObject.SetActive(false);
            for(int frame=0;frame<192;frame++)
            {
                float time=frame/24f;
                board.cameraRig.SetOverview(time>=1.25f&&time<3.0f);
                UiKit.Label(Array.Find(canvas.GetComponentsInChildren<Button>(),b=>b.name=="Overview"),board.cameraRig.Overview?"نمای نزدیک":"کل میدان");
                SetLabel(canvas,"Caption",time<1.25f?"نمای نزدیک • کنترل میدان با لمس":time<3?"همهٔ ۸۱ خانه در یک نگاه":time<4?"بازگشت به میدان":time<5?"حرکت شخصیت":time<6.3f?"پرتاب بمب":"انفجار و تخریب دیوار");
                if(time>=4&&time<5)
                {
                    float t=Mathf.Clamp01((time-4)/.65f);hero.Face(Vector3.forward);hero.transform.position=Vector3.Lerp(start,finish,t);hero.Sample("Walk",t);
                    board.cameraRig.FocusAction(finish,.4f);
                }
                else if(time>=5&&time<6.3f)
                {
                    hero.Face(target.transform.position-hero.transform.position);float t=Mathf.Clamp01((time-5)/1.3f);hero.Sample("Throw",t);
                    board.cameraRig.FocusAction(target.transform.position,1);bomb.SetActive(true);bomb.transform.position=Vector3.Lerp(hero.ThrowOrigin(),target.transform.position+Vector3.up*.45f,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*1.1f;bomb.transform.rotation=Quaternion.Euler(t*150,20,t*90);
                }
                else if(time>=6.3f&&time<7.2f)
                {
                    bomb.SetActive(false);float t=time-6.3f;target.SampleDestruction(t);fx.gameObject.SetActive(true);fx.Sample(t);board.cameraRig.FocusAction(target.transform.position,.85f);
                }
                else
                {
                    board.cameraRig.EndAction();hero.Sample("Idle",Mathf.Repeat(time,.8f)/.8f);
                    if(time>=7.2f){target.gameObject.SetActive(false);fx.gameObject.SetActive(false);board.cameraRig.FollowHuman(finish);}
                }
                board.cameraRig.Advance(1/24f);
                Render(board.boardCamera,uiCamera,canvas,frames+"/"+frame.ToString("0000")+".png",540,1200);
            }
        }

        private static void Render(Camera world,Camera ui,Canvas canvas,string path,int width,int height)
        {
            var old=RenderTexture.active;var rt=new RenderTexture(width,height,24){antiAliasing=2};var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                rt.Create();world.targetTexture=rt;world.aspect=(float)width/height;
                world.GetComponentInParent<SoloBoardView>()?.physicalDice?.Refit();world.Render();
                ui.targetTexture=rt;ui.aspect=(float)width/height;Canvas.ForceUpdateCanvases();ui.Render();
                RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally{world.targetTexture=null;ui.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}
