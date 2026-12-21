using System;
using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    // IDs are stored with the construction order. Zero is reserved for older saves.
    public sealed class HousingPlan
    {
        public readonly int Id;
        public readonly string Name;
        public readonly IReadOnlyList<RecipeItem> Shelter, Hut;

        HousingPlan(int id,string name,int logs=0,int wood=0,int cover=0,int grass=0,int stone=0){
            Id=id;Name=name;
            var items=new List<RecipeItem>();
            void Add(Item item,int n){if(n>0)items.Add(new RecipeItem(item,n));}
            Add(Item.Logs,logs);Add(Item.Branches,wood);Add(Item.Boughs,cover);
            Add(Item.DryGrass,grass);Add(Item.Stones,stone);
            Shelter=items.AsReadOnly();
            var hut=new List<RecipeItem>();
            foreach(var cost in items)hut.Add(new RecipeItem(cost.Item,cost.Qty*2));
            hut.Add(new RecipeItem(Item.Hide,2));hut.Add(new RecipeItem(Item.Cord,4));
            Hut=hut.AsReadOnly();
        }

        static readonly HousingPlan[] plans={
            new HousingPlan(1,"Лесной шалаш",logs:3,cover:5,grass:3),
            new HousingPlan(2,"Травяной шалаш",wood:4,grass:7,stone:2),
            new HousingPlan(3,"Теневой навес",wood:4,grass:5,stone:3),
            new HousingPlan(4,"Укрытие с каменным основанием",wood:3,grass:6,stone:4),
            new HousingPlan(5,"Навес из листьев",logs:2,wood:3,cover:7),
            new HousingPlan(6,"Плетёный навес",wood:5,cover:4,grass:4),
            new HousingPlan(7,"Каркасный шалаш",logs:2,wood:4,grass:5),
            new HousingPlan(8,"Навес из колючих ветвей",wood:4,cover:4,stone:3),
            new HousingPlan(9,"Укрытие из камня и хвороста",wood:3,cover:3,stone:4),
            new HousingPlan(10,"Плетёное укрытие",logs:2,wood:3,cover:3),
            new HousingPlan(11,"Заслон из ветвей и камня",wood:4,cover:2,stone:4)
        };
        internal static HousingPlan ById(int id){
            foreach(var plan in plans)if(plan.Id==id)return plan;
            throw new System.IO.InvalidDataException("Неизвестный рецепт укрытия.");
        }
        static int Preferred(Biome biome){
            switch(biome){
                case Biome.Steppe:return 2;
                case Biome.Desert:return 8;
                case Biome.Tundra:return 9;
                case Biome.TropicalForest:case Biome.Jungle:return 5;
                case Biome.Savanna:return 6;
                case Biome.BirchForest:return 7;
                default:return 1;
            }
        }

        internal static bool BrushRegion(Biome b)=>b==Biome.Desert || b==Biome.Tundra;
        internal static readonly RecipeItem[] BrushFire={new RecipeItem(Item.Stones,4),new RecipeItem(Item.Branches,2),new RecipeItem(Item.Boughs,1)};
        internal static readonly RecipeItem[] BrushTorch={new RecipeItem(Item.Branches,1),new RecipeItem(Item.Boughs,2),new RecipeItem(Item.Cord,1)};

        internal static HousingPlan Choose(WorldMap map){
            // Only use resources the initial "Around camp" order can reach.
            var stock=new Settlement();
            stock.Add(Item.Stones,GameConfig.StartStones);
            stock.Add(Item.Branches,GameConfig.StartBranches);
            foreach(var o in map.Objects){
                if(!map.InCampZone(o.Pos) || !map.Reach[map.Cell(o.Pos)])continue;
                switch(o.Kind){
                    case ObjKind.Log:stock.Add(Item.Logs,o.Units);break;
                    case ObjKind.BranchGroup:stock.Add(Item.Branches,o.Units);break;
                    case ObjKind.BoughGroup:stock.Add(Item.Boughs,o.Units);break;
                    case ObjKind.GrassTuft:stock.Add(Item.DryGrass,o.Units);break;
                    case ObjKind.StoneCache:stock.Add(Item.Stones,o.Units);break;
                }
            }
            // Budget one fire, a night of fuel and three experiments before comparing plans.
            void Reserve(Item item,float qty)=>stock.Take(item,Mathf.Min(qty,stock.Get(item)));
            bool brush=BrushRegion(map.Biome);
            IReadOnlyList<RecipeItem> fire=brush?BrushFire:Recipe.Campfire.Items;
            foreach(var cost in fire)Reserve(cost.Item,cost.Qty);
            Reserve(Item.Branches,GameConfig.NightFuelBranches);
            Reserve(brush?Item.Boughs:Item.DryGrass,3*GameConfig.FireExperimentTinder);
            int target=(GameConfig.MaxPopulation+GameConfig.ShelterCapacity-1)/GameConfig.ShelterCapacity;
            int preferred=Preferred(map.Biome);
            HousingPlan best=null;
            float bestRatio=-1;
            foreach(var plan in plans){
                // Plans 3 and 4 only exist for replay of historical builds.
                if(plan.Id==3 || plan.Id==4)continue;
                if(brush ? plan.Id!=preferred && plan.Id!=10 && plan.Id!=11 : plan.Id>=8)continue;
                float ratio=float.MaxValue;
                foreach(var cost in plan.Shelter)ratio=Mathf.Min(ratio,stock.Get(cost.Item)/cost.Qty);
                if(plan.Id==preferred && ratio>=target)return plan;
                if(ratio>bestRatio){best=plan;bestRatio=ratio;}
            }
            return best;
        }
    }

    public partial class WorldMap {
        public HousingPlan Housing {get;private set;}
        public bool InCampZone(Vector2 p)=>IsExplored(p) && (p-Start).sqrMagnitude<=GameConfig.StartVision*GameConfig.StartVision;
    }
    public partial class GameSim {
        public bool BrushMaterials {get;private set;}
        public Item Tinder=>BrushMaterials?Item.Boughs:Item.DryGrass;
        public string FireHint=>"Для опытов нужны камни и "+MaterialName(Tinder)+". Три опыта минимум за два дня.";
        // Old journals first replay their original economy. Record the switch at this tick
        // so a subsequent load repeats it before any new orders.
        internal void AdoptBrush(){
            if(BrushMaterials || !HousingPlan.BrushRegion(Setup.Biome))return;
            BrushMaterials=true;
            Skills[SkillId.Fire].Hint=FireHint;
            Record(new Order{kind="brush"});
        }
        public bool HiddenGrass(MapObject obj){
            if(!BrushMaterials || obj.Kind!=ObjKind.GrassTuft)return false;
            return Setup.Biome==Biome.Tundra?Season==SeasonId.Winter:Map.Belt[Map.Cell(obj.Pos)]!=Biome.Oasis;
        }
        public IReadOnlyList<RecipeItem> Materials(Recipe r){
            if(BrushMaterials && r==Recipe.Campfire)return HousingPlan.BrushFire;
            if(BrushMaterials && r==Recipe.Torch)return HousingPlan.BrushTorch;
            if(r==Recipe.Shelter)return Map.Housing.Shelter;
            if(r==Recipe.ShamanHut)return Map.Housing.Hut;
            return r.Items;
        }
        public string RecipeName(Recipe r)=>r==Recipe.Shelter?Map.Housing.Name:r.Name;
        public string MaterialName(Item item)=>Loc.Material(item,Setup.Biome);
    }
}
