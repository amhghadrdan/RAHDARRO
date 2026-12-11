using System;
using System.Collections.Generic;
using EscapeWay.Domain;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView
    {
        private readonly struct ArenaPalette
        {
            public readonly Color sky, rock, metal, light, key, fill;
            public readonly float polish, pitch, yaw;

            public ArenaPalette(Color sky, Color rock, Color metal, Color light, Color key, Color fill,
                float polish, float pitch, float yaw)
            {
                this.sky = sky;
                this.rock = rock;
                this.metal = metal;
                this.light = light;
                this.key = key;
                this.fill = fill;
                this.polish = polish;
                this.pitch = pitch;
                this.yaw = yaw;
            }
        }

        private enum ArenaLight { Caustic, Fissure, Entrance, Relic, Circuit, Mist, Cascade, Obstruction, Goal }

        private static readonly ArenaPalette[] ArenaPalettes =
        {
            new ArenaPalette(new Color(.07f,.20f,.22f), new Color(.22f,.33f,.25f), new Color(.54f,.39f,.20f),
                new Color(.44f,.98f,.77f), new Color(1f,.91f,.69f), new Color(.46f,.81f,.82f), .38f, 53f, -39f),
            new ArenaPalette(new Color(.18f,.085f,.105f), new Color(.24f,.16f,.19f), new Color(.50f,.24f,.20f),
                new Color(1f,.42f,.13f), new Color(.98f,.84f,.71f), new Color(.74f,.60f,.87f), .30f, 42f, -28f),
            new ArenaPalette(new Color(.08f,.18f,.31f), new Color(.35f,.48f,.64f), new Color(.59f,.76f,.86f),
                new Color(.50f,.95f,1f), new Color(.77f,.94f,1f), new Color(.70f,.76f,1f), .59f, 57f, 34f),
            new ArenaPalette(new Color(.14f,.09f,.22f), new Color(.21f,.19f,.32f), new Color(.46f,.34f,.51f),
                new Color(.78f,.48f,1f), new Color(.90f,.83f,1f), new Color(.68f,.53f,.93f), .34f, 45f, -51f),
            new ArenaPalette(new Color(.075f,.105f,.25f), new Color(.15f,.17f,.31f), new Color(.27f,.40f,.54f),
                new Color(.34f,.90f,1f), new Color(.72f,.91f,1f), new Color(.90f,.48f,.80f), .52f, 52f, 40f)
        };

        private static readonly int ArenaTint = Shader.PropertyToID("_FieldColor");
        private static readonly int ArenaShape = Shader.PropertyToID("_Style");
        private static readonly int ArenaVariant = Shader.PropertyToID("_Variant");
        private static readonly int ArenaClock = Shader.PropertyToID("_Clock");
        private static readonly ProfilerMarker ArenaLoad = new ProfilerMarker("EscapeWay.ArenaLoad");
        private readonly List<Material> arenaMaterials = new List<Material>();
        private readonly List<Mesh> arenaMeshes = new List<Mesh>();
        private MaterialPropertyBlock arenaProperties;
        private Transform arenaScenery, styledArena;
        private Material arenaLightMaterial, arenaRockMaterial, arenaCrystalMaterial;
        private Mesh arenaLightQuad, arenaShardMesh;
        private Light arenaLocalLight;
        private ParticleSystem arenaAsh;
        private CampaignEnvironment styledWorld;
        private float arenaTime;

        private void SetArenaLook(MatchState state)
        {
            var world = ArenaEnvironment(state.config);
            var palette = ArenaPalettes[(int)world];
            if (horizonMaterial != null) horizonMaterial.SetColor("_Atmosphere", palette.sky);
            var arena = loadedArena != null ? loadedArena.transform : null;
            if (arenaScenery != null && arena == styledArena && world == styledWorld) return;

            using (ArenaLoad.Auto()) BuildArenaLook(arena,world,palette);
        }

        private void BuildArenaLook(Transform arena, CampaignEnvironment world, ArenaPalette palette)
        {
            ReleaseArenaLook();
            styledWorld = world;
            styledArena = arena;
            arenaTime = 0;
            arenaScenery = ArenaGroup("ArenaScenography", transform, Vector3.zero);

            var key = transform.Find("KeyLight")?.GetComponent<Light>();
            if (key != null && Mathf.Approximately(key.intensity, 1.05f))
            {
                key.color = palette.key;
                key.transform.localRotation = Quaternion.Euler(palette.pitch, palette.yaw, 0);
                key.shadowStrength = .65f;
                key.shadowNormalBias = .12f;
            }
            var fill = transform.Find("CoolFill")?.GetComponent<Light>();
            if (fill != null && Mathf.Approximately(fill.intensity, .48f)) fill.color = palette.fill;
            RenderSettings.ambientLight = Color.Lerp(new Color(.36f,.41f,.47f),palette.fill,.23f);

            arenaRockMaterial = ArenaStone("Cut rock", palette.rock, .25f, .08f);
            var rim = ArenaStone("Polished table rim", palette.metal, palette.polish + .12f, .36f);
            arenaCrystalMaterial = ArenaStone("Faceted crystal", Color.Lerp(palette.light, palette.rock, .30f), .78f, .16f);
            arenaCrystalMaterial.EnableKeyword("_EMISSION");
            arenaCrystalMaterial.SetColor("_EmissionColor", palette.light * .17f);
            var lightShader = Resources.Load<Shader>("PortalTheme/ArenaLight");
            if (lightShader != null) arenaLightMaterial = OwnArenaMaterial(new Material(lightShader) { name = "Arena projected light" });
            arenaLightQuad = OwnArenaMesh(new Mesh
            {
                name = "Arena light quad",
                vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f),
                    new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            });
            arenaShardMesh = BuildArenaShard();

            PolishArenaTiles(arena, world, palette);
            BuildTableFoundation(rim);
            BuildDistantIslands(palette);
            BuildArenaLandmarks(world, palette);
            if (world == CampaignEnvironment.Volcano) BuildLavaLight(palette.light);
        }

        private void PolishArenaTiles(Transform arena, CampaignEnvironment world, ArenaPalette palette)
        {
            if (arena == null) return;
            var grain=Resources.Load<Texture2D>("MatchSurfaces/"+world);
            var variants = new Dictionary<Material, Material>();
            foreach (var renderer in arena.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || !source.HasProperty("_Glossiness") ||
                        source.name.IndexOf("Tile", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (!variants.TryGetValue(source, out var surface))
                    {
                        surface = OwnArenaMaterial(new Material(source) { name = source.name + " Polished" });
                        surface.SetFloat("_Glossiness", palette.polish);
                        if (surface.HasProperty("_Metallic")) surface.SetFloat("_Metallic", .075f);
                        if (surface.HasProperty("_Color"))
                        {
                            var neutral=Color.Lerp(palette.rock,palette.fill,.34f);
                            surface.color=Color.Lerp(source.color,neutral,world==CampaignEnvironment.Forest?.33f:.23f);
                        }
                        if (grain!=null && surface.HasProperty("_DetailAlbedoMap"))
                        {
                            surface.SetTexture("_DetailAlbedoMap",grain);
                            surface.SetTextureScale("_DetailAlbedoMap",Vector2.one*1.65f);
                            surface.EnableKeyword("_DETAIL_MULX2");
                        }
                        variants.Add(source, surface);
                    }
                    materials[i] = surface;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        private void BuildTableFoundation(Material rimMaterial)
        {
            var foundation = new ArenaGeometry();
            const float corner = Mathf.PI * .25f;
            foundation.Band(Vector3.zero, 4, corner, -1.32f, -.77f, 5.84f, 7.18f);
            foundation.Band(Vector3.zero, 4, corner, -1.81f, -1.32f, 5.12f, 5.84f);
            foundation.Band(Vector3.zero, 4, corner, -2.04f, -1.81f, 3.84f, 5.12f);
            ArenaMesh(arenaScenery, "FloatingTableFoundation", foundation.Create("Cut table stone"), arenaRockMaterial, true);

            var trim = new ArenaGeometry();
            trim.Band(Vector3.zero, 4, corner, -.77f, -.61f, 7.18f, 7.21f);
            trim.Band(Vector3.zero, 4, corner, -.90f, -.85f, 6.64f, 6.72f);
            trim.Band(Vector3.zero, 4, corner, -1.25f, -1.17f, 5.97f, 6.12f);
            ArenaMesh(arenaScenery, "TableStoneInlay", trim.Create("Beveled table bands"), rimMaterial, true);
        }

        private void BuildDistantIslands(ArenaPalette palette)
        {
            // These lower islands sit outside the pickable surface and stay fixed when the camera pans.
            var far = new ArenaGeometry();
            var caps = new ArenaGeometry();
            for (int i = 0; i < 13; i++)
            {
                float angle = i * (2 * Mathf.PI / 13) + .13f * Mathf.Sin(i * 3);
                float reach = 10.2f + i % 4 * 3.9f;
                var center = new Vector3(Mathf.Cos(angle) * reach, -4.6f - i % 3 * 1.9f, Mathf.Sin(angle) * reach);
                float size = 1.15f + i % 5 * .35f;
                float twist = i * .38f;
                int sides = 5 + i % 3;
                far.Band(center, sides, twist, -size * 1.6f, -.42f, size * .20f, size);
                far.Band(center, sides, twist, -.42f, 0, size, size * .89f);
                caps.Band(center, sides, twist, 0, .17f, size * .89f, size * .76f);
                caps.Cap(center + Vector3.up * .17f, sides, twist, size * .76f);

                for (int rock = 0; rock < 3; rock++)
                {
                    float bearing = rock * 2.4f + twist;
                    var tip = center + new Vector3(Mathf.Cos(bearing) * size * .51f, .12f, Mathf.Sin(bearing) * size * .51f);
                    float width = size * (.19f + .024f * rock);
                    float height = size * (.43f + .17f * ((i + rock) % 3));
                    far.Band(tip, styledWorld == CampaignEnvironment.Neon ? 4 : 5, bearing, 0, height, width, width * .62f);
                    far.Cap(tip + Vector3.up * height, styledWorld == CampaignEnvironment.Neon ? 4 : 5, bearing, width * .62f);
                }
            }
            var mistStone = DistantStone("Distant island rock", Color.Lerp(palette.sky,palette.rock,.29f));
            var mistTop = DistantStone("Distant island crest", Color.Lerp(palette.sky,palette.fill,.22f));
            ArenaMesh(arenaScenery, "FloatingIslands", far.Create("Island silhouettes"), mistStone, false);
            ArenaMesh(arenaScenery, "FloatingIslandCrests", caps.Create("Island tops"), mistTop, false);
            Color mist = palette.fill;
            mist.a = .27f;
            ProjectArenaLight(arenaScenery, "FarMist", new Vector3(0, -11.2f, 5), new Vector2(44, 49), ArenaLight.Mist, mist);
            ProjectArenaLight(arenaScenery, "ValleyMist", new Vector3(-4, -5.8f, -6), new Vector2(32, 24), ArenaLight.Mist, mist);
        }

        private void BuildArenaLandmarks(CampaignEnvironment world, ArenaPalette palette)
        {
            var tint = palette.light;
            switch (world)
            {
                case CampaignEnvironment.Forest:
                    tint.a = .37f;
                    var waterfall = ProjectArenaLight(arenaScenery, "Waterfall", new Vector3(6.08f, -1.86f, 1.9f),
                        new Vector2(1.09f, 3.5f), ArenaLight.Cascade, tint);
                    waterfall.transform.localRotation = Quaternion.Euler(72, 0, 20);
                    ProjectArenaLight(arenaScenery, "RiverReflection", new Vector3(6.13f, -3.58f, 1.8f),
                        new Vector2(3.8f, 4.7f), ArenaLight.Caustic, tint);
                    tint.a = .14f;
                    ProjectArenaLight(arenaScenery, "CanopyLight", new Vector3(-2.3f, .18f, 2.4f),
                        new Vector2(3.7f, 4.6f), ArenaLight.Caustic, tint);
                    break;
                case CampaignEnvironment.Volcano:
                    tint.a = .60f;
                    ProjectArenaLight(arenaScenery, "EmberFissure", new Vector3(-5.3f, -.33f, 1.1f),
                        new Vector2(1.15f, 7.1f), ArenaLight.Fissure, tint, 1);
                    ProjectArenaLight(arenaScenery, "MagmaBounce", new Vector3(4.3f, .181f, -.5f),
                        new Vector2(2.15f, 6.2f), ArenaLight.Mist, new Color(1f, .37f, .13f, .24f));
                    BuildAsh(tint);
                    break;
                case CampaignEnvironment.Ice:
                    tint.a = .24f;
                    ProjectArenaLight(arenaScenery, "CrystalRefraction", new Vector3(3.66f, .18f, 2.6f),
                        new Vector2(2.84f, 4.93f), ArenaLight.Caustic, tint);
                    for (int i = 0; i < 4; i++)
                        ArenaShard(arenaScenery, "EdgeCrystal", new Vector3(-5.03f - i * .11f, -.19f, -2.1f + i * .39f),
                            new Vector3(.30f + i * .08f, .69f + .21f * (i % 3), .34f), i * 41, true);
                    break;
                case CampaignEnvironment.Shadow:
                    tint.a = .50f;
                    ProjectArenaLight(arenaScenery, "GateReflection", new Vector3(.25f, .178f, 3.95f),
                        new Vector2(3.02f, 1.96f), ArenaLight.Entrance, tint);
                    break;
                case CampaignEnvironment.Neon:
                    tint.a = .50f;
                    for (int side = -1; side <= 1; side += 2)
                    for (int i = -4; i <= 4; i += 2)
                        ProjectArenaLight(arenaScenery, "CircuitRail", new Vector3(side * 4.81f, .18f, i),
                            new Vector2(.53f, 1.64f), ArenaLight.Circuit, tint, 1);
                    break;
            }
        }

        private void BuildLavaLight(Color tint)
        {
            arenaLocalLight = ArenaGroup("LavaBounce", arenaScenery, new Vector3(-4.52f, .91f, 1.63f)).gameObject.AddComponent<Light>();
            arenaLocalLight.type = LightType.Point;
            arenaLocalLight.color = tint;
            arenaLocalLight.range = 4;
            arenaLocalLight.intensity = .72f;
            arenaLocalLight.shadows = LightShadows.None;
        }

        private void BuildAsh(Color tint)
        {
            if (!UnityEngine.Application.isPlaying) return;
            var shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) return;
            var embers = ArenaGroup("DriftingAsh", arenaScenery, new Vector3(-5.44f, -.45f, .73f)).gameObject.AddComponent<ParticleSystem>();
            embers.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = embers.main;
            main.maxParticles = 30;
            main.duration = 4;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.15f, .48f);
            main.startSize = new ParticleSystem.MinMaxCurve(.027f, .085f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.88f, .26f, .13f, .51f), tint);
            main.loop = true;
            main.gravityModifier = -.15f;
            var emission = embers.emission;
            emission.rateOverTime = 11;
            var shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(.77f, .38f, 6.28f);
            var renderer = embers.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = OwnArenaMaterial(new Material(shader) { name = "Arena ash" });
            arenaAsh = embers;
            embers.Play();
        }

        private void PauseArenaParticles(bool paused)
        {
            if (arenaAsh==null) return;
            if (paused && arenaAsh.isPlaying) arenaAsh.Pause();
            else if (!paused && arenaAsh.isPaused) arenaAsh.Play();
        }

        private void SampleArenaLook(float seconds)
        {
            arenaTime += seconds;
            if (arenaLightMaterial != null) arenaLightMaterial.SetFloat(ArenaClock, arenaTime);
            if (arenaLocalLight != null) arenaLocalLight.intensity = .63f + .10f * Mathf.Sin(arenaTime * 2.8f);
            SampleTerrainTransition(seconds);
        }

        private static Transform ArenaGroup(string name, Transform parent, Vector3 localPosition)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = localPosition;
            return group;
        }

        private MeshRenderer ProjectArenaLight(Transform parent, string name, Vector3 position, Vector2 size,
            ArenaLight shape, Color tint, float variant = 0)
        {
            var mesh = ArenaMesh(parent, name, arenaLightQuad, arenaLightMaterial ?? catalog.cyan, false, false);
            mesh.transform.localPosition = position;
            mesh.transform.localScale = new Vector3(size.x, 1, size.y);
            SetArenaLight(mesh, tint, shape, variant);
            return mesh;
        }

        private void SetArenaLight(Renderer renderer, Color tint, ArenaLight shape, float variant = 0)
        {
            arenaProperties ??= new MaterialPropertyBlock();
            arenaProperties.Clear();
            arenaProperties.SetColor(ArenaTint, tint);
            arenaProperties.SetFloat(ArenaShape, (float)shape);
            arenaProperties.SetFloat(ArenaVariant, variant);
            renderer.SetPropertyBlock(arenaProperties);
        }

        private GameObject ArenaShard(Transform parent, string name, Vector3 position, Vector3 scale, float yaw, bool crystal)
        {
            var shard = ArenaMesh(parent, name, arenaShardMesh, crystal ? arenaCrystalMaterial : arenaRockMaterial, true, false).gameObject;
            shard.transform.localPosition = position;
            shard.transform.localScale = scale;
            shard.transform.localRotation = Quaternion.Euler(0, yaw, (yaw % 35) - 13);
            return shard;
        }

        private Mesh BuildArenaShard()
        {
            var vertices = new[]
            {
                new Vector3(-.45f,0,-.37f), new Vector3(-.42f,0,.33f), new Vector3(.39f,0,.43f), new Vector3(.52f,0,-.26f),
                new Vector3(-.49f,.65f,-.41f), new Vector3(-.44f,.65f,.4f), new Vector3(.44f,.65f,.48f), new Vector3(.52f,.65f,-.29f),
                new Vector3(.06f,1,.05f)
            };
            int[] indices = { 0,4,5,0,5,1, 1,5,6,1,6,2, 2,6,7,2,7,3, 3,7,4,3,4,0, 4,8,5, 5,8,6, 6,8,7, 7,8,4 };
            var faceted = new Vector3[indices.Length];
            for (int i = 0; i < indices.Length; i++) faceted[i] = vertices[indices[i]];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            var mesh = new Mesh { name = "Faceted arena shard", vertices = faceted, triangles = indices };
            mesh.RecalculateNormals();
            return OwnArenaMesh(mesh);
        }

        private Material ArenaStone(string name, Color color, float glossiness, float metallic)
        {
            var material = new Material(Shader.Find("Standard") ?? catalog.cyan.shader) { name = name, color = color };
            material.SetFloat("_Glossiness", glossiness);
            material.SetFloat("_Metallic", metallic);
            return OwnArenaMaterial(material);
        }

        private Material DistantStone(string name, Color color)
        {
            var shader=Shader.Find("Unlit/Color") ?? catalog.cyan.shader;
            return OwnArenaMaterial(new Material(shader) {name=name,color=color});
        }

        private MeshRenderer ArenaMesh(Transform parent, string name, Mesh mesh, Material material, bool shadows, bool own = true)
        {
            var root = ArenaGroup(name, parent, Vector3.zero);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = own ? OwnArenaMesh(mesh) : mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = shadows;
            return renderer;
        }

        private Mesh OwnArenaMesh(Mesh mesh) { arenaMeshes.Add(mesh); return mesh; }
        private Material OwnArenaMaterial(Material material) { arenaMaterials.Add(material); return material; }

        private void ReleaseArenaLook()
        {
            ClearTerrainPresentation();
            if (arenaScenery != null)
            {
                arenaScenery.gameObject.SetActive(false);
                DisposeArenaObject(arenaScenery.gameObject);
            }
            foreach (var material in arenaMaterials) DisposeArenaObject(material);
            foreach (var mesh in arenaMeshes) DisposeArenaObject(mesh);
            arenaMaterials.Clear();
            arenaMeshes.Clear();
            arenaScenery = null;
            arenaLocalLight = null;
            arenaAsh = null;
            arenaLightMaterial = null;
        }

        private static void DisposeArenaObject(UnityEngine.Object asset)
        {
            if (asset == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }

        private sealed class ArenaGeometry
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();

            public void Band(Vector3 center, int sides, float rotation, float lower, float upper, float bottom, float top)
            {
                for (int side = 0; side < sides; side++)
                {
                    float a = rotation + side * (2 * Mathf.PI / sides);
                    float b = rotation + (side + 1) * (2 * Mathf.PI / sides);
                    var x = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var y = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    int first = vertices.Count;
                    vertices.Add(center + Vector3.up * lower + x * bottom);
                    vertices.Add(center + Vector3.up * upper + x * top);
                    vertices.Add(center + Vector3.up * upper + y * top);
                    vertices.Add(center + Vector3.up * lower + y * bottom);
                    triangles.Add(first);
                    triangles.Add(first + 1);
                    triangles.Add(first + 2);
                    triangles.Add(first);
                    triangles.Add(first + 2);
                    triangles.Add(first + 3);
                }
            }

            public void Cap(Vector3 center, int sides, float rotation, float radius)
            {
                int first = vertices.Count;
                vertices.Add(center);
                for (int side = 0; side < sides; side++)
                {
                    float angle = rotation + side * (2 * Mathf.PI / sides);
                    vertices.Add(center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
                    triangles.Add(first);
                    triangles.Add(first + 1 + (side + 1) % sides);
                    triangles.Add(first + 1 + side);
                }
            }

            public Mesh Create(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
