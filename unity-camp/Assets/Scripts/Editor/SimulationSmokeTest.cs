#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Rng = System.Random;

namespace DalnyRubezh.EditorTools
{
    /// <summary>
    /// Меню «Мы были племенем»: проверка гарантий карты и пробный прогон симуляции с простым авто-игроком.
    /// Авто-игрок только ставит задачи (зоны, разведку, постройки) - исполнителей, как и в игре, выбирают жители.
    /// </summary>
    public static class SimulationSmokeTest
    {
        [MenuItem("Мы были племенем/Проверка половодья")]
        public static void RunFlood() => GameSim.CheckFlood();

        [MenuItem("Мы были племенем/Проверка стад")]
        public static void RunHerds() => GameSim.CheckHerds();
        [MenuItem("Мы были племенем/Проверка хищников")]
        public static void RunPredators() => GameSim.CheckPredators();

        public static void RunBowls()=>GameSim.CheckBowls();
        public static void RunYear()=>GameSim.CheckYear();
        public static void RunSurvival()=>GameSim.CheckSurvival();
        public static void RunWinter()=>GameSim.CheckWinter();
        public static void RunDryShelter()=>GameSim.CheckDryShelter();
        public static void RunHousing(){
            int oldOK=0,count=0;
            var plans=new HashSet<int>();
            foreach(var region in WorldMap.Regions){
                for(int seed=1;seed<=6;seed++){
                    var g=GameSim.Create(new GameSetup{Biome=region,Seed=seed});
                    var m=g.Map;
                    var recipe=Recipe.Shelter;
                    plans.Add(m.Housing.Id);
                    if(g.Missing(recipe).Count==0 || g.TryPlace(recipe,m.Start)==null)
                        throw new System.Exception("HOUSING_FAIL free build");
                    foreach(var o in m.Objects){
                        if(!m.Reach[m.Cell(o.Pos)] || !m.IsExplored(o.Pos) || Vector2.Distance(o.Pos,m.Start)>GameConfig.StartVision)continue;
                        switch(o.Kind){
                            case ObjKind.Log:g.Camp.Add(Item.Logs,o.Units);break;
                            case ObjKind.BoughGroup:g.Camp.Add(Item.Boughs,o.Units);break;
                            case ObjKind.StoneCache:g.Camp.Add(Item.Stones,o.Units);break;
                            case ObjKind.BranchGroup:g.Camp.Add(Item.Branches,o.Units);break;
                            case ObjKind.GrassTuft:g.Camp.Add(Item.DryGrass,o.Units);break;
                        }
                    }
                    if(g.Camp.Get(Item.Logs)>=12 && g.Camp.Get(Item.Boughs)>=18 && g.Camp.Get(Item.DryGrass)>=12)oldOK++;
                    var before=new Dictionary<Item,float>(g.Camp.Stock);
                    for(int i=-1;i<=1;i++){
                        string err=g.TryPlace(recipe,m.Start+new Vector2(i*4,0));
                        if(err!=null)throw new System.Exception("HOUSING_FAIL "+region+" "+seed+" "+err);
                    }
                    foreach(var it in g.Materials(recipe))
                        if(g.Camp.Get(it.Item)!=before[it.Item]-it.Qty*3)throw new System.Exception("HOUSING_FAIL wrong cost");
                    if(g.Camp.Get(Item.Branches)<10 || g.Camp.Get(g.Tinder)<4 || g.Camp.Get(Item.Stones)<4)
                        throw new System.Exception("HOUSING_FAIL fire "+region+" "+seed);
                    count++;
                }
            }
            Debug.Log("HOUSING_OK maps "+count+" old "+oldOK+" plans "+plans.Count);
            GameSim.CheckHousingReplay();
        }

