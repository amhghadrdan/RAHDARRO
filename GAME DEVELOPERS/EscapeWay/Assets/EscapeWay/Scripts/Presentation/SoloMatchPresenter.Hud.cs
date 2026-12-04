using EscapeWay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloMatchPresenter
    {
        private readonly TMP_Text[] shieldStatus = new TMP_Text[2];
        private readonly Image[] clockRails = new Image[2];
        private readonly Image[] sideBadges = new Image[2];
        private TMP_Text rejectionText;
        private RectTransform rejection, pressMarker;
        private Image captionPanel;
        private Vector3 rejectedPoint;
        private bool hasRejectedPoint;
        private PointerEventData pointerEvent;
        private Transform dockedShop;

        private static TMP_Text Fit(TMP_Text text, float minimum, float maximum)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = minimum;
            text.fontSizeMax = maximum;
            return text;
        }

        private Image ClockRail(Transform card, Color tint)
        {
            var rail = UiKit.PanelAt(card, "ClockRail", .07f, .036f, .93f, .064f, new Color(.11f, .24f, .30f), false);
            rail.raycastTarget = false;
            var fill = UiKit.Rect(rail.transform, "Remaining", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            fill.color = tint;
            fill.raycastTarget = false;
            return fill;
        }

        private void UpdateCardStatus(int side, bool active, int seconds)
        {
            if (clockRails[side] == null) return;
            var tint = side == 0 ? UiKit.Cyan : UiKit.Gold;
            bool urgent = active && seconds <= 10;
            clockRails[side].color = urgent ? TimeWarning : active ? tint : UiKit.Muted;
            clockRails[side].rectTransform.anchorMax = new Vector2(
                Mathf.Clamp01((float)seconds / Mathf.Max(1, State.config.totalSeconds)), 1);
            sideBadges[side].color = active ? tint : Color.Lerp(tint, UiKit.Muted, .62f);
            bool shielded = State.config.IsCampaign && CampaignRules.HasShield(State.players[side], State.turn);
            shieldStatus[side].gameObject.SetActive(shielded);
        }

        private void PrepareBoardFeedback()
        {
            var bubble = UiKit.PanelAt(safe, "TargetRejection", .5f, .5f, .5f, .5f,
                new Color(.17f, .061f, .078f, .96f));
            bubble.raycastTarget = false;
            UiKit.Accent(bubble, TimeWarning);
            rejection = bubble.rectTransform;
            rejection.sizeDelta = new Vector2(260, 60);
            rejectionText = Fit(UiKit.Text(rejection, "Reason", "", .04f, .06f, .96f, .94f, 27,
                new Color(1f, .87f, .82f)), 19, 27);
            rejection.gameObject.SetActive(false);
            pressMarker = ReferenceIconGraphic.Add(safe, "PressMarker", ReferenceIconGraphic.Kind.Diamond,
                .5f, .5f, .5f, .5f).rectTransform;
            pressMarker.sizeDelta = new Vector2(27, 27);
            pressMarker.GetComponent<ReferenceIconGraphic>().color = new Color(.55f, 1f, .94f, .90f);
            pressMarker.gameObject.SetActive(false);
        }

        private void RejectTarget(Vector3 point, string reason)
        {
            if (rejection == null) return;
            rejectedPoint = point;
            rejectionText.text = reason;
            hasRejectedPoint = true;
            PositionRejection();
        }

        private void ClearRejection()
        {
            hasRejectedPoint = false;
            if (rejection != null) rejection.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (hasRejectedPoint) PositionRejection();
            if (modal != null && modal.name == "PauseMenu")
            {
                var shop = modal.transform.Find("CampaignShop");
                if (shop != null && shop != dockedShop && shop.gameObject.activeSelf)
                {
                    dockedShop = shop;
                    FitPauseSubpage(shop);
                }
            }
        }

        private void PositionRejection()
        {
            var rig = board != null ? board.cameraRig : null;
            bool show = hasRejectedPoint && Interactive() && rig != null;
            if (show)
            {
                var screen = rig.Camera.WorldToScreenPoint(rejectedPoint);
                show = screen.z > 0 && rig.ContainsPlayablePoint(screen);
                if (show && RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out var local))
                {
                    var bounds = safe.rect;
                    float halfWidth = rejection.rect.width * .5f;
                    local.x = Mathf.Clamp(local.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
                    local.y += rejection.rect.height * .76f;
                    rejection.localPosition = local;
                }
            }
            rejection.gameObject.SetActive(show);
        }

        private void ShowPressMarker(Vector2 point)
        {
            if (pressMarker == null || !Interactive() || State.phase != MatchPhase.Acting || !board.TryPoint(point, out var hit))
                return;
            if (mode == InputMode.Move && board.TryCell(point, out var cell)) hit = SoloBoardView.Position(cell);
            var screen = board.boardCamera.WorldToScreenPoint(hit + Vector3.up * .03f);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out var local)) return;
            pressMarker.localPosition = local;
            pressMarker.gameObject.SetActive(true);
        }

        private void HidePressMarker()
        {
            if (pressMarker != null) pressMarker.gameObject.SetActive(false);
        }

        private bool PointerHitsHud(Vector2 point)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            if (pointerEvent == null) pointerEvent = new PointerEventData(events);
            pointerEvent.position = point;
            cameraUiHits.Clear();
            events.RaycastAll(pointerEvent, cameraUiHits);
            return cameraUiHits.Count > 0;
        }

        private static void PutChoice(Button button, int index, int count, bool wide)
        {
            int columns = wide ? 2 : 3;
            int rows = Mathf.CeilToInt((float)count / columns);
            float width = .946f / columns;
            float height = .597f / rows;
            float right = .973f - index % columns * width;
            float top = .758f - index / columns * height;
            Place(button.transform, right - width + .008f, top - height + .014f, right, top);
        }

        private void ReflowPicker(RectTransform picker, bool wide)
        {
            Place(picker, wide ? .797f : .020f, wide ? .089f : .015f, .985f, wide ? .665f : .339f);
        }

        private static void FitPauseSubpage(Transform view)
        {
            var glass = view.GetComponent<Image>();
            glass.color = new Color(.022f, .078f, .108f, .97f);
            var backdrop = view.Find("Environment");
            if (backdrop != null) backdrop.gameObject.SetActive(false);
            PortalTheme.Responsive(view, wide => Place(view, wide ? .28f : .025f, .085f, wide ? .72f : .975f, .90f));
        }

        private void RefreshPausePreview()
        {
            if (!Interactive()) return;
            if (!precision.activeSelf || previewTurn != State.turn)
            {
                CancelPreview();
                return;
            }
            switch (mode)
            {
                case InputMode.Move: PreviewMove(target, false); break;
                case InputMode.Wall: Preview(); break;
                case InputMode.Bomb: AimBomb(wallId); break;
                case InputMode.Item: PrepareItem(campaignItem, wallId); break;
            }
        }
    }
}
