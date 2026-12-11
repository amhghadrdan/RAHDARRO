using System;
using EscapeWay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloMatchPresenter
    {
        private Button campaignItems, campaignPass;
        private CampaignItem campaignItem;

        public static void AddCampaignControls(RectTransform root)
        {
            UiKit.ButtonAt(root, "CampaignItems", "آیتم‌ها", .620f, .253f, .98f, .321f, false, 25).gameObject.SetActive(false);
            UiKit.ButtonAt(root, "CampaignPass", "پایان نوبت", .800f, .253f, .98f, .321f, false, 25).gameObject.SetActive(false);
        }

        private void BindCampaignControls()
        {
            if (safe.Find("CampaignItems") == null) AddCampaignControls(safe);
            campaignItems = safe.Find("CampaignItems").GetComponent<Button>();
            campaignPass = safe.Find("CampaignPass").GetComponent<Button>();
            campaignItems.onClick.AddListener(OpenCampaignItems);
            campaignPass.onClick.AddListener(() => { if (Interactive()) session.Send(CommandKind.EndTurn); });
        }

        private void RefreshCampaignControls(bool input, bool actions)
        {
            if (campaignItems == null) return;
            var player = State.players[0];
            int items = 0;
            for (int sku = CampaignRules.BombTypes; sku < player.stock.Length; sku++) items += player.stock[sku];
            bool pass = actions && input && State.phase == MatchPhase.Acting && !session.Engine.CanMove;
            LayoutCampaignControls(pass);
            campaignItems.gameObject.SetActive(actions && State.phase == MatchPhase.Acting);
            campaignItems.interactable = input && State.phase == MatchPhase.Acting && items > 0;
            UiKit.Label(campaignItems, $"آیتم‌ها ({items})");
            campaignPass.gameObject.SetActive(pass);
            UiKit.Label(wallButton, $"دیوار ({player.wallsLeft})");
        }

        private void LayoutCampaignControls(bool pass)
        {
            if (campaignItems == null) return;
            if (desktopHud)
            {
                Place(campaignItems.transform, .806f, .211f, .975f, .286f);
                Place(campaignPass.transform, .806f, .120f, .975f, .198f);
            }
            else
            {
                Place(campaignItems.transform, .620f, .253f, pass ? .79f : .98f, .321f);
                Place(campaignPass.transform, .800f, .253f, .98f, .321f);
            }
        }

        private static int BombStock(PlayerState player)
        {
            int count = 0;
            for (int sku = 0; sku < CampaignRules.BombTypes; sku++) count += player.stock[sku];
            return count;
        }

        private string CampaignResources(int player)
        {
            var pawn = State.players[player];
            bool awaitingQuota = State.openingBombRollsRemaining == 2 || (State.IsOpeningBombRoll && State.activePlayer == player);
            string quota = awaitingQuota ? "—" : pawn.bombsRemaining.ToString();
            return $"{CampaignRules.RemainingWalls(State, player)} دیوار • {BombStock(pawn)} بمب • سهمیه {quota}";
        }

        private void HandleCampaignTap(Vector2 point)
        {
            if (campaignItem == CampaignItem.Portal && board.TryCell(point, out var destination))
            {
                target = destination;
                PrepareItem(campaignItem, -1);
            }
            else if (campaignItem == CampaignItem.Portal)
                TargetItem(campaignItem, "یک خانهٔ باز تا فاصلهٔ دو خانه لمس کنید");
            else if (campaignItem == CampaignItem.Shield)
            {
                int wall = board.PickWall(point);
                if (wall >= 0) PrepareItem(campaignItem, wall);
                else if (wallId >= 0) TargetItem(campaignItem, "دیوار سالم خودتان را لمس کنید");
            }
        }

        private void PrepareItem(CampaignItem item, int wall)
        {
            campaignItem = item;
            mode = InputMode.Item;
            wallId = wall;
            previewTurn = State.turn;
            string error = session.Engine.CanUseItem(item, target, wall);
            selected = error.Length == 0;
            board.ClearPreview();
            string effect;
            switch (item)
            {
                case CampaignItem.Portal:
                    board.MarkEffect(SoloBoardView.Position(target), selected, true);
                    effect = $"انتقال به ردیف {target.y + 1}، ستون {target.x + 1}";
                    break;
                case CampaignItem.Shield:
                    var shieldPoint = wall < 0 ? SoloBoardView.Position(State.players[0].position) : board.WallAimPoint(wall);
                    board.MarkEffect(shieldPoint, selected, true);
                    effect = wall < 0 ? "سپر مهره تا نوبت بعد شما" : "سپر دیوار تا نوبت بعد شما";
                    break;
                case CampaignItem.Repair:
                    var rebuilt = State.walls.Find(w => w.id == wall);
                    if (rebuilt == null) { effect = error; break; }
                    board.PreviewWall(new Cell(rebuilt.x, rebuilt.y), rebuilt.orientation, rebuilt.kind, selected, State);
                    effect = $"بازسازی با سلامت {State.config.campaign.wallHealth} • ردیف {rebuilt.y + 1}، ستون {rebuilt.x + 1}";
                    break;
                default:
                    board.MarkEffect(SoloBoardView.Position(State.players[1].position), selected, false);
                    effect = "ربات نوبت بعدی را از دست می‌دهد";
                    break;
            }
            caption.text = selected ? effect : error;
            ShowPrecision();
        }

        private void OpenCampaignItems()
        {
            if (!Interactive() || State.phase != MatchPhase.Acting) return;
            var picker = OpenPicker("CampaignItemPicker", "آیتم‌های مرحله");
            var stock = State.players[0].stock;
            void Choose(string name, string label, CampaignItem item, float y, Action onClick)
            {
                int count = stock[(int)item];
                var button = UiKit.ButtonAt(picker, name, $"{label} • موجودی: {count}",
                    .07f, y, .93f, y + .099f, false, 29);
                PortalTheme.Picture(button.transform, "ItemArtwork", PortalTheme.Item(item), .04f, .048f, .24f, .952f, false);
                PortalTheme.Place(button.GetComponentInChildren<TMP_Text>(), .24f, .05f, .98f, .95f);
                button.interactable = count > 0;
                button.onClick.AddListener(() => { ClosePicker(); if (Interactive()) onClick(); });
            }
            Choose("PawnShield", "سپر مهره", CampaignItem.Shield, .714f, () => PrepareItem(CampaignItem.Shield, -1));
            Choose("WallShield", "سپر دیوار", CampaignItem.Shield, .590f,
                () => TargetItem(CampaignItem.Shield, "دیوار سالم خودتان را لمس کنید"));
            Choose("Portal", "پورتال", CampaignItem.Portal, .466f,
                () => TargetItem(CampaignItem.Portal, "خانهٔ باز تا فاصلهٔ دو خانه را لمس کنید"));
            Choose("Repair", "تعمیر دیوار", CampaignItem.Repair, .342f, OpenRepairList);
            Choose("Shock", "شوک الکتریکی", CampaignItem.Shock, .218f, () => PrepareItem(CampaignItem.Shock, -1));
            UiKit.ButtonAt(picker, "Back", "بازگشت", .08f, .046f, .92f, .15f, false, 29)
                .onClick.AddListener(ClosePicker);
        }

        private void TargetItem(CampaignItem item, string hint)
        {
            campaignItem = item;
            mode = InputMode.Item;
            selected = false;
            wallId = -1;
            previewTurn = -1;
            caption.text = hint;
            board.ClearPreview();
            ShowPrecision();
        }

        private void OpenRepairList()
        {
            var picker = OpenPicker("RepairTargets", "تعمیر دیوار خودی");
            int index = 0;
            foreach (var wall in State.walls)
            {
                if (wall.owner != 0 || wall.Alive) continue;
                int id = wall.id;
                float top = .80f - index / 2 * .106f;
                float x = index % 2 == 0 ? .045f : .515f;
                string error = session.Engine.CanUseItem(CampaignItem.Repair, default, id);
                string label = $"ردیف {wall.y + 1}، ستون {wall.x + 1}";
                if (error.Length > 0) label += "\n" + error;
                var choice = UiKit.ButtonAt(picker, "Repair" + id, label, x, top - .095f, x + .44f, top, false, 24);
                choice.interactable = error.Length == 0;
                choice.onClick.AddListener(() => { ClosePicker(); if (Interactive()) PrepareItem(CampaignItem.Repair, id); });
                index++;
            }
            if (index == 0) UiKit.Text(picker, "Empty", "دیوار تخریب‌شده‌ای ندارید", .05f, .45f, .95f, .58f);
            UiKit.ButtonAt(picker, "Back", "بازگشت", .06f, .045f, .94f, .13f, false, 28).onClick.AddListener(ClosePicker);
        }

        private void ConfirmAbandonCampaign()
        {
            ClosePause();
            modal = UiKit.Modal(safe, "ترک مرحله؟", "مرحله بسته می‌شود و پاداشی ندارد.", "ترک مرحله",
                () =>
                {
                    modal = null;
                    if (session.CampaignPreview || session.AbandonCampaign()) ReturnToCampaignMenu();
                    else { PauseDialog(); caption.text = "ذخیره ممکن نشد؛ دوباره تلاش کنید"; }
                },
                "بازگشت", () => { modal = null; PauseDialog(); });
        }

        private void ShowCampaignResult()
        {
            if (session.CampaignPreview)
            {
                modal = ReferenceResults.Open(safe, catalog, State, null, ReturnToCampaignMenu).gameObject;
                return;
            }
            if (!session.Campaign.Save(State))
            {
                modal = UiKit.Notice(safe, "ذخیرهٔ نتیجه انجام نشد",
                    "برای ثبت پاداش و بازشدن مرحلهٔ بعد دوباره تلاش کنید.", "تلاش دوباره", ShowCampaignResult);
                return;
            }
            var profile = session.Campaign.Profile;
            var reward = profile.lastReward;
            int character = State.config.characters[0];
            Action next = reward.nextStage > 0 ? () =>
            {
                session.CampaignStageToSelect = reward.nextStage;
                ReturnToCampaignMenu();
            } : null;
            modal = ReferenceResults.Open(safe, catalog, State, RetryCampaign, ReturnToCampaignMenu,
                profile.experience[character], reward, next).gameObject;
        }

        private void RetryCampaign()
        {
            if (loading) return;
            var config = State.config;
            if (session.StartCampaign(config.progressionLevel, config.characters[0], config.totalSeconds))
            {
                loading = true;
                MatchLoading.Open(safe, catalog);
            }
            else UiKit.Notice(modal.transform, "شروع مرحله انجام نشد", "دوباره تلاش کنید.", "بازگشت", null);
        }

        private void ReturnToCampaignMenu()
        {
            if (session.CampaignStageToSelect == 0) session.CampaignStageToSelect = State.config.campaign.number;
            session.CancelBot();
            session.ShowCampaignOnMenu = true;
            StopAllCoroutines();
            SceneManager.LoadScene("MainMenu");
        }
    }
}
