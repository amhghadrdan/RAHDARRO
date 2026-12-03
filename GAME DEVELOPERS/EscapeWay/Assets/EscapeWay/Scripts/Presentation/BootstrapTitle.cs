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
            UiKit.Catalog = GetComponent<GameSession>().catalog;
            UiKit.BackgroundCamera();
            var safe = UiKit.CreateCanvas("TitleScreen");
            safe.parent.Find("Stars").gameObject.SetActive(false);
            PortalTheme.Background(safe, "Home");
            PortalTheme.Shade(safe, "Horizon", .58f, 1, Color.clear, new Color(.02f, .09f, .16f, .45f));
            var aura = UiKit.Rect(safe, "OpeningPortal", .30f, .38f, .70f, .73f).gameObject.AddComponent<PortalLight>();
            aura.raycastTarget = false;
            PortalTheme.Logo(safe, .09f, .72f, .91f, .96f);
            PortalTheme.Entrance(safe, 0);
            yield return new WaitForSecondsRealtime(.8f);
            SceneManager.LoadScene("MainMenu");
        }
    }
}
