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
        private readonly string[] keys={"character1","character2","muted","vibration","graphicsQuality","musicVolume","effectsVolume"};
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
            var composition = menu.pages[0].transform.Find("PortraitComposition");
            var picture = composition.GetComponent<Image>().sprite;
            Assert.That(picture.name, Is.EqualTo("Home"));
            Assert.That(composition.GetComponent<AspectRatioFitter>().aspectRatio, Is.EqualTo(picture.rect.width / picture.rect.height));
            Assert.That(menu.startButton.image.color.a, Is.Zero);
            Assert.That(menu.GetComponentInChildren<MenuCharacter>(), Is.Null);
            foreach (var text in menu.GetComponentsInChildren<TMPro.TMP_Text>(true))
                Assert.AreSame(menu.catalog.font, text.font, "Menu labels must render in the Persian font");

            GameAudio.Instance.Toggle();
            Assert.True(GameAudio.Instance.Muted);
            float savedVolume = GameAudio.Instance.MusicVolume;
            Press("Settings");
            yield return null;
            var settings = Object.FindObjectOfType<ReferenceSettings>();
            Assert.That(settings.Character.gameObject.activeInHierarchy, Is.False);
            Assert.That(settings.transform.Find("PortraitComposition").GetComponent<Image>().sprite.name, Is.EqualTo("General"));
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
            Assert.NotNull(settings.transform.Find("PortraitComposition/LanguageSelection"));
            settings.Back();
            yield return null;
            Press("Tab1");
            Assert.That(settings.transform.Find("PortraitComposition").GetComponent<Image>().sprite.name, Is.EqualTo("Audio"));
            Press("Tab2");
            Assert.That(settings.transform.Find("PortraitComposition").GetComponent<Image>().sprite.name, Is.EqualTo("Controls"));
            Press("CloseSettings");
            yield return null;
            Press("StartSetup");
            Press("Arcade");
            Assert.That(menu.pages[2].GetComponent<Image>().sprite.name, Is.EqualTo("Characters"));
            Assert.That(menu.pages[2].GetComponentsInChildren<MetalFrameGraphic>(), Is.Empty);
            Press("Character2");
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
                var art = view.transform.Find("PortraitComposition").GetComponent<Image>().sprite;
                Assert.AreSame(win ? catalog.winArt : catalog.characters[character].defeat, art);
                Assert.AreEqual(character, view.Character.character);
                Assert.That(view.Character.gameObject.activeInHierarchy, Is.False);
                Assert.AreEqual(state.scores[0], view.DisplayedTotal);
                Assert.AreEqual(win?"Win":"Lose",view.Character.pose);
                if(win) {
                    var texts=view.GetComponentsInChildren<TMPro.TMP_Text>(true);Assert.AreEqual("+204",texts.Single(t=>t.name=="TimePoints").text);
                    Assert.AreEqual("+270",texts.Single(t=>t.name=="RemainingWallsPoints").text);Assert.AreEqual("+300",texts.Single(t=>t.name=="WinBonusPoints").text);
                    Assert.AreEqual("774",texts.Single(t=>t.name=="TotalScore").text);
                    Assert.AreEqual("01:42",texts.Single(t=>t.name=="TimeCount").text);
                }
                view.GetComponentsInChildren<Button>().Single(b=>b.name=="Accept").onClick.Invoke();
                view.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Cancel").onClick.Invoke();Object.Destroy(view.gameObject);yield return null;
            }
            Assert.AreEqual(8,replays);Assert.AreEqual(8,homes);
        }
    }
}
