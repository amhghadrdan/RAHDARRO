using System;
using System.Collections.Generic;
using EscapeWay.Infrastructure;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(RawImage))]
    public sealed class MenuCharacter : MonoBehaviour
    {
        private const float SelectionDuration = .94f;
        private const float CardFrameInterval = 1f / 12;
        private static readonly Quaternion ViewRotation = Quaternion.Euler(10, 0, 0);
        private static readonly Quaternion InverseView = Quaternion.Inverse(ViewRotation);
        private static readonly ProfilerMarker RenderMarker = new ProfilerMarker("EscapeWay.MenuCharacter.Render");
        private static readonly Dictionary<(VisualAssetCatalog, int, string, bool), Framing> Frames =
            new Dictionary<(VisualAssetCatalog, int, string, bool), Framing>();
        private static readonly Color[] SelectionTints =
        {
            new Color(1f, .73f, .38f), new Color(.50f, .86f, 1f),
            new Color(.65f, .68f, 1f), new Color(1f, .63f, .31f)
        };
        private static Material portraitSurface;
        private static Material plinthSurface;
        private static Mesh plinthMesh;
        private static int stageCount;
        private static int surfaceUsers;

        public VisualAssetCatalog visuals;
        [Range(0, 3)] public int character;
        public string pose = "Idle";
        public RiggedPawnPresentation Actor => subject?.Pawn;
        public int RenderedCharacter => Actor == null ? -1 : Actor.character;

        private readonly Performer[] cast = new Performer[4];
        private readonly List<Vector3> bakedVertices = new List<Vector3>();
        private Performer subject;
        private GameObject stage;
        private Camera camera;
        private Light key;
        private Light rim;
        private Light cue;
        private Light[] directionalLights = Array.Empty<Light>();
        private int[] lightMasks = Array.Empty<int>();
        private MeshRenderer plinth;
        private MaterialPropertyBlock plinthProperties;
        private RenderTexture texture;
        private RawImage image;
        private Canvas canvas;
        private Framing frame;
        private int stageLayer;
        private bool review;
        private bool platform;
        private bool castCard;
        private bool retainCast;
        private bool focused = true;
        private bool dirty;
        private bool holding;
        private bool usesStageSurfaces;
        private float openingOffset;
        private float elapsed;
        private float selectedAt = float.NegativeInfinity;
        private float nextRender;

        private float Duration => pose == "Idle" ? 2.8f : pose == "Walk" ? .9f : 1.1f;
        private bool Loops => pose == "Idle" || pose == "Walk";
        private float PawnHeight => visuals.presentation.pawnHeight;

        public void Configure(VisualAssetCatalog catalog, int index, string action)
        {
            index = Mathf.Clamp(index, 0, cast.Length - 1);
            bool catalogChanged = visuals != catalog;
            bool changed = catalogChanged || character != index || pose != action;
            if (catalogChanged) DisposeStage();
            visuals = catalog;
            character = index;
            pose = action;
            if (!UnityEngine.Application.isPlaying && !review)
            {
                var portrait = catalog == null ? null : catalog.characterPortraits[index];
                Image.texture = portrait != null ? portrait.texture : null;
                Image.raycastTarget = false;
                return;
            }
            if (isActiveAndEnabled && catalog != null && (subject == null || changed)) PrepareSubject();
        }

        public void SetPresentation(bool showPlatform, float startSeconds = 0f)
        {
            bool geometryChanged = platform != showPlatform;
            platform = showPlatform;
            openingOffset = Mathf.Clamp(startSeconds, 0, Duration);
            elapsed = openingOffset;
            holding = false;
            dirty = true;
            if (subject == null) return;
            if (geometryChanged) PrepareFrame();
            SetLights();
            SamplePose(elapsed);
        }

        internal void SetPickerPresentation(bool primaryStage)
        {
            castCard = !primaryStage;
            retainCast = primaryStage;
            focused = primaryStage;
            SetPresentation(true);
        }

        internal void SetFocused(bool value)
        {
            if (focused == value) return;
            focused = value;
            dirty = true;
            SetLights();
        }

        public void ReactToSelection()
        {
            selectedAt = elapsed;
            dirty = true;
        }

        public void RenderForReview(float seconds = .3f)
        {
            review = true;
            if (subject == null && visuals != null) PrepareSubject();
            Draw(seconds);
        }

        private RawImage Image => image != null ? image : image = GetComponent<RawImage>();

        private void OnEnable()
        {
            if ((UnityEngine.Application.isPlaying || review) && visuals != null) PrepareSubject();
        }

        private void PrepareSubject()
        {
            if (stage == null) CreateStage();
            if (subject != null && subject.Pawn.character != character)
            {
                subject.Pawn.gameObject.SetActive(false);
                if (!retainCast)
                {
                    DisposeObject(subject.Pawn.gameObject);
                    cast[subject.Pawn.character] = null;
                }
            }
            if (cast[character] == null) cast[character] = CreatePerformer();
            subject = cast[character];
            subject.Pawn.gameObject.SetActive(true);
            elapsed = openingOffset;
            selectedAt = float.NegativeInfinity;
            holding = false;
            dirty = true;
            if (camera != null)
            {
                PrepareFrame();
                SetLights();
            }
            SamplePose(elapsed);
        }

        private void CreateStage()
        {
            Image.raycastTarget = false;
            canvas = GetComponentInParent<Canvas>();
            int slot = ++stageCount;
            stageLayer = 24 + slot % 6;
            stage = new GameObject("SelectedCharacterStage_" + character);
            stage.transform.position = new Vector3(1000 + slot % 48 * 12, 1000, 1000 + slot / 48 * 12);
            if (!UnityEngine.Application.isPlaying) stage.hideFlags = HideFlags.HideAndDontSave;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;

            camera = new GameObject("CharacterCamera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.transform.rotation = ViewRotation;
            camera.orthographic = true;
            camera.cullingMask = 1 << stageLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.nearClipPlane = .03f;
            camera.farClipPlane = 12;
            camera.renderingPath = RenderingPath.Forward;
            camera.useOcclusionCulling = false;
            camera.enabled = false;

            key = StageLight("CharacterKey", LightType.Directional, new Vector3(-1.5f, 2.25f, -2.35f));
            rim = StageLight("CharacterRim", LightType.Directional, new Vector3(1.60f, 1.65f, 1.45f));
            cue = StageLight("SelectionCue", LightType.Point, Vector3.zero);
            cue.range = 1.05f;
            cue.enabled = false;
            var lights = new List<Light>();
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional && !light.transform.IsChildOf(stage.transform) &&
                    (light.cullingMask & camera.cullingMask) != 0)
                    lights.Add(light);
            directionalLights = lights.ToArray();
            lightMasks = new int[directionalLights.Length];
            AcquireStageSurfaces();
        }

        private Light StageLight(string name, LightType type, Vector3 location)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(stage.transform, false);
            light.transform.localPosition = location;
            light.transform.localRotation = Quaternion.LookRotation(Vector3.up * .86f - location);
            light.type = type;
            light.range = 6;
            light.cullingMask = 1 << stageLayer;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        private Performer CreatePerformer()
        {
            var pawn = new GameObject("UserCharacter_" + character).AddComponent<RiggedPawnPresentation>();
            pawn.transform.SetParent(stage.transform, false);
            pawn.Build(visuals, character);
            foreach (var node in pawn.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = stageLayer;
            var performer = new Performer(pawn);
            foreach (var renderer in performer.Renderers)
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = false;
            }
            return performer;
        }

        private void PrepareFrame()
        {
            var cacheKey = (visuals, character, pose, platform);
            if (review || !Frames.TryGetValue(cacheKey, out frame))
            {
                frame = MeasureFrame();
                if (!review) Frames[cacheKey] = frame;
            }
            if (platform) PlacePlinth();
            else if (plinth != null) plinth.gameObject.SetActive(false);
        }

        private Framing MeasureFrame()
        {
            var mesh = new Mesh();
            var bounds = new Bounds(Vector3.up * PawnHeight * .5f, Vector3.zero);
            float floor = float.MaxValue;
            bool hasPoints = false;
            try
            {
                subject.Pawn.Face(new Vector3(.255f, 0, -1));
                subject.Pawn.Sample("Idle", 0);
                foreach (var skin in subject.Skins)
                {
                    skin.BakeMesh(mesh, true);
                    mesh.GetVertices(bakedVertices);
                    foreach (var vertex in bakedVertices)
                        floor = Mathf.Min(floor, skin.transform.TransformPoint(vertex).y - stage.transform.position.y);
                }
                int intervals = pose == "Idle" ? 4 : 12;
                for (int step = 0; step <= intervals; step++)
                {
                    SamplePose(step / (float)intervals * Duration, float.NegativeInfinity);
                    AccumulateBounds(mesh, ref bounds, ref hasPoints);
                }
                if (platform && pose == "Idle")
                {
                    for (int step = 1; step <= 6; step++)
                    {
                        float time = step * SelectionDuration / 7f;
                        SamplePose(time, 0);
                        AccumulateBounds(mesh, ref bounds, ref hasPoints);
                    }
                }
            }
            finally
            {
                DisposeObject(mesh);
                bakedVertices.Clear();
            }
            if (!hasPoints) bounds = new Bounds(Vector3.up * PawnHeight * .5f, Vector3.one * PawnHeight);
            return new Framing(bounds, floor == float.MaxValue ? 0 : floor);
        }

        private void AccumulateBounds(Mesh mesh, ref Bounds bounds, ref bool hasPoints)
        {
            foreach (var skin in subject.Skins)
            {
                skin.BakeMesh(mesh, true);
                mesh.GetVertices(bakedVertices);
                foreach (var vertex in bakedVertices)
                {
                    var point = InverseView * (skin.transform.TransformPoint(vertex) - stage.transform.position);
                    if (!hasPoints)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        hasPoints = true;
                    }
                    else bounds.Encapsulate(point);
                }
            }
            foreach (var renderer in subject.Renderers)
                if (!(renderer is SkinnedMeshRenderer)) AddWorldBounds(ref bounds, renderer.bounds);
        }

        private void AddWorldBounds(ref Bounds bounds, Bounds worldBounds)
        {
            var mid = worldBounds.center - stage.transform.position;
            var size = worldBounds.extents;
            for (int axis = 0; axis < 8; axis++)
            {
                var corner = new Vector3((axis & 1) == 0 ? -size.x : size.x,
                    (axis & 2) == 0 ? -size.y : size.y, (axis & 4) == 0 ? -size.z : size.z);
                bounds.Encapsulate(InverseView * (mid + corner));
            }
        }

        private void PlacePlinth()
        {
            if (plinthSurface == null) return;
            if (plinth == null)
            {
                var platformObject = new GameObject("CharacterPlinth", typeof(MeshFilter), typeof(MeshRenderer));
                platformObject.layer = stageLayer;
                platformObject.transform.SetParent(stage.transform, false);
                platformObject.GetComponent<MeshFilter>().sharedMesh = plinthMesh;
                plinth = platformObject.GetComponent<MeshRenderer>();
                plinth.sharedMaterial = plinthSurface;
                plinth.shadowCastingMode = ShadowCastingMode.Off;
                plinth.receiveShadows = true;
                plinthProperties = new MaterialPropertyBlock();
            }
            plinth.transform.localPosition = Vector3.up * (frame.Floor - .008f);
            plinth.transform.localScale = new Vector3(.62f, .55f, .55f) * PawnHeight;
            plinth.gameObject.SetActive(true);
        }

        private void SetLights()
        {
            if (key == null) return;
            var tint = SelectionTints[character];
            key.color = new Color(1, .9f, .76f);
            rim.color = tint;
            key.intensity = focused ? 1.35f : 1.01f;
            rim.intensity = focused ? .78f : .46f;
            key.shadows = platform && focused ? LightShadows.Soft : LightShadows.None;
            key.shadowStrength = .62f;
            key.shadowBias = .05f;
            key.shadowNormalBias = .22f;
            if (pose == "Win")
            {
                key.color = new Color(1, .83f, .59f);
                rim.color = new Color(1, .66f, .27f);
                rim.intensity = .93f;
            }
            else if (pose == "Lose")
            {
                key.color = new Color(.73f, .80f, 1);
                key.intensity = 1.08f;
                rim.color = new Color(.32f, .59f, 1);
                rim.intensity = .63f;
            }
            if (plinth == null) return;
            plinthProperties.SetColor("_Accent", Color.Lerp(new Color(.12f, .61f, .65f), rim.color, focused ? .8f : .2f));
            plinthProperties.SetFloat("_Radiance", focused ? .67f : .38f);
            plinth.SetPropertyBlock(plinthProperties);
        }

        private void SamplePose(float seconds) => SamplePose(seconds, selectedAt);

        private void SamplePose(float seconds, float reactionStart)
        {
            float phase = Loops ? Mathf.Repeat(seconds, Duration) / Duration : Mathf.Clamp01(seconds / Duration);
            subject.Pawn.Sample(pose, phase);
            subject.Pawn.Face(new Vector3(.255f, 0, -1));
            float reactionTime = seconds - reactionStart;
            if (pose == "Idle" && reactionTime >= 0 && reactionTime < SelectionDuration)
                ApplySelectionGesture(reactionTime / SelectionDuration);
            else if (cue != null) cue.enabled = false;
        }

        private void ApplySelectionGesture(float t)
        {
            // Rise, hold and return independently of the idle clock so the idle can
            // continue under a gesture even when the chosen card changes quickly.
            float reach = Ease(t, .02f, .25f) * (1 - Ease(t, .56f, 1));
            float settle = Ease(t, .26f, .43f) * (1 - Ease(t, .57f, .78f));
            float turn = 0;
            switch (character)
            {
                case 0:
                    turn = -.13f * reach;
                    subject.Bend(subject.Head, new Vector3(22, -18, 0) * reach);
                    subject.Bend(subject.LeftArm, new Vector3(-26, 0, -8) * reach);
                    subject.Bend(subject.LeftForearm, new Vector3(-28, 12, 0) * (reach - .25f * settle));
                    subject.Bend(subject.RightForearm, new Vector3(-13, 0, 26) * settle);
                    break;
                case 1:
                    turn = .27f * reach;
                    subject.Bend(subject.Chest, new Vector3(8, 14, -5) * reach);
                    subject.Bend(subject.RightArm, new Vector3(-35, 10, -12) * reach);
                    subject.Bend(subject.RightForearm, new Vector3(-31, 12, 0) * reach);
                    subject.Bend(subject.LeftArm, new Vector3(-9, -5, 9) * settle);
                    subject.Bend(subject.Head, new Vector3(9, -18, 0) * settle);
                    subject.Pawn.ShiftWeight(-.032f * reach);
                    break;
                case 2:
                    turn = -.18f * reach;
                    subject.Bend(subject.LeftArm, new Vector3(-24, -10, -20) * reach);
                    subject.Bend(subject.LeftForearm, new Vector3(30, 0, 25) * reach);
                    subject.Bend(subject.RightForearm, new Vector3(-27, 24, 13) * reach);
                    subject.Bend(subject.Head, new Vector3(-11, -21, 5) * reach);
                    CrystalLight(settle * 3.1f);
                    break;
                case 3:
                    turn = .09f * reach;
                    subject.Bend(subject.LeftArm, new Vector3(-14, 0, 17) * reach);
                    subject.Bend(subject.LeftForearm, new Vector3(-19, -13, -8) * reach);
                    subject.Bend(subject.Chest, new Vector3(7, -9, 0) * settle);
                    subject.Bend(subject.Head, new Vector3(19, 0, 0) * settle);
                    subject.Pawn.ShiftWeight(-.03f * settle);
                    break;
            }
            subject.Pawn.Face(new Vector3(.255f + turn, 0, -1));
        }

        private static float Ease(float t, float start, float end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));

        private void CrystalLight(float intensity)
        {
            if (cue == null || subject.Jewel == null) return;
            cue.transform.position = subject.Jewel.position + Vector3.back * .16f;
            cue.color = new Color(.40f, .72f, 1);
            cue.intensity = intensity;
            cue.enabled = intensity > .01f;
        }

        private void LateUpdate()
        {
            if (subject == null) return;
            elapsed += Time.unscaledDeltaTime;
            if (review) { Draw(elapsed); return; }
            if (camera == null)
            {
                if (Loops || !holding || dirty) SamplePose(elapsed);
            }
            else
            {
                var rect = ((RectTransform)transform).rect;
                if (rect.height < 1 || rect.width < 1 || Image.canvasRenderer.GetInheritedAlpha() <= .001f) return;
                Vector2Int size = TextureSize(rect);
                bool resized = texture == null || texture.width != size.x || texture.height != size.y;
                if (!dirty && !resized && (holding || castCard && !focused && elapsed < nextRender)) return;
                Draw(elapsed);
            }
            dirty = false;
            holding = !Loops && elapsed >= Duration;
            nextRender = elapsed + CardFrameInterval;
        }

        private Vector2Int TextureSize(Rect rect)
        {
            float ratio = rect.height > 1 && rect.width > 1 ? rect.width / rect.height : 2f / 3;
            int height = review ? 960 : Mathf.Clamp(
                Mathf.RoundToInt(rect.height * (canvas == null ? 1 : canvas.scaleFactor) / 32) * 32,
                160, castCard ? 512 : 768);
            height = Mathf.Min(height, Mathf.Max(1, Mathf.FloorToInt(1536 / ratio)));
            return new Vector2Int(Mathf.Max(1, Mathf.RoundToInt(height * ratio)), height);
        }

        private void Draw(float seconds)
        {
            if (subject == null) return;
            SamplePose(seconds);
            if (camera == null) return;
            var rect = ((RectTransform)transform).rect;
            var size = TextureSize(rect);
            if (texture == null || texture.width != size.x || texture.height != size.y) CreateTexture(size);
            float aspect = rect.height > 1 && rect.width > 1 ? rect.width / rect.height : (float)size.x / size.y;
            FrameCamera(aspect);
            using (RenderMarker.Auto())
            {
                for (int i = 0; i < directionalLights.Length; i++)
                {
                    var light = directionalLights[i];
                    if (light == null) continue;
                    lightMasks[i] = light.cullingMask;
                    light.cullingMask &= ~camera.cullingMask;
                }
                try { camera.Render(); }
                finally
                {
                    for (int i = 0; i < directionalLights.Length; i++)
                        if (directionalLights[i] != null) directionalLights[i].cullingMask = lightMasks[i];
                }
            }
            if (Image.texture != texture)
            {
                Image.texture = texture;
                if (portraitSurface != null) Image.material = portraitSurface;
            }
        }

        private void FrameCamera(float aspect)
        {
            var bounds = frame.Bounds;
            if (platform && plinth != null) AddWorldBounds(ref bounds, plinth.bounds);
            var aim = bounds.center;
            float size = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect) * 1.10f;
            if (castCard)
            {
                // Reserve the same ground line and world scale for the glass cards.
                size = Mathf.Max(size, PawnHeight * .66f);
                aim.y = bounds.min.y + .87f * size;
            }
            camera.aspect = aspect;
            camera.orthographicSize = size;
            camera.transform.position = stage.transform.position +
                ViewRotation * new Vector3(aim.x, aim.y, bounds.min.z - 4.2f);
        }

        private void CreateTexture(Vector2Int size)
        {
            ReleaseTexture();
            bool hdr = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            var descriptor = new RenderTextureDescriptor(size.x, size.y,
                hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32, 24);
            descriptor.msaaSamples = castCard ? 2 : 4;
            descriptor.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            texture = new RenderTexture(descriptor)
            {
                name = "SelectedCharacterPreview",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.Create();
            camera.allowHDR = hdr;
            camera.allowMSAA = descriptor.msaaSamples > 1;
            camera.targetTexture = texture;
        }

        private void AcquireStageSurfaces()
        {
            surfaceUsers++;
            usesStageSurfaces = true;
            if (portraitSurface == null)
            {
                var shader = Resources.Load<Shader>("PortalTheme/PortraitSurface");
                if (shader != null) portraitSurface = new Material(shader) { name = "Portrait Composite" };
            }
            if (plinthSurface == null)
            {
                var shader = Resources.Load<Shader>("PortalTheme/CharacterPlinth");
                if (shader != null)
                {
                    plinthSurface = new Material(shader) { name = "Character Plinth Stone" };
                    plinthMesh = CreatePlinthMesh();
                }
            }
        }

        private static Mesh CreatePlinthMesh()
        {
            const int faces = 16;
            float[] height = { -.18f, -.155f, -.115f, -.10f, -.082f, -.026f, 0, 0 };
            float[] radius = { .48f, .59f, .63f, .63f, .59f, .57f, .51f, 0 };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            var details = new List<Vector2>();
            for (int band = 0; band < height.Length - 1; band++)
            {
                for (int side = 0; side < faces; side++)
                {
                    int start = vertices.Count;
                    AddVertex(side, band);
                    AddVertex(side + 1, band);
                    AddVertex(side + 1, band + 1);
                    AddVertex(side, band + 1);
                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    if (band != height.Length - 2)
                    {
                        triangles.Add(start);
                        triangles.Add(start + 2);
                        triangles.Add(start + 3);
                    }
                }

                void AddVertex(int side, int ring)
                {
                    float angle = (side + .5f) * Mathf.PI * 2 / faces;
                    var radial = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius[ring];
                    vertices.Add(new Vector3(radial.x, height[ring], radial.y));
                    uv.Add(radial);
                    details.Add(new Vector2(band == 2 ? 1 : 0, band == height.Length - 2 ? 1 : 0));
                }
            }
            var mesh = new Mesh { name = "Bevelled character plinth" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, details);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDisable() => DisposeStage();
        private void OnDestroy() => DisposeStage();

        private void DisposeStage()
        {
            ReleaseTexture();
            if (image != null && image.material == portraitSurface) image.material = null;
            if (stage != null)
            {
                stage.SetActive(false);
                DisposeObject(stage);
                stage = null;
            }
            Array.Clear(cast, 0, cast.Length);
            subject = null;
            camera = null;
            plinth = null;
            key = rim = cue = null;
            directionalLights = Array.Empty<Light>();
            lightMasks = Array.Empty<int>();
            if (!usesStageSurfaces) return;
            usesStageSurfaces = false;
            if (--surfaceUsers > 0) return;
            DisposeObject(portraitSurface);
            DisposeObject(plinthSurface);
            DisposeObject(plinthMesh);
            portraitSurface = plinthSurface = null;
            plinthMesh = null;
        }

        private void ReleaseTexture()
        {
            if (texture == null) return;
            if (camera != null) camera.targetTexture = null;
            if (image != null && image.texture == texture) image.texture = null;
            if (RenderTexture.active == texture) RenderTexture.active = null;
            texture.Release();
            DisposeObject(texture);
            texture = null;
        }

        private static void DisposeObject(UnityEngine.Object asset)
        {
            if (asset == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }

        private readonly struct Framing
        {
            public readonly Bounds Bounds;
            public readonly float Floor;

            public Framing(Bounds bounds, float floor)
            {
                Bounds = bounds;
                Floor = floor;
            }
        }

        private sealed class Performer
        {
            public readonly RiggedPawnPresentation Pawn;
            public readonly SkinnedMeshRenderer[] Skins;
            public readonly Renderer[] Renderers;
            public readonly Transform Chest, Head, LeftArm, RightArm, LeftForearm, RightForearm, Jewel;

            public Performer(RiggedPawnPresentation pawn)
            {
                Pawn = pawn;
                Skins = pawn.GetComponentsInChildren<SkinnedMeshRenderer>();
                Renderers = pawn.GetComponentsInChildren<Renderer>();
                foreach (var bone in pawn.GetComponentsInChildren<Transform>())
                {
                    switch (bone.name)
                    {
                        case "Chest": Chest = bone; break;
                        case "Head": Head = bone; break;
                        case "UpperArm_L": LeftArm = bone; break;
                        case "UpperArm_R": RightArm = bone; break;
                        case "Forearm_L": LeftForearm = bone; break;
                        case "Forearm_R": RightForearm = bone; break;
                        case "SceptreJewel": Jewel = bone; break;
                    }
                }
            }

            public void Bend(Transform bone, Vector3 angles) => Pawn.Bend(bone, angles);
        }
    }
}
