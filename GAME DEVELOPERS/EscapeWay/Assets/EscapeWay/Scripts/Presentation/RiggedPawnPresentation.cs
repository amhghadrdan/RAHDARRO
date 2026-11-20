using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    // Shared skeletal visual for the approval scene and the subsequent match integration.
    public sealed class RiggedPawnPresentation : MonoBehaviour
    {
        public VisualAssetCatalog catalog;
        public int character;
        public GameObject model;
        private Animator animator;
        private SkinnedMeshRenderer[] skins;
        private Transform skeletonRoot;
        private Vector3 rootBindPosition;
        private Transform chest;
        private Vector3 chestBindPosition;
        private Transform[] poseTransforms;
        private Vector3[] bindPositions,bindScales;
        private Quaternion[] bindRotations;
        private readonly Transform[] shins=new Transform[2];
        private readonly Quaternion[] shinBindRotations=new Quaternion[2];
        // The supplied meshes point along native +Z (the toes, as well as the
        // face). Rotating the visual 180 degrees here makes every walk backward.
        public Vector3 FacingDirection => transform.forward;
        public void Face(Vector3 direction) { direction.y=0; if(direction.sqrMagnitude>.0001f)transform.rotation=Quaternion.LookRotation(direction.normalized,Vector3.up); }
        public void Build(VisualAssetCatalog assets,int index)
        {
            catalog=assets;character=index;model=Instantiate(catalog.characters[index],transform);
            model.transform.localScale *= assets.presentation.pawnHeight / 1.5f;
            Initialize();
        }
        public void Initialize()
        {
            animator=model.GetComponentInChildren<Animator>();
            if(animator!=null) { animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate; }
            skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(var skin in skins)skin.updateWhenOffscreen=true;
            poseTransforms=model.GetComponentsInChildren<Transform>(true);
            bindPositions=new Vector3[poseTransforms.Length];bindScales=new Vector3[poseTransforms.Length];bindRotations=new Quaternion[poseTransforms.Length];
            for(int i=0;i<poseTransforms.Length;i++)
            {
                var bone=poseTransforms[i];bindPositions[i]=bone.localPosition;bindScales[i]=bone.localScale;bindRotations[i]=bone.localRotation;
                if(bone.name=="Root"){skeletonRoot=bone;rootBindPosition=bone.localPosition;}
                if(bone.name=="Chest"){chest=bone;chestBindPosition=bone.localPosition;}
                int side=bone.name=="Shin_L"?0:bone.name=="Shin_R"?1:-1;
                if(side>=0){shins[side]=bone;shinBindRotations[side]=bone.localRotation;}
            }
            Sample("Idle",0);
        }
        public void Sample(string action,float normalizedTime)
        {
            if(catalog==null||model==null||poseTransforms==null)return;
            // Sampling is also used by menu overlays and frame capture. Start from
            // the imported pose so a previous action, overlay or unkeyed channel
            // cannot leak into the next sample.
            for(int i=0;i<poseTransforms.Length;i++)
            {
                poseTransforms[i].localPosition=bindPositions[i];poseTransforms[i].localRotation=bindRotations[i];poseTransforms[i].localScale=bindScales[i];
            }
            var clip=catalog.Clip(character,action);
            if(clip==null)return;
            float time=Mathf.Clamp01(normalizedTime),wave=Mathf.Sin(time*Mathf.PI*2);
            clip.SampleAnimation(animator!=null?animator.gameObject:model,time*clip.length);
            if(action=="Walk")
            {
                // Correct the shared source gait without re-exporting its FBXs:
                // the swing knees were flexed toward the toes, and the authored
                // bone-local Z "bob" is horizontal after the FBX axis conversion.
                for(int side=0;side<shins.Length;side++)
                    if(shins[side]!=null)
                    {
                        var delta=Quaternion.Inverse(shinBindRotations[side])*shins[side].localRotation;
                        shins[side].localRotation=shinBindRotations[side]*Quaternion.Inverse(delta);
                    }
            }
            // The source stores these offsets in bone-local Z. After the FBX
            // conversion that axis points along the board. Only explicit vertical
            // motion belongs to the skeleton; the match owns planar movement.
            float scale=model.transform.TransformVector(Vector3.up).magnitude;
            float lift=action=="Walk"?.018f*Mathf.Abs(wave):action=="Win"?.12f*Mathf.Pow(Mathf.Max(0,wave),2):0;
            if(skeletonRoot!=null)VerticalOffset(skeletonRoot,rootBindPosition,lift*scale);
            if(action=="Idle"&&chest!=null)VerticalOffset(chest,chestBindPosition,.004f*wave*scale);
        }
        private static void VerticalOffset(Transform bone,Vector3 bindPosition,float worldHeight)
        {
            bone.localPosition=bindPosition+bone.parent.InverseTransformVector(Vector3.up*worldHeight);
        }
        public Vector3 ThrowOrigin()
        {
            foreach(var t in model.GetComponentsInChildren<Transform>()) if(t.name=="Forearm_R") return t.position;
            return transform.position+Vector3.up*.65f;
        }
    }
}
