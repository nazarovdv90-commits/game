using System;
using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    public enum SState { Idle, Walking, Working, Sleeping, Resting }
    public enum Arrive { None, Gather, Deliver, Drink, Scout, ScoutHome, Build, Hunt, HuntHome, Bed, RestSpot, Fuel, Fish, Craft, FireExp }
    public enum Stage { None, Path, Gather, Carry, Deliver }

    public class Settler
    {
        public int Id; public string Nick; public Sex Sex; public int BirthDay;
        public bool Alive = true; public string DeathCause; public int DeathDay;
        public Vector2 Pos, LastReveal, VisualPrevious; public bool HasPrevious;
        public SState State; public Arrive Next;
        public List<Vector2> Path = new List<Vector2>(); public int PathI;
        public float WorkLeft;
        public WorkTask Task; public MapObject Target; public Building Site;
        public Dictionary<Item, float> Carry = new Dictionary<Item, float>();
        // Negative means an empty vessel on the way to the shore.
        public int WaterLoad;
        public float CarryFood; public FoodType CarryFoodType; public int CarryFoodDay;
        public float[] Skill = new float[5];   // сбор, строительство, разведка, охота, ремёсла/огонь
        public float[] Incl = new float[5];
        public int MealsMissed, HalfMissed, HalfMissedToday;
        public bool[] Drank = new bool[2];
        public float WorkedMin, Stress; public int CriticalDays;
        public int InjuredUntilDay = -1, PregStartDay = -1, PostpartumDay = -1;
        public bool Housed, HousedLastNight, Stranded, ScoutInterrupted;
        public float Provisions, OutMinutes; public bool Returning;
        public float ObsTimer, BuildAccum; public double IdleUntil, RetryDrink;
        public string BeforeFlood;
        public string Activity = "Отдыхает"; public string Blocker;
        public List<string> History = new List<string>();

        public float CarryWeight
        {
            get
            {
                float w = CarryFood * GameConfig.FoodWeight + Mathf.Max(0,WaterLoad);
                foreach (var kv in Carry) w += kv.Value * GameConfig.WeightOf(kv.Key);
                return w;
            }
        }
        public bool Carrying { get { return CarryFood > 0.001f || CarryWeight > 0.001f; } }
    }

    public class Building
    {
        public int Id; public BuildingKind Kind; public Vector2 Pos;
        public float Progress, LaborHours; public bool Done;
        public int Priority = 1;            // 0 - пауза, 1 - средний, 2 - высокий
        public float Fuel; public bool Lit, OutAtNight;
        public List<int> Occupants = new List<int>();
        public Quaternion Orientation => Quaternion.Euler(0, ((Id * 17) % 47) - 23, 0);
        public Vector2 Entrance {
            get {
                var d = Orientation * Vector3.back;
                return Pos + new Vector2(d.x, d.z) * (4f / GameConfig.CellMeters);
            }
        }
        public int Capacity { get { return Kind == BuildingKind.Shelter ? GameConfig.ShelterCapacity : 0; } }
    }

    public class WorkTask
    {
        public int Id; public TaskKind Kind; public string Name;
        public TaskStatus Status = TaskStatus.Waiting;
        public string Block, NextStep, Detour;
        public int Priority = 1;
        public Vector2 Focus;
        public List<int> Workers = new List<int>();
        // сбор
        public HashSet<int> Cells = new HashSet<int>(); public List<MapObject> Objs = new List<MapObject>();
        public float DeliveredFood; public Dictionary<Item, float> Delivered = new Dictionary<Item, float>();
        // разведка
        public Vector2 Dest; public float RoundTripMin, ProvisionsNeed; public int RevealedCells;
        // строительство
        public Building Site;
        // охота
        public HerdArea Herd; public List<int> Present = new List<int>(); public double WaitStart = -1; public bool Resolved;
        public float HuntPortions; public string HuntResult;
        public double RetryAt;
        public bool Active { get { return Status != TaskStatus.Done && Status != TaskStatus.Cancelled; } }
        public int MaxWorkers
        {
            get
            {
                switch (Kind)
                {
                    case TaskKind.Scout: return 1;
                    case TaskKind.Build: return (int)GameConfig.BuildMaxWorkers;
                    case TaskKind.Hunt: return GameConfig.HuntMaxHunters;
                    default: return 99;
                }
            }
        }
    }

    public class SkillTrack
    {
        public SkillId Id; public SkillState State = SkillState.NotLearned;
        public int Actions; public HashSet<int> Days = new HashSet<int>();
        public string Name, Hint;
    }

    public class Notice
    {
        public string Text; public float Age; public bool Bad; public Vector2 Focus; public bool HasFocus;
    }

    public class LogEntry { public int Day; public string Time; public string Text; public bool Bad; }

    public class Settlement
    {
        public string Name = "Стоянка";
        public Vector2 Pos;
        public Dictionary<Item, float> Stock = new Dictionary<Item, float>();
        public FoodStorage Food = new FoodStorage();
        public List<Building> Buildings = new List<Building>();
        public float Get(Item i) { float v; return Stock.TryGetValue(i, out v) ? v : 0f; }
        public void Add(Item i, float a) { Stock[i] = Get(i) + a; }
        public bool Take(Item i, float a)
        {
            if (Get(i) + 0.001f < a) return false;
            Stock[i] = Mathf.Max(0f, Get(i) - a); return true;
        }
    }

    public class RecipeItem { public Item Item; public int Qty; public RecipeItem(Item i, int q) { Item = i; Qty = q; } }

    public class Recipe
    {
        public string Id, Name, Desc, Status;           // Status: Согласовано / Предварительно / Открыто
        public List<RecipeItem> Items = new List<RecipeItem>();
        public float Labor;
        public bool Buildable;                          // можно ли построить в этом срезе
        public string UnavailableWhy;                   // почему нельзя (если Buildable=false)
        public BuildingKind Kind;
        public bool NeedFire;

        static Recipe Make(string id, string name, string status, bool ok, string why, params RecipeItem[] items)
        {
            var r = new Recipe { Id = id, Name = name, Status = status, Buildable = ok, UnavailableWhy = why };
            r.Items.AddRange(items);
            return r;
        }

        public static readonly Recipe Shelter = new Func<Recipe>(() =>
        {
            var r = Make("shelter", "Временное укрытие на 4 жителя", "Предварительно", true, null,
                new RecipeItem(Item.Logs, GameConfig.ShelterLogs), new RecipeItem(Item.Boughs, GameConfig.ShelterBoughs), new RecipeItem(Item.DryGrass, GameConfig.ShelterGrass));
            r.Kind = BuildingKind.Shelter; r.Labor = GameConfig.ShelterLaborHours; return r;
        })();
        public static readonly Recipe Campfire = new Func<Recipe>(() =>
        {
            var r = Make("campfire", "Костёр", "Предварительно", true, null,
                new RecipeItem(Item.Stones, 4), new RecipeItem(Item.Branches, 2), new RecipeItem(Item.DryGrass, 1));
            r.Kind = BuildingKind.Campfire; r.Labor = GameConfig.CampfireLaborHours; r.NeedFire = true; return r;
        })();
        public static readonly Recipe Waterskin = Make("waterskin", "Бурдюк", "Предварительно", false,
            "Изготовление бурдюков пока недоступно.",
            new RecipeItem(Item.Hide, 1), new RecipeItem(Item.Cord, 2));
        public static readonly Recipe Bowl = Make("shell", "Каменная чаша", "Предварительно", true, null,
            new RecipeItem(Item.Stones, 3));
        public static readonly Recipe ShamanHut = Make("shaman", "Временное жилище шамана", "Предварительно", false,
            "В общине пока нет шамана.",
            new RecipeItem(Item.Logs, 8), new RecipeItem(Item.Boughs, 10), new RecipeItem(Item.Hide, 2), new RecipeItem(Item.Cord, 4));
        public static readonly Recipe Knife = Make("knife", "Нож", "Предварительно", true, null, new RecipeItem(Item.Flake, 1), new RecipeItem(Item.Cord, 1));
        public static readonly Recipe Spear = Make("spear", "Копьё", "Предварительно", true, null,
            new RecipeItem(Item.Branches, 1), new RecipeItem(Item.Flake, 1), new RecipeItem(Item.Cord, 2));
        public static readonly Recipe Axe = Make("axe", "Топор", "Предварительно", true, null,
            new RecipeItem(Item.Flake, 1), new RecipeItem(Item.Branches, 1), new RecipeItem(Item.Cord, 2));
        public static readonly Recipe Torch = Make("torch", "Факел", "Открыто", true, null,
            new RecipeItem(Item.Branches, 1), new RecipeItem(Item.DryGrass, 2), new RecipeItem(Item.Cord, 1));
    }
}
