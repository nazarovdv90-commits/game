#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
namespace DalnyRubezh {
 public partial class GameSim {
    public static void CheckDryShelter(){
        void Assert(bool ok,string label){if(!ok)throw new System.Exception("DRY_FAIL "+label);}
        foreach(var b in new[]{Biome.Desert,Biome.Tundra}){
            int tufts=0;
            for(int seed=1;seed<=8;seed++){
                var setup=new GameSetup{Seed=seed,Biome=b,StartSeason=b==Biome.Tundra?SeasonId.Winter:SeasonId.Normal};
                var g=Create(setup);var m=g.Map;
                var stock=new Settlement();
                stock.Add(Item.Stones,GameConfig.StartStones);stock.Add(Item.Branches,GameConfig.StartBranches);
                var zone=new HashSet<int>();
                foreach(var o in m.Objects){
                    if(o.Kind==ObjKind.GrassTuft){
                        tufts++;
                        Assert(b==Biome.Desert?m.Belt[m.Cell(o.Pos)]==Biome.Oasis:g.HiddenGrass(o),"placement "+b);
                        continue;
                    }
                    if(!m.InCampZone(o.Pos) || !m.Reach[m.Cell(o.Pos)])continue;
                    switch(o.Kind){
                        case ObjKind.BranchGroup:stock.Add(Item.Branches,o.Units);break;
                        case ObjKind.StoneCache:stock.Add(Item.Stones,o.Units);break;
                        case ObjKind.Log:stock.Add(Item.Logs,o.Units);break;
                        case ObjKind.BoughGroup:stock.Add(Item.Boughs,o.Units);break;
                    }
                    // Isolate the winter building supply chain from low-yield food gathering.
                    if(b==Biome.Desert || o.Kind==ObjKind.BoughGroup || o.Kind==ObjKind.BranchGroup || o.Kind==ObjKind.StoneCache)
                        zone.Add(m.Cell(o.Pos));
                }
                foreach(var r in new[]{Recipe.Campfire,Recipe.Torch,Recipe.Shelter,Recipe.ShamanHut})
                    foreach(var it in g.Materials(r))Assert(it.Item!=Item.DryGrass,"recipe "+r.Id);
                foreach(var it in m.Housing.Shelter)Assert(stock.Take(it.Item,it.Qty*3),"stock "+b+" "+seed+" "+it.Item);
                foreach(var it in g.Materials(Recipe.Campfire))Assert(stock.Take(it.Item,it.Qty),"fire");
                Assert(stock.Take(g.Tinder,3) && stock.Take(Item.Branches,8),"experiments and fuel");
                if(seed!=1)continue;
                if(b==Biome.Tundra){
                    var tuft=m.Objects.Find(o=>o.Kind==ObjKind.GrassTuft && m.InCampZone(o.Pos));
                    Assert(tuft!=null && g.CreateGather(new HashSet<int>{m.Cell(tuft.Pos)},out _)==null,"grass under snow");
                    g.Season=SeasonId.Summer;Assert(!g.HiddenGrass(tuft),"summer");g.Season=SeasonId.Winter;
                }
                g.CreateGather(zone,out _);g.ToggleFish();
                bool placed=false,fire=false,torch=false;
                while(g.Result==Outcome.Playing && g.Book.ticks<5760*9){
                    g.Advance(g.Book.ticks+120);
                    if(!placed && g.Missing(Recipe.Shelter).Count==0)
                        placed=g.TryPlace(Recipe.Shelter,m.Start+Vector2.right*4)==null;
                    if(!fire && g.Missing(Recipe.Campfire).Count==0)
                        fire=g.TryPlace(Recipe.Campfire,m.Start-Vector2.right*4)==null;
                    if(!torch && fire && g.Missing(Recipe.Torch).Count==0){g.OrderTool(Recipe.Torch);torch=true;}
                    foreach(var task in g.Tasks)if(task.Kind==TaskKind.Build && task.Priority!=2)g.SetPriority(task,2);
                    if(g.Campfire!=null && g.ShelterCapacity>=4 && g.Stock[3]>0)break;
                }
                Debug.Log("DRY_PLAY "+b+" day "+g.Cal.DayNumber+" beds "+g.ShelterCapacity+" mastered "+g.FireMastered+" fire "+(g.Campfire!=null)+" torch "+g.Stock[3]+" result "+g.Result+" brush "+g.Camp.Get(Item.Boughs)+" deaths "+g.Deaths+" "+g.Settlers.Find(s=>!s.Alive)?.DeathCause+" built "+placed+" hearth "+fire+" fuel "+g.Camp.Get(Item.Branches));
                Assert(g.Camp.Get(Item.DryGrass)==0 && g.ShelterCapacity>=4 && g.Campfire!=null && g.Stock[3]>0,"real orders "+b);
                var file=System.IO.Path.Combine(Application.temporaryCachePath,"brush-check.json");
                g.Book.Write(file);
                var copy=Chronicle.Read(file);
                Assert(copy.ShelterCapacity==g.ShelterCapacity && copy.Stock[3]==g.Stock[3] && copy.Camp.Get(Item.Boughs)==g.Camp.Get(Item.Boughs),"replay");
                setup.WorldVersion=10;
                var old=Create(setup);old.Advance(200);old.Book.Write(file);
                var migrated=Chronicle.Read(file);
                migrated.Advance(400);migrated.Book.Write(file);var again=Chronicle.Read(file);
                Assert(again.BrushMaterials && again.Book.orders.FindAll(o=>o.kind=="brush").Count==1,"old journal");
            }
            Debug.Log("DRY_OK "+b+" maps 8 grass checked "+tufts);
        }
    }

