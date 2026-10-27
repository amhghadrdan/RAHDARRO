using System.Collections;
using System.Collections.Generic;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    public sealed class MatchPresenter : MonoBehaviour
    {
        public GameCatalog catalog;
        public BoardView board;
        public Button rollButton, endButton, moveButton, wallButton, bombButton, repairButton, pauseButton;
        public Button confirmButton, cancelButton, rotateButton;
        public GameObject defaultActions, previewActions;
        public Image[] cards, portraits;
        public TMP_Text[] names, stats, clocks;
        public TMP_Text turnLabel, statusLabel;
        public Image[] chargePips;
        public GameObject[] chargeRows;
        public int ViewPlayerId => board.perspective.ViewPlayerId;
        public DiceFace firstDie, secondDie;
        private enum InputMode { Move, Wall, Bomb, Repair }
        private InputMode mode;
        private GameSession session;
        private Cell target;
        private WallOrientation orientation;
        private int selectedWall = -1;
        private bool hasTarget, resultShown;
        private GameObject modal;
        public GameObject precisionControls;
        private int previewTurn;
        private float clockRefresh, messageUntil;
        private string transientMessage;
        public string ModeName => mode.ToString();
        public bool HasModal => modal != null;

        public void BuildLayout(GameCatalog data)
        {
            catalog=data; UiKit.Catalog=data;
            UiKit.Text(transform,"SmallTitle","راه در رو",.12f,.95f,.82f,.997f,57,UiKit.Cyan);
            pauseButton=UiKit.ButtonAt(transform,"Pause","توقف",.82f,.952f,.96f,.995f,false,25);
            cards=new Image[2]; portraits=new Image[2]; names=new TMP_Text[2]; stats=new TMP_Text[2]; clocks=new TMP_Text[2];
            chargeRows=new GameObject[2]; chargePips=new Image[10];
            CreatePlayerCard(1,.82f,.94f); CreatePlayerCard(0,.23f,.34f);
            turnLabel=UiKit.Text(transform,"TurnStatus","",.04f,.341f,.96f,.368f,29,UiKit.Gold);
            statusLabel=UiKit.Text(transform,"ActionStatus","",.04f,.198f,.96f,.225f,25,UiKit.Muted);
            moveButton=UiKit.ActionButton(transform,"MoveMode","حرکت",data.moveIcon,.045f,.035f,.33f,.18f);
            wallButton=UiKit.ActionButton(transform,"WallMode","دیوار",data.wallIcon,.355f,.035f,.64f,.18f);
            bombButton=UiKit.ActionButton(transform,"BombMode","بمب",data.bombIcon,.665f,.035f,.955f,.18f);
            repairButton=UiKit.ButtonAt(transform,"RepairMode","",0,0,.01f,.01f); repairButton.gameObject.SetActive(false);
            defaultActions=UiKit.Rect(transform,"DefaultActions",0,.035f,1,.18f).gameObject;
            rollButton=UiKit.ButtonAt(defaultActions.transform,"RollDice","تاس شارژ",.045f,0,.955f,1,true,41);
            var label=rollButton.GetComponentInChildren<TMP_Text>().rectTransform; label.anchorMin=new Vector2(.48f,.06f);
            var d1=UiKit.PanelAt(rollButton.transform,"DieOne",.065f,.23f,.22f,.77f,new Color(.9f,.97f,1),false);
            var d2=UiKit.PanelAt(rollButton.transform,"DieTwo",.26f,.23f,.415f,.77f,new Color(.9f,.97f,1),false);
            firstDie=d1.gameObject.AddComponent<DiceFace>(); secondDie=d2.gameObject.AddComponent<DiceFace>(); d1.raycastTarget=d2.raycastTarget=false;
            firstDie.SetFace(1); secondDie.SetFace(1);
            endButton=UiKit.ButtonAt(defaultActions.transform,"EndTurn","",0,0,.01f,.01f); endButton.gameObject.SetActive(false);
            previewActions=UiKit.Rect(transform,"PreviewActions",0,.027f,1,.105f).gameObject;
            cancelButton=UiKit.ButtonAt(previewActions.transform,"CancelPreview","لغو",.045f,0,.285f,1,false,33);
            rotateButton=UiKit.ButtonAt(previewActions.transform,"RotateWall","چرخش",.315f,0,.555f,1,false,33);
            confirmButton=UiKit.ButtonAt(previewActions.transform,"ConfirmAction","تأیید",.585f,0,.955f,1,true,33);
            precisionControls=UiKit.Rect(transform,"WallPrecision",.035f,.115f,.965f,.192f).gameObject;
            string[] ids={"WallLeft","WallRight","WallUp","WallDown"}, labels={"ستون -","ستون +","ردیف +","ردیف -"};
            for(int i=0;i<4;i++) UiKit.ButtonAt(precisionControls.transform,ids[i],labels[i],i*.25f+.01f,0,i*.25f+.24f,1,false,26);
            precisionControls.SetActive(false); previewActions.SetActive(false);
            UiKit.Text(transform,"ViewSimulation","شبیه‌سازی دو دید",.05f,.002f,.95f,.023f,18,UiKit.Muted);
        }
        private void CreatePlayerCard(int player,float y0,float y1)
        {
            var card=UiKit.PanelAt(transform,"Player"+player+"HUD",.045f,y0,.955f,y1,UiKit.Panel); cards[player]=card;
            UiKit.Accent(card,player==0?UiKit.Cyan:UiKit.Gold);
            portraits[player]=UiKit.Portrait(card.transform,"Portrait",null,.01f,.02f,.245f,.98f);
            names[player]=UiKit.Text(card.transform,"Name","",.24f,.63f,.97f,.94f,29);
            clocks[player]=UiKit.Text(card.transform,"Clock","02:00",.255f,.15f,.59f,.61f,53,player==0?UiKit.Cyan:UiKit.Gold,false);
            stats[player]=UiKit.Text(card.transform,"Inventory","",.58f,.33f,.97f,.63f,26,UiKit.Muted);
            chargeRows[player]=UiKit.Rect(card.transform,"ChargeBar",.60f,.12f,.94f,.28f).gameObject;
            for(int i=0;i<5;i++) chargePips[player*5+i]=UiKit.PanelAt(chargeRows[player].transform,"Pip"+i,i*.20f+.02f,0,i*.20f+.18f,1,UiKit.Cyan,false);
        }
        private void Start()
        {
            UiKit.Catalog = catalog; UiKit.EnsureEventSystem(); session = GameSession.Ensure(catalog); GameAudio.Ensure(catalog);
            if (board == null) board = FindObjectOfType<BoardView>();
            if (session.Engine == null && !session.Resume()) session.NewMatch(catalog.balance.CreateConfig());
            board.Bind(session.Engine.State);
            session.Changed += Changed;
            rollButton.onClick.AddListener(() => Send(CommandKind.Roll));
            var nudges = new[] { new Cell(-1, 0), new Cell(1, 0), new Cell(0, 1), new Cell(0, -1) };
            for (int i = 0; i < 4; i++) { var d = nudges[i]; precisionControls.transform.GetChild(i).GetComponent<Button>().onClick.AddListener(() => {
                target = new Cell(Mathf.Clamp(target.x + d.x, 0, 7), Mathf.Clamp(target.y + d.y, 0, 7)); UpdateWallPreview(); }); }
            moveButton.onClick.AddListener(() => SelectMode(InputMode.Move)); wallButton.onClick.AddListener(() => SelectMode(InputMode.Wall));
            bombButton.onClick.AddListener(() => SelectMode(InputMode.Bomb)); repairButton.onClick.AddListener(() => SelectMode(InputMode.Repair));
            pauseButton.onClick.AddListener(Pause); confirmButton.onClick.AddListener(Confirm); cancelButton.onClick.AddListener(CancelPreview);
            rotateButton.onClick.AddListener(() => { orientation = orientation == WallOrientation.Horizontal ? WallOrientation.Vertical : WallOrientation.Horizontal; UpdateWallPreview(); });
            foreach (var image in portraits) image.preserveAspect = true;
            for (int i = 0; i < 2; i++) portraits[i].sprite = catalog.characters[session.Engine.State.config.characters[i]].portrait;
            board.perspective.SnapToPlayer(session.Engine.State.activePlayer);
            session.ClockArmed=false; Refresh();
            if(session.Engine.State.phase==MatchPhase.Finished) ShowResult();
            else if(session.RestoredSession) { session.Busy=false; Pause(); }
            else StartCoroutine(Countdown());
        }
        private IEnumerator Countdown()
        {
            session.Busy=true; session.ClockArmed=false; Refresh();
            var layer=UiKit.PanelAt(transform,"CountdownLayer",.25f,.46f,.75f,.65f,UiKit.Panel).gameObject;
            var label=UiKit.Text(layer.transform,"Number","۳",.05f,.05f,.95f,.95f,112,UiKit.Gold);
            foreach(var number in new[]{"۳","۲","۱"})
            { label.text=number; float t=0; while(t<.7f) { if(!session.Paused)t+=Time.unscaledDeltaTime; yield return null; } }
            Destroy(layer); yield return PresentTurn(false); Debug.Log("ESCAPE_MATCH_READY");
        }
        private IEnumerator PresentTurn(bool animate)
        {
            var state=session.Engine.State; string matchId=state.matchId; int turn=state.turn, player=state.activePlayer;
            session.Busy=true; session.ClockArmed=false; session.Save(false); board.HidePreview(); Refresh();
            turnLabel.text="در حال تغییر دید • بازیکن "+(player+1);
            if(animate) yield return board.perspective.TransitionToPlayer(player); else board.perspective.SnapToPlayer(player);
            while(session.Paused) yield return null;
            if(!session.BeginPresentedTurn(matchId,turn,player)) yield break;
            mode=InputMode.Move; transientMessage=null; CancelPreview(); Refresh();
        }
        private void Update()
        {
            if (session == null || session.Engine == null) return;
            if (Time.unscaledTime >= clockRefresh) { RefreshClocks(); clockRefresh = Time.unscaledTime + .1f; }
            if (session.BackgroundPause && modal == null) { session.BackgroundPause = false; Pause(); }
            if (Input.GetKeyDown(KeyCode.Escape))
            { if (session.Engine.State.phase != MatchPhase.Finished && modal == null) Pause(); }
            if (session.Paused || session.Busy || board.perspective.IsTransitioning || modal != null || session.Engine.State.phase == MatchPhase.Finished) return;
            Vector2 point;
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase != TouchPhase.Began || EventSystem.current.IsPointerOverGameObject(touch.fingerId)) return;
                point = touch.position;
            }
            else
            {
                if (!Input.GetMouseButtonDown(0) || EventSystem.current.IsPointerOverGameObject()) return;
                point = Input.mousePosition;
            }
            BoardTapped(point);
        }
        private void BoardTapped(Vector2 point)
        {
            var s = session.Engine.State;
            if (s.handoverPending || s.phase == MatchPhase.AwaitRoll) { Message("ابتدا تاس شارژ را بریزید"); return; }
            if (mode == InputMode.Move)
            {
                if (!board.TryCell(point, out target)) return;
                var path = BoardRules.FindPath(s, s.players[s.activePlayer].position, target, 1);
                if (path == null) { s.telemetry.previewRejections++; Message("فقط یک خانهٔ مجاورِ آزاد؛ پرش از حریف ممنوع است"); return; }
                board.ShowPath(path); previewTurn = s.turn; hasTarget = true; selectedWall = -1; ShowPreviewControls();
                Message("مسیر انتخاب شد: " + path.Count + " گام  •  برای حرکت تأیید کنید");
            }
            else if (mode == InputMode.Wall)
            { if (board.TryAnchor(point, out target)) { hasTarget = true; previewTurn = s.turn; UpdateWallPreview(); } }
            else
            {
                int id = board.PickWall(point, s, mode == InputMode.Repair);
                if (id < 0) { Message("یک دیوار را لمس کنید"); return; }
                var wall = s.walls.Find(w => w.id == id);
                if (mode == InputMode.Repair && wall.owner != s.activePlayer) { Message("تعمیر فقط برای دیوار خودتان است"); return; }
                selectedWall = id; hasTarget = true; previewTurn = s.turn; board.HighlightWall(id); ShowPreviewControls();
                UiKit.Label(confirmButton, mode == InputMode.Bomb ? "انفجار" : wall.Alive ? "تعمیر • ۲۰" : "بازسازی • ۳۰");
                Message("سلامت: " + wall.health + "٪  •  " + (mode == InputMode.Bomb ? "بمب " + s.config.arcadeBombDamage : wall.Alive ? "هزینهٔ تعمیر: ۲۰ سکه" : "هزینهٔ بازسازی: ۳۰ سکه"));
            }
        }
        private void SelectMode(InputMode selected)
        {
            CancelPreview(); mode = selected;
            Message(selected == InputMode.Wall ? "مرز خانه‌ها را لمس کنید و جهت دیوار را انتخاب کنید" : selected == InputMode.Bomb ? "یک دیوار برای بمب انتخاب کنید" : selected == InputMode.Repair ? "دیوار آسیب‌دیده یا جای دیوار تخریب‌شدهٔ خودتان را لمس کنید" : "خانهٔ مقصد را لمس کنید");
            Refresh();
        }
        private void UpdateWallPreview()
        {
            if (!hasTarget || mode != InputMode.Wall) return;
            var error = session.Engine.CanPlace(target.x, target.y, orientation);
            if (error != "") session.Engine.State.telemetry.previewRejections++;
            board.ShowWall(target, orientation, error == ""); ShowPreviewControls(); confirmButton.interactable = error == "";
            Message((error == "" ? "معتبر؛ با کلیدها دقیق کنید و تأیید بزنید" : "نامعتبر: " + error) + " • " + (target.x + 1) + "،" + (target.y + 1));
        }
        private void ShowPreviewControls()
        {
            defaultActions.SetActive(false); previewActions.SetActive(true); confirmButton.interactable = true;
            rotateButton.gameObject.SetActive(mode == InputMode.Wall); Refresh();
            UiKit.Label(confirmButton, mode == InputMode.Move ? "حرکت" : mode == InputMode.Wall ? "نصب دیوار" : "تأیید");
        }
        public void CancelPreview()
        { hasTarget = false; selectedWall = -1; board.HidePreview(); previewActions.SetActive(false); defaultActions.SetActive(true); Refresh(); }
        private void Confirm()
        {
            if (!hasTarget || previewTurn != session.Engine.State.turn) return;
            var kind = mode == InputMode.Move ? CommandKind.Move : mode == InputMode.Wall ? CommandKind.PlaceWall : mode == InputMode.Bomb ? CommandKind.Bomb :
                session.Engine.State.walls.Find(w => w.id == selectedWall).Alive ? CommandKind.Repair : CommandKind.Rebuild;
            Send(kind, target, selectedWall);
        }
        private void Send(CommandKind kind, Cell cell = default(Cell), int wallId = -1)
        {
            var result = session.Send(kind, cell, wallId, orientation);
            if (!result.accepted) { Message(result.error); GameAudio.Instance.Play("error"); }
        }
        private void Changed(CommandResult result)
        {
            hasTarget = false; selectedWall = -1; board.HidePreview(); previewActions.SetActive(false); defaultActions.SetActive(true);
            StartCoroutine(AnimateEvents(result));
        }
        private IEnumerator AnimateEvents(CommandResult result)
        {
            session.Busy = true; session.ClockArmed=false; Refresh();
            foreach (var item in result.events)
            {
                GameAudio.Instance.Play(item.kind);
                if (item.kind == "roll")
                {
                    float time = 0;
                    while (time < .48f) { if (!session.Paused) time += Time.unscaledDeltaTime; firstDie.SetFace(Random.Range(1, 7)); secondDie.SetFace(Random.Range(1, 7)); yield return null; }
                    firstDie.SetFace(session.Engine.State.die1); secondDie.SetFace(session.Engine.State.die2);
                }
                if (item.kind == "move") yield return board.AnimateMove(item.player, item.path);
                if (item.kind == "bomb") yield return board.Burst(item.wallId,item.player);
                board.SyncWalls(session.Engine.State);
            }
            if(session.Engine.State.phase==MatchPhase.Finished)
            { session.Busy=false; session.ClockArmed=false; session.Save(); Refresh(); ShowResult(); }
            else yield return PresentTurn(session.Engine.State.handoverPending);
            Debug.Log("ESCAPE_STATE turn=" + session.Engine.State.turn + " phase=" + session.Engine.State.phase + " active=" + session.Engine.State.activePlayer);
        }
        private void Message(string text) { transientMessage = text; messageUntil = Time.unscaledTime + 5; statusLabel.text = text; }
        private void RefreshClocks()
        {
            var s = session.Engine.State;
            for (int i = 0; i < 2; i++)
            {
                int value = Mathf.CeilToInt((float)s.players[i].secondsLeft);
                clocks[i].text = (value / 60).ToString("00") + ":" + (value % 60).ToString("00");
                clocks[i].color = value <= 15 ? new Color(1, .3f, .25f) : i == 0 ? UiKit.Cyan : UiKit.Gold;
            }
            if (transientMessage != null && Time.unscaledTime > messageUntil) { transientMessage = null; Refresh(); }
        }
        private void Refresh()
        {
            if(session==null||session.Engine==null) return;
            var s=session.Engine.State; bool arcade=s.config.mode==MatchMode.Arcade;
            bool available=!session.Busy&&!session.Paused&&!s.handoverPending&&modal==null&&s.phase!=MatchPhase.Finished;
            int owner=board.perspective.ViewPlayerId;
            for(int i=0;i<2;i++)
            {
                var r=cards[i].rectTransform; bool mine=i==owner;
                r.anchorMin=new Vector2(.045f,mine?.23f:.82f); r.anchorMax=new Vector2(.955f,mine?.34f:.94f);
                names[i].text=(mine?"شما":"حریف")+" • بازیکن "+(i+1)+" • "+catalog.characters[s.config.characters[i]].displayName;
                stats[i].text="دیوار "+s.players[i].wallsLeft+(arcade?" | شارژ "+s.players[i].charge+"/"+s.config.maxCharge:"");
                cards[i].color=mine?new Color(.055f,.13f,.20f):UiKit.Panel;
                var accent=i==0?UiKit.Cyan:UiKit.Gold; UiKit.Accent(cards[i],accent);
                chargeRows[i].SetActive(arcade);
                for(int j=0;j<5;j++) chargePips[i*5+j].color=j<s.players[i].charge*5f/s.config.maxCharge?accent:new Color(.10f,.18f,.24f);
            }
            firstDie.SetFace(s.die1>0?s.die1:1); secondDie.SetFace(s.die2>0?s.die2:1);
            turnLabel.text=(s.handoverPending||session.Busy?"تغییر دید":"نوبت شما")+" • "+(arcade?"آرکید آزمایشی":"رقابتی");
            if(transientMessage==null) statusLabel.text=s.phase==MatchPhase.AwaitRoll?"تاس فقط شارژ می‌دهد؛ حرکت یک خانه است":"یک حرکت یا یک دیوار • بدون پرش";
            bool rolling=arcade&&s.phase==MatchPhase.AwaitRoll&&!previewActions.activeSelf;
            defaultActions.SetActive(rolling); rollButton.interactable=available&&rolling;
            UiKit.Label(rollButton,"تاس شارژ");
            moveButton.interactable=available&&session.Engine.CanMove;
            wallButton.interactable=available&&s.phase==MatchPhase.Acting&&s.players[s.activePlayer].wallsLeft>0;
            bombButton.interactable=available&&session.Engine.CanBomb;
            bool actions=!previewActions.activeSelf&&!rolling;
            moveButton.gameObject.SetActive(actions); wallButton.gameObject.SetActive(actions); bombButton.gameObject.SetActive(arcade&&actions);
            SetActionRect(moveButton,.045f,arcade?.33f:.48f); SetActionRect(wallButton,arcade?.355f:.52f,arcade?.64f:.955f); SetActionRect(bombButton,.665f,.955f);
            precisionControls.SetActive(previewActions.activeSelf&&mode==InputMode.Wall);
            confirmButton.interactable=available&&hasTarget&&previewTurn==s.turn;
            if(mode==InputMode.Wall&&hasTarget) confirmButton.interactable&=session.Engine.CanPlace(target.x,target.y,orientation)=="";
            if(mode==InputMode.Bomb) confirmButton.interactable&=session.Engine.CanBomb;
            foreach(var button in new[]{moveButton,wallButton,bombButton}) UiKit.Accent(button.GetComponent<Image>(),UiKit.Cyan);
            var selected=mode==InputMode.Move?moveButton:mode==InputMode.Wall?wallButton:bombButton;
            UiKit.Accent(selected.GetComponent<Image>(),owner==0?UiKit.Cyan:UiKit.Gold);
            board.ShowLegalMoves(s,available&&mode==InputMode.Move&&s.phase==MatchPhase.Acting&&!hasTarget); RefreshClocks();
        }
        private static void SetActionRect(Button button,float x0,float x1)
        { var r=button.GetComponent<RectTransform>(); r.anchorMin=new Vector2(x0,.035f); r.anchorMax=new Vector2(x1,.18f); }
        private void Pause()
        {
            if (modal != null || session.Engine.State.phase == MatchPhase.Finished) return;
            session.SetPaused(true);
            if (session.Engine.State.phase == MatchPhase.Finished) return;
            Refresh();
            modal = UiKit.PanelAt(transform, "PauseOverlay", 0, 0, 1, 1, new Color(0, .015f, .04f, .94f), false).gameObject;
            var panel = UiKit.PanelAt(modal.transform, "PauseDialog", .08f, .24f, .92f, .79f, UiKit.Panel);
            UiKit.Text(panel.transform, "Title", "بازی متوقف است", .04f, .83f, .96f, .96f, 49, UiKit.Gold);
            UiKit.Text(panel.transform, "Notice", "مسابقه ذخیره شده و ساعت‌ها متوقف‌اند", .04f, .74f, .96f, .83f, 28, UiKit.Muted);
            AddVolume(panel.transform, "MusicVolume", "موسیقی", .59f, GameAudio.Instance.MusicVolume, value => GameAudio.Instance.SetVolumes(value, GameAudio.Instance.EffectsVolume));
            AddVolume(panel.transform, "EffectsVolume", "جلوه‌های صوتی", .43f, GameAudio.Instance.EffectsVolume, value => GameAudio.Instance.SetVolumes(GameAudio.Instance.MusicVolume, value));
            var resume = UiKit.ButtonAt(panel.transform, "Resume", "ادامهٔ بازی", .07f, .255f, .93f, .37f, true, 35);
            var sound = UiKit.ButtonAt(panel.transform, "Sound", GameAudio.Instance.Muted ? "روشن‌کردن صدا" : "قطع صدا", .07f, .11f, .48f, .22f, false, 28);
            var exit = UiKit.ButtonAt(panel.transform, "ExitToMenu", "بازگشت به منو", .52f, .11f, .93f, .22f, false, 28);
            var help = UiKit.ButtonAt(panel.transform, "InGameHelp", "راهنمای بازی", .25f, .018f, .75f, .085f, false, 25);
            resume.onClick.AddListener(() => { Destroy(modal); modal = null; session.BackgroundPause = false; session.SetPaused(false); if(!session.ClockArmed&&!session.Busy) StartCoroutine(PresentTurn(false)); Refresh(); });
            sound.onClick.AddListener(() => { GameAudio.Instance.Toggle(); UiKit.Label(sound, GameAudio.Instance.Muted ? "روشن‌کردن صدا" : "قطع صدا"); });
            exit.onClick.AddListener(() => UiKit.Modal(modal.transform, "بازگشت به منو؟", "مسابقه ذخیره می‌شود و بعداً می‌توانید آن را ادامه دهید.", "ذخیره و خروج", GoMenu));
            help.onClick.AddListener(() => UiKit.Modal(modal.transform, "راهنمای بازی", MenuPresenter.HelpText(session.Engine.State.config.mode), "فهمیدم", null));
        }
        private void AddVolume(Transform parent, string name, string label, float y, float value, UnityEngine.Events.UnityAction<float> change)
        {
            UiKit.Text(parent, name + "Label", label, .08f, y + .065f, .92f, y + .13f, 28, UiKit.Muted);
            var background = UiKit.PanelAt(parent, name, .12f, y, .88f, y + .06f, new Color(.1f, .23f, .31f));
            var slider = background.gameObject.AddComponent<Slider>(); slider.minValue = 0; slider.maxValue = 1;
            var fill = UiKit.PanelAt(background.transform, "Fill", 0, .3f, 1, .7f, UiKit.Cyan, false);
            var handleArea = UiKit.Rect(background.transform, "HandleArea", .02f, -.2f, .98f, 1.2f);
            var handle = UiKit.PanelAt(handleArea, "Handle", .4f, 0, .6f, 1, UiKit.Gold, false);
            handle.rectTransform.sizeDelta = new Vector2(34, 0);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.value = value; slider.onValueChanged.AddListener(change);
        }
        private void ShowResult()
        {
            if (resultShown) return; resultShown = true;
            var s = session.Engine.State; session.ClockArmed = false;
            modal = UiKit.PanelAt(transform, "ResultOverlay", 0, 0, 1, 1, new Color(0, .015f, .04f, .94f), false).gameObject;
            var card = UiKit.PanelAt(modal.transform, "ResultCard", .065f, .20f, .935f, .83f, UiKit.Panel);
            UiKit.Text(card.transform, "Victory", s.winner==ViewPlayerId?"پیروزی شما!":"پیروزی حریف", .05f, .79f, .95f, .95f, 80, UiKit.Gold);
            UiKit.Portrait(card.transform, "WinnerPortrait", catalog.characters[s.config.characters[s.winner]].portrait, .29f, .48f, .71f, .79f);
            UiKit.Text(card.transform, "Winner", "بازیکن " + (s.winner + 1) + " برنده شد", .04f, .39f, .96f, .50f, 43, UiKit.Cyan);
            string reason = s.finishReason == "goal" ? "رسیدن به مقصد" : s.finishReason == "timeout" ? "پایان زمان حریف" : "انصراف حریف";
            UiKit.Text(card.transform, "ResultDetails", reason + "\nامتیاز بازیکن ۱: " + s.scores[0] + "   •   بازیکن ۲: " + s.scores[1], .04f, .24f, .96f, .39f, 30);
            var replay = UiKit.ButtonAt(card.transform, "Replay", "بازی مجدد • شروع‌کنندهٔ برعکس", .07f, .12f, .93f, .22f, true, 34);
            var menu = UiKit.ButtonAt(card.transform, "Menu", "منوی اصلی", .07f, .015f, .93f, .105f, false, 30);
            replay.onClick.AddListener(() => { session.NewMatch(s.config.Rematch()); SceneManager.LoadScene("Match"); }); menu.onClick.AddListener(GoMenu);
            Debug.Log("ESCAPE_RESULT winner=" + s.winner + " reason=" + s.finishReason);
        }
        private void GoMenu() { session.ClockArmed = false; session.Save(); SceneManager.LoadScene("MainMenu"); }
        private void OnDestroy()
        { if (session != null) { session.Changed -= Changed; session.ClockArmed = false; } }
    }
}
