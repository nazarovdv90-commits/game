using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    public enum Tool { None, Zone, Scout, Hunt, Place }
    public enum Overlay { None, Pause, Saves, Journal, Settings, Skills, Requirements, ScoutConfirm, HuntConfirm }

    /// <summary>Состояние партии, инструменты игрока, камера и шаг симуляции. Интерфейс - в GameHud.</summary>
    public class GameController : MonoBehaviour
    {
        public GameSim Sim; public WorldView View; public Camera Cam;
        public GameSim Suspended {get; private set;}
        public bool InMenu = true;
        public bool Paused; public int SpeedIdx = 1;           // 1, 2, 4
        public static readonly int[] Speeds = { 1, 2, 4, 8 };
        public Tool Tool; public Overlay Overlay;
        public Recipe PlaceRecipe, ReqRecipe; public string InfoTitle, InfoText;
        public HashSet<int> Zone = new HashSet<int>(); public bool Painting, Erasing;
        public string Toast; float toastT;
        public Settler SelSettler; public Building SelBuilding; public MapObject SelObject; public string SelObjectInfo;
        public Vector2 Hover; public bool HoverValid; public Vector2 MouseScreen;
        // подтверждение разведки / охоты
        public Vector2 ScoutDest; public PathInfo ScoutPath = new PathInfo(); public float ScoutRound, ScoutProv; public string ScoutErr;
        public HerdArea HuntHerd;
        // камера
        public Vector3 FocusPos; public float Yaw = 25f, Pitch = 52f, Dist = 105f;
        public readonly HashSet<KeyCode> Held = new HashSet<KeyCode>();
        Vector3 focusTarget; bool focusMove;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Keep Unity's product ID stable for existing saves.
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern System.IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern bool SetWindowTextW(System.IntPtr window, string title);
#endif
        void Awake()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            SetWindowTextW(GetActiveWindow(), "Мы были племенем");
#endif

            View = gameObject.AddComponent<WorldView>();
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("Main Camera"); go.tag = "MainCamera"; Cam = go.AddComponent<Camera>();
            }
            Cam.fieldOfView = 45f; Cam.nearClipPlane = 1f; Cam.farClipPlane = 10500f;
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color(0.08f, 0.1f, 0.1f);
            // сцена может содержать свой свет - наш шейдер его не использует
        }

        public int SpeedMult { get { return Speeds[Mathf.Clamp(SpeedIdx, 0, 3)]; } }

        public float FrameFraction=>Mathf.Clamp01(pending*4); float pending; public void StartGame(GameSetup su,GameSim loaded=null)
        {
            Suspended=null;Painting=false;pending=0;focusMove=false;Held.Clear();Sim = loaded??GameSim.Create(su);
            View.Build(Sim, Cam);
            InMenu = false; Paused = true; SpeedIdx = 0; Tool = Tool.None; Overlay = Overlay.None;
            Zone.Clear(); View.ZoneCells = Zone; View.ZoneDirty = true;
            SelSettler = null; SelBuilding = null; SelObject = null;
            var p = Sim.Map.ToWorld(Sim.Camp.Pos); FocusPos = p; Dist = 72f; Yaw = 25f; Pitch = 44f;
            ShowToast("Пробел — пауза   ·   Tab — смена скорости   ·   Ресурсы → закрасьте участок → Enter. Разведка → выберите цель.");
        }

        public void ToMenu()
        {
            Suspended=Sim!=null && Sim.Result==Outcome.Playing ? Sim : null;
            Held.Clear();Paused=true;View.Clear(); Sim = null; InMenu = true; Overlay = Overlay.None; Tool = Tool.None;
        }

        public void ShowToast(string t) { Toast = t; toastT = 6f; }

        void Update()
        {
            if (toastT > 0f) { toastT -= Time.unscaledDeltaTime; if (toastT <= 0f) Toast = null; }
            if (Sim == null) return;
            Sim.UpdateNotices(Time.unscaledDeltaTime);
            int waterBefore=Sim.Map.WaterRevision;
            if (!Paused && Sim.Result == Outcome.Playing)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f) * GameConfig.MinutesPerRealSecond * SpeedMult;
                pending+=dt;int steps=(int)(pending*4);pending-=steps*.25f;Sim.Advance(Sim.Book.ticks+steps);
            }
            if(waterBefore!=Sim.Map.WaterRevision){
                if(SelObject!=null)DescribeObject(SelObject);
                if(Overlay==Overlay.ScoutConfirm)OpenScout(ScoutDest);
            }
            if (Sim.Result != Outcome.Playing) Paused = true;
            // выделения могли погибнуть/измениться
            if(SelObject!=null && Sim.HiddenGrass(SelObject)){SelObject=null;SelObjectInfo=null;}
            if (SelSettler != null && !SelSettler.Alive) SelSettler = null;
            if (SelBuilding != null && !Sim.Camp.Buildings.Contains(SelBuilding)) SelBuilding = null;
            View.SelSettler = SelSettler; View.SelBuilding = SelBuilding; View.SelObject = SelObject;
            UpdateHover();
            UpdateToolVisuals();
        }

        void LateUpdate()
        {
            if (Cam == null || Sim == null) return;
            float dt = Time.unscaledDeltaTime;
            Vector3 fwd = Quaternion.Euler(0, Yaw, 0) * Vector3.forward, right = Quaternion.Euler(0, Yaw, 0) * Vector3.right;
            Vector3 mv = Vector3.zero;
            if (Held.Contains(KeyCode.W) || Held.Contains(KeyCode.UpArrow)) mv += fwd;
            if (Held.Contains(KeyCode.S) || Held.Contains(KeyCode.DownArrow)) mv -= fwd;
            if (Held.Contains(KeyCode.D) || Held.Contains(KeyCode.RightArrow)) mv += right;
            if (Held.Contains(KeyCode.A) || Held.Contains(KeyCode.LeftArrow)) mv -= right;
            if (mv != Vector3.zero) { FocusPos += mv.normalized * Dist * 0.9f * dt; focusMove = false; }
            if (Held.Contains(KeyCode.Q)) Yaw -= 70f * dt;
            if (Held.Contains(KeyCode.E)) Yaw += 70f * dt;
            if (focusMove)
            {
                FocusPos = Vector3.Lerp(FocusPos, focusTarget, 1f - Mathf.Exp(-6f * dt));
                if ((FocusPos - focusTarget).sqrMagnitude < 1f) focusMove = false;
            }
            float max = Sim.Map.N * GameConfig.CellMeters - 5f;
            FocusPos.x = Mathf.Clamp(FocusPos.x, 5f, max); FocusPos.z = Mathf.Clamp(FocusPos.z, 5f, max);
            FocusPos.y = Sim.Map.HeightAt(FocusPos.x / GameConfig.CellMeters, FocusPos.z / GameConfig.CellMeters);
            Dist = Mathf.Clamp(Dist, 25f, Sim.Map.N*3.5f); Pitch = Mathf.Clamp(Pitch, 18f, 85f);
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0);
            Vector3 pos = FocusPos - rot * Vector3.forward * Dist;
            float minY = Sim.Map.HeightAt(pos.x / GameConfig.CellMeters, pos.z / GameConfig.CellMeters) + 4f;
            if (pos.y < minY) pos.y = minY;
            Cam.transform.position = pos; Cam.transform.LookAt(FocusPos);
        }

        public void FocusOn(Vector2 cell)
        {
            focusTarget = Sim.Map.ToWorld(cell); focusMove = true;
        }

        // ---------- Лучи и выбор ----------
        public bool Raycast(Vector2 screen, out Vector2 cell)
        {
            cell = Vector2.zero;
            if (Sim == null || Cam == null) return false;
            Ray r = Cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0));
            float cm = GameConfig.CellMeters; var map = Sim.Map;
            float prevT = 0f;
            for (float t = 2f; t < 10000f; t += (t < 400f ? 3f : 10f))
            {
                Vector3 p = r.origin + r.direction * t;
                float cx = p.x / cm, cy = p.z / cm;
                if (cx < 0 || cy < 0 || cx >= Sim.Map.N || cy >= Sim.Map.N) { prevT = t; continue; }
                if (p.y <= map.HeightAt(cx, cy))
                {
                    float lo = prevT, hi = t;
                    for (int i = 0; i < 8; i++)
                    {
                        float mid = (lo + hi) * 0.5f; Vector3 q = r.origin + r.direction * mid;
                        if (q.y <= map.HeightAt(q.x / cm, q.z / cm)) hi = mid; else lo = mid;
                    }
                    Vector3 f = r.origin + r.direction * hi;
                    cell = new Vector2(Mathf.Clamp(f.x / cm, 0.01f, Sim.Map.N - 0.01f), Mathf.Clamp(f.z / cm, 0.01f, Sim.Map.N - 0.01f));
                    return true;
                }
                prevT = t;
            }
            return false;
        }

        void UpdateHover()
        {
            Vector2 c; HoverValid = Raycast(MouseScreen, out c);
            if (HoverValid) Hover = c;
        }

        public Vector2? ToScreen(Vector3 world)
        {
            Vector3 s = Cam.WorldToScreenPoint(world);
            if (s.z <= 0f) return null;
            return new Vector2(s.x, s.y);
        }

        // ---------- Инструменты ----------
        public void BeginTool(Tool t, Recipe r = null)
        {
            Tool = t; PlaceRecipe = r; Painting = false;
            if (t != Tool.Zone) { }
            if (t == Tool.Zone) { Zone.Clear(); View.ZoneDirty = true; ShowToast("Закрасьте зону сбора (ЛКМ, Shift - стирать). Не больше 64×64 клеток."); }
            if (t == Tool.Scout) ShowToast("Укажите точку назначения разведки на карте.");
            if (t == Tool.Place) ShowToast("Выберите место для постройки. Esc - отмена.");
        }

        public void EndTool()
        {
            Tool = Tool.None; PlaceRecipe = null; Painting = false;
            Zone.Clear(); View.ZoneDirty = true; View.ShowBrush = false; View.GhostRecipe = null;
        }

        void UpdateToolVisuals()
        {
            View.ShowBrush = Tool == Tool.Zone && HoverValid;
            View.BrushCell = Hover; View.BrushRadius = 3f;
            if (Tool == Tool.Place && PlaceRecipe != null && HoverValid)
            {
                View.GhostRecipe = PlaceRecipe; View.GhostCell = new Vector2(Mathf.Floor(Hover.x) + 0.5f, Mathf.Floor(Hover.y) + 0.5f);
                View.GhostValid = Sim.PlacementProblem(Hover) == null;
            }
            else View.GhostRecipe = null;
        }

        public void ZoneBounds(out int w, out int h)
        {
            int minx = int.MaxValue, maxx = -1, miny = int.MaxValue, maxy = -1;
            foreach (int c in Zone)
            {
                int x = c % Sim.Map.N, y = c / Sim.Map.N;
                if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y;
            }
            if (maxx < 0) { w = 0; h = 0; return; }
            w = maxx - minx + 1; h = maxy - miny + 1;
        }

        public void Paint(Vector2 center, bool erase)
        {
            int N = Sim.Map.N, r = 3, cx = (int)center.x, cy = (int)center.y;
            var add = new List<int>();
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (!Sim.Map.In(x, y) || (x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r + 1) continue;
                    int i = y * N + x;
                    if (erase) { if (Zone.Remove(i)) View.ZoneDirty = true; continue; }
                    if (!Sim.Map.Explored[i] || Zone.Contains(i)) continue;
                    // проверка 64x64 (габариты по уже закрашенному + новая клетка)
                    int w, h; ZoneBoundsWith(x, y, out w, out h);
                    if (w > GameConfig.MaxZoneCells || h > GameConfig.MaxZoneCells) continue;
                    Zone.Add(i); View.ZoneDirty = true;
                }
        }

        void ZoneBoundsWith(int nx, int ny, out int w, out int h)
        {
            int minx = nx, maxx = nx, miny = ny, maxy = ny;
            foreach (int c in Zone)
            {
                int x = c % Sim.Map.N, y = c / Sim.Map.N;
                if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y;
            }
            w = maxx - minx + 1; h = maxy - miny + 1;
        }

        public void NearCamp(){
            Zone.Clear();
            int n=Sim.Map.N;
            for(int i=0;i<Sim.Map.Explored.Length;i++)
                if(Sim.Map.InCampZone(new Vector2(i%n+.5f,i/n+.5f))) Zone.Add(i);
            View.ZoneDirty=true;
        }
        public void ConfirmZone()
        {
            string err; var t = Sim.CreateGather(new HashSet<int>(Zone), out err);
            if (t == null) { ShowToast(err); return; }
            ShowToast(Sim.SeasonalSupplies?"Жители вернутся за ягодами, кореньями и ветками по мере надобности.":"Зона сбора задана. Жители сами выберут, кто и когда возьмётся за работу.");
            EndTool();
        }

        public void OpenScout(Vector2 dest)
        {
            ScoutDest = dest; ScoutErr = null;
            float rt, prov;
            Sim.PreviewScout(dest, ScoutPath, out rt, out prov, out ScoutErr);
            ScoutRound = rt; ScoutProv = prov;
            Overlay = Overlay.ScoutConfirm;
        }

        public void ConfirmScout()
        {
            string err; var t = Sim.CreateScout(ScoutDest, out err);
            if (t == null) { ShowToast(err); return; }
            Overlay = Overlay.None; EndTool();
            ShowToast("Разведка задана. Исполнителя выберут жители.");
        }

        public void ConfirmHunt()
        {
            string err; var t = Sim.CreateHunt(HuntHerd, out err);
            if (t == null) { ShowToast(err); return; }
            Overlay = Overlay.None; EndTool();
            ShowToast("Охота задана. Охотников выберут жители.");
        }

        // ---------- Клик по миру ----------
        public void WorldClick(Vector2 screen, bool shift)
        {
            if (Sim == null) return;
            Vector2 cell; bool hit = Raycast(screen, out cell);
            switch (Tool)
            {
                case Tool.Zone: if (hit) { Painting = true; Erasing = shift; Paint(cell, shift); } return;
                case Tool.Scout: if (hit) OpenScout(cell); return;
                case Tool.Place:
                    if (!hit) return;
                    string err = Sim.TryPlace(PlaceRecipe, cell);
                    if (err != null) { ShowToast(err); return; }
                    ShowToast("Постройка заложена. Жители сами возьмутся за работу.");
                    EndTool();
                    return;
                case Tool.Hunt:
                    if (!hit) return;
                    foreach (var h in Sim.Map.Herds)
                        if (h.Confirmed && h.Count > 0 && Vector2.Distance(h.Center, cell) <= h.Radius) { HuntHerd = h; Overlay = Overlay.HuntConfirm; return; }
                    ShowToast("Здесь нет разведанного ареала. Выберите отмеченный контур.");
                    return;
            }
            Select(screen, hit ? cell : Vector2.zero, hit);
        }

        void Select(Vector2 screen, Vector2 cell, bool hit)
        {
            SelSettler = null; SelBuilding = null; SelObject = null; SelObjectInfo = null;
            float best = 28f;
            foreach (var s in Sim.Settlers)
            {
                if (!s.Alive || (s.Housed && s.State==SState.Sleeping)) continue;
                var sp = ToScreen(View.VisibleWorld(s) + Vector3.up * (s.State==SState.Sleeping?.35f:Sim.IsChild(s)?1f:1.55f));
                if (sp == null) continue;
                float d = Vector2.Distance(sp.Value, screen);
                if (d < best) { best = d; SelSettler = s; }
            }
            if (SelSettler != null) return;
            best = 30f;
            foreach (var b in Sim.Camp.Buildings)
            {
                var sp = ToScreen(Sim.Map.ToWorld(b.Pos) + Vector3.up * 1f);
                if (sp == null) continue;
                float d = Vector2.Distance(sp.Value, screen);
                if (d < best) { best = d; SelBuilding = b; }
            }
            if (SelBuilding != null) return;
            best = 24f;
            foreach (var o in Sim.Map.Objects)
            {
                if (o.Depleted || Sim.HiddenGrass(o) || Sim.Map.Flooded(Sim.Map.Cell(o.Pos)) || !Sim.Map.IsExplored(o.Pos)) continue;
                var sp = ToScreen(Sim.Map.ToWorld(o.Pos) + Vector3.up * 0.5f);
                if (sp == null) continue;
                float d = Vector2.Distance(sp.Value, screen);
                if (d < best) { best = d; SelObject = o; }
            }
            if (SelObject != null) DescribeObject(SelObject);
        }

        void DescribeObject(MapObject o)
        {
            var p = new PathInfo();
            string route = Sim.Map.CutOff(o.Pos) ? WorldMap.NoRoute : "маршрут не найден";
            if (Sim.Map.FindPath(Sim.Camp.Pos, o.Pos, p))
                route = Mathf.RoundToInt(Sim.Map.DistKm(Sim.Camp.Pos, o.Pos) * 1000f) + " м от лагеря, путь в одну сторону ≈ " + Mathf.RoundToInt(p.Minutes) + " мин" + (p.Detour != null ? ". " + p.Detour : "");
            string name = Loc.Obj(o.Kind, Sim.Setup.Biome, Sim.Recognized(o.Kind));
            string extra = "";
            if (o.Kind == ObjKind.Cave) extra = o.DangerKnown ? (o.CaveDanger ? "\nОпасность: в пещере опасные животные." : "\nОпасных следов не видно.") : "\nОпасность не изучена.";
            else if (!Sim.Recognized(o.Kind)) extra = "\nРастение не распознано: " + Sim.RootContacts + " из 3 контактов.";
            else if (o.Kind != ObjKind.Log && o.Kind != ObjKind.BerryBush && o.Kind != ObjKind.RootPlant) extra = "\nВ группе: " + o.Units.ToString("0") + " ед.";
            SelObjectInfo = name + "\n" + route + extra;
        }
    }
}
