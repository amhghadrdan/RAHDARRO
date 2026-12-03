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
        private bool controlsBound, desktopHud;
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
        private bool selected, wallAnchorChosen, resultShown, loading;
        private static readonly Color TimeWarning = new Color(1f, .34f, .33f);
        private readonly Image[] playerCards = new Image[2];
        private Button[] wallControls;
        private TMP_Text bombDetails, pickerClock, pickerClockLabel;
        private ReferenceIconGraphic diceIcon;
        private MatchState State => session != null ? session.Engine?.State : previewState;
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
            moveButton.onClick.AddListener(()=>{if(!Interactive())return;if(State.phase==MatchPhase.AwaitRoll){session.Send(CommandKind.Roll);return;}CancelPreview();});
            bombButton.onClick.AddListener(()=>Equipment(true));wallButton.onClick.AddListener(()=>Equipment(false));
            precision.transform.Find("ColumnMinus").GetComponent<Button>().onClick.AddListener(()=>Nudge(-1,0));
            precision.transform.Find("ColumnPlus").GetComponent<Button>().onClick.AddListener(()=>Nudge(1,0));
            precision.transform.Find("RowMinus").GetComponent<Button>().onClick.AddListener(()=>Nudge(0,-1));
            precision.transform.Find("RowPlus").GetComponent<Button>().onClick.AddListener(()=>Nudge(0,1));
            precision.transform.Find("Rotate").GetComponent<Button>().onClick.AddListener(() =>
            {
                if (!Interactive() || mode != InputMode.Wall || !wallAnchorChosen) return;
                orientation = orientation == WallOrientation.Horizontal ? WallOrientation.Vertical : WallOrientation.Horizontal;
                Preview();
            });
            precision.transform.Find("Cancel").GetComponent<Button>().onClick.AddListener(CancelPreview);confirm.onClick.AddListener(Confirm);
            // Capture the designer's normal layout; precision mode applies offsets to it.
            humanCard=(RectTransform)safe.Find("Human");humanMin=humanCard.anchorMin;humanMax=humanCard.anchorMax;
            captionMin=caption.rectTransform.anchorMin;captionMax=caption.rectTransform.anchorMax;
            if (UnityEngine.Application.isPlaying) PrepareHud();
        }

        private void PrepareHud()
        {
            var canvas = safe.GetComponentInParent<Canvas>();
            if (canvas.GetComponent<PortalCanvas>() == null) canvas.gameObject.AddComponent<PortalCanvas>();
            var oldTitle = safe.Find("Title");
            if (oldTitle != null) oldTitle.gameObject.SetActive(false);
            PortalTheme.Shade(safe, "ActionShade", 0, .386f, new Color(.015f, .077f, .103f, .98f), Color.clear);
            safe.Find("ActionShade").SetAsFirstSibling();
            PortalTheme.Shade(safe, "HeaderShade", .803f, 1, Color.clear, new Color(.015f, .077f, .103f, .95f));
            safe.Find("HeaderShade").SetAsFirstSibling();
            bool useDefaultHumanLayout = humanCard.anchorMin == new Vector2(.015f, .112f) && humanCard.anchorMax == new Vector2(.985f, .174f);
            if (useDefaultHumanLayout)
                Place(humanCard, .019f, .916f, .425f, .988f);
            Place(safe.Find("Robot"), .435f, .916f, .844f, .988f);
            Place(safe.Find("MatchLevel"), .713f, .868f, .828f, .904f);
            Place(title.transform, .412f, .869f, .714f, .91f);
            Place(cameraHint.transform, .537f, .822f, .985f, .862f);
            Place(overviewButton.transform, .018f, .864f, .199f, .908f);
            Place(angleButton.transform, .210f, .864f, .405f, .908f);
            Place(zoomInButton.transform, .854f, .864f, .914f, .910f);
            Place(zoomOutButton.transform, .924f, .864f, .984f, .910f);
            Place(scores[0].transform.parent, .019f, .822f, .536f, .859f);
            Place(caption.transform, .024f, .153f, .976f, .240f);
            caption.enableAutoSizing = true; caption.fontSizeMin = 23; caption.fontSizeMax = 31;
            bombDetails = UiKit.Text(safe, "BombPreview", "", .022f, .181f, .978f, .331f, 27, UiKit.Gold);
            bombDetails.enableAutoSizing = true; bombDetails.fontSizeMin = 17; bombDetails.fontSizeMax = 27;
            bombDetails.gameObject.SetActive(false);
            humanMin = humanCard.anchorMin; humanMax = humanCard.anchorMax;
            captionMin = caption.rectTransform.anchorMin; captionMax = caption.rectTransform.anchorMax;

            var pause = safe.Find("Pause").GetComponent<Button>();
            StyleButton(pause);
            foreach (Transform child in pause.transform) child.gameObject.SetActive(false);
            ReferenceIconGraphic.Add(pause.transform, "PauseIcon", ReferenceIconGraphic.Kind.Pause, .22f, .22f, .78f, .78f);
            UiKit.Square(pause.transform);
            UiKit.Square(zoomInButton.transform);
            UiKit.Square(zoomOutButton.transform);
            foreach (var button in new[] { overviewButton, zoomInButton, zoomOutButton, angleButton, moveButton, wallButton, bombButton })
                StyleButton(button);
            foreach (var button in precision.GetComponentsInChildren<Button>(true)) StyleButton(button, button == confirm);
            wallControls = new Button[5];
            string[] nudgeControls = { "ColumnMinus", "ColumnPlus", "RowMinus", "RowPlus", "Rotate" };
            for (int i = 0; i < nudgeControls.Length; i++)
                wallControls[i] = precision.transform.Find(nudgeControls[i]).GetComponent<Button>();

            if (arrows == null) arrows = UiKit.Rect(safe, "DirectionArrows", .02f, .251f, .605f, .33f).gameObject;
            Place(arrows.transform, .02f, .251f, .605f, .33f);
            string[] directions = { "Left", "Down", "Up", "Right" };
            float[] rotations = { 180, -90, 90, 0 };
            for (int i = 0; i < directions.Length; i++)
            {
                float x = i * .25f;
                var button = arrows.transform.Find(directions[i])?.GetComponent<Button>();
                if (button == null)
                {
                    button = UiKit.ButtonAt(arrows.transform, directions[i], "", x, 0, x + .24f, 1);
                    Vector2Int step = directions[i] == "Up" ? Vector2Int.up : directions[i] == "Down" ? Vector2Int.down :
                        directions[i] == "Left" ? Vector2Int.left : Vector2Int.right;
                    button.onClick.AddListener(() => Aim(step.x, step.y));
                }
                Place(button.transform, x, 0, x + .24f, 1);
                StyleButton(button);
                foreach (Transform child in button.transform) child.gameObject.SetActive(false);
                ReferenceIconGraphic.Add(button.transform, "Direction", ReferenceIconGraphic.Kind.Arrow, .20f, .20f, .80f, .80f, rotations[i]);
                UiKit.Square(button.transform);
            }
            diceIcon = ReferenceIconGraphic.Add(moveButton.transform, "DiceIcon", ReferenceIconGraphic.Kind.Dice, .25f, .36f, .75f, .88f);
            ReferenceIconGraphic.Add(moveButton.transform, "MoveIcon", ReferenceIconGraphic.Kind.Arrow, .29f, .38f, .71f, .89f, 90);
            wallButton.transform.Find("ActionIcon").GetComponent<Image>().sprite = catalog.visuals.wallIcons[0];
            bombButton.transform.Find("ActionIcon").GetComponent<Image>().sprite = catalog.visuals.bombIcons[0];
            for (int player = 0; player < 2; player++)
            {
                var card = safe.Find(player == 0 ? "Human" : "Robot");
                playerCards[player] = card.GetComponent<Image>();
                var badge = UiKit.Portrait(card, "SideBadge", catalog.circleSprite, .123f, .33f, .183f, .68f);
                badge.color = player == 0 ? UiKit.Cyan : UiKit.Gold;
                if (player == 1)
                {
                    badge.enabled = false;
                    var diamond = ReferenceIconGraphic.Add(card, "SideDiamond", ReferenceIconGraphic.Kind.Diamond, .126f, .30f, .178f, .69f);
                    diamond.color = UiKit.Gold;
                }
                var name = card.Find("Name").GetComponent<TMP_Text>();
                Place(name.transform, .18f, .53f, .76f, .985f);
                name.enableAutoSizing = true; name.fontSizeMin = 17; name.fontSizeMax = 26;
                var info = card.Find("Resources").GetComponent<TMP_Text>();
                Place(info.transform, .04f, .025f, .975f, .45f);
                info.enableAutoSizing = true; info.fontSizeMin = 16; info.fontSizeMax = 23;
                Place(card.Find("Portrait"), .012f, .30f, .164f, .98f);
                Place(clocks[player].transform, .706f, .49f, .994f, .985f);
                clocks[player].enableAutoSizing = true; clocks[player].fontSizeMin = 22; clocks[player].fontSizeMax = 42;
            }
            var phoneHumanMin = humanMin;
            var phoneHumanMax = humanMax;
            PortalTheme.Responsive(safe, wide =>
            {
                desktopHud = wide;
                humanMin = wide && useDefaultHumanLayout ? new Vector2(.022f, .644f) : phoneHumanMin;
                humanMax = wide && useDefaultHumanLayout ? new Vector2(.195f, .984f) : phoneHumanMax;
                humanCard.anchorMin = humanMin;
                humanCard.anchorMax = humanMax;
                Place(safe.Find("Robot"), wide ? .805f : .435f, wide ? .644f : .916f,
                    wide ? .978f : .844f, .988f);
                Place(title.transform, wide ? .227f : .412f, wide ? .908f : .869f,
                    wide ? .693f : .714f, wide ? .983f : .910f);
                Place(pause.transform.parent, wide ? .706f : .86f, .916f, wide ? .788f : .985f, .985f);
                Place(overviewButton.transform, .018f, wide ? .549f : .864f, .199f, wide ? .614f : .908f);
                Place(angleButton.transform, wide ? .018f : .210f, wide ? .463f : .864f,
                    wide ? .199f : .405f, wide ? .528f : .908f);
                Place(zoomInButton.transform.parent, wide ? .026f : .854f, wide ? .381f : .864f,
                    wide ? .103f : .914f, wide ? .447f : .910f);
                Place(zoomOutButton.transform.parent, wide ? .119f : .924f, wide ? .381f : .864f,
                    wide ? .196f : .984f, wide ? .447f : .910f);
                Place(scores[0].transform.parent, .019f, wide ? .271f : .822f,
                    wide ? .199f : .536f, wide ? .364f : .859f);
                Place(scores[0].transform, .012f, wide ? .517f : .12f, wide ? .988f : .50f, wide ? .972f : .88f);
                Place(scores[1].transform, wide ? .012f : .50f, wide ? .03f : .12f, .988f, wide ? .484f : .88f);
                Place(cameraHint.transform, wide ? .805f : .537f, wide ? .550f : .822f, .985f, wide ? .629f : .862f);
                Place(safe.Find("MatchLevel"), wide ? .806f : .713f, wide ? .483f : .868f,
                    wide ? .980f : .828f, wide ? .544f : .904f);
                Place(arrows.transform, wide ? .789f : .02f, wide ? .302f : .251f,
                    wide ? .986f : .605f, wide ? .412f : .33f);
                Place(caption.transform, wide ? .213f : .024f, wide ? .112f : .153f,
                    wide ? .787f : .976f, wide ? .174f : .240f);
                Place(bombDetails.transform, wide ? .214f : .022f, wide ? .108f : .181f,
                    wide ? .786f : .978f, wide ? .202f : .331f);
                captionMin = caption.rectTransform.anchorMin;
                captionMax = caption.rectTransform.anchorMax;
                for (int side = 0; side < 2; side++)
                {
                    var card = playerCards[side].transform;
                    Place(card.Find("Portrait"), wide ? .15f : .012f, wide ? .39f : .30f,
                        wide ? .85f : .164f, wide ? .83f : .98f);
                    Place(card.Find("Name"), wide ? .041f : .18f, wide ? .835f : .53f,
                        wide ? .959f : .76f, .985f);
                    Place(card.Find("Resources"), .04f, .025f, .975f, wide ? .219f : .45f);
                    Place(clocks[side].transform, wide ? .06f : .706f, wide ? .221f : .49f,
                        .994f, wide ? .40f : .985f);
                }
                if (precision.activeSelf) ShowPrecision();
            });
        }

        private static void StyleButton(Button button, bool primary = false)
        {
            var patch = button.GetComponent<ReferenceHitFeedback>();
            if (patch != null) patch.enabled = false;
            var bezel = button.transform.Find("MetalBezel");
            if (bezel != null) bezel.gameObject.SetActive(false);
            ButtonVisualState.SetFace(button.image, primary);
            if (button.GetComponent<ButtonVisualState>() == null) button.gameObject.AddComponent<ButtonVisualState>();
            button.transition = Selectable.Transition.ColorTint;
            UiKit.Select(button, false, primary);
        }

        private static void Place(Transform item, float left, float bottom, float right, float top)
        {
            var rect = (RectTransform)item;
            rect.anchorMin = new Vector2(left, bottom); rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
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
                IdleCaption();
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
                if (modal == null && precision.activeSelf) CancelPreview();
                else if (modal == null) Pause();
                else if (modal.GetComponentInChildren<ReferenceSettings>() == null)
                {
                    var store = modal.GetComponent<CampaignMenu>();
                    if (store != null && store.IsOpen) store.Back();
                    else
                    {
                        var back = modal.transform.Find("Notice/Dialog/Close") ?? modal.transform.Find("Frame/Accept") ??
                            modal.transform.Find("Dialog/Cancel") ?? modal.transform.Find("CloseEquipment") ??
                            modal.transform.Find("Back") ?? modal.transform.Find("Cancel");
                        var button = back == null ? null : back.GetComponent<Button>();
                        if (button != null && button.interactable) button.onClick.Invoke();
                    }
                }
                return;
            }
            if(!CanControlCamera()){pointerHeld=false;pinching=false;if(Input.touchCount>0)suppressSinglePointerUntilRelease=true;return;}
            if (GamePreferences.MoveInput == 2 && Interactive() && mode == InputMode.Move && Time.unscaledTime > tiltAt)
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
            if (!Interactive() || suppressSinglePointerUntilRelease) return;
            if (board.physicalDice != null && board.physicalDice.ContainsScreenPoint(point))
            {
                if (State.phase == MatchPhase.AwaitRoll) session.Send(CommandKind.Roll);
                return;
            }
            if (State.phase != MatchPhase.Acting) return;
            switch (mode)
            {
                case InputMode.Move:
                    if (board.TryCell(point, out var cell)) PreviewMove(cell);
                    else PreviewMove(new Cell(-1, -1));
                    break;
                case InputMode.Wall:
                    if (board.TryAnchor(point, out var anchor))
                    {
                        target = anchor;
                        wallAnchorChosen = true;
                        Preview();
                    }
                    else
                    {
                        wallAnchorChosen = selected = false;
                        board.ClearPreview();
                        caption.text = "یک تقاطع داخل میدان را لمس کنید";
                        ShowPrecision();
                    }
                    break;
                case InputMode.Bomb: AimBomb(board.PickWall(point)); break;
                case InputMode.Item: HandleCampaignTap(point); break;
            }
        }

        private void Aim(int x, int y)
        {
            if (!Interactive() || State.phase != MatchPhase.Acting || mode != InputMode.Move) return;
            var from = State.players[0].position;
            PreviewMove(new Cell(from.x + x, from.y + y));
        }

        private void PreviewMove(Cell cell)
        {
            target = cell;
            previewTurn = State.turn;
            var from = State.players[0].position;
            Cell? portal = null;
            selected = State.config.IsCampaign ? CampaignRules.CanMove(State, target, out portal) : BoardRules.CanStep(State, from, target);
            board.PreviewCampaignMove(target, selected, portal);
            if (!target.IsValid) board.MarkEffect(SoloBoardView.Position(from), false, true);
            if (!selected) caption.text = InvalidMove(from, target);
            else if (portal.HasValue)
                caption.text = $"پورتال • خروجی در ردیف {portal.Value.y + 1}، ستون {portal.Value.x + 1}";
            else if (State.config.IsCampaign && CampaignRules.IsTrap(State, target))
            {
                var pawn = State.players[0];
                bool active = CampaignRules.TriggersTrap(State, target) && !CampaignRules.HasShield(pawn, State.turn);
                caption.text = active ? "تله فعال است • نوبت بعدی رد می‌شود" : "این بار تله اثری ندارد";
            }
            else caption.text = "حرکت یک خانه • مقصد مشخص شده";
            if (!selected) GameAudio.Instance?.Play("error");
            ShowPrecision();
        }

        private string InvalidMove(Cell from, Cell to)
        {
            if (!to.IsValid) return "خارج از میدان است";
            if (to == State.players[1].position) return "این خانه را ربات گرفته است";
            if (Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y) != 1) return "فقط یک خانهٔ مجاور را انتخاب کنید";
            if (State.config.IsCampaign && CampaignRules.IsBlocked(State, to)) return "زمین این خانه در این نوبت بسته است";
            if (State.config.IsCampaign && BoardRules.CanStep(State, from, to)) return "این خانه مسیر رسیدن به هدف را قطع می‌کند";
            return "دیوار مسیر این حرکت را بسته است";
        }

        private void Nudge(int x, int y)
        {
            if (mode != InputMode.Wall || !wallAnchorChosen || !Interactive()) return;
            var next = new Cell(target.x + x, target.y + y);
            if (next.x < 0 || next.x > 7 || next.y < 0 || next.y > 7)
            {
                caption.text = "این تقاطع بیرون میدان است";
                return;
            }
            target = next;
            Preview();
        }

        private void Preview()
        {
            if (!wallAnchorChosen) return;
            var error = session.Engine.CanPlace(target.x, target.y, orientation, wallKind);
            selected = error.Length == 0;
            previewTurn = State.turn;
            board.PreviewWall(target, orientation, wallKind, selected);
            string coordinates = $"ردیف {target.y + 1} • ستون {target.x + 1}";
            string name = State.config.IsCampaign ? $"سلامت {State.config.campaign.wallHealth}" : catalog.visuals.wallNames[(int)wallKind];
            caption.text = selected ? $"{name} • {coordinates}" : $"{coordinates}\n{error}";
            ShowPrecision();
        }

        private void AimBomb(int id)
        {
            wallId = id;
            previewTurn = State.turn;
            var impacts = session.Engine.PreviewBomb(id, bombKind);
            selected = impacts.Count > 0;
            board.PreviewBomb(State, impacts);
            bombDetails.text = "";
            if (!selected)
            {
                var error = session.Engine.BombUnavailable(bombKind);
                caption.text = error.Length > 0 ? error : "یک دیوار سالم را لمس کنید";
                ShowPrecision();
                return;
            }
            var acting = State.players[State.activePlayer];
            string stock = State.config.IsCampaign ? $" • موجودی: {acting.stock[(int)bombKind]}" : "";
            string quota = State.config.useOpeningBombQuota ? $" • سهمیه: {acting.bombsRemaining}" : $" • شارژ: {acting.charge}";
            string text = (State.config.IsCampaign ? CampaignText.Product((int)bombKind) : catalog.visuals.bombNames[(int)bombKind]) + stock + quota;
            foreach (var hit in impacts)
            {
                var wall = State.walls.Find(candidate => candidate.id == hit.wallId);
                string owner = wall.owner == 0 ? "خودی" : "ربات";
                string shield = hit.shieldBefore == 0 ? "" : State.config.IsCampaign ?
                    " • سپر فعال" : $" • سپر {hit.shieldBefore} به {hit.shieldAfter}";
                text += $"\n{owner}، {wall.y + 1}×{wall.x + 1} • سلامت {hit.healthBefore} به {hit.healthAfter}{shield}";
            }
            var definition = BombDefinition.Get(bombKind, State.config.balanceVersion);
            if (!State.config.IsCampaign && State.config.rulesVersion == 3 && definition.tickDamage > 0)
                text += $"\nآسیب دوره‌ای: {definition.tickDamage} در دو نوبت";
            caption.text = "";
            bombDetails.text = text;
            ShowPrecision();
        }

        private void ShowPrecision()
        {
            precision.SetActive(true);
            bool wall = mode == InputMode.Wall;
            Place(precision.transform, desktopHud ? .214f : .015f, .013f, desktopHud ? .786f : .985f, wall ? .133f : .103f);
            for (int i = 0; i < wallControls.Length; i++)
            {
                wallControls[i].gameObject.SetActive(wall);
                wallControls[i].interactable = wallAnchorChosen && Interactive();
            }
            var cancel = precision.transform.Find("Cancel");
            if (wall)
            {
                Place(cancel, .345f, .04f, .645f, .473f);
                Place(confirm.transform, .665f, .04f, .982f, .473f);
            }
            else
            {
                Place(cancel, .025f, .10f, .486f, .90f);
                Place(confirm.transform, .514f, .10f, .975f, .90f);
            }
            UiKit.Label(confirm, wall ? "نصب دیوار" : mode == InputMode.Bomb ? "استفاده از بمب" : "تأیید");
            Refresh();
        }

        private void CancelPreview()
        {
            ResetPreview();
            IdleCaption();
            if (Interactive() && State.phase == MatchPhase.Acting) board.LegalMoves(State);
            Refresh();
        }

        private void ResetPreview()
        {
            mode = InputMode.Move;
            selected = wallAnchorChosen = false;
            target = default;
            wallId = previewTurn = -1;
            precision.SetActive(false);
            bombDetails.text = "";
            board.ClearPreview();
        }

        private void IdleCaption()
        {
            if (State.phase == MatchPhase.Finished) return;
            if (State.activePlayer != 0) caption.text = "نوبت ربات";
            else if (State.IsOpeningBombRoll) caption.text = "تاس آغاز • اختلاف دو تاس سهمیهٔ بمب است";
            else if (State.phase == MatchPhase.AwaitRoll) caption.text = "برای شارژ، تاس‌ها را لمس کنید";
            else if (session.Engine.CanMove) caption.text = "یک خانهٔ مجاور یا اکشن دیگری را انتخاب کنید";
            else if (State.config.IsCampaign) caption.text = "حرکت بسته است • اکشن دیگر یا پایان نوبت";
            else if (State.players[0].wallsLeft > 0 || session.Engine.CanBomb)
                caption.text = "حرکت بسته است • دیوار یا بمبِ در دسترس را انتخاب کنید";
            else caption.text = "مسیر حرکت بسته است و اکشن دیگری در دسترس نیست";
        }

        private void Confirm()
        {
            if (!Interactive() || !selected || previewTurn != State.turn) return;
            var kind = mode == InputMode.Move ? CommandKind.Move : mode == InputMode.Wall ? CommandKind.PlaceWall :
                mode == InputMode.Bomb ? CommandKind.Bomb : CommandKind.UseItem;
            var result = session.Send(kind, target, wallId, orientation, wallKind, bombKind, campaignItem);
            if (result.accepted) return;
            caption.text = result.error;
            if (mode == InputMode.Bomb) bombDetails.text = "";
        }

        private void SelectWall(WallKind kind)
        {
            if (!Interactive()) return;
            wallKind = kind;
            mode = InputMode.Wall;
            orientation = WallOrientation.Horizontal;
            wallAnchorChosen = selected = false;
            board.ClearPreview();
            caption.text = "اول تقاطع نصب دیوار را لمس کنید";
            ShowPrecision();
        }

        private void Equipment(bool bombs)
        {
            if (!Interactive() || State.phase != MatchPhase.Acting) return;
            if (!bombs && (State.config.IsCampaign || State.config.mode == MatchMode.Competitive))
            {
                SelectWall(State.config.IsCampaign ? State.config.campaign.wallKind : WallKind.Standard);
                return;
            }
            var picker = OpenPicker("Equipment", bombs ? "انتخاب بمب" : "انتخاب دیوار");
            var player = State.players[0];
            bool campaign = State.config.IsCampaign;
            string supplies = campaign ? $"موجودی: {BombStock(player)} بمب • سهمیه: {player.bombsRemaining}" :
                State.config.useOpeningBombQuota ? $"سهمیهٔ بمب: {player.bombsRemaining}" : $"شارژ: {player.charge}";
            if (!bombs) supplies = $"دیوار برای نصب: {player.wallsLeft}";
            UiKit.Text(picker, "Supplies", supplies, .04f, .776f, .96f, .835f, 27, UiKit.Cyan);
            int count = bombs ? 6 : 4;
            int rows = count / 2;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                float x = .035f + i % 2 * .475f;
                float top = .768f - i / 2 * (.635f / rows);
                string label, unavailable;
                if (bombs)
                {
                    var kind = (BombKind)i;
                    var def = BombDefinition.Get(kind, State.config.balanceVersion);
                    var name = campaign ? CampaignText.Product(i) : catalog.visuals.bombNames[i];
                    var cost = State.config.useOpeningBombQuota ? "" : $" • {def.cost} شارژ";
                    var effect = campaign ? $"{CampaignRules.DamagePercent(kind)}٪ سلامت اولیه" :
                        $"{def.damage} آسیب" + (def.tickDamage > 0 ? " • دوره‌ای" : def.piercing ? " • نفوذی" : kind == BombKind.Magic ? " • گروهی" : "");
                    var stock = campaign ? $" × {player.stock[i]}" : "";
                    label = $"{name}{stock}{cost}\n{effect}";
                    unavailable = session.Engine.BombUnavailable(kind);
                }
                else
                {
                    var def = WallDefinition.Get((WallKind)i);
                    label = $"{catalog.visuals.wallNames[i]} × {player.wallInventory[i]}\nسلامت {def.health}";
                    unavailable = player.wallInventory[i] == 0 ? "موجود نیست" : "";
                }
                if (unavailable.Length > 0) label += "\n" + unavailable;
                var button = UiKit.ButtonAt(picker, (bombs ? "BombType" : "WallType") + i, label,
                    x, top - .635f / rows + .015f, x + .453f, top, false, 25);
                button.interactable = unavailable.Length == 0;
                button.onClick.AddListener(() =>
                {
                    ClosePicker();
                    if (!Interactive()) return;
                    if (!bombs) { SelectWall((WallKind)index); return; }
                    bombKind = (BombKind)index;
                    mode = InputMode.Bomb;
                    selected = false;
                    wallId = -1;
                    board.ClearPreview();
                    caption.text = "دیوار هدف را لمس کنید";
                    ShowPrecision();
                });
            }
            UiKit.ButtonAt(picker, "CloseEquipment", "بازگشت", .06f, .025f, .94f, .112f, false, 30)
                .onClick.AddListener(ClosePicker);
        }

        private RectTransform OpenPicker(string name, string heading)
        {
            var surface = UiKit.PanelAt(safe, name, .035f, .092f, .965f, .901f, PortalTheme.Ink);
            var picker = surface.rectTransform;
            UiKit.Accent(surface, UiKit.Cyan);
            PortalTheme.Responsive(picker, wide => PortalTheme.Place(picker, wide ? .22f : .035f, .092f, wide ? .78f : .965f, .901f));
            PortalTheme.Entrance(picker);
            modal = picker.gameObject;
            UiKit.Text(picker, "Heading", heading, .045f, .906f, .955f, .981f, 41, UiKit.Gold);
            pickerClock = UiKit.Text(picker, "PickerActiveTime", "", .11f, .836f, .45f, .900f, 34, UiKit.Cyan, false);
            pickerClockLabel = UiKit.Text(picker, "PickerActiveLabel", "", .46f, .836f, .91f, .900f, 29);
            RefreshPickerClock();
            return picker;
        }

        private void RefreshPickerClock()
        {
            if (pickerClock == null) return;
            int player = State.activePlayer;
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)State.players[player].secondsLeft));
            pickerClockLabel.text = $"زمان {SideName(player)}";
            pickerClock.text = FormatTime(seconds);
            pickerClock.color = seconds <= 10 ? TimeWarning : player == 0 ? UiKit.Cyan : UiKit.Gold;
        }

        private void ClosePicker()
        {
            if (modal != null) { modal.SetActive(false); Destroy(modal); }
            modal = null;
            pickerClock = pickerClockLabel = null;
            Refresh();
        }

        private void Changed(CommandResult result)
        {
            session.Busy = true; session.ClockArmed = false;
            if (pickerClock != null) ClosePicker();
            ResetPreview();
            Refresh();
            StartCoroutine(Animate(result));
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
                    yield return board.Play(e, state);
                    continue;
                }
                if(e.kind=="turn"||e.kind=="finish")continue;
                if(e.kind=="roll"&&state.config.useOpeningBombQuota)
                    caption.text=e.player==0?"پرتاب تاس شما":"پرتاب تاس ربات";
                if (e.kind == "teleport") caption.text = "گذر از پورتال";
                if (e.kind == "shield") caption.text = "سپر تا نوبت بعدی فعال شد";
                if (e.kind == "shock") caption.text = "شوک • نوبت بعدی حریف رد می‌شود";
                if (e.item == CampaignItem.Repair) caption.text = $"بازسازی • {e.healthAfter} سلامت";
                yield return board.Play(e,state);
                if (e.kind == "roll" && state.config.useOpeningBombQuota)
                {
                    caption.text = $"{e.die1} و {e.die2} • سهمیهٔ {SideName(e.player)}: {state.players[e.player].bombsRemaining}";
                    yield return Delay(.4f);
                }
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
        private void Pause()
        {
            if (loading || State.phase == MatchPhase.Finished || modal != null) return;
            session.SetPaused(true);
            if (State.phase != MatchPhase.Finished) PauseDialog();
        }

        private void PauseDialog()
        {
            var root = UiKit.PanelAt(safe, "PauseMenu", 0, 0, 1, 1, new Color(.015f, .05f, .08f, .78f), false).rectTransform;
            modal = root.gameObject;
            var card = UiKit.PanelAt(root, "PauseGlass", .071f, .133f, .929f, .86f, PortalTheme.Ink);
            UiKit.Accent(card, UiKit.Cyan);
            var frame = UiKit.Rect(root, "Frame", .101f, .15f, .899f, .793f);
            var heading = UiKit.Text(root, "Heading", "مکث بازی", .16f, .776f, .84f, .857f, 53, UiKit.Gold);
            heading.fontStyle = FontStyles.Bold;
            string context = State.config.IsCampaign
                ? $"مرحلهٔ {State.config.progressionLevel} • {CampaignText.Environment(State.config.campaign)}"
                : "دوئل آفلاین با ربات";
            UiKit.Text(frame, "Context", context, .06f, .832f, .94f, .90f, 29, PortalTheme.Mist);
            PortalTheme.Responsive(root, wide =>
            {
                PortalTheme.Place(card, wide ? .278f : .071f, .133f, wide ? .722f : .929f, .86f);
                PortalTheme.Place(frame, wide ? .31f : .101f, .15f, wide ? .69f : .899f, .793f);
            });
            PortalTheme.Entrance(card.rectTransform);
            PortalTheme.Entrance(frame);
            var active = State.players[State.activePlayer];
            UiKit.Text(frame, "PausedTime", FormatTime((int)System.Math.Ceiling(active.secondsLeft)),
                .06f, .896f, .47f, .98f, 40, UiKit.Cyan, false);
            UiKit.Text(frame, "PausedSide", $"زمان {SideName(State.activePlayer)}",
                .51f, .896f, .94f, .98f, 33, UiKit.Cyan);
            UiKit.ButtonAt(frame, "Accept", "ادامهٔ بازی", 0, .681f, 1, .817f, true, 44).onClick.AddListener(() =>
            {
                ClosePause();
                session.SetPaused(false);
                if (!precision.activeSelf) IdleCaption();
                Refresh();
            });
            UiKit.ButtonAt(frame, "Cancel", "ذخیره و خروج", 0, .537f, 1, .665f, false, 35).onClick.AddListener(() =>
            {
                ClosePause();
                ConfirmExit();
            });
            var restart = UiKit.ButtonAt(frame, "Restart", State.config.IsCampaign ? "ترک مرحله" : "شروع دوباره",
                0, .382f, 1, .506f, false, 32);
            restart.onClick.AddListener(() =>
            {
                ClosePause();
                if (State.config.IsCampaign) { ConfirmAbandonCampaign(); return; }
                modal = UiKit.Modal(safe, "مسابقه از اول شروع شود؟", "پیشرفت این مسابقه جایگزین می‌شود.",
                    "شروع دوباره", LoadRematch, "بازگشت به مکث", PauseDialog);
            });

            UiKit.ButtonAt(frame, "Sound", "تنظیمات", 0, .225f, .484f, .349f, false, 30)
                .onClick.AddListener(() => ReferenceSettings.Open(root, catalog, State.config.characters[0], Refresh));
            var shop = UiKit.ButtonAt(frame, "PauseShop", $"فروشگاه • {session.Campaign.Profile.coins} سکه", .516f, .225f, 1, .349f, false, 28);
            var store = root.gameObject.AddComponent<CampaignMenu>();
            shop.onClick.AddListener(() => store.OpenShop(session, catalog,
                () => UiKit.Label(shop, $"فروشگاه • {session.Campaign.Profile.coins} سکه"), fromPause: true));
            UiKit.ButtonAt(frame, "PauseHelp", "راهنمای این حالت", 0, .065f, 1, .191f, false, 29).onClick.AddListener(() =>
            {
                string guide = State.config.IsCampaign ? CampaignText.Stage(State.config.campaign, State.config.totalSeconds) :
                    MenuPresenter.HelpText(State.config.mode, State.config.useOpeningBombQuota);
                UiKit.Notice(root, "راهنما", guide, "فهمیدم", null);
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
            if (modal != null) { modal.SetActive(false); Destroy(modal); }
            modal = null;
        }

        private void ConfirmExit()
        {
            modal = UiKit.Modal(safe, "بازگشت به منوی اصلی؟", "مسابقه ذخیره می‌شود و می‌توانید همان نوبت را ادامه دهید.",
                "ذخیره و خروج", SaveAndExit, "بازگشت به مکث", PauseDialog);
        }

        private void SaveAndExit()
        {
            if (session.Save(false)) ToMenu();
            else modal = UiKit.Notice(safe, "ذخیره انجام نشد", "مسابقه هنوز در مکث است.", "بازگشت به مکث", PauseDialog);
        }

        private void ToMenu()
        {
            if (loading) return;
            loading = true;
            if (State.config.IsCampaign)
            {
                session.ShowCampaignOnMenu = true;
                session.CampaignStageToSelect = State.config.campaign.number;
            }
            session.CancelBot();
            session.SetPaused(true);
            StopAllCoroutines();
            SceneManager.LoadScene("MainMenu");
        }

        private static string SideName(int player) => player == 0 ? "شما" : "ربات";
        private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

        private void Refresh()
        {
            if (title == null || State == null) return;
            var state = State;
            for (int i = 0; i < 2; i++)
            {
                var player = state.players[i];
                int score = MatchScoring.Current(state, i);
                if (lastScore[i] != score) { lastScore[i] = score; scores[i].text = $"امتیاز {SideName(i)}: {score}"; }
                var sec = Mathf.Max(0, Mathf.CeilToInt((float)player.secondsLeft));
                if (lastClock[i] != sec) { lastClock[i] = sec; clocks[i].text = FormatTime(sec); }
                bool active = state.activePlayer == i && state.phase != MatchPhase.Finished;
                var side = i == 0 ? UiKit.Cyan : UiKit.Gold;
                clocks[i].color = active ? sec <= 10 ? TimeWarning : side : UiKit.Muted;
                clocks[i].fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                if (playerCards[i] != null) UiKit.Accent(playerCards[i], active ? side : UiKit.Muted);
                if (state.config.IsCampaign)
                {
                    resources[i].text = CampaignResources(i);
                    continue;
                }
                string resourcesText = $"{player.wallsLeft} دیوار";
                if (state.config.mode == MatchMode.Arcade)
                    resourcesText += state.config.useOpeningBombQuota ? $" • سهمیه {Quota(i)}" : $" • شارژ {player.charge}/{state.config.maxCharge}";
                resources[i].text = resourcesText;
            }

            var rig = board != null ? board.cameraRig : null;
            bool cameraInput = CanControlCamera();
            bool canSwitchView = Interactive() && rig != null;
            title.text = state.IsOpeningBombRoll ? $"تاس آغاز • {SideName(state.activePlayer)}" :
                $"نوبت {SideName(state.activePlayer)} • دور {state.turn}";
            title.color = state.activePlayer == 0 ? UiKit.Cyan : UiKit.Gold;
            UiKit.Label(overviewButton, rig != null && rig.Overview ? "نمای نزدیک" : "کل میدان");
            overviewButton.interactable = canSwitchView;
            angleButton.interactable = cameraInput;
            UiKit.Label(angleButton, rig == null ? "زاویهٔ ثابت" : $"زاویه {rig.Elevation:0}°");
            zoomInButton.interactable = cameraInput && rig.ZoomScale > ImmersiveBoardCamera.MinZoomScale + .001f;
            zoomOutButton.interactable = cameraInput && rig.ZoomScale < ImmersiveBoardCamera.MaxZoomScale - .001f;

            bool input = Interactive();
            bool hasBomb = state.config.mode == MatchMode.Arcade;
            bool actions = !precision.activeSelf;
            bool walls = !actions && mode == InputMode.Wall;
            bool blastReport = !actions && mode == InputMode.Bomb && bombDetails != null && bombDetails.text.Length > 0;
            cameraHint.gameObject.SetActive(true);
            cameraHint.text = (state.config.goal == GoalRule.Center ? "هدف: مرکز" : "هدف: لبهٔ مقابل") +
                (cameraInput ? "" : " • دوربین غیرفعال");
            if (bombDetails != null)
            {
                bombDetails.gameObject.SetActive(blastReport);
                caption.gameObject.SetActive(!blastReport);
            }
            if (arrows != null)
                arrows.SetActive(input && state.phase == MatchPhase.Acting && mode == InputMode.Move && GamePreferences.MoveInput == 1);
            humanCard.anchorMin = humanMin;
            humanCard.anchorMax = humanMax;
            caption.rectTransform.anchorMin = captionMin + Vector2.up * (walls ? .026f : 0);
            caption.rectTransform.anchorMax = captionMax + Vector2.up * (walls ? .026f : 0);
            moveButton.gameObject.SetActive(actions);
            wallButton.gameObject.SetActive(actions);
            bombButton.gameObject.SetActive(actions && hasBomb);
            if (diceIcon != null)
            {
                float Toolbar(float x) => desktopHud ? .20f + x * .60f : x;
                Place(moveButton.transform, Toolbar(.020f), .015f, Toolbar(hasBomb ? .328f : .486f), .103f);
                Place(bombButton.transform, Toolbar(.346f), .015f, Toolbar(.654f), .103f);
                Place(wallButton.transform, Toolbar(hasBomb ? .672f : .514f), .015f, Toolbar(.98f), .103f);
                bool rolling = state.phase == MatchPhase.AwaitRoll;
                diceIcon.gameObject.SetActive(rolling);
                moveButton.transform.Find("MoveIcon").gameObject.SetActive(!rolling);
                moveButton.transform.Find("ActionIcon").gameObject.SetActive(false);
            }
            moveButton.interactable = input;
            wallButton.interactable = input && state.phase == MatchPhase.Acting && state.players[0].wallsLeft > 0;
            bombButton.interactable = input && session.Engine.CanBomb;
            confirm.interactable = input && selected;
            if (walls && wallControls != null)
                foreach (var control in wallControls) control.interactable = input && wallAnchorChosen;
            UiKit.Label(moveButton, state.phase == MatchPhase.AwaitRoll ? state.IsOpeningBombRoll ? "تاس آغاز" : "تاس شارژ" : "حرکت");
            if (hasBomb) UiKit.Label(bombButton, BombButtonLabel(state));
            if (state.config.IsCampaign) RefreshCampaignControls(input, actions);
            RefreshPickerClock();
        }

        private string Quota(int player) =>
            State.openingBombRollsRemaining == 2 || (State.IsOpeningBombRoll && State.activePlayer == player)
                ? "—" : State.players[player].bombsRemaining.ToString();

        private string BombButtonLabel(MatchState state)
        {
            if (state.phase != MatchPhase.Acting) return "بمب • بعد از تاس";
            var player = state.players[0];
            if (state.config.useOpeningBombQuota && player.bombsRemaining == 0) return "بمب • سهمیه صفر";
            if (state.config.IsCampaign && BombStock(player) == 0) return "بمب • موجودی صفر";
            if (!state.walls.Exists(wall => wall.Alive)) return "بمب • بدون هدف";
            return state.config.IsCampaign ? $"بمب • سهمیه {player.bombsRemaining}" : "بمب";
        }

        private void OnDestroy(){if(session!=null){session.Changed-=Changed;session.CancelBot();}}
    }
}
