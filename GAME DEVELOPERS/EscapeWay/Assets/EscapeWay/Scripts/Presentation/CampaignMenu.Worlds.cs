using System;
using System.Linq;
using EscapeWay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class CampaignMenu
    {
        private void ShowMaps()
        {
            var profile = session.Campaign.Profile;
            var root = Show(Screen.Maps, "CampaignMaps", "انتخاب نقشه", $"سطح بازیکن {session.Level} • {profile.coins} سکه");
            var background = root.Find("Environment/Artwork").GetComponent<RawImage>();
            var incoming = PortalTheme.Picture(root, "HorizonBlend", null);
            incoming.transform.parent.SetSiblingIndex(background.transform.parent.GetSiblingIndex() + 1);
            var route = UiKit.Rect(root, "IslandRoute", .035f, .327f, .965f, .637f).gameObject.AddComponent<CampaignWorldTrail>();
            route.raycastTarget = false;
            var track = UiKit.Rect(root, "WorldTrack", .01f, .341f, .99f, .831f);
            track.gameObject.AddComponent<RectMask2D>();
            int count = Enum.GetValues(typeof(CampaignEnvironment)).Length;
            var worlds = new CampaignStage[count][];
            var cards = new CampaignWorldCarousel.Card[count];
            for (int i = 0; i < count; i++)
            {
                var stages = worlds[i] = StagesForMap(i);
                cards[i] = new CampaignWorldCarousel.Card(track, stages[0].environment,
                    CampaignText.Environment(stages[0]), MapAvailable(stages[0]));
            }

            var swipe = UiKit.Rect(root, "SwipeWorlds", .01f, .341f, .99f, .831f);
            swipe.gameObject.AddComponent<Image>().color = Color.clear;
            var carousel = swipe.gameObject.AddComponent<CampaignWorldCarousel>();
            var ribbon = UiKit.PanelAt(root, "WorldPlaque", .085f, .237f, .915f, .371f, PortalTheme.Ink);
            ribbon.raycastTarget = false;
            var title = WorldLabel(ribbon.transform, "Environment", "", .11f, .495f, .89f, .966f, 56, UiKit.Gold);
            title.fontStyle = FontStyles.Bold;
            var state = WorldLabel(ribbon.transform, "MapState", "", .08f, .245f, .92f, .54f, 34, PortalTheme.Mist);
            var range = WorldLabel(ribbon.transform, "StageRange", "", .08f, .058f, .92f, .267f, 27, PortalTheme.Mist);
            var emblem = ReferenceIconGraphic.Add(ribbon.transform, "PortalGem", ReferenceIconGraphic.Kind.Diamond, .045f, .62f, .105f, .855f);
            var lockIcon = UiKit.Rect(ribbon.transform, "PortalLock", .045f, .62f, .105f, .855f).gameObject.AddComponent<CampaignPortalLock>();
            lockIcon.raycastTarget = false;
            lockIcon.color = UiKit.Gold;
            var open = UiKit.ButtonAt(root, "ViewStages", "انتخاب حالت", .13f, .087f, .87f, .157f, true, 37);
            void EnterWorld()
            {
                if (carousel.IsDragging || !open.interactable || panel != root.gameObject) return;
                RemovePanel();
                selectMap(map);
            }
            open.onClick.AddListener(EnterWorld);
            var left = WorldArrow(root, "MapLeft", .014f, .118f, 180f, () => carousel.Step(-1));
            var right = WorldArrow(root, "MapRight", .882f, .986f, 0f, () => carousel.Step(1));
            var tabs = new Button[count];
            for (int i = 0; i < tabs.Length; i++)
            {
                int id = i;
                var first = worlds[id][0];
                var tab = tabs[i] = UiKit.ButtonAt(root, "Map" + id, CampaignText.Environment(first), 0, 0, 1, 1, false, 32);
                var label = tab.GetComponentInChildren<TMP_Text>();
                PortalTheme.Place(label, .025f, .035f, .975f, .735f);
                label.margin = new Vector4(2, 0, 2, 0);
                if (MapAvailable(first))
                    ReferenceIconGraphic.Add(tab.transform, "WorldGem", ReferenceIconGraphic.Kind.Diamond,
                        .365f, .678f, .635f, .946f).color = CampaignArtwork.Accent(first.environment);
                else
                {
                    var locked = UiKit.Rect(tab.transform, "WorldLock", .365f, .678f, .635f, .946f)
                        .gameObject.AddComponent<CampaignPortalLock>();
                    locked.raycastTarget = false;
                    locked.color = UiKit.Muted;
                }
                tab.onClick.AddListener(() => carousel.Select(id));
            }

            AddBack(root, .048f, .27f, .018f, .073f);
            UiKit.ButtonAt(root, "MapBalance", "فروشگاه", .283f, .018f, .50f, .073f, false, 27)
                .onClick.AddListener(() => ShowShopFrom(ShowMaps));
            UiKit.ButtonAt(root, "MapAchievements", "دستاوردها", .513f, .018f, .733f, .073f, false, 27)
                .onClick.AddListener(() => OpenOverlay(openAchievements));
            AddSettings(root, "MapSettings", .746f, .018f, .952f, .073f, 27);

            void ShowSelection(int id)
            {
                map = id;
                var levels = worlds[id];
                var first = levels[0];
                bool unlocked = MapAvailable(first);
                Color accent = CampaignArtwork.Accent(first.environment);
                int completed = levels.Count(item => profile.completed[item.number - 1]);
                title.text = CampaignText.Environment(first);
                title.color = accent;
                bool campaign = profile.IsUnlocked(first.number);
                string duel = DuelAvailable(id) ? "دوئل آزاد" : $"دوئل از سطح {PlayerProgression.RequiredLevel(id)}";
                state.text = unlocked ? duel : $"قفل • {duel}";
                state.color = unlocked ? PortalTheme.Mist : UiKit.Gold;
                range.text = campaign ? $"کمپین • {completed} از {levels.Length} مرحله تکمیل شده"
                    : $"کمپین پس از برد مرحلهٔ {first.number - 1}";
                UiKit.Accent(ribbon, unlocked && first.number == newlyOpened ? UiKit.Gold : accent);
                emblem.color = accent;
                emblem.gameObject.SetActive(unlocked);
                lockIcon.gameObject.SetActive(!unlocked);
                open.interactable = unlocked;
                for (int i = 0; i < tabs.Length; i++) UiKit.Select(tabs[i], i == id);
            }

            carousel.Initialize(root, track, cards, map, background, incoming, route, ShowSelection,
                EnterWorld, () => tabs[map]);
            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.Place(ribbon, wide ? .255f : .085f, .237f, wide ? .745f : .915f, .371f);
                PortalTheme.Place(open, wide ? .341f : .13f, .087f, wide ? .659f : .87f, .157f);
                PortalTheme.Place(left, wide ? .031f : .014f, .506f, wide ? .097f : .118f, .617f);
                PortalTheme.Place(right, wide ? .903f : .882f, .506f, wide ? .969f : .986f, .617f);
                for (int i = 0; i < tabs.Length; i++)
                {
                    float start = (wide ? .17f : .034f) + i * (wide ? .133f : .188f);
                    PortalTheme.Place(tabs[i], start, .166f, start + (wide ? .128f : .181f), .227f);
                }
                carousel.SetWide(wide);
            });
        }

        private static TMP_Text WorldLabel(Transform parent, string name, string value,
            float x0, float y0, float x1, float y1, float size, Color tint)
        {
            var text = UiKit.Text(parent, name, value, x0, y0, x1, y1, size, tint);
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(17, size * .63f);
            text.fontSizeMax = size;
            return text;
        }

        private static RectTransform WorldArrow(Transform parent, string name, float x0, float x1, float angle,
            UnityEngine.Events.UnityAction action)
        {
            var button = UiKit.ButtonAt(parent, name, "", x0, .506f, x1, .617f);
            UiKit.Square(button.transform);
            ReferenceIconGraphic.Add(button.transform, "Direction", ReferenceIconGraphic.Kind.Arrow, .22f, .22f, .78f, .78f, angle);
            button.onClick.AddListener(action);
            return (RectTransform)button.transform.parent;
        }
    }

    internal sealed class CampaignWorldCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private const float DragThreshold = .065f;
        private static readonly Color HorizonTint = new Color(.36f, .44f, .49f);
        private RectTransform root, track;
        private Card[] cards;
        private Button[] controls;
        private RawImage backdrop, horizonBlend;
        private CampaignWorldTrail trail;
        private Action<int> changed;
        private Func<Button> selectedControl;
        private Action enter;
        private Comparison<int> compareByDepth;
        private int[] depth;
        private float position, target, velocity, beforeDrag, dragOrigin;
        private int selected = -1, backdropIndex = -1;
        private int? dragPointer;
        private bool? horizontalDrag;
        private Vector2 pointerStart;
        private bool wide;

        internal bool IsDragging => dragPointer.HasValue;
        private float Spacing => wide ? .285f : .398f;

        internal void Initialize(RectTransform root, RectTransform track, Card[] cards, int index, RawImage backdrop,
            RawImage horizonBlend, CampaignWorldTrail trail, Action<int> changed, Action enter,
            Func<Button> selectedControl)
        {
            this.root = root;
            this.track = track;
            this.cards = cards;
            this.backdrop = backdrop;
            this.horizonBlend = horizonBlend;
            this.trail = trail;
            this.changed = changed;
            this.enter = enter;
            this.selectedControl = selectedControl;
            controls = root.GetComponentsInChildren<Button>();
            foreach (var control in controls)
            {
                var navigation = control.navigation;
                navigation.mode = Navigation.Mode.Vertical;
                control.navigation = navigation;
                control.gameObject.AddComponent<CampaignWorldNavigation>().step = KeyboardStep;
            }
            depth = new int[cards.Length];
            compareByDepth = (a, b) => cards[b].Distance.CompareTo(cards[a].Distance);
            this.wide = Screen.width > Screen.height * 1.16f;
            position = target = index;
            Paint();
            selectedControl().Select();
        }

        internal void SetWide(bool value)
        {
            wide = value;
            Paint();
        }

        internal void Step(int direction)
        {
            float destination = target + direction;
            if (Mathf.Abs(destination - position) > cards.Length - .5f) destination -= direction * cards.Length;
            Aim(destination);
        }

        internal void Select(int index)
        {
            float resting = Mathf.Round(position);
            float distance = WrappedDistance(index, resting);
            Aim(resting + distance);
        }

        private float WrappedDistance(float index, float reference)
        {
            float half = cards.Length * .5f;
            return Mathf.Repeat(index - reference + half, cards.Length) - half;
        }

        private int Wrap(int index) => (index % cards.Length + cards.Length) % cards.Length;

        private void Aim(float destination)
        {
            dragPointer = null;
            target = destination;
            if (Mathf.Approximately(position, target)) velocity = 0f;
        }

        private void Commit(int index)
        {
            var old = selected < 0 ? null : selectedControl();
            var events = EventSystem.current;
            bool followTab = old != null && events != null && events.currentSelectedGameObject == old.gameObject;
            selected = index;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Root.name = i == index ? "MapCard" :
                    i == Wrap(index - 1) ? "PreviousWorld" :
                    i == Wrap(index + 1) ? "NextWorld" : "WorldCard" + i;
                cards[i].ArtSlot.name = i == index ? "EnvironmentArt" : "PreviewArt";
            }
            changed(index);
            if (KeyboardAvailable() && (followTab || (events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(root) &&
                events.currentSelectedGameObject.TryGetComponent<Button>(out var focused) && !focused.interactable)))
                selectedControl().Select();
        }

        private void Update()
        {
            if (cards == null || !KeyboardAvailable() || IsDragging) return;
            var current = EventSystem.current.currentSelectedGameObject;
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                int index = Array.FindIndex(controls, control => control.gameObject == current);
                int direction = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
                if (index < 0 && direction < 0) index = 0;
                for (int i = 0; i < controls.Length; i++)
                {
                    index = (index + direction + controls.Length) % controls.Length;
                    if (!controls[index].interactable) continue;
                    controls[index].Select();
                    break;
                }
            }
            if (current != null && current.activeInHierarchy && current.transform.IsChildOf(root)) return;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) KeyboardStep(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) KeyboardStep(1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) enter();
        }

        private bool KeyboardAvailable() =>
            EventSystem.current != null &&
            root.parent.Find("ReferenceSettings")?.gameObject.activeInHierarchy != true &&
            root.parent.Find("ModalOverlay")?.gameObject.activeInHierarchy != true;

        private void KeyboardStep(int direction)
        {
            if (!KeyboardAvailable() || IsDragging) return;
            selectedControl().Select();
            Step(direction);
        }

        private void LateUpdate()
        {
            if (cards == null) return;
            if (!dragPointer.HasValue && position != target)
            {
                position = Mathf.SmoothDamp(position, target, ref velocity, .115f, 12f, Time.unscaledDeltaTime);
                if (Mathf.Abs(position - target) < .002f)
                {
                    position = target = Wrap(Mathf.RoundToInt(target));
                    velocity = 0f;
                }
                Paint();
            }
            foreach (var card in cards) if (card.Root.gameObject.activeSelf) card.FrameArt(position);
        }

        private void Paint()
        {
            // Selection follows the card crossing the center, including while it follows a held pointer.
            int centered = Wrap(Mathf.FloorToInt(position + .5f));
            if (centered != selected) Commit(centered);
            for (int i = 0; i < cards.Length; i++)
            {
                depth[i] = i;
                cards[i].Place(WrappedDistance(i, position), wide, Spacing);
            }
            Array.Sort(depth, compareByDepth);
            for (int i = 0; i < depth.Length; i++)
                if (cards[depth[i]].Root.GetSiblingIndex() != i) cards[depth[i]].Root.SetSiblingIndex(i);

            int first = Mathf.FloorToInt(position);
            int low = Wrap(first);
            int high = Wrap(first + 1);
            float mix = Mathf.SmoothStep(0f, 1f, position - first);
            if (low != backdropIndex)
            {
                PortalTheme.SetPicture(backdrop, PortalTheme.World(cards[low].World));
                PortalTheme.SetPicture(horizonBlend, PortalTheme.World(cards[high].World));
                backdrop.color = HorizonTint;
                backdropIndex = low;
            }
            horizonBlend.color = new Color(HorizonTint.r, HorizonTint.g, HorizonTint.b, mix);
            trail.color = Color.Lerp(cards[low].Accent, cards[high].Accent, mix);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (dragPointer.HasValue || eventData.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.pressPosition,
                eventData.pressEventCamera, out var start)) return;
            dragPointer = eventData.pointerId;
            horizontalDrag = null;
            beforeDrag = target;
            dragOrigin = position;
            velocity = 0f;
            pointerStart = start;
        }

        private Vector2 Displacement(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out var point);
            return (point - pointerStart) / Mathf.Max(1f, track.rect.width);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragPointer != eventData.pointerId) return;
            var delta = Displacement(eventData);
            if (!horizontalDrag.HasValue && delta.sqrMagnitude > .00006f)
                horizontalDrag = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            if (horizontalDrag != true) return;
            float center = Mathf.Round(dragOrigin);
            position = Mathf.Clamp(dragOrigin - delta.x / Spacing, center - 1.12f, center + 1.12f);
            Paint();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragPointer != eventData.pointerId) return;
            var delta = Displacement(eventData);
            bool moved = horizontalDrag == true && Mathf.Abs(delta.x) >= DragThreshold;
            Aim(moved ? Mathf.Round(dragOrigin) - Mathf.Sign(delta.x) : beforeDrag);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragPointer.HasValue || eventData.dragging || eventData.button != PointerEventData.InputButton.Left) return;
            for (int i = depth.Length - 1; i >= 0; i--)
            {
                int index = depth[i];
                var card = cards[index];
                if (!card.Root.gameObject.activeSelf || card.Distance > 1.4f ||
                    !ButtonVisualState.Contains(card.Root, eventData.position, eventData.pressEventCamera)) continue;
                if (index == selected && card.Distance < .28f) enter();
                else Select(index);
                return;
            }
        }

        internal sealed class Card
        {
            internal RectTransform Root { get; }
            internal RectTransform ArtSlot { get; }
            internal CampaignEnvironment World { get; }
            internal Color Accent { get; }
            internal float Distance { get; private set; }
            private readonly CanvasGroup layer;
            private readonly RawImage art;
            private readonly TMP_Text caption;
            private readonly Vector2 focus;
            private readonly bool unlocked;

            internal Card(Transform parent, CampaignEnvironment world, string name, bool unlocked)
            {
                World = world;
                Accent = CampaignArtwork.Accent(world);
                focus = CampaignArtwork.WorldFocus(world);
                this.unlocked = unlocked;
                var panel = UiKit.PanelAt(parent, "WorldCard", 0, 0, 1, 1, PortalTheme.Ink);
                panel.raycastTarget = false;
                UiKit.Accent(panel, Accent);
                Root = panel.rectTransform;
                layer = Root.gameObject.AddComponent<CanvasGroup>();
                layer.blocksRaycasts = false;
                ArtSlot = UiKit.Rect(Root, "PreviewArt", .023f, .036f, .977f, .964f);
                ArtSlot.gameObject.AddComponent<RectMask2D>();
                art = UiKit.Rect(ArtSlot, "Artwork", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
                art.texture = CampaignArtwork.World(world);
                art.raycastTarget = false;
                var effects = UiKit.Rect(ArtSlot, "Weather", 0, 0, 1, 1).gameObject.AddComponent<CampaignWorldWeather>();
                effects.world = world;
                effects.color = Accent;
                effects.raycastTarget = false;
                PortalTheme.Shade(ArtSlot, "PreviewShade", 0f, .325f, new Color(.022f, .068f, .095f, .88f), Color.clear);
                caption = UiKit.Text(ArtSlot, "PreviewName", name, .08f, .038f, .92f, .228f, 28, PortalTheme.Mist);
                caption.enableAutoSizing = true;
                caption.fontSizeMin = 17;
                caption.fontSizeMax = 28;
                caption.margin = Vector4.zero;
                Root.Find("MetalBezel").SetAsLastSibling();
            }

            internal void Place(float offset, bool wide, float spacing)
            {
                Distance = Mathf.Abs(offset);
                Root.gameObject.SetActive(Distance < 1.77f);
                if (!Root.gameObject.activeSelf) return;
                float concentrated = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(Distance));
                float width = Mathf.Lerp(wide ? .255f : .30f, wide ? .385f : .706f, concentrated);
                float height = Mathf.Lerp(wide ? .67f : .64f, .995f, concentrated);
                float x = .5f + offset * spacing;
                float y = Mathf.Lerp(.49f, .502f, concentrated);
                PortalTheme.Place(Root, x - width * .5f, y - height * .5f, x + width * .5f, y + height * .5f);
                layer.alpha = Mathf.Lerp(.87f, 1f, concentrated) * (1f - Mathf.InverseLerp(1.05f, 1.77f, Distance));
                var tint = unlocked ? Color.white : new Color(.76f, .82f, .86f);
                art.color = tint * Color.Lerp(new Color(.82f, .85f, .87f), Color.white, concentrated);
                caption.alpha = Mathf.InverseLerp(.30f, .82f, Distance);
                float inset = Mathf.Sign(offset) * .14f * Mathf.Clamp01(Distance);
                PortalTheme.Place(caption, .175f + inset, .04f, .825f + inset, .243f);
            }

            internal void FrameArt(float carouselPosition)
            {
                if (art.texture == null || ArtSlot.rect.height <= 1f) return;
                float targetRatio = ArtSlot.rect.width / ArtSlot.rect.height;
                float sourceRatio = (float)art.texture.width / art.texture.height;
                float width = Mathf.Min(1f, targetRatio / sourceRatio) * .965f;
                float height = Mathf.Min(1f, sourceRatio / targetRatio) * .965f;
                float time = Time.unscaledTime;
                float x = Mathf.Clamp(focus.x + .009f * Mathf.Sin(time * .39f + (int)World) +
                    .016f * Mathf.Sin((carouselPosition - (int)World) * 1.256637f) - width * .5f, 0f, 1f - width);
                float y = Mathf.Clamp(focus.y + .006f * Mathf.Sin(time * .46f + (int)World) - height * .5f, 0f, 1f - height);
                art.uvRect = new Rect(x, y, width, height);
            }
        }
    }

    internal sealed class CampaignWorldNavigation : MonoBehaviour, IMoveHandler
    {
        public Action<int> step;

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) step(-1);
            if (eventData.moveDir == MoveDirection.Right) step(1);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignWorldTrail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            for (int i = 0; i < 32; i++)
            {
                float start = i / 32f, end = start + .017f;
                Vector2 a = TrailPoint(rect, start);
                Vector2 b = TrailPoint(rect, end);
                var tint = color;
                tint.a *= .48f * Mathf.Sin(Mathf.PI * start);
                float height = Mathf.Max(1.4f, rect.height * .005f);
                int first = mesh.currentVertCount;
                mesh.AddVert(a - Vector2.up * height, tint, Vector2.zero);
                mesh.AddVert(b - Vector2.up * height, tint, Vector2.zero);
                mesh.AddVert(b + Vector2.up * height, tint, Vector2.zero);
                mesh.AddVert(a + Vector2.up * height, tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }

        private static Vector2 TrailPoint(Rect rect, float t)
        {
            float y = .095f + .44f * Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 1.48f);
            return new Vector2(rect.xMin + rect.width * t, rect.yMin + rect.height * y);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignPortalLock : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float size = Mathf.Min(rect.width, rect.height);
            Quad(-.34f, -.34f, .34f, .12f);
            Quad(-.24f, .08f, -.12f, .34f);
            Quad(.12f, .08f, .24f, .34f);
            Quad(-.14f, .29f, .14f, .43f);

            void Quad(float x0, float y0, float x1, float y1)
            {
                int first = mesh.currentVertCount;
                mesh.AddVert(rect.center + new Vector2(x0, y0) * size, color, Vector2.zero);
                mesh.AddVert(rect.center + new Vector2(x0, y1) * size, color, Vector2.zero);
                mesh.AddVert(rect.center + new Vector2(x1, y1) * size, color, Vector2.zero);
                mesh.AddVert(rect.center + new Vector2(x1, y0) * size, color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CampaignWorldWeather : MaskableGraphic
    {
        internal CampaignEnvironment world;

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float unit = Mathf.Min(rect.width, rect.height);
            for (int i = 0; i < 12; i++)
            {
                float time = Time.unscaledTime * (1f + i % 4 * .13f);
                float x = Mathf.Repeat(i * .317f, 1f);
                float y = Mathf.Repeat(i * .697f, 1f);
                float width = .009f, height = .009f, opacity = .55f;
                float tilt = 0f;
                int sides = 4;
                Color tint = color;
                switch (world)
                {
                    case CampaignEnvironment.Forest:
                        x = Mathf.Repeat(x + .026f * time + .035f * Mathf.Sin(time + i), 1f);
                        y = Mathf.Repeat(y - .07f * time, 1f);
                        width = .018f; height = .009f;
                        tilt = .75f * Mathf.Sin(time * 1.8f + i);
                        tint = Color.Lerp(tint, UiKit.Gold, .28f);
                        break;
                    case CampaignEnvironment.Volcano:
                        x = Mathf.Repeat(x + .029f * Mathf.Sin(time * 1.5f + i), 1f);
                        y = Mathf.Repeat(y + .17f * time, 1f);
                        tint = Color.Lerp(tint, UiKit.Gold, .55f);
                        width = .008f; height = .022f;
                        tilt = -.21f + .11f * Mathf.Sin(time * 1.5f);
                        break;
                    case CampaignEnvironment.Ice:
                        x = Mathf.Repeat(x + .115f * time, 1f);
                        y = i < 5 ? .19f + .045f * i : .09f + .84f * y;
                        width = i < 5 ? .27f : .014f;
                        height = i < 5 ? .052f : .018f;
                        opacity = i < 5 ? .26f : .56f;
                        sides = i < 5 ? 12 : 4;
                        break;
                    case CampaignEnvironment.Shadow:
                        x = i % 2 == 0 ? x * .29f : .71f + .29f * x;
                        y = Mathf.Repeat(y + .028f * time, 1f);
                        tint = UiKit.Gold;
                        opacity *= .44f + .56f * Mathf.Pow(Mathf.Sin(time * 2f + i), 2f);
                        width = .030f; height = .036f;
                        sides = 10;
                        break;
                    case CampaignEnvironment.Neon:
                        x = Mathf.Repeat(x + .30f * time, 1f);
                        y = .10f + .038f * (i % 4) + .47f * x;
                        width = .106f; height = .009f;
                        tilt = .37f;
                        opacity = .72f;
                        break;
                }
                tint.a = opacity * Mathf.Sin(Mathf.PI * x) * Mathf.Sin(Mathf.PI * y);
                var point = new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
                Shine(mesh, point, new Vector2(width, height) * unit, tilt, sides, tint);
            }
        }

        private static void Shine(VertexHelper mesh, Vector2 center, Vector2 size, float tilt, int sides, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            var edge = tint;
            edge.a = 0f;
            var x = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt)) * size.x;
            var y = Vector2.Perpendicular(x.normalized) * size.y;
            for (int i = 0; i < sides; i++)
            {
                float angle = -i * (Mathf.PI * 2f / sides);
                mesh.AddVert(center + Mathf.Cos(angle) * x + Mathf.Sin(angle) * y, edge, Vector2.zero);
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
            }
        }
    }
}
