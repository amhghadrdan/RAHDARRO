using EscapeWay.Application;
using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    // Straight board view with user zoom, manual pan and forward visibility after each human step.
    public sealed class ImmersiveBoardCamera : MonoBehaviour
    {
        public const float MinZoomScale=.48f, MaxZoomScale=1f, DefaultZoomScale=.88f;
        // Also clears the raised confirmation/caption panels, not just the normal toolbar.
        public static readonly Rect PlayableRegion=new Rect(.04f,.345f,.92f,.475f);
        private static readonly Rect DesktopRegion=new Rect(.216f,.212f,.568f,.673f);
        public Rect PlayableViewport => aspect > 1.16f ? DesktopRegion : PlayableRegion;
        public Camera Camera { get; private set; }
        public bool Overview { get; private set; }
        public bool Moving => Mathf.Abs(viewBlend-(Overview?1:0))>.001f || Mathf.Abs(action-desiredAction)>.001f;
        public float ActionWeight => action;
        public bool AngledView { get; private set; }
        public float Elevation => AngledView?45f:settings.elevation;
        public float ZoomScale => Mathf.Lerp(closeZoomScale,MaxZoomScale,Mathf.SmoothStep(0,1,viewBlend));
        private BoardPresentationSettings settings;
        private float viewBlend,action,desiredAction,aspect,closeZoomScale=DefaultZoomScale;
        private Vector3 pan,focus,human;
        private bool followHuman;
        private bool Paused => GameSession.Instance!=null && GameSession.Instance.Paused;

        public void Initialize(Camera camera,BoardPresentationSettings presentation,Vector3 humanPosition)
        {
            Camera=camera;settings=presentation;aspect=camera.aspect;
            Overview=false;AngledView=false;viewBlend=action=desiredAction=0;closeZoomScale=DefaultZoomScale;
            FollowHuman(humanPosition);
        }
        public void Refit(float value)
        {
            if(!Finite(value)||value<=0)return;
            aspect=value;if(Camera!=null){Camera.aspect=value;Apply();}
        }
        public void SetOverview(bool value){Overview=value;desiredAction=0;}
        public void SetAngledView(bool value)
        {
            if(Camera==null||Paused)return;
            AngledView=value;Apply();
        }
        public void FocusAction(Vector3 point,float strength){focus=point;desiredAction=Mathf.Clamp01(strength);}
        public void EndAction(){desiredAction=0;}
        public void FollowHuman(Vector3 point)
        {
            human=point;followHuman=true;
            float ahead=Mathf.Min(2f,Mathf.Max(0,(4f-point.z)*.5f));
            pan=Clamp(point+Vector3.forward*ahead);
            if(Camera!=null)Apply();
        }
        public bool ZoomBy(float scaleFactor)
        {
            return Finite(scaleFactor)&&scaleFactor>0 && SetZoomScale(ZoomScale*scaleFactor);
        }
        public bool SetZoomScale(float value)
        {
            if(Camera==null||Paused||!Finite(value))return false;
            float next=Mathf.Clamp(value,MinZoomScale,MaxZoomScale);
            bool changed=Mathf.Abs(next-ZoomScale)>.00001f;
            if(next>=MaxZoomScale){Overview=true;viewBlend=1;}
            else {closeZoomScale=next;Overview=false;viewBlend=0;}
            Apply();return changed;
        }
        public bool ContainsPlayablePoint(Vector2 screen)
        {
            if(Camera==null||!Camera.pixelRect.Contains(screen))return false;
            return PlayableViewport.Contains(Camera.ScreenToViewportPoint(screen));
        }
        public void Pan(Vector2 previous,Vector2 current)
        {
            if(Overview||Moving||Camera==null||Paused)return;
            var plane=new Plane(Vector3.up,new Vector3(0,.17f,0));
            var a=Camera.ScreenPointToRay(previous);var b=Camera.ScreenPointToRay(current);
            if(!plane.Raycast(a,out float da)||!plane.Raycast(b,out float db))return;
            pan=Clamp(pan+a.GetPoint(da)-b.GetPoint(db));followHuman=false;Apply();
        }
        private static Vector3 Clamp(Vector3 p)=>new Vector3(Mathf.Clamp(p.x,-4.25f,4.25f),.7f,Mathf.Clamp(p.z,-4.25f,4.25f));
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private void LateUpdate(){if(!Paused)Advance(Time.unscaledDeltaTime);}
        public void Advance(float seconds)
        {
            if(Camera==null||!Moving)return;
            viewBlend=Mathf.MoveTowards(viewBlend,Overview?1:0,seconds*2f);
            action=Mathf.MoveTowards(action,desiredAction,seconds*MatchPacing.CameraActionSpeed);
            Apply();
        }
        // Deterministic camera sampling for real Unity render fixtures.
        public void Sample(bool overview,Vector3 center,float actionWeight,Vector3 actionTarget)
        {
            Overview=overview;viewBlend=overview?1:0;pan=Clamp(center);focus=actionTarget;
            action=desiredAction=Mathf.Clamp01(actionWeight);followHuman=false;Apply();
        }
        private void Apply()
        {
            // Only the angle control changes pitch; actions, pan and zoom keep the selected angle and zero yaw.
            var rotation=Quaternion.Euler(Elevation,0,0);
            var inverse=Quaternion.Inverse(rotation);
            float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue;
            for(int xi=0;xi<2;xi++)for(int zi=0;zi<2;zi++)for(int hi=0;hi<2;hi++) {
                var p=inverse*new Vector3(xi==0?-5.3f:5.3f,hi==0?-.8f:2.4f,zi==0?-5.3f:5.3f);
                minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minY=Mathf.Min(minY,p.y);maxY=Mathf.Max(maxY,p.y);
            }
            var region = PlayableViewport;
            float overviewSize=Mathf.Max((maxX-minX)/(2*aspect*region.width),(maxY-minY)/(2*region.height))*1.035f;
            float size=overviewSize*ZoomScale;
            var closeCenter=inverse*Vector3.Lerp(pan,new Vector3(focus.x,.7f,focus.z),action*.35f);
            if(followHuman)closeCenter=KeepForwardRouteVisible(closeCenter,inverse,size);
            var center=Vector3.Lerp(closeCenter,new Vector3((minX+maxX)*.5f,(minY+maxY)*.5f,0),Mathf.SmoothStep(0,1,viewBlend));
            center.x-=(region.center.x-.5f)*2*size*aspect;
            center.y-=(region.center.y-.5f)*2*size;
            Camera.orthographicSize=size;
            Camera.transform.SetPositionAndRotation(rotation*new Vector3(center.x,center.y,-30),rotation);
        }
        private Vector3 KeepForwardRouteVisible(Vector3 center,Quaternion inverse,float size)
        {
            // Fit the pawn, adjacent cells and three rows ahead inside the board area, rather than under HUD panels.
            var bounds=new Bounds();bool first=true;
            float rear=Mathf.Max(-4.4f,human.z-1.2f),front=Mathf.Min(4.4f,human.z+3.2f);
            for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++) {
                var p=inverse*new Vector3(human.x+(x==0?-1.1f:1.1f),human.y+(y==0?0:settings.pawnHeight+.15f),z==0?rear:front);
                if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
            }
            var region = PlayableViewport;
            float halfWidth=size*aspect*region.width-.12f,halfHeight=size*region.height-.12f;
            center.x=Fit(center.x,bounds.min.x,bounds.max.x,halfWidth);
            center.y=Fit(center.y,bounds.min.y,bounds.max.y,halfHeight);
            return center;
        }
        private static float Fit(float center,float min,float max,float halfExtent)
        {
            float low=max-halfExtent,high=min+halfExtent;
            return low<=high?Mathf.Clamp(center,low,high):(min+max)*.5f;
        }
    }
}
