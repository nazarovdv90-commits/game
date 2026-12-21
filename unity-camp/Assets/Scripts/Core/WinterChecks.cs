#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
namespace DalnyRubezh {
 public partial class GameSim {
    public static void CheckWinter(){
        foreach(int version in new[]{11,12})
        for(int seed=1;seed<=8;seed++){
            var g=Create(new GameSetup{Seed=seed,Biome=Biome.Tundra,StartSeason=SeasonId.Winter,WorldVersion=version});
            var zone=new HashSet<int>();
            foreach(var o in g.Map.Objects)if(g.Map.InCampZone(o.Pos))zone.Add(g.Map.Cell(o.Pos));
            g.CreateGather(zone,out _);g.ToggleFish();
            bool fire=false;int huts=0;
            var offsets=new[]{Vector2.right,Vector2.up,Vector2.down};
            while(g.Result==Outcome.Playing && g.Cal.DayNumber<=8){
                g.Advance(g.Book.ticks+120);
                if(!fire && g.Missing(Recipe.Campfire).Count==0)
                    fire=g.TryPlace(Recipe.Campfire,g.Map.Start-Vector2.right*4)==null;
                if(huts<3 && g.Missing(Recipe.Shelter).Count==0 &&
                    g.TryPlace(Recipe.Shelter,g.Map.Start+offsets[huts]*4)==null) huts++;
                foreach(var t in g.Tasks)if(t.Kind==TaskKind.Build && t.Priority!=2)g.SetPriority(t,2);
            }
            if(version==12 && (g.Result!=Outcome.Playing || g.Settlers.Exists(s=>s.DeathCause=="голод")))
                throw new System.Exception("WINTER opening seed "+seed);
            int hunger=g.Settlers.FindAll(s=>s.DeathCause=="голод").Count;
            Debug.Log($"WINTER v{version} seed{seed} day{g.Cal.DayNumber} alive{g.Alive} hunger{hunger} first {g.Settlers.Find(s=>!s.Alive)?.DeathCause} food{g.Camp.Food.Total:F1} beds{g.ShelterCapacity} fire{g.Campfire!=null} {g.Result}");
            if(version==12){
                while(g.Result==Outcome.Playing && g.Cal.DayNumber<=12)g.Advance(g.Book.ticks+120);
                Debug.Log($"LONG {seed} day{g.Cal.DayNumber} alive{g.Alive} hunger{g.Settlers.FindAll(s=>s.DeathCause=="голод").Count} food{g.Camp.Food.Total:F1} {g.Result}");
            }
            if(seed==1){
                var path=System.IO.Path.Combine(Application.temporaryCachePath,"winter-check.json");
                g.Book.Write(path);
                var copy=Chronicle.Read(path);
                if(copy.Alive!=g.Alive || copy.Camp.Food.Total!=g.Camp.Food.Total || copy.ShelterCapacity!=g.ShelterCapacity)
                    throw new System.Exception("WINTER replay "+version);
            }
        }
    }
 }
}
#endif
