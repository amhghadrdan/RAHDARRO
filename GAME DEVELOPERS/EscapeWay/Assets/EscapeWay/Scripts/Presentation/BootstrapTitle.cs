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
            var art = GetComponent<GameSession>().catalog.titleArt;
            if (art != null)
            {
                UiKit.BackgroundCamera();
                var safe = UiKit.CreateCanvas("TitleScreen");
                safe.parent.Find("Stars").gameObject.SetActive(false);
                ReferencePicture.Create(safe, "Title", art);
                yield return new WaitForSecondsRealtime(.8f);
            }
            SceneManager.LoadScene("MainMenu");
        }
    }
}
