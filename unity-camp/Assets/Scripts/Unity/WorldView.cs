using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Rng = System.Random;

namespace DalnyRubezh
{
    /// <summary>Визуализация мира: рельеф, деревья, объекты, жители, постройки, свет и погода. Логики игры здесь нет.</summary>
    public partial class WorldView : MonoBehaviour
    {
        GameSim sim; WorldMap map; Camera cam; Transform root;
        Mesh terrain; Color[] vcol; float[] vnoise; int vn; int exploredSeen = -1; float recolorCd; SeasonId seasonSeen; bool recolorNow;
        MeshRenderer[] treeTiles; int tileN; const int TileSize = 25;
        readonly Dictionary<int, GameObject> objGO = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> setGO = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> bldGO = new Dictionary<int, GameObject>();
        readonly Dictionary<int, LineRenderer> herdLR = new Dictionary<int, LineRenderer>();
        readonly Dictionary<int, Walker> walkers = new Dictionary<int, Walker>();
        GameObject zoneGO; Mesh zoneMesh; GameObject ghost; LineRenderer brush, selRing, beacon;
        ParticleSystem rain; Color skyColor;
        public Vector3 SunDir = Vector3.up;

        // ---- команды от контроллера ----
        public bool ZoneDirty; public HashSet<int> ZoneCells;
        public bool ShowBrush; public Vector2 BrushCell; public float BrushRadius = 3f;
        public Recipe GhostRecipe; public Vector2 GhostCell; public bool GhostValid;
        public Settler SelSettler; public Building SelBuilding; public MapObject SelObject;
        public bool HasBeacon; public Vector2 BeaconCell;

        public void Build(GameSim s, Camera camera)
        {
            Clear();
            exploredSeen=-1;recolorNow=true;sim = s; map = s.Map; cam = camera;
            root = new GameObject("World").transform; root.SetParent(transform, false);
            BuildTerrain(); BuildTrees(); DressCamp();
            seasonSeen = s.Season; recolorNow = true; exploredSeen = -1;
            brush = MakeLine("Brush", new Color(1f, 0.9f, 0.4f, 0.9f), 0.5f, 40);
            selRing = MakeLine("SelRing", new Color(1f, 0.85f, 0.2f, 1f), 0.4f, 32);
            beacon = MakeLine("Beacon", new Color(1f, 1f, 1f, 0.8f), 0.6f, 2);
            beacon.loop = false;
            ghost = new GameObject("Ghost"); ghost.transform.SetParent(root, false);
            MakeRain();
        }

        public void Clear()
        {
            ReleaseSkins();
            if(grassBed)Destroy(grassBed);
            foreach(var mesh in campMeshes)if(mesh)Destroy(mesh);
            campMeshes.Clear();fieldVertices=null;fieldIndices=null;
            if(terrain)Destroy(terrain);
            if(treeTiles!=null) foreach(var tile in treeTiles)if(tile)Destroy(tile.GetComponent<MeshFilter>().sharedMesh);
            treeTiles=null;vcol=null;vnoise=null;
            if (root != null) Destroy(root.gameObject);
            SelectedRange=null;animals.Clear();
            objGO.Clear(); setGO.Clear(); bldGO.Clear(); herdLR.Clear();lastHerdPos.Clear(); walkers.Clear(); centres.Clear(); anchors.Clear(); occupied.Clear();
            if (rain != null) Destroy(rain.gameObject);
            sim = null; map = null;
        }

        LineRenderer MakeLine(string name, Color c, float width, int points)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.loop = true; lr.positionCount = points;
            lr.startWidth = lr.endWidth = width; lr.sharedMaterial = MaterialFactory.Line(c);
            lr.startColor = lr.endColor = c; lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.enabled = false;
            return lr;
        }

