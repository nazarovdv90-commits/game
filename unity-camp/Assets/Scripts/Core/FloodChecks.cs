#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DalnyRubezh
{
    public partial class GameSim
    {
        public static void CheckFlood()
        {
            void Check(bool ok,string name){if(!ok)throw new System.Exception("FLOOD_FAIL "+name);}
            int cut=0, trips=0, lakes=0, floodMaps=0, reroutes=0;
            var kinds=new HashSet<string>();
            for(int seed=1;seed<=25;seed++){
                var region=seed<=16 || seed==25 ? Biome.BirchForest : WorldMap.Regions[(seed-16)%9];
                int code=seed==25?35:seed;
                var setup=new GameSetup{Seed=code,Biome=region,Southern=seed%2==0,
                    StartSeason=ClimateProfile.Get(region).Cycle[0].Season,Size=seed==24?1200:600};
                var g=Create(setup);var m=g.Map;var route=new PathInfo();
                var dry=(TerrainType[])m.T.Clone();var reach=(bool[])m.Reach.Clone();var bank=m.Shore.ToArray();
                if(!m.SeasonalWater){g.SeasonalFlood();Check(m.FloodStage==0,"desert");continue;}
                bool river=m.Relief.Contains(Landform.River);
                if(!river)lakes++;else kinds.Add(m.Waterscape);
                m.SetWater(1);
                int rise=m.FloodedCells;
                Check(rise>0 && m.WaterKnown && !m.CutOff(m.Start),"rise "+seed);
                m.SetWater(2);floodMaps++;
                Check(m.FloodedCells>rise && m.WaterKnown,"peak "+seed);
                Check(m.NearestKnownShore(m.Start,out var shore) && m.FindPath(m.Start,shore,route),"shore");
                int closed=0, isolated=0;
                for(int i=0;i<m.T.Length;i++){
                    if(m.Relief[i]==Landform.Ford){closed++;Check(m.Flooded(i) && !m.Reach[i],"ford");}
                    if(m.CutOff(i) && !m.Flooded(i))isolated++;
                    if(m.Flooded(i))Check(!m.Reach[i],"wet reach");
                }
                Check(!river || closed>0,"crossing");
                var resource=m.Objects.Find(o=>o.Kind!=ObjKind.Cave && m.Flooded(m.Cell(o.Pos)));
                var stranded=m.Objects.Find(o=>o.Kind!=ObjKind.Cave && m.CutOff(o.Pos) && !m.Flooded(m.Cell(o.Pos)));
                var bend=m.Objects.Find(o=>!m.CutOff(o.Pos) && Vector2.Distance(m.Start,o.Pos)>35 && Vector2.Distance(m.Start,o.Pos)<100);
                if(stranded!=null)cut++;
                Debug.Log("NETWORK "+code+" "+m.Waterscape+" rise "+rise+" peak "+m.FloodedCells+" isolated "+isolated);
                m.SetWater(0);
                if(resource!=null){
                    trips++;m.Reveal(resource.Pos,2);
                    var t=g.CreateGather(new HashSet<int>{m.Cell(resource.Pos)},out var err);
                    var s=g.Settlers[2];Check(t!=null && g.BeginGather(s,t,resource),"assign "+err);
                    var carrier=g.Settlers[3];float stock=g.Camp.Get(Item.Branches);
                    if(stranded!=null){
                        carrier.Pos=stranded.Pos;carrier.Carry[Item.Branches]=3;
                        g.StartDeliver(carrier);
                    }
                    var walker=g.Settlers[4];
                    if(bend!=null)Check(g.StartWalk(walker,bend.Pos,Arrive.RestSpot),"walk");
                    g.ChangeWater(2);g.UpdateTasks();
                    if(bend!=null){
                        Check(walker.State==SState.Walking && walker.Path.Last()==bend.Pos && walker.Path.All(p=>m.Reach[m.Cell(p)]),"reroute");
                        reroutes++;
                    }
                    Check(t.Active && t.Status==TaskStatus.Paused && t.Block==WorldMap.NoRoute && resource.ClaimedBy==-1 && !g.AnyAvailable(t),"pause");
                    Check(!m.FindPath(m.Start,resource.Pos,route) && route.Detour==WorldMap.NoRoute,"blocked path");
                    Check(!g.PreviewScout(resource.Pos,route,out _,out _,out var why) && why==WorldMap.NoRoute,"scout");
                    if(stranded!=null){
                        g.UpdateSettler(carrier,15);
                        Check(carrier.Stranded && carrier.Pos==stranded.Pos && g.Camp.Get(Item.Branches)==stock,"cargo");
                    }
                    g.ChangeWater(1);g.ChangeWater(0);
                    Check(g.AnyAvailable(t) && t.Active && g.BeginGather(s,t,resource),"resume");
                    if(stranded!=null){
                        Check(!carrier.Stranded && carrier.State==SState.Walking && carrier.Next==Arrive.Deliver,"cargo resumed");
                        g.MoveStep(carrier,100000);g.UpdateWorking(carrier,2);
                        Check(g.Camp.Get(Item.Branches)==stock+3 && !carrier.Carrying,"cargo received");
                    }
                }
                Check(m.T.SequenceEqual(dry) && m.Reach.SequenceEqual(reach) && m.Shore.SequenceEqual(bank),"restoration");
            }
            Check(cut>0 && trips>0 && lakes>0 && kinds.Count==6 && reroutes>0,"coverage "+kinds.Count);
            foreach(var region in new[]{Biome.Tundra,Biome.Savanna,Biome.BirchForest,Biome.Desert}){
                var prof=ClimateProfile.Get(region);
                var g=Create(new GameSetup{Seed=27,Biome=region,StartSeason=prof.Cycle.Last().Season,Southern=true});
                int warnings=0,peaks=0;
                for(int day=0;day<720;day++){
                    g.Cal.Minutes=day*1440;g.SeasonalFlood();
                    if(g.FloodWarning)warnings++;
                    if(g.Map.FloodStage==2){peaks++;Check(g.Cal.BaseSeason==SeasonId.Spring || g.Cal.BaseSeason==SeasonId.Wet,"season");}
                }
                Check(peaks==(region==Biome.Desert?0:2) && warnings==peaks*2,"cycle "+region);
            }
            for(int version=2;version<=6;version++){
                var g=Create(new GameSetup{Seed=27,WorldVersion=version,Size=version==2?400:600});
                for(int day=0;day<20;day++){g.Cal.Minutes=day*1440;g.SeasonalFlood();}
                Check(g.Map.WaterRevision==0,"legacy "+version);
            }
            var test=Create(new GameSetup{Seed=14,Biome=Biome.BirchForest,StartSeason=SeasonId.Spring});
            var zone=new HashSet<int>(test.Map.Objects.Where(o=>test.Map.IsExplored(o.Pos)).Select(o=>test.Map.Cell(o.Pos)));
            test.CreateGather(zone,out _);test.ToggleFish();
            test.Advance(5*5760);
            Check(test.Map.FloodStage==2,"peak simulation day "+test.Cal.DayNumber);
            var file=System.IO.Path.Combine(Application.temporaryCachePath,"flood-v7-test.json");
            test.Book.Write(file);
            var copy=Chronicle.Read(file);
            void Same(){
                Check(test.Map.T.SequenceEqual(copy.Map.T) && test.Map.Reach.SequenceEqual(copy.Map.Reach)
                    && test.Camp.Food.Total==copy.Camp.Food.Total && test.Map.FloodStage==copy.Map.FloodStage
                    && test.Settlers.Select(s=>s.Pos).SequenceEqual(copy.Settlers.Select(s=>s.Pos)),"replay");
            }
            Same();
            test.Advance(7*5760);copy.Advance(7*5760);Same();
            Check(copy.Map.FloodStage==0 && copy.Cal.DayNumber==8,"end simulation "+copy.Cal.DayNumber);
            Debug.Log("FLOOD_REPLAY day "+copy.Cal.DayNumber+" people "+copy.Alive);
            Debug.Log("FLOOD_OK maps "+floodMaps+" disconnected "+cut+" tasks "+trips+" route checks "+reroutes+" patterns "+kinds.Count);
        }
    }
}
#endif
