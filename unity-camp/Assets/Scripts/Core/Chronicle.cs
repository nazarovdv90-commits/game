using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace DalnyRubezh {
 [Serializable] public class Order {
    public int tick, id, value;
    public string kind;
    public Vector2 pos;
    public int[] cells;
 }
 [Serializable] public class Chronicle {
    public int version=WorldMap.CurrentVersion, size, ticks, seed, population, kids, biome, season;
    public bool south;
    public string savedMoment; // Display only. Replay still uses ticks and orders.
    public List<Order> orders=new List<Order>();
    public static string FileName => Path.Combine(Application.persistentDataPath,"camp-v2.json");
    public static bool Exists => File.Exists(FileName);
    public void Write(string file){
        var tmp=file+".tmp";
        File.WriteAllText(tmp,JsonUtility.ToJson(this));
        if(File.Exists(file)) File.Replace(tmp,file,file+".bak"); else File.Move(tmp,file);
    }
    public static GameSim Read(string file){
        var book=JsonUtility.FromJson<Chronicle>(File.ReadAllText(file));
        if(book.version==2)book.size=WorldMap.LegacySize;
        else if((book.version<3 || book.version>WorldMap.CurrentVersion) || !WorldMap.Allowed(book.size,book.version))throw new InvalidDataException();
        if(book.ticks<0||book.ticks>120000000||book.population<10||book.population>12)throw new InvalidDataException();
        var sim=GameSim.Create(new GameSetup{WorldVersion=book.version,Size=book.size, Seed=book.seed, Population=book.population, Children=book.kids, Southern=book.south, Biome=(Biome)book.biome, StartSeason=(SeasonId)book.season});
        foreach(var o in book.orders){
            if(o.tick<sim.Book.ticks||o.tick>book.ticks)throw new InvalidDataException();
            sim.Advance(o.tick);
            string err=null;
            switch(o.kind){
                case "zone":sim.CreateGather(new HashSet<int>(o.cells),out err);break;
                case "scout":sim.CreateScout(o.pos,out err);break;
                case "hunt":sim.CreateHunt(sim.Map.Herds[o.id],out err);break;
                case "build":err=sim.Place(o.id==0?Recipe.Shelter:Recipe.Campfire,o.pos,o.value);break;
                case "priority":sim.SetPriority(sim.Tasks.Find(t=>t.Id==o.id),o.value);break;
                case "cancel":sim.CancelTask(sim.Tasks.Find(t=>t.Id==o.id));break;
                case "spoil":sim.ChangeSpoilage(o.value!=0);break;
                case "fish":sim.ToggleFish();break;
                case "continue":sim.ContinueCamp();break;
                case "brush":sim.AdoptBrush();break;
                case "craft":sim.OrderTool(GameSim.Craftables[o.id]);break;
                default:throw new InvalidDataException();
            }
            if(err!=null)throw new InvalidDataException(err);
        }
        sim.Advance(book.ticks);
        sim.AdoptBrush();
        sim.Notices.Clear();
        return sim;
    }
 }
 public partial class GameSim {
    public bool Fishing, Endurance;
    public void ContinueCamp(){Endurance=true;Result=Outcome.Playing;Record(new Order{kind="continue"});}
    public void ToggleFish(){Fishing=!Fishing;Record(new Order{kind="fish"});}
    public bool AdaptiveFishing=>Book.version>=13;
    public int FishMinutes=>WinterFishing?60:AdaptiveFishing?90:120;
    public int FishPortions=>WinterFishing?8:AdaptiveFishing?6:2;
    bool TryFish(Settler s){
        Vector2 bank;
        if(!Fishing||Weather==Weather.Storm||!Map.NearestKnownShore(Camp.Pos,out bank))return false;
        int slots=WinterFishing?2:1;
        if(AdaptiveFishing){
            if(FoodDays>=2.5f)return false;
            slots=FoodDays<1f?3:FoodDays<2f?2:1;
        }
        foreach(var x in Settlers)
            if(x.Alive && x.Next==Arrive.Fish && (x.State==SState.Walking || x.State==SState.Working) && --slots==0)return false;
        if(!StartWalk(s,bank,Arrive.Fish))return false;
        s.Activity="На рыбалку";return true;
    }
    void Catch(Settler s){
        s.State=SState.Idle;s.Next=Arrive.None;
        if(Weather==Weather.Storm){Notify("Буря сорвала рыбалку.");return;}
        double risk=rng.NextDouble();
        if(risk<(AdaptiveFishing?.00015:.001)){Kill(s,"погиб на рыбалке",true);return;}
        if(risk<.006){s.InjuredUntilDay=Cal.DayIndex+2;Notify(s.Nick+" получил травму на берегу.");return;}
        double chance=WinterFishing?(Stock[1]>0?.70:.50):AdaptiveFishing?(Stock[1]>0?.62:.44):(Stock[1]>0?.35:.20);
        if(rng.NextDouble()<chance){
            s.CarryFoodType=FoodType.RawFish;s.CarryFoodDay=Cal.DayIndex;s.CarryFood=FishPortions;
            StartDeliver(s);Log(s.Nick+" несёт в лагерь рыбу.");
        } else Log(s.Nick+" вернулся без улова.");
    }
    public Chronicle Book=new Chronicle();
    public void Record(Order o){o.tick=Book.ticks;Book.orders.Add(o);}
    public void Advance(int target){
        while(Book.ticks<target){
            if(Book.ticks+1==target)foreach(var s in Settlers){s.VisualPrevious=s.Pos;s.HasPrevious=true;}
            Step(.25f);Book.ticks++;
        }
    }
    public void ChangeSpoilage(bool on){if(on==SpoilageEnabled)return;SpoilageEnabled=on;Record(new Order{kind="spoil",value=on?1:0});}
    public static readonly Recipe[] Tools={Recipe.Knife,Recipe.Spear,Recipe.Axe,Recipe.Torch};
    // Keep saved craft indices 0..3 unchanged. Vessels appear in the camp menu.
    public static readonly Recipe[] Craftables={Recipe.Knife,Recipe.Spear,Recipe.Axe,Recipe.Torch,Recipe.Bowl};
    public int[] Stock=new int[Craftables.Length];
    public int StoredWater {get;private set;}
    public const int BowlPortions=2;
    public int WaterCapacity=>Stock[4]*BowlPortions;
    public int DrinksFromCamp {get;private set;}
    bool EmptyBowlAvailable(){
        int free=WaterCapacity-StoredWater;
        if(free<BowlPortions)return false;
        foreach(var resident in Settlers)
            if(resident.Alive && resident.WaterLoad!=0)free-=BowlPortions;
        return free>=BowlPortions;
    }
    public List<int> Queue=new List<int>();
    float labor;
    public void OrderTool(Recipe r){
        int i=Array.IndexOf(Craftables,r);
        if(i<0||Missing(r).Count!=0)return;
        foreach(var it in Materials(r))Camp.Take(it.Item,it.Qty);
        Queue.Add(i);
        Record(new Order{kind="craft",id=i});
        Notify("Заказано у очага: "+r.Name);
    }
    bool StartCraft(Settler s){
        if(Queue.Count==0||Settlers.Exists(a=>a.Alive&&a.Next==Arrive.Craft))return false;
        if(!StartWalk(s,Camp.Pos,Arrive.Craft))return false;
        s.Activity="Идёт мастерить";return true;
    }
    void Craft(Settler s,float dt){
        if(Queue.Count>0){
            int i=Queue[0];labor+=dt*WorkSpeed(s,false);s.WorkedMin+=dt;
            if(labor<60*(i==0?2:i==1?3:i==2?4:i==4?3:1))return;
            labor=0;Stock[i]++;Queue.RemoveAt(0);Notify("Готово: "+Craftables[i].Name);
        }
        s.State=SState.Idle;s.Next=Arrive.None;
    }
 }
}
