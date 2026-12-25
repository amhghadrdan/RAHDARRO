using EscapeWay.Infrastructure;
using UnityEngine;

namespace EscapeWay.Presentation
{
    // One instance of the rig is shared by the board, live previews and portrait capture.
    public sealed class RiggedPawnPresentation : MonoBehaviour
    {
        public VisualAssetCatalog catalog;
        public int character;
        public GameObject model;
        public Vector3 FacingDirection => transform.forward;

        private GameObject initializedModel;
        private Animator animator;
        private Transform skeletonRoot, chest, head;
        private Transform leftArm, rightArm, leftForearm, rightForearm, throwGrip;
        private Vector3 rootBindPosition, chestBindPosition;
        private Transform[] poseTransforms;
        private Vector3[] bindPositions, bindScales;
        private Quaternion[] bindRotations;
        private readonly Transform[] shins = new Transform[2];
        private readonly Quaternion[] shinBindRotations = new Quaternion[2];
        private readonly Transform[] feet = new Transform[2];
        private readonly Vector3[] footBindPositions = new Vector3[2];
        private PawnWardrobe.Mantle mantle;

        public void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .0001f)
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        public void Build(VisualAssetCatalog assets, int index)
        {
            catalog = assets;
            character = index;
            model = Instantiate(catalog.characters[index], transform);
            model.transform.localScale *= assets.presentation.pawnHeight / 1.5f;
            Initialize();
        }

        private void ApplyCostume(Texture2D texture)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (material == null || !material.HasProperty("_PackedSurface") || material.GetFloat("_PackedSurface") < .5f) continue;
                    renderer.GetPropertyBlock(block, i);
                    block.SetTexture("_MainTex", texture);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        public void Initialize()
        {
            if (model == null) return;
            if (initializedModel == model)
            {
                Sample("Idle", 0);
                return;
            }

            initializedModel = model;
            if (catalog != null && catalog.costumeOverrides != null && character >= 0 &&
                character < catalog.costumeOverrides.Length && catalog.costumeOverrides[character] != null)
                ApplyCostume(catalog.costumeOverrides[character]);
            animator = model.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                skin.updateWhenOffscreen = true;

            poseTransforms = model.GetComponentsInChildren<Transform>(true);
            bindPositions = new Vector3[poseTransforms.Length];
            bindScales = new Vector3[poseTransforms.Length];
            bindRotations = new Quaternion[poseTransforms.Length];
            for (int i = 0; i < poseTransforms.Length; i++)
            {
                var bone = poseTransforms[i];
                bindPositions[i] = bone.localPosition;
                bindScales[i] = bone.localScale;
                bindRotations[i] = bone.localRotation;
                switch (bone.name)
                {
                    case "Root": skeletonRoot = bone; rootBindPosition = bone.localPosition; break;
                    case "Chest": chest = bone; chestBindPosition = bone.localPosition; break;
                    case "Head": head = bone; break;
                    case "UpperArm_L": leftArm = bone; break;
                    case "UpperArm_R": rightArm = bone; break;
                    case "Forearm_L": leftForearm = bone; break;
                    case "Forearm_R": rightForearm = bone; break;
                    case "Shin_L": shins[0] = bone; shinBindRotations[0] = bone.localRotation; break;
                    case "Shin_R": shins[1] = bone; shinBindRotations[1] = bone.localRotation; break;
                    case "Foot_L": feet[0] = bone; footBindPositions[0] = transform.InverseTransformPoint(bone.position); break;
                    case "Foot_R": feet[1] = bone; footBindPositions[1] = transform.InverseTransformPoint(bone.position); break;
                }
            }

            throwGrip = PawnWardrobe.Wrist(this, rightForearm, "ThrowGrip");
            mantle = PawnWardrobe.Fit(this, chest, leftForearm, rightForearm);
            Sample("Idle", 0);
        }

