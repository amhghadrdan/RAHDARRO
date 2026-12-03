using System.Collections;
using System.Collections.Generic;
using EscapeWay.Application;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Presentation
{
    public sealed partial class SoloBoardView : MonoBehaviour
    {
        private static readonly string[] ProgressionArenas={"Forest","Volcano","Ice","Shadow","Neon"};
        public VisualAssetCatalog catalog;
        public Camera boardCamera;
        public ImmersiveBoardCamera cameraRig;
        public PhysicalDicePresentation physicalDice;
        public RiggedPawnPresentation[] pawns=new RiggedPawnPresentation[2];
        private readonly Dictionary<int,WallPresentationV4> walls=new Dictionary<int,WallPresentationV4>();
        private readonly List<GameObject> markers=new List<GameObject>();
        private readonly List<Renderer> frontScenery=new List<Renderer>();
        private bool frontSceneryHidden;
        private GameObject preview;
        [SerializeField] private Material valid,invalid;
        [SerializeField] private int arenaLevel;
        private Material ownedValid,ownedInvalid;
        private int lastWidth,lastHeight;private Rect lastSafe;
        private const float IdleDuration=.8f,PoseBlendDuration=.06f,TurnDuration=.065f;
        private readonly PawnMotion[] pawnMotion=new PawnMotion[2];
        private sealed class PawnMotion
        {
            public readonly Transform[] bones;
            public readonly Vector3[] positions;
            public readonly Quaternion[] rotations;
            public float idleTime,walkPhase,settleTime;
            public bool acting,settling;
            public PawnMotion(RiggedPawnPresentation pawn)
            {
                bones=pawn.model.GetComponentsInChildren<Transform>();
                positions=new Vector3[bones.Length];rotations=new Quaternion[bones.Length];
            }
            public void Capture()
            {
                for(int i=0;i<bones.Length;i++){positions[i]=bones[i].localPosition;rotations[i]=bones[i].localRotation;}
            }
            public void Blend(float weight)
            {
                for(int i=0;i<bones.Length;i++)
                {
                    bones[i].localPosition=Vector3.Lerp(positions[i],bones[i].localPosition,weight);
                    bones[i].localRotation=Quaternion.Slerp(rotations[i],bones[i].localRotation,weight);
                }
            }
        }
        private bool Paused => GameSession.Instance!=null&&GameSession.Instance.Paused;
        public static Vector3 Position(Cell c)=>new Vector3(c.x-4,.17f,c.y-4);
        public static Vector3 Anchor(WallState w)=>new Vector3(w.x-3.5f,.16f,w.y-3.5f);
        public void Build(VisualAssetCatalog assets,MatchState state)
        {
            catalog=assets;QualitySettings.antiAliasing=2;QualitySettings.shadowDistance=40;QualitySettings.pixelLightCount=2;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.61f,.70f);RenderSettings.skybox=null;RenderSettings.fog=false;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflection=catalog.environment;RenderSettings.reflectionIntensity=1;
            BuildArena(state.config.progressionLevel);
            boardCamera=new GameObject("BoardCamera").AddComponent<Camera>();boardCamera.transform.SetParent(transform,false);
            boardCamera.tag="MainCamera";boardCamera.orthographic=true;boardCamera.clearFlags=CameraClearFlags.SolidColor;boardCamera.backgroundColor=UiKit.Navy;
            boardCamera.cullingMask=~(1<<31);boardCamera.nearClipPlane=.1f;boardCamera.farClipPlane=100;boardCamera.gameObject.AddComponent<AudioListener>();
            var key=new GameObject("KeyLight").AddComponent<Light>();key.transform.SetParent(transform,false);key.type=LightType.Directional;key.transform.rotation=Quaternion.Euler(48,-35,0);
            key.color=new Color(1,.94f,.84f);key.intensity=1.05f;key.shadows=LightShadows.Soft;key.shadowStrength=.45f;key.shadowBias=.025f;
            var fill=new GameObject("CoolFill").AddComponent<Light>();fill.transform.SetParent(transform,false);fill.type=LightType.Directional;fill.transform.rotation=Quaternion.Euler(32,145,0);fill.intensity=.48f;fill.color=new Color(.65f,.82f,1);
            for(int i=0;i<2;i++)
            {
                var actor=new GameObject(i==0?"HumanPawn":"RobotPawn").AddComponent<RiggedPawnPresentation>();actor.transform.SetParent(transform,false);actor.Build(catalog,state.config.characters[i]);
                actor.transform.position=Position(state.players[i].position);actor.Face(i==0?Vector3.forward:Vector3.back);pawns[i]=actor;pawnMotion[i]=new PawnMotion(actor);
                var line=new GameObject("PlayerIdentityRing").AddComponent<LineRenderer>();line.transform.SetParent(actor.transform,false);line.useWorldSpace=false;line.loop=true;line.positionCount=48;line.widthMultiplier=.035f;line.sharedMaterial=i==0?catalog.cyan:catalog.gold;
                SetIdentity(line, i);
            }
            for(int i=0;i<9;i++)
            {
                BoardView.Cube(transform,"HumanGoal",new Vector3(i-4,.202f,4.35f),new Vector3(.84f,.022f,.075f),catalog.cyan);
                BoardView.Cube(transform,"RobotGoal",new Vector3(i-4,.202f,-4.35f),new Vector3(.84f,.022f,.075f),catalog.gold);
            }
            valid=new Material(catalog.cyan){name="ValidPreview",color=new Color(.18f,.95f,.65f)};invalid=new Material(catalog.cyan){name="InvalidPreview",color=new Color(1,.20f,.22f)};
            ownedValid=valid;ownedInvalid=invalid;
            valid.SetColor("_EmissionColor",new Color(.1f,.5f,.3f));invalid.SetColor("_EmissionColor",new Color(.6f,.05f,.05f));
            if(catalog.presentation.immersiveCamera)
            {
                cameraRig=gameObject.AddComponent<ImmersiveBoardCamera>();
                cameraRig.Initialize(boardCamera,catalog.presentation,Position(state.players[0].position));
            }
            physicalDice=new GameObject("PhysicalDice").AddComponent<PhysicalDicePresentation>();physicalDice.transform.SetParent(transform,false);
            physicalDice.Build(catalog,boardCamera);physicalDice.SetVisible(state.config.mode==MatchMode.Arcade);
            if(state.die1>0&&state.die2>0)physicalDice.ShowResult(state.die1,state.die2);
            else physicalDice.ShowResult(1,1);
            Sync(state);Refit(Screen.width,Screen.height,Screen.safeArea);physicalDice.Refit();
        }
        // Reconnect a saved scene without replacing the arena, lights, dice or UI.
        public void Initialize(MatchState state)
        {
            if(arenaLevel!=state.config.progressionLevel)
            {
                var previous=transform.Find("SharedGameArena");
                if(previous!=null){previous.gameObject.SetActive(false);Destroy(previous.gameObject);}
                frontScenery.Clear();frontSceneryHidden=false;BuildArena(state.config.progressionLevel);
            }
            else
            {
                frontScenery.Clear();
                foreach(var renderer in transform.Find("SharedGameArena").GetComponentsInChildren<Renderer>())
                    if(renderer.name.StartsWith("Front_",System.StringComparison.Ordinal))frontScenery.Add(renderer);
            }
            for(int i=0;i<2;i++)
            {
                var actor=pawns[i];
                if(actor.character!=state.config.characters[i])
                {
                    Destroy(actor.model);actor.Build(catalog,state.config.characters[i]);
                }
                else actor.Initialize();
                actor.transform.position=Position(state.players[i].position);actor.Face(i==0?Vector3.forward:Vector3.back);
                var identity = actor.transform.Find("PlayerIdentityRing")?.GetComponent<LineRenderer>();
                if (identity != null) SetIdentity(identity, i);
                pawnMotion[i]=new PawnMotion(actor);
            }
            foreach (Transform child in transform)
            {
                if (child.name != "HumanGoal" && child.name != "RobotGoal") continue;
                bool human = child.name == "HumanGoal";
                child.localPosition = new Vector3(child.localPosition.x, .202f, human ? 4.35f : -4.35f);
                child.localScale = new Vector3(.84f, .022f, .075f);
                child.GetComponent<Renderer>().sharedMaterial = human ? catalog.cyan : catalog.gold;
            }
            if(cameraRig!=null)cameraRig.Initialize(boardCamera,catalog.presentation,Position(state.players[0].position));
            physicalDice.SetVisible(state.config.mode==MatchMode.Arcade);
            physicalDice.ShowResult(state.die1>0?state.die1:1,state.die2>0?state.die2:1);
            Sync(state);Refit(Screen.width,Screen.height,Screen.safeArea);physicalDice.Refit();
        }
        private void SetIdentity(LineRenderer line, int player)
        {
            line.sharedMaterial = player == 0 ? catalog.cyan : catalog.gold;
            line.widthMultiplier = .078f;
            line.positionCount = player == 0 ? 32 : 4;
            for (int j = 0; j < line.positionCount; j++)
            {
                float angle = j * Mathf.PI * 2 / line.positionCount;
                line.SetPosition(j, new Vector3(Mathf.Sin(angle) * .475f, .055f, Mathf.Cos(angle) * .475f));
            }
        }
        private void BuildArena(int level)
        {
            arenaLevel=level;
            GameObject progressionArena=null;
            if(level>=1&&level<=PlayerProgression.MaxLevel)
            {
                string environment=ProgressionArenas[PlayerProgression.EnvironmentForLevel(level)];
                progressionArena=Resources.Load<GameObject>($"ProgressionArenas/{environment}/{environment}");
            }
            var arena=Instantiate(progressionArena!=null?progressionArena:catalog.arena,transform);
            arena.name="SharedGameArena";
            if(progressionArena!=null)
                foreach(var renderer in arena.GetComponentsInChildren<Renderer>())
                    if(renderer.name.StartsWith("Front_",System.StringComparison.Ordinal))frontScenery.Add(renderer);
        }
        public void Refit(int width,int height,Rect safe)
        {
            lastWidth=width;lastHeight=height;lastSafe=safe;
            boardCamera.rect=new Rect(safe.x/width,safe.y/height,safe.width/width,safe.height/height);
            boardCamera.aspect=safe.width/safe.height;
            if(cameraRig!=null){cameraRig.Refit(boardCamera.aspect);return;}
            float e=catalog.presentation.elevation*Mathf.Deg2Rad,y=catalog.presentation.baseYaw*Mathf.Deg2Rad;
            boardCamera.transform.position=new Vector3(Mathf.Sin(y)*Mathf.Cos(e),Mathf.Sin(e),-Mathf.Cos(y)*Mathf.Cos(e))*24;
            boardCamera.transform.LookAt(Vector3.zero);
            var inverse=Quaternion.Inverse(boardCamera.transform.rotation);float ex=0,ey=0;
            foreach(float x in new[]{-5.35f,5.35f})foreach(float h in new[]{-1.3f,1.85f})foreach(float z in new[]{-5.35f,5.35f})
            {var p=inverse*new Vector3(x,h,z);ex=Mathf.Max(ex,Mathf.Abs(p.x));ey=Mathf.Max(ey,Mathf.Abs(p.y));}
            boardCamera.orthographicSize=Mathf.Max(ex/(boardCamera.aspect*.93f),ey/.52f)*1.025f;
            boardCamera.transform.position-=boardCamera.transform.up*boardCamera.orthographicSize*.08f;
        }
        private void Update()
        {
            if(boardCamera==null)return;
            if(Screen.width!=lastWidth||Screen.height!=lastHeight||Screen.safeArea!=lastSafe)Refit(Screen.width,Screen.height,Screen.safeArea);
            bool hideFrontScenery=cameraRig!=null&&cameraRig.AngledView;
            if(frontSceneryHidden!=hideFrontScenery)
            {
                frontSceneryHidden=hideFrontScenery;
                foreach(var renderer in frontScenery)renderer.enabled=!hideFrontScenery;
            }
            if(Paused)return;
            for(int i=0;i<pawns.Length;i++)
            {
                var motion=pawnMotion[i];if(pawns[i]==null||motion==null||motion.acting)continue;
                motion.idleTime=Mathf.Repeat(motion.idleTime+Time.unscaledDeltaTime,IdleDuration);
                pawns[i].Sample("Idle",motion.idleTime/IdleDuration);
                if(motion.settling)
                {
                    motion.settleTime+=Time.unscaledDeltaTime;
                    motion.Blend(Mathf.SmoothStep(0,1,motion.settleTime/PoseBlendDuration));
                    if(motion.settleTime>=PoseBlendDuration)motion.settling=false;
                }
            }
        }
        private void BeginPawnAction(int player)
        {
            var motion=pawnMotion[player];motion.Capture();motion.acting=true;motion.settling=false;
        }
        private void SamplePawnAction(int player,string action,float phase,float elapsed)
        {
            pawns[player].Sample(action,phase);
            if(elapsed<PoseBlendDuration)pawnMotion[player].Blend(Mathf.SmoothStep(0,1,elapsed/PoseBlendDuration));
        }
        private void EndPawnAction(int player)
        {
            var motion=pawnMotion[player];motion.Capture();motion.acting=false;motion.settling=true;motion.settleTime=0;
        }
        private static void Turn(RiggedPawnPresentation pawn,Quaternion from,Vector3 direction,float elapsed)
        {
            direction.y=0;if(direction.sqrMagnitude<.0001f)return;
            pawn.transform.rotation=Quaternion.Slerp(from,Quaternion.LookRotation(direction.normalized,Vector3.up),Mathf.SmoothStep(0,1,elapsed/TurnDuration));
        }
        public void Sync(MatchState state)
        {
            if (state.config.IsCampaign) SyncCampaignBoard(state);
            if(physicalDice!=null)
            {
                bool showDice=state.config.mode==MatchMode.Arcade&&
                    (!state.config.useOpeningBombQuota||state.IsOpeningBombRoll);
                physicalDice.SetVisible(showDice);
                if(showDice&&state.die1>0&&state.die2>0)physicalDice.ShowResult(state.die1,state.die2);
            }
            foreach(var w in state.walls)
            {
                if(!w.Alive){if(walls.TryGetValue(w.id,out var old)){Destroy(old.gameObject);walls.Remove(w.id);}continue;}
                if(!walls.TryGetValue(w.id,out var view))
                {
                    view=new GameObject("Wall_"+w.id+"_"+w.kind).AddComponent<WallPresentationV4>();view.transform.SetParent(transform,false);view.transform.position=Anchor(w);view.transform.rotation=Quaternion.Euler(0,w.orientation==WallOrientation.Horizontal?0:90,0);view.Build(catalog,(int)w.kind);walls.Add(w.id,view);
                }
                view.SetDamage(w.health/(float)InitialHealth(state,w));view.SetDefense(state.config.IsCampaign && CampaignRules.HasShield(w, state.turn) ? 40 : w.shield,w.plantTicks);
            }
        }
        public Vector3 WallAimPoint(int id)
        {
            if(walls.TryGetValue(id,out var wall))return wall.transform.position+Vector3.up*.45f;
            var state=GameSession.Instance?.Engine?.State.walls.Find(w=>w.id==id);
            return state==null?Vector3.zero:Anchor(state)+Vector3.up*.45f;
        }
        public bool TryPoint(Vector2 screen,out Vector3 point)
        {
            point=default;if(!boardCamera.pixelRect.Contains(screen))return false;
            var ray=boardCamera.ScreenPointToRay(screen);if(!new Plane(Vector3.up,new Vector3(0,.16f,0)).Raycast(ray,out float distance))return false;
            point=ray.GetPoint(distance);return Mathf.Abs(point.x)<=4.6f&&Mathf.Abs(point.z)<=4.6f;
        }
        public bool TryCell(Vector2 screen,out Cell cell){cell=default;if(!TryPoint(screen,out var p))return false;cell=new Cell(Mathf.FloorToInt(p.x+4.5f),Mathf.FloorToInt(p.z+4.5f));return cell.IsValid;}
        public bool TryAnchor(Vector2 screen,out Cell cell){cell=default;if(!TryPoint(screen,out var p))return false;cell=new Cell(Mathf.Clamp(Mathf.RoundToInt(p.x+3.5f),0,7),Mathf.Clamp(Mathf.RoundToInt(p.z+3.5f),0,7));return true;}
        public int PickWall(Vector2 screen)
        {
            if (!boardCamera.pixelRect.Contains(screen)) return -1;
            var ray=boardCamera.ScreenPointToRay(screen);int id=-1;float nearest=float.MaxValue;
            foreach(var pair in walls){var t=pair.Value.transform;var local=new Ray(t.InverseTransformPoint(ray.origin),t.InverseTransformDirection(ray.direction));if(new Bounds(new Vector3(0,.425f,0),new Vector3(1.9f,.85f,.32f)).IntersectRay(local,out float distance)&&distance<nearest){nearest=distance;id=pair.Key;}}
            return id;
        }
        public void ClearPreview()
        {
            if (preview != null) { preview.SetActive(false); Destroy(preview); }
            preview = null;
            foreach (var marker in markers) { marker.SetActive(false); Destroy(marker); }
            markers.Clear();
        }

        private GameObject Outline(string name, Vector3 point, int sides, float radius, float width, Material material, float angleOffset = 0)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.transform.position = point;
            line.useWorldSpace = false; line.loop = true; line.positionCount = sides;
            line.widthMultiplier = width;
            line.sharedMaterial = material;
            for (int i = 0; i < sides; i++)
            {
                float angle = angleOffset + i * Mathf.PI * 2 / sides;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
            }
            return line.gameObject;
        }

        public void Mark(Vector3 point, bool legal = true) =>
            markers.Add(Outline("TargetMarker", point + Vector3.up * .037f, 4, .58f, .06f, legal ? valid : invalid, Mathf.PI / 4));

        public void MarkEffect(Vector3 point, bool validTarget, bool friendly)
        {
            var material = !validTarget ? invalid : friendly ? catalog.cyan : catalog.gold;
            markers.Add(Outline("EffectTarget", point + Vector3.up * .048f, friendly ? 24 : 4, .47f, .09f, material));
        }
        public void LegalMoves(MatchState state)
        {
            ClearPreview();
            if (!GamePreferences.Targets) return;
            var from=state.players[state.activePlayer].position;
            if (state.config.IsCampaign)
            {
                foreach (var cell in CampaignRules.LegalMoves(state)) Mark(Position(cell)-Vector3.up*.01f);
                return;
            }
            foreach(var d in new[]{new Cell(0,1),new Cell(1,0),new Cell(0,-1),new Cell(-1,0)}){var to=new Cell(from.x+d.x,from.y+d.y);if(BoardRules.CanStep(state,from,to))Mark(Position(to)-Vector3.up*.008f);}
        }
        public void PreviewWall(Cell c,WallOrientation o,WallKind kind,bool legal)
        {
            ClearPreview();preview=Instantiate(catalog.walls[(int)kind],transform);preview.name="EquipmentPreview";
            preview.transform.position=new Vector3(c.x-3.5f,.16f,c.y-3.5f);preview.transform.rotation=Quaternion.Euler(0,o==WallOrientation.Horizontal?0:90,0);
            foreach(var r in preview.GetComponentsInChildren<Renderer>()){var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=legal?valid:invalid;r.sharedMaterials=mats;}
        }
        public void PreviewBomb(MatchState state, IReadOnlyList<MatchEvent> impacts)
        {
            ClearPreview();
            foreach (var hit in impacts)
            {
                var wall = state.walls.Find(w => w.id == hit.wallId);
                bool own = wall.owner == state.activePlayer;
                var point = Anchor(wall) + Vector3.up * 1.18f;
                markers.Add(Outline(own ? "FriendlyBlast" : "OpponentBlast", point, own ? 24 : 4, .38f, .075f,
                    own ? catalog.cyan : invalid));
            }
        }
        private IEnumerator Wait(float duration,System.Action<float> frame = null)
        {
            while(Paused)yield return null;
            frame?.Invoke(0);
            if(duration<=0){frame?.Invoke(1);yield break;}
            float elapsed=0;
            while(elapsed<duration)
            {
                yield return null;
                if(Paused)continue;
                elapsed=Mathf.Min(duration,elapsed+Time.unscaledDeltaTime);frame?.Invoke(elapsed/duration);
            }
        }
        public IEnumerator Play(MatchEvent e,MatchState state)
        {
            while(Paused)yield return null;
            if(e.kind=="move")
            {
                var pawn=pawns[e.player];BeginPawnAction(e.player);float actionElapsed=0;
                foreach(var c in e.path){var from=pawn.transform.position;var to=Position(c);var facing=pawn.transform.rotation;float phase=pawnMotion[e.player].walkPhase;
                    cameraRig?.FocusAction(to,.3f);
                    GameAudio.Instance?.Play("move");yield return Wait(MatchPacing.Move,t=>{
                        Turn(pawn,facing,to-from,t*MatchPacing.Move);pawn.transform.position=Vector3.Lerp(from,to,t);
                        if(e.player==0)cameraRig?.FollowHuman(pawn.transform.position);
                        // One recovery step per cell, with alternating feet across moves.
                        SamplePawnAction(e.player,"Walk",Mathf.Repeat(phase+t*.5f,1),actionElapsed+t*MatchPacing.Move);
                    });pawn.transform.position=to;pawnMotion[e.player].walkPhase=Mathf.Repeat(phase+.5f,1);actionElapsed+=MatchPacing.Move;}
                if(e.player==0)cameraRig?.FollowHuman(pawn.transform.position);
                EndPawnAction(e.player);
            }
            else if (e.kind == "teleport")
            {
                var pawn = pawns[e.player];
                var to = Position(e.path[0]);
                pawn.transform.position = to;
                if (e.player == 0) cameraRig?.FollowHuman(to);
                yield return Wait(.2f);
            }
            else if(e.kind=="wall")
            {
                var wall=state.walls.Find(w=>w.id==e.wallId);var pawn=pawns[e.player];var facing=pawn.transform.rotation;var direction=Anchor(wall)-pawn.transform.position;BeginPawnAction(e.player);
                cameraRig?.FocusAction(Anchor(wall),.45f);
                GameAudio.Instance?.Play("wall");yield return Wait(MatchPacing.Wall,t=>{Turn(pawn,facing,direction,t*MatchPacing.Wall);SamplePawnAction(e.player,"Interact",t,t*MatchPacing.Wall);});EndPawnAction(e.player);Sync(state);
            }
            else if(e.kind=="bomb"&&walls.ContainsKey(e.wallId))
            {
                var pawn=pawns[e.player];var to=WallAimPoint(e.wallId);var facing=pawn.transform.rotation;var direction=to-pawn.transform.position;BeginPawnAction(e.player);
                cameraRig?.FocusAction(to,1);
                yield return Wait(MatchPacing.ThrowWindup,t=>{Turn(pawn,facing,direction,t*MatchPacing.ThrowWindup);SamplePawnAction(e.player,"Throw",t*.4f,t*MatchPacing.ThrowWindup);});
                var bomb=Instantiate(catalog.bombs[(int)e.bombKind],transform);bomb.name="FlyingBomb";bomb.transform.localScale=Vector3.one*.8f;var from=pawn.ThrowOrigin();bomb.transform.position=from;
                yield return Wait(MatchPacing.BombFlight,t=>{SamplePawnAction(e.player,"Throw",.4f+.6f*t,MatchPacing.ThrowWindup+t*MatchPacing.BombFlight);bomb.transform.position=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*1.1f;bomb.transform.rotation=Quaternion.Euler(t*150,20,t*90);});Destroy(bomb);EndPawnAction(e.player);
                GameAudio.Instance?.Play("bomb");
                var impact=new GameObject("BombImpact_"+e.bombKind).AddComponent<ImpactPresentationV4>();impact.transform.SetParent(transform,false);impact.transform.position=to;impact.Build(catalog);impact.SetStyle(e.bombKind);
                // Leave the first impact frame visible while damage events begin.
                yield return Wait(MatchPacing.ImpactLead,t=>impact.Sample(t*.15f));StartCoroutine(FadeImpact(impact));
            }
            else if(e.kind=="damage"&&walls.TryGetValue(e.wallId,out var view))
            {
                cameraRig?.FocusAction(view.transform.position,.85f);
                if(e.healthAfter==0){yield return Wait(MatchPacing.Destruction,t=>view.SampleDestruction(t*.75f));Destroy(view.gameObject);walls.Remove(e.wallId);}
                else {var w=state.walls.Find(v=>v.id==e.wallId);yield return Wait(MatchPacing.Damage,t=>view.SetDamage(Mathf.Lerp(e.healthBefore,e.healthAfter,t)/InitialHealth(state,w)));}
            }
            else if(e.kind=="roll")
            {
                GameAudio.Instance?.Play("roll");
                physicalDice.SetVisible(true);
                yield return Wait(MatchPacing.Roll,t=>physicalDice.SampleRoll(t,e.die1,e.die2));
                physicalDice.ShowResult(e.die1,e.die2);
                if(state.config.useOpeningBombQuota)
                {
                    yield return Wait(1f);
                    if(!state.IsOpeningBombRoll)physicalDice.SetVisible(false);
                }
            }
        }
        public IEnumerator ReturnCamera()
        {
            if(cameraRig==null)yield break;
            cameraRig.EndAction();
            while(Paused||cameraRig.Moving)yield return null;
        }
        private IEnumerator FadeImpact(ImpactPresentationV4 fx){yield return Wait(.6f,t=>{if(fx!=null)fx.Sample(.15f+t*.6f);});if(fx!=null)Destroy(fx.gameObject);}
        public IEnumerator Result(int winner)
        {
            while(Paused)yield return null;
            BeginPawnAction(winner);BeginPawnAction(1-winner);cameraRig?.FocusAction(pawns[winner].transform.position,.5f);
            yield return Wait(.8f,t=>{SamplePawnAction(winner,"Win",t,t*.8f);SamplePawnAction(1-winner,"Lose",t,t*.8f);});
        }
        private void OnDestroy()
        {
            foreach(var material in new[]{ownedValid,ownedInvalid})
                if(material!=null){if(UnityEngine.Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
        }
    }
}
