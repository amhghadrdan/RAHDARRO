using System;
using System.IO;
using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeWay.Editor
{
    // Approval-only scene. Does not change the playable scenes, catalog or APK.
    public static class SquareViewProposal
    {
        private const string Output="Documentation/SquareViewProposal";
        public static void Capture()
        {
            Directory.CreateDirectory(Output);
            var source=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
            source.hideFlags|=HideFlags.DontUnloadUnusedAsset;
            var forward=new float[4];
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            for(int i=0;i<4;i++)
            {
                var actor=new GameObject("FacingProbe").AddComponent<RiggedPawnPresentation>();actor.Build(source,i);
                var points=actor.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s=>{
                    var mesh=new Mesh();s.BakeMesh(mesh);var result=mesh.vertices.Select(v=>s.transform.TransformPoint(v)).ToArray();UnityEngine.Object.DestroyImmediate(mesh);return result;}).ToArray();
                float low=points.Min(p=>p.y),height=points.Max(p=>p.y)-low;
                var feet=points.Where(p=>p.y<low+height*.075f).ToArray();
                forward[i]=feet.Average(p=>p.z)>=0?1:-1;
                Debug.Log("NATIVE_FORWARD "+i+" = "+forward[i]+" toeZ="+feet.Average(p=>p.z));UnityEngine.Object.DestroyImmediate(actor.gameObject);
            }
            File.WriteAllText(Output+"/FacingProbe.json","{\"nativeForwardZ\":["+string.Join(",",forward.Select(v=>v.ToString(System.Globalization.CultureInfo.InvariantCulture)))+"]}");
            foreach(var shot in new[]{"01-square-board","02-forward-step","03-side-step"})
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var catalog=UnityEngine.Object.Instantiate(source);catalog.presentation=UnityEngine.Object.Instantiate(source.presentation);catalog.presentation.baseYaw=0;catalog.presentation.elevation=40;
                var review=new GameObject("SquareApprovalOnly").AddComponent<ArtReviewPresenter>();review.catalog=catalog;review.screen=ArtReviewScreen.Match;review.animate=false;review.Build(1080,2400);
                var actors=review.GetComponentsInChildren<RiggedPawnPresentation>();
                float depth=1/Mathf.Sin(40*Mathf.Deg2Rad);
                // An explicit presentation mapping keeps the projected grid square at 40 degrees.
                // Pawn meshes retain uniform scale; only board positions and board geometry change.
                var board=new GameObject("SquareScreenBoardSpace").transform;board.SetParent(review.transform,false);
                foreach(Transform child in review.transform.Cast<Transform>().ToArray())
                    if(child.name=="SharedGameArena"||child.GetComponent<WallPresentationV4>()!=null||child.name=="HumanGoal"||child.name=="RobotGoal")child.SetParent(board,false);
                board.localScale=new Vector3(1,1,depth);
                actors[0].transform.position=new Vector3(0,.17f,-3*depth);actors[1].transform.position=new Vector3(0,.17f,3*depth);
                actors[0].transform.rotation=Quaternion.LookRotation(Vector3.forward*forward[actors[0].character]);
                actors[1].transform.rotation=Quaternion.LookRotation(Vector3.back*forward[actors[1].character]);
                if(shot=="02-forward-step") {actors[0].transform.position+=Vector3.forward*depth*.55f;actors[0].Sample("Walk",.28f);}
                if(shot=="03-side-step") {actors[0].transform.position+=Vector3.right*.55f;actors[0].transform.rotation=Quaternion.LookRotation(Vector3.right*forward[actors[0].character]);actors[0].Sample("Walk",.28f);}
                if(shot=="03-side-step")Arrow(review.transform,new Vector3(-.6f,.19f,-3.7f*depth),new Vector3(1.3f,.19f,-3.7f*depth),catalog.cyan);
                else Arrow(review.transform,new Vector3(-1,.19f,-3*depth),new Vector3(-1,.19f,-1*depth),catalog.cyan);
                Arrow(review.transform,new Vector3(1,.19f,3*depth),new Vector3(1,.19f,1*depth),catalog.gold);
                foreach(var text in review.canvas.GetComponentsInChildren<TMP_Text>())
                {
                    if(text.name=="ReviewTag")text.text="پیشنهاد نمای تازه";
                    if(text.name=="Turn")text.text="شما از پایین به بالا • ربات از بالا به پایین";
                    if(text.name=="Caption")text.text=shot=="03-side-step"?"قدم به راست • بدن رو به راست":shot=="02-forward-step"?"قدم رو به مقصد • بدن رو به مسیر":"شبکهٔ مربع در صفحه • نمای مایل 40 درجه";
                    if(text.name=="Footnote")text.text="پیش‌نمایش واقعی Unity • منتظر تأیید";
                }
                var camera=review.worldCamera;camera.transform.position=new Vector3(0,Mathf.Sin(40*Mathf.Deg2Rad),-Mathf.Cos(40*Mathf.Deg2Rad))*30;camera.transform.LookAt(Vector3.zero);
                camera.aspect=1080f/2400;camera.orthographicSize=Mathf.Max(5.6f/(camera.aspect*.93f),6.5f/.52f)*1.13f;
                camera.transform.position-=camera.transform.up*camera.orthographicSize*.04f;
                Render(review,Output+"/"+shot+".png",1080,2400);
                // Close view uses exactly the same model orientation and step pose.
                if(shot!="01-square-board")
                {
                    review.canvas.gameObject.SetActive(false);camera.orthographicSize=2.7f;camera.transform.position=actors[0].transform.position+Vector3.up*.65f-camera.transform.forward*24;
                    Render(review,Output+"/"+shot+"-detail.png",1080,1080);
                }
                UnityEngine.Object.DestroyImmediate(catalog.presentation);UnityEngine.Object.DestroyImmediate(catalog);
            }
            source.hideFlags=HideFlags.None;
            Debug.Log("SQUARE_PROPOSAL_COMPLETE");
        }
        private static void Arrow(Transform parent,Vector3 start,Vector3 end,Material material)
        {
            var line=new GameObject("DirectionArrow").AddComponent<LineRenderer>();line.transform.SetParent(parent,false);line.sharedMaterial=material;line.widthMultiplier=.055f;line.positionCount=5;
            var direction=(end-start).normalized;var side=Vector3.Cross(Vector3.up,direction)*.25f;
            line.SetPositions(new[]{start,end,end-direction*.4f+side,end,end-direction*.4f-side});
        }
        private static void Render(ArtReviewPresenter view,string path,int width,int height)
        {
            var rt=new RenderTexture(width,height,24){antiAliasing=2};rt.Create();var camera=view.worldCamera;camera.targetTexture=rt;camera.aspect=(float)width/height;camera.Render();
            if(view.canvas.gameObject.activeSelf){view.uiCamera.targetTexture=rt;view.uiCamera.aspect=(float)width/height;Canvas.ForceUpdateCanvases();view.uiCamera.Render();view.uiCamera.targetTexture=null;}
            var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());
            camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(texture);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
