using System.Collections;
using EscapeWay.Application;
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
            var page = UiKit.ScreenPanel(parent, "MatchLoading", "گذر به میدان");
            var loading = page.gameObject.AddComponent<MatchLoading>();
            var stage = GameSession.Instance?.Engine?.State.config.campaign;
            var art = PortalTheme.Texture("Loading") ?? (stage == null ? PortalTheme.Texture("Home") : PortalTheme.World(stage.environment));
            var frame = UiKit.PanelAt(page, "LoadingFrame", .065f, .295f, .935f, .83f, PortalTheme.Ink);
            PortalTheme.Picture(frame.transform, "ArenaArtwork", art, .025f, .033f, .975f, .967f, false);
            frame.color = new Color(.024f, .087f, .13f, .82f);
            PortalTheme.Responsive(page, wide => PortalTheme.Place(frame, wide ? .22f : .065f, .295f, wide ? .78f : .935f, .83f));
            var track = UiKit.PanelAt(page, "EmptyTrack", .085f, .199f, .915f, .242f, UiKit.Panel);
            var well = UiKit.PanelAt(track.transform, "Well", .022f, .17f, .978f, .83f, PortalTheme.Ink, false);
            loading.fill = UiKit.Rect(well.transform, "Fill", 0, 0, 0, 1);
            PortalTheme.Shade(loading.fill, "GoldEnergy", 0, 1, new Color(.38f, .72f, .65f), new Color(1f, .86f, .49f));
            loading.progressValue = UiKit.Text(page, "LoadingValue", "", .25f, .108f, .75f, .184f, 56, UiKit.Cyan, false);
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
            yield return new WaitForSecondsRealtime(.19f);
            var curtain = UiKit.PanelAt(transform, "TransitionCurtain", 0, 0, 1, 1, PortalTheme.Ink, false);
            for (float time = 0; time < .14f; time += Time.unscaledDeltaTime)
            {
                var tint = PortalTheme.Ink;
                tint.a = Mathf.SmoothStep(0, 1, time / .14f);
                curtain.color = tint;
                yield return null;
            }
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
