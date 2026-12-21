using UnityEngine;

namespace DalnyRubezh
{
    public partial class GameSim
    {
        public bool FloodWarning { get; private set; }
        public string WaterStatus => Map.FloodStage==2 ? "Пик половодья" :
            Map.FloodStage==1 ? "Разлив воды" : FloodWarning ? "Риск разлива" : null;

        // Start seasons can differ from the first span of the local annual cycle.
        void SeasonalFlood()
        {
            if(Book.version<7 || !Map.SeasonalWater)return;
            int day=Cal.DayIndex;
            int age=0;
            if(Cal.BaseSeason==SeasonId.Spring || Cal.BaseSeason==SeasonId.Wet){
                while(age<day && age<=10 && Clim.SeasonAtDay(day-age-1,Cal.StartSeason)==Cal.BaseSeason)age++;
            }else age=99;
            // Do not advance the weather or worker random streams.
            int start=4+(int)((unchecked((uint)Setup.Seed*2654435761u+(uint)Cal.Year*997u)>>16)%4);
            int elapsed=age-start;
            FloodWarning=elapsed==-2 || elapsed==-1;
            if(elapsed==-2)Notify("Риск половодья. Проверьте поймы и броды в атласе.",true);
            int stage=elapsed==1 ? 2 : elapsed==0 || elapsed==2 ? 1 : 0;
            if(stage==Map.FloodStage)return;
            bool falling=stage<Map.FloodStage;
            ChangeWater(stage);
            Notify(stage==0 ? "Вода сошла. Обычные пути снова открыты." :
                stage==2 ? "Пик половодья. Броды закрыты, пути пересчитаны." :
                falling ? "Вода отступает. Проверьте открывшиеся пути." :
                "Вода заливает пойму. Жители меняют маршруты.",!falling);
        }

        bool ZoneCut(WorkTask task)
        {
            if(Map.FloodStage==0)return false;
            bool blocked=false;
            foreach(var o in task.Objs){
                if(o.Depleted || HiddenGrass(o) || !Map.IsExplored(o.Pos))continue;
                if(!Map.CutOff(o.Pos))return false;
                blocked=true;
            }
            return blocked;
        }

        void ChangeWater(int stage)
        {
            Map.SetWater(stage);
            foreach(var b in Camp.Buildings)
                if(Map.CutOff(b.Pos)){b.Lit=false;b.Occupants.Clear();}
            var route=new PathInfo();
            foreach(var t in Tasks){
                if(!t.Active)continue;
                t.RetryAt=0;t.Detour=null;
                if(t.Kind==TaskKind.Scout && PreviewScout(t.Dest,route,out float minutes,out float food,out _)){
                    t.RoundTripMin=minutes;t.ProvisionsNeed=food;t.Detour=route.Detour;
                }
            }
            foreach(var s in Settlers){
                if(!s.Alive)continue;
                s.RetryDrink=0;
                if(Map.Flooded(Map.Cell(s.Pos))){
                    s.Pos=Map.BankRefuge(s.Pos);
                    s.VisualPrevious=s.Pos;
                }
                if(s.Housed && !Camp.Buildings.Exists(b=>b.Occupants.Contains(s.Id)))Wake(s);
                if(Map.CutOff(s.Pos)){
                    if(!s.Stranded)s.BeforeFlood=s.Activity;
                    s.Stranded=true;s.Blocker=WorldMap.NoRoute;
                    s.Activity="Ждёт спада воды";
                    // Keep the destination but discard the now invalid route.
                    if(s.Path.Count>1)s.Path.RemoveRange(0,s.Path.Count-1);
                    s.PathI=0;
                    continue;
                }
                if(s.Stranded){
                    s.Stranded=false;s.Blocker=null;
                    if(s.State!=SState.Walking)s.Activity=s.BeforeFlood;
                }
                Reroute(s);
            }
            foreach(var t in Tasks)if(t.Active)RefreshStatus(t);
        }

        void Reroute(Settler s)
        {
            var task=s.Task;
            if(s.State==SState.Working && s.Next==Arrive.Fish && Map.Shore.Contains(s.Pos))return;
            if(s.Next==Arrive.Drink || s.Next==Arrive.Fish){
                if(Map.NearestKnownShore(s.Pos,out Vector2 bank) && StartWalk(s,bank,s.Next)){
                    s.Activity=s.Next==Arrive.Drink ? "Идёт к воде" : "На рыбалку";
                    return;
                }
            }else{
                bool blocked=s.Target!=null && Map.CutOff(s.Target.Pos) ||
                    task!=null && task.Kind!=TaskKind.Gather && Map.CutOff(task.Focus) &&
                    (s.Next==Arrive.Hunt || s.Next==Arrive.Build || s.Next==Arrive.Scout);
                if(!blocked && s.State!=SState.Walking)return;
                if(!blocked){
                    Vector2 end=s.Path.Count>0 ? s.Path[s.Path.Count-1] : Camp.Pos;
                    if(s.Next==Arrive.ScoutHome || s.Next==Arrive.HuntHome)end=Camp.Pos;
                    if(s.Next==Arrive.Gather && s.Target!=null)end=s.Target.Pos;
                    if(s.Next==Arrive.Hunt || s.Next==Arrive.Scout || s.Next==Arrive.Build)end=task.Focus;
                    if(s.Next==Arrive.Fuel && Campfire==null)blocked=true;
                    if(!blocked && StartWalk(s,end,s.Next)){
                        if(task!=null && tmpPath.Detour!=null)task.Detour=tmpPath.Detour;
                        s.Activity=ActivityAfterFlood(s);
                        return;
                    }
                }
                if(s.Next==Arrive.Scout){
                    s.ScoutInterrupted=true;s.Returning=true;
                    if(StartWalk(s,Camp.Pos,Arrive.ScoutHome)){s.Activity="Возвращается из-за половодья";return;}
                }
                if(s.Next==Arrive.Hunt && task!=null){
                    task.Present.Remove(s.Id);
                    if(task.Present.Count==0)task.WaitStart=-1;
                }
                if(s.Next==Arrive.Bed)Wake(s);
            }
            ReleaseJob(s);
            s.Path.Clear();s.PathI=0;s.Next=Arrive.None;s.State=SState.Idle;
            s.Activity="Ищет доступную работу";s.IdleUntil=0;
            if(s.Carrying)StartDeliver(s);
        }

        static string ActivityAfterFlood(Settler s)
        {
            if(s.Next==Arrive.Deliver || s.Next==Arrive.HuntHome)return "Несёт в лагерь";
            if(s.Next==Arrive.ScoutHome)return "Возвращается с разведки";
            if(s.Next==Arrive.Bed)return "Идёт спать";
            return "Идёт по новому пути";
        }
    }
}
