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
        private readonly GameCatalog catalog;
        private readonly Button[] cards;
        private readonly Image[] portraits;
        private readonly MenuCharacter[] cast;
        private readonly GameObject[] diamonds;
        private readonly TMP_Text[] names, availability;
        private readonly PortalShade[] glass;
        private readonly RectTransform root;
        private readonly MenuCharacter hero;
        private readonly TMP_Text title, detailText;
        private readonly Func<int, bool> available;
        private readonly Func<int, string> detail;
        private readonly UnityAction<int> changed;
        private int selected = -1;
        private bool expanded;

        public CharacterPicker(RectTransform parent, GameCatalog catalog, string prefix, UnityAction<int> changed,
            Func<int, bool> available = null, Func<int, string> detail = null)
        {
            root = parent;
            this.catalog = catalog;
            this.available = available;
            this.detail = detail;
            this.changed = changed;
            title = parent.Find("Subtitle").GetComponent<TMP_Text>();
            var stage = UiKit.Rect(parent, "CharacterStage", .12f, .346f, .88f, .845f);
            var light = UiKit.Rect(stage, "SelectionLight", .13f, .035f, .87f, .53f).gameObject.AddComponent<PortalLight>();
            light.raycastTarget = false;
            light.color = new Color(.30f, .77f, 1, .53f);
            hero = CreatePreview(stage, 0, true, 0, 0, 1, 1);
            var banner = UiKit.PanelAt(parent, "CharacterIdentity", .105f, .296f, .895f, .350f,
                new Color(.023f, .080f, .115f, .97f));
            banner.raycastTarget = false;
            detailText = UiKit.Text(banner.transform, "CharacterDetail", "", .035f, .06f, .965f, .94f, 30, PortalTheme.Mist);

            var arrows = UiKit.Rect(parent, "CharacterArrows", 0, 0, 1, 1);
            PortalTheme.SwipeSurface(arrows, "SwipeStage", Cycle, .142f, .363f, .858f, .821f);
            Arrow(arrows, "CharacterLeft", .017f, .137f, 180, () => Cycle(-1));
            Arrow(arrows, "CharacterRight", .863f, .983f, 0, () => Cycle(1));

            var cardsStrip = UiKit.Rect(parent, "CastCards", .048f, .186f, .952f, .286f);
            cards = new Button[catalog.characters.Length];
            portraits = new Image[cards.Length];
            cast = new MenuCharacter[cards.Length];
            diamonds = new GameObject[cards.Length];
            names = new TMP_Text[cards.Length];
            availability = new TMP_Text[cards.Length];
            glass = new PortalShade[cards.Length];
            for (int id = 0; id < cards.Length; id++)
            {
                int index = id;
                var definition = catalog.characters[id];
                var button = UiKit.ButtonAt(cardsStrip, prefix + id, definition.displayName,
                    0, 0, 1, 1, false, 26);
                button.onClick.AddListener(() => Select(index));
                button.interactable = IsAvailable(id);
                button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                names[id] = button.GetComponentInChildren<TMP_Text>();
                names[id].fontStyle = FontStyles.Bold;
                var pane = UiKit.Rect(button.transform, "Glass", .022f, .022f, .978f, .978f);
                pane.SetAsFirstSibling();
                glass[id] = pane.gameObject.AddComponent<PortalShade>();
                glass[id].raycastTarget = false;
                portraits[id] = UiKit.Portrait(button.transform, "Portrait", definition.portrait, .10f, .29f, .90f, .96f);
                cast[id] = CreatePreview(button.transform, id, false, .02f, .148f, .98f, .971f);
                diamonds[id] = ReferenceIconGraphic.Add(button.transform, "SelectedMarker", ReferenceIconGraphic.Kind.Diamond,
                    .41f, .88f, .59f, 1.09f).gameObject;
                diamonds[id].GetComponent<Graphic>().color = UiKit.Gold;
                if (!button.interactable)
                    availability[id] = UiKit.Text(button.transform, "Availability", "خارج از ترکیب مرحله",
                        .025f, .80f, .975f, .975f, 20, PortalTheme.Mist);
                names[id].transform.SetAsLastSibling();
                cards[id] = button;
            }

            PortalTheme.Responsive(parent, wide =>
            {
                expanded = wide;
                stage.gameObject.SetActive(!wide);
                hero.gameObject.SetActive(!wide);
                arrows.gameObject.SetActive(!wide);
                PortalTheme.Place(cardsStrip, .048f, wide ? .248f : .186f, .952f, wide ? .826f : .286f);
                PortalTheme.Place(banner, wide ? .17f : .105f, wide ? .173f : .296f, wide ? .83f : .895f, wide ? .238f : .350f);
                Fit(title, wide ? 44 : 33);
                Fit(detailText, wide ? 46 : 30);
                FitAction(parent, "CharactersNext", wide);
                FitAction(parent, "Start", wide);
                for (int i = 0; i < cards.Length; i++)
                {
                    float x = 1f - (i + 1f) / cards.Length;
                    PortalTheme.Place(cards[i], x + .008f, 0, x + 1f / cards.Length - .008f, 1);
                    portraits[i].gameObject.SetActive(!wide);
                    cast[i].gameObject.SetActive(wide);
                    PortalTheme.Place(names[i], .035f, .015f, .965f, wide ? .164f : .36f);
                    PortalTheme.Place(diamonds[i].transform, .41f, wide ? .90f : .86f, .59f, wide ? 1.07f : 1.06f);
                    Fit(names[i], wide ? 50 : 26);
                    if (availability[i] != null)
                    {
                        PortalTheme.Place(availability[i], .035f, wide ? .805f : .39f, .965f, wide ? .96f : .65f);
                        Fit(availability[i], wide ? 36 : 20);
                    }
                }
            });
        }

        private MenuCharacter CreatePreview(Transform parent, int id, bool primary, float x0, float y0, float x1, float y1)
        {
            var preview = UiKit.Rect(parent, "SelectedCharacter", x0, y0, x1, y1).gameObject;
            preview.SetActive(false);
            var performer = preview.AddComponent<MenuCharacter>();
            performer.SetPickerPresentation(primary);
            performer.Configure(catalog.visuals, id, "Idle");
            return performer;
        }

        private static void FitAction(Transform parent, string name, bool wide)
        {
            if (parent.Find(name)?.GetComponentInChildren<TMP_Text>() is TMP_Text label)
                Fit(label, wide ? 49 : 32);
        }

        private static void Fit(TMP_Text text, float size)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = size * .72f;
            text.fontSizeMax = size;
            text.fontSize = size;
