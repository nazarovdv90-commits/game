#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
namespace DalnyRubezh {
 public partial class GameSim {
    public static void CheckBowls(){
        foreach(var biome in new[]{Biome.Steppe,Biome.Desert,Biome.Tundra,Biome.Savanna,Biome.MixedForest,Biome.ConiferForest,Biome.BirchForest,Biome.Jungle,Biome.TropicalForest}){
            var season=biome==Biome.Desert?SeasonId.Normal:biome==Biome.Tundra?SeasonId.Winter:
                biome==Biome.Jungle||biome==Biome.TropicalForest||biome==Biome.Savanna?SeasonId.Dry:SeasonId.Spring;
            var g=Create(new GameSetup{Seed=1,Biome=biome,StartSeason=season});
            float before=g.Camp.Get(Item.Stones);
            g.OrderTool(Recipe.Bowl);
            if(g.Queue.Count!=1 || g.Camp.Get(Item.Stones)!=before-3 || g.Camp.Get(Item.Shell)!=0)
                throw new System.Exception("BOWL recipe "+biome);
            int peak=0;
            while(g.Book.ticks<5760*3 && g.DrinksFromCamp==0 && g.Result==Outcome.Playing){
                g.Advance(g.Book.ticks+20);
                if(g.StoredWater<0 || g.StoredWater>g.WaterCapacity)throw new System.Exception("BOWL overflow");
                peak=Mathf.Max(peak,g.StoredWater);
            }
            Debug.Log($"BOWL {biome} capacity={g.WaterCapacity} peak={peak} drinks={g.DrinksFromCamp} known={g.Map.WaterKnown}");
            if(g.WaterCapacity!=2 || g.DrinksFromCamp==0)Debug.LogError("BOWL_FAIL "+biome);
            if(biome==Biome.Tundra || biome==Biome.Desert){
                var path=System.IO.Path.Combine(Application.temporaryCachePath,"bowl-test.json");
                g.Book.Write(path);
                var copy=Chronicle.Read(path);
                if(copy.WaterCapacity!=2 || copy.StoredWater!=g.StoredWater || copy.DrinksFromCamp!=g.DrinksFromCamp)
                    throw new System.Exception("BOWL replay "+biome);
            }
        }
        Debug.Log("BOWL_DONE");
    }
    public static void CheckYear(){
        // Warm the shared climate cache before running independent maps.
        foreach(var b in new[]{Biome.Steppe,Biome.Desert,Biome.Tundra})ClimateProfile.Get(b);
        System.Threading.Tasks.Parallel.For(0,18,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>{
            RunCamp(new[]{Biome.Steppe,Biome.Desert,Biome.Tundra}[i%3],new[]{1,4,8}[i/6],i%6<3,360);
        });
        Debug.Log("YEAR_DONE");
    }
    public static void CheckSurvival(){
        foreach(bool fish in new[]{true,false})
        foreach(var biome in new[]{Biome.Steppe,Biome.Desert,Biome.Tundra})
        foreach(int seed in new[]{1,4,8})RunCamp(biome,seed,fish,40);
    }
    static void RunCamp(Biome biome,int seed,bool fish,int days){
            var seasons=new HashSet<SeasonId>();
            var g=Create(new GameSetup{Seed=seed,Biome=biome,StartSeason=biome==Biome.Tundra?SeasonId.Winter:biome==Biome.Desert?SeasonId.Normal:SeasonId.Spring});
            var zone=new HashSet<int>();
            foreach(var o in g.Map.Objects)if(g.Map.InCampZone(o.Pos))zone.Add(g.Map.Cell(o.Pos));
            g.CreateGather(zone,out _);if(fish)g.ToggleFish();
            int missed=0,dark=0,lastDinner=0;
            bool fire=false;int huts=0;
            var offsets=new[]{Vector2.right,Vector2.up,Vector2.down};
            int lit=0,full=0;
            while(g.Cal.DayNumber<=days && g.Result!=Outcome.Defeat){
                if(g.Result==Outcome.Victory)g.ContinueCamp();
                seasons.Add(g.Season);
                int day=g.Cal.DayNumber;
                g.Advance(g.Book.ticks+120);
                if(days==360 && g.Cal.DayNumber!=day && day%90==0)
                    Debug.Log($"QUARTER {biome}{seed} fish={fish} day={day} alive={g.Alive} hungry={missed} dark={dark}");
                if(g.Cal.DayNumber>=6 && g.Cal.IsNight && g.Campfire!=null && !g.Campfire.Lit)dark++;
                if(g.Cal.HourOfDay>=18 && lastDinner!=g.Cal.DayNumber){
                    lastDinner=g.Cal.DayNumber;
                    if(g.Settlers.Exists(s=>s.Alive && s.MealsMissed>0))missed++;
                }
                if(!fire && g.Missing(Recipe.Campfire).Count==0)
                    fire=g.TryPlace(Recipe.Campfire,g.Map.Start-Vector2.right*4)==null;
                if(huts<3 && g.Missing(Recipe.Shelter).Count==0 &&
                    g.TryPlace(Recipe.Shelter,g.Map.Start+offsets[huts]*4)==null) huts++;
                foreach(var t in g.Tasks)if(t.Kind==TaskKind.Build && t.Priority!=2)g.SetPriority(t,2);
                if(lit==0 && g.Campfire!=null && g.Campfire.Lit)lit=g.Cal.DayNumber;
                if(full==0 && g.ShelterCapacity>=11)full=g.Cal.DayNumber;
            }
            if(days==40 && fish && seed==1 && biome==Biome.Tundra){
                var path=System.IO.Path.Combine(Application.temporaryCachePath,"forty-days.json");
                g.Book.Write(path);
                var copy=Chronicle.Read(path);
                if(copy.Alive!=g.Alive || copy.Camp.Food.Total!=g.Camp.Food.Total ||
                   copy.Camp.Get(Item.Branches)!=g.Camp.Get(Item.Branches) || copy.Book.ticks!=g.Book.ticks || copy.AvailableFuel!=g.AvailableFuel || copy.Tasks.Count!=g.Tasks.Count)
                    throw new System.Exception("CAMP40 replay mismatch");
            }
            if(days==360){
                Debug.Log($"YEAR {biome}{seed} fish={fish} days={g.Cal.DayNumber-1} seasons={seasons.Count} alive={g.Alive} hungerDays={missed} darkHalfHours={dark} births={g.Settlers.Count-11} deaths={g.Deaths} causes={string.Join(",",g.Settlers.FindAll(s=>!s.Alive).ConvertAll(s=>s.DeathCause))} result={g.Result}");
                return;
            }
            if(fish && (g.Cal.DayNumber<41 || g.Result==Outcome.Defeat || g.ShelterCapacity<g.Alive || lit==0))
                Debug.LogError($"SURVIVAL_FAIL {biome}{seed}");
            Debug.Log($"CAMP40 {fish} dark{dark} hungryDays{missed} reserve{g.AvailableFuel:F0} {biome}{seed} day{g.Cal.DayNumber} alive{g.Alive} hunger{g.Settlers.FindAll(s=>s.DeathCause=="голод").Count} first {g.Settlers.Find(s=>!s.Alive)?.DeathCause} food{g.Camp.Food.Total:F0} beds{g.ShelterCapacity} fireDay{lit} housedDay{full} logs{g.Camp.Get(Item.Logs)} fuel{g.Camp.Get(Item.Branches)} {g.Result}");
    }
 }
}
#endif