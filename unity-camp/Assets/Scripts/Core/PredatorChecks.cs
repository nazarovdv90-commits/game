#if UNITY_EDITOR
using UnityEngine;
namespace DalnyRubezh {
 public partial class GameSim {
    public static void CheckPredators(){
        void Check(bool ok,string title){if(!ok)throw new System.Exception("PRED_FAIL "+title);}
        GameSim wolf=null,cat=null;
        for(int seed=1;seed<=32 && wolf==null;seed++){
            if(new System.Random(unchecked(seed*15485863+413)).Next(100)>=40)continue;
            var g=Create(new GameSetup{Seed=seed,Biome=Biome.Steppe});
            if(g.Pack!=null)wolf=g;
        }
        Check(wolf!=null && wolf.Pack.Wolves,"wolves");
        Debug.Log("PRED_SEED "+wolf.Setup.Seed+" count "+wolf.Pack.Count);
        wolf.Advance(200);
        var file=System.IO.Path.Combine(Application.temporaryCachePath,"predator-check-v9.json");
        wolf.Book.Write(file);
        var copy=Chronicle.Read(file);
        Check(copy.Pack.Den==wolf.Pack.Den && copy.Pack.Count==wolf.Pack.Count && copy.Book.ticks==200,"replay");
        Check(Create(new GameSetup{Seed=wolf.Setup.Seed,Biome=Biome.Steppe,WorldVersion=8}).Pack==null,"legacy");
        Check(Create(new GameSetup{Biome=Biome.Desert}).Pack==null,"desert");
        for(int seed=1;seed<=24 && cat==null;seed++){
            var g=Create(new GameSetup{Seed=seed,Southern=true,Biome=Biome.TropicalForest,StartSeason=SeasonId.Dry});
            if(g.Pack!=null)cat=g;
        }
        Check(cat!=null && !cat.Pack.Wolves,"cat");
        void Run(GameSim g,int mode){
            var p=g.Pack;
            g.Camp.Food.Add(FoodType.Plant,200,0);
            g.Cal.Minutes=(g.TrialDay-1)*1440;
            g.TrialCheck();
            Check(!g.TrialPassed,"premature");
            int trial=g.TrialDay;
            g.Cal.Minutes+=g.Cal.Dusk*60-.25;
            var fire=new Building{Kind=BuildingKind.Campfire,Done=true,Fuel=20,Pos=g.Camp.Pos+Vector2.right*9};
            g.Camp.Buildings.Add(fire);
            if(mode!=0){
                for(int j=0;j<4;j++)g.Camp.Buildings.Add(new Building{Kind=BuildingKind.Shelter,Done=true,Pos=g.Camp.Pos});
                fire=new Building{Kind=BuildingKind.Campfire,Done=true,Fuel=mode==1?20:0,Pos=g.Camp.Pos+Vector2.right*8};
                g.Camp.Buildings.Add(fire);
            }
            float food=g.Camp.Food.Total;
            for(int j=0;j<6000;j++){
                if(mode==2 && p.Stolen>0)fire.Fuel=20;
                double before=g.Cal.Minutes;g.Cal.Minutes+=.25;
                g.BurnFuel(.25f);g.UpdatePredators(before,g.Cal.Minutes,.25f);
                Check(g.Map.Passable((int)p.Position.x,(int)p.Position.y),"terrain "+p.Position);
                if(p.Stage==RaidStage.Den)break;
            }
            float loss=(p.Wolves?p.Count:3)*(mode==1?0:mode==2?1:3);
            Check(p.Attempts==1 && p.Stage==RaidStage.Den,"return");
            Check(p.DrivenOff==(mode!=0) && loss==p.Stolen && Mathf.Abs(food-g.Camp.Food.Total-loss)<.01f,"loss "+mode+" actual "+p.Stolen);
            Check(mode==0?(!g.TrialPassed && g.TrialDay>trial):g.TrialPassed,"trial "+mode);
            Debug.Log("PRED_OK "+p.Name+" mode "+mode+" lost "+loss);
        }
        Run(wolf,0);Run(copy,1);Run(cat,2);
    }
 }
}
#endif
