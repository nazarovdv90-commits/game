using System;
using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace DalnyRubezh
{
    public class MapObject
    {
        public int Id;
        public ObjKind Kind;
        public Vector2 Pos;               // в клетках
        public float Units;               // единиц ресурса в объекте
        public bool Depleted;
        public float RegrowDay = -1f;     // для ягод
        public int ClaimedBy = -1;
        public bool CaveDanger, DangerKnown;
        public HashSet<long> Contacts = new HashSet<long>();   // settlerId*100000+day: учтённые контакты
        public HashSet<long> Tried = new HashSet<long>();
        public int Cx { get { return (int)Pos.x; } }
        public int Cy { get { return (int)Pos.y; } }
    }

    public partial class HerdArea
    {
        public int Id; public Species Species; public Vector2 Center; public float Radius;
        public int Count, Capacity; public bool Confirmed;
        public string RangeText()
        {
            int lo = Mathf.Max(1, Mathf.FloorToInt(Count * 0.7f)), hi = Mathf.Max(lo + 1, Mathf.CeilToInt(Count * 1.3f));
            return lo + "–" + hi + " особей";   // диапазон - оценка, не точный подсчёт
        }
    }

    public class PathInfo
    {
        public List<Vector2> Points = new List<Vector2>();
        public float Minutes, Cells;
        public string Detour;      // причина удлинения маршрута (если заметна)
        public bool Ok;
    }

    public partial class WorldMap
    {
        public const int LegacySize=400, StandardSize=600, LargeSize=800;
        public const int WideSize=1000, VastSize=1200;
        public static bool Allowed(int n,int version)=>n==StandardSize || n==LargeSize || (version>=4&&(n==WideSize||n==VastSize));
        public bool Modern;
        bool RegionalBelts;
        public static readonly Biome[] Regions={Biome.BirchForest,Biome.ConiferForest,Biome.Steppe,Biome.Desert,Biome.Tundra,Biome.Jungle,Biome.TropicalForest,Biome.MixedForest,Biome.Savanna};
        bool AridStreams;
        public readonly List<Vector2> Springs=new List<Vector2>();
        public Vector2? CatDen;
        public int N { get; private set; }
        public string Dimensions => SizeName(N);
        public static string SizeName(int size){
            int km=Mathf.RoundToInt(size*GameConfig.CellMeters/1000f);
            return km+" × "+km+" км";
        }
        public int Seed; public Biome Biome; public bool TigersPresent;
        public TerrainType[] T; public float[] H; public bool[] Explored; public bool[] Reach;
        public List<MapObject> Objects = new List<MapObject>();
        public List<HerdArea> Herds = new List<HerdArea>();
        public List<Vector2> Shore = new List<Vector2>();
        public Vector2 Start;
        public int ExploredVersion;
        bool[] occ;

        // ---------- Доступ к клеткам ----------
        public bool In(int x, int y) { return x >= 0 && y >= 0 && x < N && y < N; }
        public bool Passable(int x, int y)
        {
            if (!In(x, y)) return false;
            var t = T[y * N + x]; return t != TerrainType.Water && t != TerrainType.Chasm;
        }
        public TerrainType TerrainAt(float x, float y)
        {
            int ix = Mathf.Clamp((int)x, 0, N - 1), iy = Mathf.Clamp((int)y, 0, N - 1);
            return T[iy * N + ix];
        }
        public float SegmentCost(Vector2 a,Vector2 b)=>.5f*(CostMultAt(a.x,a.y)+CostMultAt(b.x,b.y));
        public float CostMultAt(float x, float y) { return GameConfig.TerrainMult(TerrainAt(x, y)); }
        public float HeightAt(float x, float y)
        {
            float fx = Mathf.Clamp(x - 0.5f, 0f, N - 1.001f), fy = Mathf.Clamp(y - 0.5f, 0f, N - 1.001f);
            int x0 = (int)fx, y0 = (int)fy; float tx = fx - x0, ty = fy - y0;
            float a = H[y0 * N + x0], b = H[y0 * N + x0 + 1], c = H[(y0 + 1) * N + x0], d = H[(y0 + 1) * N + x0 + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
        public Vector3 ToWorld(Vector2 p)
        {
            return new Vector3(p.x * GameConfig.CellMeters, HeightAt(p.x, p.y), p.y * GameConfig.CellMeters);
        }
        public Vector2 ToCell(Vector3 w) { return new Vector2(w.x / GameConfig.CellMeters, w.z / GameConfig.CellMeters); }
        public float DistKm(Vector2 a, Vector2 b) { return Vector2.Distance(a, b) * GameConfig.CellMeters / 1000f; }

        // ---------- Разведанность ----------
        public bool IsExplored(Vector2 p)
        {
            int x = (int)p.x, y = (int)p.y; return In(x, y) && Explored[y * N + x];
        }
        public int Reveal(Vector2 p, float radius)
        {
            int added = 0, r = Mathf.CeilToInt(radius), cx = (int)p.x, cy = (int)p.y;
            float r2 = radius * radius;
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (!In(x, y)) continue;
                    float dx = x - p.x, dy = y - p.y;
                    if (dx * dx + dy * dy > r2) continue;
                    int i = y * N + x;
                    if (!Explored[i]) { Explored[i] = true; added++; }
                }
            if (added > 0) ExploredVersion++;
            return added;
        }

        public bool NearestKnownShore(Vector2 from, out Vector2 shore)
        {
            shore = from; float best = float.MaxValue; bool found = false;
            for (int i = 0; i < Shore.Count; i++)
            {
                var s = Shore[i];
                if (!IsExplored(s)||!Reach[Cell(s)]) continue;
                float d = (s - from).sqrMagnitude;
                if (d < best) { best = d; shore = s; found = true; }
            }
            return found;
        }

        public bool WaterKnown { get { Vector2 s; return NearestKnownShore(Start, out s); } }

        // ---------- Поиск пути (A*, 8 направлений) ----------
        int[] stamp, closed, parent; float[] gs; int curStamp;
        int[] hIdx; float[] hF; int hN;

        void HPush(int idx, float f)
        {
            if (hN >= hIdx.Length) { Array.Resize(ref hIdx, hIdx.Length * 2); Array.Resize(ref hF, hF.Length * 2); }
            int i = hN++; hIdx[i] = idx; hF[i] = f;
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (hF[p] <= hF[i]) break;
                float tf = hF[p]; hF[p] = hF[i]; hF[i] = tf;
                int ti = hIdx[p]; hIdx[p] = hIdx[i]; hIdx[i] = ti;
                i = p;
            }
        }
        int HPop()
        {
            int top = hIdx[0]; hN--;
            hIdx[0] = hIdx[hN]; hF[0] = hF[hN];
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < hN && hF[l] < hF[m]) m = l;
                if (r < hN && hF[r] < hF[m]) m = r;
                if (m == i) break;
                float tf = hF[m]; hF[m] = hF[i]; hF[i] = tf;
                int ti = hIdx[m]; hIdx[m] = hIdx[i]; hIdx[i] = ti;
                i = m;
            }
            return top;
        }

        public bool NearestPassable(Vector2 p, out int ox, out int oy)
        {
            int cx = Mathf.Clamp((int)p.x, 0, N - 1), cy = Mathf.Clamp((int)p.y, 0, N - 1);
            for (int r = 0; r <= 12; r++)
                for (int y = cy - r; y <= cy + r; y++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (Mathf.Abs(x - cx) != r && Mathf.Abs(y - cy) != r) continue;
                        if (Passable(x, y)) { ox = x; oy = y; return true; }
                    }
            ox = cx; oy = cy; return false;
        }

        public bool FindPath(Vector2 a, Vector2 b, PathInfo res)
        {
            res.Points.Clear(); res.Ok = false; res.Detour = null; res.Minutes = 0; res.Cells = 0;
            if (FloodStage!=0 && (CutOff(a) || CutOff(b) || Flooded(Cell(b)))) { res.Detour=NoRoute; return false; }
            int sx, sy, tx, ty;
            if (!NearestPassable(a, out sx, out sy) || !NearestPassable(b, out tx, out ty)) return false;
            if (FloodStage!=0 && !Reach[ty*N+tx]) { res.Detour=NoRoute; return false; }
            if (stamp == null)
            {
                stamp = new int[N * N]; closed = new int[N * N]; parent = new int[N * N]; gs = new float[N * N];
                hIdx = new int[4096]; hF = new float[4096];
            }
            curStamp++; hN = 0;
            int s = sy * N + sx, g = ty * N + tx;
            stamp[s] = curStamp; gs[s] = 0; parent[s] = -1;
            HPush(s, 0);
            bool found = false;
            while (hN > 0)
            {
                int cur = HPop();
                if (closed[cur] == curStamp) continue;
                closed[cur] = curStamp;
                if (cur == g) { found = true; break; }
                int cx = cur % N, cy = cur / N;
                float cm = GameConfig.TerrainMult(T[cur]);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (!Passable(nx, ny)) continue;
                        if (dx != 0 && dy != 0 && (!Passable(cx + dx, cy) || !Passable(cx, cy + dy))) continue;
                        int ni = ny * N + nx;
                        if (closed[ni] == curStamp) continue;
                        float step = (dx != 0 && dy != 0) ? 1.4142f : 1f;
                        float ng = gs[cur] + step * 0.5f * (cm + GameConfig.TerrainMult(T[ni]));
                        if (stamp[ni] != curStamp || ng < gs[ni])
                        {
                            stamp[ni] = curStamp; gs[ni] = ng; parent[ni] = cur;
                            float ddx = Mathf.Abs(nx - tx), ddy = Mathf.Abs(ny - ty);
                            float h = (ddx + ddy) + (1.4142f - 2f) * Mathf.Min(ddx, ddy);
                            HPush(ni, ng + h);
                        }
                    }
            }
            if (!found) return false;
            var tmp = new List<Vector2>();
            for (int c = g; c != -1; c = parent[c]) tmp.Add(new Vector2(c % N + 0.5f, c / N + 0.5f));
            tmp.Reverse();
            if (tmp.Count > 0) tmp[0] = new Vector2(a.x, a.y);
            if (Passable((int)b.x, (int)b.y)) tmp.Add(b);
            res.Points.AddRange(tmp);
            float cost = 0, len = 0f;
            for (int i = 1; i < res.Points.Count; i++) {var p=res.Points[i-1];var q=res.Points[i];float l=Vector2.Distance(p,q);len+=l;cost+=l*SegmentCost(p,q);}
            res.Cells = len; res.Minutes = cost / GameConfig.CellsPerMinute; res.Ok = true;
            float straight = Vector2.Distance(a, b);
            if (straight > 8f && len > straight * 1.25f) res.Detour = DetourReason(a, b, len / straight);
            return true;
        }

        string DetourReason(Vector2 a, Vector2 b, float ratio)
        {
            float dist = Vector2.Distance(a, b);
            int steps = Mathf.CeilToInt(dist);
            bool water = false, chasm = false, flood = false;
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                if (Flooded(Cell(p))) flood=true;
                var t = TerrainAt(p.x, p.y);
                if (t == TerrainType.Water) water = true;
                if (t == TerrainType.Chasm) chasm = true;
            }
            string why = flood ? "обход затопленной поймы" : water ? "обход воды" : chasm ? "обход оврага или расщелины" : "обход крутых и тяжёлых участков";
            return "Маршрут длиннее на " + Mathf.RoundToInt((ratio - 1f) * 100f) + "%: " + why;
        }

        // ---------- Генерация ----------
        public static WorldMap Generate(int seed, Biome biome, bool south=false,int size=StandardSize,int version=CurrentVersion)
        {
            if(size!=LegacySize && !Allowed(size,version)) throw new ArgumentOutOfRangeException(nameof(size));
            var m = new WorldMap { N=size, localVegetation=version>=11, headwaterLakes=version>=10, VariedRivers=version>=7 && size!=LegacySize, RegionalBelts=version>=6, AridStreams=version>=5&&biome==Biome.Desert&&size!=LegacySize, Modern=version>=4&&size!=LegacySize, Seed = seed, Biome = biome, Southern=south };
            m.Build();
            return m;
        }

        static float R(Rng r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        void Build()
        {
            var prof = ClimateProfile.Get(Biome);
            var rng = new Rng(Seed);
            int n = N;
            T = new TerrainType[n * n]; H = new float[n * n]; Explored = new bool[n * n]; occ = new bool[n * n];
            
            TigersPresent = rng.NextDouble() < prof.TigerChance;

            Relief=new Landform[n*n];Belt=new Biome[n*n];Rain=new float[n*n];Annual=new float[n*n];
            if(N==LegacySize) LegacyWatershed(); else GenerateLandscape();
            
            FindBanks();
            if(Modern)GenerateBeaches();
            ComputeReach();
            for (int attempt = 0; attempt < 4; attempt++)
            {
                bool ok = false;
                for (int i = 0; i < Shore.Count; i++) if (Reach[(int)Shore[i].y * n + (int)Shore[i].x]) { ok = true; break; }
                if (ok) break;
                Vector2 nearest = Start; float best = float.MaxValue;
                for (int i = 0; i < Shore.Count; i++)
                {
                    float d = (Shore[i] - Start).sqrMagnitude;
                    if (d < best) { best = d; nearest = Shore[i]; }
                }
                Carve(Start, nearest);
                ComputeReach();
            }

            PlaceObjects(rng);
            PlaceHerds(rng);
            if(Modern)PopulateWildlife();
            // Scattered seasonal patches near the first camp, separate from the distant resource belt.
            int patches=Biome==Biome.Desert?5:Biome==Biome.Tundra?8:16;
            Cluster(rng,ObjKind.BerryBush,patches,4,7,5f,6f,26f);
            Cluster(rng,ObjKind.RootPlant,patches/2,3,5,4f,9f,27f);
            Cluster(rng,ObjKind.Log,4,3,5,4f,7f,18f);
            Cluster(rng,ObjKind.GrassTuft,3,3,4,3f,7f,15f);
            Cluster(rng,ObjKind.BoughGroup,3,3,5,3f,7f,17f);
            Cluster(rng,ObjKind.StoneCache,2,3,4,3f,8f,16f);
            Cluster(rng,ObjKind.BranchGroup,2,3,5,3f,7f,15f);
            for(int i=0;i<T.Length;i++){
                if(!Reach[i]||occ[i])continue;
                if(Relief[i]==Landform.Floodplain && rng.NextDouble()<.025)
                    Add(rng,ObjKind.RootPlant,new Vector2(i%N+.5f,i/N+.5f));
                if(Relief[i]==Landform.Ridge && rng.NextDouble()<.003)
                    Add(rng,ObjKind.StoneCache,new Vector2(i%N+.5f,i/N+.5f));
            }
            if(N!=LegacySize) ScatterFrontier(rng);
            Reveal(Start, GameConfig.StartVision);
            Housing=HousingPlan.Choose(this);
            ExploredVersion = 1;
        }

        void Carve(Vector2 a, Vector2 b)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f);
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                for (int dy = 0; dy <= 1; dy++)
                    for (int dx = 0; dx <= 1; dx++)
                    {
                        int x = (int)p.x + dx, y = (int)p.y + dy;
                        if (In(x, y) && T[y * N + x] == TerrainType.Chasm) T[y * N + x] = TerrainType.Rough;
                    }
            }
        }

        void FindBanks()
        {
            int n=N;
            for (int y=0;y<n;y++)
                for(int x=0;x<n;x++){
                    if (T[y * n + x] == TerrainType.Water || T[y * n + x] == TerrainType.Chasm) continue;
                    bool shore = false;
                    if (In(x + 1, y) && T[y * n + x + 1] == TerrainType.Water) shore = true;
                    else if (In(x - 1, y) && T[y * n + x - 1] == TerrainType.Water) shore = true;
                    else if (In(x, y + 1) && T[(y + 1) * n + x] == TerrainType.Water) shore = true;
                    else if (In(x, y - 1) && T[(y - 1) * n + x] == TerrainType.Water) shore = true;
                    if (shore) Shore.Add(new Vector2(x + 0.5f, y + 0.5f));
                }

        }

        void ComputeReach()
        {
            Reach = new bool[N * N];
            var q = new int[N * N]; int qh = 0, qt = 0;
            int s = (int)Start.y * N + (int)Start.x;
            Reach[s] = true; q[qt++] = s;
            // A* permits a diagonal only if both orthogonal neighbours are dry.
            // Four neighbours therefore give exactly the same connected component.
            while (qh < qt)
            {
                int cur=q[qh++], x=cur%N;
                if(x>0) Visit(cur-1);
                if(x<N-1) Visit(cur+1);
                if(cur>=N) Visit(cur-N);
                if(cur<T.Length-N) Visit(cur+N);
            }
            void Visit(int i)
            {
                if(Reach[i] || T[i]==TerrainType.Water || T[i]==TerrainType.Chasm)return;
                Reach[i]=true;
                q[qt++]=i;
            }
        }

        // ---------- Объекты ----------
        bool localVegetation;
        bool Okay(ObjKind kind, int x, int y)
        {
            if (x < 3 || y < 3 || x > N - 4 || y > N - 4) return false;
            int i = y * N + x;
            if (!Passable(x, y) || !Reach[i] || occ[i]) return false;
            if(localVegetation && kind==ObjKind.GrassTuft && Biome==Biome.Desert && Belt[i]!=Biome.Oasis)return false;
            if (kind == ObjKind.BerryBush && T[i] == TerrainType.Steep) return false;
            if (kind != ObjKind.Cave && Vector2.Distance(new Vector2(x, y), Start) < 5f) return false;
            return true;
        }

        MapObject Add(Rng rng, ObjKind kind, Vector2 p)
        {
            var o = new MapObject { Id = Objects.Count, Kind = kind, Pos = p };
            switch (kind)
            {
                case ObjKind.BerryBush:
                case ObjKind.RootPlant:
                case ObjKind.Log: o.Units = 1f; break;
                case ObjKind.Cave: o.Units = 0f; break;
                default: o.Units = rng.Next(2, 5); break;   // 2-4 единицы за группу
            }
            occ[(int)p.y * N + (int)p.x] = true;
            Objects.Add(o);
            return o;
        }

        void Cluster(Rng rng, ObjKind kind, int clusters, int minN, int maxN, float rad, float minD, float maxD)
        {
            for (int c = 0; c < clusters; c++)
            {
                Vector2 center = Start; bool ok = false;
                for (int t = 0; t < 25 && !ok; t++)
                {
                    float a = R(rng, 0f, Mathf.PI * 2f), d = R(rng, minD, maxD);
                    center = Start + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    ok = Okay(kind, (int)center.x, (int)center.y);
                }
                if (!ok) continue;
                int cnt = rng.Next(minN, maxN + 1);
                for (int i = 0; i < cnt; i++)
                {
                    float a = R(rng, 0f, Mathf.PI * 2f), d = R(rng, 0f, rad);
                    var p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (Okay(kind, (int)p.x, (int)p.y)) Add(rng, kind, new Vector2((int)p.x + 0.5f, (int)p.y + 0.5f));
                }
            }
        }

        void PlaceObjects(Rng rng)
        {
            // кластеры: ягоды, корни, камни, ветки, лапник, трава, брёвна
            int[] c;
            switch (Biome)
            {
                case Biome.BirchForest: c = new[] { 40, 12, 25, 60, 30, 35, 50 }; break;
                case Biome.ConiferForest: c = new[] { 35, 12, 25, 60, 45, 35, 50 }; break;
                case Biome.MixedForest: c = new[] { 38, 13, 25, 60, 39, 38, 50 }; break;
                case Biome.Savanna: c = new[] { 24, 16, 25, 28, 10, 58, 12 }; break;
                case Biome.Steppe: c = new[] { 30, 12, 22, 30, 12, 60, 10 }; break;
                case Biome.Desert: c = new[] { 12, 14, 30, 12, 5, 25, 4 }; break;
                case Biome.Tundra: c = new[] { 18, 10, 30, 20, 10, 30, 8 }; break;
                default: c = new[] { 45, 12, 20, 55, 30, 35, 50 }; break;
            }
            float far = N * 0.48f;
            Cluster(rng, ObjKind.BerryBush, c[0], 3, 8, 8f, 14f, far);
            Cluster(rng, ObjKind.RootPlant, c[1], 3, 6, 7f, 20f, far);
            Cluster(rng, ObjKind.StoneCache, c[2], 2, 6, 8f, 14f, far);
            Cluster(rng, ObjKind.BranchGroup, c[3], 3, 7, 9f, 10f, far);
            Cluster(rng, ObjKind.BoughGroup, c[4], 3, 7, 9f, 14f, far);
            Cluster(rng, ObjKind.GrassTuft, c[5], 3, 8, 9f, 10f, far);
            Cluster(rng, ObjKind.Log, c[6], 2, 6, 9f, 14f, far);
            // Гарантии: ресурсы рядом со стоянкой (в радиусе 1 км = 200 клеток; здесь заметно ближе)
            Cluster(rng, ObjKind.BerryBush, 1, 5, 7, 6f, 22f, 55f);
            Cluster(rng, ObjKind.StoneCache, 1, 4, 5, 6f, 16f, 45f);
            Cluster(rng, ObjKind.BranchGroup, 1, 5, 6, 7f, 12f, 35f);
            Cluster(rng, ObjKind.GrassTuft, 2, 5, 6, 7f, 12f, 40f);
            // Материал первого жилья: в пустыне и тундре - местные заменители, поэтому тоже гарантируем
            Cluster(rng, ObjKind.Log, 2, 4, 5, 6f, 25f, 80f);
            Cluster(rng, ObjKind.BoughGroup, 2, 5, 6, 7f, 20f, 80f);
            // Пещеры
            for (int k = 0; k < 2; k++)
            {
                for (int t = 0; t < 40; t++)
                {
                    float a = R(rng, 0f, Mathf.PI * 2f), d = R(rng, 60f, 180f);
                    var p = Start + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (!Okay(ObjKind.Cave, (int)p.x, (int)p.y)) continue;
                    var cave = Add(rng, ObjKind.Cave, new Vector2((int)p.x + 0.5f, (int)p.y + 0.5f));
                    cave.CaveDanger = rng.NextDouble() < 0.5;
                    break;
                }
            }
        }

        static Species[] SpeciesFor(Biome b)
        {
            switch (b)
            {
                case Biome.Steppe: return new[] { Species.Hare, Species.Deer, Species.Bison, Species.Mammoth };
                case Biome.Tundra: return new[] { Species.Hare, Species.Deer, Species.Mammoth };
                case Biome.BirchForest:
                case Biome.ConiferForest: return new[] { Species.Hare, Species.Deer, Species.Bison };
                default: return new[] { Species.Hare, Species.Deer };
            }
        }

        void PlaceHerds(Rng rng)
        {
            var list = SpeciesFor(Biome);
            int count = rng.Next(4, 7);
            for (int i = 0; i < count; i++)
            {
                var sp = i == 0 ? Species.Hare : i == 1 ? Species.Deer : list[rng.Next(list.Length)];
                for (int t = 0; t < 40; t++)
                {
                    float a = R(rng, 0f, Mathf.PI * 2f), d = R(rng, i < 2 ? 30f : 50f, i < 2 ? 100f : 185f);
                    var p = Start + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    int x = (int)p.x, y = (int)p.y;
                    if (!In(x, y) || !Passable(x, y) || !Reach[y * N + x]) continue;
                    int cap = sp == Species.Hare ? rng.Next(10, 21) : sp == Species.Deer ? rng.Next(7, 15) : sp == Species.Bison ? rng.Next(5, 11) : rng.Next(3, 7);
                    Herds.Add(new HerdArea
                    {
                        Id = Herds.Count, Species = sp, Center = p, Radius = R(rng, 14f, 22f),
                        Capacity = cap, Count = cap
                    });
                    break;
                }
            }
        }

        // ---------- Проверка гарантий карты ----------
        public List<string> Validate()
        {
            var problems = new List<string>();
            bool shore = false;
            foreach (var s in Shore) if (Reach[(int)s.y * N + (int)s.x]) { shore = true; break; }
            if (!shore) problems.Add("нет достижимого берега воды");
            bool cave = false; var resources=new Settlement(); bool near = false, nearFood = false;
            foreach (var o in Objects)
            {
                float km = DistKm(o.Pos, Start);
                if (o.Kind == ObjKind.Cave) cave = true;
                if (km <= GameConfig.GuaranteeRadiusKm && o.Kind != ObjKind.Cave) near = true;
                if (km <= GameConfig.GuaranteeRadiusKm && (o.Kind == ObjKind.BerryBush || o.Kind == ObjKind.RootPlant)) nearFood = true;
                if (km > 1.5f || !Reach[Cell(o.Pos)]) continue;
                switch (o.Kind)
                {
                    case ObjKind.StoneCache: resources.Add(Item.Stones,o.Units); break;
                    case ObjKind.BranchGroup: resources.Add(Item.Branches,o.Units); break;
                    case ObjKind.GrassTuft: resources.Add(Item.DryGrass,o.Units); break;
                    case ObjKind.Log: resources.Add(Item.Logs,o.Units); break;
                    case ObjKind.BoughGroup: resources.Add(Item.Boughs,o.Units); break;
                }
            }
            if (!cave) problems.Add("нет пещеры");
            if (!near) problems.Add("нет ресурса в радиусе 1 км");
            if (!nearFood) problems.Add("нет пищи в радиусе 1 км");
            foreach(var need in Housing.Shelter)
                if(resources.Get(need.Item)<need.Qty)problems.Add("Мало материала для укрытия — "+Loc.Material(need.Item,Biome));
            if(resources.Get(Item.Stones)<10 || resources.Get(Item.Branches)<10)problems.Add("мало камней или веток");
            return problems;
        }
    }
}