#if UNITY_6000_0_OR_NEWER
            text.textWrappingMode = TextWrappingModes.NoWrap;
#else
            text.enableWordWrapping = false;
#endif
        }

        internal static void Arrow(Transform parent, string name, float x0, float x1, float rotation, UnityAction action)
        {
            var button = UiKit.ButtonAt(parent, name, "", x0, .453f, x1, .568f);
            UiKit.Square(button.transform);
            ReferenceIconGraphic.Add(button.transform, "Direction", ReferenceIconGraphic.Kind.Arrow, .18f, .18f, .82f, .82f, rotation);
            button.onClick.AddListener(action);
        }

        public Button[] Cards => cards;

        public void Show(int character, string heading)
        {
            PortalTheme.ChangeTitle(root, heading);
            Paint(character);
        }

        private void Select(int character)
        {
            if (!IsAvailable(character)) return;
            bool didChange = selected != character;
            Paint(character);
            var actor = expanded ? cast[character] : hero;
            actor.ReactToSelection();
            if (didChange) changed(character);
        }

        private void Paint(int character)
        {
            selected = character;
            var identity = catalog.characters[selected];
            title.text = identity.displayName;
            detailText.text = detail?.Invoke(selected) ?? Descriptions[selected];
            hero.Configure(catalog.visuals, character, "Idle");
            for (int i = 0; i < cards.Length; i++)
            {
                bool active = i == selected;
                UiKit.Select(cards[i], active);
                cards[i].image.color = active ? new Color(.68f, .97f, .91f, .93f) : new Color(.93f, .97f, 1, .79f);
                glass[i].bottom = active ? new Color(.019f, .12f, .15f, .86f) : new Color(.027f, .081f, .135f, .83f);
                glass[i].color = active ? new Color(.17f, .54f, .57f, .38f) : new Color(.29f, .58f, .75f, .22f);
                names[i].color = active ? new Color(.73f, .97f, 1) : PortalTheme.Mist;
                portraits[i].color = IsAvailable(i) ? Color.white : new Color(.75f, .84f, 1, .35f);
                cast[i].SetFocused(active);
                diamonds[i].SetActive(active);
            }
        }

        private static readonly string[] Descriptions =
        {
            "سازندهٔ مسیرها • آچار و جلیقهٔ کار",
            "نگهبان میدان • سپر و گرز",
            "جادوی پورتال • کلاه و عصای بلور",
            "فرمانروای جزیره‌ها • تاج و عصای سلطنتی"
        };

        private bool IsAvailable(int character) => available?.Invoke(character) ?? true;

        private void Cycle(int direction)
        {
            for (int offset = 1; offset <= cards.Length; offset++)
            {
                int next = (selected + direction * offset + cards.Length) % cards.Length;
                if (!IsAvailable(next)) continue;
                Select(next);
                return;
            }
        }
    }
}