        public static void RunHeadwaters(){
            int maps=0,heads=0,channels=0;
            foreach(var region in WorldMap.Regions)for(int seed=1;seed<=4;seed++){
                var m=WorldMap.Generate(seed,region,false,seed==4?800:600);
                var errors=m.Validate();
                if(errors.Count>0)throw new System.Exception("RIVER_FAIL "+region+" "+seed+" "+string.Join(",",errors));
                maps++;
                foreach(var p in m.Springs){
                    if(m.Relief[m.Cell(p)]!=Landform.Lake)throw new System.Exception("RIVER_FAIL dry head");
                    heads++;
                }
                int n=m.N;
                bool[] seen=new bool[n*n];
                var queue=new Queue<int>();
                void Visit(int i){
                    if(seen[i])return;
                    var land=m.Relief[i];
                    if(land!=Landform.Ford && land!=Landform.River && land!=Landform.Lake)return;
                    seen[i]=true;queue.Enqueue(i);
                }
                for(int i=0;i<n;i++){Visit(i);Visit(n*n-1-i);Visit(i*n);Visit(i*n+n-1);}
                while(queue.Count>0){
                    int i=queue.Dequeue();
                    if(i%n>0)Visit(i-1);
                    if(i%n<n-1)Visit(i+1);
                    if(i>=n)Visit(i-n);
                    if(i<n*n-n)Visit(i+n);
                }
                for(int i=0;i<n*n;i++)if(m.Relief[i]==Landform.River || m.Relief[i]==Landform.Ford){
                    if(!seen[i])throw new System.Exception("RIVER_FAIL disconnected "+region+" "+seed+" "+i);
                    channels++;
                }
            }
            Debug.Log("RIVER_OK maps "+maps+" heads "+heads+" cells "+channels);
        }

