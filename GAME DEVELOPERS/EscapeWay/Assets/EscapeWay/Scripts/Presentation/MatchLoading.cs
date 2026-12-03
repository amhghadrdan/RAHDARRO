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
        private RectTransform fill;
        private TMP_Text progressValue;

        public static void Open(Transform parent, GameCatalog catalog)
        {
            if (parent.GetComponentInChildren<MatchLoading>() != null) return;
            UiKit.Catalog = catalog;
            var page = UiKit.ScreenPanel(parent, "MatchLoading", "آماده‌سازی مسابقه");
            var loading = page.gameObject.AddComponent<MatchLoading>();
            var art = catalog.loadingUI?.transform.Find("Frame")?.GetComponent<Image>()?.sprite;
            UiKit.ArtCrop(page, "ArenaArtwork", art, new Rect(.233f, .238f, .535f, .748f), .04f, .31f, .96f, .805f);
            var track = UiKit.PanelAt(page, "EmptyTrack", .085f, .199f, .915f, .242f, UiKit.Panel);
            var well = UiKit.PanelAt(track.transform, "Well", .022f, .17f, .978f, .83f, UiKit.Navy, false);
            var progress = UiKit.PanelAt(well.transform, "Fill", 0, 0, 0, 1, UiKit.Gold, false);
            progress.sprite = null;
            loading.fill = progress.rectTransform;
            loading.progressValue = UiKit.Text(page, "LoadingValue", "", .25f, .108f, .75f, .184f, 52, UiKit.Cyan, false);
            loading.SetProgress(0);
        }

        private IEnumerator Start()
        {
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
            value = Mathf.Clamp01(value);
            fill.gameObject.SetActive(value > 0);
            fill.anchorMax = new Vector2(value, 1);
            progressValue.text = $"{Mathf.RoundToInt(value * 100)}%";
        }
    }
}
