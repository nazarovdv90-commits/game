using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    public partial class HerdArea
    {
        public bool Scarce => Count>0 && Count<=Mathf.Max(2,Mathf.CeilToInt(Capacity*.25f));
        public bool Migrating => trail!=null;
        internal Vector2? PreviousRange;
        internal Vector2 Destination => Migrating ? trail[trail.Count-1] : Center;
        List<Vector2> trail;
        float[] lengths;
        float distance;
        float Spacing => Species==Species.Mammoth ? 1.65f : Species==Species.Bison ? 1.16f : .91f;
        float Speed => Species==Species.Mammoth ? .22f : Species==Species.Bison ? .28f : .34f;

        internal void Depart(List<Vector2> points)
        {
            PreviousRange=Center;
            trail=points;distance=0;
            lengths=new float[points.Count];
            for(int i=1;i<points.Count;i++)lengths[i]=lengths[i-1]+Vector2.Distance(points[i-1],points[i]);
        }

        // Every animal follows the actual bends of the route, including narrow crossings.
        public Vector2 Track(int index,float ahead=0)
        {
            if(!Migrating)return Center;
            float d=distance-index*Spacing+ahead;
            if(d<=0)return trail[0];
            if(d>=lengths[lengths.Length-1])return Destination;
            int k=System.Array.BinarySearch(lengths,d);
            if(k>=0)return trail[k];
            k=~k;
            return Vector2.Lerp(trail[k-1],trail[k],Mathf.InverseLerp(lengths[k-1],lengths[k],d));
        }
        public float TravelBlend(int index)
        {
            if(!Migrating)return 0;
            float d=distance-index*Spacing;
            return Mathf.Clamp01(Mathf.Min(d,lengths[lengths.Length-1]-d)/6f);
        }
        internal void Walk(float minutes)
        {
            distance+=minutes*Speed;
            Center=Track(0);
            if(distance>=lengths[lengths.Length-1]+(Count-1)*Spacing){
                trail=null;lengths=null;
            }
        }
        internal void Recover()
        {
            if(Count<=0 || Count>=Capacity)return;
            Count+=Mathf.Max(1,Mathf.RoundToInt((Capacity-Count)*.2f));
        }
    }

    public partial class GameSim
    {
        int seasonDay;
        void HerdCalendar()
        {
            seasonDay=Cal.BaseSeason==Clim.SeasonAtDay(Cal.DayIndex-1,Cal.StartSeason)?seasonDay+1:0;
            if(Cal.DayIndex%Clim.CycleLength!=0)return;
            foreach(var h in Map.Herds){
                int before=h.Count;
                h.Recover();
                if(h.Confirmed && before<h.Count)Log(Loc.Species(h.Species)+" · численность в угодьях растёт.");
            }
        }

        bool ValidRange(HerdArea h,Vector2 p,bool returning=false)
        {
            if(p.x<12 || p.y<12 || p.x>=Map.N-12 || p.y>=Map.N-12 ||
               (p-Camp.Pos).sqrMagnitude<(returning?16*16:30*30) || !Map.Habitat(h.Species,Map.Cell(p)))return false;
            foreach(var other in Map.Herds)
                if(other!=h && other.Count>0 && (other.Destination-p).sqrMagnitude<25*25)return false;
            return true;
        }

        bool StartMigration(HerdArea h)
        {
            if(h.Species==Species.Hare || h.Count==0 || h.Migrating || Map.FloodStage!=0)return false;
            foreach(var t in Tasks)if(t.Herd==h && t.Active)return false;
            // Keep the worker/weather random stream unchanged. Favour sheltered, lower
            // ground in winter, wetter grass in dry weather and higher ground in spring.
            var rng=new System.Random(unchecked(Setup.Seed*3571+Cal.DayIndex*919+h.Id*104729));
            var choices=new List<(float score,Vector2 pos)>();
            float range=h.Species==Species.Deer ? 85 : 130;
            for(int j=0;!h.PreviousRange.HasValue && j<64;j++){
                float angle=(float)rng.NextDouble()*Mathf.PI*2;
                float r=Mathf.Lerp(36,range,(float)rng.NextDouble());
                var p=h.Center+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*r;
                p=new Vector2(Mathf.Floor(p.x)+.5f,Mathf.Floor(p.y)+.5f);
                if(!ValidRange(h,p))continue;
                int i=Map.Cell(p);
                float score=Map.Rain[i]+(float)rng.NextDouble()*.24f;
                if(Cal.BaseSeason==SeasonId.Winter)score-=Map.H[i]*.008f;
                if(Cal.BaseSeason==SeasonId.Spring || Cal.BaseSeason==SeasonId.Wet)
                    score+=Mathf.Min(Map.H[i],120)*.006f-(Map.Relief[i]==Landform.Floodplain?1:0);
                if(Cal.BaseSeason==SeasonId.Dry)score+=Map.Rain[i];
                choices.Add((score,p));
            }
            choices.Sort((a,b)=>b.score.CompareTo(a.score));
            if(h.PreviousRange.HasValue){
                // If another herd occupies the old range, wait here until next season.
                if(!ValidRange(h,h.PreviousRange.Value,true))return false;
                choices.Add((2,h.PreviousRange.Value));
            }
            var route=new PathInfo();
            for(int j=0;j<Mathf.Min(4,choices.Count);j++){
                var p=choices[j].pos;
                if(!Map.FindPath(h.Center,p,route) || route.Cells>range*1.6f)continue;
                if(route.Points.Exists(q=>(q-Camp.Pos).sqrMagnitude<100))continue;
                h.Depart(route.Points);
                if(h.Confirmed)Notify(Loc.Species(h.Species)+" · стадо покидает угодья.",h.Center);
                return true;
            }
            return false;
        }

        void MoveHerds(double before,double now,float minutes)
        {
            // Stagger departures on the second and third days, before seasonal floods.
            foreach(var h in Map.Herds){
                if(seasonDay==1+h.Id%2 && (int)before!=(int)now && Crossed(before,now,8+h.Id%4))StartMigration(h);
                if(!h.Migrating)continue;
                var origin=h.PreviousRange.Value;
                h.Walk(minutes);
                if(h.Confirmed && !Map.IsExplored(h.Center) && Vector2.Distance(origin,h.Center)>h.Radius){
                    h.Confirmed=false;
                    Notify(Loc.Species(h.Species)+" · следы уходят за пределы разведанной земли.",origin);
                }
                if(!h.Confirmed && Map.IsExplored(h.Center)){
                    h.Confirmed=true;
                    if(h.Migrating)Log(Loc.Species(h.Species)+" · стадо замечено на переходе.");
                }
                if(!h.Migrating && h.Confirmed)Notify(Loc.Species(h.Species)+" · новые угодья. Охота доступна.",h.Center);
            }
        }
    }
}
