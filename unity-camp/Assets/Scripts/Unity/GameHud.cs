using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DalnyRubezh
{
    /// <summary>
    /// Интерфейс этапа I на IMGUI. Ввод читается только через события OnGUI (работает и с Input Manager, и с Input System).
    /// Компоновка - вручную (без GUILayout), чтобы не ловить ошибки Layout/Repaint при смене состояния.
    /// Нижняя панель: Лагерь - Инструменты - Ресурсы - Разведка - Охота. Сверху: сезонный модуль. Слева сверху: активные задачи.
    /// Новые пункты будущих этапов добавляются в BottomItems / правую панель; сейчас будущих вкладок нет.
    /// </summary>
    public partial class GameHud : MonoBehaviour
    {
        GameController c;
        Font interfaceFont;
        readonly Texture2D[] emblems=new Texture2D[5];
        GUIStyle commandLabel, lbl, small, tiny, bold, title, warn, info, good, btn, btnSm, ctr, seasonOn, seasonOff, dim;
        Texture2D white, circle;
        float scale = 1f, W = 1600f; const float H = 900f;
        // Limit only the side panels. Map markers and input use the entire viewport.
        float HudInset => Mathf.Max(0,(W-2000f)*.5f);
        Vector2 mouseV;
        readonly List<Rect> blocks = new List<Rect>();
        readonly Dictionary<string, float> panelH = new Dictionary<string, float>();
        float cy;
        enum Menu { None, Camp, Tools, Hunt }
        Menu menu;
        Vector2 scrollJ,scrollTasks;
        GUIStyle overTerrain,terrainGood,terrainWarn; int journalTab;
        Texture2D valley; int setBiome = 0, setSeason = 0, setHemi = 0, setPop = 11, setKids = 1; internal string setSeed = "17";
        Texture2D miniTex; Color32[] miniPix; float miniT;
        float beaconT;

        static readonly Color Cream = new Color(0.93f, 0.90f, 0.82f), Dim = new Color(0.84f, 0.81f, 0.73f), Ochre = new Color(0.90f, 0.70f, 0.28f),
            Red = new Color(0.96f, 0.46f, 0.38f), Green = new Color(0.60f, 0.86f, 0.50f), Blue = new Color(0.62f, 0.80f, 0.96f);

        void Awake() { c = GetComponent<GameController>(); }

        // ================= Стили и помощники =================
        GUIStyle Mk(int size, Color col, FontStyle fs = FontStyle.Normal, TextAnchor an = TextAnchor.UpperLeft)
        {
            var s = new GUIStyle(GUI.skin.label) { padding=new RectOffset(0,0,0,0), fontSize = size, wordWrap = true, fontStyle = fs, alignment = an, richText = false };
            if(interfaceFont)s.font=interfaceFont;
            s.normal.textColor = col; return s;
        }

        // Fixed controls keep their padding, long labels wrap before shrinking.
        void FitLabel(Rect rect,string text,GUIStyle style)
        {
            if(string.IsNullOrEmpty(text))return;
            if(Event.current.type!=EventType.Repaint){GUI.Label(rect,text,style);return;}
            var content=new GUIContent(text);
            var fitted=style;
            while(fitted.fontSize>11 && (fitted.CalcHeight(content,rect.width)>rect.height+.5f ||
                  (!fitted.wordWrap && fitted.CalcSize(content).x>rect.width))){
                if(fitted==style)fitted=new GUIStyle(style);
                fitted.fontSize--;
            }
            GUI.Label(rect,content,fitted);
        }

        void Init()
        {
            if (lbl != null) return;
            interfaceFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Tahoma","Arial"},16);
            for(int i=0;i<5;i++)emblems[i]=Resources.Load<Texture2D>("Emblem"+i);
            white = Texture2D.whiteTexture;
            overTerrain=Mk(15,Cream,FontStyle.Bold);terrainGood=Mk(15,Green,FontStyle.Bold);terrainWarn=Mk(15,Red,FontStyle.Bold);
            circle = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16)); circle.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(16f - d))); }
            circle.Apply();
            commandLabel=Mk(15,Cream,FontStyle.Bold,TextAnchor.MiddleCenter);
            lbl = Mk(14, Cream); small = Mk(13, Dim); tiny = Mk(12, Dim); bold = Mk(14, Cream, FontStyle.Bold);
            title = Mk(16, Ochre, FontStyle.Bold); warn = Mk(12, Red); info = Mk(12, Blue); good = Mk(12, Green);
            ctr = Mk(14, Cream, FontStyle.Normal, TextAnchor.MiddleCenter);
            seasonOn = Mk(12, Ochre, FontStyle.Bold, TextAnchor.MiddleCenter); seasonOff = Mk(12, new Color(0.5f, 0.48f, 0.42f), FontStyle.Normal, TextAnchor.MiddleCenter);
            dim = Mk(12, Dim);
            btn = new GUIStyle(GUI.skin.button) { fontSize = 14, wordWrap = true };
            btn.normal.textColor = Cream; btn.hover.textColor = Color.white; btn.active.textColor = Ochre;
            btnSm = new GUIStyle(btn) { fontSize = 12 };
        }

        void Fill(Rect r, Color col) { var o = GUI.color; GUI.color = col; GUI.DrawTexture(r, white); GUI.color = o; }
        void Panel(Rect r)
        {
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.35f, 0.28f, 0.16f, 0.9f));
            Fill(r, new Color(0.10f, 0.09f, 0.07f, 0.92f));
        }
        void Block(Rect r) { blocks.Add(r); }
        bool Blocked(Vector2 p) { foreach (var r in blocks) if (r.Contains(p)) return true; return false; }

        bool Btn(Rect r, string text, bool on = true, GUIStyle st = null, Color? tint = null)
        {
            bool old = GUI.enabled; var oc = GUI.backgroundColor;
            GUI.enabled = on; if (tint.HasValue) GUI.backgroundColor = tint.Value;
            bool hot=r.Contains(mouseV)&&on;
            Color bg=tint.HasValue ? new Color(.44f,.29f,.12f) : new Color(.18f,.21f,.19f);
            Fill(r, hot?Ochre:(tint.HasValue?new Color(.76f,.56f,.27f):new Color(.36f,.38f,.32f)));
            Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),hot?Color.Lerp(bg,Ochre,.22f):bg);
            bool res = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if(text!="")FitLabel(new Rect(r.x+3,r.y,r.width-6,r.height),text,Mk(st==btnSm?12:14,on?Cream:Dim, tint.HasValue?FontStyle.Bold:FontStyle.Normal,TextAnchor.MiddleCenter));
            GUI.enabled = old; GUI.backgroundColor = oc;
            return res && on;
        }

        int Grid(Rect area, int sel, string[] items, int cols)
        {
            int rows = (items.Length + cols - 1) / cols; float gap = 4f;
            float bw = (area.width - gap * (cols - 1)) / cols, bh = (area.height - gap * (rows - 1)) / rows;
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rect(area.x + (i % cols) * (bw + gap), area.y + (i / cols) * (bh + gap), bw, bh);
                if (Btn(r, items[i], true, btn, i == sel ? Ochre : (Color?)null)) sel = i;
            }
            return sel;
        }

        float Txt(float x, float w, string text, GUIStyle st)
        {
            if(inkShadow){
                if(st==good)st=terrainGood;
                else if(st==warn)st=terrainWarn;
                else if(st!=title && st!=commandLabel)st=overTerrain;
            }
            float h = Mathf.Ceil(st.CalcHeight(new GUIContent(text), w))+3;
            if(inkShadow){
                var old=st.normal.textColor;
                st.normal.textColor=Color.black;
                FitLabel(new Rect(x+1.5f,cy+1.5f,w,h),text,st);
                FitLabel(new Rect(x-1.5f,cy+1.5f,w,h),text,st);
                FitLabel(new Rect(x-1,cy,w,h),text,st);
                FitLabel(new Rect(x+1,cy,w,h),text,st);
                FitLabel(new Rect(x,cy-1,w,h),text,st);
                FitLabel(new Rect(x,cy+1,w,h),text,st);
                st.normal.textColor=st==title?new Color(1,.83f,.43f):st==terrainGood?new Color(.78f,1,.68f):st==terrainWarn?new Color(1,.73f,.52f):Color.white;
                FitLabel(new Rect(x,cy,w,h),text,st);
                st.normal.textColor=old;
                cy+=h; return h;
            }
            FitLabel(new Rect(x, cy, w, h), text, st); cy += h; return h;
        }

        Vector2 ToGui(Vector2 screen) { return new Vector2(screen.x / scale, (Screen.height - screen.y) / scale); }

        bool tabHeld;
        void OnApplicationFocus(bool focused){if(!focused)tabHeld=false;}
        internal void SpeedTab(Event e)
        {
            if(e.keyCode!=KeyCode.Tab)return;
            if(e.type==EventType.KeyUp){tabHeld=false;return;}
            if(e.type!=EventType.KeyDown)return;
            bool repeat=tabHeld;
            tabHeld=true;
            if(c.InMenu || c.Sim==null || c.Overlay!=Overlay.None || atlas ||
                c.Sim.Result!=Outcome.Playing || e.alt || e.control || e.command || e.shift)return;
            e.Use();
            if(repeat)return;
            c.SpeedIdx=(c.SpeedIdx+1)%GameController.Speeds.Length;
            c.Paused=false;
        }

        // ================= OnGUI =================
        void OnGUI()
        {
            if (c == null) return;
            Init();
            Event e = Event.current;
            SpeedTab(e);
            scale = Mathf.Min(Screen.height / H,Screen.width/1200f); W = Screen.width / scale;
            Vector2 raw = e.mousePosition;
            if (e.type == EventType.Repaint || e.type == EventType.MouseMove || e.type == EventType.MouseDown || e.type == EventType.MouseDrag ||
                e.type == EventType.MouseUp || e.type == EventType.ScrollWheel)
                c.MouseScreen = new Vector2(raw.x, Screen.height - raw.y);
            mouseV = testCursor ?? (raw / scale);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            blocks.Clear();
            if (c.InMenu || c.Sim == null) { DrawFront(e); return; }

            if(c.Overlay!=Overlay.None && c.Sim.Result==Outcome.Playing){
                c.Held.Clear();
                if(e.type==EventType.KeyDown && binding<0){
                    if(c.Overlay==Overlay.Skills && (e.keyCode==keys[7]||e.keyCode==KeyCode.Escape)){
                        ToggleTree(); e.Use(); return;
                    }
                    if(e.keyCode==KeyCode.Escape){ OnEscape(); e.Use(); return; }
                }
                DrawOverlay(); return;
            }
            if(e.type==EventType.KeyDown || e.type==EventType.KeyUp) e.keyCode=GameKey(e.keyCode);
            if(e.type==EventType.KeyDown && (e.keyCode==KeyCode.M || (atlas&&e.keyCode==KeyCode.Escape)) && c.Overlay==Overlay.None && c.Sim.Result==Outcome.Playing){ToggleAtlas();e.Use();}
            if(atlas){DrawAtlas(e);return;}
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.K && c.Overlay==Overlay.None && c.Sim.Result==Outcome.Playing){ ToggleTree(); e.Use(); return; }
            DrawWorldLabels();
            DrawSeasonModule();
            DrawNotices();
            hoverRecipe=null; hoverTask=null;
            DrawGoals();

            DrawRightPanel();
            DrawSelection();
            DrawBottomBar();
            DrawToolBanner();
            if(menu==Menu.None) DrawToast();
            if(c.Sim.Result==Outcome.Playing && c.Overlay==Overlay.None){DrawRangeMarkers();DrawHint();DrawHeaderTip();}
            if (c.Sim.Result != Outcome.Playing) DrawResult(); else DrawOverlay();
            HandleInput(e);
        }

        // ================= Меню старта =================
        string fileError="";
        void ResumeCamp(string file){
            try { var g=Chronicle.Read(file); ResetFront(); c.StartGame(g.Setup,g); menu=Menu.None; c.ShowToast("Стоянка восстановлена. Пробел — продолжить."); fileError=""; }
            catch(Exception e){fileError="Не удалось прочитать сохранение.";Debug.LogWarning(e);c.ShowToast(fileError);}
        }
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================= Подписи в мире =================
        void Label3D(Vector3 world, string text, GUIStyle st, float yOff = 0f)
        {
            var sp = c.ToScreen(world); if (sp == null) return;
            var g = ToGui(sp.Value);
            var size = st.CalcSize(new GUIContent(text))+new Vector2(0,3);
            if(g.x<size.x/2+4 || g.x>W-size.x/2-4 || g.y+yOff<size.y/2 || g.y+yOff>H-size.y/2)return;
            Fill(new Rect(g.x-size.x/2f-3,g.y-size.y/2f+yOff,size.x+7,size.y),new Color(.035f,.032f,.02f,.86f)); FitLabel(new Rect(g.x - size.x / 2f, g.y - size.y / 2f + yOff, size.x + 4f, size.y), text, st);
        }

        void DrawWorldLabels()
        {
            var sim = c.Sim; var map = sim.Map;
            Vector3 camFocus = c.FocusPos; float maxD = 600f;
            var selected=c.SelSettler;
            if(selected!=null && selected.Alive){
                float offset=selected.State==SState.Sleeping?1.2f:sim.IsChild(selected)?2.4f:3.3f;
                Label3D(c.View.VisibleWorld(selected)+Vector3.up*offset,selected.Nick,bold);
            }
            int shown = 0;
            foreach (var o in map.Objects)
            {
                if (shown > 60) break;
                if (o.Depleted || map.Flooded(map.Cell(o.Pos)) || !map.IsExplored(o.Pos)) continue;
                var p = map.ToWorld(o.Pos);
                if ((p - camFocus).magnitude > Mathf.Min(maxD, c.Dist * 1.4f)) continue;
                if (o.Kind == ObjKind.RootPlant && !sim.RootRecognized && c.Dist<185f) { Label3D(p + Vector3.up * 1.8f, "?", Mk(18, Cream, FontStyle.Bold)); shown++; }
                else if (o.Kind == ObjKind.Cave)
                {
                    string t = o.DangerKnown ? (o.CaveDanger ? "Пещера (опасно)" : "Пещера") : "Пещера (?)";
                    Label3D(p + Vector3.up * 6f, t, o.DangerKnown && o.CaveDanger ? warn : small); shown++;
                }
            }
            var pack=sim.Pack;
            if(pack!=null && map.IsExplored(pack.Position)){
                string status=pack.Stage==RaidStage.Approaching?" · к лагерю":pack.Stage==RaidStage.Retreating?" · уходят":
                    pack.Stage==RaidStage.Threatening?" · до потери еды "+Mathf.CeilToInt(15-pack.Pressure%15)+" мин":"";
                Label3D(map.ToWorld(pack.Position)+Vector3.up*4,pack.Name+(pack.Wolves?" × "+pack.Count:"")+status,warn);
            }else if(pack==null && map.CatDen.HasValue && map.IsExplored(map.CatDen.Value))Label3D(map.ToWorld(map.CatDen.Value)+Vector3.up*4,"Смилодон",warn);
            foreach (var t in sim.Tasks)
                if (t.Active && t.Kind == TaskKind.Scout) Label3D(map.ToWorld(t.Dest) + Vector3.up * 4f, "Разведка", info);
        }

        // ================= Сезонный модуль =================
        void DrawSeasonModule()
        {
            var sim = c.Sim; var cal = sim.Cal;
            var r = new Rect(W / 2f - 304f, 6f, 608f, 52f); Panel(r); Block(r);
            DrawHeaderSides(r);
            var seasons = sim.Clim.SeasonList();
            float sw = (r.width - 16f) / seasons.Length;
            for (int i = 0; i < seasons.Length; i++)
                FitLabel(new Rect(r.x + 8f + i * sw, r.y + 1f, sw, 17f), Loc.SeasonShort(seasons[i], sim.Setup.Biome), seasons[i] == cal.BaseSeason ? seasonOn : seasonOff);
            bool night = cal.IsNight;
            var ic = new Rect(r.x + r.width / 2f - 194f, r.y + 24f, 20f, 20f);
            var oc = GUI.color;
            GUI.color = night ? new Color(0.85f, 0.88f, 0.95f) : new Color(1f, 0.82f, 0.30f); GUI.DrawTexture(ic, circle);
            if (night) { GUI.color = new Color(0.10f, 0.09f, 0.07f); GUI.DrawTexture(new Rect(ic.x + 6f, ic.y - 2f, 18f, 18f), circle); }
            GUI.color = oc;
            FitLabel(new Rect(ic.xMax + 8f, r.y + 23f, 265f, 25f), cal.TimeText() + " · " + cal.DateText(), Mk(14, Cream, FontStyle.Bold));
            string wx = Loc.WeatherName(sim.Weather, sim.Setup.Biome) + (sim.Heatwave ? " · жара" : "");
            FitLabel(new Rect(r.x + 10f, r.y + 17f, 96f, 18f), wx, small);
            if (c.Paused || sim.WaterStatus!=null)
                FitLabel(new Rect(r.x+10f,r.y+33f,103,18f),sim.WaterStatus??"ПАУЗА",Mk(12,sim.WaterStatus==null?Red:Ochre,FontStyle.Bold));
            float bx = r.xMax - 192f;
            if (Btn(new Rect(bx, r.y + 22f, 34f, 24f), "II", true, btnSm, c.Paused ? Ochre : (Color?)null)) c.Paused = !c.Paused;
            for (int i = 0; i < 4; i++)
                if (Btn(new Rect(bx + 38f + i * 38f, r.y + 22f, 36f, 24f), "×" + GameController.Speeds[i], true, btnSm, (!c.Paused && c.SpeedIdx == i) ? Ochre : (Color?)null))
                { c.SpeedIdx = i; c.Paused = false; }
        }

        void DrawNotices()
        {
            var sim = c.Sim; float y = 64f, w = Mathf.Min(560f,W-728f);
            for (int i = sim.Notices.Count - 1; i >= 0 && y < 64f + 6 * 34f; i--)
            {
                var n = sim.Notices[i]; if((sim.Map.WaterKnown&&n.Text.StartsWith("Источник воды неизвестен"))||(sim.FoodDays>=1&&n.Text.StartsWith("Пищи хватит")))continue;
                var style=n.Bad ? warn : lbl;
                float width=w-(n.HasFocus?104:20);
                float height=Mathf.Max(32,Mathf.Ceil(style.CalcHeight(new GUIContent(n.Text),width))+14);
                var r = new Rect(W / 2f - w / 2f, y, w, height);
                float a = Mathf.Clamp01((GameConfig.NoticeSeconds - n.Age) / 2f);
                var oc = GUI.color; GUI.color = new Color(1, 1, 1, a);
                Fill(r, n.Bad ? new Color(0.28f, 0.10f, 0.08f, 0.92f) : new Color(0.14f, 0.12f, 0.08f, 0.92f));
                FitLabel(new Rect(r.x + 8f, r.y + 6f, width, height-10), n.Text, style);
                if (n.HasFocus && Btn(new Rect(r.xMax - 84f, r.y + 3f, 78f, 24f), "Показать", true, btnSm)) c.FocusOn(n.Focus);
                GUI.color = oc; Block(r); y += height+4;
            }
        }

        // ================= Задачи =================
        // ================= Правая панель =================
        void UpdateMini()
        {
            var sim = c.Sim; var map = sim.Map; const int M = 100; int N = sim.Map.N, k = N / M;
            if (miniTex == null)
            { miniTex = new Texture2D(M, M, TextureFormat.RGBA32, false); miniTex.filterMode = FilterMode.Point; miniPix = new Color32[M * M]; }
            for (int y = 0; y < M; y++)
                for (int x = 0; x < M; x++)
                {
                    int cx = x * k + k / 2, cyy = y * k + k / 2;
                    Color32 col;
                    if (!map.Explored[cyy * N + cx]) col = map.T[cyy*N+cx]==TerrainType.Water ? new Color32(24,56,72,255):(Color32)((Color)palette[(int)map.Belt[cyy*N+cx]]*.39f);
                    else switch (map.T[cyy * N + cx])
                        {
                            case TerrainType.Water: col = new Color32(40, 80, 110, 255); break;
                            case TerrainType.Chasm: col = new Color32(15, 12, 10, 255); break;
                            case TerrainType.Steep: col = new Color32(120, 116, 108, 255); break;
                            case TerrainType.Rough: col = new Color32(130, 112, 84, 255); break;
                            case TerrainType.ForestHills: col = new Color32(70, 100, 60, 255); break;
                            default: col = new Color32(120, 140, 85, 255); break;
                        }
                    if(map.Flooded(cyy*N+cx))col=new Color32(53,187,209,255);
                    col.a=255;miniPix[y * M + x] = col;
                }
            Action<Vector2, int, Color32> dot = (p, rad, col) =>
            {
                int px = (int)(p.x / k), py = (int)(p.y / k);
                for (int dy = -rad; dy <= rad; dy++) for (int dx = -rad; dx <= rad; dx++)
                    { int xx = px + dx, yy = py + dy; if (xx >= 0 && yy >= 0 && xx < M && yy < M) miniPix[yy * M + xx] = col; }
            };
            foreach (var o in map.Objects) if (o.Kind == ObjKind.Cave && map.IsExplored(o.Pos)) dot(o.Pos, 1, new Color32(150, 70, 50, 255));
            foreach (var h in map.Herds) if (h.Confirmed && h.Count > 0) dot(h.Center, 1, new Color32(230, 190, 80, 255));
            foreach (var b in sim.Camp.Buildings) dot(b.Pos, 1, new Color32(240, 150, 60, 255));
            dot(sim.Camp.Pos, 1, new Color32(255, 255, 255, 255));
            foreach (var s in sim.Settlers) if (s.Alive) dot(c.View.VisibleCell(s), 0, new Color32(255, 235, 90, 255));
            if(sim.Pack!=null && map.IsExplored(sim.Pack.Position))dot(sim.Pack.Position,1,new Color32(246,55,42,255));
            miniTex.SetPixels32(miniPix); miniTex.Apply();
        }

        bool showCommunity;
        void DrawRightPanel()
        {
            var sim = c.Sim; float w = 288f, x = W - HudInset - w - 10f, y = 72f;
            var mr = new Rect(W-HudInset-182,y,164,164);
            miniT -= Time.unscaledDeltaTime;
            if (miniTex == null || miniT <= 0f) { UpdateMini(); miniT = 0.5f; }
            Panel(new Rect(mr.x - 4f, mr.y - 4f, mr.width + 8f, mr.height + 8f)); Block(new Rect(mr.x - 4f, mr.y - 4f, mr.width + 8f, mr.height + 8f));
            GUI.DrawTexture(mr, miniTex);
            Block(new Rect(mr.x-41,y,36,28));
            if(Btn(new Rect(mr.x-41,y,36,28),KeyLabel(6),c.Overlay==Overlay.None&&sim.Result==Outcome.Playing,btn,Ochre))ToggleAtlas();
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && mr.Contains(mouseV))
            {
                var cell = new Vector2((mouseV.x - mr.x) / mr.width * sim.Map.N, (1f - (mouseV.y - mr.y) / mr.height) * sim.Map.N);
                c.FocusOn(cell); e.Use();
            }
            y = mr.yMax + 10f;
            float ix=x+6, iw=w-12; cy=y+6;
            inkShadow=true;
            var toggle=new Rect(mr.x,cy,mr.width,26);
            Block(toggle);
            if(GUI.Button(toggle,GUIContent.none,GUIStyle.none))showCommunity=!showCommunity;
            Txt(mr.x,mr.width,showCommunity?"Община   −":"Община   +",title);
            cy=toggle.yMax;
            if(!showCommunity){
                Txt(mr.x,mr.width,"Пища на "+sim.FoodDays.ToString("0.0")+" дн.",sim.FoodDays<1.5f?terrainWarn:small);
                if(!sim.Map.WaterKnown)Txt(mr.x,mr.width,"Нужна разведка воды",terrainWarn);
                if(sim.Campfire!=null)Txt(mr.x,mr.width,sim.Campfire.Lit?"Костёр горит":"Костёр не горит",small);
                inkShadow=false;
                return;
            }
            Txt(ix, iw, (sim.Map.CatDen.HasValue?"Южноамериканское редколесье":sim.Clim.RegionName()) + " · " + Loc.BiomeName(sim.Setup.Biome), bold);
            Txt(ix, iw, KeyLabel(6)+" · Атлас   /   "+(sim.Setup.Southern ? "Южное" : "Северное") + " полушарие · код " + sim.Setup.Seed, tiny);
            cy += 4f;
            int alive = sim.Alive, kids = sim.AliveChildren;
            Txt(ix, iw, "Община: " + alive + " (дети: " + kids + ", погибло: " + sim.Deaths + ")", lbl);
            float days = sim.FoodDays;
            Txt(ix, iw, "Пища: " + sim.Camp.Food.Total.ToString("0.#") + " порц. — хватит на " + days.ToString("0.0") + " дн.", days < 1.5f ? warn : lbl);
            Txt(ix, iw, "Рацион в сутки: " + sim.DailyRation.ToString("0") + " · резерв к испытанию: " + sim.Reserve.ToString("0") + " · ориентир добычи на 22 дня: " + GameSim.FoodTargetWithLoss(alive).ToString("0"), tiny);
            Txt(ix, iw, sim.WaterCapacity>0 ? $"Вода в лагере — {sim.StoredWater}/{sim.WaterCapacity} порц. · "+(sim.Map.WaterKnown?"берег разведан":"нужна разведка") : sim.Map.WaterKnown ? "Вода: источник известен, жители ходят к нему сами" : "Вода: источник не найден — нужна разведка", sim.Map.WaterKnown ? good : warn);
            string tc = sim.Temp == TempClass.Cold ? "холодно" : sim.Temp == TempClass.Hot ? "жарко" : "умеренно";
            if(sim.SeasonalSupplies)Txt(ix,iw,"Климат — "+tc+" · урожай ягод ×"+sim.SeasonGatherMult.ToString("0.00")+" · скорость сбора ×"+sim.WeatherGatherMult.ToString("0.00"),tiny);
            else Txt(ix, iw, "Климат сейчас: " + tc + " · сбор растительной пищи ×" + (sim.SeasonGatherMult * sim.WeatherGatherMult).ToString("0.00"), tiny);
            var fire = sim.Campfire;
            if(fire!=null && sim.SeasonalSupplies){
                float fuelDays=sim.AvailableFuel/sim.DailyFuel;
                Txt(ix,iw,(fire.Lit?"Костёр горит":"Костёр не горит")+" · в очаге "+fire.Fuel.ToString("0.0")+" · всего на ≈ "+fuelDays.ToString("0.0")+" дн.",fuelDays<2?warn:small);
            }
            else if (fire != null) Txt(ix, iw, "Костёр: топлива " + fire.Fuel.ToString("0.0") + (fire.Lit ? " (горит)" : " (не горит)"), small);
            cy += 4f;

            inkShadow=false;
        }

        // ================= Нижняя панель =================
        static readonly string[] commandNames={"Лагерь","Инструменты","Ресурсы","Разведка","Охота"};
        const float commandStep=70,commandTop=H-77;
        Rect CommandRect(int i)=>new Rect(W*.5f+(i-2)*commandStep-32,commandTop,64,69);

        void DrawBottomBar()
        {
            for(int i=0;i<commandNames.Length;i++){
                var r=CommandRect(i);
                Block(r);
                bool active=(i==0 && menu==Menu.Camp)||(i==1 && menu==Menu.Tools)||
                    (i==2 && c.Tool==Tool.Zone)||(i==3 && c.Tool==Tool.Scout)||
                    (i==4 && (menu==Menu.Hunt || c.Tool==Tool.Hunt));
                bool hot=r.Contains(mouseV);
                float side=hot?54:active?50:46;
                float mid=r.y+(hot?24:active?28:34);
                var icon=new Rect(r.center.x-side/2,mid-side/2,side,side);
                if(Event.current.type==EventType.Repaint){
                    var old=GUI.color;
                    GUI.color=new Color(0,0,0,.74f);
                    for(int j=0;j<4;j++){
                        var shade=icon;
                        shade.x+=j%2==0?-1.5f:1.5f;
                        shade.y+=j<2?-1:2.5f;
                        GUI.DrawTexture(shade,emblems[i],ScaleMode.ScaleToFit);
                    }
                    GUI.color=old;
                    GUI.DrawTexture(icon,emblems[i],ScaleMode.ScaleToFit);
                    if(hot){
                        float saved=cy;
                        cy=H-26;inkShadow=true;
                        Txt(r.center.x-85,170,commandNames[i],commandLabel);
                        cy=saved;inkShadow=false;
                    }else if(active)Diamond(r.center.x,H-15,5);
                }
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))OnBottom(i);
            }
            if(menu==Menu.Camp || menu==Menu.Tools)DrawRecipes(menu==Menu.Camp);
            else if(menu==Menu.Hunt)DrawHuntList(CommandRect(4).center.x,commandTop);
        }

        void OnBottom(int i)
        {
            var sim = c.Sim;
            if (i == 0) { menu = menu == Menu.Camp ? Menu.None : Menu.Camp; c.EndTool(); }
            else if (i == 1) { menu = menu == Menu.Tools ? Menu.None : Menu.Tools; c.EndTool(); }
            else if (i == 2) { menu = Menu.None; if (c.Tool == Tool.Zone) c.EndTool(); else { c.EndTool(); c.BeginTool(Tool.Zone); } }
            else if (i == 3) { menu = Menu.None; if (c.Tool == Tool.Scout) c.EndTool(); else { c.EndTool(); c.BeginTool(Tool.Scout); } }
            else { menu = menu == Menu.Hunt ? Menu.None : Menu.Hunt; c.EndTool(); }
        }

        static readonly Recipe[] structures={Recipe.Shelter,Recipe.Campfire,Recipe.Waterskin,Recipe.Bowl,Recipe.ShamanHut};
        static readonly string[] structureNames={"Укрытие","Костёр","Бурдюк","Чаша","Хижина"};
        const float recipeWidth=86,recipeHeight=68;
        Rect RecipeRect(int index,int count)=>new Rect((W-count*recipeWidth)*.5f+index*recipeWidth,
            commandTop-10-recipeHeight,recipeWidth,recipeHeight);

        void DrawRecipes(bool camp)
        {
            var list=camp?structures:GameSim.Tools;
            var sim=c.Sim;
            var bar=RecipeRect(0,list.Length);
            bar.width*=list.Length;
            Block(bar);
            Fill(bar,new Color(.075f,.069f,.05f,.89f));
            Fill(new Rect(bar.x,bar.y,bar.width,1),new Color(.77f,.6f,.31f,.7f));
            for(int i=0;i<list.Length;i++){
                var r=list[i];
                var cell=RecipeRect(i,list.Length);
                bool hot=cell.Contains(mouseV);
                bool ready=r.Buildable && sim.Missing(r).Count==0;
                if(hot){
                    hoverRecipe=r;hintAnchor=cell;
                    Fill(cell,new Color(.85f,.57f,.22f,.17f));
                    Fill(new Rect(cell.x,cell.yMax-2,cell.width,2),Ochre);
                }
                if(i>0)Fill(new Rect(cell.x,cell.y+14,1,cell.height-28),new Color(.82f,.67f,.39f,.25f));
                var old=GUI.color;
                if(!r.Buildable && !hot)GUI.color=new Color(.68f,.64f,.56f,.74f);
                float size=hot?41:36;
                GUI.DrawTexture(new Rect(cell.center.x-size/2,cell.y+23-size/2,size,size),RecipeIcon(r),ScaleMode.ScaleToFit);
                GUI.color=old;
                FitLabel(new Rect(cell.x+2,cell.y+44,cell.width-4,20),camp?structureNames[i]:r.Name,
                    Mk(13,hot?Ochre:ready?Cream:Dim,FontStyle.Bold,TextAnchor.MiddleCenter));
                if(ready)Fill(new Rect(cell.center.x-12,cell.yMax-4,24,2),Green);
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none))OnRecipe(r,ready);
            }
        }

        readonly Dictionary<string,Texture2D> recipeIcons=new Dictionary<string,Texture2D>();
        internal Texture2D RecipeIcon(Recipe recipe){
            if(!recipeIcons.TryGetValue(recipe.Id,out var icon))
                recipeIcons[recipe.Id]=icon=Resources.Load<Texture2D>("Recipe-"+recipe.Id);
            return icon;
        }

        void OnRecipe(Recipe r, bool ready)
        {
            menu = Menu.None;
            if(ready && Array.IndexOf(GameSim.Craftables,r)>=0){c.Sim.OrderTool(r);return;}
            if (ready) { c.BeginTool(Tool.Place, r); return; }
            c.ReqRecipe = r; c.InfoTitle = null; c.Overlay = Overlay.Requirements;
        }

        void DrawHuntList(float x, float barY)
        {
            var sim = c.Sim; var herds = new List<HerdArea>();
            foreach (var h in sim.Map.Herds) if (h.Confirmed && h.Count > 0) herds.Add(h);
            float rowH = 40f, w = 360f; int n = Mathf.Max(1, herds.Count)+1;
            float hh = n * rowH + 8f; var area = new Rect(x - w*.5f, barY - 14f - hh, w, hh); Panel(area); Block(area);
            Vector2 shore;bool known=sim.Map.NearestKnownShore(sim.Camp.Pos,out shore);
            string fishingLabel=sim.WinterFishing?"Зимняя рыбалка   ·   1 ч":sim.AdaptiveFishing?"Рыбалка   ·   1 ч 30 мин":"Ловить рыбу у берега   ·   2 ч";
            if(Btn(new Rect(area.x+4,area.yMax-rowH-4,w-8,rowH-2),sim.Fishing?"Завершить рыбалку":known?fishingLabel:"Рыбалка   ·   разведайте берег",known||sim.Fishing)){
                sim.ToggleFish();menu=Menu.None;
                string message=sim.AdaptiveFishing?$"До трёх рыбаков. Улов — {sim.FishPortions} порц. При запасе на 2,5 дня ловля приостановится.":
                    sim.WinterFishing?"До двух рыбаков. Удачный улов даёт 8 порций.":"Рыбалка начнётся, когда освободится взрослый.";
                c.ShowToast(sim.Fishing?message:"Новых выходов на рыбалку не будет.");
            }
            if (herds.Count == 0)
            {
                var rr = new Rect(area.x + 4f, area.y + 4f, w - 8f, rowH - 2f);
                if (Btn(rr, "Нет разведанных ареалов — отправьте разведку", true, btnSm))
                { menu = Menu.None; c.ReqRecipe = null; c.InfoTitle = "Охота недоступна"; c.InfoText = "Сначала разведайте угодья."; c.Overlay = Overlay.Requirements; }
                return;
            }
            for (int i = 0; i < herds.Count; i++)
            {
                var h = herds[i]; var rr = new Rect(area.x + 4f, area.y + 4f + i * rowH, w - 8f, rowH - 2f);
                int dist = Mathf.RoundToInt(sim.Map.DistKm(sim.Camp.Pos, h.Center) * 1000f);
                string activity=h.Migrating?"В пути":sim.Book.version>=8 && h.Scarce?"Мало животных":h.RangeText();
                if (Btn(rr, Loc.Species(h.Species) + " / " + activity + " · " + dist + " м", true, btnSm)) { c.HuntHerd = h; c.Overlay = Overlay.HuntConfirm; menu = Menu.None; }
            }
        }

        // ================= Выделение =================
        void DrawSelection()
        {
            var sim = c.Sim; float w = 360f, x = HudInset+10f;
            string kind = c.SelSettler != null ? "s" : c.SelBuilding != null ? "b" : c.SelObject != null ? "o" : null;
            if (kind == null) return;
            if(kind=="s"){ResidentCard(c.SelSettler);return;}
            float h; if (!panelH.TryGetValue("sel", out h)) h = 200f;
            var area = new Rect(x, H - h - 16f, w, h); Panel(area); Block(area);
            cy = area.y + 8f; float ix = x + 10f, iw = w - 20f;
            if (kind == "b") DrawBuildingInfo(c.SelBuilding, ix, iw);
            else Txt(ix, iw, c.SelObjectInfo ?? "", lbl);
            panelH["sel"] = cy - area.y + 8f;
        }

        string CarryText(Settler s)
        {
            var sb = new StringBuilder();
            foreach (var kv in s.Carry) sb.Append(c.Sim.MaterialName(kv.Key) + " " + kv.Value.ToString("0") + " ");
            return sb.ToString();
        }

        static string YearWord(int n)
        {
            int a = n % 10, b = n % 100;
            if (b >= 11 && b <= 14) return "лет";
            return a == 1 ? "год" : (a >= 2 && a <= 4) ? "года" : "лет";
        }

        void DrawBuildingInfo(Building b, float x, float w)
        {
            var sim = c.Sim;
            if(sim.Map.CutOff(b.Pos)){Txt(x,w,WorldMap.NoRoute,warn);return;}
            if (b.Kind == BuildingKind.Shelter)
            {
                Txt(x, w, b.Done ? "Временное укрытие" : "Укрытие строится (" + Mathf.RoundToInt(b.Progress * 100f) + "%)", bold);
                if (b.Done) Txt(x, w, "Занято мест: " + b.Occupants.Count + " из " + b.Capacity + ". Заселение автономное.", lbl);
                else
                {
                    Txt(x, w, "Приоритет строительства (не назначает жителей, лишь влияет на их выбор):", tiny);
                    string[] pn = { "0 (пауза)", "Средний", "Высокий" };
                    for (int i = 0; i < 3; i++)
                        if (Btn(new Rect(x + i * 112f, cy, 108f, 22f), pn[i], true, btnSm, b.Priority == i ? Ochre : (Color?)null))
                            foreach (var t in sim.Tasks) if (t.Site == b) sim.SetPriority(t, i);
                    cy += 26f;
                }
            }
            else
            {
                Txt(x, w, b.Done ? "Костёр" : "Костёр закладывается (" + Mathf.RoundToInt(b.Progress * 100f) + "%)", bold);
                if (b.Done) Txt(x, w, "Топлива: " + b.Fuel.ToString("0.0") + " веток · " + (b.Lit ? "горит" : "не горит") + (sim.SeasonalSupplies?". Когда жилья хватает, в ход идут хворост и брёвна. В запасе оставляют 6 связок и 2 бревна.":sim.Book.version>=13?". Когда все обеспечены жильём и кончаются ветки, жители колют брёвна. Два оставляют в запасе.":". Топливо подбрасывают жители, пока есть ветки в запасе."), lbl);
            }
        }

        // ================= Баннер инструмента и подсказки =================
        void DrawToolBanner()
        {
            if (c.Tool == Tool.None) return;
            float w = 690f, h = 80f; var r = new Rect(W / 2f - w / 2f, H - 172f, w, h); Panel(r); Block(r);
            string msg = ""; var sim = c.Sim;
            switch (c.Tool)
            {
                case Tool.Zone:
                    int zw, zh; c.ZoneBounds(out zw, out zh);
                    msg = "Зона сбора: " + c.Zone.Count + " кл., габариты " + zw + "×" + zh + " (макс. 64×64). ЛКМ — добавить, Shift — стереть.";
                    if(Btn(new Rect(r.x+8,r.y+47,162,26),"Вокруг стоянки",true,btnSm)) c.NearCamp();
                    if (Btn(new Rect(r.xMax - 270f, r.y + 47f, 120f, 26f), "Подтвердить", c.Zone.Count > 0, btnSm, Ochre)) c.ConfirmZone();
                    if (Btn(new Rect(r.xMax - 144f, r.y + 47f, 64f, 26f), "Очистить", true, btnSm)) { c.Zone.Clear(); c.View.ZoneDirty = true; }
                    if (Btn(new Rect(r.xMax - 76f, r.y + 47f, 68f, 26f), "Отмена", true, btnSm)) c.EndTool();
                    break;
                case Tool.Scout:
                    msg = "Разведка: щёлкните по точке назначения на карте.";
                    if (Btn(new Rect(r.xMax - 76f, r.y + 47f, 68f, 26f), "Отмена", true, btnSm)) c.EndTool();
                    break;
                case Tool.Hunt:
                    msg = "Охота: выберите значок разведанного стада.";
                    if (Btn(new Rect(r.xMax - 76f, r.y + 47f, 68f, 26f), "Отмена", true, btnSm)) c.EndTool();
                    break;
                case Tool.Place:
                    string prob = c.HoverValid ? sim.PlacementProblem(c.Hover) : "Наведите курсор на карту.";
                    if(c.PlaceRecipe.Kind==BuildingKind.Campfire && sim.Pack!=null && prob==null)
                        prob=Vector2.Distance(c.Hover,sim.Camp.Pos)<=GameSim.FireRadius?"в пределах 40 м, огонь защитит еду.":"далеко от запасов! Для защиты нужно не более 40 м.";
                    msg = sim.RecipeName(c.PlaceRecipe) + ": " + (prob ?? "место подходит, щёлкните для закладки.");
                    if (Btn(new Rect(r.xMax - 76f, r.y + 47f, 68f, 26f), "Отмена", true, btnSm)) c.EndTool();
                    break;
            }
            FitLabel(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 44f), msg, lbl);
        }

        void DrawToast()
        {
            if (string.IsNullOrEmpty(c.Toast)) return;
            if(menu!=Menu.None)return;
            float w=700, h=Mathf.Max(34,Mathf.Ceil(info.CalcHeight(new GUIContent(c.Toast),w-16))+16);
            var r=new Rect(W/2-w/2,H-(c.Tool==Tool.None?103:181)-h,w,h);
            Fill(r, new Color(0.08f, 0.07f, 0.05f, 0.9f)); FitLabel(new Rect(r.x + 8f, r.y + 6f, w - 16f, h-10), c.Toast, info);
        }

        // ================= Окна =================
        void DrawOverlay()
        {
            var sim = c.Sim;
            if (c.Overlay == Overlay.None) return;
            Block(new Rect(0, 0, W, H));
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            switch (c.Overlay)
            {
                case Overlay.Pause: DrawPause(); break;
                case Overlay.Saves: DrawSaves(); break;
                case Overlay.Journal: DrawJournal(); break;
                case Overlay.Settings: DrawSettings(); break;
                case Overlay.Skills: DrawTree(); break;

                case Overlay.Requirements: DrawRequirements(); break;
                case Overlay.ScoutConfirm: DrawScoutConfirm(); break;
                case Overlay.HuntConfirm: DrawHuntConfirm(); break;
            }
        }

        Rect Window(float w, float h, string heading)
        {
            var r = new Rect(W / 2f - w / 2f, H / 2f - h / 2f, w, h); Panel(r);
            FitLabel(new Rect(r.x + 16f, r.y + 10f, w - 155f, 28f), heading, title);
            cy = r.y + 44f; return r;
        }

        void DrawPause()
        {
            var r = Window(340f, 360f, "Пауза");
            float x = r.x + 30f, w = r.width - 60f, y = r.y + 50f;
            if (Btn(new Rect(x, y, w, 36f), "Продолжить")) { c.Overlay = Overlay.None; c.Paused = false; } y += 42f;
            if(Btn(new Rect(x,y,w,36),"Сохранить игру"))OpenSaves(true); y+=42f;
            if(Btn(new Rect(x,y,w,36),"Загрузить игру"))OpenSaves(false); y+=42f;
            if (Btn(new Rect(x, y, w, 36f), "Настройки")) {binding=-1;bindError="";c.Overlay = Overlay.Settings;} y += 42f;
            if (Btn(new Rect(x, y, w, 36f), "Журнал и история жителей")) { c.Overlay = Overlay.Journal; journalTab = 0; } y += 42f;
            if (Btn(new Rect(x, y, w, 36f), "Главное меню")) { ResetFront();c.ToMenu(); } y += 42f;
            if (Btn(new Rect(x, y, w, 36f), "Выход")) Quit();
        }

        void CloseButton(Rect r, Overlay back)
        {
            if (Btn(new Rect(r.xMax - 126f, r.y + 8f, 110f, 28f), back == Overlay.None ? "Закрыть" : "Назад", true, btnSm)) c.Overlay = back;
        }

        void DrawJournal()
        {
            var sim = c.Sim; var r = Window(760f, 640f, "Журнал и история жителей"); CloseButton(r, Overlay.Pause);
            if (Btn(new Rect(r.x + 16f, r.y + 44f, 120f, 26f), "Журнал", true, btnSm, journalTab == 0 ? Ochre : (Color?)null)) journalTab = 0;
            if (Btn(new Rect(r.x + 142f, r.y + 44f, 120f, 26f), "Жители", true, btnSm, journalTab == 1 ? Ochre : (Color?)null)) journalTab = 1;
            var view = new Rect(r.x + 16f, r.y + 78f, r.width - 32f, r.height - 94f);
            var lines = new List<KeyValuePair<string, GUIStyle>>();
            if (journalTab == 0)
                for (int i = sim.Journal.Count - 1; i >= 0; i--)
                { var e = sim.Journal[i]; lines.Add(new KeyValuePair<string, GUIStyle>("День " + e.Day + ", " + e.Time + " — " + e.Text, e.Bad ? warn : lbl)); }
            else
                foreach (var s in sim.Settlers)
                {
                    lines.Add(new KeyValuePair<string, GUIStyle>(s.Nick + (s.Alive ? " · жив" : " · погиб: " + s.DeathCause) + " · " + sim.AgeYears(s) + " " + YearWord(sim.AgeYears(s)), s.Alive ? bold : warn));
                    foreach (var hline in s.History) lines.Add(new KeyValuePair<string, GUIStyle>("   " + hline, small));
                }
            float ch = 4f;
            foreach (var l in lines) ch += l.Value.CalcHeight(new GUIContent(l.Key), view.width - 24f) + 2f;
            scrollJ = GUI.BeginScrollView(view, scrollJ, new Rect(0, 0, view.width - 18f, ch));
            float yy = 2f;
            foreach (var l in lines)
            {
                float hh = l.Value.CalcHeight(new GUIContent(l.Key), view.width - 24f);
                FitLabel(new Rect(4f, yy, view.width - 24f, hh), l.Key, l.Value); yy += hh + 2f;
            }
            GUI.EndScrollView();
        }

        // Grow the card only when a warning or a long localized string wraps.
        void OrderCard(string heading,string detail,string warning="",string action=null,Action accept=null)
        {
            const float width=312,inner=284;
            float Height(string s,GUIStyle style)=>string.IsNullOrEmpty(s)?0:Mathf.Ceil(style.CalcHeight(new GUIContent(s),inner))+5;
            float height=62+Height(heading,title)+Height(detail,lbl)+Height(warning,warn);
            var box=new Rect((W-width)/2,(H-height)/2,width,height);
            Panel(box);Fill(new Rect(box.x,box.y,width,2),Ochre);
            float x=box.x+14;cy=box.y+10;
            Txt(x,inner,heading,title);
            if(!string.IsNullOrEmpty(detail))Txt(x,inner,detail,lbl);
            if(!string.IsNullOrEmpty(warning))Txt(x,inner,warning,warn);
            if(accept!=null && Btn(new Rect(x,box.yMax-40,166,29),action,true,btn,Ochre))accept();
            if(Btn(new Rect(box.xMax-124,box.yMax-40,110,29),accept==null?"Закрыть":"Отмена"))c.Overlay=Overlay.None;
        }

        void DrawRequirements()
        {
            var r=c.ReqRecipe;
            if(r==null){OrderCard(c.InfoTitle??"Требования",c.InfoText);return;}
            if(!r.Buildable){OrderCard(r.Name,r.UnavailableWhy);return;}
            var needs=new List<string>();
            foreach(var it in c.Sim.Materials(r)){
                float have=c.Sim.Camp.Get(it.Item);
                if(have+.001f<it.Qty)needs.Add(c.Sim.MaterialName(it.Item)+"   "+have.ToString("0.#")+" / "+it.Qty);
            }
            if(r.NeedFire && !c.Sim.FireMastered)needs.Add("Огонь   "+c.Sim.Skills[SkillId.Fire].Actions+" / 3 · камни и "+c.Sim.MaterialName(c.Sim.Tinder));
            OrderCard(c.Sim.RecipeName(r),"Не хватает (есть / нужно)",string.Join("\n",needs));
        }

        void DrawScoutConfirm()
        {
            if(c.ScoutErr!=null){OrderCard("Разведка",c.ScoutErr);return;}
            var sim=c.Sim;
            int metres=Mathf.RoundToInt(sim.Map.DistKm(sim.Camp.Pos,c.ScoutDest)*1000);
            string detail=$"{metres} м   ·   туда и обратно ≈ {c.ScoutRound/60f:0.0} ч\nПровизия   {c.ScoutProv:0} порц.";
            OrderCard("Разведка",detail,sim.Camp.Food.Total<c.ScoutProv?"Задача будет ждать провизии.":"","Отправить",c.ConfirmScout);
        }

        void DrawHuntConfirm()
        {
            var sim=c.Sim;var h=c.HuntHerd;
            if(h==null || !h.Confirmed || h.Count==0){OrderCard("Охота","Стадо не найдено. Нужна разведка.");return;}
            string titleText="Охота   ·   "+Loc.Species(h.Species);
            if(h.Migrating){
                OrderCard(titleText,"Стадо в пути. Дождитесь остановки.","","Показать стадо",()=>{c.FocusOn(h.Center);c.Overlay=Overlay.None;});
                return;
            }
            if(sim.Map.CutOff(h.Center)){OrderCard(titleText,WorldMap.NoRoute);return;}
            if(sim.Tasks.Exists(t=>t.Active && t.Kind==TaskKind.Hunt && t.Herd==h)){OrderCard(titleText,"Охота уже назначена.");return;}
            int metres=Mathf.RoundToInt(sim.Map.DistKm(sim.Camp.Pos,h.Center)*1000);
            var smallParty=GameSim.HuntRow(h.Species,1);
            var fullParty=GameSim.HuntRow(h.Species,GameConfig.HuntMaxHunters);
            string risk=smallParty[2]==0?"Риск ранения":"Риск гибели";
            int slot=smallParty[2]==0?1:2;
            string detail=$"{metres} м   ·   до {GameSim.HuntPortionsFor(h.Species):0} порц.\n{risk}   {fullParty[slot]*100:0}–{smallParty[slot]*100:0}%";
            OrderCard(titleText,detail,sim.Book.version>=8 && h.Scarce?"Мало животных. Стадо может исчезнуть.":"","Начать охоту",c.ConfirmHunt);
        }

        void DrawResult()
        {
            var sim = c.Sim; Block(new Rect(0, 0, W, H)); Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            bool win = sim.Result == Outcome.Victory;
            var r = Window(560f, 300f, win ? "Первое испытание пройдено" : "Община не удержалась");
            float x = r.x + 24f, w = r.width - 48f;
            Txt(x, w, sim.ResultText ?? "", lbl); cy += 10f;
            Txt(x, w, "День " + sim.Cal.DayNumber + " · погибло " + sim.Deaths + " · родилось " + sim.Births, small); cy += 14f;
            if(win && Btn(new Rect(x+235,cy,245,38),"Продолжить жизнь общины")){sim.ContinueCamp(); c.Paused=false;}
            if (Btn(new Rect(x, cy, 220f, 38f), "В главное меню", true, btn, Ochre)) c.ToMenu();
        }

        // ================= Ввод =================
        void HandleInput(Event e)
        {
            var sim = c.Sim;
            if (beaconT > 0f) { beaconT -= Time.unscaledDeltaTime; if (beaconT <= 0f) c.View.HasBeacon = false; }
            bool overlay = c.Overlay != Overlay.None || sim.Result != Outcome.Playing;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (overlay || Blocked(mouseV)) break;
                    if (e.button == 0) { c.WorldClick(c.MouseScreen, e.shift); }
                    break;
                case EventType.MouseDrag:
                    if (overlay) break;
                    if (e.button == 0 && c.Tool == Tool.Zone && c.Painting)
                    { Vector2 cell; if (c.Raycast(c.MouseScreen, out cell)) c.Paint(cell, c.Erasing); }
                    else if (e.button == 1 && !Blocked(mouseV)) { c.Yaw += e.delta.x * 0.3f; c.Pitch += e.delta.y * 0.25f; }
                    else if (e.button == 2 && !Blocked(mouseV))
                    {
                        Vector3 fwd = Quaternion.Euler(0, c.Yaw, 0) * Vector3.forward, right = Quaternion.Euler(0, c.Yaw, 0) * Vector3.right;
                        c.FocusPos += (-right * e.delta.x + fwd * e.delta.y) * c.Dist * 0.0022f;
                    }
                    break;
                case EventType.MouseUp:
                    if (e.button == 0) c.Painting = false;
                    break;
                case EventType.ScrollWheel:
                    if (!overlay && !Blocked(mouseV)) c.Dist *= 1f + e.delta.y * 0.08f;
                    break;
                case EventType.KeyUp:
                    c.Held.Remove(e.keyCode);
                    break;
                case EventType.KeyDown:
                    c.Held.Add(e.keyCode);
                    if (e.keyCode == KeyCode.Escape) { OnEscape(); e.Use(); }
                    else if (e.keyCode == KeyCode.Space && !overlay) { c.Paused = !c.Paused; e.Use(); }
                    else if (e.keyCode == KeyCode.Alpha1 && !overlay) { c.SpeedIdx = 0; c.Paused = false; }
                    else if (e.keyCode == KeyCode.Alpha2 && !overlay) { c.SpeedIdx = 1; c.Paused = false; }
                    else if (e.keyCode == KeyCode.Alpha3 && !overlay) { c.SpeedIdx = 2; c.Paused = false; }
                    else if(e.keyCode==KeyCode.Alpha4&&!overlay){c.SpeedIdx=3;c.Paused=false;}
                    else if(e.keyCode==KeyCode.Home&&!overlay)c.FocusOn(c.Sim.Camp.Pos);
                    else if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && c.Tool == Tool.Zone && c.Zone.Count > 0 && !overlay) { c.ConfirmZone(); e.Use(); }
                    break;
            }
        }

        void OnEscape()
        {
            var sim = c.Sim;
            if (sim.Result != Outcome.Playing) return;
            if(c.Overlay==Overlay.Saves){BackFromSaves();return;}
            if (c.Overlay == Overlay.Journal || c.Overlay == Overlay.Settings) { c.Overlay = Overlay.Pause; return; }
            if (c.Overlay == Overlay.Pause) { c.Overlay = Overlay.None; c.Paused = false; return; }
            if (c.Overlay != Overlay.None) { c.Overlay = Overlay.None; return; }
            if (c.Tool != Tool.None) { c.EndTool(); return; }
            if (menu != Menu.None) { menu = Menu.None; return; }
            if(c.View.SelectedRange!=null){c.View.SelectedRange=null;return;}
            c.Overlay = Overlay.Pause; c.Paused = true;
        }
    }
}
