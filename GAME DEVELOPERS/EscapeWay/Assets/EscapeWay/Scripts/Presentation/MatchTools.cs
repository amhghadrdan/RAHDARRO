using System;
using EscapeWay.Application;
using EscapeWay.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal static class MatchTools
    {
        public static Button Build(Transform parent, Button shop, GameSession session, Func<bool> blocked,
            Action<GameObject> setOverlay)
        {
            bool Available() => !blocked() && session.Engine != null && session.Engine.State.phase != MatchPhase.Finished;
            foreach (Transform child in shop.transform) child.gameObject.SetActive(false);
            ButtonVisualState.SetFace(shop.image);
            shop.image.color = Color.white;
            ReferenceIconGraphic.Add(shop.transform, "Symbol", ReferenceIconGraphic.Kind.Bag, .16f, .16f, .84f, .84f).color = UiKit.Gold;
            UiKit.Square(shop.transform);
            shop.onClick.AddListener(() =>
            {
                if (!Available()) return;
                var layer = UiKit.Rect(parent, "MatchShop", 0, 0, 1, 1);
                var store = layer.gameObject.AddComponent<CampaignMenu>();
                setOverlay(layer.gameObject);
                store.OpenShop(session, session.catalog, () =>
                {
                    layer.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(layer.gameObject);
                    setOverlay(null);
                }, inMatch: true);
                layer.gameObject.AddComponent<PortalFocusScope>().Capture(layer.Find("CampaignShop/Back").GetComponent<Button>());
            });

            var settings = UiKit.ButtonAt(parent, "Settings", "", 0, 0, 1, 1);
            settings.GetComponent<ButtonVisualState>().SetRole(ButtonVisualState.Role.White);
            ReferenceIconGraphic.Add(settings.transform, "Symbol", ReferenceIconGraphic.Kind.Gear, .18f, .18f, .82f, .82f).color = PortalTheme.Ink;
            UiKit.Square(settings.transform);
            settings.onClick.AddListener(() =>
            {
                if (!Available()) return;
                var view = ReferenceSettings.Open(parent, session.catalog, session.Engine.State.config.characters[0], () => setOverlay(null));
                setOverlay(view.gameObject);
            });
            return settings;
        }
    }
}
