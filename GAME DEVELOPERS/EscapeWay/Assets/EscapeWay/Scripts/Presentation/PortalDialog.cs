using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal sealed class PortalDialog
    {
        public readonly GameObject Root;
        public readonly RectTransform Content;
        private readonly RectTransform box;

        public PortalDialog(Transform parent, string name, string title, ReferenceIconGraphic.Kind crest, Color accent, bool roomy = false)
        {
            var shade = UiKit.PanelAt(parent, name, 0, 0, 1, 1, new Color(.008f, .022f, .034f, .83f), false);
            shade.sprite = null;
            Root = shade.gameObject;
            float bottom = roomy ? .16f : .284f, top = roomy ? .84f : .744f;
            box = UiKit.Rect(shade.transform, "Dialog", .06f, bottom, .94f, top);
            PortalTheme.Responsive(shade.transform, wide => PortalTheme.Place(box,
                wide ? .30f : .06f, bottom, wide ? .70f : .94f, top));

            var contact = UiKit.PanelAt(box, "ContactShadow", -.012f, -.018f, 1.012f, 1.008f, new Color(.005f, .02f, .03f, .86f), false);
            contact.raycastTarget = false;
            var plate = UiKit.PanelAt(box, "CarvedFrame", 0, 0, 1, 1, new Color(.035f, .102f, .15f));
            plate.raycastTarget = false;
            UiKit.Accent(plate, accent);
            PortalTheme.Shade(box, "GlassReflectance", .18f, .97f, Color.clear, new Color(.17f, .37f, .38f, .32f), .012f, .988f);
            var rule = UiKit.Rect(box, "HeaderRule", .074f, .806f, .926f, .81f).gameObject.AddComponent<Image>();
            rule.color = new Color(accent.r, accent.g, accent.b, .58f);
            rule.raycastTarget = false;
            var seal = UiKit.PanelAt(box, "CrestInset", .766f, .832f, .924f, .955f, new Color(.038f, .134f, .17f));
            seal.raycastTarget = false;
            UiKit.Accent(seal, accent);
            ReferenceIconGraphic.Add(seal.transform, "Crest", crest, .20f, .18f, .80f, .82f).color = accent;
            var heading = UiKit.Text(box, "Title", title, .065f, .831f, .735f, .966f, 51, accent);
            heading.alignment = TextAlignmentOptions.Right;
            heading.fontStyle = FontStyles.Bold;
            heading.enableAutoSizing = true;
            heading.fontSizeMin = 29;
            heading.fontSizeMax = 51;
            Content = UiKit.Rect(box, "Content", .074f, .25f, .926f, .783f);
            PortalTheme.Entrance(box, 6);
        }

        public void Description(string text)
        {
            var description = UiKit.Text(Content, "Description", text, .02f, .07f, .98f, .93f, 39, PortalTheme.Mist);
            description.alignment = TextAlignmentOptions.Right;
            description.enableAutoSizing = true;
            description.fontSizeMin = 28;
            description.fontSizeMax = 39;
        }

        public GameObject CloseAction(string label, Action closed)
        {
            var close = ActionButton(box, "Close", label, .075f, .056f, .925f, .205f, true, closed);
            Root.AddComponent<PortalFocusScope>().Capture(close);
            return Root;
        }

        public GameObject TwoActions(string accept, Action action, string cancel, Action onCancel, bool caution = false)
        {
            var confirm = ActionButton(box, "Accept", accept, .516f, .056f, .925f, .205f, true, action);
            if (caution) confirm.GetComponent<ButtonVisualState>().SetRole(ButtonVisualState.Role.Danger);
            var back = ActionButton(box, "Cancel", cancel, .075f, .056f, .484f, .205f, false, onCancel);
            Root.AddComponent<PortalFocusScope>().Capture(back);
            return Root;
        }

        public GameObject Choose(string first, Action chooseFirst, string second, Action chooseSecond, Action onBack)
        {
            ActionButton(Content, "Accept", first, .02f, .335f, .98f, .585f, true, chooseFirst);
            ActionButton(Content, "Cancel", second, .02f, .023f, .98f, .273f, false, chooseSecond);
            var back = ActionButton(box, "Back", "بازگشت", .075f, .056f, .925f, .205f, false, onBack);
            Root.AddComponent<PortalFocusScope>().Capture(back);
            return Root;
        }

        private Button ActionButton(Transform parent, string name, string label, float x0, float y0, float x1, float y1,
            bool primary, Action action)
        {
            var button = UiKit.ButtonAt(parent, name, label, x0, y0, x1, y1, primary, 36);
            button.onClick.AddListener(() =>
            {
                Root.SetActive(false);
                UnityEngine.Object.Destroy(Root);
                action?.Invoke();
            });
            return button;
        }

        public static GameObject Confirm(Transform parent, string title, string description, string accept, Action action,
            string cancel, Action onCancel, ReferenceIconGraphic.Kind crest = ReferenceIconGraphic.Kind.Diamond, Color? accent = null,
            bool caution = false)
        {
            var dialog = new PortalDialog(parent, "ModalOverlay", title, crest, accent ?? UiKit.Gold);
            dialog.Description(description);
            return dialog.TwoActions(accept, action, cancel, onCancel, caution);
        }
    }

    internal sealed class PortalFocusScope : MonoBehaviour
    {
        private readonly List<CanvasGroup> suspended = new List<CanvasGroup>();
        private GameObject previous;

        public void Capture(Selectable first)
        {
            var events = EventSystem.current;
            previous = events == null ? null : events.currentSelectedGameObject;
            foreach (Transform sibling in transform.parent)
            {
                if (sibling == transform || sibling.GetComponentInChildren<Selectable>(true) == null) continue;
                var group = sibling.GetComponent<CanvasGroup>();
                if (group == null) group = sibling.gameObject.AddComponent<CanvasGroup>();
                if (!group.interactable) continue;
                group.interactable = false;
                suspended.Add(group);
            }
            if (events != null) events.SetSelectedGameObject(first.gameObject);
        }

        private void OnDisable()
        {
            foreach (var group in suspended)
                if (group != null) group.interactable = true;
            suspended.Clear();
            var events = EventSystem.current;
            if (events == null) return;
            var selected = events.currentSelectedGameObject;
            if (selected == null || selected.transform.IsChildOf(transform))
                events.SetSelectedGameObject(previous != null && previous.activeInHierarchy ? previous : null);
        }
    }
}
