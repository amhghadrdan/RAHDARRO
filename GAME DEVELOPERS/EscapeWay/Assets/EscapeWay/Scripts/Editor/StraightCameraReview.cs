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
    public static class StraightCameraReview
    {
        private const string Output="Documentation/CameraZoom043";
        [Serializable] private sealed class Shot
        { public string file;public int width,height,row,humanScore,robotScore;public float zoom,yaw,elevation,pawnTop,forwardCell; }
        [Serializable] private sealed class Report { public List<Shot> shots=new List<Shot>(); }
        public static void Capture()
        {
            Directory.CreateDirectory(Output);var report=new Report();
            foreach(int height in new[]{1920,2400}) {
                CaptureOne(report,height,0,ImmersiveBoardCamera.DefaultZoomScale,"start");
                CaptureOne(report,height,6,ImmersiveBoardCamera.MinZoomScale,"forward-zoom-in");
                CaptureOne(report,height,6,ImmersiveBoardCamera.MaxZoomScale,"overview");
            }
            File.WriteAllText(Output+"/Preview.json",JsonUtility.ToJson(report,true));
            Debug.Log("ESCAPE_STRAIGHT_CAMERA_PREVIEWS_COMPLETE");
        }
        public static void CaptureAngleScores()
        {
            const string output="Documentation/AngleScores044";
            Directory.CreateDirectory(output);var report=new Report();
            foreach(int height in new[]{1920,2400}) {
                CaptureOne(report,height,2,ImmersiveBoardCamera.DefaultZoomScale,"angle-78",false,output);
                CaptureOne(report,height,2,ImmersiveBoardCamera.DefaultZoomScale,"angle-45",true,output);
                CaptureOne(report,height,2,ImmersiveBoardCamera.MaxZoomScale,"overview-45",true,output);
            }
            File.WriteAllText(output+"/Preview.json",JsonUtility.ToJson(report,true));
            Debug.Log("ESCAPE_ANGLE_SCORE_PREVIEWS_COMPLETE");
        }
        private static void CaptureOne(Report report,int height,int row,float scale,string label,bool angled=false,string output=Output)
        {
            const int width=1080;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var catalog=AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/EscapeWay/Settings/GameCatalog.asset");
            var state=new MatchEngine(catalog.balance.CreateConfig(MatchMode.Arcade)).State;
            state.players[0].position=new Cell(4,row);state.phase=MatchPhase.Acting;state.handoverPending=false;state.stepsLeft=1;state.die1=4;state.die2=5;
            if(output!=Output){state.players[0].secondsLeft=83.2;state.players[1].secondsLeft=104.6;}
            var board=new GameObject("StraightReviewBoard").AddComponent<SoloBoardView>();board.Build(catalog.visuals,state);board.Refit(width,height,new Rect(0,0,width,height));
            board.cameraRig.SetAngledView(angled);board.cameraRig.SetZoomScale(scale);board.cameraRig.FollowHuman(board.pawns[0].transform.position);board.LegalMoves(state);
            var hud=new GameObject("StraightReviewHUD").AddComponent<SoloMatchPresenter>();hud.catalog=catalog;hud.board=board;hud.BuildLayout(state);
            var canvas=hud.GetComponentInChildren<Canvas>();
            var ui=new GameObject("ReviewUICamera").AddComponent<Camera>();ui.orthographic=true;ui.transform.position=new Vector3(0,0,-50);
            ui.cullingMask=1<<31;ui.clearFlags=CameraClearFlags.Depth;ui.depth=10;ui.nearClipPlane=.1f;ui.farClipPlane=10;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=ui;canvas.planeDistance=1;
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            foreach(var b in canvas.GetComponentsInChildren<Button>())b.interactable=true;
            string name=label+"-"+height+".png";
            var old=RenderTexture.active;var rt=new RenderTexture(width,height,24){antiAliasing=2};var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try {
                rt.Create();board.boardCamera.targetTexture=rt;board.boardCamera.aspect=(float)width/height;board.physicalDice.Refit();board.boardCamera.Render();
                ui.targetTexture=rt;ui.aspect=(float)width/height;Canvas.ForceUpdateCanvases();ui.Render();
                RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(output+"/"+name,image.EncodeToPNG());
                float top=float.NegativeInfinity;
                foreach(var skin in board.pawns[0].model.GetComponentsInChildren<SkinnedMeshRenderer>())top=Mathf.Max(top,board.boardCamera.WorldToViewportPoint(skin.bounds.max).y);
                float ahead=board.boardCamera.WorldToViewportPoint(SoloBoardView.Position(new Cell(4,Mathf.Min(8,row+1)))).y;
                report.shots.Add(new Shot {file=name,width=width,height=height,row=row,humanScore=MatchScoring.Current(state,0),robotScore=MatchScoring.Current(state,1),zoom=board.cameraRig.ZoomScale,yaw=board.boardCamera.transform.eulerAngles.y,elevation=board.boardCamera.transform.eulerAngles.x,pawnTop=top,forwardCell=ahead});
            } finally {
                board.boardCamera.targetTexture=null;ui.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
