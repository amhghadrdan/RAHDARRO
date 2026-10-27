using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeWay.Editor
{
    // Real Unity art previews. Runtime scenes/settings are not changed by Capture.
    public static class ChessCameraReview
    {
        private const string Output = "Documentation/ChessCameraReview";

        [Serializable] private sealed class ShotResult
        {
            public string file, pose;
            public int width, height, visibleCells, selectableCells, selectableAnchors;
            public float elevation, yaw, orthographicSize, maximumPickError;
            public bool allBoardCornersVisible, worldInsideUiFreeRegion;
        }

        [Serializable] private sealed class Report
        {
            public string source = "Unity 2022.3 real shared art, materials and lighting";
            public string status = "Visual proposal; not wired into Match or Android build";
            public float horizontalYaw = 25, mainElevation = 52, actionElevation = 45;
            public List<ShotResult> shots = new List<ShotResult>();
        }

        public static void Capture()
        {
            Directory.CreateDirectory(Output);
            var source = AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
            var tower = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EscapeWay/Prefabs/V04/Arena_TowerProposal.prefab");
            if (source == null || tower == null) throw new InvalidOperationException("Prepared V04 assets and tower prefab are required.");
            var sourceFlags = source.hideFlags;
            var towerFlags = tower.hideFlags;
            source.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            tower.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            var report = new Report();
            try
            {
                CaptureShot(source, tower, report, "01-main-52-20x9", 1080, 2400, 52, "Idle", 0);
                CaptureShot(source, tower, report, "02-main-52-16x9", 1080, 1920, 52, "Idle", 0);
                CaptureShot(source, tower, report, "03-bomb-flight-45", 1080, 2400, 45, "Throw", .46f);
                CaptureShot(source, tower, report, "04-wall-destruction-45", 1080, 2400, 45, "Destroy", .30f);
                File.WriteAllText(Output + "/Validation.json", JsonUtility.ToJson(report, true));
                File.WriteAllText(Output + "/README_FA.md",
                    "# پیش‌نمایش دوربین ترکیبی شطرنج سه‌بعدی\n\n" +
                    "خروجی‌ها مستقیماً با Unity و prefab برج، چهار دیوار و شخصیت‌های پروژه رندر شده‌اند. " +
                    "نمای اصلی ارتفاع ۵۲ درجه نسبت به زمین و چرخش افقی ۲۵ درجه دارد؛ نمای اکشن ارتفاع ۴۵ درجه دارد. " +
                    "دوربین در نوبت ربات پشت‌ورو نمی‌شود. هندسهٔ صفحه و مقیاس شخصیت‌ها کشیده نشده‌اند.\n\n" +
                    "این تصاویر نمونهٔ بصری‌اند؛ صحنهٔ Match و APK هنوز این تغییر را دریافت نکرده‌اند. " +
                    "رابط همان منابع موجود پروژه است. انیمیشن‌ها در فریم‌های معین نمونه‌برداری شده‌اند؛ " +
                    "این فایل‌ها آزمایش اجرای مسابقه یا انتقال زندهٔ دوربین نیستند. جهت جلوی +Z مدل‌ها در این پیش‌نمایش رعایت شده است.\n\n" +
                    "Validation.json قاب میدان، دیده‌شدن همهٔ خانه‌ها و برگشت ray به ۸۱ خانه و ۶۴ محل نصب را برای هر تصویر ثبت می‌کند. " +
                    "این بررسی هندسی، جای آزمون لمس روی گوشی و کارایی را نمی‌گیرد.\n");
                Debug.Log("CHESS_CAMERA_REVIEW_COMPLETE " + Output);
            }
            finally
            {
                if (source != null) source.hideFlags = sourceFlags;
                if (tower != null) tower.hideFlags = towerFlags;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.OpenScene("Assets/EscapeWay/Scenes/Bootstrap.unity");
            }
        }

        private static void CaptureShot(VisualAssetCatalog source, GameObject tower, Report report,
            string name, int width, int height, float elevation, string pose, float time)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = UnityEngine.Object.Instantiate(source);
            var settings = UnityEngine.Object.Instantiate(source.presentation);
            catalog.presentation = settings;
            settings.baseYaw = 25;
            settings.elevation = elevation;
            catalog.arena = tower;
            try
            {
                var review = new GameObject("ChessCameraVisualReview").AddComponent<ArtReviewPresenter>();
                review.catalog = catalog;
                review.screen = ArtReviewScreen.Match;
                review.animate = false;
                review.Build(width, height);
                var hero = review.transform.Find("HumanVisual").GetComponent<RiggedPawnPresentation>();
                var bot = review.transform.Find("RobotVisual").GetComponent<RiggedPawnPresentation>();
                var target = review.transform.Find("WallVisual_0");
                // The prepared meshes face native +Z. Do not compensate by reversing board coordinates.
                hero.transform.rotation = Quaternion.LookRotation(pose == "Idle" ? Vector3.forward : Vector3.ProjectOnPlane(target.position - hero.transform.position, Vector3.up));
                bot.transform.rotation = Quaternion.LookRotation(Vector3.back);
                review.SampleFrame(pose, time);
                bool action = pose != "Idle";
                if (action)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var slot = review.canvas.transform.Find("SafeArea/Inventory_" + i);
                        if (slot != null) slot.gameObject.SetActive(false);
                    }
                }
                foreach (var text in review.canvas.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.name == "ReviewTag") text.text = action ? "نمای اکشن • ۴۵ درجه" : "نمای اصلی • ۵۲ درجه";
                    if (text.name == "Turn") text.text = action ? "نمایش اقدام شما • کنترل موقتاً قفل" : "آرکید • نوبت شما";
                    if (text.name == "Caption") text.text = pose == "Throw" ? "پرتاب بمب • دوربین رو به میدان ثابت"
                        : pose == "Destroy" ? "انفجار و تخریب دیوار • نمای نزدیک‌تر" : "نمای شطرنج سه‌بعدی • تمام خانه‌ها در قاب";
                    if (text.name == "Footnote") text.text = "پیش‌نمایش واقعی Unity • طرح دوربین";
                }
                foreach (var pair in new[] { new[] { "ReviewWalk", "حرکت" }, new[] { "ReviewThrow", "بمب" }, new[] { "ReviewBreak", "دیوار" } })
                {
                    var button = review.canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(b => b.name == pair[0]);
                    if (button != null) UiKit.Label(button, pair[1]);
                }
                var freeRegion = action || height < width * 1.9f
                    ? new Rect(.04f, .315f, .92f, .465f)
                    : new Rect(.04f, .315f, .92f, .385f);
                // Fit all actual world bounds, including the full tower, with explicit UI clearance.
                var points = WorldBoundsPoints(review).ToArray();
                FitCamera(review.worldCamera, elevation, 25, width / (float)height, freeRegion, points);
                var result = Validate(review.worldCamera, freeRegion, points);
                result.file = name + ".png";
                result.pose = pose;
                result.width = width;
                result.height = height;
                result.elevation = elevation;
                result.yaw = 25;
                result.orthographicSize = review.worldCamera.orthographicSize;
                Save(review, Output + "/" + result.file, width, height);
                report.shots.Add(result);

                // Clear view of actual meshes for the camera-angle comparison.
                if (name == "01-main-52-20x9" || name == "04-wall-destruction-45")
                {
                    review.canvas.gameObject.SetActive(false);
                    var region = new Rect(.04f, .04f, .92f, .92f);
                    FitCamera(review.worldCamera, elevation, 25, 1, region, points);
                    Save(review, Output + (action ? "/06-action-detail-45.png" : "/05-board-detail-52.png"), 1200, 1200);
                }
                Debug.Log("CHESS_CAMERA_SHOT " + JsonUtility.ToJson(result));
            }
            finally
            {
                // No transient catalog/settings references survive in a saved scene.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                UnityEngine.Object.DestroyImmediate(settings);
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        private static IEnumerable<Vector3> WorldBoundsPoints(ArtReviewPresenter review)
        {
            foreach (var renderer in review.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.gameObject.layer == 31) continue;
                var bounds = renderer.bounds;
                for (int i = 0; i < 8; i++) yield return bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            }
        }

        private static void FitCamera(Camera camera, float elevation, float yaw, float aspect, Rect region, Vector3[] points)
        {
            float e = elevation * Mathf.Deg2Rad, y = yaw * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Sin(y) * Mathf.Cos(e), Mathf.Sin(e), -Mathf.Cos(y) * Mathf.Cos(e));
            var rotation = Quaternion.LookRotation(-offset, Vector3.up);
            camera.transform.rotation = rotation;
            camera.aspect = aspect;
            var inverse = Quaternion.Inverse(rotation);
            var projected = points.Select(p => inverse * p).ToArray();
            float minX = projected.Min(p => p.x), maxX = projected.Max(p => p.x);
            float minY = projected.Min(p => p.y), maxY = projected.Max(p => p.y);
            float size = Mathf.Max((maxX - minX) / (2 * aspect * region.width), (maxY - minY) / (2 * region.height)) * 1.035f;
            camera.orthographicSize = size;
            float centerX = (minX + maxX) * .5f - (region.center.x - .5f) * 2 * size * aspect;
            float centerY = (minY + maxY) * .5f - (region.center.y - .5f) * 2 * size;
            camera.transform.position = rotation * new Vector3(centerX, centerY, -30);
        }

        private static ShotResult Validate(Camera camera, Rect region, Vector3[] points)
        {
            var result = new ShotResult { allBoardCornersVisible = true, worldInsideUiFreeRegion = true };
            foreach (var point in points)
                if (!region.Contains((Vector2)camera.WorldToViewportPoint(point))) result.worldInsideUiFreeRegion = false;
            foreach (float x in new[] { -5.25f, 5.25f }) foreach (float z in new[] { -5.25f, 5.25f })
                if (!region.Contains((Vector2)camera.WorldToViewportPoint(new Vector3(x, .28f, z)))) result.allBoardCornersVisible = false;
            var plane = new Plane(Vector3.up, new Vector3(0, .17f, 0));
            for (int x = 0; x < 9; x++) for (int y = 0; y < 9; y++)
            {
                var world = new Vector3(x - 4, .17f, y - 4);
                var viewport = camera.WorldToViewportPoint(world);
                if (region.Contains((Vector2)viewport)) result.visibleCells++;
                var ray = camera.ViewportPointToRay(viewport);
                if (!plane.Raycast(ray, out float distance)) continue;
                var picked = ray.GetPoint(distance);
                result.maximumPickError = Mathf.Max(result.maximumPickError, Vector3.Distance(world, picked));
                if (Mathf.FloorToInt(picked.x + 4.5f) == x && Mathf.FloorToInt(picked.z + 4.5f) == y) result.selectableCells++;
            }
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++)
            {
                var world = new Vector3(x - 3.5f, .17f, y - 3.5f);
                var ray = camera.ViewportPointToRay(camera.WorldToViewportPoint(world));
                if (!plane.Raycast(ray, out float distance)) continue;
                var picked = ray.GetPoint(distance);
                if (Mathf.RoundToInt(picked.x + 3.5f) == x && Mathf.RoundToInt(picked.z + 3.5f) == y) result.selectableAnchors++;
            }
            if (!result.allBoardCornersVisible || !result.worldInsideUiFreeRegion || result.visibleCells != 81 || result.selectableCells != 81 || result.selectableAnchors != 64)
                throw new InvalidOperationException("Camera framing/picking review failed: " + JsonUtility.ToJson(result));
            return result;
        }

        private static void Save(ArtReviewPresenter review, string path, int width, int height)
        {
            var old = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24) { antiAliasing = 2 };
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                rt.Create();
                review.worldCamera.targetTexture = rt;
                review.worldCamera.aspect = width / (float)height;
                review.worldCamera.Render();
                if (review.canvas.gameObject.activeSelf)
                {
                    review.uiCamera.targetTexture = rt;
                    review.uiCamera.aspect = width / (float)height;
                    Canvas.ForceUpdateCanvases();
                    review.uiCamera.Render();
                }
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                review.worldCamera.targetTexture = null;
                review.uiCamera.targetTexture = null;
                RenderTexture.active = old;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
