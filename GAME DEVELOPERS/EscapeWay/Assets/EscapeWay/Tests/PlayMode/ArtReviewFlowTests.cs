using System.Collections;
using System.Linq;
using EscapeWay.Application;
using EscapeWay.Infrastructure;
using EscapeWay.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EscapeWay.Tests
{
    public sealed class ArtReviewFlowTests
    {
#if UNITY_EDITOR
        [UnityTest] public IEnumerator ReviewButtonsPlayRealVisualsWithoutCreatingAMatch()
        {
            var previous=GameSession.Instance;var obj=new GameObject("ReviewSmoke").AddComponent<ArtReviewPresenter>();
            obj.catalog=AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>("Assets/EscapeWay/Settings/VisualAssetsV04.asset");
            yield return null;yield return null;
            try
            {
                Assert.That(obj.worldCamera,Is.Not.Null);Assert.That(obj.worldCamera.transform.eulerAngles.x,Is.EqualTo(40).Within(.1f));
                var actor=obj.GetComponentsInChildren<RiggedPawnPresentation>().First();float z=actor.transform.position.z;
                obj.GetComponentsInChildren<Button>().First(b=>b.name=="ReviewWalk").onClick.Invoke();
                yield return new WaitForSecondsRealtime(.15f);Assert.That(actor.transform.position.z,Is.GreaterThan(z+.1f));
                obj.GetComponentsInChildren<Button>().First(b=>b.name=="ReviewThrow").onClick.Invoke();
                yield return new WaitForSecondsRealtime(.1f);Assert.That(obj.transform.Find("Bomb_Standard(Clone)").gameObject.activeSelf,Is.True);
                obj.GetComponentsInChildren<Button>().First(b=>b.name=="ReviewBreak").onClick.Invoke();
                yield return new WaitForSecondsRealtime(.15f);var wall=obj.transform.Find("WallVisual_0");
                Assert.That(wall.Find("IntactWall").gameObject.activeSelf,Is.False);Assert.That(wall.Cast<Transform>().Any(t=>t.name.StartsWith("WallFragment_")),Is.True);
                Assert.That(GameSession.Instance,Is.SameAs(previous));
            }
            finally{Object.Destroy(obj.gameObject);}
            yield return null;
        }
#endif
    }
}
