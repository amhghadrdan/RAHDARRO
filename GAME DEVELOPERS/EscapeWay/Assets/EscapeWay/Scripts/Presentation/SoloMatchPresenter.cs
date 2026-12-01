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
    public sealed partial class SoloMatchPresenter : MonoBehaviour
    {
        public GameCatalog catalog;
        public SoloBoardView board;
        public bool HasModal=>modal!=null;
        public string ModeName=>mode.ToString();
        private enum InputMode { Move,Wall,Bomb,Item }
        private InputMode mode;
        private GameSession session;
        [SerializeField] private RectTransform safe;
        private GameObject modal;
        [SerializeField] private GameObject precision;
        [SerializeField] private TMP_Text title,caption,cameraHint;
        [SerializeField] private TMP_Text[] scores=new TMP_Text[2];
        private readonly int[] lastScore={-1,-1};
        [SerializeField] private TMP_Text[] clocks=new TMP_Text[2],resources=new TMP_Text[2];
        private readonly int[] lastClock={-1,-1};
        [SerializeField] private Button moveButton,wallButton,bombButton,confirm,overviewButton,zoomInButton,zoomOutButton,angleButton;
        [SerializeField] private RectTransform humanCard;
        [SerializeField] private Vector2 humanMin,humanMax,captionMin,captionMax;
        private bool controlsBound;
        private MatchState previewState;
        private bool pointerHeld,dragging,pointerOnDice;
        private bool pinching,suppressSinglePointerUntilRelease;
        private float pinchDistance;
        private int pinchFinger0,pinchFinger1;
        private readonly List<RaycastResult> cameraUiHits=new List<RaycastResult>();
        private Vector2 pointerStart,pointerLast;
        private float nextHudRefresh, tiltAt;
        public GameObject arrows;
        private WallKind wallKind;
        private BombKind bombKind;
        private WallOrientation orientation;
        private Cell target;
        private int wallId=-1,previewTurn=-1;
        private bool selected,resultShown,loading;
        private MatchState State=>session!=null?session.Engine.State:previewState;
        public void BuildLayout(MatchState snapshot=null)
        {
            previewState=snapshot;
            UiKit.Catalog=catalog;UiKit.EnsureEventSystem();safe=UiKit.CreateCanvas("MatchUI");safe.parent.SetParent(transform,false);
            var stars=safe.parent.Find("Stars");if(stars!=null)stars.gameObject.SetActive(false);
            UiKit.ButtonAt(safe,"Pause","توقف",.86f,.918f,.985f,.985f,false,25);
            Card(0,.112f,.174f);Card(1,.918f,.985f);
            UiKit.Text(safe,"Title","راه در رو",.30f,.89f,.73f,.915f,24,UiKit.Cyan);
            var level=UiKit.Text(safe,"MatchLevel",$"سطح {State.config.progressionLevel}",.015f,.896f,.27f,.918f,22,UiKit.Muted);
            level.gameObject.SetActive(State.config.progressionLevel>0);
            title=UiKit.Text(safe,"Turn","",.51f,.846f,.98f,.884f,26,UiKit.Gold);
            overviewButton=UiKit.ButtonAt(safe,"Overview","کل میدان",.015f,.836f,.25f,.895f,false,25);
            zoomInButton=UiKit.ButtonAt(safe,"ZoomIn","+",.27f,.836f,.37f,.895f,false,34);
            zoomOutButton=UiKit.ButtonAt(safe,"ZoomOut","−",.39f,.836f,.49f,.895f,false,34);
            angleButton=UiKit.ButtonAt(safe,"CameraAngle","زاویه 45°",.015f,.778f,.25f,.829f,false,26);
            var scoreBar=UiKit.PanelAt(safe,"LiveScores",.27f,.778f,.985f,.829f,UiKit.Panel);
            scores[0]=UiKit.Text(scoreBar.transform,"HumanScore","",.01f,.12f,.50f,.88f,26,UiKit.Cyan);
            scores[1]=UiKit.Text(scoreBar.transform,"RobotScore","",.50f,.12f,.99f,.88f,26,UiKit.Gold);
            caption=UiKit.Text(safe,"Caption","برای جابه‌جایی دوربین، روی زمین بکشید",.02f,.181f,.98f,.217f,25,UiKit.Gold);
            cameraHint=UiKit.Text(safe,"CameraHint","دو انگشت برای زوم • کشیدن برای جابه‌جایی",.02f,.218f,.98f,.239f,18,UiKit.Muted);
            moveButton=UiKit.ActionButton(safe,"Move","حرکت",catalog.visuals.characterPortraits[State.config.characters[0]],.02f,.014f,.328f,.102f);
            bombButton=UiKit.ActionButton(safe,"Bomb","بمب",catalog.visuals.bombIcons[0],.346f,.014f,.654f,.102f);
            wallButton=UiKit.ActionButton(safe,"Wall","دیوار",catalog.visuals.wallIcons[0],.672f,.014f,.98f,.102f);
            precision=UiKit.PanelAt(safe,"PrecisionControls",.015f,.009f,.985f,.188f,UiKit.Panel).gameObject;
            UiKit.ButtonAt(precision.transform,"ColumnMinus","ستون −",.015f,.55f,.245f,.98f,false,24);
            UiKit.ButtonAt(precision.transform,"ColumnPlus","ستون +",.255f,.55f,.485f,.98f,false,24);
            UiKit.ButtonAt(precision.transform,"RowMinus","ردیف −",.495f,.55f,.725f,.98f,false,24);
            UiKit.ButtonAt(precision.transform,"RowPlus","ردیف +",.735f,.55f,.985f,.98f,false,24);
            UiKit.ButtonAt(precision.transform,"Rotate","چرخش",.015f,.03f,.315f,.49f,false,28);
            UiKit.ButtonAt(precision.transform,"Cancel","لغو",.345f,.03f,.645f,.49f,false,28);
            confirm=UiKit.ButtonAt(precision.transform,"Confirm","تأیید",.675f,.03f,.985f,.49f,true,28);
            precision.SetActive(false);
            AddCampaignControls(safe);
            BindControls();
            Refresh();
        }
        private void BindControls()
        {
            if(controlsBound)return;
            controlsBound=true;
            safe.Find("Pause").GetComponent<Button>().onClick.AddListener(Pause);
            if (arrows != null)
            {
                foreach (var button in arrows.GetComponentsInChildren<Button>(true))
                {
                    Vector2Int step = button.name == "Up" ? Vector2Int.up : button.name == "Down" ? Vector2Int.down :
                        button.name == "Left" ? Vector2Int.left : Vector2Int.right;
                    button.onClick.AddListener(() => Aim(step.x, step.y));
                }
            }
            overviewButton.onClick.AddListener(()=>{if(Interactive())StartCoroutine(ToggleOverview());});
            zoomInButton.onClick.AddListener(()=>ZoomCamera(.85f));zoomOutButton.onClick.AddListener(()=>ZoomCamera(1/.85f));
            angleButton.onClick.AddListener(()=>{if(!CanControlCamera())return;pointerHeld=false;board.cameraRig.SetAngledView(!board.cameraRig.AngledView);Refresh();});
            moveButton.onClick.AddListener(()=>{if(!Interactive())return;if(State.phase==MatchPhase.AwaitRoll){session.Send(CommandKind.Roll);return;}CancelPreview();mode=InputMode.Move;board.LegalMoves(State);caption.text="یک خانهٔ مجاور را انتخاب کنید";});
            bombButton.onClick.AddListener(()=>Equipment(true));wallButton.onClick.AddListener(()=>Equipment(false));
            precision.transform.Find("ColumnMinus").GetComponent<Button>().onClick.AddListener(()=>Nudge(-1,0));
            precision.transform.Find("ColumnPlus").GetComponent<Button>().onClick.AddListener(()=>Nudge(1,0));
            precision.transform.Find("RowMinus").GetComponent<Button>().onClick.AddListener(()=>Nudge(0,-1));
            precision.transform.Find("RowPlus").GetComponent<Button>().onClick.AddListener(()=>Nudge(0,1));
            precision.transform.Find("Rotate").GetComponent<Button>().onClick.AddListener(()=>{if(Interactive()&&mode==InputMode.Wall){orientation=orientation==WallOrientation.Horizontal?WallOrientation.Vertical:WallOrientation.Horizontal;Preview();}});
            precision.transform.Find("Cancel").GetComponent<Button>().onClick.AddListener(CancelPreview);confirm.onClick.AddListener(Confirm);
            // Capture the designer's normal layout; precision mode applies offsets to it.
            humanCard=(RectTransform)safe.Find("Human");humanMin=humanCard.anchorMin;humanMax=humanCard.anchorMax;
            captionMin=caption.rectTransform.anchorMin;captionMax=caption.rectTransform.anchorMax;
        }
        private void Card(int player,float low,float high)
        {
            int character=State.config.characters[player];var panel=UiKit.PanelAt(safe,player==0?"Human":"Robot",.015f,low,player==0?.985f:.845f,high,UiKit.Panel);UiKit.Accent(panel,player==0?UiKit.Cyan:UiKit.Gold);
            UiKit.Portrait(panel.transform,"Portrait",catalog.visuals.characterPortraits[character],.01f,.02f,.135f,.98f);
            UiKit.Text(panel.transform,"Name",(player==0?"شما • ":"ربات • ")+catalog.characters[character].displayName,.14f,.50f,.68f,.96f,26);
            clocks[player]=UiKit.Text(panel.transform,"Clock","",.70f,.12f,.99f,.88f,44,player==0?UiKit.Cyan:UiKit.Gold,false);
            resources[player]=UiKit.Text(panel.transform,"Resources","",.14f,.04f,.69f,.49f,22,UiKit.Muted);
        }
        private void Start()
        {
            session=GameSession.Ensure(catalog);GameAudio.Ensure(catalog);
            if(session.Engine==null)
            {
                var config=catalog.balance.CreateConfig(MatchMode.Arcade);
                config.rulesVersion=3;config.solo=true;config.useOpeningBombQuota=true;
                session.NewMatch(config, trackProgression: true);
            }
            if(board==null){board=new GameObject("Arena").AddComponent<SoloBoardView>();board.transform.SetParent(transform,false);board.Build(catalog.visuals,State);}
            else board.Initialize(State);
            if(safe==null)BuildLayout();else BindControls();
            if (State.config.IsCampaign) BindCampaignControls();
            RefreshPlayerCards();session.Changed+=Changed;session.Busy=true;session.ClockArmed=false;Refresh();
            if(session.RestoredSession){session.SetPaused(true);PauseDialog();}if(State.phase==MatchPhase.Finished)StartCoroutine(Finish());else StartCoroutine(Begin(!session.RestoredSession));Debug.Log("ESCAPE_V04_MATCH_READY");
        }
        private void RefreshPlayerCards()
        {
            var level=safe.Find("MatchLevel").GetComponent<TMP_Text>();
            level.text=State.config.IsCampaign ? $"مرحله {State.config.progressionLevel}" : $"سطح {State.config.progressionLevel}";level.gameObject.SetActive(State.config.progressionLevel>0);
            for(int i=0;i<2;i++)
            {
                int character=State.config.characters[i];var card=safe.Find(i==0?"Human":"Robot");
                card.Find("Portrait").GetComponent<Image>().sprite=catalog.characters[character].portrait;
                card.Find("Name").GetComponent<TMP_Text>().text=(i==0?"شما • ":"ربات • ")+catalog.characters[character].displayName;
            }
            moveButton.transform.Find("ActionIcon").GetComponent<Image>().sprite=catalog.moveIcon;
        }
        private IEnumerator Begin(bool countdown=false)
        {
            string id=State.matchId;int turn=State.turn,player=State.activePlayer;
            if(countdown&&turn==1)GameAudio.Instance?.Play("start");
            if(countdown&&turn==1)for(int i=3;i>0;i--){caption.text="شروع در "+i;yield return Delay(MatchPacing.CountdownBeat);}
            while(session.Paused)yield return null;
            if(session.BeginPresentedTurn(id,turn,player))
            {
                caption.text=player==0?"نوبت شما":"نوبت ربات";
                if(State.IsOpeningBombRoll)
                    caption.text=player==0?"برای تعیین سهمیهٔ بمب، تاس‌ها را لمس کنید":"ربات برای سهمیهٔ بمب تاس می‌ریزد";
                else if(player==0&&State.phase==MatchPhase.AwaitRoll)
                    caption.text="برای شارژ، تاس‌ها را لمس کنید";
                if (State.config.IsCampaign) CampaignTurnCaption();
                Refresh();if(player==0&&State.phase==MatchPhase.Acting)board.LegalMoves(State);
            }
        }
        private IEnumerator Delay(float duration){float t=0;while(t<duration){if(!session.Paused)t+=Time.unscaledDeltaTime;yield return null;}}
        private bool Interactive()=>!loading&&session!=null&&!session.Paused&&!session.Busy&&session.ClockArmed&&session.HumanTurn&&State.phase!=MatchPhase.Finished&&modal==null;
        private bool CanControlCamera()=>!loading&&session!=null&&session.Engine!=null&&!session.Paused&&modal==null&&State.phase!=MatchPhase.Finished&&board!=null&&board.cameraRig!=null;
        private bool CameraGesturePoint(Vector2 point)
        {
            if(!CanControlCamera()||!board.cameraRig.ContainsPlayablePoint(point)||board.physicalDice!=null&&board.physicalDice.ContainsScreenPoint(point))return false;
            if(EventSystem.current==null)return true;
            cameraUiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},cameraUiHits);
            return cameraUiHits.Count==0;
        }
        private void ZoomCamera(float factor)
        {
            if(!CanControlCamera())return;
            board.cameraRig.ZoomBy(factor);Refresh();
        }
        // Shared touch entry points keep platform input and PlayMode gesture checks on the same route.
        public bool BeginPinch(Vector2 first,Vector2 second)
        {
            pointerHeld=false;dragging=false;suppressSinglePointerUntilRelease=true;pinching=false;
            if(!CameraGesturePoint(first)||!CameraGesturePoint(second))return false;
            pinchDistance=Vector2.Distance(first,second);pinching=pinchDistance>1;return pinching;
        }
        public void UpdatePinch(Vector2 first,Vector2 second)
        {
            if(!pinching||!CanControlCamera()){pinching=false;return;}
            float distance=Vector2.Distance(first,second);
            if(distance<=1)return;
            board.cameraRig.ZoomBy(pinchDistance/distance);pinchDistance=distance;
        }
        public void EndPinch(){pinching=false;pointerHeld=false;}
        private bool FindPinchTouch(int id,out Touch touch)
        {
            for(int i=0;i<Input.touchCount;i++){var candidate=Input.GetTouch(i);if(candidate.fingerId==id){touch=candidate;return candidate.phase!=TouchPhase.Ended&&candidate.phase!=TouchPhase.Canceled;}}
            touch=default;return false;
        }
        private void Update()
        {
            if(loading||session==null||session.Engine==null)return;if(Time.unscaledTime>=nextHudRefresh){Refresh();nextHudRefresh=Time.unscaledTime+.1f;}
            if(session.BackgroundPause){session.BackgroundPause=false;if(modal==null)PauseDialog();}
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (modal == null) Pause();
                else if (modal.GetComponentInChildren<ReferenceSettings>() == null)
                {
                    var store = modal.GetComponent<CampaignMenu>();
                    if (store != null && store.IsOpen) store.Back();
                    else
                    {
                        var back = modal.transform.Find("Frame/Accept") ?? modal.transform.Find("Dialog/Cancel") ??
                            modal.transform.Find("CloseEquipment") ?? modal.transform.Find("Back") ?? modal.transform.Find("PortraitComposition/Cancel");
                        var button = back == null ? null : back.GetComponent<Button>();
                        if (button != null && button.interactable) button.onClick.Invoke();
                    }
                }
                return;
            }
            if(!CanControlCamera()){pointerHeld=false;pinching=false;if(Input.touchCount>0)suppressSinglePointerUntilRelease=true;return;}
            if (GamePreferences.MoveInput == 2 && Interactive() && !precision.activeSelf && Time.unscaledTime > tiltAt)
            {
                Vector3 tilt = Input.acceleration;
                if (Mathf.Abs(tilt.x) > .45f || Mathf.Abs(tilt.y) > .55f)
                {
                    Aim(Mathf.Abs(tilt.x) > Mathf.Abs(tilt.y) ? (int)Mathf.Sign(tilt.x) : 0,
                        Mathf.Abs(tilt.x) > Mathf.Abs(tilt.y) ? 0 : (int)Mathf.Sign(tilt.y));
                    tiltAt = Time.unscaledTime + .8f;
                }
            }
            if(Input.touchCount>1)
            {
                if(!pinching&&!suppressSinglePointerUntilRelease)
                {
                    var first=Input.GetTouch(0);var second=Input.GetTouch(1);
                    pinchFinger0=first.fingerId;pinchFinger1=second.fingerId;
                    BeginPinch(first.position,second.position);
                }
                else if(pinching)
                {
                    if(FindPinchTouch(pinchFinger0,out var first)&&FindPinchTouch(pinchFinger1,out var second))UpdatePinch(first.position,second.position);
                    else EndPinch();
                }
                return;
            }
            if(pinching)EndPinch();
            if(suppressSinglePointerUntilRelease)
            {
                if(Input.touchCount==0){suppressSinglePointerUntilRelease=false;pointerHeld=false;}
                return;
            }
            if(Input.touchCount==0&&Mathf.Abs(Input.mouseScrollDelta.y)>.001f&&CameraGesturePoint(Input.mousePosition))
                ZoomCamera(Mathf.Exp(-Input.mouseScrollDelta.y*.15f));
            Vector2 p=Input.touchCount>0?Input.GetTouch(0).position:(Vector2)Input.mousePosition;
            bool begin=Input.touchCount>0?Input.GetTouch(0).phase==TouchPhase.Began:Input.GetMouseButtonDown(0);
            bool end=Input.touchCount>0?Input.GetTouch(0).phase==TouchPhase.Ended:Input.GetMouseButtonUp(0);
            if(begin)
            {
                if(EventSystem.current!=null&&(Input.touchCount>0?EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId):EventSystem.current.IsPointerOverGameObject()))return;
                pointerHeld=true;dragging=false;pointerStart=pointerLast=p;
                pointerOnDice=board.physicalDice!=null&&board.physicalDice.ContainsScreenPoint(p);
            }
            if(!pointerHeld)return;
            if(Input.touchCount>0&&Input.GetTouch(0).phase==TouchPhase.Canceled){pointerHeld=false;return;}
            if(Vector2.Distance(p,pointerStart)>Mathf.Max(14,Screen.dpi*.075f))dragging=true;
            bool swipe = GamePreferences.MoveInput == 0 && Interactive() && mode == InputMode.Move && State.phase == MatchPhase.Acting;
            if(end && dragging && swipe)
            {
                Vector2 delta = p - pointerStart;
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) Aim((int)Mathf.Sign(delta.x), 0);
                else Aim(0, (int)Mathf.Sign(delta.y));
            }
            if(dragging&&!swipe&&!pointerOnDice)board.cameraRig?.Pan(pointerLast, GamePreferences.Reverse ? new Vector2(2 * pointerLast.x - p.x, p.y) : p);
            pointerLast=p;
            if(end){pointerHeld=false;if(!dragging)Tap(p);}
        }
        private IEnumerator ToggleOverview()
        {
            if(board.cameraRig==null)yield break;
            var id=State.matchId;int turn=State.turn,player=State.activePlayer;
            session.SuspendForPresentation();pointerHeld=false;Refresh();
            board.cameraRig.SetOverview(!board.cameraRig.Overview);
            yield return board.ReturnCamera();
            session.BeginPresentedTurn(id,turn,player);Refresh();
        }
        public void Tap(Vector2 point)
        {
            if(!Interactive()||suppressSinglePointerUntilRelease)return;
            if(board.physicalDice!=null&&board.physicalDice.ContainsScreenPoint(point))
            {if(State.phase==MatchPhase.AwaitRoll)session.Send(CommandKind.Roll);return;}
            if(State.phase!=MatchPhase.Acting)return;
            if (State.config.IsCampaign && HandleCampaignTap(point)) return;
            if(mode==InputMode.Move&&board.TryCell(point,out var cell))
            {target=cell;selected=BoardRules.CanStep(State,State.players[0].position,target);previewTurn=State.turn;board.ClearPreview();board.Mark(SoloBoardView.Position(target),selected);caption.text=selected?"حرکت یک خانه • تأیید کنید":"فقط خانهٔ مجاورِ آزاد مجاز است";ShowPrecision();}
            else if(mode==InputMode.Wall&&board.TryAnchor(point,out var anchor)){target=anchor;Preview();}
            else if(mode==InputMode.Bomb){wallId=board.PickWall(point);selected=wallId>=0;previewTurn=State.turn;if(selected){board.PreviewBomb(State,wallId,bombKind);var w=State.walls.Find(v=>v.id==wallId);caption.text=catalog.visuals.bombNames[(int)bombKind]+" • سلامت "+w.health+" • سپر "+w.shield+(bombKind==BombKind.Magic?" • آسیب به دیوار خودی هم ممکن است":"");}ShowPrecision();}
        }
        private void Aim(int x, int y)
        {
            if (!Interactive() || State.phase != MatchPhase.Acting || mode != InputMode.Move) return;
            var from = State.players[0].position;
            target = new Cell(from.x + x, from.y + y);
            selected = State.config.IsCampaign ? CampaignRules.CanMove(State, target, out _) : BoardRules.CanStep(State, from, target);
            previewTurn = State.turn;
            board.ClearPreview();
            board.Mark(SoloBoardView.Position(target), selected);
            caption.text = selected ? "حرکت را تأیید کنید" : "مسیر بسته است";
            ShowPrecision();
        }

        private void Nudge(int x,int y){if(mode!=InputMode.Wall||!Interactive())return;target=new Cell(Mathf.Clamp(target.x+x,0,7),Mathf.Clamp(target.y+y,0,7));Preview();}
        private void Preview()
        {
            var error=session.Engine.CanPlace(target.x,target.y,orientation,wallKind);selected=error=="";previewTurn=State.turn;
            board.PreviewWall(target,orientation,wallKind,selected);caption.text=selected?(State.config.IsCampaign ? "سلامت "+State.config.campaign.wallHealth : catalog.visuals.wallNames[(int)wallKind])+" • ردیف "+(target.y+1)+" / ستون "+(target.x+1):error;ShowPrecision();
        }
        private void ShowPrecision()
        {
            precision.SetActive(true);moveButton.gameObject.SetActive(false);bombButton.gameObject.SetActive(false);wallButton.gameObject.SetActive(false);
            foreach(var name in new[]{"ColumnMinus","ColumnPlus","RowMinus","RowPlus","Rotate"})precision.transform.Find(name).gameObject.SetActive(mode==InputMode.Wall);
            confirm.interactable=selected;
        }
        private void CancelPreview()
        {mode=InputMode.Move;selected=false;wallId=-1;previewTurn=-1;precision.SetActive(false);board.ClearPreview();if(Interactive()&&State.phase==MatchPhase.Acting)board.LegalMoves(State);Refresh();}
        private void Confirm()
        {
            if(!Interactive()||!selected||previewTurn!=State.turn)return;
            if (mode == InputMode.Item)
            {
                var action = session.Send(CommandKind.UseItem, target, wallId, item: campaignItem);
                if (!action.accepted) caption.text = action.error;
                return;
            }
            var kind=mode==InputMode.Move?CommandKind.Move:mode==InputMode.Wall?CommandKind.PlaceWall:CommandKind.Bomb;
            var result=session.Send(kind,target,wallId,orientation,wallKind,bombKind);if(!result.accepted)caption.text=result.error;
        }
        private void SelectWall(WallKind kind)
        {if(!Interactive())return;wallKind=kind;mode=InputMode.Wall;target=new Cell(3,3);Preview();}
        private void Equipment(bool bombs)
        {
            if(!Interactive()||State.phase!=MatchPhase.Acting)return;
            if (State.config.IsCampaign && !bombs) { SelectWall(State.config.campaign.wallKind); return; }
            modal=UiKit.PanelAt(safe,"Equipment",.015f,.025f,.985f,.94f,new Color(.025f,.065f,.115f,.99f)).gameObject;
            UiKit.Text(modal.transform,"Heading",bombs?"بمب را انتخاب کنید":"دیوار را انتخاب کنید",.04f,.87f,.96f,.98f,44,UiKit.Gold);
            int count=bombs?6:4,rows=bombs?3:2;
            for(int i=0;i<count;i++)
            {
                int k=i;float x=.03f+(i%2)*.49f,top=.86f-(i/2)*(.74f/rows),bottom=top-.74f/rows+.015f;
                string label;bool available;
                if(bombs)
                {
                    var d=BombDefinition.Get((BombKind)i,State.config.balanceVersion);
                    string cost=State.config.useOpeningBombQuota?"":" • "+d.cost+" شارژ";
                    label=catalog.visuals.bombNames[i]+cost+"\n"+(d.damage+" آسیب"+(d.tickDamage>0?" + دو نوبت "+d.tickDamage:d.piercing?" نفوذی":i==(int)BombKind.Magic?" گروهی":""));
                    available=session.Engine.CanUseBomb((BombKind)i);
                }
                else{var d=WallDefinition.Get((WallKind)i);label=catalog.visuals.wallNames[i]+" × "+State.players[0].wallInventory[i]+"\nسلامت "+d.health+(d.shield>0?" + سپر ۴۰":d.resistance>0?" • دفاع ۲۰":"");available=State.players[0].wallInventory[i]>0;}
                if (State.config.IsCampaign && bombs)
                    label = $"{CampaignText.Product(i)} × {State.players[0].stock[i]}\n{CampaignRules.DamagePercent((BombKind)i)}٪ آسیب";
                var b=UiKit.ActionButton(modal.transform,(bombs?"BombType":"WallType")+i,label,bombs?catalog.visuals.bombIcons[i]:catalog.visuals.wallIcons[i],x,bottom,x+.45f,top);b.interactable=available;
                b.onClick.AddListener(()=>{Destroy(modal);modal=null;if(bombs){bombKind=(BombKind)k;mode=InputMode.Bomb;selected=false;board.ClearPreview();caption.text="دیوار هدف را لمس کنید • "+catalog.visuals.bombNames[k];ShowPrecision();}else SelectWall((WallKind)k);});
            }
            UiKit.ButtonAt(modal.transform,"CloseEquipment","بازگشت",.10f,.02f,.90f,.10f,false,32).onClick.AddListener(()=>{Destroy(modal);modal=null;});
        }
        private void Changed(CommandResult result)
        {
            session.Busy=true;session.ClockArmed=false;board.ClearPreview();selected=false;precision.SetActive(false);mode=InputMode.Move;Refresh();StartCoroutine(Animate(result));
        }
        private IEnumerator Animate(CommandResult result)
        {
            var state = State;
            foreach(var e in result.events)
            {
                if (session == null || session.Engine?.State != state) yield break;
                if (state.config.IsCampaign && (e.kind == "skip" || e.kind == "trap"))
                {
                    string side = e.player == 0 ? "شما" : "ربات";
                    caption.text = e.kind == "skip" ? $"نوبت {side} رد شد" : $"تله: نوبت بعدی {side} رد می‌شود";
                    yield return Delay(.6f);
                    continue;
                }
                if(e.kind=="turn"||e.kind=="finish")continue;
                if(e.kind=="roll"&&state.config.useOpeningBombQuota)
                    caption.text=e.player==0?"پرتاب تاس شما":"پرتاب تاس ربات";
                yield return board.Play(e,state);
            }
            yield return board.ReturnCamera();
            if (session == null || session.Engine?.State != state) yield break;
            board.Sync(state);
            if(state.phase==MatchPhase.Finished){yield return Finish();yield break;}
            yield return Begin();
        }
        private IEnumerator Finish()
        {
            if(resultShown)yield break;resultShown=true;session.CancelBot();session.Busy=true;session.ClockArmed=false;
            GameAudio.Instance?.Play(State.winner==0?"finish":"lose");yield return board.Result(State.winner);
            board.boardCamera.enabled=false;
            if (State.config.IsCampaign)
            {
                ShowCampaignResult();
                GamePreferences.Pulse();
                yield break;
            }
            modal=ReferenceResults.Open(safe,catalog,State,LoadRematch,ToMenu,session.Experience).gameObject;
            GamePreferences.Pulse();
        }
        private void Pause(){if(loading||State.phase==MatchPhase.Finished||modal!=null)return;session.SetPaused(true);PauseDialog();}
        private void PauseDialog()
        {
            modal = Instantiate(catalog.pauseUI, safe, false);
            var frame = modal.transform.Find("Frame");
            var accept = frame.Find("Accept").GetComponent<Button>();
            accept.onClick.AddListener(() => { ClosePause(); session.SetPaused(false); });
            frame.Find("Cancel").GetComponent<Button>().onClick.AddListener(() => { ClosePause(); ConfirmExit(); });
            frame.Find("Sound").GetComponent<Button>().onClick.AddListener(() => ReferenceSettings.Open(modal.transform,catalog,State.config.characters[0]));
            var pauseArt = frame.GetComponent<Image>().sprite;
            var balance = ReferencePicture.Wallet(frame, pauseArt, new Rect(.126f, .041f, .091f, .031f));
            void RefreshBalance() => ReferencePicture.UpdateValue(balance, session.Campaign.Profile.coins.ToString(), "1250");
            RefreshBalance();
            ReferencePicture.Hit(frame, "PauseIcon", new Rect(.884f, .022f, .096f, .085f), () => accept.onClick.Invoke());
            ReferencePicture.Hit(frame, "PauseBalance", new Rect(.039f, .021f, .251f, .077f), () =>
            {
                if (modal != null)
                {
                    var shop = modal.GetComponent<CampaignMenu>() ?? modal.AddComponent<CampaignMenu>();
                    shop.OpenShop(session, catalog, RefreshBalance);
                }
            });
            var restart = frame.Find("Restart").GetComponent<Button>();
            restart.onClick.AddListener(() =>
            {
                ClosePause();
                if (State.config.IsCampaign) { ConfirmAbandonCampaign(); return; }
                modal = UiKit.Modal(safe, "مسابقه از اول شروع شود؟", "پیشرفت این مسابقه جایگزین می‌شود.", "شروع دوباره", LoadRematch, "بازگشت", PauseDialog);
            });
        }
        private void LoadRematch()
        {
            if (loading) return;
            loading = true;
            StopAllCoroutines();
            session.NewMatch(State.config.Rematch(), trackProgression: true);
            MatchLoading.Open(safe, catalog);
        }
        private void ClosePause()
        {
            Destroy(modal);
            modal = null;
        }
        private void ConfirmExit(){modal=UiKit.Modal(safe,"بازگشت به منو؟","مسابقه ذخیره می‌شود و بعداً قابل ادامه است.","ذخیره و خروج",ToMenu,"ادامه",()=>{modal=null;session.SetPaused(false);});}
        private void ToMenu(){if(State.config.IsCampaign)session.ShowCampaignOnMenu=true;session.CancelBot();session.SetPaused(true);session.Save(false);StopAllCoroutines();SceneManager.LoadScene("MainMenu");}
        private void Refresh()
        {
            if(title==null)return;
            for(int i=0;i<2;i++) {
                int score=MatchScoring.Current(State,i);
                if(lastScore[i]!=score){lastScore[i]=score;scores[i].text=(i==0?"امتیاز شما: ":"امتیاز ربات: ")+score;}
            }
            for(int i=0;i<2;i++)
            {
                var player=State.players[i];
                int sec=(int)System.Math.Ceiling(player.secondsLeft);
                if(lastClock[i]!=sec){lastClock[i]=sec;clocks[i].text=(sec/60).ToString("00")+":"+(sec%60).ToString("00");}
                if (State.config.IsCampaign)
                {
                    resources[i].text = CampaignResources(i);
                    continue;
                }
                string inventory=player.wallsLeft+" دیوار";
                if(State.config.mode==MatchMode.Arcade)
                {
                    if(State.config.useOpeningBombQuota)
                    {
                        bool waitingForRoll=State.openingBombRollsRemaining==2||
                            (State.IsOpeningBombRoll&&State.activePlayer==i);
                        inventory+=" • "+(waitingForRoll?"—":player.bombsRemaining.ToString())+" بمب";
                    }
                    else inventory+=" • شارژ "+player.charge+"/5";
                }
                resources[i].text=inventory;
            }
            title.text=State.IsOpeningBombRoll?"آرکید • تاس آغاز":
                (State.config.mode==MatchMode.Arcade?"آرکید":"رقابتی")+" • "+(State.activePlayer==0?"نوبت شما":"ربات در حال تصمیم‌گیری")+" • "+State.turn;
            if (State.config.IsCampaign) title.text = $"مرحله {State.config.progressionLevel} • {CampaignText.Goal(State.config.campaign)}";
            UiKit.Label(overviewButton,board!=null&&board.cameraRig!=null&&board.cameraRig.Overview?"نمای نزدیک":"کل میدان");
            overviewButton.interactable=Interactive()&&board!=null&&board.cameraRig!=null;
            bool cameraInput=CanControlCamera();
            angleButton.interactable=cameraInput;
            UiKit.Label(angleButton,board!=null&&board.cameraRig!=null&&board.cameraRig.AngledView?"زاویه 78°":"زاویه 45°");
            zoomInButton.interactable=cameraInput&&board.cameraRig.ZoomScale>ImmersiveBoardCamera.MinZoomScale+.001f;
            zoomOutButton.interactable=cameraInput&&board.cameraRig.ZoomScale<ImmersiveBoardCamera.MaxZoomScale-.001f;
            bool actions=!precision.activeSelf;
            cameraHint.gameObject.SetActive(actions);
            if (arrows != null) arrows.SetActive(actions && Interactive() && State.phase == MatchPhase.Acting && GamePreferences.MoveInput == 1);
            humanCard.anchorMin=humanMin+new Vector2(0,actions?0:.083f);humanCard.anchorMax=humanMax+new Vector2(0,actions?0:.083f);
            // The raised target caption shares the tray's vertical band. Keep it
            // to the left of the physical dice so health/shield text stays readable.
            caption.rectTransform.anchorMin=captionMin+new Vector2(0,actions?0:.083f);caption.rectTransform.anchorMax=actions?captionMax:new Vector2(Mathf.Min(captionMax.x,.60f),captionMax.y+.103f);
            moveButton.gameObject.SetActive(actions);wallButton.gameObject.SetActive(actions);bombButton.gameObject.SetActive(actions&&State.config.mode==MatchMode.Arcade);
            bool input=Interactive();moveButton.interactable=input;wallButton.interactable=input&&State.phase==MatchPhase.Acting&&State.players[0].wallsLeft>0;bombButton.interactable=input&&session.Engine.CanBomb;
            confirm.interactable=input&&selected;
            string moveLabel="حرکت";
            if(State.phase==MatchPhase.AwaitRoll)moveLabel=State.IsOpeningBombRoll?"تاس آغاز":"تاس شارژ";
            UiKit.Label(moveButton,moveLabel);
            moveButton.transform.Find("ActionIcon").GetComponent<Image>().sprite=State.phase==MatchPhase.AwaitRoll&&catalog.diceIcon!=null?catalog.diceIcon:catalog.moveIcon;
            if (State.config.IsCampaign) RefreshCampaignControls(input, actions);
        }
        private void OnDestroy(){if(session!=null){session.Changed-=Changed;session.CancelBot();}}
    }
}
