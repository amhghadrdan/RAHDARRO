#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeWay.Tests
{
    public sealed class EditableUIFlowTests
    {
        [UnityTest]
        public IEnumerator PlayReusesAuthoredObjectsAndPreservesLayoutAndLighting()
        {
            SceneManager.LoadScene("MainMenu");yield return null;yield return null;
            var menu=Object.FindObjectOfType<MenuPresenter>();var catalog=menu.catalog;menu.GetComponentInParent<Canvas>().gameObject.SetActive(false);
            var config=catalog.balance.CreateConfig(MatchMode.Arcade);config.solo=true;config.firstPlayer=0;config.characters=new[]{3,2};config.progressionLevel=3;
            GameSession.Instance.NewMatch(config);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EscapeWay/Prefabs/V04/SoloMatch.prefab");
            var root=Object.Instantiate(prefab);var presenter=root.GetComponent<SoloMatchPresenter>();var board=presenter.board;
            var human=(RectTransform)root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="Human");
            var min=new Vector2(.07f,.12f);var max=new Vector2(.93f,.18f);human.anchorMin=min;human.anchorMax=max;
            var light=board.transform.Find("KeyLight").GetComponent<Light>();light.intensity=.73f;
            var action=root.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Move");var actionId=action.GetEntityId();
            yield return null;yield return null;
            Assert.That(presenter.board,Is.SameAs(board),"Play must keep the saved arena");
            Assert.That(root.GetComponentsInChildren<Canvas>(true).Length,Is.EqualTo(1),"Play must not duplicate the HUD");
            Assert.That(root.GetComponentsInChildren<SoloBoardView>(true).Length,Is.EqualTo(1));
            Assert.That(human.anchorMin,Is.EqualTo(min));Assert.That(human.anchorMax,Is.EqualTo(max));Assert.That(light.intensity,Is.EqualTo(.73f));
            Assert.That(root.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Move").GetEntityId(),Is.EqualTo(actionId));
            Assert.That(board.pawns[0].character,Is.EqualTo(3));Assert.That(board.pawns[1].character,Is.EqualTo(2));
            Assert.That(root.GetComponentsInChildren<RTLTMPro.RTLTextMeshPro>().Single(t=>t.name=="MatchLevel").OriginalText,Is.EqualTo("سطح 3"));
            Assert.That(board.transform.Find("SharedGameArena").GetComponentsInChildren<Renderer>().Any(r=>r.name.StartsWith("Front_")),Is.True,"The saved arena must adapt to the current progression environment");
            Assert.That(board.physicalDice.FaceUpValue(0),Is.EqualTo(1));
            Object.Destroy(root);yield return null;
        }
        [UnityTest]
        public IEnumerator SavedVictoryPrefabBindsCurrentExperienceAndPromotion()
        {
            SceneManager.LoadScene("MainMenu");yield return null;yield return null;
            var menu=Object.FindObjectOfType<MenuPresenter>();var catalog=menu.catalog;
            var config=catalog.balance.CreateConfig(MatchMode.Competitive);config.progressionLevel=1;
            var state=new MatchEngine(config).State;state.phase=MatchPhase.Finished;state.winner=0;
            var result=ReferenceResults.Open(menu.transform,catalog,state,null,null,100);yield return null;
            var text = result.GetComponentsInChildren<TMPro.TMP_Text>();
            Assert.That(text.Single(t => t.name == "ExperienceValue").text, Is.EqualTo("+25"));
            Assert.That(text.Single(t => t.name == "PreviousLevel").text, Is.EqualTo("Lv. 1"));
            Assert.That(text.Single(t => t.name == "CurrentLevel").text, Is.EqualTo("Lv. 2"));
            Object.Destroy(result.gameObject);yield return null;
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach(var view in Object.FindObjectsOfType<SoloMatchPresenter>())Object.Destroy(view.gameObject);
            if(GameSession.Instance!=null){GameSession.Instance.Saves.Clear();Object.Destroy(GameSession.Instance.gameObject);}
            if(GameAudio.Instance!=null)Object.Destroy(GameAudio.Instance.gameObject);
            foreach(var diagnostic in Object.FindObjectsOfType<DeviceDiagnostics>())Object.Destroy(diagnostic.gameObject);
            yield return null;
        }
    }
}
#endif