    public static void CheckHousingReplay(){
        var g=Create(new GameSetup{Seed=1,Biome=Biome.Steppe});
        var zone=new HashSet<int>();
        foreach(var o in g.Map.Objects)if(g.Map.InCampZone(o.Pos) && o.Kind!=ObjKind.RootPlant)zone.Add(g.Map.Cell(o.Pos));
        g.CreateGather(zone,out _);g.ToggleFish();
        bool legacy=false,local=false;
        while(g.Result==Outcome.Playing && g.Book.ticks<5760*10 && g.ShelterCapacity<8){
            g.Advance(g.Book.ticks+240);
            if(!legacy && g.Camp.Get(Item.Logs)>=4 && g.Camp.Get(Item.Boughs)>=6 && g.Camp.Get(Item.DryGrass)>=4)
                legacy=g.Place(Recipe.Shelter,g.Camp.Pos+Vector2.right*4,0)==null;
            if(legacy && !local && g.Missing(Recipe.Shelter).Count==0)
                local=g.TryPlace(Recipe.Shelter,g.Camp.Pos-Vector2.right*4)==null;
        }
        if(g.ShelterCapacity!=8)throw new System.Exception("HOUSING_FAIL builders "+legacy+" "+local+" "+g.ShelterCapacity);
        var path=System.IO.Path.Combine(Application.temporaryCachePath,"mixed-shelter-replay.json");
        g.Book.Write(path);
        var copy=Chronicle.Read(path);
        foreach(var kv in g.Camp.Stock)if(kv.Value!=copy.Camp.Get(kv.Key))throw new System.Exception("HOUSING_FAIL replay stock "+kv.Key);
        if(copy.ShelterCapacity!=8 || copy.Book.orders.FindAll(o=>o.kind=="build" && o.value==0).Count!=1)
            throw new System.Exception("HOUSING_FAIL replay");
        Debug.Log("HOUSING_REPLAY day "+g.Cal.DayNumber+" beds "+g.ShelterCapacity);
        // A shortage of grass must switch a dry-region map to a leaf-based design.
        foreach(var o in g.Map.Objects)if(o.Kind==ObjKind.GrassTuft)o.Units=0;
        foreach(var it in HousingPlan.Choose(g.Map).Shelter)if(it.Item==Item.DryGrass)
            throw new System.Exception("HOUSING_FAIL fallback");
        Debug.Log("HOUSING_FALLBACK_OK");
    }
 }
}
#endif
