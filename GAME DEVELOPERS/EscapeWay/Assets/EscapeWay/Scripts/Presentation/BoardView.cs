using System.Collections;
using System.Collections.Generic;
using EscapeWay.Domain;
using EscapeWay.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeWay.Presentation
{
    public sealed class BoardView : MonoBehaviour
    {
        public GameCatalog catalog;
        public Camera boardCamera;
        public PlayerPerspectiveController perspective;
        public Transform staticGeometry, pawnRoot, wallRoot;
        public GameObject wallPrefab, pawnPrefab;
        private readonly Dictionary<int, WallView> walls = new Dictionary<int, WallView>();
        private readonly List<GameObject> pathMarkers = new List<GameObject>();
        private readonly PawnView[] pawns = new PawnView[2];
        private GameObject wallPreview;
        private readonly List<GameObject> legalMarkers = new List<GameObject>();
        private Material cyan, gold, green, red, previewMaterial;
        private Rect lastSafe;
        private int screenWidth, screenHeight;
        private static Mesh unitCube;

        public static Vector3 Position(Cell c) => new Vector3(c.x - 4, .18f, c.y - 4);
        public static Material Flat(string name, Color color)
        { return new Material(Shader.Find("Unlit/Color")??Shader.Find("Standard")) { name = name, color = color }; }
        public static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            if (unitCube == null) unitCube = MakeCubeMesh();
            var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); o.GetComponent<MeshFilter>().sharedMesh = unitCube;
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position; o.transform.localScale = scale; o.GetComponent<Renderer>().sharedMaterial = material;
            return o;
        }
        private static Mesh MakeCubeMesh()
        {
            var positions = new[] {
                new Vector3(-.5f,-.5f,-.5f),new Vector3(-.5f,.5f,-.5f),new Vector3(.5f,.5f,-.5f),new Vector3(.5f,-.5f,-.5f),
                new Vector3(.5f,-.5f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(-.5f,.5f,.5f),new Vector3(-.5f,-.5f,.5f),
                new Vector3(-.5f,-.5f,.5f),new Vector3(-.5f,.5f,.5f),new Vector3(-.5f,.5f,-.5f),new Vector3(-.5f,-.5f,-.5f),
                new Vector3(.5f,-.5f,-.5f),new Vector3(.5f,.5f,-.5f),new Vector3(.5f,.5f,.5f),new Vector3(.5f,-.5f,.5f),
                new Vector3(-.5f,.5f,-.5f),new Vector3(-.5f,.5f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(.5f,.5f,-.5f),
                new Vector3(-.5f,-.5f,.5f),new Vector3(-.5f,-.5f,-.5f),new Vector3(.5f,-.5f,-.5f),new Vector3(.5f,-.5f,.5f) };
            var triangles = new int[36]; var uvs = new Vector2[24];
            for (int face = 0; face < 6; face++)
            {
                int v = face * 4, t = face * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                uvs[v] = Vector2.zero; uvs[v + 1] = Vector2.up; uvs[v + 2] = Vector2.one; uvs[v + 3] = Vector2.right;
            }
            var mesh = new Mesh { name = "EscapeWay_UnitCube", vertices = positions, triangles = triangles, uv = uvs };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        public static void Fit(GameObject model, Vector3 size, bool topPivot = false)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(); if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var measured = bounds.size;
            Vector3 scale = new Vector3(size.x / Mathf.Max(measured.x, .001f), size.y / Mathf.Max(measured.y, .001f), size.z / Mathf.Max(measured.z, .001f));
            model.transform.localScale = Vector3.Scale(model.transform.localScale, scale);
            bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Vector3 offset = new Vector3(bounds.center.x, topPivot ? bounds.max.y : bounds.min.y, bounds.center.z) - model.transform.parent.position;
            model.transform.localPosition -= offset;
        }

        public void BuildStatic(GameCatalog data)
        {
            catalog = data;
            staticGeometry = new GameObject("ArenaGeometry").transform; staticGeometry.SetParent(transform, false);
            pawnRoot = new GameObject("Pawns").transform; pawnRoot.SetParent(transform, false);
            wallRoot = new GameObject("Walls").transform; wallRoot.SetParent(transform, false);
            var tile0 = new Material(Shader.Find("Standard")) { name = "TileDark", color = new Color(.16f, .24f, .29f) };
            var tile1 = new Material(Shader.Find("Standard")) { name = "TileLight", color = new Color(.22f, .33f, .39f) };
            tile0.SetFloat("_Glossiness", .15f); tile1.SetFloat("_Glossiness", .19f);
            var edge = Flat("TileRim", new Color(.16f, .37f, .44f));
            var rim = Flat("ArenaCyan", new Color(.12f, .78f, .98f));
            var destination = Flat("GoalGold", UiKit.Gold);
            if (data.arenaModel != null)
            {
                var baseModel = Instantiate(data.arenaModel, staticGeometry); baseModel.name = "SourceArena";
                Fit(baseModel, new Vector3(10.3f, .95f, 10.3f), true);
            }
            Cube(staticGeometry, "GridFoundation", new Vector3(0, -.06f, 0), new Vector3(9.25f, .14f, 9.25f), tile0);
            for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++)
            {
                var p = new Vector3(x - 4, .045f, y - 4);
                Cube(staticGeometry, "Cell_" + x + "_" + y, p, new Vector3(.91f, .10f, .91f), (x + y) % 2 == 0 ? tile0 : tile1);
                Cube(staticGeometry, "CellBorder_" + x + "_" + y, p - new Vector3(0, .025f, 0), new Vector3(.975f, .025f, .975f), edge);
            }
            for (int i = 0; i < 4; i++)
            {
                bool across = i < 2; float offset = i % 2 == 0 ? -4.72f : 4.72f;
                Cube(staticGeometry, "OuterLight" + i, across ? new Vector3(0, .055f, offset) : new Vector3(offset, .055f, 0),
                    across ? new Vector3(9.55f, .045f, .065f) : new Vector3(.065f, .045f, 9.55f), rim);
            }
            boardCamera = new GameObject("BoardCamera").AddComponent<Camera>(); boardCamera.transform.SetParent(transform, false);
            boardCamera.tag = "MainCamera"; boardCamera.transform.position = new Vector3(0, 18, -.25f);
            boardCamera.transform.LookAt(Vector3.zero); boardCamera.orthographic = true;
            boardCamera.nearClipPlane = .1f; boardCamera.farClipPlane = 75; boardCamera.depth = 0;
            boardCamera.clearFlags = CameraClearFlags.SolidColor; boardCamera.backgroundColor = UiKit.Navy;
            perspective=gameObject.AddComponent<PlayerPerspectiveController>(); perspective.Configure(boardCamera,data.presentation);
            var light = new GameObject("KeyLight").AddComponent<Light>(); light.transform.SetParent(transform, false);
            light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(50, -30, 0);
            light.shadowStrength=.35f; light.shadowBias=.03f; light.intensity = 1.0f; light.color = new Color(1, .96f, .90f); light.shadows = LightShadows.Soft;
            var fill = new GameObject("BlueFill").AddComponent<Light>(); fill.transform.SetParent(transform, false);
            fill.type = LightType.Directional; fill.transform.rotation = Quaternion.Euler(35, 145, 0); fill.intensity = .6f; fill.color = new Color(.8f, .9f, 1);
        }
        private void Awake()
        {
            cyan = Flat("PlayerCyan", UiKit.Cyan); gold = Flat("PlayerGold", UiKit.Gold);
            green = Flat("ValidMove", new Color(.28f, .98f, .68f)); red = Flat("InvalidMove", new Color(1, .22f, .26f));
            previewMaterial = Flat("WallPreview", UiKit.Cyan);
            wallPreview = Cube(transform, "WallPlacementPreview", Vector3.zero, Vector3.one, previewMaterial); wallPreview.SetActive(false);
            for (int i = 0; i < 13; i++)
            {
                var marker = Cube(transform, "PathMarker" + i, Vector3.zero, new Vector3(.65f, .012f, .65f), green);
                marker.SetActive(false); pathMarkers.Add(marker);
            }
            for (int i = 0; i < 4; i++)
            {
                var marker = Cube(transform, "LegalMove" + i, Vector3.zero, new Vector3(.30f, .015f, .30f), green);
                marker.SetActive(false); legalMarkers.Add(marker);
            }
            UpdateViewport();
        }
        private void Start() { if (staticGeometry != null) StaticBatchingUtility.Combine(staticGeometry.gameObject); }
        private void Update()
        {
            if (Screen.width != screenWidth || Screen.height != screenHeight || Screen.safeArea != lastSafe) UpdateViewport();
        }
        public void UpdateViewport()
        {
            if (boardCamera == null) return;
            lastSafe = Screen.safeArea; screenWidth = Screen.width; screenHeight = Screen.height;
            var safe = new Rect(lastSafe.x / screenWidth, lastSafe.y / screenHeight, lastSafe.width / screenWidth, lastSafe.height / screenHeight);
            boardCamera.rect = new Rect(safe.x, safe.y + safe.height * .37f, safe.width, safe.height * .44f);
            float aspect = screenWidth * boardCamera.rect.width / (screenHeight * boardCamera.rect.height);
            if(perspective!=null) perspective.Refit();
        }
        public void Bind(MatchState state)
        {
            for (int i = 0; i < 2; i++)
            {
                if (pawns[i] == null)
                {
                    var obj = pawnPrefab == null ? new GameObject("Pawn" + i) : Instantiate(pawnPrefab);
                    obj.transform.SetParent(pawnRoot, false); pawns[i] = obj.GetComponent<PawnView>() ?? obj.AddComponent<PawnView>();
                    pawns[i].Configure(catalog.characters[state.config.characters[i]], i, i == 0 ? cyan : gold,catalog.presentation);
                }
                pawns[i].transform.position = Position(state.players[i].position);
            }
            SyncWalls(state);
            // Goal markers are separate from the board texture and always match the rules.
            var goals = new GameObject("Destinations").transform; goals.SetParent(transform, false);
            if (state.config.goal == GoalRule.Center)
                Cube(goals, "CenterGoal", new Vector3(0, .111f, 0), new Vector3(.88f, .012f, .88f), gold);
            else for (int x = 0; x < 9; x++)
            {
                Cube(goals, "P1Goal" + x, new Vector3(x - 4, .104f, 4), new Vector3(.78f, .009f, .085f), cyan);
                Cube(goals, "P2Goal" + x, new Vector3(x - 4, .104f, -4), new Vector3(.78f, .009f, .085f), gold);
            }
        }
        public void SyncWalls(MatchState state)
        {
            foreach (var w in state.walls)
            {
                if (!walls.TryGetValue(w.id, out var view))
                {
                    var obj = wallPrefab == null ? new GameObject("Wall" + w.id) : Instantiate(wallPrefab);
                    obj.transform.SetParent(wallRoot, false); view = obj.GetComponent<WallView>() ?? obj.AddComponent<WallView>();
                    view.Build(catalog, w.id % 2 == 0); walls[w.id] = view;
                }
                view.Render(w);
            }
        }
        public bool TryPoint(Vector2 screen, out Vector3 point)
        {
            point = Vector3.zero; if (!boardCamera.pixelRect.Contains(screen)) return false;
            var plane = new Plane(Vector3.up, new Vector3(0, .16f, 0)); var ray = boardCamera.ScreenPointToRay(screen);
            if (!plane.Raycast(ray, out float distance)) return false; point = ray.GetPoint(distance);
            return Mathf.Abs(point.x) <= 4.6f && Mathf.Abs(point.z) <= 4.6f;
        }
        public bool TryCell(Vector2 screen, out Cell cell)
        {
            cell = default(Cell); if (!TryPoint(screen, out var point)) return false;
            cell = new Cell(Mathf.FloorToInt(point.x + 4.5f), Mathf.FloorToInt(point.z + 4.5f)); return cell.IsValid;
        }
        public bool TryAnchor(Vector2 screen, out Cell anchor)
        {
            anchor = default(Cell); if (!TryPoint(screen, out var point)) return false;
            anchor = new Cell(Mathf.Clamp(Mathf.RoundToInt(point.x + 3.5f), 0, 7), Mathf.Clamp(Mathf.RoundToInt(point.z + 3.5f), 0, 7)); return true;
        }
        public int PickWall(Vector2 screen, MatchState state, bool includeDestroyed)
        {
            if(!boardCamera.pixelRect.Contains(screen)) return -1;
            int best=-1; float nearest=float.MaxValue; var ray=boardCamera.ScreenPointToRay(screen);
            foreach(var item in walls)
            {
                var w=state.walls.Find(v=>v.id==item.Key);
                if(w==null||!w.Alive) continue;
                if(item.Value.Pick(ray,out float distance)&&distance<nearest) { nearest=distance; best=item.Key; }
            }
            return best;
        }
        public Vector3 WallAimPoint(int id) => walls[id].transform.position+Vector3.up*catalog.presentation.wallSize.y*.5f;
        public void ShowLegalMoves(MatchState state, bool visible)
        {
            var directions = new[] { new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0) };
            var start = state.players[state.activePlayer].position;
            for (int i = 0; i < 4; i++)
            {
                var next = new Cell(start.x + directions[i].x, start.y + directions[i].y);
                bool legal = visible && BoardRules.CanStep(state, start, next);
                legalMarkers[i].SetActive(legal);
                if (legal) legalMarkers[i].transform.position = Position(next) - Vector3.up * .055f;
            }
        }
        public void ShowPath(List<Cell> path)
        {
            HidePreview(); if (path == null) return;
            for (int i = 0; i < path.Count && i < pathMarkers.Count; i++) { pathMarkers[i].transform.position = Position(path[i]) - Vector3.up * .055f; pathMarkers[i].SetActive(true); }
        }
        public void ShowWall(Cell anchor, WallOrientation orientation, bool valid)
        {
            foreach (var marker in pathMarkers) marker.SetActive(false);
            wallPreview.SetActive(true); previewMaterial.color = valid ? new Color(.25f, .95f, .62f) : new Color(1, .2f, .22f);
            wallPreview.transform.position = new Vector3(anchor.x - 3.5f, .14f+catalog.presentation.wallSize.y/2, anchor.y - 3.5f);
            wallPreview.transform.localScale = orientation == WallOrientation.Horizontal ? new Vector3(1.9f, catalog.presentation.wallSize.y, .18f) : new Vector3(.18f, catalog.presentation.wallSize.y, 1.9f);
        }
        public void HighlightWall(int id) { foreach (var item in walls) item.Value.Highlight(item.Key == id); }
        public void HidePreview()
        { if (wallPreview != null) wallPreview.SetActive(false); foreach (var marker in pathMarkers) marker.SetActive(false); HighlightWall(-1); }
        public IEnumerator AnimateMove(int player, List<Cell> path)
        {
            var pawn = pawns[player]; Vector3 from = pawn.transform.position;
            foreach (var cell in path)
            {
                var to = Position(cell); Vector3 direction = to - from;
                if (direction.sqrMagnitude > .01f) pawn.Face(direction);
                float t = 0;
                while (t < 1)
                {
                    if (!GameSessionPaused()) t += Time.unscaledDeltaTime / .14f;
                    pawn.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * .16f;
                    yield return null;
                }
                pawn.transform.position = from = to;
            }
        }
        private bool GameSessionPaused() => EscapeWay.Application.GameSession.Instance != null && EscapeWay.Application.GameSession.Instance.Paused;
        public IEnumerator Burst(int wallId, int player)
        {
            if (!walls.TryGetValue(wallId, out var wall)) yield break;
            if(catalog.bombModel!=null)
            {
                var bomb=Instantiate(catalog.bombModel,transform); bomb.name="FlyingBomb";
                Fit(bomb,new Vector3(.42f,.48f,.42f));
                var from=pawns[player].transform.position+Vector3.up*.7f; var to=wall.transform.position+Vector3.up*.5f; float flight=0;
                while(flight<1)
                {
                    if(!GameSessionPaused()) flight+=Time.unscaledDeltaTime/.42f;
                    bomb.transform.position=Vector3.Lerp(from,to,flight)+Vector3.up*Mathf.Sin(Mathf.Clamp01(flight)*Mathf.PI)*1.2f;
                    bomb.transform.Rotate(Vector3.forward,Time.unscaledDeltaTime*160); yield return null;
                }
                Destroy(bomb);
            }
            var sparks = new GameObject[12]; var random = new System.Random(7);
            Vector3 center = wall.transform.position + Vector3.up * .25f;
            var velocities = new Vector3[12];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Cube(transform, "BombSpark", center, Vector3.one * .09f, i % 2 == 0 ? gold : cyan);
                velocities[i] = new Vector3((float)random.NextDouble() * 2 - 1, (float)random.NextDouble() * 2 + .5f, (float)random.NextDouble() * 2 - 1) * 2;
            }
            float t = 0;
            while (t < .5f)
            {
                if (!GameSessionPaused()) t += Time.unscaledDeltaTime;
                for (int i = 0; i < sparks.Length; i++)
                { sparks[i].transform.position = center + velocities[i] * t - Vector3.up * 4 * t * t; sparks[i].transform.localScale = Vector3.one * (.11f * (1 - t / .5f)); }
                yield return null;
            }
            foreach (var spark in sparks) Destroy(spark);
        }
        private void OnDestroy() { foreach (var m in new[] { cyan, gold, green, red, previewMaterial }) if (m != null) Destroy(m); }
    }
}