        public static void RunRaidReplay(){
            var g=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.Steppe});
            var rng=new Rng(1);
            g.ChangeSpoilage(false);
            g.ToggleFish();
            while(g.Cal.DayNumber<=23 && g.Result==Outcome.Playing && g.Pack.Attempts==0){
                Auto(g,rng);
                g.Advance(g.Book.ticks+240);
            }
            if(g.Pack.Stage!=RaidStage.Approaching)throw new System.Exception("PRED_FAIL day "+g.Cal.DayNumber+" "+g.Result+" "+g.Pack.Stage);
            var file=System.IO.Path.Combine(Application.temporaryCachePath,"mid-raid-v9.json");
            g.Book.Write(file);
            var replay=Chronicle.Read(file);
            for(int i=0;i<240;i++){
                if(g.Pack.Stage!=replay.Pack.Stage || g.Pack.Position!=replay.Pack.Position ||
                    g.TrialPassed!=replay.TrialPassed || g.Camp.Food.Total!=replay.Camp.Food.Total)
                    throw new System.Exception("PRED_FAIL replay "+i);
                g.Advance(g.Book.ticks+4);replay.Advance(replay.Book.ticks+4);
            }
            Debug.Log("PRED_REPLAY day "+g.Cal.DayNumber+" stolen "+g.Pack.Stolen+" stage "+g.Pack.Stage);
        }
        public static void RunDesert(){
            foreach(int version in new[]{4,5}){
                long wet=0,total=0;int rivers=0,bad=0;
                for(int seed=1;seed<=40;seed++){
                    var m=WorldMap.Generate(seed,Biome.Desert,false,seed%10==0?WorldMap.VastSize:WorldMap.StandardSize,version);
                    var errors=m.Validate();
                    if(!m.NearestKnownShore(m.Start,out var bank)||!m.FindPath(m.Start,bank,new PathInfo()))errors.Add("shore");
                    bool river=false;
                    foreach(var tile in m.Relief){
                        if(tile==Landform.River||tile==Landform.Ford)river=true;
                        else if(tile!=Landform.Lake)continue;
                        wet++;
                    }
                    if(river)rivers++;
                    if(version==5 && (m.IndependentRiver||m.Springs.Count>1))errors.Add("extra river");
                    if(errors.Count>0){bad++;Debug.Log("DESERT "+seed+" "+string.Join(",",errors));}
                    total+=m.N*m.N;
                }
                Debug.Log("DESERT v"+version+" rivers "+rivers+"/40 water % "+100.0*wet/total+" failures "+bad);
                if(version==5&&(bad>0||rivers>10||rivers==0))throw new System.Exception("Desert regression");
            }
        }
        [MenuItem("Мы были племенем/Проверка карт (9 биомов × 15 seed)")]
        public static void RunMaps()
        {
            GameSim.CheckTravel();int twins=0,branches=0,headwaters=0,cats=0;var animals=new HashSet<Species>();var zones=new HashSet<Biome>(); int flat=0,lakeOnly=0,riverOnly=0,large=0;var peaks=new int[4];var starts=new HashSet<Vector2>();int[] quadrants=new int[4];
            var sb = new StringBuilder("Биом | seed | проблемы\n"); int bad = 0, total = 0;
            for (int b = 0; b < WorldMap.Regions.Length; b++)
                for (int seed = 1; seed <= 15; seed++)
                {
                    int size=seed==15?WorldMap.VastSize:seed==14?WorldMap.WideSize:(b+seed)%2==0?WorldMap.StandardSize:WorldMap.LargeSize;
                    int code=seed+15*b;var m=WorldMap.Generate(code,WorldMap.Regions[b],seed%2==1,size); total++;
                    if(size==WorldMap.LargeSize)large++;
                    var p = m.Validate();
                    if(m.IndependentRiver){twins++;Debug.Log("TWIN "+code+" size "+size);}
                    if(m.Springs.Count>0)headwaters++;
                    if(m.Springs.Count>1)branches++;
                    foreach(var spring in m.Springs)if(m.T[m.Cell(spring)]!=TerrainType.Water)p.Add("Сухой исток");
                    if(m.CatDen.HasValue)cats++;
                    if(m.Herds.Count==0)p.Add("Нет стад");
                    foreach(var h in m.Herds){animals.Add(h.Species);if(!m.Habitat(h.Species,m.Cell(h.Center)))p.Add("Ареал");}
                    zones.UnionWith(m.Belt);
                    starts.Add(m.Start);quadrants[(m.Start.x>=m.N/2?1:0)+(m.Start.y>=m.N/2?2:0)]++;
                    if(seed==1||seed==2||seed==3)Debug.Log("SPAWN "+b+" "+seed+" "+m.Start);
                    for(int y=-6;y<=6;y++)for(int x=-6;x<=6;x++)if(!m.Passable((int)m.Start.x+x,(int)m.Start.y+y))p.Add("Небезопасный старт");
                    Vector2 bank;
                    if(!m.NearestKnownShore(m.Start,out bank)||!m.FindPath(m.Start,bank,new PathInfo()))p.Add("Нет пути за водой");
                    if(!m.Objects.Exists(o=>o.Kind==ObjKind.BerryBush&&m.IsExplored(o.Pos)))p.Add("Нет ягод на старте");
                    if(!m.Objects.Exists(o=>o.Kind==ObjKind.BranchGroup&&m.IsExplored(o.Pos)))p.Add("Нет веток на старте");
                    if(!m.WaterKnown)p.Add("Нет видимого берега");
                    if(!m.Passable((int)m.Start.x,(int)m.Start.y))p.Add("Старт в воде");
                    var types=new HashSet<Landform>(m.Relief);
                    bool hasRiver=types.Contains(Landform.River),hasLake=types.Contains(Landform.Lake);
                    if(!hasLake&&!hasRiver)p.Add("Нет водоёма");
                    if(!hasRiver)lakeOnly++;
                    if(!hasLake)riverOnly++;
                    if(hasRiver&&!types.Contains(Landform.Ford))p.Add("Нет брода");
                    int peak=0;
                    for(int i=1;i<m.H.Length;i++)if(m.H[i]>m.H[peak])peak=i;
                    if(!types.Contains(Landform.Ridge)&&!types.Contains(Landform.Gorge))flat++;
                    else peaks[(peak%size>=size/2?1:0)+(peak/size>=size/2?2:0)]++;
                    if(b==0 || code==17)Debug.Log("WORLD "+code+" size "+size+" ranges "+m.RangeCount+" peak "+m.H[peak]+" river "+hasRiver+" lake "+hasLake);
                    if(new HashSet<Biome>(m.Belt).Count<2)p.Add("Нет зон");
                    if(m.Herds.Exists(h=>!m.Reach[m.Cell(h.Center)]))p.Add("Недоступное стадо");
                    foreach(var o in m.Objects)if(!m.Reach[m.Cell(o.Pos)]){p.Add("Ресурс вне зоны доступа");break;}
                    if (p.Count > 0) { bad++; sb.AppendLine(Loc.BiomeName(WorldMap.Regions[b]) + " | " + code + " | " + string.Join("; ", p.ToArray())); }
                }
            Debug.Log("HABITATS independent "+twins+" springs "+headwaters+" multiple "+branches+" cats "+cats+" species "+animals.Count+" zones "+zones.Count);
            Debug.Log("LANDS flat "+flat+" lakeOnly "+lakeOnly+" riverOnly "+riverOnly+" large "+large+" peakQuadrants "+string.Join(",",peaks));
            if(flat==0||flat==total||lakeOnly==0||riverOnly==0||System.Array.Exists(peaks,p=>p==0))Debug.LogError("DIVERSITY_FAIL");
            Debug.Log("STARTS "+starts.Count+" quadrants "+string.Join(",",quadrants));
            sb.AppendLine("Проверено карт: " + total + ", с проблемами: " + bad);
            Debug.Log(sb.ToString());
        }

        [MenuItem("Мы были племенем/Пробный прогон 30 дней (9 биомов × 3 seed)")]
        public static void RunSim()
        {
            var sb = new StringBuilder("Биом | seed | исход | день | погибло | пища | огонь | укрытий | испытание\n");
            for (int b = 0; b < WorldMap.Regions.Length; b++)
            {
                var prof = ClimateProfile.Get(WorldMap.Regions[b]);
                for (int seed = 1; seed <= 3; seed++)
                {
                    var g = GameSim.Create(new GameSetup { Biome = WorldMap.Regions[b], StartSeason = prof.Cycle[0].Season, Seed = seed, Population = 11, Children = 1 });
                    var rng = new Rng(seed);
                    int guard = 0;
                    while (g.Result == Outcome.Playing && g.Cal.DayNumber <= 30 && guard++ < 20000)
                    {
                        if (guard % 24 == 1) Auto(g, rng);
                        g.Step(5f);
                    }
                    int shelters = 0; foreach (var x in g.Camp.Buildings) if (x.Kind == BuildingKind.Shelter && x.Done) shelters++;
                    sb.AppendLine(Loc.BiomeName(WorldMap.Regions[b]) + " | " + seed + " | " + g.Result + " | " + g.Cal.DayNumber + " | " + g.Deaths + " | " +
                                  g.Camp.Food.Total.ToString("0") + " | " + g.FireMastered + " | " + shelters + " | " + g.TrialPassed);
                }
            }
            Debug.Log(sb.ToString());
        }

        static void Auto(GameSim g, Rng r)
        {
            int gather = 0, scout = 0, hunt = 0;
            foreach (var t in g.Tasks) { if (!t.Active) continue; if (t.Kind == TaskKind.Gather) gather++; else if (t.Kind == TaskKind.Scout) scout++; else if (t.Kind == TaskKind.Hunt) hunt++; }
            string err; int N = g.Map.N;
            if (gather < 2)
            {
                int ox = r.Next(-25, 26), oy = r.Next(-25, 26);
                int cx = (int)g.Camp.Pos.x + ox, cy = (int)g.Camp.Pos.y + oy;
                var cells = new HashSet<int>();
                for (int y = cy - 30; y < cy + 30; y++) for (int x = cx - 30; x < cx + 30; x++) if (g.Map.In(x, y)) cells.Add(y * N + x);
                g.CreateGather(cells, out err);
            }
            if (scout == 0 && g.Cal.DayNumber <= 8)
            {
                float a = (float)(r.NextDouble() * Mathf.PI * 2f), d = 60f + (float)r.NextDouble() * 90f;
                var dest = g.Camp.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                dest.x = Mathf.Clamp(dest.x, 5f, N - 5f); dest.y = Mathf.Clamp(dest.y, 5f, N - 5f);
                g.CreateScout(dest, out err);
            }
            int shelters = 0, fires = 0;
            foreach (var b in g.Camp.Buildings) { if (b.Kind == BuildingKind.Shelter) shelters++; else fires++; }
            if (shelters < 3 && g.Missing(Recipe.Shelter).Count == 0)
            {
                float a = shelters * 2.1f; var pos = g.Camp.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 9f;
                g.TryPlace(Recipe.Shelter, pos);
            }
            if (fires == 0 && g.FireMastered && g.Missing(Recipe.Campfire).Count == 0) g.TryPlace(Recipe.Campfire, g.Camp.Pos + new Vector2(4f, 3f));
            if (hunt == 0)
                foreach (var h in g.Map.Herds)
                    if (h.Confirmed && h.Count > 0 && (h.Species == Species.Hare || h.Species == Species.Deer)) { g.CreateHunt(h, out err); break; }
        }
    }
}
#endif
