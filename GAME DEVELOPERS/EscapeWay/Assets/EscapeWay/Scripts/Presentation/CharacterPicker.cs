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
        private readonly RectTransform root, stage, cardsStrip;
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
            stage = UiKit.Rect(parent, "CharacterStage", .14f, .355f, .86f, .826f);
            var light = UiKit.Rect(stage, "SelectionLight", .16f, .035f, .84f, .32f).gameObject.AddComponent<PortalLight>();
            light.raycastTarget = false;
            var contact = UiKit.Rect(stage, "StageContact", .20f, .021f, .80f, .113f).gameObject.AddComponent<PortalLight>();
            contact.shadow = true;
            contact.raycastTarget = false;
            hero = ReferenceSkin.Character(stage, catalog.visuals, 0, "Idle", .03f, .033f, .97f, .99f);
            var banner = UiKit.PanelAt(parent, "CharacterIdentity", .168f, .294f, .832f, .363f, PortalTheme.Ink);
            banner.raycastTarget = false;
            detailText = UiKit.Text(banner.transform, "CharacterDetail", "", .055f, .06f, .945f, .94f, 27, PortalTheme.Mist);
            detailText.enableAutoSizing = true; detailText.fontSizeMin = 20; detailText.fontSizeMax = 27;

            var arrows = UiKit.Rect(parent, "CharacterArrows", 0, 0, 1, 1);
            PortalTheme.SwipeSurface(arrows, "SwipeStage", Cycle, .142f, .363f, .858f, .821f);
            Arrow(arrows, "CharacterLeft", .017f, .137f, 180, () => Cycle(-1));
            Arrow(arrows, "CharacterRight", .863f, .983f, 0, () => Cycle(1));
            cardsStrip = UiKit.Rect(parent, "CastCards", .048f, .195f, .952f, .288f);
            cards = new Button[catalog.characters.Length];
            portraits = new Image[cards.Length];
            cast = new MenuCharacter[cards.Length];
            diamonds = new GameObject[cards.Length];
            for (int id = 0; id < cards.Length; id++)
            {
                int index = id;
                var button = UiKit.ButtonAt(cardsStrip, prefix + id, catalog.characters[id].displayName,
                    0, 0, 1, 1, false, 26);
                button.onClick.AddListener(() => Select(index, Direction(index)));
                button.interactable = IsAvailable(id);
                var label = button.GetComponentInChildren<TMP_Text>();
                PortalTheme.Place(label, .26f, .02f, .99f, .98f);
                portraits[id] = UiKit.Portrait(button.transform, "Portrait", catalog.characters[id].portrait, .025f, .14f, .36f, .96f);
                cast[id] = ReferenceSkin.Character(button.transform, catalog.visuals, id, "Idle", .02f, .15f, .98f, .978f);
                cast[id].gameObject.SetActive(false);
                diamonds[id] = ReferenceIconGraphic.Add(button.transform, "SelectedMarker", ReferenceIconGraphic.Kind.Diamond,
                    .41f, .88f, .59f, 1.09f).gameObject;
                diamonds[id].GetComponent<Graphic>().color = UiKit.Gold;
                if (!button.interactable)
                {
                    var lockText = UiKit.Text(button.transform, "Availability", "خارج از ترکیب مرحله", .04f, .778f, .96f, .985f, 20, PortalTheme.Mist);
                    lockText.enableAutoSizing = true; lockText.fontSizeMin = 14; lockText.fontSizeMax = 20;
                }
                cards[id] = button;
            }

            PortalTheme.Responsive(parent, wide =>
            {
                expanded = wide;
                hero.gameObject.SetActive(!wide);
                arrows.gameObject.SetActive(!wide);
                stage.gameObject.SetActive(!wide);
                PortalTheme.Place(cardsStrip, .048f, wide ? .255f : .195f, .952f, wide ? .82f : .288f);
                PortalTheme.Place(banner, wide ? .22f : .168f, wide ? .184f : .294f, wide ? .78f : .832f, wide ? .244f : .363f);
                for (int i = 0; i < cards.Length; i++)
                {
                    float x = 1f - (i + 1f) / cards.Length;
                    PortalTheme.Place(cards[i], x + .008f, 0, x + 1f / cards.Length - .008f, 1);
                    portraits[i].gameObject.SetActive(!wide);
                    cast[i].gameObject.SetActive(wide);
                    PortalTheme.Place(cards[i].GetComponentInChildren<TMP_Text>(), wide ? .04f : .26f, .025f, .985f, wide ? .145f : .97f);
                    var lockText = cards[i].transform.Find("Availability");
                    if (lockText != null)
                        PortalTheme.Place(lockText, .035f, wide ? .84f : .64f, .975f, wide ? .962f : .984f);
                }
            });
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

        private void Select(int character, int direction)
        {
            if (selected == character) return;
            Paint(character);
            var actor = expanded ? cast[character] : hero;
            actor.ReactToSelection();
            if (!expanded) PortalTheme.Slide((RectTransform)hero.transform, -direction);
            changed(character);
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
                UiKit.Select(cards[i], i == selected);
                diamonds[i].SetActive(i == selected);
            }
        }

        private static readonly string[] Descriptions =
        {
            "مهردارِ مسیرها • ابزار فلزی و جلیقهٔ کار",
            "نگهبان میدان • سپر و گرز",
            "جادوی پورتال • کلاه و عصای بلور",
            "فرمانروای جزیره‌ها • تاج و عصای سلطنتی"
        };

        private bool IsAvailable(int character) => available?.Invoke(character) ?? true;
        private int Direction(int index) => index > selected ? 1 : -1;

        private void Cycle(int direction)
        {
            for (int offset = 1; offset <= cards.Length; offset++)
            {
                int next = (selected + direction * offset + cards.Length) % cards.Length;
                if (!IsAvailable(next)) continue;
                Select(next, direction);
                return;
            }
        }
    }
}
