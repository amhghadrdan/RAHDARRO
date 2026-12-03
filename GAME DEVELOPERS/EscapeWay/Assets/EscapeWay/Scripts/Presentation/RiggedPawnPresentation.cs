using System.Collections.Generic;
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
        private Transform rightArm, head;
        private Vector3 chestBindPosition;
        private Transform[] poseTransforms;
        private Vector3[] bindPositions,bindScales;
        private Quaternion[] bindRotations;
        private readonly Transform[] shins=new Transform[2];
        private readonly Quaternion[] shinBindRotations=new Quaternion[2];
        private readonly List<UnityEngine.Object> paintAssets = new List<UnityEngine.Object>();
        private GameObject paintedModel;
        private static readonly Color[] ClothColors =
        {
            new Color(.26f,.58f,.71f), new Color(.43f,.55f,.71f), new Color(.56f,.31f,.83f), new Color(.59f,.20f,.30f)
        };
        private static readonly Color[] ArmourColors =
        {
            new Color(.98f,.66f,.19f), new Color(.50f,.63f,.83f), new Color(.36f,.20f,.62f), new Color(.94f,.65f,.26f)
        };
        private static readonly float[] HeadHeights = { .57f, .53f, .465f, .54f };
        private static readonly float[] HatHeights = { .80f, .55f, .63f, .74f };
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
                if (bone.name == "Forearm_R") rightArm = bone;
                if (bone.name == "Head") head = bone;
                int side=bone.name=="Shin_L"?0:bone.name=="Shin_R"?1:-1;
                if(side>=0){shins[side]=bone;shinBindRotations[side]=bone.localRotation;}
            }
            PawnWardrobe.Fit(this, chest, rightArm, head);
            Sample("Idle",0);
            PaintCostume();
        }
        private void PaintCostume()
        {
            if (paintedModel == model) return;
            ReleasePaint();
            paintedModel = model;
            var shader = Resources.Load<Shader>("ReferenceUI/CharacterPolish");
            if (shader == null) return;
            foreach (var renderer in skins)
            {
                var mesh = Instantiate(renderer.sharedMesh);
                paintAssets.Add(mesh);
                var vertices = mesh.vertices;
                var points = new Vector3[vertices.Length];
                var height = new Vector2(float.MaxValue, float.MinValue);
                float width = .01f;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var point = transform.InverseTransformPoint(renderer.transform.TransformPoint(vertices[i]));
                    points[i] = point;
                    height.x = Mathf.Min(height.x, point.y);
                    height.y = Mathf.Max(height.y, point.y);
                    width = Mathf.Max(width, Mathf.Abs(point.x));
                }
                var colors = new Color[points.Length];
                for (int i = 0; i < colors.Length; i++)
                    colors[i] = new Color(Mathf.InverseLerp(height.x, height.y, points[i].y), .5f + .5f * points[i].x / width, 0, 1);
                mesh.colors = colors;
                renderer.sharedMesh = mesh;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i];
                    var material = new Material(shader) { name = "Costume paint", mainTexture = original.mainTexture };
                    material.SetColor("_Cloth", ClothColors[character]);
                    material.SetColor("_Plate", ArmourColors[character]);
                    material.SetFloat("_HeadStart", HeadHeights[character]);
                    material.SetFloat("_HatStart", HatHeights[character]);
                    paintAssets.Add(material);
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
            }
        }

        private void OnDestroy() => ReleasePaint();
        private void ReleasePaint()
        {
            foreach (var asset in paintAssets)
            {
                if (UnityEngine.Application.isPlaying) Destroy(asset);
                else DestroyImmediate(asset);
            }
            paintAssets.Clear();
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
        public void ShiftWeight(float height)
        {
            if (skeletonRoot != null)
                VerticalOffset(skeletonRoot, skeletonRoot.localPosition, height);
        }
        public Vector3 ThrowOrigin()
        {
            return rightArm != null ? rightArm.TransformPoint(rightArm.InverseTransformVector(transform.forward * .12f)) :
                transform.position + Vector3.up * .65f;
        }
    }
}
