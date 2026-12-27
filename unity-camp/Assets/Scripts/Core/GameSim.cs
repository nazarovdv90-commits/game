using System;
using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace DalnyRubezh
{
    public class GameSetup
    {
        public Biome Biome; public SeasonId StartSeason; public int Seed = 1, Size=WorldMap.StandardSize, WorldVersion=WorldMap.CurrentVersion;
        public int Population = 11, Children = 1; public bool Southern;
    }

    public class Objective { public string Title, Detail; public bool Done; }

    /// <summary>
    /// Симуляция "Стоянки" в реальном времени. Игрок создаёт задачи (зона, точка, место постройки);
    /// исполнителей выбирают жители сами (GameSim.Behaviour.cs). Не зависит от визуала.
    /// </summary>
    public partial class GameSim
    {
        public GameSetup Setup; public WorldMap Map; public ClimateProfile Clim; public GameCalendar Cal; public Settlement Camp;
        public List<Settler> Settlers = new List<Settler>();
        public List<WorkTask> Tasks = new List<WorkTask>();
        public List<Notice> Notices = new List<Notice>();
        public List<LogEntry> Journal = new List<LogEntry>();
        public Dictionary<SkillId, SkillTrack> Skills = new Dictionary<SkillId, SkillTrack>();
        public Outcome Result = Outcome.Playing; public string ResultText;
        public int Deaths, PreventableDeaths, TaskSeq, BuildSeq;
        public Weather Weather; public bool Heatwave; public int DaysSinceRain = 99; public SeasonId Season;
        public bool SpoilageEnabled = GameConfig.SpoilageEnabledDefault;
        public int TrialDay; public bool TrialPassed, TrialWarned; public string TrialText;
        public int SettledStreak; public bool SettlingEnded;
        public float TotalSpoiled; public int Births;
        public bool RootRecognized; public int RootContacts, TotalContacts; public HashSet<ObjKind> TypesSeen = new HashSet<ObjKind>();
        public bool WaterAnnounced;
        Rng rng; PathInfo tmpPath = new PathInfo(); int lastFoodWarnDay = -1;

        // ---------- Создание ----------
        public static GameSim Create(GameSetup su,WorldMap prepared=null)
        {
            var g = new GameSim { Setup = su };
            g.Book=new Chronicle{size=su.Size,version=su.Size==WorldMap.LegacySize?2:su.WorldVersion,seed=su.Seed,biome=(int)su.Biome,season=(int)su.StartSeason,population=su.Population,kids=su.Children,south=su.Southern};
            g.rng = new Rng(su.Seed * 7919 + 13);
            g.Clim = ClimateProfile.Get(su.Biome);
            g.Map = prepared ?? WorldMap.Generate(su.Seed, su.Biome,su.Southern,su.Size,su.WorldVersion);
            g.Cal = new GameCalendar
            {
                StartMonth = GameCalendar.StartMonthFor(su.Southern), StartSeason = su.StartSeason, Profile = g.Clim, Minutes = 6 * 60
            };
            g.Camp = new Settlement { Pos = g.Map.Start };
            if(!g.WinterStart) g.Camp.Food.Add(FoodType.Plant, GameConfig.StartBerries, 0);
            g.Camp.Add(Item.Branches, GameConfig.StartBranches);
            g.Camp.Add(Item.Stones, GameConfig.StartStones);
            g.BrushMaterials=g.Book.version>=11 && HousingPlan.BrushRegion(su.Biome);
            g.InitSkills();
            g.CreateSettlers(su);
            if(g.WinterStart){
                g.Camp.Food.Add(FoodType.RawMeat,4*g.DailyRation,0);
                g.Camp.Add(Item.Boughs,6);
            }
            g.TrialDay = g.rng.Next(GameConfig.TrialDayMin, GameConfig.TrialDayMax + 1);
            if(g.Book.version>=9)g.InitPredators();
            g.RollWeather();
            g.RefreshSeason();
            g.Cal.Minutes = (g.Cal.Dawn + 0.5f) * 60f;     // старт - вскоре после рассвета
            g.Log("Община из " + g.Settlers.Count + " жителей пришла на новое место. Регион: " + g.Clim.RegionName() + ".");
            g.OnExplored(g.Camp.Pos, GameConfig.StartVision);
            g.Meal(true);
            if(g.SeasonalSupplies && g.WinterStart)g.Notify("Мяса на четыре дня. Отметьте коренья, ветки и хворост. Дополните сбор рыбалкой или охотой.");
            else if(g.WinterStart) g.Notify("Мяса взяли на четыре дня. Включите рыбалку в меню охоты.");
            g.ForecastWarnings();
            return g;
        }

        void InitSkills()
        {
            Action<SkillId, string, string> add = (id, n, h) => Skills[id] = new SkillTrack { Id = id, Name = n, Hint = h };
            add(SkillId.Observation, "Наблюдение за природой", "Три встречи минимум с двумя видами природных объектов.");
            add(SkillId.Gathering, "Сбор природных ресурсов", "Три сбора минимум в два разных дня.");
            add(SkillId.Fire, "Освоение огня", FireHint);
            add(SkillId.Shelter, "Строительство укрытий", "Три часа работы на стройке минимум в два разных дня.");
            add(SkillId.Tracking, "Ориентирование и выслеживание", "Три вылазки (разведка или охота) минимум в два разных дня.");
        }

        void CreateSettlers(GameSetup su)
        {
            int pop = Mathf.Clamp(su.Population, GameConfig.MinPopulation, GameConfig.MaxPopulation);
            int kids = Mathf.Clamp(su.Children, 0, GameConfig.MaxChildren);
            var names = new List<string>(Loc.Nicknames);
            for (int i = names.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = names[i]; names[i] = names[j]; names[j] = t; }
            for (int i = 0; i < pop; i++)
            {
                bool child = i < kids;
                var s = new Settler { Id = i, Nick = names[i] };
                int age = child ? rng.Next(3, 12) : rng.Next(16, 39);
                if (!child && i < kids + 2) { s.Sex = Sex.Female; age = rng.Next(20, 33); }
                else s.Sex = rng.NextDouble() < 0.5 ? Sex.Female : Sex.Male;
                s.BirthDay = -(age * 360 + rng.Next(0, 360));
                for (int k = 0; k < 5; k++) { s.Skill[k] = 0.05f + (float)rng.NextDouble() * 0.45f; s.Incl[k] = (float)rng.NextDouble(); }
                float a = (float)(rng.NextDouble() * Math.PI * 2), r = 2f + (float)rng.NextDouble() * 4f;
                s.Pos = Camp.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; s.LastReveal = s.Pos;
                s.History.Add("Пришёл с общиной. Возраст: " + age + ".");
                Settlers.Add(s);
            }
        }

        // ---------- Журнал, уведомления ----------
        public void Log(string text, bool bad = false)
        {
            Journal.Add(new LogEntry { Day = Cal.DayNumber, Time = Cal.TimeText(), Text = text, Bad = bad });
            if (Journal.Count > 600) Journal.RemoveAt(0);
        }
        public void Notify(string text, bool bad = false) { Notices.Add(new Notice { Text = text, Bad = bad }); Log(text, bad); }
        public void Notify(string text, Vector2 focus, bool bad = false)
        {
            Notices.Add(new Notice { Text = text, Bad = bad, Focus = focus, HasFocus = true }); Log(text, bad);
        }
        public void UpdateNotices(float realDt)
        {
            for (int i = Notices.Count - 1; i >= 0; i--)
            {
                Notices[i].Age += realDt;
                if (Notices[i].Age >= GameConfig.NoticeSeconds) Notices.RemoveAt(i);
            }
        }

        // ---------- Состояния ----------
        public int AgeYears(Settler s) { return (Cal.DayIndex - s.BirthDay) / 360; }
        public bool IsChild(Settler s) { return AgeYears(s) < GameConfig.WorkAge; }
        public int Alive { get { int n = 0; foreach (var s in Settlers) if (s.Alive) n++; return n; } }
        public int AliveChildren { get { int n = 0; foreach (var s in Settlers) if (s.Alive && IsChild(s)) n++; return n; } }
        public bool IsInjured(Settler s) { return Cal.DayIndex < s.InjuredUntilDay; }
        public int PregMonth(Settler s) { return s.PregStartDay < 0 ? 0 : (Cal.DayIndex - s.PregStartDay) / GameConfig.DaysPerMonth + 1; }
        public int PostDays(Settler s)
        {
            if (s.PostpartumDay < 0) return -1;
            int d = Cal.DayIndex - s.PostpartumDay; return d >= 90 ? -1 : d;
        }
        bool WinterStart => Book.version>=12 && Setup.Biome==Biome.Tundra && Setup.StartSeason==SeasonId.Winter;
        public bool SeasonalSupplies => Book.version>=15;
        public float DailyFuel => GameConfig.NightFuelBranches +
            (Temp==TempClass.Cold ? (24-Cal.NightHours)*GameConfig.BranchesPer5Hours/5f*(SeasonalSupplies?.25f:1f) : 0f);
        public float AvailableFuel => (Campfire?.Fuel??0)+Camp.Get(Item.Branches)+
            (ShelterCapacity>=Alive ? Mathf.Max(0,Camp.Get(Item.Logs)-2)*8+SpareBrush*2 : 0);
        public bool WinterFishing => Book.version>=12 && Setup.Biome==Biome.Tundra && Season==SeasonId.Winter;
        public float FoodDays { get { int n = Alive; return n == 0 ? 0f : Camp.Food.Total / (n * GameConfig.FoodPerDay); } }
        public float DailyRation { get { return Alive * GameConfig.FoodPerDay; } }
        public float Reserve { get { return DailyRation + GameConfig.ReserveExtraFood; } }
        public static float FoodTargetWithLoss(int pop)
        {
            float raw = pop * GameConfig.FoodPerDay * 22f + (pop * GameConfig.FoodPerDay + GameConfig.ReserveExtraFood);
            return Mathf.Ceil(raw * (1f + GameConfig.ForecastLoss));
        }
        public int ShelterCapacity { get { int c = 0; foreach (var b in Camp.Buildings) if (b.Kind == BuildingKind.Shelter && b.Done && !Map.CutOff(b.Pos)) c += b.Capacity; return c; } }
        public Building Campfire {
            get {
                Building first=null;
                foreach(var b in Camp.Buildings){
                    if(b.Kind!=BuildingKind.Campfire || !b.Done || Map.CutOff(b.Pos))continue;
                    if(Pack==null || (b.Pos-Camp.Pos).sqrMagnitude<=FireRadius*FireRadius)return b;
                    first=first??b;
                }
                return first;
            }
        }
        public bool FireMastered { get { return Skills[SkillId.Fire].State == SkillState.Mastered; } }

        void RefreshSeason()
        {
            var b = Cal.BaseSeason;
            Season = (Setup.Biome == Biome.Desert && DaysSinceRain <= 5) ? SeasonId.AfterRain : b;
            Cal.RefreshDaylight(Season);
        }

        void RollWeather()
        {
            float rain, storm, heat;
            Clim.WeatherChances(Cal.BaseSeason, out rain, out storm, out heat);
            double r = rng.NextDouble();
            Weather = r < storm ? Weather.Storm : r < storm + rain ? Weather.Rain : Weather.Clear;
            Heatwave = Clim.Temp(Cal.BaseSeason) == TempClass.Hot && rng.NextDouble() < heat;
            if (Weather != Weather.Clear) DaysSinceRain = 0; else DaysSinceRain++;
        }

        public TempClass Temp { get { return Clim.Temp(Season); } }
        public float WeatherGatherMult { get { return Weather == Weather.Storm ? GameConfig.StormGatherMult : Weather == Weather.Rain ? GameConfig.RainGatherMult : 1f; } }
        public float SeasonGatherMult { get { return Clim.GatherMultiplier(Season); } }

        // ---------- Ход времени ----------
        public void Step(float dtMin)
        {
            float left = dtMin;
            while (left > 0.0001f && Result == Outcome.Playing)
            {
                float d = Mathf.Min(1f, left);
                Tick(d); left -= d;
            }
        }

        static bool Crossed(double prev, double now, float hour)
        {
            for (int d = (int)Math.Floor(prev / 1440.0); d <= (int)Math.Floor(now / 1440.0); d++)
            {
                double t = d * 1440.0 + hour * 60.0;
                if (t > prev && t <= now) return true;
            }
            return false;
        }

        void Tick(float d)
        {
            double prev = Cal.Minutes; Cal.Minutes += d; double now = Cal.Minutes;
            if (Crossed(prev, now, 12f)) HalfCheck(0);
            if (Math.Floor(prev / 1440.0) != Math.Floor(now / 1440.0)) NewDay();
            if (Crossed(prev, now, GameConfig.MorningMealHour)) Meal(true);
            if (Crossed(prev, now, GameConfig.EveningMealHour)) Meal(false);
            if(Book.version>=8)MoveHerds(prev,now,d);
            BurnFuel(d);
            if(Pack!=null)UpdatePredators(prev,now,d);
            for (int i = 0; i < Settlers.Count; i++) UpdateSettler(Settlers[i], d);
            UpdateTasks();
        }

        void BurnFuel(float dt)
        {
            var f = Campfire;
            if (f == null) return;
            f.Lit = f.Fuel > 0.001f && (Cal.IsNight || Temp == TempClass.Cold);
            if (!f.Lit) return;
            float perHour = Cal.IsNight ? GameConfig.NightFuelBranches / Mathf.Max(1f, Cal.NightHours) : GameConfig.BranchesPer5Hours / 5f * (SeasonalSupplies ? .25f : 1f);
            f.Fuel -= perHour * dt / 60f;
            if (f.Fuel <= 0f)
            {
                f.Fuel = 0f; f.Lit = false;
                if (Cal.IsNight) f.OutAtNight = true;
                Notify("Костёр погас: кончилось топливо.", f.Pos, true);
            }
        }

        // ---------- Питание и вода ----------
        public bool IsAway(Settler s)
        {
            return s.Task != null && (s.Task.Kind == TaskKind.Scout || s.Task.Kind == TaskKind.Hunt) &&
                   (s.Next == Arrive.Scout || s.Next == Arrive.ScoutHome || s.Next == Arrive.Hunt || s.Next == Arrive.HuntHome);
        }

        public static int CountMeals(double from, double len)
        {
            return GameCalendar.CountHourMarks(from, len, GameConfig.MorningMealHour) + GameCalendar.CountHourMarks(from, len, GameConfig.EveningMealHour);
        }

        void Meal(bool morning)
        {
            int hungry = 0;
            var diners=Settlers;
            if(Book.version>=13 && Camp.Food.Total<Alive){
                // Order a copy only. Job assignment and replay depend on the original list.
                diners=new List<Settler>(Settlers);
                diners.Sort((a,b)=>{
                    int missed=b.MealsMissed.CompareTo(a.MealsMissed);
                    return missed!=0?missed:a.Id.CompareTo(b.Id);
                });
            }
            foreach (var s in diners)
            {
                if (!s.Alive) continue;
                if (IsAway(s) && s.Provisions >= 0.99f) { s.Provisions -= 1f; s.MealsMissed = 0; continue; }
                float got = s.Stranded ? 0f : Camp.Food.Consume(1f);
                if (got >= 0.99f) s.MealsMissed = 0;
                else
                {
                    s.MealsMissed++; hungry++;
                    if (s.MealsMissed >= GameConfig.HungerDeathMeals) Kill(s, "голод", true);
                }
            }
            if (hungry > 0) Notify("Не хватило пищи: голодают жителей — " + hungry + ". Нужны сбор или охота.", true);
        }

        void HalfCheck(int half)
        {
            foreach (var s in Settlers)
            {
                if (!s.Alive) continue;
                if (!s.Drank[half]) { s.HalfMissed++; s.HalfMissedToday++; if (s.HalfMissed >= GameConfig.ThirstDeathHalfDays) Kill(s, "жажда", true); }
                else s.HalfMissed = 0;
            }
        }

        // ---------- Смена суток ----------
        void NewDay()
        {
            HalfCheck(1);
            foreach (var s in Settlers) { s.Drank[0] = s.Drank[1] = false; }
            if (SpoilageEnabled)
            {
                float lost = Camp.Food.EndOfDay(Temp, Heatwave, Clim.ShelfLifeMult);
                TotalSpoiled += lost;
                if (lost >= 1f) Log("Испортилось пищи: " + lost.ToString("0.#") + " порц.", true);
            }
            UpdateStress();
            foreach (var o in Map.Objects)
                if (o.Depleted && o.RegrowDay >= 0f && Cal.DayIndex + 1 >= o.RegrowDay) { o.Depleted = false; o.RegrowDay = -1f; }
            foreach (var s in Settlers) { s.HousedLastNight = s.Housed; s.HalfMissedToday = 0; }
            // новый день
            RefreshSeasonAfterDayStart();
            SeasonalFlood();
            
            if(Book.version>=8)HerdCalendar();
            if (Cal.DayNumber == 3) Notify("Завершён второй день.");
            Births_Check();
            TrialCheck();
            SettlingCheck();
            ForecastWarnings();
            VictoryCheck();
        }

        void RefreshSeasonAfterDayStart()
        {
            var prevSeason = Season;
            RollWeather(); RefreshSeason();
            if (prevSeason != Season) Notify("Сезон сменился: " + Loc.SeasonShort(Season, Setup.Biome) + ".");
            if (Weather != Weather.Clear) Log("Погода: " + Loc.WeatherName(Weather, Setup.Biome) + ".");
            if (Heatwave) Log("Сильная жара: пища портится быстрее.", true);
            foreach (var b in Camp.Buildings) b.OutAtNight = false;
        }

        int nextFuelWarning;
        void ForecastWarnings()
        {
            if (!Map.WaterKnown && Cal.DayNumber >= 1)
                Notify("Источник воды неизвестен. Отправьте разведку — без воды жители слабеют.", true);
            if(SeasonalSupplies && Campfire!=null && AvailableFuel<DailyFuel*2 && Cal.DayIndex>=nextFuelWarning)
            {
                nextFuelWarning=Cal.DayIndex+2;
                Notify("Топлива меньше чем на двое суток. Расширьте зону сбора веток и хвороста.",true);
            }
            if (FoodDays < 1.5f && lastFoodWarnDay != Cal.DayIndex)
            {
                lastFoodWarnDay = Cal.DayIndex;
                Notify("Пищи хватит примерно на " + FoodDays.ToString("0.0") + (WinterFishing ? (Fishing ? " дн. Организуйте охоту." : " дн. Включите рыбалку.") : " дн. Отметьте зону сбора ягод."), true);
            }
        }

        void UpdateStress()
        {
            bool cold = Temp == TempClass.Cold, hot = Temp == TempClass.Hot;
            var fire = Campfire;
            foreach (var s in Settlers)
            {
                if (!s.Alive) continue;
                float threat = cold ? GameConfig.StressColdPerDay : hot ? GameConfig.StressHotPerDay : 0f;
                float relief = 0f;
                if (s.Housed) relief += 1f;
                if (cold && fire != null && !fire.OutAtNight && fire.Fuel + (fire.Lit ? 1f : 0f) > 0f) relief += 1f;
                float thirst = s.HalfMissedToday > 0 ? GameConfig.StressThirstPerDay : 0f;
                float delta = threat + thirst - relief;
                float before = s.Stress;
                if (delta > 0f) s.Stress = Mathf.Min(12f, s.Stress + delta); else s.Stress = Mathf.Max(0f, s.Stress - 1f);
                if (before < GameConfig.StressMild && s.Stress >= GameConfig.StressMild)
                    Notify(s.Nick + " испытывает стресс от " + (cold ? "холода" : hot ? "жары" : "жажды") + ". Помогут укрытие, " + (cold ? "костёр" : "тень") + " и вода.", s.Pos, true);
                if (before < GameConfig.StressHeavy && s.Stress >= GameConfig.StressHeavy)
                    Notify(s.Nick + ": тяжёлая работа недоступна, скорость снижена.", s.Pos, true);
                if (s.Stress >= GameConfig.StressCritical)
                {
                    s.CriticalDays++;
                    if (s.CriticalDays == 1) Notify(s.Nick + " в опасности: нужно улучшить условия.", s.Pos, true);
                    if (s.CriticalDays >= GameConfig.StressCriticalDeathDays) Kill(s, cold ? "переохлаждение" : hot ? "тепловой удар" : "истощение", true);
                }
                else s.CriticalDays = 0;
            }
        }

        // ---------- Демография ----------
        void Births_Check()
        {
            int day = Cal.DayIndex;
            foreach (var w in Settlers)
            {
                if (!w.Alive || w.PregStartDay < 0) continue;
                if (day - w.PregStartDay >= GameConfig.PregnancyMonths * GameConfig.DaysPerMonth)
                {
                    w.PregStartDay = -1; w.PostpartumDay = day;
                    if (Alive >= GameConfig.SettlementPopLimit) continue;
                    var names = new List<string>(Loc.Nicknames);
                    names.RemoveAll(n => Settlers.Exists(x => x.Nick == n));
                    var c = new Settler
                    {
                        Id = Settlers.Count, Nick = names.Count > 0 ? names[rng.Next(names.Count)] : "Малыш" + Settlers.Count,
                        Sex = rng.NextDouble() < 0.5 ? Sex.Female : Sex.Male, BirthDay = day, Pos = w.Pos
                    };
                    c.LastReveal = c.Pos; c.History.Add("Родился в день " + Cal.DayNumber + ".");
                    Settlers.Add(c); Births++;
                    Notify("Родился ребёнок: " + c.Nick + ".", w.Pos);
                }
            }
            if (day > 0 && day % (12 * GameConfig.DaysPerMonth) == 0) YearlyPregnancyChecks();
        }

        void YearlyPregnancyChecks()
        {
            int pop = Alive;
            foreach (var w in Settlers)
            {
                if (!w.Alive || w.Sex != Sex.Female || w.PregStartDay >= 0) continue;
                int age = AgeYears(w); float p;
                if (age >= 16 && age <= 19) p = GameConfig.PregBase16;
                else if (age >= 20 && age <= 34) p = GameConfig.PregBase20;
                else if (age >= 35 && age <= 39) p = GameConfig.PregBase35;
                else continue;
                if (pop + 1 > GameConfig.SettlementPopLimit) continue;
                if (AliveChildren + 1 > (pop + 1) * GameConfig.MaxChildShare) continue;
                if (w.MealsMissed > 0 || w.HalfMissed > 0 || IsInjured(w)) continue;
                if (FoodDays < 3f || ShelterCapacity < pop) p *= 0.5f;
                if (rng.NextDouble() < p) { w.PregStartDay = Cal.DayIndex; Log(w.Nick + " ждёт ребёнка."); }
            }
        }

        // ---------- Смерть ----------
        public void Kill(Settler s, string cause, bool preventable)
        {
            if (!s.Alive) return;
            s.Alive = false; s.DeathCause = cause; s.DeathDay = Cal.DayNumber;
            Deaths++; if (preventable) PreventableDeaths++;
            ReleaseJob(s);
            foreach (var b in Camp.Buildings) b.Occupants.Remove(s.Id);
            foreach (var t in Tasks) t.Present.Remove(s.Id);
            s.History.Add("Погиб на " + Cal.DayNumber + "-й день: " + cause + ".");
            Notify(s.Nick + " погиб: " + cause + ".", s.Pos, true);
            int counted = GameConfig.DefeatOnlyPreventable ? PreventableDeaths : Deaths;
            bool active = !GameConfig.DefeatOnlyInSettlingPeriod || !SettlingEnded;
            if (active && counted >= GameConfig.DefeatDeaths)
            { Result = Outcome.Defeat; ResultText = "Погибло жителей: " + counted + ". Община не удержалась на новом месте."; }
            else if (Alive == 0) { Result = Outcome.Defeat; ResultText = "Не осталось живых."; }
        }

        // ---------- Период становления, испытание, победа ----------
        bool SettledNow()
        {
            return ShelterCapacity > 0 && FireMastered && Camp.Food.Total >= DailyRation && Map.WaterKnown;
        }

        void SettlingCheck()
        {
            if (SettlingEnded) return;
            if (SettledNow())
            {
                SettledStreak++;
                if (SettledStreak >= GameConfig.SettledDaysNeeded)
                { SettlingEnded = true; Notify("Период становления завершён: община прожила " + GameConfig.SettledDaysNeeded + " дней с жильём, огнём, пищей и водой."); }
            } else SettledStreak=0;
        }

        public string TrialKind()
        {
            if(Pack!=null)return Pack.Wolves?"набег волков":"нападение смилодона";
            switch (Setup.Biome)
            {
                case Biome.Desert: return "жара и нехватка воды";
                case Biome.Tundra: return "холод и метель";
                case Biome.Steppe: return Map.TigersPresent ? "нападение хищников" : "погода и нехватка ресурсов";
                default: return Map.TigersPresent ? "нападение хищников" : "климатическое испытание";
            }
        }

        public bool TrialReady(out string missing)
        {
            var miss = new List<string>();
            int pop = Alive; var fire = Campfire;
            if (ShelterCapacity < pop) miss.Add("жилья на " + pop + " мест (есть " + ShelterCapacity + ")");
            bool needFire = Setup.Biome == Biome.MixedForest || Setup.Biome == Biome.Tundra || Pack!=null || Map.TigersPresent || Setup.Biome == Biome.ConiferForest || Setup.Biome == Biome.BirchForest;
            if (needFire && (fire == null || fire.Fuel < 1f)) miss.Add("горящий костёр с топливом");
            if (Setup.Biome == Biome.Desert && !Map.WaterKnown) miss.Add("известный источник воды");
            if (Camp.Food.Total < Reserve) miss.Add("резерв пищи " + Reserve.ToString("0") + " порц.");
            missing = string.Join(", ", miss.ToArray());
            return miss.Count == 0;
        }

        void TrialCheck()
        {
            if (TrialPassed) return;
            int dn = Cal.DayNumber;
            if(Pack!=null){
                if(dn==TrialDay-2 && !TrialWarned){
                    TrialWarned=true;
                    Notify("Через два дня хищники придут за едой. Запасите топливо.",true);
                }
                if(dn==TrialDay)Notify("Налёт после заката. Нужен костёр у запасов в центре лагеря.",Camp.Pos,true);
                return;
            }
            if (dn == TrialDay - 2 && !TrialWarned)
            { TrialWarned = true; Notify("Через два дня ожидается испытание: " + TrialKind() + ". Проверьте цели этапа."); }
            if (dn == TrialDay)
            {
                string m;
                if (TrialReady(out m)) { TrialPassed = true; Notify("Испытание пройдено: " + TrialKind() + "."); }
                else
                {
                    TrialDay = dn + GameConfig.TrialRetryDays; TrialWarned = false;
                    Notify("Испытание (" + TrialKind() + ") пока не пройдено — не готово: " + m + ". Повтор на " + TrialDay + "-й день.", true);
                }
            }
        }

        public List<Objective> GetObjectives()
        {
            var l = new List<Objective>();
            string m; bool ready = TrialReady(out m);
            l.Add(new Objective
            {
                Title = "Пища: резерв " + Reserve.ToString("0") + " порц.",
                Detail = "Запас " + Camp.Food.Total.ToString("0") + ", хватит на " + FoodDays.ToString("0.0") + " дн.", Done = Camp.Food.Total >= Reserve
            });
            l.Add(new Objective
            {
                Title = "Вода: источник известен",
                Detail = Map.WaterKnown ? "Жители ходят к источнику сами" : "Источник не найден — нужна разведка", Done = Map.WaterKnown
            });
            l.Add(new Objective
            {
                Title = "Огонь освоен",
                Detail = FireMastered ? "Костёр доступен в меню «Лагерь»" : "Опыты: " + Skills[SkillId.Fire].Actions + "/3 (камни и "+MaterialName(Tinder)+")", Done = FireMastered
            });
            l.Add(new Objective
            {
                Title = "Жильё на всю общину",
                Detail = "Мест " + ShelterCapacity + " из " + Alive + "", Done = ShelterCapacity >= Alive && ShelterCapacity > 0
            });
            l.Add(new Objective
            {
                Title = "Испытание: " + TrialKind() + " (день " + TrialDay + ")",
                Detail = TrialPassed ? "Пройдено" : Pack!=null ? PredatorGoal(ready,m) : (ready ? "Община готова" : "Не готово: " + m), Done = TrialPassed
            });
            return l;
        }

        void VictoryCheck()
        {
            if (Endurance || Result != Outcome.Playing || !TrialPassed) return;
            foreach (var o in GetObjectives()) if (!o.Done) return;
            Result = Outcome.Victory;
            ResultText = "Все цели этапа выполнены на " + Cal.DayNumber + "-й день. Погибло: " + Deaths + ".";
        }
    }
}
