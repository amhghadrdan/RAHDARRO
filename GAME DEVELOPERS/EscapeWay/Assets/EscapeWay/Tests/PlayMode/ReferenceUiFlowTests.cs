using System.Collections;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Presentation;
using EscapeWay.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class ReferenceUiFlowTests
    {
        private readonly string[] keys={"character1","character2","muted","vibration","graphicsQuality","musicVolume","effectsVolume","lastMusicVolume","lastEffectsVolume"};
        private bool[] existed;private float[] values;private int quality;
        private static Button Button(string name)=>Object.FindObjectsOfType<Button>().First(b=>b.name==name);
        private static void Press(string name){var button=Button(name);Assert.True(button.interactable,name);button.onClick.Invoke();}
        [UnitySetUp]public IEnumerator Setup()
        {
            existed=keys.Select(PlayerPrefs.HasKey).ToArray();values=keys.Select((key,index)=>index<5?PlayerPrefs.GetInt(key):PlayerPrefs.GetFloat(key)).ToArray();quality=QualitySettings.GetQualityLevel();
            PlayerPrefs.SetInt("character1",3);PlayerPrefs.SetInt("muted",0);
            SceneManager.LoadScene("MainMenu");yield return null;yield return null;GameSession.Instance.Saves.Clear();
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            foreach(var actor in Object.FindObjectsOfType<MenuCharacter>())Object.Destroy(actor.gameObject);
            foreach(var settings in Object.FindObjectsOfType<ReferenceSettings>())Object.Destroy(settings.gameObject);
            foreach(var result in Object.FindObjectsOfType<ReferenceResults>())Object.Destroy(result.gameObject);
            if(GameSession.Instance!=null){GameSession.Instance.Saves.Clear();Object.Destroy(GameSession.Instance.gameObject);}
            if(GameAudio.Instance!=null)Object.Destroy(GameAudio.Instance.gameObject);
            foreach(var diagnostic in Object.FindObjectsOfType<DeviceDiagnostics>())Object.Destroy(diagnostic.gameObject);
            for(int i=0;i<keys.Length;i++){if(!existed[i])PlayerPrefs.DeleteKey(keys[i]);else if(i<5)PlayerPrefs.SetInt(keys[i],(int)values[i]);else PlayerPrefs.SetFloat(keys[i],values[i]);}
            PlayerPrefs.Save();QualitySettings.SetQualityLevel(quality,true);yield return null;
        }
        [UnityTest]public IEnumerator ReferencePagesAreClickableAndKeepLiveSettings()
        {
            var menu = Object.FindObjectOfType<MenuPresenter>();
            var composition = menu.pages[0].transform.Find("Environment/Artwork");
            var picture = composition.GetComponent<RawImage>().texture;
            Assert.That(picture.name, Is.EqualTo("Home").Or.EqualTo("HomeWide"));
            Assert.That(composition.GetComponent<AspectRatioFitter>().aspectRatio, Is.EqualTo((float)picture.width / picture.height));
            Assert.That(menu.startButton.image.color.a, Is.EqualTo(1));
            Assert.That(menu.GetComponentInChildren<MenuCharacter>().RenderedCharacter, Is.EqualTo(3));
            foreach (var text in menu.GetComponentsInChildren<TMPro.TMP_Text>(true))
                Assert.AreSame(menu.catalog.font, text.font, "Menu labels must render in the Persian font");

            GameAudio.Instance.Toggle();
            Assert.True(GameAudio.Instance.Muted);
            float savedVolume = GameAudio.Instance.MusicVolume;
            Press("Settings");
            yield return null;
            var settings = Object.FindObjectOfType<ReferenceSettings>();
            Assert.That(settings.tabs[0].activeSelf, Is.True);
            Assert.True(GameAudio.Instance.Muted, "Opening settings must preserve mute");
            Assert.AreEqual(savedVolume, GameAudio.Instance.MusicVolume);
            settings.music.value = .25f;
            settings.effects.value = .75f;
            Assert.AreEqual(.25f, GameAudio.Instance.MusicVolume);
            Assert.AreEqual(.75f, GameAudio.Instance.EffectsVolume);
            bool vibration = settings.vibration.isOn;
            settings.vibration.isOn = !vibration;
            Assert.AreEqual(!vibration, GamePreferences.Vibration);
            Press("Quality0");
            Assert.AreEqual(0, GamePreferences.Graphics);
            Assert.AreEqual(0, QualitySettings.GetQualityLevel());
            Press("Language");
            Assert.NotNull(settings.transform.Find("LanguageSelection"));
            Press("Cancel");
            Assert.AreEqual("English", Button("Language").GetComponentInChildren<TMPro.TMP_Text>().text);
            Assert.AreEqual("Close settings", Button("CloseSettings").GetComponentInChildren<TMPro.TMP_Text>().text);
            yield return null;
            Press("Language");
            Press("Accept");
            yield return null;
            Press("Tab1");
            Assert.That(settings.tabs[1].activeSelf, Is.True);
            foreach (int percent in new[] { 0, 1, 69, 70, 71, 100 })
            {
                settings.music.value = percent / 100f;
                Assert.That(settings.musicPercent.text, Is.EqualTo(percent + "%"));
                Assert.That(settings.music.fillRect.anchorMax.x, Is.EqualTo(percent / 100f).Within(.001f));
            }
            foreach (int percent in new[] { 0, 1, 79, 80, 81, 100 })
            {
                settings.effects.value = percent / 100f;
                Assert.That(settings.effectsPercent.text, Is.EqualTo(percent + "%"));
                Assert.That(settings.effects.fillRect.anchorMax.x, Is.EqualTo(percent / 100f).Within(.001f));
            }
            settings.music.value = .71f;
            Press("MusicVolumeSwitch");
            Assert.That(GameAudio.Instance.MusicVolume, Is.Zero);
            Press("Tab2");
            Assert.That(settings.tabs[2].activeSelf, Is.True);
            Assert.That(Button("Input2").interactable, Is.EqualTo(SystemInfo.supportsAccelerometer));
            Press("CloseSettings");
            yield return null;
            Press("Settings"); Press("Tab1"); Press("MusicVolumeSwitch");
            Assert.That(GameAudio.Instance.MusicVolume, Is.EqualTo(.71f).Within(.001f));
            Press("CloseSettings");
            yield return null;
            Press("StartSetup"); Press("ViewStages");
            Press("Arcade");
            Press("Character2");
            Assert.That(Button("Character2").transform.Find("SelectedMarker").gameObject.activeSelf, Is.True);
            Assert.That(Button("Character0").transform.Find("SelectedMarker").gameObject.activeSelf, Is.False);
            Press("CharactersNext");
            Assert.That(menu.pages[2].transform.Find("Heading").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText, Does.Contain("ربات"));
            Press("Back");
            Assert.That(menu.pages[2].transform.Find("Heading").GetComponent<RTLTMPro.RTLTextMeshPro>().OriginalText, Does.Contain("شما"));
            Press("CharactersNext");
            Press("Character1");
            Press("CharactersNext");
            Assert.That(PlayerPrefs.GetInt("character1"), Is.EqualTo(2));
            Assert.That(PlayerPrefs.GetInt("character2"), Is.EqualTo(1));
            Assert.That(menu.pages[3].activeSelf, Is.True);
        }
        [UnityTest]public IEnumerator BothResultsUseTheActualMatchCharacterAndVictoryRowsMatchTheFinalScore()
        {
            var menu=Object.FindObjectOfType<MenuPresenter>();var catalog=menu.catalog;int replays=0,homes=0;
            foreach(bool win in new[]{true,false})for(int character=0;character<4;character++) {
                var state=new MatchEngine(new MatchConfig {scoringVersion=1}).State;state.config.characters[0]=character;
                state.phase=MatchPhase.Finished;state.winner=win?0:1;state.finishReason="goal";state.players[0].secondsLeft=102;
                state.scores[0]=MatchScoring.Breakdown(state,0).Total;
                var view=ReferenceResults.Open(menu.transform,catalog,state,()=>replays++,()=>homes++);yield return null;
                Assert.AreEqual(character, view.Character.character);
                Assert.That(view.Character.gameObject.activeInHierarchy, Is.True);
                Assert.AreEqual(state.scores[0], view.DisplayedTotal);
                Assert.AreEqual(win?"Win":"Lose",view.Character.pose);
                if(win) {
                    var texts=view.GetComponentsInChildren<TMPro.TMP_Text>(true);
                    Assert.AreEqual("774",texts.Single(t=>t.name=="TotalScore").text);
                    Assert.That(texts.Single(t=>t.name=="TimeCount").text, Does.Contain("01:42"));
                }
                view.GetComponentsInChildren<Button>().Single(b=>b.name=="Accept").onClick.Invoke();
                view.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Cancel").onClick.Invoke();Object.Destroy(view.gameObject);yield return null;
            }
            Assert.AreEqual(8,replays);Assert.AreEqual(8,homes);
        }
    }
}
