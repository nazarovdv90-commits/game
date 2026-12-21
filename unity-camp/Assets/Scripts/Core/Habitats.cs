using UnityEngine;
namespace DalnyRubezh {
 public partial class WorldMap {
    public bool Habitat(Species animal,int i){
        var zone=Belt[i];
        if(!Reach[i]||T[i]==TerrainType.Steep||Relief[i]==Landform.Ford||Relief[i]==Landform.Gorge||zone==Biome.Alpine)return false;
        bool grass=zone==Biome.Steppe||zone==Biome.ColdSteppe||zone==Biome.WetMeadow;
        if(animal==Species.Mammoth)return !Southern && (Biome==Biome.Steppe||Biome==Biome.Tundra||Biome==Biome.ConiferForest)
            && (grass||zone==Biome.Tundra) && Annual[i]<11;
        if(animal==Species.Bison)return !Southern && (grass||zone==Biome.Tundra) && Annual[i]<15;
        if(animal==Species.Deer)return zone!=Biome.Desert && zone!=Biome.Tundra;
        return zone!=Biome.Jungle && zone!=Biome.Desert && zone!=Biome.TropicalForest;
    }
    void PopulateWildlife(){
        var rng=LandscapeStream(Seed,8763);
        Herds.Clear();
        bool Place(Species kind,float near,float far){
            for(int j=0;j<320;j++){
                float a=R(rng,0,6.283185f);
                var p=Start+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*R(rng,near,far);
                if(p.x<12||p.y<12||p.x>N-12||p.y>N-12||!Habitat(kind,Cell(p)))continue;
                if(Herds.Exists(h=>(h.Center-p).sqrMagnitude<25*25))continue;
                int count=kind==Species.Hare?rng.Next(10,21):kind==Species.Deer?rng.Next(7,15):kind==Species.Bison?rng.Next(5,11):rng.Next(3,7);
                Herds.Add(new HerdArea{Id=Herds.Count,Species=kind,Center=p,Count=count,Capacity=count,Radius=R(rng,14,22)});
                return true;
            }
            return false;
        }
        if(!Place(Species.Hare,16,24))Place(Species.Deer,16,26);
        Place(Species.Deer,35,85);
        Place(Species.Bison,55,170);
        Place(Species.Mammoth,65,215);
        for(int j=0;j<N/100;j++)Place((Species)(j%4),90,N*.78f);
        if(Herds.Count==0)Place(Species.Deer,12,65);
        // Southern tropical maps represent the South American woodland fringe.
        TigersPresent=Southern && (Biome==Biome.TropicalForest || Biome==Biome.Jungle) && rng.Next(4)==0;
        if(TigersPresent){
            for(int k=0;k<200;k++){
                float a=R(rng,0,6.283185f);
                var p=Start+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*R(rng,42,130);
                if(!In((int)p.x,(int)p.y)||!Reach[Cell(p)]||Belt[Cell(p)]==Biome.Desert)continue;
                CatDen=p;break;
            }
            TigersPresent=CatDen.HasValue;
        }
    }
 }
}
