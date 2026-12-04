using System;
using System.Collections.Generic;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Presentation
{
    /// <summary>
    /// Real meshes in a small camera-relative dice tray. The domain chooses the result;
    /// this class only presents it, and never runs physics or consumes random numbers.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class PhysicalDicePresentation : MonoBehaviour
    {
        public Vector2 ViewportAnchor = new Vector2(.78f, .29f);
        [Range(.15f, .4f)] public float ViewportWidth = .30f;
        public bool IsRolling { get; private set; }
        public bool Visible => tray != null && tray.gameObject.activeInHierarchy;
        public int FirstValue { get; private set; } = 1;
        public int SecondValue { get; private set; } = 1;

        [SerializeField] private Transform[] dice = new Transform[2];
        private readonly List<Material> ownedMaterials = new List<Material>(5);
        [SerializeField] private Camera boardCamera;
        [SerializeField] private Transform tray;
        private Mesh bodyMesh, pipMesh;
        private Vector2 portraitAnchor;
        private float portraitWidth, lastSample;
        private int contactMask;
        private bool docked;
        private const float TrayWidth = 2.72f;
        private const float DieSize = .86f;
        private static readonly Vector3[] FaceNormals =
        {
            Vector3.zero, Vector3.up, Vector3.forward, Vector3.right,
            Vector3.left, Vector3.back, Vector3.down
        };

        public void Build(VisualAssetCatalog assets, Camera camera)
        {
            if (tray != null) throw new InvalidOperationException("Dice presentation has already been built.");
            if (assets == null || assets.gold == null || assets.cyan == null)
                throw new ArgumentException("Dice require the catalog's serialized Standard materials.", nameof(assets));
            if (camera == null) throw new ArgumentNullException(nameof(camera));
            boardCamera = camera;
            tray = new GameObject("PhysicalDiceTray").transform;
            tray.SetParent(transform, false);
            bodyMesh = CreateRoundedCube();
            pipMesh = CreatePips();

            // Clone shaders which the serialized catalog already retains in Android builds.
            var ivory = Material(assets.gold, "Dice_Ivory", new Color(.95f, .91f, .78f), .08f, .53f);
            var ink = Material(assets.cyan, "Dice_EngravedPips", new Color(.012f, .035f, .06f), .15f, .35f);
            var felt = Material(assets.cyan, "DiceTray_Navy", new Color(.018f, .052f, .081f), .12f, .25f);
            var steel = Material(assets.gold, "DiceTray_Gunmetal", new Color(.10f, .16f, .21f), .72f, .67f);
            var blue = Material(assets.cyan, "Dice_CyanTrim", new Color(.07f, .62f, .88f), .65f, .72f);
            var gold = Material(assets.gold, "Dice_GoldTrim", new Color(.92f, .61f, .19f), .70f, .72f);

            Part(tray, "TrayBed", bodyMesh, felt, new Vector3(0, -.07f, 0), new Vector3(2.64f, .15f, 1.48f));
            Part(tray, "TrayFront", bodyMesh, steel, new Vector3(0, .015f, -.75f), new Vector3(TrayWidth, .22f, .10f));
            Part(tray, "TrayBack", bodyMesh, steel, new Vector3(0, .015f, .75f), new Vector3(TrayWidth, .22f, .10f));
            Part(tray, "TrayLeft", bodyMesh, steel, new Vector3(-1.31f, .015f, 0), new Vector3(.10f, .22f, 1.5f));
            Part(tray, "TrayRight", bodyMesh, steel, new Vector3(1.31f, .015f, 0), new Vector3(.10f, .22f, 1.5f));
            Part(tray, "CyanInlay", bodyMesh, blue, new Vector3(-.69f, .132f, -.77f), new Vector3(1.15f, .035f, .035f));
            Part(tray, "GoldInlay", bodyMesh, gold, new Vector3(.69f, .132f, -.77f), new Vector3(1.15f, .035f, .035f));
            for (int i = 0; i < 2; i++)
            {
                dice[i] = new GameObject(i == 0 ? "BlueDie" : "GoldDie").transform;
                dice[i].SetParent(tray, false);
                dice[i].localScale = Vector3.one * DieSize;
                Part(dice[i], "BeveledIvoryBody", bodyMesh, ivory, Vector3.zero, Vector3.one);
                Part(dice[i], "AllSixEngravedFaces", pipMesh, ink, Vector3.zero, Vector3.one);
                // Colored corner studs identify the two dice without tinting the readable faces.
                for (int corner = 0; corner < 8; corner++)
                {
                    var p = new Vector3((corner & 1) == 0 ? -.448f : .448f,
                        (corner & 2) == 0 ? -.448f : .448f, (corner & 4) == 0 ? -.448f : .448f);
                    Part(dice[i], "MetalCorner" + corner, bodyMesh, i == 0 ? blue : gold,
                        p, Vector3.one * .071f);
                }
            }
            ShowResult(1, 1);
            Refit();
        }

        public void SetVisible(bool visible)
        {
            if (tray != null) tray.gameObject.SetActive(visible);
            if (!visible) IsRolling = false;
        }

        public void ShowResult(int first, int second)
        {
            FirstValue = Mathf.Clamp(first, 1, 6);
            SecondValue = Mathf.Clamp(second, 1, 6);
            IsRolling = false;
            for (int i = 0; i < 2; i++)
            {
                if (dice[i] == null) continue;
                dice[i].localPosition = RestPosition(i);
                dice[i].localRotation = SettledRotation(i == 0 ? FirstValue : SecondValue, i);
            }
        }

        /// <summary>Sample during the session's clock-frozen presentation interval, including pause handling.</summary>
        public void SampleRoll(float normalized, int first, int second)
        {
            float t = Mathf.Clamp01(normalized);
            if (t <= 0 || !IsRolling || t < lastSample) contactMask = 0;
            SampleContacts(t);
            lastSample = t;
            if (t >= 1) { ShowResult(first, second); return; }
            FirstValue = Mathf.Clamp(first, 1, 6);
            SecondValue = Mathf.Clamp(second, 1, 6);
            IsRolling = true;
            for (int i = 0; i < 2; i++)
            {
                float phase = Mathf.Clamp01(t * (i == 0 ? 1.09f : 1.06f) - .035f * i);
                float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, .98f, phase));
                var final = SettledRotation(i == 0 ? FirstValue : SecondValue, i);
                float spin = 1 - Mathf.SmoothStep(0, 1, phase);
                var axis = new Vector3(.82f, i == 0 ? .46f : -.58f, .44f);
                var tumble = Quaternion.AngleAxis(930 * spin + i * 41, axis) *
                    Quaternion.AngleAxis(205 * spin, Vector3.up);
                dice[i].localRotation = Quaternion.Slerp(tumble * final, final, settle);
                float bounce = Hop(phase, 0, .35f, .43f) + Hop(phase, .35f, .57f, .16f) +
                    Hop(phase, .57f, .73f, .047f);
                float slide = (i == 0 ? -.24f : .24f) * (1 - settle) +
                    Mathf.Sin(phase * 11 + i) * .12f * phase * (1 - settle);
                var rotation = dice[i].localRotation;
                float support = DieSize * .5f * (Mathf.Abs((rotation * Vector3.right).y) +
                    Mathf.Abs((rotation * Vector3.up).y) + Mathf.Abs((rotation * Vector3.forward).y)) + .01f;
                dice[i].localPosition = RestPosition(i) + new Vector3(slide, Mathf.Max(0, support - .44f) + bounce,
                    Mathf.Lerp(-.21f, .025f, phase) * (1 - settle));
            }
        }

        private static float Hop(float time, float start, float end, float height)
        {
            float t = Mathf.InverseLerp(start,end,time);
            return 4 * height * t * (1 - t);
        }

        private void SampleContacts(float time)
        {
            PlayContact(time,.323f,1,"dice-contact");
            PlayContact(time,.364f,2,"dice-contact");
            PlayContact(time,.524f,4,"dice-contact");
            PlayContact(time,.75f,8,"dice-settle");
        }

        private void PlayContact(float time, float at, int flag, string cue)
        {
            if (time < at || (contactMask & flag) != 0) return;
            contactMask |= flag;
            if (time - at <= .095f && UnityEngine.Application.isPlaying) GameAudio.Instance?.Play(cue);
        }

        public Transform DieTransform(int dieIndex) => dice[Mathf.Clamp(dieIndex, 0, 1)];

        /// <summary>Read the actual geometric upper face, independent of the requested result.</summary>
        public int FaceUpValue(int dieIndex)
        {
            var die = DieTransform(dieIndex);
            if (die == null || tray == null) return 0;
            int value = 0;
            float best = float.NegativeInfinity;
            for (int face = 1; face <= 6; face++)
            {
                float alignment = Vector3.Dot(die.TransformDirection(FaceNormals[face]), tray.up);
                if (alignment > best) { best = alignment; value = face; }
            }
            return value;
        }

        public static Vector3 LocalFaceNormal(int value) => FaceNormals[Mathf.Clamp(value, 1, 6)];

        public static Quaternion SettledRotation(int value, int dieIndex = 0) =>
            Quaternion.Euler(0, dieIndex == 0 ? -13 : 17, 0) *
            Quaternion.FromToRotation(LocalFaceNormal(value), Vector3.up);

        /// <summary>Protects the camera-relative tray from passing taps through to the board.</summary>
        public bool ContainsScreenPoint(Vector2 screen)
        {
            if (!Visible || boardCamera == null) return false;
            var p = boardCamera.ScreenToViewportPoint(screen);
            float h = ViewportWidth * boardCamera.aspect * .84f;
            return new Rect(ViewportAnchor.x - ViewportWidth * .52f,
                ViewportAnchor.y - h * .5f, ViewportWidth * 1.04f, h).Contains(p);
        }

        private void LateUpdate() { if (Visible) Refit(); }

        public void Dock(bool wide)
        {
            if (!docked)
            {
                portraitAnchor = ViewportAnchor;
                portraitWidth = ViewportWidth;
                docked = true;
            }
            ViewportAnchor = wide ? new Vector2(.891f,.208f) : portraitAnchor;
            ViewportWidth = wide ? .145f : portraitWidth;
        }

        public void Refit()
        {
            if (boardCamera == null || tray == null) return;
            const float depth = 3;
            tray.position = boardCamera.ViewportToWorldPoint(new Vector3(ViewportAnchor.x, ViewportAnchor.y, depth));
            tray.rotation = boardCamera.transform.rotation * Quaternion.Euler(-60, 0, 0);
            float width = boardCamera.orthographic ? boardCamera.orthographicSize * 2 * boardCamera.aspect :
                2 * depth * Mathf.Tan(boardCamera.fieldOfView * Mathf.Deg2Rad * .5f) * boardCamera.aspect;
            tray.localScale = Vector3.one * (width * ViewportWidth / TrayWidth);
        }

        private static Vector3 RestPosition(int index) => new Vector3(index == 0 ? -.61f : .61f, .44f, .035f);

        private Material Material(Material source, string name, Color color, float metallic, float gloss)
        {
            var result = new Material(source) { name = name, color = color };
            foreach (var property in new[] { "_MainTex", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" })
                if (result.HasProperty(property)) result.SetTexture(property, null);
            result.DisableKeyword("_NORMALMAP");
            result.DisableKeyword("_METALLICGLOSSMAP");
            result.SetFloat("_Metallic", metallic);
            result.SetFloat("_Glossiness", gloss);
            result.SetColor("_EmissionColor", color * .10f);
            result.EnableKeyword("_EMISSION");
            ownedMaterials.Add(result);
            return result;
        }

        private static void Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void Basis(Vector3 normal, out Vector3 u, out Vector3 v)
        {
            u = Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.Cross(Vector3.up, normal).normalized;
            v = Vector3.Cross(normal, u);
        }

        private static Mesh CreateRoundedCube()
        {
            const int steps = 8;
            const float radius = .075f, core = .5f - radius;
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int face = 1; face <= 6; face++)
            {
                Vector3 n = FaceNormals[face];
                Basis(n, out var u, out var v);
                int start = positions.Count;
                for (int y = 0; y <= steps; y++) for (int x = 0; x <= steps; x++)
                {
                    Vector3 point = n * .5f + u * ((float)x / steps - .5f) + v * ((float)y / steps - .5f);
                    var inner = new Vector3(Mathf.Clamp(point.x, -core, core),
                        Mathf.Clamp(point.y, -core, core), Mathf.Clamp(point.z, -core, core));
                    Vector3 normal = (point - inner).normalized;
                    positions.Add(inner + normal * radius);
                    normals.Add(normal);
                }
                for (int y = 0; y < steps; y++) for (int x = 0; x < steps; x++)
                {
                    int a = start + y * (steps + 1) + x, b = a + 1, c = a + steps + 1, d = c + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            }
            var mesh = new Mesh { name = "PhysicalDice_SharedBeveledCube" };
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreatePips()
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            const int segments = 16;
            for (int face = 1; face <= 6; face++)
            {
                Vector3 normal = FaceNormals[face];
                Basis(normal, out var u, out var v);
                // Traditional 1..6 pip patterns, opposite values add up to seven.
                var pattern = PipPattern(face);
                foreach (var pip in pattern)
                {
                    int start = positions.Count;
                    Vector3 center = normal * .502f + (u * pip.x + v * pip.y) * .225f;
                    positions.Add(center); normals.Add(normal);
                    for (int j = 0; j <= segments; j++)
                    {
                        float angle = j * 2 * Mathf.PI / segments;
                        positions.Add(center + (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * .067f);
                        normals.Add(normal);
                    }
                    for (int j = 0; j < segments; j++)
                    { triangles.Add(start); triangles.Add(start + j + 1); triangles.Add(start + j + 2); }
                }
            }
            var mesh = new Mesh { name = "PhysicalDice_All21Pips" };
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector2[] PipPattern(int value)
        {
            switch (value)
            {
                case 1: return new[] { Vector2.zero };
                case 2: return new[] { new Vector2(-1, -1), new Vector2(1, 1) };
                case 3: return new[] { new Vector2(-1, -1), Vector2.zero, new Vector2(1, 1) };
                case 4: return new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) };
                case 5: return new[] { new Vector2(-1, -1), new Vector2(-1, 1), Vector2.zero, new Vector2(1, -1), new Vector2(1, 1) };
                default: return new[] { new Vector2(-1, -1), new Vector2(-1, 0), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 0), new Vector2(1, 1) };
            }
        }

        private void OnDestroy()
        {
            foreach (var material in ownedMaterials) Release(material);
            ownedMaterials.Clear();
            Release(bodyMesh); Release(pipMesh);
        }

        private static void Release(UnityEngine.Object value)
        {
            if (value == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