        void SetCircle(LineRenderer lr, Vector2 cellCenter, float radiusCells, float lift)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector2 c = cellCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radiusCells;
                c.x = Mathf.Clamp(c.x, 0.5f, map.N - 0.5f); c.y = Mathf.Clamp(c.y, 0.5f, map.N - 0.5f);
                Vector3 w = map.ToWorld(c); w.y += lift;
                lr.SetPosition(i, w);
            }
        }

        // ================= Рельеф =================
        Color Ground(TerrainType t,Biome zone)
        {
            switch (zone)
            {
                case Biome.MixedForest: return t==TerrainType.ForestHills?new Color(.23f,.38f,.21f):new Color(.35f,.48f,.25f);
                case Biome.BirchForest:
                    return t == TerrainType.Flat ? new Color(0.43f, 0.50f, 0.26f) : t == TerrainType.ForestHills ? new Color(0.32f, 0.43f, 0.23f) : t == TerrainType.Rough ? new Color(0.46f, 0.43f, 0.33f) : new Color(0.44f, 0.42f, 0.40f);
                case Biome.ConiferForest:
                    return t == TerrainType.Flat ? new Color(0.34f, 0.43f, 0.26f) : t == TerrainType.ForestHills ? new Color(0.24f, 0.34f, 0.22f) : t == TerrainType.Rough ? new Color(0.40f, 0.38f, 0.31f) : new Color(0.40f, 0.39f, 0.38f);
                case Biome.Steppe:
                    return t == TerrainType.Flat ? new Color(0.62f, 0.58f, 0.34f) : t == TerrainType.ForestHills ? new Color(0.52f, 0.52f, 0.30f) : t == TerrainType.Rough ? new Color(0.55f, 0.48f, 0.36f) : new Color(0.50f, 0.46f, 0.40f);
                case Biome.Desert:
                    return t == TerrainType.Flat ? new Color(0.80f, 0.68f, 0.46f) : t == TerrainType.ForestHills ? new Color(0.76f, 0.63f, 0.42f) : t == TerrainType.Rough ? new Color(0.68f, 0.52f, 0.36f) : new Color(0.55f, 0.43f, 0.33f);
                case Biome.ColdSteppe:return new Color(.55f,.56f,.40f);
                case Biome.Savanna:return new Color(.71f,.55f,.24f);
                case Biome.Oasis:return new Color(.21f,.54f,.29f);
                case Biome.Alpine:return new Color(.45f,.46f,.48f);
                case Biome.WetMeadow:return new Color(.42f,.55f,.29f);
                case Biome.Tundra:
                    return t == TerrainType.Flat ? new Color(0.52f, 0.56f, 0.48f) : t == TerrainType.ForestHills ? new Color(0.46f, 0.52f, 0.44f) : t == TerrainType.Rough ? new Color(0.48f, 0.46f, 0.42f) : new Color(0.44f, 0.43f, 0.42f);
                default:
                    return t == TerrainType.Flat ? new Color(0.22f, 0.45f, 0.20f) : t == TerrainType.ForestHills ? new Color(0.14f, 0.36f, 0.16f) : t == TerrainType.Rough ? new Color(0.34f, 0.38f, 0.24f) : new Color(0.36f, 0.34f, 0.30f);
            }
        }

        bool SnowSeason
        {
            get
            {
                var b = sim.Setup.Biome;
                return sim.Season == SeasonId.Winter && (b == Biome.MixedForest || b == Biome.BirchForest || b == Biome.ConiferForest || b == Biome.Steppe || b == Biome.Tundra);
            }
        }

        void BuildTerrain()
        {
            const int step = 1; int N = map.N; vn = N / step + 1;
            var verts = new Vector3[vn * vn]; vcol = new Color[vn * vn]; vnoise = new float[vn * vn];
            var tri = new int[(vn - 1) * (vn - 1) * 6];
            for (int j = 0; j < vn; j++)
                for (int i = 0; i < vn; i++)
                {
                    float cx = i * step, cy = j * step;
                    verts[j * vn + i] = new Vector3(cx * GameConfig.CellMeters, map.HeightAt(cx, cy), cy * GameConfig.CellMeters);
                    vnoise[j * vn + i] = Noise.Fbm(cx * 0.09f, cy * 0.09f, 5, 2);
                }
            int t = 0;
            for (int j = 0; j < vn - 1; j++)
                for (int i = 0; i < vn - 1; i++)
                {
                    int a = j * vn + i, b = (j + 1) * vn + i, c = j * vn + i + 1, d = (j + 1) * vn + i + 1;
                    tri[t++] = a; tri[t++] = b; tri[t++] = c;
                    tri[t++] = c; tri[t++] = b; tri[t++] = d;
                }
            terrain = new Mesh { indexFormat=IndexFormat.UInt32, name = "Terrain" };
            terrain.vertices = verts; terrain.triangles = tri; terrain.colors = vcol;
            terrain.RecalculateNormals(); terrain.RecalculateBounds();
            var go = new GameObject("Terrain"); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = terrain;
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Vertex();
        }

        void Recolor()
        {
            const int step = 1; int N = map.N;
            bool snow = SnowSeason; float snowAmt = sim.Setup.Biome == Biome.Tundra ? 0.8f : 0.65f;
            for (int j = 0; j < vn; j++)
                for (int i = 0; i < vn; i++)
                {
                    int cx = Mathf.Min(i * step, N - 1), cy = Mathf.Min(j * step, N - 1);
                    var t = map.T[cy * N + cx];
                    Color c;
                    if (t == TerrainType.Water) c = new Color(0.12f, 0.28f, 0.38f);
                    else if (t == TerrainType.Chasm) c = new Color(0.10f, 0.08f, 0.07f);
                    else
                    {
                        c = Ground(t,map.Belt[cy*N+cx]);
                        float v = vnoise[j * vn + i];
                        c *= 0.85f + 0.3f * v;
                        if (snow) c = Color.Lerp(c, new Color(0.92f, 0.94f, 0.97f), snowAmt);
                    }
                    int cell=cy*N+cx;
                    if(map.Flooded(cell))c=new Color(.18f,.64f,.69f);
                    else if(map.Relief[cell]==Landform.Ford)c=new Color(.29f,.69f,.68f);
                    else if(t==TerrainType.Water)c=map.Relief[cell]==Landform.Lake?new Color(.09f,.39f,.50f):new Color(.14f,.54f,.62f);
                    else if(map.Relief[cell]==Landform.Floodplain)c=Color.Lerp(c,new Color(.28f,.49f,.23f),.44f);
                    else if(map.Relief[cell]==Landform.Ridge)c=Color.Lerp(c,new Color(.56f,.51f,.46f),.68f);
                    float sand=map.SandCover(cell);
                    if(sand>0){
                        float dry=Mathf.Clamp01(.18f+vnoise[j*vn+i]*.95f);
                        if(cx>0 && cx<N-1 && cy>0 && cy<N-1 &&
                            (map.T[cell-1]==TerrainType.Water || map.T[cell+1]==TerrainType.Water ||
                             map.T[cell-N]==TerrainType.Water || map.T[cell+N]==TerrainType.Water))dry*=.29f;
                        var beach=Color.Lerp(new Color(.67f,.52f,.32f),new Color(1f,.87f,.62f),dry);
                        c=Color.Lerp(c,beach,sand);
                    }
                    if(t!=TerrainType.Water&&map.Temperature(cell,sim.Season)<-2)c=Color.Lerp(c,new Color(.9f,.93f,.96f),.74f);
                    if (!map.Explored[cy * N + cx]) c = Color.Lerp(c, new Color(0.14f, 0.17f, 0.20f), 0.53f);
                    c.a = t==TerrainType.Water ? 0f:1f;
                    // Smooth the visible waterline on the vertex grid. Preserve narrow fords.
                    if(cx>0 && cy>0 && cx<N-1 && cy<N-1 && map.Relief[cell]!=Landform.Ford &&
                       (t==TerrainType.Water || map.Relief[cell]==Landform.Floodplain)){
                        int near=0;
                        for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                            if(map.T[cell+dy*N+dx]==TerrainType.Water)near+=dx==0||dy==0?2:1;
                        c.a=t==TerrainType.Water?Mathf.Min(.42f,(14-near)*.083f):Mathf.Max(.58f,1-near*.083f);
                    }
                    if(map.Relief[cell]==Landform.Ford && !map.Flooded(cell))c.a=.29f;
                    vcol[j * vn + i] = c;
                }
            terrain.colors = vcol;
        }

        // ================= Деревья =================
        float TreeProb(TerrainType t,Biome zone)
        {
            switch (zone)
            {
                case Biome.BirchForest:
                case Biome.MixedForest:
                case Biome.ConiferForest: return t == TerrainType.Flat ? 0.06f : t == TerrainType.ForestHills ? 0.55f : t == TerrainType.Rough ? 0.25f : t == TerrainType.Steep ? 0.10f : 0f;
                case Biome.Jungle:
                case Biome.TropicalForest: return t == TerrainType.Flat ? 0.15f : t == TerrainType.ForestHills ? 0.80f : t == TerrainType.Rough ? 0.45f : t == TerrainType.Steep ? 0.2f : 0f;
                case Biome.Oasis: return .24f;
                case Biome.Savanna: return .033f;
                case Biome.Steppe: return t == TerrainType.Flat ? 0.004f : t == TerrainType.ForestHills ? 0.06f : t == TerrainType.Rough ? 0.02f : 0f;
                case Biome.Tundra: return t == TerrainType.Flat ? 0.004f : t == TerrainType.ForestHills ? 0.03f : 0f;
                default: return 0f;
            }
        }

        static void Cone(List<Vector3> v, List<Color> c, List<int> idx, Vector3 baseC, float r, float h, Color col, int seg, bool down)
        {
            int b = v.Count;
            v.Add(baseC + Vector3.up * (down ? -h : h)); c.Add(col * 1.12f);
            for (int k = 0; k < seg; k++)
            {
                float a = k * Mathf.PI * 2f / seg;
                v.Add(baseC + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); c.Add(col);
            }
            for (int k = 0; k < seg; k++)
            {
                int k1 = 1 + (k + 1) % seg, k0 = 1 + k;
                if (!down) { idx.Add(b); idx.Add(b + k1); idx.Add(b + k0); }
                else { idx.Add(b); idx.Add(b + k0); idx.Add(b + k1); }
            }
        }

        // Uneven whorls share the tile mesh, without an extra renderer per branch.
        static void PineLayer(List<Vector3> v,List<Color> c,List<int> idx,Vector3 center,float radius,float height,Color leaf,float twist){
            int tip=v.Count;
            v.Add(center+Vector3.up*height);c.Add(leaf*1.18f);
            for(int j=0;j<14;j++){
                float a=j*Mathf.PI/7+twist;
                float r=radius*((j&1)==0?1f:.61f)*(.95f+.13f*Mathf.Sin(3*a));
                float y=height*((j&1)==0?-.04f:.17f)+.045f*height*Mathf.Cos(5*a);
                v.Add(center+new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r));
                c.Add(leaf*((j&1)==0?.93f:.62f));
                idx.Add(tip);idx.Add(tip+1+(j+1)%14);idx.Add(tip+1+j);
            }
        }

        // Two irregular rings give each cluster a rounded silhouette.
        static void Crown(List<Vector3> v,List<Color> c,List<int> idx,Vector3 p,float r,float h,Color leaf,float twist){
            int first=v.Count;
            v.Add(p+Vector3.up*h);c.Add(leaf*1.19f);
            v.Add(p-Vector3.up*h*.72f);c.Add(leaf*.61f);
            for(int j=0;j<6;j++){
                float a=twist+j*Mathf.PI/3;
                var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r*(1+.12f*Mathf.Sin(a*3));
                v.Add(p+d*.8f+Vector3.up*h*(.5f+.14f*Mathf.Cos(2*a)));c.Add(leaf*1.08f);
                v.Add(p+d-Vector3.up*h*(.18f+.13f*Mathf.Sin(3*a)));c.Add(leaf*.8f);
                int x=first+2+j*2,y=first+2+(j+1)%6*2;
                idx.Add(first);idx.Add(y);idx.Add(x);
                idx.Add(x);idx.Add(y);idx.Add(x+1);
                idx.Add(y);idx.Add(y+1);idx.Add(x+1);
                idx.Add(first+1);idx.Add(x+1);idx.Add(y+1);
            }
        }
        void BuildTrees()
        {
            int N = map.N; tileN = N / TileSize; treeTiles = new MeshRenderer[tileN * tileN];
            var rng = new Rng(map.Seed + 5);
            var mat = MaterialFactory.Vertex();
            for (int ty = 0; ty < tileN; ty++)
                for (int tx = 0; tx < tileN; tx++)
                {
                    var v = new List<Vector3>(); var c = new List<Color>(); var idx = new List<int>();
                    int spacing=N>=1000?3:2;
                    for (int y = ty * TileSize; y < (ty + 1) * TileSize; y += spacing)
                        for (int x = tx * TileSize; x < (tx + 1) * TileSize; x += spacing)
                        {
                            var t = map.T[y * N + x];
                            var local=map.Belt[y*N+x];float p = map.Relief[y*N+x]==Landform.Ford?0:TreeProb(t,local);
                            if (p <= 0f || rng.NextDouble() > p) continue;
                            var cp = new Vector2(x + (float)rng.NextDouble() * 2f, y + (float)rng.NextDouble() * 2f);
                            if (!map.Passable((int)cp.x, (int)cp.y) || map.Beach(map.Cell(cp)) || Vector2.Distance(cp, map.Start) < 4.7f) continue;
                            Vector3 w = map.ToWorld(cp);
                            bool pine=local==Biome.ConiferForest || (local==Biome.MixedForest && rng.NextDouble()<.43);
                            bool tropic=local==Biome.Jungle||local==Biome.TropicalForest;
                            bool umbrella=local==Biome.Savanna;
                            bool birch=!pine && (local==Biome.BirchForest||local==Biome.MixedForest);
                            float h=(tropic?10f:pine?8f:6f)+(float)rng.NextDouble()*(tropic?7f:4f);
                            if(local==Biome.Tundra)h*=.18f;
                            Color trunk=birch?new Color(.82f,.8f,.74f):new Color(.27f,.19f,.12f);
                            Color leaf=pine?new Color(.10f,.27f,.16f):tropic?new Color(.08f,.36f,.15f):umbrella?new Color(.46f,.48f,.17f):new Color(.36f,.52f,.20f);
                            float twist=Mathf.Repeat(x*.728f+y*.141f,6.283185f);
                            Color lc=leaf*(.84f+(float)rng.NextDouble()*.32f);lc.a=1;
                            lc=Color.Lerp(lc,new Color(.72f,.59f,.22f),(.5f+.5f*Mathf.Sin(twist))*(pine?.05f:.17f));
                            Cone(v,c,idx,w,h*.06f,h*(umbrella?.82f:.55f),trunk,4,false);
                            if(umbrella){
                                Vector3 top=w+Vector3.up*h*.76f;
                                Crown(v,c,idx,top,h*.55f,h*.18f,lc,twist);
                                Crown(v,c,idx,top+new Vector3(Mathf.Cos(twist),.24f,Mathf.Sin(twist))*h*.27f,h*.29f,h*.16f,lc*1.12f,twist+1);
                            }
                            else if (pine)
                                for(int lvl=0;lvl<4;lvl++)
                                    PineLayer(v,c,idx,w+new Vector3(.012f*lvl*Mathf.Sin(twist),.19f+.169f*lvl,.012f*lvl*Mathf.Cos(twist))*h,
                                        h*.32f*(1-.186f*lvl),h*.36f,lc*(.84f+.11f*lvl),twist+lvl*.48f);
                            else
                            {
                                Vector3 mid = w + Vector3.up * (h * 0.65f);
                                float rr = h * (tropic ? 0.34f : 0.28f);
                                for(int layer=0;layer<5;layer++){
                                    float ang=layer*2.4f+twist;
                                    var cp2=mid+new Vector3(Mathf.Cos(ang)*rr*.63f,(layer-2)*h*.073f,Mathf.Sin(ang)*rr*.63f);
                                    Color crown=lc*(.82f+layer*.095f);
                                    Crown(v,c,idx,cp2,rr*.76f,h*.24f,crown,ang);
                                }
                                Crown(v,c,idx,mid,rr,h*.41f,lc,twist);
                            }
                        }
                    if (v.Count == 0) continue;
                    var m = new Mesh { name = "Trees" };
                    if(v.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                    m.SetVertices(v); m.SetColors(c); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.UploadMeshData(true);
                    var go = new GameObject("Trees_" + tx + "_" + ty); go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.enabled = true;
                    treeTiles[ty * tileN + tx] = mr;
                }
        }

        void UpdateTreeTiles()
        {
            int N = map.N;
            for (int ty = 0; ty < tileN; ty++)
                for (int tx = 0; tx < tileN; tx++)
                {
                    var mr = treeTiles[ty * tileN + tx];
                    if (mr == null || mr.enabled) continue;
                    int cx = tx * TileSize + TileSize / 2, cy = ty * TileSize + TileSize / 2;
                    if (map.Explored[cy * N + cx] || map.Explored[(ty * TileSize) * N + tx * TileSize] ||
                        map.Explored[((ty + 1) * TileSize - 1) * N + (tx + 1) * TileSize - 1]) mr.enabled = true;
                }
        }

        // ================= Свет и погода =================
        void MakeRain()
        {
            var go = new GameObject("Rain");
            rain = go.AddComponent<ParticleSystem>();
            var main = rain.main; main.loop = true; main.startLifetime = 1.2f; main.startSpeed = 0f; main.startSize = 0.06f;
            main.startColor = new Color(0.8f, 0.86f, 0.95f, 0.55f); main.gravityModifier = 3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 6000;
            var em = rain.emission; em.rateOverTime = 0f;
            var sh = rain.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(90f, 1f, 90f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 5f; r.velocityScale = 0.03f;
            r.sharedMaterial = MaterialFactory.Line(new Color(0.8f, 0.86f, 0.95f, 0.6f));
            rain.Play();
        }

        void UpdateLight()
        {
            var cal = sim.Cal; float h = cal.HourOfDay; float dawn = cal.Dawn, dusk = cal.Dusk;
            float f = Mathf.Clamp01(Mathf.Min(h - (dawn - 0.7f), (dusk + 0.7f) - h) / 1.4f);
            bool day = h >= dawn && h < dusk;
            float dayT = day ? Mathf.InverseLerp(dawn, dusk, h) : 0f;
            float e = day ? Mathf.Lerp(10f, 58f, Mathf.Sin(dayT * Mathf.PI)) : 10f;
            float az = Mathf.Lerp(-90f, 90f, day ? dayT : 0.5f) * Mathf.Deg2Rad;
            float er = e * Mathf.Deg2Rad;
            Vector3 sunDir = new Vector3(Mathf.Cos(er) * Mathf.Sin(az), Mathf.Sin(er), Mathf.Cos(er) * Mathf.Cos(az)).normalized;
            Vector3 moonDir = new Vector3(0.3f, 0.6f, 0.4f).normalized;
            Vector3 dir = Vector3.Slerp(moonDir, sunDir, f);
            SunDir = dir;
            float low = 1f - Mathf.Clamp01((e - 10f) / 30f);
            Color sunC = Color.Lerp(new Color(1.0f, 0.95f, 0.85f), new Color(1.0f, 0.62f, 0.36f), low) * 1.05f;
            Color moonC = new Color(0.20f, 0.25f, 0.40f);
            Color sun = Color.Lerp(moonC, sunC, f);
            Color amb = Color.Lerp(new Color(0.07f, 0.09f, 0.16f), new Color(0.34f, 0.38f, 0.46f), f);
            Color fog = Color.Lerp(new Color(0.03f, 0.04f, 0.08f), Color.Lerp(new Color(0.66f, 0.74f, 0.82f), new Color(0.80f, 0.66f, 0.55f), low), f);
            if (sim.Weather != Weather.Clear)
            {
                float k = sim.Weather == Weather.Storm ? 0.55f : 0.75f;
                sun *= k; amb *= (k + 0.1f);
                fog = Color.Lerp(fog, new Color(0.42f, 0.45f, 0.48f) * Mathf.Lerp(0.2f, 1f, f), 0.6f);
            }
            sun.a = 1f; amb.a = 1f; fog.a = 1f;
            Shader.SetGlobalVector("_DR_SunDir", new Vector4(dir.x, dir.y, dir.z, 0));
            Shader.SetGlobalColor("_DR_SunColor", sun);
            Shader.SetGlobalColor("_DR_Ambient", amb);
            Shader.SetGlobalColor("_DR_FogColor", fog);
            Shader.SetGlobalVector("_DR_FogRange", new Vector4(500f, 2600f, 0, 0));
            skyColor = fog;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = fog; }
            if (rain != null && cam != null)
            {
                var em = rain.emission;
                em.rateOverTime = sim.Weather == Weather.Storm ? 2200f : sim.Weather == Weather.Rain ? 900f : 0f;
                rain.transform.position = cam.transform.position + Vector3.up * 25f;
            }
        }

        // ================= Объекты =================
        GameObject MakeObject(MapObject o)
        {
            var go = new GameObject(o.Kind + "_" + o.Id); go.transform.SetParent(root, false);
            var rnd = new Rng(o.Id * 17 + 3);
            float yaw = (float)rnd.NextDouble() * 360f;
            switch (o.Kind)
            {
                case ObjKind.BerryBush:
                    for(int j=0;j<3;j++){
                        float a=j*2.094f;
                        float x=Mathf.Cos(a)*.41f,z=Mathf.Sin(a)*.41f;
                        Oval(go.transform,j==0?Coat("607238"):Coat("3C632C"),x,.44f+j*.08f,z,1.08f,.96f,1.03f);
                        Oval(go.transform,Coat("A32835"),x*1.56f,.82f+j*.08f,z*1.56f,.21f,.19f,.21f);
                    }
                    break;
                case ObjKind.RootPlant:
                    Oval(go.transform,Coat("97834A"),0,.15f,0,.49f,.31f,.45f);
                    for(int j=0;j<4;j++){
                        float a=j*1.57f;
                        Oval(go.transform,j%2==0?Coat("728643"):Coat("577736"),.27f*Mathf.Sin(a),.31f,.27f*Mathf.Cos(a),.22f,.79f,.13f)
                            .localRotation=Quaternion.Euler(58,j*90,0);
                    }
                    break;
                case ObjKind.StoneCache:
                    for (int k = 0; k < 3; k++)
                    {
                        var s = MeshUtil.Prim(PrimitiveType.Cube, go.transform, new Color(0.50f, 0.50f, 0.48f) * (0.85f + 0.3f * (float)rnd.NextDouble()), new Vector3(0.8f, 0.5f, 0.7f) * (0.8f + (float)rnd.NextDouble() * 0.6f));
                        s.transform.localPosition = new Vector3((float)rnd.NextDouble() - 0.5f, 0.2f, (float)rnd.NextDouble() - 0.5f);
                        s.transform.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 90f, 0);
                    }
                    break;
                case ObjKind.BranchGroup:
                    for (int k = 0; k < 3; k++)
                    {
                        var s = MeshUtil.Prim(PrimitiveType.Cylinder, go.transform, new Color(0.36f, 0.25f, 0.15f), new Vector3(0.10f, 0.9f, 0.10f));
                        s.transform.localRotation = Quaternion.Euler(90, (float)rnd.NextDouble() * 180f, 0);
                        s.transform.localPosition = new Vector3((float)rnd.NextDouble() - 0.5f, 0.12f * k + 0.1f, (float)rnd.NextDouble() - 0.5f);
                    }
                    break;
                case ObjKind.BoughGroup:
                    if(sim.BrushMaterials){
                        for(int j=0;j<6;j++){
                            float angle=j*61f;
                            var stem=Piece(go.transform,PrimitiveType.Cylinder,new Color(.46f,.31f,.17f),
                                new Vector3(0,.36f,0),new Vector3(.09f,.66f,.09f));
                            stem.localRotation=Quaternion.Euler(57,angle,0);
                            var twig=Piece(stem,PrimitiveType.Cylinder,new Color(.65f,.45f,.23f),
                                new Vector3(0,.43f,0),new Vector3(.55f,.38f,.55f));
                            twig.localRotation=Quaternion.Euler(0,0,6);
                        }
                        break;
                    }
                    MeshUtil.Prim(PrimitiveType.Cube, go.transform, new Color(0.11f, 0.30f, 0.15f), new Vector3(1.8f, 0.35f, 1.3f)).transform.localPosition = Vector3.up * 0.2f;
                    break;
                case ObjKind.GrassTuft:
                    for (int k = 0; k < 3; k++)
                    {
                        var s = MeshUtil.Prim(PrimitiveType.Capsule, go.transform, new Color(0.76f, 0.68f, 0.30f), new Vector3(0.25f, 0.5f, 0.25f));
                        s.transform.localPosition = new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.6f, 0.45f, ((float)rnd.NextDouble() - 0.5f) * 0.6f);
                        s.transform.localRotation = Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 25f, 0, ((float)rnd.NextDouble() - 0.5f) * 25f);
                    }
                    break;
                case ObjKind.Log:
                    var l = MeshUtil.Prim(PrimitiveType.Cylinder, go.transform, new Color(0.38f, 0.27f, 0.17f), new Vector3(0.55f, 1.8f, 0.55f));
                    l.transform.localRotation = Quaternion.Euler(0, 0, 90); l.transform.localPosition = Vector3.up * 0.3f;
                    break;
                case ObjKind.Cave:
                    var cv = MeshUtil.Prim(PrimitiveType.Sphere, go.transform, new Color(0.17f, 0.15f, 0.13f), new Vector3(9f, 5f, 9f));
                    cv.transform.localPosition = Vector3.up * -0.5f;
                    MeshUtil.Prim(PrimitiveType.Sphere, go.transform, new Color(0.02f, 0.02f, 0.02f), new Vector3(3f, 2.8f, 2f)).transform.localPosition = new Vector3(0, 0.6f, -3.6f);
                    break;
            }
            go.transform.position = map.ToWorld(o.Pos);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        void UpdateObjects()
        {
            foreach (var o in map.Objects)
            {
                GameObject go;
                bool visible = map.IsExplored(o.Pos) && !o.Depleted && !sim.HiddenGrass(o) && !map.Flooded(map.Cell(o.Pos));
                if (!objGO.TryGetValue(o.Id, out go))
                {
                    if (!visible) continue;
                    go = MakeObject(o); objGO[o.Id] = go;
                }
                if (go.activeSelf != visible) go.SetActive(visible);
                if (o.Kind == ObjKind.RootPlant && visible)
                {
                    bool rec = sim.RootRecognized; var r = go.GetComponentInChildren<MeshRenderer>();
                    if (r != null) r.sharedMaterial = MaterialFactory.Solid(rec ? new Color(0.50f, 0.42f, 0.22f) : new Color(0.55f, 0.55f, 0.52f));
                }
            }
        }

        // ================= Жители и постройки =================
        Mesh grassBed;
        Transform MakeBed(Transform parent){
            if(!grassBed){
                var verts=new List<Vector3>();
                var colors=new List<Color>();
                var tris=new List<int>();
                var random=new System.Random(35);
                float R()=>(float)random.NextDouble();
                // Bundles of dry grass, with uneven ends and two transverse ties.
                void Bundle(Vector3 centre,Vector3 length,Vector3 width,float height,Color col){
                    int n=verts.Count;
                    for(int i=-1;i<=1;i+=2){
                        var end=centre+i*length;
                        verts.Add(end-width);verts.Add(end+Vector3.up*height);verts.Add(end+width);
                        colors.Add(col*.78f);colors.Add(col);colors.Add(col*.84f);
                    }
                    for(int i=0;i<2;i++){
                        int k=n+i;
                        tris.AddRange(new[]{k,k+3,k+1,k+1,k+3,k+4});
                    }
                }
                for(int i=0;i<40;i++){
                    var mid=new Vector3((i-19.5f)*.025f,.012f,-.09f+.07f*R());
                    Bundle(mid,new Vector3(.012f*(R()-.5f),0,1.14f+.083f*R()),Vector3.right*.022f,
                        .068f+.038f*R(),Color.Lerp(Coat("917232"),Coat("F3D488"),R()));
                }
                for(int i=-1;i<=1;i+=2)
                    Bundle(new Vector3(0,.098f,i*.84f),Vector3.right*.51f,Vector3.back*.026f,.022f,Coat("79532A"));
                grassBed=new Mesh{name="Grass bedding"};
                grassBed.SetVertices(verts);grassBed.SetColors(colors);grassBed.SetTriangles(tris,0);
                grassBed.RecalculateNormals();
            }
            var mat=Joint(parent,"Grass bed",new Vector3(0,1,-.365f));
            mat.localRotation=Quaternion.Euler(90,0,0);
            mat.gameObject.AddComponent<MeshFilter>().sharedMesh=grassBed;
            mat.gameObject.AddComponent<MeshRenderer>().sharedMaterial=MaterialFactory.Solid(Color.white,.17f);
            return mat;
        }

        void UpdateSettlers()
        {
            var ctrl=GetComponent<GameController>();float frame=ctrl.FrameFraction;
            ArrangeResidents(frame);
            foreach (var s in sim.Settlers)
            {
                GameObject go;
                if (!s.Alive) { if (setGO.TryGetValue(s.Id, out go) && go != null) { Destroy(go); setGO.Remove(s.Id); walkers.Remove(s.Id); } continue; }
                bool child = sim.IsChild(s);
                if (!setGO.TryGetValue(s.Id, out go) || go == null || walkers[s.Id].child!=child)
                {
                    if(go)Destroy(go);
                    go = new GameObject("Settler_" + s.Nick); go.transform.SetParent(root, false);
                    walkers[s.Id]=DressResident(go.transform,s,child);
                    setGO[s.Id] = go;
                }
                bool sleeping=s.State==SState.Sleeping;
                var home=sleeping?BedFor(s):null;
                go.transform.localScale=Vector3.one*(home==null?ModelScale(child):child?.76f:.97f);
                Vector2 drawn=VisibleCell(s);
                var rig=walkers[s.Id];
                var tick=s.HasPrevious?s.Pos-s.VisualPrevious:Vector2.zero;
                // Follow a detour around another resident without turning on tiny rounding errors.
                if(rig.initialized && s.State==SState.Walking && (drawn-rig.last).sqrMagnitude>1e-8f && (drawn-anchors[s.Id]).sqrMagnitude>1e-7f)
                    tick=drawn-rig.last;
                if(tick.sqrMagnitude>0)
                    rig.facing=Quaternion.LookRotation(new Vector3(tick.x,0,tick.y));
                float travelled=rig.initialized?Vector2.Distance(rig.last,drawn)*GameConfig.CellMeters:0;
                rig.last=drawn;rig.initialized=true;
                float scale=go.transform.localScale.x;
                bool walking=s.State==SState.Walking && tick.sqrMagnitude>0;
                if(walking)rig.phase=Mathf.Repeat(rig.phase+travelled*Mathf.PI/(.82f*scale),2*Mathf.PI);
                float swing=walking?Mathf.Sin(rig.phase):0;
                for(int j=0;j<2;j++){
                    float lift=walking?Mathf.Max(0,(j==0?-1:1)*Mathf.Cos(rig.phase)):0;
                    rig.knees[j].localRotation=Quaternion.Euler(32*lift,0,0);
                }
                PoseResident(rig,s,swing,(sim.Book.ticks+frame)*.25f);
                if(sleeping){
                    if(!rig.mat)rig.mat=MakeBed(go.transform);
                    rig.mat.localScale=new Vector3(home==null?1.31f:1,1,1);
                }
                if(rig.mat && rig.mat.gameObject.activeSelf!=sleeping)rig.mat.gameObject.SetActive(sleeping);
                if(rig.shadow.gameObject.activeSelf==sleeping)rig.shadow.gameObject.SetActive(!sleeping);
                Vector2 toward=anchors[s.Id]-drawn;
                if(s.State==SState.Working && toward.sqrMagnitude>.001f)
                    rig.facing=Quaternion.LookRotation(new Vector3(toward.x,0,toward.y));
                Vector3 p=map.ToWorld(drawn);
                var rotation=rig.facing;
                if(sleeping){
                    if(home!=null)p.y=map.ToWorld(home.Pos).y;
                    rotation=(home!=null?home.Orientation:rig.facing)*Quaternion.Euler(-90,0,0);
                    p+=Vector3.up*(.365f*scale)-rotation*Vector3.up*scale;
                }else p.y+=.025f;
                go.transform.SetPositionAndRotation(p,rotation);
            }
        }

        void UpdateBuildings()
        {
            foreach (var b in sim.Camp.Buildings)
            {
                GameObject go;
                if (!bldGO.TryGetValue(b.Id, out go))
                {
                    go = new GameObject("Building_" + b.Kind); go.transform.SetParent(root, false);
                    go.transform.position = map.ToWorld(b.Pos);
                    if (b.Kind == BuildingKind.Shelter)
                    {
                        DressShelter(go.transform,b);
                    }
                    else
                    {
                        for (int k = 0; k < 7; k++)
                        {
                            float a = k * Mathf.PI * 2f / 7f;
                            var st = MeshUtil.Prim(PrimitiveType.Sphere, go.transform, new Color(0.45f, 0.45f, 0.43f), new Vector3(0.55f, 0.4f, 0.5f));
                            st.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.9f, 0.15f, Mathf.Sin(a) * 0.9f);
                        }
                        for(int j=0;j<3;j++){
                            Vector3 d=Quaternion.Euler(0,j*60,0)*Vector3.forward*.73f;
                            Vector3 y=Vector3.up*(.14f+.095f*j);
                            Bone(go.transform,Coat("4C301D"),y-d,y+d,.185f);
                        }
                        var flame=Joint(go.transform,"Flame",Vector3.up*.21f);
                        for(int j=0;j<6;j++){
                            float a=j*1.2566f;
                            float r=j==5?0:.54f;
                            var tongue=MeshUtil.ConeGO(flame,j==5?Coat("FFDA69"):Coat("E65516"),j==5?.61f:.4f,j==5?1:.52f+.12f*(j%3),.69f);
                            tongue.transform.localPosition=new Vector3(r*Mathf.Cos(a),0,r*Mathf.Sin(a));
                            tongue.transform.localRotation=Quaternion.Euler(9*Mathf.Sin(a),0,-13*Mathf.Cos(a));
                        }
                    }
                    bldGO[b.Id] = go;
                }
                if (b.Kind == BuildingKind.Shelter)
                {
                    var tent = go.transform.Find("Tent");
                    if (tent != null)
                    {
                        float k = b.Done ? 1f : 0.25f + 0.75f * b.Progress;
                        tent.localScale = new Vector3(1,k,1);
                    }
                }
                else
                {
                    var fl = go.transform.Find("Flame");
                    if (fl != null){fl.gameObject.SetActive(b.Done && b.Lit); fl.localScale=new Vector3(.59f,1.3f+.3f*Mathf.Sin(Time.time*11),.59f);}
                }
            }
        }

        readonly Dictionary<int,Vector2> lastHerdPos=new Dictionary<int,Vector2>();
        internal HerdArea SelectedRange;
        void UpdateHerds()
        {
            foreach (var h in map.Herds)
            {
                LineRenderer lr;
                if(h==SelectedRange && (!h.Confirmed || h.Count<=0))SelectedRange=null;
                bool show=h==SelectedRange;
                if (!herdLR.TryGetValue(h.Id, out lr))
                {
                    if (!show) continue;
                    lr = MakeLine("Herd_" + h.Id, new Color(0.95f, 0.78f, 0.35f, 0.95f), 0.5f, 56);
                    SetCircle(lr, h.Center, h.Radius, 1.2f);
                    herdLR[h.Id] = lr;
                }
                if(show && (!lastHerdPos.TryGetValue(h.Id,out var last) || last!=h.Center)){
                    SetCircle(lr,h.Center,h.Radius,1.2f);
                    lastHerdPos[h.Id]=h.Center;
                }
                lr.enabled=show;
                if(show)lr.widthMultiplier=Mathf.Clamp(GetComponent<GameController>().Dist/120f,1f,10f);
            }
        }

        void UpdateZone()
        {
            if (zoneGO == null)
            {
                zoneGO = new GameObject("Zone"); zoneGO.transform.SetParent(root, false);
                zoneMesh = new Mesh { name = "Zone", indexFormat = IndexFormat.UInt32 };
                zoneGO.AddComponent<MeshFilter>().sharedMesh = zoneMesh;
                zoneGO.AddComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Line(Color.white);
            }
            if (!ZoneDirty) return;
            ZoneDirty = false;
            zoneMesh.Clear();
            if (ZoneCells == null || ZoneCells.Count == 0) { zoneGO.SetActive(false); return; }
            zoneGO.SetActive(true);
            int N = map.N; float cm = GameConfig.CellMeters;
            var v = new List<Vector3>(); var c = new List<Color>(); var idx = new List<int>();
            Color col = new Color(1f, 0.88f, 0.35f, 0.38f);
            foreach (int cell in ZoneCells)
            {
                int x = cell % N, y = cell / N;
                int b = v.Count;
                v.Add(new Vector3(x * cm, map.HeightAt(x, y) + 0.5f, y * cm));
                v.Add(new Vector3(x * cm, map.HeightAt(x, y + 1) + 0.5f, (y + 1) * cm));
                v.Add(new Vector3((x + 1) * cm, map.HeightAt(x + 1, y) + 0.5f, y * cm));
                v.Add(new Vector3((x + 1) * cm, map.HeightAt(x + 1, y + 1) + 0.5f, (y + 1) * cm));
                for (int k = 0; k < 4; k++) c.Add(col);
                idx.Add(b); idx.Add(b + 1); idx.Add(b + 2); idx.Add(b + 2); idx.Add(b + 1); idx.Add(b + 3);
            }
            zoneMesh.SetVertices(v); zoneMesh.SetColors(c); zoneMesh.SetTriangles(idx, 0);
        }

        void UpdateGhost()
        {
            foreach (Transform ch in ghost.transform) Destroy(ch.gameObject);
            if (GhostRecipe == null) return;
            Color col = GhostValid ? new Color(0.4f, 0.9f, 0.4f) : new Color(0.9f, 0.3f, 0.25f);
            if (GhostRecipe.Kind == BuildingKind.Shelter) MeshUtil.ConeGO(ghost.transform, col, 2.8f, 3.0f);
            else MeshUtil.Prim(PrimitiveType.Cylinder, ghost.transform, col, new Vector3(1.8f, 0.15f, 1.8f));
            ghost.transform.position = map.ToWorld(GhostCell);
        }

        Recipe lastGhostRecipe; bool lastGhostValid; Vector2 lastGhostCell;

        void LateUpdate()
        {
            if (sim == null) return;
            UpdateLight();
            if(campField)campField.enabled=!(sim.Setup.Biome==Biome.Tundra && sim.Season==SeasonId.Winter);
            if (sim.Season != seasonSeen) { seasonSeen = sim.Season; recolorNow = true; }
            recolorCd -= Time.unscaledDeltaTime;
            if ((map.ExploredVersion != exploredSeen && recolorCd <= 0f) || recolorNow)
            {
                exploredSeen = map.ExploredVersion; recolorNow = false; recolorCd = 0.4f;
                Recolor(); UpdateTreeTiles();
            }
            UpdateObjects(); UpdateSettlers(); ClearBuildingGround(); UpdateBuildings(); UpdateHerds(); UpdateAnimals(); UpdateZone();

            if (GhostRecipe != lastGhostRecipe || GhostValid != lastGhostValid || GhostCell != lastGhostCell)
            { lastGhostRecipe = GhostRecipe; lastGhostValid = GhostValid; lastGhostCell = GhostCell; UpdateGhost(); }

            brush.enabled = ShowBrush;
            if (ShowBrush) SetCircle(brush, BrushCell, BrushRadius, 0.8f);

            bool sel = false;
            if (SelSettler != null && SelSettler.Alive) { SetCircle(selRing, VisibleCell(SelSettler), BodyRadius(SelSettler)/GameConfig.CellMeters, 0.3f); sel = true; }
            else if (SelBuilding != null) { SetCircle(selRing, SelBuilding.Pos, 3.5f / 1f * 0.5f + 0.8f, 0.3f); sel = true; }
            else if (SelObject != null) { SetCircle(selRing, SelObject.Pos, 1.2f, 0.3f); sel = true; }
            selRing.enabled = sel;

            beacon.enabled = HasBeacon;
            if (HasBeacon)
            {
                Vector3 w = map.ToWorld(BeaconCell);
                beacon.SetPosition(0, w); beacon.SetPosition(1, w + Vector3.up * 40f);
            }
        }
    }
}
