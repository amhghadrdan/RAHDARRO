using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeWay.Presentation
{
    internal static class PawnWardrobe
    {
        private static readonly Color Brass = new Color(.92f, .66f, .31f);
        private static readonly Color Steel = new Color(.62f, .76f, .82f);
        private static readonly Color Leather = new Color(.34f, .17f, .09f);
        private static readonly Vector3 CapeMiddle = new Vector3(0, -.169f, -.063f);
        private static readonly Vector3 CapeHem = new Vector3(0, -.329f, -.133f);
        private static Mesh cylinder, rivet, gem, shield, mantleMesh;
        private static Material surface;

        internal sealed class Mantle
        {
            private readonly Transform middle, hem;

            public Mantle(Transform middle, Transform hem)
            {
                this.middle = middle;
                this.hem = hem;
            }

            public void Sample(float trail, float sway)
            {
                middle.localRotation = Quaternion.Euler(-trail, sway * .38f, 0);
                hem.localRotation = Quaternion.Euler(-trail * .26f, sway * .7f, sway * .27f);
            }
        }

        public static Transform Wrist(RiggedPawnPresentation pawn, Transform elbow, string name)
        {
            if (elbow == null) return null;
            var hand = Socket(pawn, elbow, name);
            // The source has forearm bones without wrist bones. The final section lies
            // along the shoulder-to-elbow axis in the imported rest pose.
            hand.position = elbow.position + (elbow.position - elbow.parent.position) * .68f
                + pawn.transform.forward * (.018f * pawn.catalog.presentation.pawnHeight);
            return hand;
        }

        public static Mantle Fit(RiggedPawnPresentation pawn, Transform chest, Transform forearmLeft, Transform forearmRight)
        {
            if (chest == null) return null;
            CreateMeshes();
            if (surface == null) surface = Resources.Load<Material>("ReferenceUI/WardrobeSurface");
            if (surface == null) return null;

            float height = pawn.catalog.presentation.pawnHeight;
            var torso = Socket(pawn, chest, "CharacterDetails");
            var properties = new MaterialPropertyBlock();

            void MaterialFor(Renderer renderer, Color tint, float finish, float glow = 0)
            {
                renderer.sharedMaterial = surface;
                properties.SetColor("_Color", tint);
                properties.SetFloat("_Surface", finish);
                properties.SetFloat("_Glow", glow);
                renderer.SetPropertyBlock(properties);
            }

            void At(Transform parent, string name, Mesh shape, Vector3 position, Vector3 size,
                Color tint, float finish, float roll = 0, float glow = 0)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.layer = pawn.model.layer;
                part.transform.SetParent(parent, false);
                part.transform.localPosition = position * height;
                part.transform.localRotation = Quaternion.Euler(0, 0, roll);
                part.transform.localScale = size * height;
                part.GetComponent<MeshFilter>().sharedMesh = shape;
                MaterialFor(part.GetComponent<MeshRenderer>(), tint, finish, glow);
            }

            if (pawn.character == 0)
            {
                At(torso, "UtilityPouch", rivet, new Vector3(-.092f, .320f, .093f),
                    new Vector3(.093f, .061f, .051f), Leather, .39f, -9);
                At(torso, "PouchButton", rivet, new Vector3(-.094f, .326f, .120f),
                    new Vector3(.020f, .018f, .012f), Brass, .76f);
                var tool = Wrist(pawn, forearmLeft, "ToolGrip");
                if (tool == null) return null;
                tool.Rotate(0, 0, -19, Space.Self);
                At(tool, "WrenchHandle", cylinder, new Vector3(0, -.008f, 0),
                    new Vector3(.029f, .14f, .03f), Steel, .83f);
                At(tool, "WrenchGrip", cylinder, Vector3.zero,
                    new Vector3(.035f, .066f, .034f), Leather, .38f);
                At(tool, "WrenchYoke", rivet, new Vector3(0, .068f, 0),
                    new Vector3(.075f, .038f, .034f), Steel, .83f);
                At(tool, "WrenchJawLeft", cylinder, new Vector3(-.029f, .089f, 0),
                    new Vector3(.022f, .045f, .030f), Steel, .83f, 19);
                At(tool, "WrenchJawRight", cylinder, new Vector3(.029f, .089f, 0),
                    new Vector3(.022f, .045f, .030f), Steel, .83f, -19);
                return null;
            }

            if (pawn.character == 1)
            {
                if (forearmRight == null) return null;
                // The mace is part of the left arm's skinned geometry. The compact
                // shield is strapped above the right wrist, leaving the grip clear.
                var arm = Socket(pawn, forearmRight, "ShieldArm");
                arm.position = forearmRight.position + (forearmRight.position - forearmRight.parent.position) * .29f
                    + pawn.transform.forward * (.114f * height);
                arm.Rotate(10, -13, -12, Space.Self);
                At(arm, "ShieldStrap", rivet, new Vector3(0, 0, -.036f),
                    new Vector3(.076f, .080f, .113f), Leather, .34f);
                At(arm, "ShieldBrassRim", shield, Vector3.zero,
                    new Vector3(.211f, .245f, .055f), Brass, .82f);
                At(arm, "ShieldEnamel", shield, new Vector3(0, .002f, .028f),
                    new Vector3(.175f, .207f, .028f), new Color(.10f, .40f, .50f), .45f);
                At(arm, "ShieldCrest", gem, new Vector3(0, .018f, .054f),
                    new Vector3(.071f, .105f, .040f), Steel, .77f, 0, .14f);
                return null;
            }

            bool royal = pawn.character == 3;
            var mantleColor = royal ? new Color(.59f, .12f, .24f) : new Color(.35f, .21f, .59f);
            var jewel = royal ? new Color(.88f, .27f, .28f) : new Color(.20f, .79f, 1f);
            float neckline = royal ? .402f : .394f;
            float length = royal ? .42f : .49f;
            var staffGrip = Wrist(pawn, forearmLeft, "SceptreGrip");
            if (staffGrip != null)
            {
                staffGrip.Rotate(0, 0, royal ? 12 : 16, Space.Self);
                At(staffGrip, "SceptreShaft", cylinder, new Vector3(0, .060f, 0),
                    new Vector3(.031f, length, .030f), royal ? Brass : Leather, royal ? .84f : .37f);
                At(staffGrip, "SceptreHandle", cylinder, Vector3.zero,
                    new Vector3(.043f, .087f, .041f), Leather, .37f);
                At(staffGrip, "SceptreSetting", rivet, new Vector3(0, .06f + length * .50f, 0),
                    new Vector3(.090f, .041f, .065f), Brass, .84f);
                At(staffGrip, "SceptreJewel", gem, new Vector3(0, .089f + length * .50f, 0),
                    new Vector3(royal ? .075f : .095f, royal ? .088f : .117f, .081f),
                    jewel, .72f, royal ? 0 : -14, royal ? .18f : .39f);
            }

            var mount = new GameObject("MantleMount").transform;
            mount.SetParent(torso, false);
            mount.localPosition = new Vector3(0, neckline, -.095f) * height;
            mount.localScale = Vector3.one * height;
            var middle = new GameObject("MantleMiddle").transform;
            middle.SetParent(mount, false);
            middle.localPosition = CapeMiddle;
            var hem = new GameObject("MantleHem").transform;
            hem.SetParent(middle, false);
            hem.localPosition = CapeHem - CapeMiddle;

            // Keep the original skinned body and the light cape draw bound to the same skeleton.
            var cape = new GameObject("Mantle", typeof(SkinnedMeshRenderer));
            cape.layer = pawn.model.layer;
            cape.transform.SetParent(pawn.model.transform, false);
            var renderer = cape.GetComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mantleMesh;
            renderer.bones = new[] { mount, middle, hem };
            renderer.rootBone = mount;
            renderer.updateWhenOffscreen = true;
            renderer.localBounds = new Bounds(new Vector3(0, -.16f, -.06f), new Vector3(.46f, .43f, .36f));
            MaterialFor(renderer, mantleColor, .27f);

            return new Mantle(middle, hem);
        }

        private static Transform Socket(RiggedPawnPresentation pawn, Transform bone, string name)
        {
            var socket = new GameObject(name).transform;
            socket.SetParent(bone, false);
            socket.SetPositionAndRotation(pawn.transform.position, pawn.transform.rotation);
            socket.localScale = Vector3.one;
            // Rig and imported bones carry compensating scales. Express the socket in pawn units.
            var scale = bone.lossyScale;
            var root = pawn.transform.lossyScale;
            socket.localScale = new Vector3(root.x / scale.x, root.y / scale.y, root.z / scale.z);
            socket.gameObject.layer = pawn.model.layer;
            return socket;
        }

        private static void CreateMeshes()
        {
            if (cylinder != null) return;
            Vector2[] round = new Vector2[12];
            for (int i = 0; i < round.Length; i++)
            {
                float t = i * 2 * Mathf.PI / round.Length;
                round[i] = new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * .5f;
            }
            cylinder = Bevel("Wardrobe shaft", round, item => new Vector3(item.x, 0, item.y), Vector3.up);
            rivet = Bevel("Wardrobe clasp", round, item => new Vector3(item.x, item.y, 0), Vector3.forward);
            gem = Bevel("Wardrobe crystal", new[]
            {
                new Vector2(0, .57f), new Vector2(.42f, 0), new Vector2(0, -.49f), new Vector2(-.42f, 0)
            }, item => new Vector3(item.x, item.y, 0), Vector3.forward);
            shield = Bevel("Escutcheon", new[]
            {
                new Vector2(0, .50f), new Vector2(.49f, .36f), new Vector2(.45f, -.03f),
                new Vector2(.28f, -.33f), new Vector2(0, -.58f), new Vector2(-.28f, -.33f),
                new Vector2(-.45f, -.03f), new Vector2(-.49f, .36f)
            }, item => new Vector3(item.x, item.y, 0), Vector3.forward);
            mantleMesh = CreateMantleMesh();
        }

        private static Mesh Bevel(string name, Vector2[] contour, Func<Vector2, Vector3> path, Vector3 depth)
        {
            int sides = contour.Length;
            var vertices = new List<Vector3>(sides * 4);
            var faces = new List<int>();
            bool clockwise = Vector3.Dot(Vector3.Cross(path(contour[1]) - path(contour[0]),
                path(contour[2]) - path(contour[1])), depth) < 0;
            void Face(int a, int b, int c, bool reverse)
            {
                faces.Add(a);
                faces.Add(reverse ? c : b);
                faces.Add(reverse ? b : c);
            }
            for (int layer = 0; layer < 4; layer++)
            {
                float offset = (layer - 1.5f) / 3;
                float bevel = layer == 0 || layer == 3 ? .78f : 1f;
                foreach (var point in contour) vertices.Add(path(point * bevel) + depth * offset);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                for (int layer = 0; layer < 3; layer++)
                {
                    int strip = layer * sides;
                    Face(strip + i, strip + next, strip + i + sides, clockwise);
                    Face(strip + next, strip + next + sides, strip + i + sides, clockwise);
                }
                if (i < 1 || i + 1 >= sides) continue;
                Face(0, i, i + 1, !clockwise);
                Face(3 * sides, 3 * sides + i + 1, 3 * sides + i, !clockwise);
            }
            return MeshFrom(name, vertices, faces);
        }

        private static Mesh CreateMantleMesh()
        {
            const int columns = 11, rows = 9;
            var vertices = new List<Vector3>(columns * rows * 2);
            var faces = new List<int>();
            var weights = new List<BoneWeight>(vertices.Capacity);
            var uv = new List<Vector2>(vertices.Capacity);
            for (int row = 0; row < rows; row++)
            {
                float v = row / (rows - 1f);
                float blend = v * 2;
                int first = Mathf.Min(1, Mathf.FloorToInt(blend));
                var weight = new BoneWeight { boneIndex0 = first, boneIndex1 = first + 1,
                    weight0 = 1 - (blend - first), weight1 = blend - first };
                for (int column = 0; column < columns; column++)
                {
                    float u = column / (columns - 1f);
                    float edge = Mathf.Abs(u * 2 - 1);
                    float width = Mathf.Lerp(.224f, .374f, v);
                    float fold = Mathf.Sin(u * Mathf.PI * 6) * Mathf.Lerp(.008f, .024f, v);
                    vertices.Add(new Vector3((u - .5f) * width, -.354f * v + .048f * v * edge * edge,
                        -.139f * v + fold + .020f * edge));
                    uv.Add(new Vector2(u, v));
                    weights.Add(weight);
                    if (row == 0 || column == 0) continue;
                    int index = row * columns + column;
                    int above = index - columns;
                    faces.AddRange(new[] { above - 1, index - 1, index, above - 1, index, above });
                }
            }

            int count = vertices.Count;
            int indexCount = faces.Count;
            for (int i = 0; i < count; i++)
            {
                vertices.Add(vertices[i] + Vector3.forward * .0015f);
                weights.Add(weights[i]);
                uv.Add(uv[i]);
            }
            for (int i = 0; i < indexCount; i += 3)
                faces.AddRange(new[] { count + faces[i], count + faces[i + 2], count + faces[i + 1] });

            var mesh = MeshFrom("Weighted folded mantle", vertices, faces);
            mesh.SetUVs(0, uv);
            mesh.RecalculateTangents();
            mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.Translate(-CapeMiddle), Matrix4x4.Translate(-CapeHem) };
            mesh.boneWeights = weights.ToArray();
            return mesh;
        }

        private static Mesh MeshFrom(string name, List<Vector3> vertices, List<int> faces)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
