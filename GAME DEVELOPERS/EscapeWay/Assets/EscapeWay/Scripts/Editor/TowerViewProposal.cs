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
    public static class TowerViewProposal
    {
        private const string Output="Documentation/TowerAlignedProposal25x45";
        public static void Capture()
        {
            Directory.CreateDirectory(Output);
            var source=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
            source.hideFlags|=HideFlags.DontUnloadUnusedAsset;
            var tower=TowerProposalAssets.Generate(source);tower.hideFlags|=HideFlags.DontUnloadUnusedAsset;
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
            foreach(var shot in new[]{"01-tower-match","02-tower-detail"})
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var catalog=UnityEngine.Object.Instantiate(source);catalog.presentation=UnityEngine.Object.Instantiate(source.presentation);catalog.presentation.baseYaw=25;catalog.presentation.elevation=45;catalog.arena=tower;
                var review=new GameObject("SquareApprovalOnly").AddComponent<ArtReviewPresenter>();review.catalog=catalog;review.screen=ArtReviewScreen.Match;review.animate=false;review.Build(1080,2400);
                var actors=review.GetComponentsInChildren<RiggedPawnPresentation>();
                float depth=1;
                // Preserve the square arena geometry for the requested natural oblique view.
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
                    if(text.name=="ReviewTag")text.text="Integrated tower proposal";
                    if(text.name=="Turn")text.text="You start at the bottom • Bot starts at the top";
                    if(text.name=="Caption")text.text=shot=="03-side-step"?"Step right • Face right":shot=="02-forward-step"?"Step toward the goal • Face forward":"Aligned tower • 25° yaw / 45° elevation";
                    if(text.name=="Footnote")text.text="Unity preview • Awaiting approval";
                }
                var camera=review.worldCamera;float elevation=45*Mathf.Deg2Rad,yaw=25*Mathf.Deg2Rad;
                var focus=new Vector3(0,-1.8f,0);camera.transform.position=focus+new Vector3(Mathf.Sin(yaw)*Mathf.Cos(elevation),Mathf.Sin(elevation),-Mathf.Cos(yaw)*Mathf.Cos(elevation))*30;camera.transform.LookAt(focus);
                camera.aspect=1080f/2400;float ex=0,ey=0;var inverse=Quaternion.Inverse(camera.transform.rotation);
                foreach(float x in new[]{-5.35f,5.35f})foreach(float y in new[]{-5.0f,1.85f})foreach(float z in new[]{-5.35f,5.35f})
                {var p=inverse*(new Vector3(x,y,z)-focus);ex=Mathf.Max(ex,Mathf.Abs(p.x));ey=Mathf.Max(ey,Mathf.Abs(p.y));}
                camera.orthographicSize=Mathf.Max(ex/(camera.aspect*.91f),ey/.43f)*1.025f;
                camera.transform.position-=camera.transform.up*camera.orthographicSize*.04f;
                float alignmentError=0;
                foreach(float cx in new[]{-5.25f,5.25f})foreach(float cz in new[]{-5.25f,5.25f})
                {
                    var upper=camera.WorldToViewportPoint(new Vector3(cx,.28f,cz));var lower=camera.WorldToViewportPoint(new Vector3(cx,-4.89f,cz));
                    alignmentError=Mathf.Max(alignmentError,Mathf.Abs(upper.x-lower.x)*1080);
                }
                if(alignmentError>.01f)throw new Exception("Tower corners not aligned: "+alignmentError);
                File.WriteAllText(Output+"/Alignment.json","{\"topOuterHalfSize\":5.25,\"wallOuterHalfSize\":5.25,\"cameraYaw\":25,\"cameraElevation\":45,\"maxCornerHorizontalErrorPixels\":"+alignmentError.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");
                Render(review,Output+"/"+shot+".png",1080,2400);
                if(shot=="02-tower-detail")
                {
                    review.canvas.gameObject.SetActive(false);camera.aspect=1;camera.orthographicSize=8.7f;
                    camera.transform.position=focus-camera.transform.forward*30;
                    Render(review,Output+"/02-tower-detail.png",1080,1080);
                }
                UnityEngine.Object.DestroyImmediate(catalog.presentation);UnityEngine.Object.DestroyImmediate(catalog);
            }
            tower.hideFlags=HideFlags.None;source.hideFlags=HideFlags.None;
            Debug.Log("TOWER_PROPOSAL_COMPLETE");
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
