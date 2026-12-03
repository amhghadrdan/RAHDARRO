using System;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal sealed class CharacterPicker
    {
        private readonly Button[] cards;
        private readonly GameObject[] markers;
        private readonly GameCatalog catalog;
        private readonly UnityAction<int> changed;
        private readonly Func<int, bool> available;
        private readonly TMP_Text title;
        private int selected;

        public CharacterPicker(Transform parent, GameCatalog catalog, string prefix, UnityAction<int> changed,
            Func<int, bool> available = null, Func<int, string> detail = null)
        {
            this.catalog = catalog;
            this.changed = changed;
            this.available = available;
            cards = new Button[catalog.characters.Length];
            markers = new GameObject[cards.Length];
            title = parent.Find("Subtitle").GetComponent<TMP_Text>();
            for (int i = 0; i < cards.Length; i++)
            {
                int id = i;
                float x = i % 2 == 0 ? .50f : .155f;
                float y = i < 2 ? .493f : .192f;
                var button = UiKit.ButtonAt(parent, prefix + i, catalog.characters[i].displayName,
                    x, y, x + .345f, y + .278f, false, 32);
                var name = button.GetComponentInChildren<TMP_Text>().rectTransform;
                name.anchorMin = new Vector2(.03f, .046f);
                name.anchorMax = new Vector2(.97f, .237f);
                UiKit.Portrait(button.transform, "Portrait", catalog.characters[i].portrait, .095f, .235f, .905f, .875f);
                bool enabled = available?.Invoke(id) ?? true;
                if (!enabled || detail != null)
                    UiKit.Text(button.transform, "Availability", enabled ? detail(id) : "قفل این مرحله",
                        .06f, .855f, .94f, .966f, 19, UiKit.Muted);
                var indicator = ReferenceIconGraphic.Add(button.transform, "SelectedMarker", ReferenceIconGraphic.Kind.Play,
                    .425f, .896f, .575f, 1.074f, -90);
                indicator.color = UiKit.Gold;
                markers[i] = indicator.gameObject;
                button.interactable = enabled;
                button.onClick.AddListener(() => Select(id));
                cards[i] = button;
            }
            Arrow(parent, "CharacterLeft", .014f, .146f, 180, () => Cycle(-1));
            Arrow(parent, "CharacterRight", .854f, .986f, 0, () => Cycle(1));
        }

        internal static void Arrow(Transform parent, string name, float x0, float x1, float rotation, UnityAction action)
        {
            var button = UiKit.ButtonAt(parent, name, "", x0, .426f, x1, .52f);
            UiKit.Square(button.transform);
            ReferenceIconGraphic.Add(button.transform, "Direction", ReferenceIconGraphic.Kind.Arrow, .20f, .20f, .80f, .80f, rotation);
            button.onClick.AddListener(action);
        }

        public Button[] Cards => cards;

        public void Show(int character, string heading)
        {
            title.transform.parent.Find("Heading").GetComponent<TMP_Text>().text = heading;
            Paint(character);
        }

        private void Select(int character)
        {
            Paint(character);
            changed(character);
        }

        private void Paint(int character)
        {
            selected = character;
            title.text = catalog.characters[selected].displayName;
            for (int i = 0; i < cards.Length; i++)
            {
                UiKit.Select(cards[i], i == selected);
                markers[i].SetActive(i == selected);
            }
        }

        private void Cycle(int direction)
        {
            for (int offset = 1; offset <= cards.Length; offset++)
            {
                int next = (selected + direction * offset + cards.Length) % cards.Length;
                if (available?.Invoke(next) == false) continue;
                Select(next);
                return;
            }
        }
    }
}
