using UnityEngine;
using System.Collections.Generic;

namespace DalnyRubezh
{
    public enum RaidStage { Den, Approaching, Threatening, Retreating }

    // One trail for a group. Followers use earlier points on the same path through fords.
    public sealed class PredatorPack
    {
        public readonly Vector2 Den;
        public readonly bool Wolves;
        public readonly int Count;
        public RaidStage Stage;
        public bool Discovered, Seen, DrivenOff;
        public float Stolen, Pressure;
        public int Attempts;
        List<Vector2> trail;
        float[] lengths;
        float distance;
        public string Name => Wolves ? "Волки" : "Смилодон";
        public Vector2 Position => Point(0);
        public PredatorPack(Vector2 den,bool wolves,int count){Den=den;Wolves=wolves;Count=count;}
        public Vector2 Point(int index,float offset=0){
            if(trail==null)return Den;
            float d=distance-index*1.23f+offset;
            if(d<=0)return Den;
            if(d>=lengths[lengths.Length-1])return trail[trail.Count-1];
            int k=System.Array.BinarySearch(lengths,d);
            if(k>=0)return trail[k];
            k=~k;
            return Vector2.Lerp(trail[k-1],trail[k],Mathf.InverseLerp(lengths[k-1],lengths[k],d));
        }
        internal void Begin(List<Vector2> path){
            trail=path;lengths=new float[path.Count];
            for(int i=1;i<path.Count;i++)lengths[i]=lengths[i-1]+Vector2.Distance(path[i-1],path[i]);
            distance=Stolen=Pressure=0;Seen=DrivenOff=false;
            Stage=RaidStage.Approaching;Attempts++;
        }
        internal void Walk(float minutes){
            if(Stage==RaidStage.Retreating){
                distance-=minutes*1.45f;
                if(distance<=0){Stage=RaidStage.Den;trail=null;lengths=null;distance=0;}
            }else if(Stage==RaidStage.Approaching){
                distance+=minutes*(Wolves?1.15f:1f);
                if(distance>=lengths[lengths.Length-1]){
                    distance=lengths[lengths.Length-1];
                    Stage=RaidStage.Threatening;
                }
            }
        }
    }

    public partial class GameSim
    {
        public PredatorPack Pack {get;private set;}
        public const float FireRadius=8f; // 40 m from the food stacks
        public bool FireNearFood => Camp.Buildings.Exists(b=>b.Kind==BuildingKind.Campfire && b.Done &&
            !Map.CutOff(b.Pos) && (b.Pos-Camp.Pos).sqrMagnitude<=FireRadius*FireRadius && b.Fuel>0 && b.Lit);
        void InitPredators(){
            if(Map.CatDen.HasValue){
                Pack=new PredatorPack(Map.CatDen.Value,false,1);
                return;
            }
            var region=Setup.Biome;
            if(Setup.Southern || (region!=Biome.BirchForest && region!=Biome.MixedForest &&
               region!=Biome.ConiferForest && region!=Biome.Steppe))return;
            var roll=new System.Random(unchecked(Setup.Seed*15485863+413));
            if(roll.Next(100)>=40)return;
            for(int attempt=0;attempt<36;attempt++){
                float angle=(float)roll.NextDouble()*Mathf.PI*2;
                var point=Camp.Pos+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*roll.Next(48,106);
                if(!Map.In((int)point.x,(int)point.y))continue;
                int i=Map.Cell(point);
                if(!Map.Reach[i] || Map.Relief[i]==Landform.Ford || Map.Relief[i]==Landform.Floodplain ||
                   Map.T[i]==TerrainType.Steep || Map.Belt[i]==Biome.Desert)continue;
                var den=new Vector2(i%Map.N+.5f,i/Map.N+.5f);
                var path=new PathInfo();
                if(!Map.FindPath(den,Camp.Pos,path) || path.Cells>155)continue;
                Pack=new PredatorPack(den,true,roll.Next(2,5));return;
            }
        }

        string PredatorGoal(bool ready,string missing){
            if(Pack.Stage==RaidStage.Approaching || Pack.Stage==RaidStage.Threatening)
                return FireNearFood?"Хищники рядом. Поддерживайте огонь.":"Опасность! Нужен огонь у запасов.";
            if(!Camp.Buildings.Exists(b=>b.Kind==BuildingKind.Campfire && b.Done &&
               Vector2.Distance(b.Pos,Camp.Pos)<=FireRadius && !Map.CutOff(b.Pos)))
                return "Поставьте костёр в пределах 40 м от центра стоянки.";
            return ready?"После заката поддерживайте огонь у запасов.":"Не готово: "+missing;
        }

        void DeferRaid(){
            TrialDay=Cal.DayNumber+GameConfig.TrialRetryDays;TrialWarned=false;
            Notify("Хищники отложили набег. Новая угроза на "+TrialDay+"-й день.",true);
        }

        void UpdatePredators(double before,double now,float dt){
            var p=Pack;
            if(p.Stage==RaidStage.Den){
                if(Result!=Outcome.Playing || TrialPassed || Cal.DayNumber!=TrialDay || !Crossed(before,now,Cal.Dusk))return;
                var route=new PathInfo();
                if(FloodWarning || Map.FloodStage!=0 || !Map.FindPath(p.Den,Camp.Pos,route)){DeferRaid();return;}
                p.Begin(route.Points);
                Notify(p.Wolves?"У стоянки слышен вой. Волки идут к запасам.":"Смилодон вышел на охоту. Защитите припасы.",Camp.Pos,true);
            }
            if(p.Stage==RaidStage.Retreating){p.Walk(dt);return;}
            p.Walk(dt);
            float range=Vector2.Distance(p.Position,Camp.Pos);
            if(!p.Seen && Map.IsExplored(p.Position)){
                p.Seen=true;
                Notify(p.Name+" · замечено особей "+p.Count+".",p.Position,true);
            }
            if(range<=6 && FireNearFood){
                p.DrivenOff=true;
                ResolveRaid();return;
            }
            if(p.Stage!=RaidStage.Threatening)return;
            if(p.Pressure==0)Notify("Хищники у запасов! Огонь ещё может их отпугнуть.",Camp.Pos,true);
            p.Pressure+=dt;
            // A short reaction window, then three separate attempts to take food.
            if(p.Pressure>=15 && Mathf.FloorToInt(p.Pressure/15)>Mathf.FloorToInt((p.Pressure-dt)/15))
                p.Stolen+=Camp.Food.Consume(p.Wolves?p.Count:3);
            if(p.Pressure>=45)ResolveRaid();
        }

        void ResolveRaid(){
            Pack.Stage=RaidStage.Retreating;
            string report=Pack.DrivenOff?"Огонь отпугнул хищников.":"Хищники уходят.";
            if(Pack.Stolen>0)report+=" Потеряно порций "+Pack.Stolen.ToString("0.#")+".";
            Notify(report,Camp.Pos,Pack.Stolen>0);
            if(TrialReady(out string missing)){
                TrialPassed=true;
                Notify("Община пережила налёт и сохранила необходимый запас.");
                if(Result==Outcome.Playing)VictoryCheck();
            }else{
                TrialDay=Cal.DayNumber+GameConfig.TrialRetryDays;
                TrialWarned=false;
                Log("Община не готова. Не хватает: "+missing+". Повтор на "+TrialDay+"-й день.",true);
                Notify("Испытание не пройдено. Повтор на "+TrialDay+"-й день.",true);
            }
        }
    }
}
