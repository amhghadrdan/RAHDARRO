using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeWay.Tests
{
    public sealed class PhysicalDicePresentationTests
    {
        private GameObject root;
        private Camera camera;
        private PhysicalDicePresentation dice;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("PhysicalDiceTest");
            camera = new GameObject("DiceTestCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.orthographic = true;
            camera.orthographicSize = 9;
            camera.aspect = .45f;
            var catalog = AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
            Assert.That(catalog, Is.Not.Null);
            dice = new GameObject("DiceTestPresentation").AddComponent<PhysicalDicePresentation>();
            dice.transform.SetParent(root.transform, false);
            dice.Build(catalog, camera);
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(root); }

        [Test]
        public void EveryRollCombinationSettlesWithCorrectGeometricTopFaces()
        {
            for (int first = 1; first <= 6; first++) for (int second = 1; second <= 6; second++)
            {
                dice.SampleRoll(0, first, second);
                Assert.That(dice.IsRolling, Is.True);
                dice.SampleRoll(.36f, first, second);
                dice.SampleRoll(.81f, first, second);
                dice.SampleRoll(1, first, second);
                Assert.That(dice.IsRolling, Is.False);
                Assert.That(dice.FirstValue, Is.EqualTo(first));
                Assert.That(dice.SecondValue, Is.EqualTo(second));
                Assert.That(dice.FaceUpValue(0), Is.EqualTo(first));
                Assert.That(dice.FaceUpValue(1), Is.EqualTo(second));
                Assert.That(Vector3.Dot(dice.DieTransform(0).localRotation * PhysicalDicePresentation.LocalFaceNormal(first), Vector3.up), Is.GreaterThan(.9999f));
                Assert.That(Vector3.Dot(dice.DieTransform(1).localRotation * PhysicalDicePresentation.LocalFaceNormal(second), Vector3.up), Is.GreaterThan(.9999f));
            }
        }

        [Test]
        public void TraditionalOppositeFacesAddToSeven()
        {
            for (int value = 1; value <= 6; value++)
                Assert.That(Vector3.Dot(PhysicalDicePresentation.LocalFaceNormal(value),
                    PhysicalDicePresentation.LocalFaceNormal(7 - value)), Is.EqualTo(-1).Within(.00001f));
        }

        [Test]
        public void PresentingAndTumblingNeverConsumesUnityRandomState()
        {
            var before = UnityEngine.Random.state;
            for (int step = 0; step <= 100; step++) dice.SampleRoll(step / 100f, 3, 6);
            dice.ShowResult(4, 2);
            Assert.That(UnityEngine.Random.state, Is.EqualTo(before));
        }

        [Test]
        public void RestoredResultAndVisibilityDoNotChangeSelectedFaces()
        {
            dice.ShowResult(6, 2);
            dice.SetVisible(false);
            Assert.That(dice.Visible, Is.False);
            Assert.That(dice.IsRolling, Is.False);
            dice.SetVisible(true);
            Assert.That(dice.Visible, Is.True);
            Assert.That(dice.FaceUpValue(0), Is.EqualTo(6));
            Assert.That(dice.FaceUpValue(1), Is.EqualTo(2));
            var center = camera.ViewportToScreenPoint(new Vector3(dice.ViewportAnchor.x, dice.ViewportAnchor.y));
            Assert.That(dice.ContainsScreenPoint(center), Is.True);
            Assert.That(dice.ContainsScreenPoint(camera.ViewportToScreenPoint(new Vector3(.1f, .1f))), Is.False);
            dice.SetVisible(false);
            Assert.That(dice.ContainsScreenPoint(center), Is.False);
        }

        [Test]
        public void DiceUseRealBeveledMeshesAllPipFacesAndSerializedMaterialShaders()
        {
            for (int index = 0; index < 2; index++)
            {
                var die = dice.DieTransform(index);
                var body = die.Find("BeveledIvoryBody").GetComponent<MeshFilter>().sharedMesh;
                var pips = die.Find("AllSixEngravedFaces").GetComponent<MeshFilter>().sharedMesh;
                Assert.That(body.vertexCount, Is.GreaterThan(100));
                Assert.That((body.bounds.size - Vector3.one).sqrMagnitude, Is.LessThan(.000001f));
                Assert.That(pips.triangles.Length / 3, Is.EqualTo(21 * 16));
                var pipNormals = pips.normals;
                for (int value = 1; value <= 6; value++)
                {
                    int faceVertices = 0;
                    foreach (var normal in pipNormals)
                        if (Vector3.Dot(normal, PhysicalDicePresentation.LocalFaceNormal(value)) > .999f) faceVertices++;
                    // Each geometric pip has a center plus a closed 17-vertex circular boundary.
                    Assert.That(faceVertices, Is.EqualTo(value * 18), "Pip count on geometric face " + value);
                }
                foreach (var renderer in die.GetComponentsInChildren<MeshRenderer>())
                {
                    Assert.That(renderer.sharedMaterial.shader, Is.Not.Null);
                    Assert.That(renderer.sharedMaterial.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"));
                }
                Assert.That(die.GetComponentsInChildren<Collider>().Length, Is.Zero);
                Assert.That(die.GetComponentsInChildren<Rigidbody>().Length, Is.Zero);
            }
        }
    }
}
