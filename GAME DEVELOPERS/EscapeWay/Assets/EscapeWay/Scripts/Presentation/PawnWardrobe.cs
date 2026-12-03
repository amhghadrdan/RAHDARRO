using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeWay.Presentation
{
    internal static class PawnWardrobe
    {
        private static readonly Color Brass = new Color(.93f, .67f, .27f);
        private static readonly Color Steel = new Color(.62f, .77f, .83f);
        private static readonly Color Leather = new Color(.45f, .22f, .10f);
        private static Mesh cylinder, rivet, gem, shield, cape;

        public static void Fit(RiggedPawnPresentation pawn, Transform chest, Transform forearmRight, Transform head)
        {
            if (chest == null || chest.Find("CharacterDetails") != null) return;
            CreateMeshes();
            var torso = Socket(pawn, chest, "CharacterDetails");
            float scale = pawn.catalog.presentation.pawnHeight;
            var metal = pawn.catalog.gold;

            void At(Transform parent, string name, Mesh shape, Vector3 position, Vector3 size, Color tint, float roll = 0)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.layer = pawn.model.layer;
                part.transform.SetParent(parent, false);
                part.transform.localPosition = position * scale;
                part.transform.localRotation = Quaternion.Euler(0, 0, roll);
                part.transform.localScale = size * scale;
                part.GetComponent<MeshFilter>().sharedMesh = shape;
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = metal;
                var block = new MaterialPropertyBlock();
                block.SetColor("_Color", tint);
                block.SetColor("_EmissionColor", tint * .12f);
                renderer.SetPropertyBlock(block);
            }

            Transform Grip(Transform bone, string name, float forward)
            {
                if (bone == null) return torso;
                var wrist = Socket(pawn, bone, name);
                wrist.position = bone.position + pawn.transform.forward * (forward * scale);
                return wrist;
            }

            switch (pawn.character)
            {
                case 0:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        At(torso, "VestLeather", rivet, new Vector3(side * .075f, .444f, .109f),
                            new Vector3(.084f, .185f, .053f), new Color(.77f, .42f, .14f), side * 12);
                        At(torso, "ChestFastener", rivet, new Vector3(side * .074f, .413f, .147f),
                            Vector3.one * .029f, Brass);
                    }
                    At(torso, "UtilityPouch", rivet, new Vector3(-.105f, .347f, .105f),
                        new Vector3(.132f, .086f, .10f), Leather);
                    At(torso, "WrenchShank", cylinder, new Vector3(-.127f, .394f, .157f),
                        new Vector3(.025f, .142f, .026f), Steel, -22);
                    At(torso, "WrenchJawLeft", cylinder, new Vector3(-.12f, .469f, .166f),
                        new Vector3(.022f, .067f, .025f), Steel, 22);
                    At(torso, "WrenchJawRight", cylinder, new Vector3(-.073f, .463f, .165f),
                        new Vector3(.02f, .064f, .025f), Steel, -21);
                    break;
                case 1:
                    var shieldGrip = Grip(forearmRight, "ShieldArm", .104f);
                    At(shieldGrip, "ShieldBrassRim", shield, Vector3.zero,
                        new Vector3(.255f, .305f, .065f), Brass, -14);
                    At(shieldGrip, "ShieldEnamel", shield, new Vector3(0, .003f, .038f),
                        new Vector3(.213f, .259f, .032f), new Color(.14f, .32f, .59f), -14);
                    At(shieldGrip, "ShieldCrest", gem, new Vector3(0, .02f, .068f),
                        new Vector3(.071f, .115f, .03f), Steel);
                    break;
                case 2:
                case 3:
                    bool royal = pawn.character == 3;
                    var mantle = royal ? new Color(.56f, .12f, .24f) : new Color(.34f, .17f, .62f);
                    var jewel = royal ? new Color(.75f, .23f, .15f) : new Color(.37f, .83f, .95f);
                    At(torso, "Mantle", cape, new Vector3(0, .39f, -.12f),
                        new Vector3(.27f, .32f, .17f), mantle);
                    At(torso, "MantleClasp", rivet, new Vector3(.055f, .50f, .126f),
                        new Vector3(.059f, .046f, .036f), Brass);
                    var grip = Grip(forearmRight, "SceptreGrip", .073f);
                    float length = royal ? .36f : .52f;
                    At(grip, "SceptreShaft", cylinder, new Vector3(.035f, .018f, 0),
                        new Vector3(.028f, length, .027f), royal ? Brass : Leather, 10);
                    At(grip, "SceptreSetting", rivet, new Vector3(0, length * .53f, 0),
                        new Vector3(.096f, .059f, .075f), Brass, 10);
                    At(grip, "SceptreJewel", gem, new Vector3(-.006f, length * .66f, 0),
                        new Vector3(.079f, .105f, .072f), jewel, 10);
                    break;
            }

            if (head == null || pawn.character == 1) return;
            Vector3[] eyes = EyePlacement(pawn);
            if (eyes.Length == 0) return;
            var face = Socket(pawn, head, "FacialDetails");
            foreach (var eye in eyes)
            {
                var location = eye / scale;
                var size = new Vector3(.034f, .049f, .021f);
                At(face, "Eye", rivet, location, size, new Color(.038f, .06f, .10f));
                At(face, "EyeReflection", rivet, location + new Vector3(-.004f, .009f, .012f),
                    Vector3.one * .010f, Color.white);
            }
        }

        private static readonly float[] EyeLines = { .696f, .644f, .525f, .626f };
        private static Vector3[] EyePlacement(RiggedPawnPresentation pawn)
        {
            var vertices = new List<Vector3>();
            foreach (var skin in pawn.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var vertex in skin.sharedMesh.vertices)
                    vertices.Add(pawn.transform.InverseTransformPoint(skin.transform.TransformPoint(vertex)));
            if (vertices.Count == 0) return Array.Empty<Vector3>();

            float bottom = float.MaxValue, top = float.MinValue;
            foreach (var point in vertices)
            {
                bottom = Mathf.Min(bottom, point.y);
                top = Mathf.Max(top, point.y);
            }
            float tall = top - bottom;
            float eyeLine = Mathf.Lerp(bottom, top, EyeLines[pawn.character]);
            var eyePositions = new Vector3[2];
            for (int side = 0; side < eyePositions.Length; side++)
            {
                float x = (side == 0 ? -.073f : .073f) * tall;
                float foremost = float.MinValue;
                foreach (var point in vertices)
                {
                    if (Mathf.Abs(point.x - x) > tall * .022f || Mathf.Abs(point.y - eyeLine) > tall * .023f) continue;
                    foremost = Mathf.Max(foremost, point.z);
                }
                if (foremost == float.MinValue) return Array.Empty<Vector3>();
                eyePositions[side] = new Vector3(x, eyeLine, foremost + tall * .003f);
            }
            return eyePositions;
        }

        private static Transform Socket(RiggedPawnPresentation pawn, Transform bone, string name)
        {
            var socket = new GameObject(name).transform;
            socket.SetPositionAndRotation(pawn.transform.position, pawn.transform.rotation);
            socket.SetParent(bone, true);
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
            cape = Drapery();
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
                float y = (layer - 1.5f) / 3;
                float bevel = layer == 0 || layer == 3 ? .78f : 1f;
                foreach (var point in contour) vertices.Add(path(point * bevel) + depth * y);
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

        private static Mesh Drapery()
        {
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            const int columns = 8, rows = 5;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < columns; j++)
                {
                    float u = j / (columns - 1f);
                    float v = i / (rows - 1f);
                    float fold = Mathf.Sin(u * Mathf.PI * 6) * .084f;
                    vertices.Add(new Vector3((u - .5f) * (1.22f + .62f * v), .39f - v,
                        -.14f - .54f * v + fold * v + Mathf.Pow(Mathf.Abs(u - .5f), 1.4f)));
                    if (i == 0 || j == 0) continue;
                    int index = i * columns + j;
                    int above = index - columns;
                    faces.AddRange(new[] { above - 1, index - 1, index, above - 1, index, above });
                }
            int count = vertices.Count;
            int indexCount = faces.Count;
            for (int i = 0; i < count; i++) vertices.Add(vertices[i] + Vector3.forward * .003f);
            for (int i = 0; i < indexCount; i += 3)
                faces.AddRange(new[] { count + faces[i], count + faces[i + 2], count + faces[i + 1] });
            return MeshFrom("Folded mantle", vertices, faces);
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