        public void Sample(string action, float normalizedTime)
        {
            if (catalog == null || model == null || poseTransforms == null) return;
            // Each sample starts from the same pose, including when a clip leaves channels unkeyed.
            for (int i = 0; i < poseTransforms.Length; i++)
            {
                poseTransforms[i].SetLocalPositionAndRotation(bindPositions[i], bindRotations[i]);
                poseTransforms[i].localScale = bindScales[i];
            }

            float time = Mathf.Clamp01(normalizedTime);
            var clip = catalog.Clip(character, action);
            if (clip == null)
            {
                mantle?.Sample(0, 0);
                return;
            }
            clip.SampleAnimation(animator != null ? animator.gameObject : model, time * clip.length);

            float wave = Mathf.Sin(time * Mathf.PI * 2);
            float scale = model.transform.TransformVector(Vector3.up).magnitude;
            // The authored root offset is bone-local Z. Match movement owns board-plane translation.
            if (skeletonRoot != null)
                VerticalOffset(skeletonRoot, rootBindPosition, action == "Win" ? .12f * Mathf.Pow(Mathf.Max(0, wave), 2) * scale : 0);

            switch (action)
            {
                case "Idle":
                    if (chest != null) VerticalOffset(chest, chestBindPosition, .004f * wave * scale);
                    Bend(head, new Vector3(-1.6f, .8f, -.8f) * wave);
                    mantle?.Sample(1.7f * wave, Mathf.Sin((time - .11f) * Mathf.PI * 2) * 1.5f);
                    break;
                case "Walk":
                    GroundedStride(wave);
                    float trail = Mathf.Sin((time - .11f) * Mathf.PI * 2);
                    mantle?.Sample(7.5f + 2.7f * trail, 4.5f * wave);
                    break;
                case "Interact":
                    float reach = Window(time, .06f, .46f, .61f, 1);
                    Bend(rightForearm, new Vector3(-9, 0, 3) * reach);
                    Bend(head, new Vector3(8, 0, 0) * reach);
                    mantle?.Sample(6 * reach, -3 * reach);
                    break;
                case "Throw":
                    float release = Window(time, .29f, .46f, .56f, .94f);
                    Bend(rightArm, new Vector3(-16, 8, 0) * release);
                    Bend(rightForearm, new Vector3(-12, 0, -6) * release);
                    mantle?.Sample(10 * Window(time, .34f, .54f, .56f, 1), -5 * release);
                    break;
                case "Win":
                    float cheer = Ease(time, .09f, .36f) * (1 - .30f * Ease(time, .58f, 1));
                    Bend(rightArm, new Vector3(-52, 4, -10) * cheer);
                    Bend(rightForearm, new Vector3(-27, 0, -8) * cheer);
                    Bend(leftArm, new Vector3(-15, -4, 9) * cheer);
                    Bend(head, new Vector3(-12, 5, -4) * cheer);
                    mantle?.Sample(8 * Window(time, .08f, .28f, .39f, .76f), 3 * cheer);
                    break;
                case "Lose":
                    float bow = Ease(time, .07f, .40f);
                    Bend(chest, new Vector3(7, 0, 0) * bow);
                    Bend(head, new Vector3(-16, -7, 6) * bow);
                    Bend(leftArm, new Vector3(6, 0, 2) * bow);
                    mantle?.Sample(7 * Window(time, .06f, .24f, .43f, .81f), -3 * bow);
                    break;
                default:
                    mantle?.Sample(0, 0);
                    break;
            }
        }

        private void GroundedStride(float wave)
        {
            float lowest = float.PositiveInfinity;
            for (int side = 0; side < shins.Length; side++)
            {
                if (shins[side] != null)
                {
                    // Reverse the imported swing flex so the knees flex toward the heel.
                    var delta = Quaternion.Inverse(shinBindRotations[side]) * shins[side].localRotation;
                    shins[side].localRotation = shinBindRotations[side] * Quaternion.Inverse(delta);
                }

                var foot = feet[side];
                if (foot == null) continue;
                float lift = foot.position.y - transform.TransformPoint(footBindPositions[side]).y;
                lowest = Mathf.Min(lowest, lift);
                float swing = Mathf.Max(0, side == 0 ? wave : -wave);
                Bend(foot, new Vector3(7.5f * swing, 0, 0));
            }
            if (skeletonRoot != null && lowest < 0)
                VerticalOffset(skeletonRoot, rootBindPosition, -lowest);
        }

        internal void Bend(Transform bone, Vector3 angles)
        {
            if (bone == null) return;
            var basis = Quaternion.Inverse(bone.parent.rotation) * transform.rotation;
            bone.localRotation = basis * Quaternion.Euler(angles) * Quaternion.Inverse(basis) * bone.localRotation;
        }

        private static float Ease(float time, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

        private static float Window(float time, float start, float peak, float hold, float end) =>
            Ease(time, start, peak) * (1 - Ease(time, hold, end));

        private static void VerticalOffset(Transform bone, Vector3 bindPosition, float worldHeight)
        {
            bone.localPosition = bindPosition + bone.parent.InverseTransformVector(Vector3.up * worldHeight);
        }

        public void ShiftWeight(float height)
        {
            if (skeletonRoot != null) VerticalOffset(skeletonRoot, skeletonRoot.localPosition, height);
        }

        public Vector3 ThrowOrigin() =>
            throwGrip != null ? throwGrip.position : transform.position + Vector3.up * .65f;
    }
}
