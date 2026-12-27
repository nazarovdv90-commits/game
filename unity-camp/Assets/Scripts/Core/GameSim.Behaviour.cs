using System;
using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    /// <summary>
    /// Автономное поведение жителей. Игрок не назначает исполнителей: житель сам выбирает задачу
    /// по навыку, склонности, расстоянию и приоритету постройки.
    /// ВАЖНО: формула выбора (ChooseTask/Score) и её веса - [ПРЕДВАРИТЕЛЬНАЯ ЗАГЛУШКА]; в PDF формул нет.
    /// </summary>
    public partial class GameSim
    {
        const float FuelCapacity = 10f;      // [ОТКРЫТО] вместимость костра
        float FuelRefillBelow => SeasonalSupplies && Cal.HourOfDay>=Cal.Dusk-3 ? 9.5f : 8f;    // [ОТКРЫТО]

        // ---------- Допуск к работам ----------
        public bool Allowed(Settler s, bool heavy, bool dangerous, bool distant)
        {
            if (!s.Alive || IsInjured(s)) return false;
            int pm = PregMonth(s), pp = PostDays(s);
            bool risky = heavy || dangerous || distant;
            if (pm >= 7 && risky) return false;
            if (pp >= 0 && pp < 30) return false;
            if (pp >= 30 && pp < 60 && risky) return false;
            if (s.Stress >= GameConfig.StressHeavy && (heavy || dangerous)) return false;
            return true;
        }

        public float WorkFactor(Settler s)
        {
            float f = 1f; int pm = PregMonth(s);
            if (pm >= 7) f *= 0.65f; else if (pm >= 4) f *= 0.85f;
            int pp = PostDays(s);
            if (pp >= 0) { if (pp < 30) f = 0f; else if (pp < 60) f *= 0.5f; else f *= 0.75f; }
            if (s.Stress >= GameConfig.StressHeavy) f *= 0.75f; else if (s.Stress >= GameConfig.StressMild) f *= 0.9f;
            return f;
        }

        public float WorkSpeed(Settler s, bool gather)
        {
            float f = Mathf.Max(0.1f, WorkFactor(s));
            if (IsChild(s)) f *= GameConfig.ChildSpeed;
            f *= 1f + (s.Skill[gather ? 0 : 1] - 0.3f) * GameConfig.GatherSkillSpread;
            if (gather) f *= WeatherGatherMult;
            return Mathf.Max(0.1f, f);
        }

        float MoveFactor(Settler s) { return IsChild(s) ? GameConfig.ChildSpeed : 1f; }
        float CarryCap(Settler s) { return GameConfig.CarryCapacity * (IsChild(s) ? GameConfig.ChildCarry : 1f); }

        public bool Recognized(ObjKind k) { return k != ObjKind.RootPlant || RootRecognized; }

        float Score(Settler s, int k, float distCells, int prio)
        {
            return GameConfig.WeightSkill * s.Skill[k] + GameConfig.WeightInclination * s.Incl[k]
                 - GameConfig.WeightDistance * (distCells / 60f) + GameConfig.WeightPriority * (prio - 1)
                 + GameConfig.WeightNoise * (float)rng.NextDouble();
        }

        static Vector2 RingOffset(int id, float r, float spread)
        {
            float a = id * 2.4f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r + (id % 3) * spread);
        }

        // ---------- Главный цикл жителя ----------
        void UpdateSettler(Settler s, float dt)
        {
            if (!s.Alive || s.Stranded) return;
            s.ObsTimer += dt;
            if (s.ObsTimer >= 5f) { s.ObsTimer = 0f; if (s.State != SState.Sleeping) Observe(s); }
            switch (s.State)
            {
                case SState.Sleeping:
                    if (!Cal.IsNight) Wake(s);
                    return;
                case SState.Resting:
                    s.WorkLeft -= dt;
                    if (Cal.IsNight && !IsAway(s)) { GoToBed(s); return; }
                    if(SeasonalSupplies && Cal.HourOfDay>=Cal.Dusk-2 && !IsChild(s) && !s.Carrying && NeedsFuel() &&
                        Allowed(s,false,false,false) && !AnyoneDoing(Arrive.Fuel) && StartFuel(s))return;
                    if (TryThirst(s)) return;
                    if (s.WorkLeft <= 0f) { s.State = SState.Idle; s.WorkedMin = 0f; s.Next = Arrive.None; }
                    return;
                case SState.Idle:
                    if (TryNeeds(s)) return;
                    if (Cal.Minutes >= s.IdleUntil) ChooseTask(s);
                    return;
                case SState.Walking:
                    if (TryNeeds(s)) return;
                    MoveStep(s, dt);
                    return;
                case SState.Working:
                    if (TryNeeds(s)) return;
                    UpdateWorking(s, dt);
                    return;
            }
        }

        bool TryNeeds(Settler s)
        {
            if (IsAway(s)) return false;
            if (Cal.IsNight)
            {
                if ((s.Next == Arrive.Bed || s.Next == Arrive.Drink || (SeasonalSupplies && s.Next==Arrive.Fuel)) && s.State == SState.Walking) return false;
                if (s.Carrying && s.Next != Arrive.Deliver) { StartDeliver(s); return true; }
                if (!s.Carrying) { if (TryThirst(s, true)) return true; GoToBed(s); return true; }
                return false;
            }
            return TryThirst(s);
        }

        bool TryThirst(Settler s, bool force = false)
        {
            if (IsAway(s)) return false;
            if (s.Next == Arrive.Drink && s.State == SState.Walking) return false;
            int half = Cal.HourOfDay < 12f ? 0 : 1;
            float into = (Cal.HourOfDay - half * 12f) * 60f;
            if (s.Drank[half] || (!force && into < 180f) || Cal.Minutes < s.RetryDrink) return false;
            bool nearCamp=WaterCapacity>0 && (s.Pos-Camp.Pos).sqrMagnitude<=25f && !Map.CutOff(Camp.Pos);
            if(nearCamp && StoredWater>0){
                StoredWater--;DrinksFromCamp++;
                s.Drank[half]=true;s.HalfMissed=0;
                return false; // No need to interrupt the current job.
            }
            Vector2 shore;
            if (!Map.NearestKnownShore(s.Pos, out shore))
            { s.RetryDrink = Cal.Minutes + 30; s.Blocker = "Источник воды неизвестен"; return false; }
            ReleaseJob(s);
            if (!StartWalk(s, shore, Arrive.Drink)) { s.State = SState.Idle; s.RetryDrink = Cal.Minutes + 30; s.Blocker = "Нет прохода к воде"; return true; }
            if(nearCamp && !IsChild(s) && !s.Carrying && EmptyBowlAvailable())s.WaterLoad=-1;
            s.Activity = s.WaterLoad<0?"Идёт за водой с чашей":"Идёт к воде"; s.Blocker = null;
            return true;
        }

        public void ReleaseJob(Settler s)
        {
            if(s.WaterLoad<0)s.WaterLoad=0;
            if (s.Target != null) { if (s.Target.ClaimedBy == s.Id) s.Target.ClaimedBy = -1; s.Target = null; }
            if (s.Task != null) { s.Task.Workers.Remove(s.Id); s.Task = null; }
            s.Site = null; s.Returning = false;
        }

        void GoToBed(Settler s)
        {
            ReleaseJob(s);
            s.Housed = false;
            Vector2 spot = Camp.Pos + RingOffset(s.Id, 5f, 3f);
            foreach (var b in Camp.Buildings)
                if (b.Kind == BuildingKind.Shelter && b.Done && !Map.CutOff(b.Pos) && b.Occupants.Count < b.Capacity)
                {
                    if (Book.version >= 14)
                    {
                        if (!WalkInside(s, b)) continue;
                        b.Occupants.Add(s.Id);
                        s.Housed = true;
                        s.Activity = "Идёт спать";
                        return;
                    }
                    b.Occupants.Add(s.Id); s.Housed = true;
                    spot = b.Pos + RingOffset(s.Id, 1.2f, 0.3f);
                    break;
                }
            var fire = Campfire;
            if (!s.Housed && fire != null) spot = fire.Pos + RingOffset(s.Id, 2.5f, 1f);
            s.Activity = "Идёт спать";
            if (!StartWalk(s, spot, Arrive.Bed)) { s.State = SState.Sleeping; s.Activity = s.Housed ? "Спит в укрытии" : "Спит под открытым небом"; }
        }

        bool WalkInside(Settler s, Building home)
        {
            var door = home.Entrance;
            if (Map.Passable((int)door.x, (int)door.y) && StartWalk(s, door, Arrive.Bed))
            {
                s.Path.Add(home.Pos);
                return true;
            }
            return StartWalk(s, home.Pos, Arrive.Bed);
        }

        void Wake(Settler s)
        {
            foreach (var b in Camp.Buildings) b.Occupants.Remove(s.Id);
            s.State = SState.Idle; s.Next = Arrive.None; s.WorkedMin = 0f; s.Housed = false; s.Activity = "Просыпается";
        }

        void Rest(Settler s, float minutes)
        {
            Vector2 spot = Camp.Pos + RingOffset(s.Id, 4f, 2f);
            s.WorkLeft = minutes;
            if (Vector2.Distance(s.Pos, spot) < 3f) { s.State = SState.Resting; s.Next = Arrive.RestSpot; return; }
            if (!StartWalk(s, spot, Arrive.RestSpot)) { s.State = SState.Resting; s.Next = Arrive.RestSpot; }
        }

        void IdleWait(Settler s, float minutes, string act)
        {
            s.State = SState.Idle; s.Next = Arrive.None; s.IdleUntil = Cal.Minutes + minutes; s.Activity = act;
        }

        // ---------- Выбор задачи ----------
        void ChooseTask(Settler s)
        {
            int age = AgeYears(s);
            if (age < GameConfig.LightWorkAge) { IdleWait(s, 60f, "Играет у лагеря"); return; }
            if (IsInjured(s)) { Rest(s, 60f); s.Activity = "Восстанавливается после травмы"; return; }
            int pp = PostDays(s);
            if (pp >= 0 && pp < 30) { Rest(s, 60f); s.Activity = "Отдыхает после родов"; return; }
            if (s.Carrying) { StartDeliver(s); return; }
            if(SeasonalSupplies && age>=GameConfig.WorkAge && NeedsFuel() && !AnyoneDoing(Arrive.Fuel) &&
                Allowed(s,false,false,false) && StartFuel(s))return;
            if (s.WorkedMin >= GameConfig.WorkDayHours * 60f) { Rest(s, GameConfig.RestHoursAfterShift * 60f); s.Activity = "Отдыхает после смены"; return; }

            bool child = age < GameConfig.WorkAge;
            if(!child&&Queue.Count>0&&Allowed(s,false,false,false)&&StartCraft(s))return;
            if(!AdaptiveFishing&&!child&&Allowed(s,false,true,true)&&TryFish(s))return;
            float best = float.MinValue; int kind = -1; WorkTask bt = null; MapObject bo = null;
            foreach (var t in Tasks)
            {
                if (!t.Active || (t.Kind!=TaskKind.Gather && Map.CutOff(t.Focus))) continue;
                if (t.Kind == TaskKind.Gather)
                {
                    var o = FindObject(s, t);
                    if (o == null) continue;
                    float sc = Score(s, 0, Vector2.Distance(s.Pos, o.Pos), 1);
                    if (sc > best) { best = sc; kind = 0; bt = t; bo = o; }
                }
                else if (child) continue;
                else if (t.Kind == TaskKind.Scout)
                {
                    if (t.Workers.Count > 0 || Cal.Minutes < t.RetryAt || !Allowed(s, false, false, true)) continue;
                    if (Camp.Food.Total < t.ProvisionsNeed) continue;
                    float sc = Score(s, 2, Vector2.Distance(s.Pos, t.Dest) * 0.3f, 1);
                    if (sc > best) { best = sc; kind = 1; bt = t; bo = null; }
                }
                else if (t.Kind == TaskKind.Build)
                {
                    if (t.Priority <= 0 || t.Workers.Count >= t.MaxWorkers || Cal.Minutes < t.RetryAt || !Allowed(s, true, false, false)) continue;
                    float sc = Score(s, 1, Vector2.Distance(s.Pos, t.Site.Pos), t.Priority);
                    if (sc > best) { best = sc; kind = 2; bt = t; bo = null; }
                }
                else if (t.Kind == TaskKind.Hunt)
                {
                    if (t.Resolved || t.Workers.Count >= t.MaxWorkers || Cal.Minutes < t.RetryAt || !Allowed(s, false, true, true)) continue;
                    float sc = Score(s, 3, Vector2.Distance(s.Pos, t.Herd.Center) * 0.5f, 1);
                    if(AdaptiveFishing && FoodDays<1.5f)sc+=1.25f;
                    if (sc > best) { best = sc; kind = 3; bt = t; bo = null; }
                }
            }
            if (!child && Allowed(s, false, false, false))
            {
                if (NeedsFuel() && !AnyoneDoing(Arrive.Fuel)) { float sc = 3f + (float)rng.NextDouble() * 0.1f; if (sc > best) { best = sc; kind = 4; } }
                if (CanFireExp() && !AnyoneDoing(Arrive.FireExp))
                { float sc = (WinterFishing?2f:0.7f) + 0.4f * s.Incl[4] + 0.3f * s.Skill[4]; if (sc > best) { best = sc; kind = 5; } }
            }
            if(AdaptiveFishing && !child && Fishing && Allowed(s,false,true,true)){
                // Urgent fuel, fire experiments and explicit hunt orders keep their staff.
                float fishScore=(FoodDays<1?2.3f:FoodDays<2?1.18f:.52f)+.25f*s.Skill[3];
                if(kind!=4 && kind!=5 && kind!=3 && fishScore>best && TryFish(s))return;
            }
            bool ok = false;
            switch (kind)
            {
                case 0: ok = BeginGather(s, bt, bo); break;
                case 1: ok = StartScout(s, bt); break;
                case 2: ok = BeginBuild(s, bt); break;
                case 3: ok = StartHunt(s, bt); break;
                case 4: ok = StartFuel(s); break;
                case 5: ok = StartFireExp(s); break;
            }
            if (kind < 0) IdleWait(s, 5f, "Ждёт, когда появится работа");
            else if (!ok) { if (bt != null) bt.RetryAt = Cal.Minutes + 15; IdleWait(s, 10f, "Ждёт"); }
        }

        bool AnyoneDoing(Arrive a)
        {
            foreach (var x in Settlers) if (x.Alive && x.Next == a && (x.State == SState.Walking || x.State == SState.Working)) return true;
            return false;
        }

        // Keep a building reserve. A log is split only once a resident reaches the fire.
        int SpareBrush => SeasonalSupplies && ShelterCapacity>=Alive ? Mathf.Max(0,Mathf.FloorToInt(Camp.Get(Item.Boughs))-6) : 0;
        bool CanSplitLog => Book.version>=13 && ShelterCapacity>=Alive && Camp.Get(Item.Logs)>=3;
        bool NeedsFuel()
        {
            var f = Campfire;
            if (f == null || f.Fuel >= FuelRefillBelow || (Camp.Get(Item.Branches) < 1f && !CanSplitLog && SpareBrush==0)) return false;
            return Cal.IsNight || Cal.HourOfDay >= Cal.Dusk - 3f || Temp == TempClass.Cold;
        }

        bool CanFireExp()
        {
            var fire=Skills[SkillId.Fire];
            if(BrushMaterials && fire.Actions>=2 && fire.Days.Contains(Cal.DayIndex))return false;
            return !FireMastered && Skills[SkillId.Observation].State == SkillState.Mastered && !Cal.IsNight
                   && Camp.Get(Tinder) >= GameConfig.FireExperimentTinder && Camp.Get(Item.Stones) >= 1f;
        }

        // ---------- Сбор ----------
        bool CanGather(Settler s, MapObject o)
        {
            if (o.Kind == ObjKind.Cave || o.Depleted || HiddenGrass(o) || o.ClaimedBy >= 0) return false;
            if (!Map.IsExplored(o.Pos) || Map.CutOff(o.Pos)) return false;
            if (!Recognized(o.Kind) && o.Tried.Contains(s.Id * 100000L + Cal.DayIndex)) return false;
            int age = AgeYears(s);
            bool heavy = o.Kind == ObjKind.StoneCache || o.Kind == ObjKind.Log;
            float fromCamp = Vector2.Distance(o.Pos, Camp.Pos);
            if (age < GameConfig.WorkAge)
            {
                if (age < GameConfig.LightWorkAge || IsInjured(s)) return false;
                if (heavy || o.Kind == ObjKind.BoughGroup || (o.Kind == ObjKind.RootPlant && !Recognized(o.Kind))) return false;
                float rad = age <= 8 ? GameConfig.ChildNearRadius6to8 : GameConfig.ChildNearRadius9to11;
                return fromCamp <= rad;
            }
            return Allowed(s, heavy, false, fromCamp > GameConfig.DistantCells);
        }

        // Leave renewable resources in the field while the store has a buffer.
        bool EnoughForNow(ObjKind kind, bool food, bool sticks, bool brush){
            switch(kind){
                case ObjKind.BerryBush: case ObjKind.RootPlant:return food;
                case ObjKind.BranchGroup:return sticks;
                case ObjKind.BoughGroup:return brush;
                default:return false;
            }
        }

        MapObject FindObject(Settler s, WorkTask t)
        {
            MapObject best = null; float bd = float.MaxValue;
            bool lowFuel=Book.version>=13 && Campfire!=null && Camp.Get(Item.Branches)<8 && s.Id%3==0;
            bool food=SeasonalSupplies && FoodDays>=3f;
            bool sticks=SeasonalSupplies && Camp.Get(Item.Branches)>=DailyFuel*4;
            bool brush=SeasonalSupplies && Camp.Get(Item.Boughs)>=24;
            bool needRoots=SeasonalSupplies && FoodDays<1.6f && s.Id%3!=0;
            bool winterSupplies=WinterFishing && (ShelterCapacity<Alive || Campfire==null);
            for (int i = 0; i < t.Objs.Count; i++)
            {
                var o = t.Objs[i];
                if (o.Depleted || (SeasonalSupplies && EnoughForNow(o.Kind,food,sticks,brush)) || !CanGather(s,o)) continue;
                float d = (o.Pos - s.Pos).sqrMagnitude;
                if(SeasonalSupplies && lowFuel && (o.Kind==ObjKind.BranchGroup || o.Kind==ObjKind.BoughGroup))d*=.003f;
                else if(needRoots && o.Kind==ObjKind.RootPlant)d*=.004f;
                else if(lowFuel && (o.Kind==ObjKind.BranchGroup || o.Kind==ObjKind.Log))d*=.012f;
                else if(winterSupplies){
                    if(o.Kind==ObjKind.BoughGroup || o.Kind==ObjKind.BranchGroup || o.Kind==ObjKind.StoneCache)d*=.01f;
                }
                else if(s.Id%4!=0 && FoodDays<1.3f && (o.Kind==ObjKind.BerryBush || o.Kind==ObjKind.RootPlant))d*=.03f;
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        float PlantYield(MapObject o){
            float season=SeasonGatherMult;
            if(o.Kind==ObjKind.RootPlant){
                // Underground stores remain edible longer than berries in a dry or frozen season.
                if(SeasonalSupplies)return 2f*Mathf.Max(.85f,season)*Map.YieldAt(o.Pos);
                return GameConfig.RootPortions*season*Map.YieldAt(o.Pos);
            }
            float berries=GameConfig.BerriesPerAdultDay/GameConfig.WorkDayHours*GameConfig.BushManHours;
            return berries*season*Map.YieldAt(o.Pos)*(SeasonalSupplies?1.12f:1f);
        }

        float ObjWeight(MapObject o)
        {
            switch (o.Kind)
            {
                case ObjKind.BerryBush: return (SeasonalSupplies?PlantYield(o):.75f)*GameConfig.FoodWeight;
                case ObjKind.RootPlant: return (SeasonalSupplies?PlantYield(o):GameConfig.RootPortions)*GameConfig.FoodWeight;
                case ObjKind.StoneCache: return o.Units * GameConfig.WeightOf(Item.Stones);
                case ObjKind.BranchGroup: return o.Units * GameConfig.WeightOf(Item.Branches);
                case ObjKind.BoughGroup: return o.Units * GameConfig.WeightOf(Item.Boughs);
                case ObjKind.GrassTuft: return o.Units * GameConfig.WeightOf(Item.DryGrass);
                default: return GameConfig.WeightOf(Item.Logs);
            }
        }

        float ObjHours(ObjKind k) { return k == ObjKind.Log ? GameConfig.LogManHours : GameConfig.BushManHours; }

        bool BeginGather(Settler s, WorkTask t, MapObject o)
        {
            if (o == null) return false;
            if (!StartWalk(s, o.Pos, Arrive.Gather)) return false;
            if (tmpPath.Detour != null) t.Detour = tmpPath.Detour;
            o.ClaimedBy = s.Id; s.Target = o; s.Task = t;
            if (!t.Workers.Contains(s.Id)) t.Workers.Add(s.Id);
            s.Activity = "Идёт к: " + Loc.Obj(o.Kind, Setup.Biome, Recognized(o.Kind));
            return true;
        }

        void ArriveGather(Settler s)
        {
            var o = s.Target;
            if(o!=null && HiddenGrass(o)){FinishGather(s);return;}
            if (o == null || o.Depleted) { ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None; return; }
            float hours = Recognized(o.Kind) ? ObjHours(o.Kind) : 1f;
            s.WorkLeft = hours * 60f / WorkSpeed(s, true);
            s.State = SState.Working;
            s.Activity = Recognized(o.Kind) ? "Собирает: " + Loc.Obj(o.Kind, Setup.Biome, true) : "Осматривает неизвестное растение";
        }

        void AddFood(Settler s, float amount)
        {
            s.CarryFood += amount; s.CarryFoodType = FoodType.Plant; s.CarryFoodDay = Cal.DayIndex;
        }
        void AddCarry(Settler s, Item i, float a) { float v; s.Carry.TryGetValue(i, out v); s.Carry[i] = v + a; }

        void FinishGather(Settler s)
        {
            var o = s.Target; var t = s.Task;
            if(o!=null)o.ClaimedBy=-1;
            if(o!=null && !HiddenGrass(o)){
                if (!Recognized(o.Kind))
                {
                    o.Tried.Add(s.Id * 100000L + Cal.DayIndex);
                    Contact(s, o);
                }
                else
                {
                    switch (o.Kind)
                    {
                        case ObjKind.BerryBush:
                        case ObjKind.RootPlant: AddFood(s,PlantYield(o)); break;
                        case ObjKind.StoneCache: AddCarry(s, Item.Stones, o.Units); break;
                        case ObjKind.BranchGroup: AddCarry(s, Item.Branches, o.Units); break;
                        case ObjKind.BoughGroup: AddCarry(s, Item.Boughs, o.Units); break;
                        case ObjKind.GrassTuft: AddCarry(s, Item.DryGrass, o.Units); break;
                        case ObjKind.Log: AddCarry(s, Item.Logs, o.Units); break;
                    }
                    o.Depleted = true;
                    if (o.Kind == ObjKind.BerryBush || o.Kind == ObjKind.RootPlant) o.RegrowDay = Cal.DayIndex + GameConfig.BushRegrowDays;
                    if(SeasonalSupplies && (o.Kind==ObjKind.BranchGroup || o.Kind==ObjKind.BoughGroup))
                        o.RegrowDay=Cal.DayIndex+(o.Kind==ObjKind.BranchGroup?5:8);
                    Contact(s, o);
                    RecordSkill(SkillId.Gathering);
                    s.Skill[0] = Mathf.Min(1f, s.Skill[0] + 0.01f);
                }
            }
            s.Target = null;
            MapObject nxt = null;
            if (t != null && t.Active && !Cal.IsNight && s.WorkedMin < GameConfig.WorkDayHours * 60f && s.CarryWeight < CarryCap(s) * 0.8f)
            {
                nxt = FindObject(s, t);
                if (nxt != null && s.Carrying && Vector2.Distance(s.Pos, nxt.Pos) > 45f) nxt = null;
                if (nxt != null && s.CarryWeight + ObjWeight(nxt) > CarryCap(s)) nxt = null;
            }
            if(s.CarryFood>=1 && FoodDays<1f)nxt=null;
            if(SeasonalSupplies && s.Carrying && ((s.CarryFood>0 && s.CarryFood+Camp.Food.Total>=3*DailyRation) ||
                Cal.HourOfDay>=Cal.Dusk-1 || (Camp.Get(Item.Branches)<8 && s.Carry.ContainsKey(Item.Branches))))nxt=null;
            if (nxt != null && BeginGather(s, t, nxt)) return;
            if (s.Carrying) StartDeliver(s);
            else { ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None; }
        }

        void StartDeliver(Settler s)
        {
            if (!s.Carrying) { ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None; return; }
            if (s.Target != null) { if (s.Target.ClaimedBy == s.Id) s.Target.ClaimedBy = -1; s.Target = null; }
            s.Activity = s.WaterLoad>0?"Несёт воду в лагерь":"Несёт в лагерь";
            if (!StartWalk(s, Camp.Pos + RingOffset(s.Id, 1.5f, 0.2f), Arrive.Deliver))
            { s.Pos = Camp.Pos; s.State = SState.Working; s.Next = Arrive.Deliver; s.WorkLeft = 1f; }
        }

        void FinishDeliver(Settler s)
        {
            var t = s.Task;
            if(s.WaterLoad>0){
                StoredWater=Mathf.Min(WaterCapacity,StoredWater+s.WaterLoad);
                s.WaterLoad=0;
            }
            if (s.CarryFood > 0.001f)
            {
                Camp.Food.Add(s.CarryFoodType, s.CarryFood, s.CarryFoodDay);
                if (t != null) t.DeliveredFood += s.CarryFood;
                s.CarryFood = 0f;
            }
            foreach (var kv in new List<KeyValuePair<Item, float>>(s.Carry))
            {
                Camp.Add(kv.Key, kv.Value);
                if(kv.Key==Item.Stones)Camp.Add(Item.Flake,kv.Value);
                if(kv.Key==Item.DryGrass || (BrushMaterials && kv.Key==Item.Boughs))Camp.Add(Item.Cord,kv.Value);
                if(kv.Key==Item.Logs&&Stock[2]>0)Camp.Add(Item.Logs,1);
                if (t != null) { float v; t.Delivered.TryGetValue(kv.Key, out v); t.Delivered[kv.Key] = v + kv.Value; }
            }
            s.Carry.Clear();
            if (t != null && t.Kind == TaskKind.Hunt)
            {
                t.Present.Remove(s.Id);
                if (t.Present.Count == 0 && t.Status != TaskStatus.Cancelled) CompleteTask(t, t.HuntResult, t.Focus);
            }
            ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None;
        }

        // ---------- Движение ----------
        bool StartWalk(Settler s, Vector2 dest, Arrive next)
        {
            if (!Map.FindPath(s.Pos, dest, tmpPath)) return false;
            s.Path.Clear(); s.Path.AddRange(tmpPath.Points);
            s.PathI = s.Path.Count > 1 ? 1 : 0;
            s.State = SState.Walking; s.Next = next;
            return true;
        }

        void MoveStep(Settler s, float dt)
        {
            float left = dt;
            float baseSpeed = GameConfig.CellsPerMinute * MoveFactor(s);
            while (left > 0f && s.PathI < s.Path.Count)
            {
                Vector2 target = s.Path[s.PathI];
                float sp = baseSpeed / Map.SegmentCost(s.Path[Mathf.Max(0,s.PathI-1)],target);
                float dist = Vector2.Distance(s.Pos, target);
                if (dist < 0.0001f) { s.PathI++; continue; }
                float tNeed = dist / sp;
                if (tNeed <= left) { s.Pos = target; s.PathI++; left -= tNeed; }
                else { s.Pos += (target - s.Pos) / dist * sp * left; left = 0f; }
            }
            RevealIfMoved(s);
            if (s.Next == Arrive.Scout && !s.Returning) ScoutTurnBackCheck(s, dt);
            if (s.PathI >= s.Path.Count && s.State == SState.Walking) OnArrive(s);
        }

        void RevealIfMoved(Settler s)
        {
            if (Vector2.Distance(s.Pos, s.LastReveal) < 2f) return;
            s.LastReveal = s.Pos;
            bool scout = s.Task != null && s.Task.Kind == TaskKind.Scout;
            float vis = scout ? GameConfig.VisionScout : GameConfig.VisionWalk;
            int added = Map.Reveal(s.Pos, vis);
            if (added > 0) { if (scout) s.Task.RevealedCells += added; OnExplored(s.Pos, vis); }
        }

        void OnExplored(Vector2 pos, float vis)
        {
            if(Pack!=null && !Pack.Discovered && Map.IsExplored(Pack.Den)){
                Pack.Discovered=true;
                Notify(Pack.Wolves?"Разведка обнаружила волчье логово.":"Найдены следы смилодона у логова.",Pack.Den,true);
            }
            if (!WaterAnnounced && Map.WaterKnown)
            {
                WaterAnnounced = true; Vector2 sh; Map.NearestKnownShore(Camp.Pos, out sh);
                Notify("Найден источник пресной воды. Жители будут ходить к нему сами.", sh);
            }
            foreach (var h in Map.Herds)
                if (!h.Confirmed && h.Count > 0 && Vector2.Distance(pos, h.Center) <= vis + h.Radius * 0.3f)
                {
                    h.Confirmed = true;
                    Notify(h.Migrating ? Loc.Species(h.Species)+" · стадо в пути." :
                        "Обнаружен ареал: " + Loc.Species(h.Species) + " / " + h.RangeText() + ". Здесь можно назначить охоту.", h.Center);
                }
            foreach (var o in Map.Objects)
                if (o.Kind == ObjKind.Cave && !o.DangerKnown && Vector2.Distance(pos, o.Pos) <= vis * 0.6f)
                {
                    o.DangerKnown = true;
                    Notify(o.CaveDanger ? "Пещера обитаема: там опасные животные." : "Найдена пещера: опасных следов не видно.", o.Pos, o.CaveDanger);
                }
        }

        void OnArrive(Settler s)
        {
            switch (s.Next)
            {
                case Arrive.Fish: s.State=SState.Working;s.WorkLeft=FishMinutes;s.Activity="Ловит рыбу";break;
                case Arrive.Craft: s.State=SState.Working; s.Activity="Мастерит: "+(Queue.Count>0?Craftables[Queue[0]].Name:""); break;
                case Arrive.Gather: ArriveGather(s); break;
                case Arrive.Deliver: s.State = SState.Working; s.WorkLeft = 1f; s.Activity = "Складывает в запас"; break;
                case Arrive.HuntHome: s.State = SState.Working; s.Next = Arrive.Deliver; s.WorkLeft = 1f; s.Activity = "Приносит добычу"; break;
                case Arrive.Drink:
                    s.Drank[Cal.HourOfDay < 12f ? 0 : 1] = true; s.HalfMissed = 0;
                    s.State = SState.Idle; s.Next = Arrive.None; s.Activity = "Пьёт воду"; s.Blocker = null;
                    if(s.WaterLoad<0){
                        s.WaterLoad=BowlPortions;
                        StartDeliver(s);
                    }
                    break;
                case Arrive.Scout:
                    s.State = SState.Working; s.WorkLeft = GameConfig.ScoutSurveyMinutes; s.Activity = "Осматривает местность";
                    float sight=GameConfig.VisionScout*1.5f; if(Cal.IsNight && Stock[3]>0){Stock[3]--;sight*=1.5f;} Map.Reveal(s.Pos, sight); OnExplored(s.Pos, sight);
                    break;
                case Arrive.ScoutHome: FinishScout(s); break;
                case Arrive.Build: s.State = SState.Working; s.Activity = "Строит"; break;
                case Arrive.Hunt: ArriveHunt(s); break;
                case Arrive.Bed:
                    s.State = SState.Sleeping; s.Activity = s.Housed ? "Спит в укрытии" : "Спит под открытым небом"; break;
                case Arrive.RestSpot: s.State = SState.Resting; break;
                case Arrive.Fuel: AddFuel(s); break;
                case Arrive.FireExp: s.State = SState.Working; s.WorkLeft = GameConfig.FireExperimentHours * 60f / WorkSpeed(s, false); s.Activity = "Пробует добыть огонь"; break;
                default: s.State = SState.Idle; break;
            }
        }

        void UpdateWorking(Settler s, float dt)
        {
            switch (s.Next)
            {
                case Arrive.Fish: s.WorkedMin+=dt;s.WorkLeft-=dt;if(s.WorkLeft<=0)Catch(s);break;
                case Arrive.Craft: Craft(s,dt); break;
                case Arrive.Build: DoBuild(s, dt); break;
                case Arrive.Hunt: break;
                default:
                    s.WorkLeft -= dt;
                    if (s.Next == Arrive.Gather || s.Next == Arrive.FireExp) s.WorkedMin += dt;
                    if (s.WorkLeft <= 0f) OnWorkDone(s);
                    break;
            }
        }

        void OnWorkDone(Settler s)
        {
            switch (s.Next)
            {
                case Arrive.Gather: FinishGather(s); break;
                case Arrive.Deliver: FinishDeliver(s); break;
                case Arrive.Scout:
                    s.Returning = true;
                    if (!StartWalk(s, Camp.Pos, Arrive.ScoutHome)) { s.Pos = Camp.Pos; FinishScout(s); }
                    s.Activity = "Возвращается с разведки";
                    break;
                case Arrive.FireExp: FinishFireExp(s); break;
                default: s.State = SState.Idle; s.Next = Arrive.None; break;
            }
        }

        // ---------- Знания и навыки ----------
        void Observe(Settler s)
        {
            if (AgeYears(s) < GameConfig.LightWorkAge) return;
            foreach (var o in Map.Objects)
            {
                if (o.Kind == ObjKind.Cave || HiddenGrass(o)) continue;
                float dx = o.Pos.x - s.Pos.x, dy = o.Pos.y - s.Pos.y;
                if (dx > 6f || dx < -6f || dy > 6f || dy < -6f || dx * dx + dy * dy > 36f) continue;
                if(!Map.CutOff(o.Pos))Contact(s, o);
            }
        }

        void Contact(Settler s, MapObject o)
        {
            long key = s.Id * 100000L + Cal.DayIndex;
            if (!o.Contacts.Add(key)) return;          // повторный контакт того же жителя с тем же объектом в тот же день не считается
            TotalContacts++; TypesSeen.Add(o.Kind);
            if (o.Kind == ObjKind.RootPlant && !RootRecognized)
            {
                RootContacts++;
                if (RootContacts >= GameConfig.MaxExploredTrials)
                { RootRecognized = true; Notify("Растение распознано: съедобные корнеплоды.", o.Pos); }
            }
            var sk = Skills[SkillId.Observation];
            if (sk.State != SkillState.Mastered)
            {
                sk.Actions = TotalContacts; sk.State = SkillState.Learning;
                if (TotalContacts >= 3 && TypesSeen.Count >= 2)
                { sk.State = SkillState.Mastered; Notify("Освоен навык: «Наблюдение за природой». Открываются другие навыки."); }
            }
        }

        void RecordSkill(SkillId id)
        {
            var sk = Skills[id];
            if (sk.State == SkillState.Mastered) return;
            if (id != SkillId.Observation && Skills[SkillId.Observation].State != SkillState.Mastered) return;
            sk.Actions++; sk.Days.Add(Cal.DayIndex); sk.State = SkillState.Learning;
            if (sk.Actions >= 3 && sk.Days.Count >= 2)
            {
                sk.State = SkillState.Mastered;
                Notify("Освоен навык: «" + sk.Name + "»." + (id == SkillId.Fire ? " В меню «Лагерь» доступен костёр." : ""));
            }
        }

        // ---------- Огонь ----------
        bool StartFireExp(Settler s)
        {
            if (!Camp.Take(Tinder, GameConfig.FireExperimentTinder)) return false;
            if (!StartWalk(s, Camp.Pos + new Vector2(2f, 1f), Arrive.FireExp)) { Camp.Add(Tinder, GameConfig.FireExperimentTinder); return false; }
            s.Activity = "Идёт пробовать огонь";
            return true;
        }

        void FinishFireExp(Settler s)
        {
            RecordSkill(SkillId.Fire);
            s.Skill[4] = Mathf.Min(1f, s.Skill[4] + 0.02f);
            if (!FireMastered) Log(s.Nick + " пробует высечь искру камнями. Опытов: " + Skills[SkillId.Fire].Actions + "/3.");
            s.State = SState.Idle; s.Next = Arrive.None;
        }

        bool StartFuel(Settler s)
        {
            var f = Campfire; if (f == null) return false;
            if (!StartWalk(s, f.Pos + new Vector2(1.5f, 0f), Arrive.Fuel)) return false;
            s.Activity = SpareBrush>0 && Camp.Get(Item.Branches)<1f?"Несёт хворост к костру":CanSplitLog && Camp.Get(Item.Branches)<1f?"Несёт бревно к костру":"Несёт ветки к костру";
            return true;
        }

        void AddFuel(Settler s)
        {
            var f = Campfire;
            if (f != null)
            {
                if(f.Fuel<FuelRefillBelow && Camp.Get(Item.Branches)<1f && SpareBrush>0){
                    int bundles=Mathf.Min(4,SpareBrush);
                    if(Camp.Take(Item.Boughs,bundles))Camp.Add(Item.Branches,bundles*2);
                }
                if(f.Fuel<FuelRefillBelow && Camp.Get(Item.Branches)<1f && CanSplitLog && Camp.Take(Item.Logs,1)){
                    Camp.Add(Item.Branches,8);
                    Log(s.Nick+" расколол запасное бревно на 8 порций топлива.");
                }
                float add = Mathf.Min(FuelCapacity - f.Fuel, Camp.Get(Item.Branches));
                if (add > 0.01f) { Camp.Take(Item.Branches, add); f.Fuel += add; Log(s.Nick + " подбросил в костёр " + add.ToString("0") + " веток."); }
            }
            s.State = SState.Idle; s.Next = Arrive.None;
        }

        // ---------- Строительство ----------
        bool BeginBuild(Settler s, WorkTask t)
        {
            var b = t.Site;
            if (b == null || b.Done) return false;
            if (!StartWalk(s, b.Pos, Arrive.Build)) return false;
            s.Site = b; s.Task = t;
            if (!t.Workers.Contains(s.Id)) t.Workers.Add(s.Id);
            s.Activity = "Идёт на стройку";
            return true;
        }

        void DoBuild(Settler s, float dt)
        {
            var b = s.Site;
            if (b == null || b.Done || b.Priority == 0) { ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None; return; }
            s.WorkedMin += dt; s.BuildAccum += dt;
            b.Progress += (Stock[2]>0?1.2f:1)*dt / 60f * WorkSpeed(s, false) / b.LaborHours;
            if (s.BuildAccum >= 60f)
            { s.BuildAccum -= 60f; RecordSkill(SkillId.Shelter); s.Skill[1] = Mathf.Min(1f, s.Skill[1] + 0.01f); }
            if (b.Progress >= 1f) { CompleteBuilding(b); return; }
            if (s.WorkedMin >= GameConfig.WorkDayHours * 60f) { ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None; }
        }

        void CompleteBuilding(Building b)
        {
            b.Progress = 1f; b.Done = true;
            foreach (var t in Tasks)
                if (t.Site == b)
                {
                    foreach (int id in new List<int>(t.Workers)) { var w = Settlers[id]; ReleaseJob(w); w.State = SState.Idle; w.Next = Arrive.None; }
                    t.Status = TaskStatus.Done;
                }
            if (b.Kind == BuildingKind.Shelter) Notify("Укрытие готово: " + GameConfig.ShelterCapacity + " места. Жители заселятся сами.", b.Pos);
            else Notify("Костёр готов. Жители будут подбрасывать ветки сами — держите запас веток.", b.Pos);
        }

        // ---------- Разведка ----------
        bool StartScout(Settler s, WorkTask t)
        {
            if (Camp.Food.Total < t.ProvisionsNeed) return false;
            if (!StartWalk(s, t.Dest, Arrive.Scout)) { t.Block = "Нет прохода к точке"; return false; }
            if (tmpPath.Detour != null) t.Detour = tmpPath.Detour;
            Camp.Food.Consume(t.ProvisionsNeed);
            s.Provisions = t.ProvisionsNeed; s.OutMinutes = 0f; s.Returning = false; s.Task = t;
            t.Workers.Add(s.Id);
            s.Activity = "Идёт на разведку";
            return true;
        }

        void ScoutTurnBackCheck(Settler s, float dt)
        {
            s.OutMinutes += dt;
            int meals = CountMeals(Cal.Minutes, s.OutMinutes);   // обратный путь займёт столько же, сколько прошли
            if (s.Provisions < meals + GameConfig.ProvisionReserve - 0.001f)
            {
                s.Returning = true;
                Notify(s.Nick + " возвращается: запаса хватает лишь на обратный путь с резервом.", s.Pos);
                if (!StartWalk(s, Camp.Pos, Arrive.ScoutHome)) { s.Pos = Camp.Pos; FinishScout(s); }
            }
        }

        void FinishScout(Settler s)
        {
            if (s.Provisions > 0.01f) Camp.Food.Add(FoodType.Plant, s.Provisions, Cal.DayIndex);
            s.Provisions = 0f;
            var t = s.Task;
            if (!s.ScoutInterrupted && t != null && t.Status != TaskStatus.Cancelled)
            {
                CompleteTask(t, "Разведка завершена: открыто " + t.RevealedCells + " клеток карты.", t.Dest);
                RecordSkill(SkillId.Tracking); s.Skill[2] = Mathf.Min(1f, s.Skill[2] + 0.03f);
            }
            s.ScoutInterrupted=false;
            ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None;
        }

        // ---------- Охота ----------
        static readonly float[][] HuntTbl =
        {
            new[]{0.30f,0.08f,0f}, new[]{0.45f,0.06f,0f}, new[]{0.55f,0.04f,0f}, new[]{0.65f,0.03f,0f},          // заяц
            new[]{0.25f,0.20f,0.02f}, new[]{0.40f,0.15f,0.01f}, new[]{0.55f,0.10f,0.01f}, new[]{0.65f,0.07f,0f}, // олень
            new[]{0.10f,0.35f,0.08f}, new[]{0.25f,0.28f,0.05f}, new[]{0.40f,0.20f,0.03f}, new[]{0.55f,0.14f,0.02f}, // зубр
            new[]{0.03f,0.55f,0.20f}, new[]{0.10f,0.45f,0.15f}, new[]{0.20f,0.35f,0.10f}, new[]{0.35f,0.25f,0.06f}  // мамонт
        };
        static readonly float[] HuntYield = { 2f, 24f, 48f, 120f };

        public static int Tier(int group) { return group <= 2 ? 0 : group <= 4 ? 1 : group <= 6 ? 2 : 3; }
        public static float[] HuntRow(Species sp, int group) { return HuntTbl[(int)sp * 4 + Tier(group)]; }
        public static float HuntPortionsFor(Species sp) { return HuntYield[(int)sp]; }

        bool StartHunt(Settler s, WorkTask t)
        {
            if (!StartWalk(s, t.Herd.Center, Arrive.Hunt)) return false;
            s.Task = t; if (!t.Workers.Contains(s.Id)) t.Workers.Add(s.Id);
            s.Activity = "Идёт на охоту";
            return true;
        }

        void ArriveHunt(Settler s)
        {
            var t = s.Task;
            if (t == null || t.Resolved || !t.Active) { ReleaseJob(s); s.State = SState.Idle; s.Next = Arrive.None; return; }
            if (!t.Present.Contains(s.Id)) t.Present.Add(s.Id);
            if (t.WaitStart < 0) t.WaitStart = Cal.Minutes;
            s.State = SState.Working; s.Activity = "Выслеживает добычу";
        }

        void ResolveHunt(WorkTask t)
        {
            t.Resolved = true;
            var group = new List<Settler>();
            foreach (int id in t.Present) if (Settlers[id].Alive) group.Add(Settlers[id]);
            int n = group.Count;
            if (n == 0) { CompleteTask(t, "Охота сорвалась.", t.Focus); return; }
            var row = HuntRow(t.Herd.Species, n);
            bool success = rng.NextDouble() < row[0]+(Stock[1]>0?.12:0) && t.Herd.Count > 0;
            bool injury = rng.NextDouble() < row[1], death = rng.NextDouble() < row[2];
            string sp = Loc.Species(t.Herd.Species);
            Settler victim = null;
            if (death) { victim = group[rng.Next(group.Count)]; group.Remove(victim); Kill(victim, "погиб на охоте (" + sp.ToLower() + ")", true); }
            if (injury && group.Count > 0)
            {
                var h = group[rng.Next(group.Count)];
                h.InjuredUntilDay = Cal.DayIndex + rng.Next(1, 3);
                Notify(h.Nick + " ранен на охоте и несколько дней отдыхает.", h.Pos, true);
            }
            float carried = 0f;
            if (success)
            {
                t.Herd.Count--; if(group.Count>0 && Stock[0]>0)group[0].Carry[Item.Hide]=1;
                float total = HuntYield[(int)t.Herd.Species];
                if (group.Count > 0)
                {
                    float share = Mathf.Min(total / group.Count, GameConfig.CarryDeerPortions);
                    foreach (var h in group)
                    { h.CarryFood = share; h.CarryFoodType = FoodType.RawMeat; h.CarryFoodDay = Cal.DayIndex; carried += share; }
                }
                if(Book.version>=8 && t.Herd.Count==0)Notify("Угодья опустели. Последнее животное добыто.",t.Focus,true);
                else if(Book.version>=8 && t.Herd.Scarce)Notify("В угодьях мало животных. Стоит сменить место охоты.",t.Focus,true);
                RecordSkill(SkillId.Tracking);
            }
            t.HuntResult = success
                ? "Охота удалась: " + sp.ToLower() + ", принесено " + carried.ToString("0") + " порц." + (carried + 0.5f < HuntYield[(int)t.Herd.Species] ? " Остальное не унесли." : "")
                : "Охота не удалась: " + sp.ToLower() + " ушёл.";
            foreach (var h in group)
            {
                h.Skill[3] = Mathf.Min(1f, h.Skill[3] + 0.03f);
                h.Activity = "Возвращается с охоты";
                if (!StartWalk(h, Camp.Pos, Arrive.HuntHome)) { h.Pos = Camp.Pos; OnArrive(h); }
            }
            t.Present.RemoveAll(id => !Settlers[id].Alive);
            if (group.Count == 0) CompleteTask(t, t.HuntResult, t.Focus);
        }

        // ---------- Задачи ----------
        public void CompleteTask(WorkTask t, string text, Vector2 focus)
        {
            if (!t.Active) return;
            t.Status = TaskStatus.Done;
            Notify(text, focus);
        }

        public string DeliveredSummary(WorkTask t)
        {
            var parts = new List<string>();
            if (t.DeliveredFood > 0.05f) parts.Add("пища " + t.DeliveredFood.ToString("0.#"));
            foreach (var kv in t.Delivered) if (kv.Value > 0.05f) parts.Add(MaterialName(kv.Key) + " " + kv.Value.ToString("0"));
            return parts.Count == 0 ? "пока ничего" : string.Join(", ", parts.ToArray());
        }

        bool TriedToday(MapObject o)
        {
            foreach (long k in o.Tried) if (k % 100000L == Cal.DayIndex) return true;
            return false;
        }

        public bool AnyAvailable(WorkTask t)
        {
            foreach (var o in t.Objs)
            {
                if (o.Depleted || HiddenGrass(o) || !Map.IsExplored(o.Pos)) continue;
                if (Map.CutOff(o.Pos)) continue;
                if (!Recognized(o.Kind) && TriedToday(o)) continue;
                return true;
            }
            return false;
        }

        void UpdateTasks()
        {
            bool slow = ((int)Cal.Minutes) % 5 == 0;
            for (int i = 0; i < Tasks.Count; i++)
            {
                var t = Tasks[i];
                if (!t.Active) continue;
                if (t.Kind == TaskKind.Hunt && !t.Resolved && !Map.CutOff(t.Focus) && t.WaitStart >= 0 &&
                    (Cal.Minutes - t.WaitStart >= GameConfig.HuntWaitMinutes || t.Present.Count >= GameConfig.HuntMaxHunters)) ResolveHunt(t);
                if(t.Kind==TaskKind.Gather && t.Workers.Count==0){
                    if(SeasonalSupplies && !slow && t.Status==TaskStatus.Waiting && t.Block!=null && !ZoneCut(t))continue;
                    if(slow && !ZoneCut(t)){
                        bool available=AnyAvailable(t);
                        if(SeasonalSupplies){
                            bool food=FoodDays>=3f,sticks=Camp.Get(Item.Branches)>=DailyFuel*4,brush=Camp.Get(Item.Boughs)>=24;
                            bool waiting=false,ready=false;
                            foreach(var o in t.Objs){
                                if(!Map.IsExplored(o.Pos) || Map.CutOff(o.Pos))continue;
                                if(o.Depleted){waiting|=o.RegrowDay>=0;continue;}
                                if(HiddenGrass(o))continue;
                                if(EnoughForNow(o.Kind,food,sticks,brush)){waiting=true;continue;}
                                if(Recognized(o.Kind) || !TriedToday(o)){ready=true;break;}
                            }
                            if(waiting && !ready){
                                t.Status=TaskStatus.Waiting;
                                t.Block=available?"Запас пополнен":"Ожидает восстановления ресурсов";
                                t.NextStep="Сбор возобновится автоматически.";
                                continue;
                            }
                        }
                        if(!available){
                            CompleteTask(t,"Доступные ресурсы зоны закончились. Доставлено: "+DeliveredSummary(t)+".",t.Focus);
                            continue;
                        }
                    }
                }
                RefreshStatus(t);
            }
            Tasks.RemoveAll(x => !x.Active);
        }

        void RefreshStatus(WorkTask t)
        {
            int mv = 0, wk = 0;
            foreach (int id in t.Workers) { var s = Settlers[id]; if (!s.Alive) continue; if (s.State == SState.Walking) mv++; else if (s.State == SState.Working) wk++; }
            t.Block = null; t.NextStep = null;
            if (t.Kind == TaskKind.Build && t.Priority == 0)
            { t.Status = TaskStatus.Paused; t.Block = "Приоритет нулевой: работа приостановлена."; t.NextStep = "Поставьте средний или высокий приоритет."; return; }
            if (Map.FloodStage!=0 && ((t.Kind==TaskKind.Gather ? ZoneCut(t) : Map.CutOff(t.Focus)) ||
                (t.Workers.Count>0 && t.Workers.TrueForAll(id=>Settlers[id].Stranded))))
            {
                t.Status=TaskStatus.Paused;t.Block=WorldMap.NoRoute;
                t.NextStep="Жители продолжат работу, когда путь откроется.";
                return;
            }
            if (wk > 0) { t.Status = TaskStatus.Working; return; }
            if (mv > 0) { t.Status = TaskStatus.Moving; return; }
            if (Cal.IsNight)
            { t.Status = TaskStatus.Paused; t.Block = "Ночь: жители отдыхают. Прогресс сохранён."; t.NextStep = "Работа продолжится на рассвете."; return; }
            if (t.Kind == TaskKind.Scout && Camp.Food.Total < t.ProvisionsNeed)
            {
                t.Status = TaskStatus.Paused;
                t.Block = "Не хватает пищи в дорогу: нужно " + t.ProvisionsNeed.ToString("0") + ", в запасе " + Camp.Food.Total.ToString("0") + ".";
                t.NextStep = "Добудьте пищу (зона сбора) или выберите точку ближе.";
                return;
            }
            bool anyAble = false;
            foreach (var s in Settlers) if (s.Alive && AgeYears(s) >= GameConfig.LightWorkAge && Allowed(s, false, false, false)) { anyAble = true; break; }
            if (!anyAble) { t.Status = TaskStatus.Paused; t.Block = "Некому работать: все отдыхают или ранены."; t.NextStep = "Подождите восстановления жителей."; return; }
            if (t.Detour != null) t.NextStep = t.Detour;
            t.Status = TaskStatus.Waiting;
        }

        public int[] StageCounts(WorkTask t)
        {
            var c = new int[4];
            foreach (int id in t.Workers)
            {
                var s = Settlers[id];
                if (!s.Alive) continue;
                if (s.Next == Arrive.Gather) { if (s.State == SState.Walking) c[0]++; else c[1]++; }
                else if (s.Next == Arrive.Deliver) { if (s.State == SState.Walking) c[2]++; else c[3]++; }
            }
            return c;
        }
    }
}
