using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Presentation
{
    internal static class MatchActionVfx
    {
        private static readonly int Tint = Shader.PropertyToID("_Color");
        private static readonly int Accent = Shader.PropertyToID("_Accent");
        private static readonly int Phase = Shader.PropertyToID("_Phase");
        private static readonly int Mode = Shader.PropertyToID("_Mode");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
        private static Mesh plate, shield, shard;
        private static Material energy;

        private static Material Energy
        {
            get
            {
                if (energy == null)
                {
                    var shader = Resources.Load<Shader>("PortalTheme/ActionEnergy") ?? Shader.Find("Unlit/Color");
                    energy = new Material(shader) { name = "Match action energy", hideFlags = HideFlags.HideAndDontSave };
                }
                return energy;
            }
        }

        public static MeshRenderer Plate(Transform parent, string name, bool shieldShape = false)
        {
            if (plate == null)
                plate = MakePlate("Effect plane", new[] {
                    new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) });
            if (shieldShape && shield == null)
                shield = MakePlate("Heraldic field", new[] {
                    new Vector3(0, -1), new Vector3(.69f, -.55f), new Vector3(.94f, .32f),
                    new Vector3(.85f, .73f), new Vector3(0, .96f), new Vector3(-.85f, .73f),
                    new Vector3(-.94f, .32f), new Vector3(-.69f, -.55f) });
            return Render(parent, name, shieldShape ? shield : plate, Energy);
        }

        public static MeshRenderer Shard(Transform parent, string name, Material material)
        {
            if (shard == null)
            {
                var corners = new[] {
                    new Vector3(-.58f, -.21f, -.4f), new Vector3(.57f, -.30f, -.42f),
                    new Vector3(.45f, -.24f, .43f), new Vector3(-.35f, -.15f, .51f),
                    new Vector3(.12f, .78f, -.05f), new Vector3(-.09f, -.67f, .08f) };
                var faces = new[] { 0, 4, 1, 1, 4, 2, 2, 4, 3, 3, 4, 0, 0, 1, 5, 1, 2, 5, 2, 3, 5, 3, 0, 5 };
                var vertices = new Vector3[faces.Length];
                for (int i = 0; i < faces.Length; i++)
                {
                    vertices[i] = corners[faces[i]];
                    faces[i] = i;
                }
                shard = new Mesh { name = "Faceted effect shard", vertices = vertices, triangles = faces,
                    hideFlags = HideFlags.HideAndDontSave };
                shard.RecalculateNormals();
                shard.RecalculateBounds();
            }
            return Render(parent, name, shard, material);
        }

        public static LineRenderer Line(Transform parent, string name, Material material, int count, bool loop = false)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = count;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        public static void Paint(Renderer renderer, Color color, Color accent, float phase, int mode)
        {
            Properties.Clear();
            Properties.SetColor(Tint, color);
            Properties.SetColor(Accent, accent);
            Properties.SetColor(Emission, color * .45f);
            Properties.SetFloat(Phase, phase);
            Properties.SetFloat(Mode, mode);
            renderer.SetPropertyBlock(Properties);
        }

        public static void Paint(Renderer renderer, Color color) => Paint(renderer, color, color, 0, 0);

        private static MeshRenderer Render(Transform parent, string name, Mesh mesh, Material material)
        {
            var view = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            view.transform.SetParent(parent, false);
            view.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = view.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Mesh MakePlate(string name, Vector3[] border)
        {
            var vertices = new Vector3[border.Length + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[border.Length * 3];
            uv[0] = Vector2.one * .5f;
            for (int i = 0; i < border.Length; i++)
            {
                vertices[i + 1] = border[i];
                uv[i + 1] = new Vector2(border[i].x, border[i].y) * .5f + Vector2.one * .5f;
                triangles[3 * i + 1] = i + 1;
                triangles[3 * i + 2] = (i + 1) % border.Length + 1;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles,
                hideFlags = HideFlags.HideAndDontSave };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
