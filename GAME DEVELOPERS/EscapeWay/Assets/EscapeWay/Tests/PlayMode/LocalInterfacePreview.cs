using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EscapeWay.Tests
{
    public class LocalInterfacePreview
    {
        private string savedDirectory;
        private readonly string[] keys = { "character1", "character2" };
        private bool[] existed;
        private int[] values;
        [UnitySetUp] public IEnumerator IsolateProfile()
        {
            savedDirectory = Environment.GetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR");
            Environment.SetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR", Path.Combine(Path.GetTempPath(), "EscapeWayInterface-" + Guid.NewGuid().ToString("N")));
            existed = keys.Select(PlayerPrefs.HasKey).ToArray();
            values = keys.Select(key => PlayerPrefs.GetInt(key)).ToArray();
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
        }
        [UnityTearDown] public IEnumerator RestoreProfile()
        {
            if (GameSession.Instance != null) Object.Destroy(GameSession.Instance.gameObject);
            if (GameAudio.Instance != null) Object.Destroy(GameAudio.Instance.gameObject);
            yield return null;
            Environment.SetEnvironmentVariable("ESCAPEWAY_TEST_DATA_DIR", savedDirectory);
            for (int i = 0; i < keys.Length; i++)
                if (existed[i]) PlayerPrefs.SetInt(keys[i], values[i]); else PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
        }
        static void Press(string name)
        {
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == name);
            Assert.That(button.interactable, Is.True, name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var click = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(click, hits);
            Assert.That(hits, Is.Not.Empty, name);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button), name);
            ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
        }
        static void Shot(string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            Directory.CreateDirectory("Library/InterfaceReview");
            typeof(DesktopSmokeTests).GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,new object[]{Path.GetFullPath("Library/InterfaceReview/"+name+".png")});
        }
        [UnityTest] public IEnumerator CheckScreens()
        {
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return null;
            Shot("Title");
            float menuDeadline = Time.realtimeSinceStartup + 15;
            while (Object.FindFirstObjectByType<MenuPresenter>() == null && Time.realtimeSinceStartup < menuDeadline) yield return null;
            yield return null;
            var m = Object.FindFirstObjectByType<MenuPresenter>();
            Assert.That(m, Is.Not.Null);
            var catalog = m.catalog;
            Shot("Home");
            Press("Guide");yield return null;Shot("Rules");Press("Accept");yield return null;
            Press("Shop");yield return null;Shot("Shop");Press("Back");yield return null;
            Press("Stats");yield return null;Press("Accept");yield return null;Shot("Credits");Press("Continue");yield return null;
            Press("Settings");yield return null;Shot("General");Press("Tab1");yield return null;Shot("Audio");Press("Tab2");yield return null;Shot("Controls");Press("CloseSettings");yield return null;
            Press("StartSetup");yield return null;Shot("Mode");Press("Campaign");yield return null;Shot("Maps");Press("Back");yield return null;
            Press("Competitive");yield return null;Shot("Characters");
            Press("Character2");yield return null;Shot("CharacterSelected");
            Press("CharactersNext");yield return null;Shot("Opponent");
            Press("CharactersNext");yield return null;Shot("Setup");
            Press("Time");yield return null;Shot("SetupChanged");
            Press("Time");Press("Time");
            for(int i=0;i<5;i++){
                var state=new MatchEngine(new MatchConfig{scoringVersion=1,progressionLevel=1}).State;state.phase=MatchPhase.Finished;state.winner=i==4?0:1;state.config.characters[0]=i%4;
                var result=ReferenceResults.Open(m.transform,catalog,state,null,null,125);yield return null;
                Shot(i==4?"Win":"Defeat"+i);Object.Destroy(result.gameObject);yield return null;
            }
            Press("StartMatch");
            Assert.That(Object.FindFirstObjectByType<MatchLoading>(), Is.Not.Null);
            yield return null;
            Shot("Loading");
            float deadline = Time.realtimeSinceStartup + 20;
            while (Object.FindFirstObjectByType<SoloMatchPresenter>() == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Match"));
            Assert.That(Object.FindFirstObjectByType<SoloMatchPresenter>(), Is.Not.Null);
            yield return new WaitForSecondsRealtime(1);
            Press("Pause");yield return null;Shot("Pause");Press("Accept");yield return null;
            Assert.False(GameSession.Instance.Paused);
        }
    }
}
