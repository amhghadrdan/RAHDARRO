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
        [UnityTest]public IEnumerator SelectedCharacterTracksMenuAndSettingsAndEverySettingWorks()
        {
            var menu=Object.FindObjectOfType<MenuPresenter>();Assert.AreEqual(3,menu.GetComponentInChildren<MenuCharacter>().RenderedCharacter);
            foreach(var text in menu.GetComponentsInChildren<TMPro.TMP_Text>(true))Assert.AreSame(menu.catalog.font,text.font,"All persisted menu labels must keep the Persian font");
            var triangle=menu.startButton.GetComponentInChildren<PlayTriangleGraphic>();Assert.NotNull(triangle.GetComponent<CanvasRenderer>());
            var ratio=menu.pages[0].GetComponentInChildren<AspectRatioFitter>();Assert.AreEqual(9f/16,ratio.aspectRatio);
            GameAudio.Instance.Toggle();Assert.True(GameAudio.Instance.Muted);float savedVolume=GameAudio.Instance.MusicVolume;
            Press("Settings");yield return null;var settings=Object.FindObjectOfType<ReferenceSettings>();Assert.AreEqual(3,settings.Character.RenderedCharacter);
            Assert.True(GameAudio.Instance.Muted,"Opening settings must preserve mute");Assert.AreEqual(savedVolume,GameAudio.Instance.MusicVolume);
            settings.music.value=.25f;settings.effects.value=.75f;Assert.AreEqual(.25f,GameAudio.Instance.MusicVolume);Assert.AreEqual(.75f,GameAudio.Instance.EffectsVolume);
            bool vibration=settings.vibration.isOn;settings.vibration.isOn=!vibration;Assert.AreEqual(!vibration,GamePreferences.Vibration);
            Press("Quality0");Assert.AreEqual(0,GamePreferences.Graphics);Assert.AreEqual(0,QualitySettings.GetQualityLevel());
            Press("Language");Assert.NotNull(settings.transform.Find("PortraitComposition/LanguageSelection"));settings.Back();yield return null;
            Press("CloseSettings");yield return null;yield return null;Assert.AreEqual(3,menu.GetComponentInChildren<MenuCharacter>().RenderedCharacter);
            Press("StartSetup");Press("Arcade");
            var selection=Object.FindObjectsOfType<Button>().First(b=>b.name=="Character2"&&b.transform.parent.name=="Player0Selection");selection.onClick.Invoke();
            Press("Back");Press("Back");yield return null;Assert.AreEqual(2,menu.GetComponentInChildren<MenuCharacter>().RenderedCharacter);
            Press("Settings");yield return null;Assert.AreEqual(2,Object.FindObjectOfType<ReferenceSettings>().Character.RenderedCharacter);
            foreach(var icon in Object.FindObjectsOfType<ReferenceIconGraphic>())Assert.NotNull(icon.GetComponent<CanvasRenderer>());
        }
        [UnityTest]public IEnumerator BothResultsUseTheActualMatchCharacterAndVictoryRowsMatchTheFinalScore()
        {
            var menu=Object.FindObjectOfType<MenuPresenter>();var catalog=menu.catalog;int replays=0,homes=0;
            foreach(bool win in new[]{true,false})for(int character=0;character<4;character++) {
                var state=new MatchEngine(new MatchConfig {scoringVersion=1}).State;state.config.characters[0]=character;
                state.phase=MatchPhase.Finished;state.winner=win?0:1;state.finishReason="goal";state.players[0].secondsLeft=102;
                state.scores[0]=MatchScoring.Breakdown(state,0).Total;
                var view=ReferenceResults.Open(menu.transform,catalog,state,()=>replays++,()=>homes++);yield return null;
                Assert.AreEqual(character,view.Character.RenderedCharacter);Assert.AreEqual(state.scores[0],view.DisplayedTotal);
                Assert.AreEqual(win?"Win":"Lose",view.Character.pose);
                if(win) {
                    var texts=view.GetComponentsInChildren<TMPro.TMP_Text>();Assert.AreEqual("+204",texts.Single(t=>t.name=="TimePoints").text);
                    Assert.AreEqual("+270",texts.Single(t=>t.name=="RemainingWallsPoints").text);Assert.AreEqual("+300",texts.Single(t=>t.name=="WinBonusPoints").text);
                    Assert.AreEqual("774",texts.Single(t=>t.name=="TotalScore").text);
                    Assert.AreEqual("01:42",texts.Single(t=>t.name=="TimeCount").text);
                }
                view.GetComponentsInChildren<Button>().Single(b=>b.name=="Accept").onClick.Invoke();
                view.GetComponentsInChildren<Button>().Single(b=>b.name=="Cancel").onClick.Invoke();Object.Destroy(view.gameObject);yield return null;
            }
            Assert.AreEqual(8,replays);Assert.AreEqual(8,homes);
        }
    }
}
