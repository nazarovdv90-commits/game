#if UNITY_EDITOR
using UnityEngine;
namespace DalnyRubezh{
 public partial class GameSim {
    public static void CheckTravel(){
        var g=Create(new GameSetup{Seed=17});
        var p=g.Camp.Pos;
        foreach(var type in new[]{TerrainType.Flat,TerrainType.ForestHills,TerrainType.Rough,TerrainType.Steep})
        foreach(bool child in new[]{false,true}){
            var s=g.Settlers[0];s.BirthDay=-(child?9:25)*360;s.Pos=p;
            s.Path.Clear();s.Path.Add(p);
            for(int i=0;i<=12;i++){
                var v=p+Vector2.right*i;
                g.Map.T[g.Map.Cell(v)]=type;
                if(i>0)s.Path.Add(v);
            }
            s.PathI=1;s.Next=Arrive.None;s.State=SState.Walking;
            for(int i=0;i<40;i++)g.MoveStep(s,.25f);
            float speed=(s.Pos.x-p.x)*GameConfig.CellMeters/10f;
            Debug.Log("WALK "+type+" child="+child+" m/s="+speed);
            if(Mathf.Abs(speed-3*(child?.6f:1)/GameConfig.TerrainMult(type))>.005f)throw new System.Exception("Travel mismatch");
        }
    }
 }
}
#endif
