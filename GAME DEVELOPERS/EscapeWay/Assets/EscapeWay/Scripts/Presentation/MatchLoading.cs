using System.Collections;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class MatchLoading : MonoBehaviour
    {
        private RawImage progressArt;
        private TMP_Text progressValue;
        private static readonly Rect Bar = new Rect(.281f, .842f, .444f, .041f);

        public static void Open(Transform parent, GameCatalog catalog)
        {
            if (parent.GetComponentInChildren<MatchLoading>() != null) return;
            Instantiate(catalog.loadingUI, parent, false);
        }

        private IEnumerator Start()
        {
            var frame = transform.Find("Frame");
            var art = frame.GetComponent<Image>().sprite;
            ReferencePicture.Patch(frame, "EmptyTrack", art, new Rect(.647f, .842f, .044f, .041f), Bar);
            progressArt = ReferencePicture.Patch(frame, "ProgressArt", art, new Rect(.412f, .842f, .081f, .041f), Bar);
            progressValue = ReferencePicture.Value(frame, "LoadingValue", art,
                new Rect(.473f, .899f, .057f, .041f), new Rect(.538f, .899f, .057f, .041f), "", .95f);
            SetProgress(0);
            yield return null;
            var load = SceneManager.LoadSceneAsync("Match");
            load.allowSceneActivation = false;
            while (load.progress < .9f)
            {
                SetProgress(load.progress / .9f);
                yield return null;
            }
            SetProgress(1);
            yield return new WaitForSecondsRealtime(.25f);
            load.allowSceneActivation = true;
        }

        private void SetProgress(float value)
        {
            progressArt.gameObject.SetActive(value > 0);
            ReferencePicture.Place(progressArt.rectTransform, new Rect(Bar.x, Bar.y, Bar.width * value, Bar.height));
            ReferencePicture.UpdateValue(progressValue, Mathf.RoundToInt(value * 100) + "%", "");
        }
    }
}
