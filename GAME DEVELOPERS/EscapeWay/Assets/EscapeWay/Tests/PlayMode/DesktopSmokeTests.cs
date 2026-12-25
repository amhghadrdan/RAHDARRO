using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class DesktopSmokeTests
    {
        private static IEnumerator Wait(Func<bool> ready, string description)
        {
            double end = Time.realtimeSinceStartupAsDouble + 20;
            while (!ready() && Time.realtimeSinceStartupAsDouble < end) yield return null;
            Assert.IsTrue(ready(), description);
        }
        private static void Press(string name)
        {
            var button = UnityEngine.Object.FindObjectsOfType<Button>().Single(b => b.name == name);
            Assert.IsTrue(button.interactable, name);
            button.onClick.Invoke();
        }

        private static void Capture(string path, int height = 960)
        {
            const int width = 540;
            var board = UnityEngine.Object.FindObjectOfType<SoloBoardView>();
            var target = new RenderTexture(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas).ToArray();
            var modes = canvases.Select(c => c.renderMode).ToArray();
            var cameras = canvases.Select(c => c.worldCamera).ToArray();
            var distances = canvases.Select(c => c.planeDistance).ToArray();
            var layers = new Dictionary<Transform, int>();
            var overlay = new GameObject("SmokeCaptureCamera").AddComponent<Camera>();
            overlay.enabled = false; overlay.orthographic = true;
            overlay.transform.position = new Vector3(0, 0, -50);
            overlay.nearClipPlane = .1f; overlay.farClipPlane = 10;
            overlay.clearFlags = CameraClearFlags.Depth; overlay.cullingMask = 1 << 30;
            overlay.targetTexture = target; overlay.aspect = (float)width / height;
            try
            {
                target.Create();
                if (board != null) board.Refit(width, height, new Rect(0, 0, width, height));
                foreach (var camera in UnityEngine.Object.FindObjectsOfType<Camera>()
                    .Where(c => c.enabled && c.targetTexture == null).OrderBy(c => c.depth))
                {
                    float aspect = camera.aspect;
                    try { camera.targetTexture = target; camera.aspect = (float)width / height; camera.Render(); }
                    finally { camera.targetTexture = null; camera.aspect = aspect; }
                }
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = overlay; canvas.planeDistance = 1;
                    foreach (var child in canvas.GetComponentsInChildren<Transform>(true))
                    { layers[child] = child.gameObject.layer; child.gameObject.layer = 30; }
                }
                foreach (var portrait in UnityEngine.Object.FindObjectsOfType<MenuCharacter>()) portrait.RenderForReview();
                Canvas.ForceUpdateCanvases(); overlay.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                Assert.Greater(pixels.GetPixels32().Select(c => ((int)c.r << 16) | ((int)c.g << 8) | c.b).Distinct().Take(32).Count(),
                    16, "Rendered game must contain visible pixels, not an empty frame");
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                for (int i = 0; i < canvases.Length; i++)
                { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cameras[i]; canvases[i].planeDistance = distances[i]; }
                foreach (var item in layers) item.Key.gameObject.layer = item.Value;
                if (board != null) board.Refit(Screen.width, Screen.height, Screen.safeArea);
                RenderTexture.active = previous; overlay.targetTexture = null;
                target.Release(); UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(overlay.gameObject);
            }
        }

        [UnityTest] public IEnumerator BootstrapRendersMenuAndStartsAnInteractiveMatch()
        {
            string output = Path.GetFullPath("Builds/Smoke");
            Directory.CreateDirectory(output);
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return Wait(() => SceneManager.GetActiveScene().name == "MainMenu" &&
                UnityEngine.Object.FindObjectOfType<MenuPresenter>() != null, "Bootstrap must load MainMenu");
            yield return null; yield return null;
            var menu = UnityEngine.Object.FindObjectOfType<MenuPresenter>();
            var scenery = menu.pages[0].transform.Find("Environment/Artwork").GetComponent<RawImage>();
            Assert.That(scenery.texture.name, Is.EqualTo("Home").Or.EqualTo("HomeWide"));
            Assert.That(menu.pages[0].GetComponentInChildren<MenuCharacter>().RenderedCharacter, Is.InRange(0, 3));
            Assert.IsTrue(GameSession.Instance.Saves.PathName.StartsWith(
                Path.GetFullPath(Environment.GetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR") ?? UnityEngine.Application.persistentDataPath)));
            Capture(Path.Combine(output, "menu.png"));
            yield return null; yield return null;
            Press("StartSetup"); Press("ViewStages"); Press("Competitive"); Press("CharactersNext"); Press("CharactersNext"); Press("StartMatch");
            yield return Wait(() => UnityEngine.Object.FindObjectOfType<SoloMatchPresenter>() != null, "StartMatch must load the board");
            yield return Wait(() => GameSession.Instance.ClockArmed && !GameSession.Instance.Busy, "Match must accept input");
            var ui = UnityEngine.Object.FindObjectOfType<SoloMatchPresenter>();
            Assert.NotNull(ui.board.boardCamera);
            Assert.Greater(ui.board.GetComponentsInChildren<Renderer>().Length, 0);
            GameSession.Instance.SetPaused(true);
            Capture(Path.Combine(output, "match.png"));
            yield return Wait(() => File.Exists(Path.Combine(output, "match.png")) &&
                File.Exists(Path.Combine(output, "menu.png")), "Rendered screenshots must be written");
            Debug.Log("ESCAPE_DESKTOP_SMOKE_SUCCESS " + UnityEngine.Application.platform + " " + output);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (GameSession.Instance != null) { GameSession.Instance.Saves.Clear(); UnityEngine.Object.Destroy(GameSession.Instance.gameObject); }
            if (GameAudio.Instance != null) UnityEngine.Object.Destroy(GameAudio.Instance.gameObject);
            foreach (var diagnostic in UnityEngine.Object.FindObjectsOfType<DeviceDiagnostics>()) UnityEngine.Object.Destroy(diagnostic.gameObject);
            yield return null;
        }
    }
}
