using System.Collections;
using EscapeWay.Application;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeWay.Presentation
{
    [RequireComponent(typeof(GameSession))]
    public sealed class BootstrapTitle : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var catalog = GetComponent<GameSession>().catalog;
            UiKit.Catalog = catalog;
            var camera = UiKit.BackgroundCamera();
            camera.gameObject.AddComponent<AudioListener>();
            GameAudio.Ensure(catalog);
            var safe = UiKit.CreateCanvas("TitleScreen");
            safe.parent.Find("Stars").gameObject.SetActive(false);
            var courtyard = PortalCourtyard.Build(safe);
            PortalTheme.Shade(safe, "Horizon", .72f, 1, Color.clear, new Color(.02f, .09f, .16f, .5f));
            var shadow = UiKit.Rect(safe, "ContactShadow", .14f, .157f, .48f, .206f).gameObject.AddComponent<PortalLight>();
            shadow.shadow = true;
            shadow.raycastTarget = false;
            int character = Mathf.Clamp(PlayerPrefs.GetInt("character1", 0), 0, catalog.characters.Length - 1);
            var cast = ReferenceSkin.Character(safe, catalog.visuals, character, "Idle", .03f, .16f, .58f, .61f);
            courtyard.Character = cast;
            PortalTheme.Logo(safe, .09f, .725f, .91f, .953f);
            var logo = safe.Find("Logo");
            PortalTheme.Responsive(safe, wide =>
            {
                courtyard.Frame(wide);
                PortalTheme.Place(logo, wide ? .27f : .09f, wide ? .74f : .725f, wide ? .74f : .91f, .963f);
                PortalTheme.Place(cast, wide ? .115f : .03f, .16f, wide ? .449f : .58f, wide ? .69f : .61f);
                PortalTheme.Place(shadow, wide ? .205f : .14f, wide ? .16f : .157f, wide ? .36f : .48f, wide ? .211f : .206f);
            });
            var next = SceneManager.LoadSceneAsync("MainMenu");
            next.allowSceneActivation = false;
            yield return new WaitForSecondsRealtime(.65f);
            next.allowSceneActivation = true;
        }
    }
}
