using UnityEngine;

namespace EscapeWay.Infrastructure
{
    [CreateAssetMenu(menuName="Escape Way/Board Presentation")]
    public sealed class BoardPresentationSettings : ScriptableObject
    {
        [Range(35,80)] public float elevation=50;
        public float baseYaw=45;
        [Range(.2f,2)] public float orbitSeconds=.8f;
        [Range(.02f,.15f)] public float frameMargin=.06f;
        public Vector3 lookAt=new Vector3(0,.3f,0);
        public Vector3 wallSize=new Vector3(1.9f,.7f,.18f);
        public float pawnHeight=1.45f, pawnWidth=1.02f;
        public bool immersiveCamera;
    }
}
