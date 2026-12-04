using EscapeWay.Application;
using EscapeWay.Infrastructure;
using Unity.Profiling;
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
        public bool Moving => ViewTransitioning || Mathf.Abs(action-desiredAction)>.001f ||
            (pan-wantedPan).sqrMagnitude>.00001f || action>.001f && (focus-wantedFocus).sqrMagnitude>.00001f;
        private bool ViewTransitioning => Mathf.Abs(viewBlend-(Overview?1:0))>.001f;
        public float ActionWeight => action;
        public bool AngledView { get; private set; }
        public float Elevation => AngledView?45f:settings.elevation;
        public float ZoomScale => Mathf.Lerp(closeZoomScale,MaxZoomScale,Mathf.SmoothStep(0,1,viewBlend));
        private BoardPresentationSettings settings;
        private float viewBlend,action,desiredAction,aspect,closeZoomScale=DefaultZoomScale;
        private static readonly ProfilerMarker Framing = new ProfilerMarker("EscapeWay.CameraFrame");
        private Vector3 pan, wantedPan, focus, wantedFocus, human;
        private bool followHuman;
        private float manualTime, fitAspect, fitElevation, fullSize;
        private Vector3 fullCenter;
        private Quaternion rotation, inverse;
        private bool Paused => GameSession.Instance!=null && GameSession.Instance.Paused;

        public void Initialize(Camera camera,BoardPresentationSettings presentation,Vector3 humanPosition)
        {
            Camera=camera;settings=presentation;aspect=camera.aspect;
            Overview=false;AngledView=false;viewBlend=action=desiredAction=0;closeZoomScale=DefaultZoomScale;
            manualTime=0;fitAspect=0;focus=wantedFocus=humanPosition;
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
        public void FocusAction(Vector3 point,float strength)
        {
            if (manualTime>0) return;
            if (action < .001f) focus=point;
            wantedFocus=point;
            desiredAction=Mathf.Clamp01(strength);
        }
        public void EndAction(){desiredAction=0;}
        public void FollowHuman(Vector3 point)
        {
            followHuman=true;
            TrackHuman(point);
            pan=wantedPan;
            if(Camera!=null)Apply();
        }
        public void TrackHuman(Vector3 point)
        {
            human=point;
            if (!followHuman) return;
            float ahead=Mathf.Min(2f,Mathf.Max(0,(4f-point.z)*.5f));
            wantedPan=Clamp(point+Vector3.forward*ahead);
        }
        public void NotifyManualControl()
        {
            manualTime=.35f;
            desiredAction=0;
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
            if(Overview||ViewTransitioning||Camera==null||Paused)return;
            var plane=new Plane(Vector3.up,new Vector3(0,.17f,0));
            var a=Camera.ScreenPointToRay(previous);var b=Camera.ScreenPointToRay(current);
            if(!plane.Raycast(a,out float da)||!plane.Raycast(b,out float db))return;
            NotifyManualControl();
            pan=wantedPan=Clamp(pan+a.GetPoint(da)-b.GetPoint(db));
            followHuman=false;
            Apply();
        }
        private static Vector3 Clamp(Vector3 p)=>new Vector3(Mathf.Clamp(p.x,-4.25f,4.25f),.7f,Mathf.Clamp(p.z,-4.25f,4.25f));
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private void LateUpdate(){if(!Paused)Advance(Time.unscaledDeltaTime);}
        public void Advance(float seconds)
        {
            if(Camera==null||Paused)return;
            manualTime=Mathf.Max(0,manualTime-seconds);
            if(!Moving)return;
            viewBlend=Mathf.MoveTowards(viewBlend,Overview?1:0,seconds*2f);
            float response=desiredAction>action?MatchPacing.CameraActionSpeed:9f;
            action=Mathf.Lerp(action,desiredAction,1-Mathf.Exp(-response*seconds));
            if(Mathf.Abs(action-desiredAction)<.001f)action=desiredAction;
            float easing=1-Mathf.Exp(-16*seconds);
            pan=Vector3.Lerp(pan,wantedPan,easing);
            focus=Vector3.Lerp(focus,wantedFocus,easing);
            Apply();
        }
        // Deterministic camera sampling for real Unity render fixtures.
        public void Sample(bool overview,Vector3 center,float actionWeight,Vector3 actionTarget)
        {
            Overview=overview;viewBlend=overview?1:0;pan=wantedPan=Clamp(center);focus=wantedFocus=actionTarget;
            action=desiredAction=Mathf.Clamp01(actionWeight);followHuman=false;Apply();
        }
        private void Apply()
        {
            using (Framing.Auto())
            {
                var region=PlayableViewport;
                if (fitAspect!=aspect || fitElevation!=Elevation) FitWholeBoard(region);
                float size=fullSize*ZoomScale;
                float pull=.23f*Mathf.SmoothStep(0,1,action);
                var closeCenter=inverse*Vector3.Lerp(pan,new Vector3(focus.x,.7f,focus.z),pull);
                if(followHuman)closeCenter=KeepForwardRouteVisible(closeCenter,inverse,size);
                var center=Vector3.Lerp(closeCenter,fullCenter,Mathf.SmoothStep(0,1,viewBlend));
                center.x-=(region.center.x-.5f)*2*size*aspect;
                center.y-=(region.center.y-.5f)*2*size;
                Camera.orthographicSize=size;
                Camera.transform.SetPositionAndRotation(rotation*new Vector3(center.x,center.y,-30),rotation);
            }
        }
        private void FitWholeBoard(Rect region)
        {
            // Pitch changes only at the angle control. All other camera operations stay straight.
            fitElevation=Elevation;
            fitAspect=aspect;
            rotation=Quaternion.Euler(fitElevation,0,0);
            inverse=Quaternion.Inverse(rotation);
            var bounds=new Bounds(inverse*new Vector3(-5.3f,-.8f,-5.3f),Vector3.zero);
            for(int x=0;x<2;x++)for(int z=0;z<2;z++)for(int h=0;h<2;h++)
                bounds.Encapsulate(inverse*new Vector3(x==0?-5.3f:5.3f,h==0?-.8f:2.4f,z==0?-5.3f:5.3f));
            fullCenter=new Vector3(bounds.center.x,bounds.center.y,0);
            fullSize=Mathf.Max(bounds.size.x/(2*aspect*region.width),bounds.size.y/(2*region.height))*1.035f;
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
