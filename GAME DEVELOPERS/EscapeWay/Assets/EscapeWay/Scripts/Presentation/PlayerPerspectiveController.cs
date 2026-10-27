using System.Collections;
using EscapeWay.Application;
using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    public sealed class PlayerPerspectiveController : MonoBehaviour
    {
        public Camera targetCamera;
        public BoardPresentationSettings settings;
        public int ViewPlayerId { get; private set; }
        public bool IsTransitioning { get; private set; }
        public float CurrentYaw { get; private set; }
        public void Configure(Camera camera, BoardPresentationSettings data)
        { targetCamera=camera; settings=data; SnapToPlayer(0); }
        public void SnapToPlayer(int player)
        {
            ViewPlayerId=player; IsTransitioning=false;
            CurrentYaw=settings.baseYaw+180*player; Apply(CurrentYaw); Refit();
        }
        private void Apply(float yaw)
        {
            float e=settings.elevation*Mathf.Deg2Rad, a=yaw*Mathf.Deg2Rad, distance=22;
            var offset=new Vector3(Mathf.Sin(a)*Mathf.Cos(e),Mathf.Sin(e),-Mathf.Cos(a)*Mathf.Cos(e))*distance;
            targetCamera.transform.position=settings.lookAt+offset; targetCamera.transform.LookAt(settings.lookAt);
            CurrentYaw=yaw;
        }
        public void Refit()
        {
            if(targetCamera==null||settings==null) return;
            // Fixed worst-case framing over the whole orbit avoids zoom pulses and clipped corners.
            float aspect=targetCamera.pixelRect.width/Mathf.Max(1,targetCamera.pixelRect.height), size=0;
            for(int angle=0;angle<360;angle+=15)
            {
                float e=settings.elevation*Mathf.Deg2Rad,a=angle*Mathf.Deg2Rad;
                var direction=new Vector3(Mathf.Sin(a)*Mathf.Cos(e),Mathf.Sin(e),-Mathf.Cos(a)*Mathf.Cos(e));
                var inverse=Quaternion.Inverse(Quaternion.LookRotation(-direction,Vector3.up));
                foreach(float x in new[]{-5.2f,5.2f}) foreach(float y in new[]{-.95f,1.95f}) foreach(float z in new[]{-5.2f,5.2f})
                {
                    var p=inverse*(new Vector3(x,y,z)-settings.lookAt);
                    size=Mathf.Max(size,Mathf.Abs(p.y),Mathf.Abs(p.x)/aspect);
                }
            }
            targetCamera.orthographicSize=size*(1+settings.frameMargin);
        }
        public IEnumerator TransitionToPlayer(int player)
        {
            IsTransitioning=true; float from=CurrentYaw, delta=Mathf.DeltaAngle(from,settings.baseYaw+180*player), time=0;
            if(Mathf.Abs(delta)>.01f)
                while(time<settings.orbitSeconds)
                {
                    if(GameSession.Instance==null||!GameSession.Instance.Paused) time+=Time.unscaledDeltaTime;
                    Apply(from+delta*Mathf.SmoothStep(0,1,Mathf.Clamp01(time/settings.orbitSeconds)));
                    yield return null;
                }
            Apply(settings.baseYaw+180*player); ViewPlayerId=player; IsTransitioning=false;
        }
    }
}
