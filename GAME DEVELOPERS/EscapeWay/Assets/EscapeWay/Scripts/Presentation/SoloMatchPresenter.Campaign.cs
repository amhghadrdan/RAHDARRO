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
            UiKit.ButtonAt(root, "CampaignItems", "آیتم‌ها", .02f, .245f, .27f, .29f, false, 25).gameObject.SetActive(false);
            UiKit.ButtonAt(root, "CampaignPass", "پایان نوبت", .29f, .245f, .56f, .29f, false, 25).gameObject.SetActive(false);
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
            campaignItems.gameObject.SetActive(actions);
            campaignItems.interactable = input && State.phase == MatchPhase.Acting && items > 0;
            UiKit.Label(campaignItems, $"آیتم‌ها ({items})");
            campaignPass.gameObject.SetActive(actions && input && State.phase == MatchPhase.Acting && !session.Engine.CanMove);
            UiKit.Label(bombButton, $"بمب ({Math.Min(BombStock(player), player.bombsRemaining)})");
            UiKit.Label(wallButton, $"دیوار ({player.wallsLeft})");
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

        private void CampaignTurnCaption()
        {
            if (State.IsOpeningBombRoll) return;
            caption.text = State.activePlayer != 0 ? "نوبت ربات" : "یک خانهٔ مجاور یا اقدام دیگری را انتخاب کنید";
        }

        private bool HandleCampaignTap(Vector2 point)
        {
            if (mode == InputMode.Move && board.TryCell(point, out var cell))
            {
                target = cell;
                selected = CampaignRules.CanMove(State, target, out var teleport);
                previewTurn = State.turn;
                board.PreviewCampaignMove(target, selected, teleport);
                caption.text = !selected ? "یک خانهٔ مجاورِ آزاد را انتخاب کنید" :
                    teleport.HasValue ? "حرکت و عبور از پورتال • تأیید کنید" : "حرکت به خانهٔ انتخاب‌شده • تأیید کنید";
                ShowPrecision();
                return true;
            }

            if (mode == InputMode.Bomb)
            {
                wallId = board.PickWall(point);
                var wall = State.walls.Find(candidate => candidate.id == wallId && candidate.Alive);
                selected = wall != null && session.Engine.CanUseBomb(bombKind);
                previewTurn = State.turn;
                board.PreviewBomb(State, wallId, bombKind);
                if (selected)
                {
                    int damage = CampaignRules.BombDamage(State, wall, bombKind);
                    string health = $"سلامت {wall.health} ← {wall.health - damage}";
                    caption.text = CampaignRules.HasShield(wall, State.turn) ? $"{health} • سپر فعال" : health;
                }
                else caption.text = "یک دیوار سالم را انتخاب کنید";
                ShowPrecision();
                return true;
            }

            if (mode != InputMode.Item) return false;
            if (campaignItem == CampaignItem.Portal && board.TryCell(point, out var destination))
            {
                target = destination;
                PrepareItem(campaignItem, -1);
                board.Mark(SoloBoardView.Position(target), selected);
            }
            else if (campaignItem == CampaignItem.Shield)
            {
                int wall = board.PickWall(point);
                if (wall >= 0)
                {
                    PrepareItem(campaignItem, wall);
                    board.Mark(board.WallAimPoint(wall), selected);
                }
            }
            return true;
        }

        private void PrepareItem(CampaignItem item, int wall)
        {
            campaignItem = item;
            mode = InputMode.Item;
            wallId = wall;
            previewTurn = State.turn;
            string error = session.Engine.CanUseItem(item, target, wall);
            selected = error.Length == 0;
            caption.text = selected ? CampaignText.Product((int)item) + " • تأیید کنید" : error;
            board.ClearPreview();
            ShowPrecision();
        }

        private void OpenCampaignItems()
        {
            if (!Interactive() || State.phase != MatchPhase.Acting) return;
            modal = UiKit.PanelAt(safe, "CampaignItemPicker", .04f, .10f, .96f, .90f, UiKit.Navy).gameObject;
            UiKit.Text(modal.transform, "Heading", "آیتم‌های مرحله", .05f, .86f, .95f, .98f, 39, UiKit.Gold);
            var stock = State.players[0].stock;

            void Choose(string name, string label, CampaignItem item, float y, Action onClick)
            {
                var button = UiKit.ButtonAt(modal.transform, name, label + $" × {stock[(int)item]}",
                    .07f, y, .93f, y + .095f, false, 28);
                button.interactable = stock[(int)item] > 0;
                button.onClick.AddListener(() => { CloseCampaignModal(); onClick(); });
            }

            Choose("PawnShield", "سپر مهره", CampaignItem.Shield, .715f, () => PrepareItem(CampaignItem.Shield, -1));
            Choose("WallShield", "سپر دیوار", CampaignItem.Shield, .60f, () => TargetItem(CampaignItem.Shield, "دیوار سالم خودتان را لمس کنید"));
            Choose("Portal", "پورتال", CampaignItem.Portal, .485f, () => TargetItem(CampaignItem.Portal, "خانهٔ مقصد را لمس کنید"));
            Choose("Repair", "تعمیر دیوار", CampaignItem.Repair, .37f, OpenRepairList);
            Choose("Shock", "شوک الکتریکی", CampaignItem.Shock, .255f, () => PrepareItem(CampaignItem.Shock, -1));
            UiKit.ButtonAt(modal.transform, "Back", "بازگشت", .08f, .06f, .92f, .16f, false, 28).onClick.AddListener(CloseCampaignModal);
        }

        private void TargetItem(CampaignItem item, string hint)
        {
            campaignItem = item;
            mode = InputMode.Item;
            selected = false;
            caption.text = hint;
            board.ClearPreview();
            ShowPrecision();
        }

        private void OpenRepairList()
        {
            modal = UiKit.PanelAt(safe, "RepairTargets", .04f, .09f, .96f, .91f, UiKit.Navy).gameObject;
            UiKit.Text(modal.transform, "Heading", "دیوارهای تخریب‌شدهٔ شما", .06f, .87f, .94f, .97f, 34, UiKit.Gold);
            int index = 0;
            foreach (var wall in State.walls)
            {
                if (wall.owner != 0 || wall.Alive) continue;
                int id = wall.id;
                float top = .82f - index / 2 * .108f;
                float x = index % 2 == 0 ? .06f : .52f;
                var choice = UiKit.ButtonAt(modal.transform, "Repair" + id, $"ردیف {wall.y + 1}، ستون {wall.x + 1}",
                    x, top - .088f, x + .42f, top, false, 25);
                choice.interactable = session.Engine.CanUseItem(CampaignItem.Repair, default, id) == "";
                choice.onClick.AddListener(() => { CloseCampaignModal(); PrepareItem(CampaignItem.Repair, id); });
                index++;
            }
            if (index == 0) UiKit.Text(modal.transform, "Empty", "دیوار تخریب‌شده‌ای ندارید", .05f, .45f, .95f, .58f);
            UiKit.ButtonAt(modal.transform, "Back", "بازگشت", .06f, .045f, .94f, .13f, false, 26).onClick.AddListener(CloseCampaignModal);
        }

        private void CloseCampaignModal()
        {
            Destroy(modal);
            modal = null;
        }

        private void ConfirmAbandonCampaign()
        {
            CloseCampaignModal();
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
            var panel = Instantiate(catalog.campaignResultUI, safe, false);
            modal = panel;
            panel.transform.Find("Banner").gameObject.SetActive(false);
            var details = panel.transform.Find("Details").GetComponent<TMP_Text>();
            var next = panel.transform.Find("Continue").GetComponent<Button>();
            var back = panel.transform.Find("Back").GetComponent<Button>();
            string reason;
            switch (State.finishReason)
            {
                case "goal": reason = "رسیدن به مقصد"; break;
                case "walls": reason = "اتمام دیوارها"; break;
                case "resign": reason = "ترک مسابقه"; break;
                default: reason = "پایان زمان"; break;
            }
            string summary = $"{(State.winner == 0 ? "پیروزی" : "شکست")} در مرحلهٔ {State.config.progressionLevel}\n{reason}\n" +
                $"امتیاز شما: {State.scores[0]} • امتیاز ربات: {State.scores[1]}\n" +
                $"زمان شما: {ResultTime(0)} • زمان ربات: {ResultTime(1)}";
            void BindReward()
            {
                if (session.CampaignPreview)
                {
                    details.text = summary;
                    next.gameObject.SetActive(false);
                    ShowArtwork();
                    return;
                }
                if (!session.Campaign.Save(State))
                {
                    details.text = summary + "\nذخیرهٔ نتیجه ممکن نشد";
                    UiKit.Label(next, "تلاش دوباره برای ذخیره");
                    next.onClick.RemoveAllListeners();
                    next.onClick.AddListener(BindReward);
                    back.interactable = false;
                    return;
                }

                var reward = session.Campaign.Profile.lastReward;
                details.text = summary + $"\n{reward.experience} تجربه • {reward.coins} سکه";
                if (reward.tier > reward.previousTier) details.text += $"\nارتقا به سطح {reward.tier}";
                if (reward.completedCampaign) details.text += "\nکمپین تکمیل شد";
                else if (reward.nextStage > 0) details.text += $"\nمرحلهٔ {reward.nextStage} باز شد";
                next.onClick.RemoveAllListeners();
                next.gameObject.SetActive(reward.nextStage > 0);
                UiKit.Label(next, "مرحلهٔ بعد");
                next.onClick.AddListener(ReturnToCampaignMenu);
                back.interactable = true;
                ShowArtwork();
            }

            void ShowArtwork()
            {
                panel.SetActive(false);
                GameObject result = null;
                result = ReferenceResults.Open(safe, catalog, State, ContinueFromArtwork, ReturnToCampaignMenu).gameObject;
                modal = result;

                void ContinueFromArtwork()
                {
                    if (State.winner != 0 && !session.CampaignPreview &&
                        session.StartCampaign(State.config.progressionLevel, State.config.characters[0], State.config.totalSeconds))
                    {
                        loading = true;
                        MatchLoading.Open(safe, catalog);
                        return;
                    }

                    result.SetActive(false);
                    Destroy(result);
                    modal = panel;
                    panel.SetActive(true);
                }
            }

            back.onClick.AddListener(ReturnToCampaignMenu);
            BindReward();
        }

        private string ResultTime(int player)
        {
            int seconds = (int)Math.Ceiling(State.players[player].secondsLeft);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private void ReturnToCampaignMenu()
        {
            session.CancelBot();
            session.ShowCampaignOnMenu = true;
            StopAllCoroutines();
            SceneManager.LoadScene("MainMenu");
        }
    }
}
