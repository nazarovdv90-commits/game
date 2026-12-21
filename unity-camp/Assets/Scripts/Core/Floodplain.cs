using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    public partial class WorldMap
    {
        public int FloodStage { get; private set; }
        public int FloodedCells { get; private set; }
        public int WaterRevision { get; private set; }
        public bool SeasonalWater => VariedRivers && !AridStreams;
        TerrainType[] dryTerrain;
        bool[] dryReach;
        List<Vector2> dryShore;

        public bool Flooded(int i) => FloodStage != 0 && T[i] == TerrainType.Water && dryTerrain[i] != TerrainType.Water;
        public bool CutOff(int i) => FloodStage != 0 && dryReach[i] && !Reach[i];
        public bool CutOff(Vector2 pos) => CutOff(Cell(pos));
        public const string NoRoute = "Половодье перекрыло путь из лагеря.";

        // Flood only connected ground below a local water level. A lake and a
        // downstream river can have different reference heights on the same map.
        internal void SetWater(int stage)
        {
            if (!SeasonalWater || stage == FloodStage) return;
            if (FloodStage == 0) { dryTerrain = T; dryReach = Reach; dryShore = Shore; }
            FloodStage = stage;
            WaterRevision++;
            ExploredVersion++;
            FloodedCells = 0;
            if (stage == 0)
            {
                T = dryTerrain; Reach = dryReach; Shore = dryShore;
                dryTerrain = null; dryReach = null; dryShore = null;
                return;
            }
            T = (TerrainType[])dryTerrain.Clone();
            var front = new Queue<(int index, float level, int depth)>();
            bool[] fordApproach = stage == 1 ? new bool[T.Length] : null;
            for (int i=0;i<T.Length;i++)
            {
                if (Relief[i] != Landform.Ford) continue;
                if (stage == 2) { T[i]=TerrainType.Water; FloodedCells++; }
                else for(int y=Mathf.Max(0,i/N-6);y<=Mathf.Min(N-1,i/N+6);y++)
                    for(int x=Mathf.Max(0,i%N-6);x<=Mathf.Min(N-1,i%N+6);x++) fordApproach[y*N+x]=true;
            }
            foreach (var bank in dryShore)
            {
                int i=Cell(bank);
                if (Relief[i]==Landform.Ford) continue;
                float z=float.NegativeInfinity;
                foreach(int d in Neighbours(i))
                    if(dryTerrain[d]==TerrainType.Water) z=Mathf.Max(z,H[d]);
                Expand(i,z,1);
            }
            // A submerged ford also feeds the adjoining low ground.
            if(stage==2)for(int i=0;i<T.Length;i++)
                if(Relief[i]==Landform.Ford)front.Enqueue((i,H[i],0));
            while(front.Count>0)
            {
                var cell=front.Dequeue();
                foreach(int j in Neighbours(cell.index))Expand(j,cell.level,cell.depth+1);
            }
            void Expand(int i,float z,int depth)
            {
                if(T[i]==TerrainType.Water || (fordApproach!=null && fordApproach[i]))return;
                if(Relief[i]!=Landform.Floodplain && Relief[i]!=Landform.Lowland)return;
                if(depth>(stage==1?4:11) || H[i]>z+(stage==1?2.45f:5.2f))return;
                T[i]=TerrainType.Water; FloodedCells++;
                front.Enqueue((i,z,depth));
            }
            Shore=new List<Vector2>();
            FindBanks();
            ComputeReach();
        }

        IEnumerable<int> Neighbours(int i)
        {
            if(i%N>0)yield return i-1;
            if(i%N<N-1)yield return i+1;
            if(i>=N)yield return i-N;
            if(i<T.Length-N)yield return i+N;
        }

        // If the rising edge catches someone, retreat to the closest bank over
        // formerly dry cells only. Never snap to camp or cross permanent water.
        internal Vector2 BankRefuge(Vector2 p)
        {
            int start=Cell(p);
            if(!Flooded(start))return p;
            var seen=new HashSet<int>{start};
            var q=new Queue<int>();
            q.Enqueue(start);
            while(q.Count>0){
                int i=q.Dequeue();
                if(T[i]!=TerrainType.Water)return new Vector2(i%N+.5f,i/N+.5f);
                foreach(int j in Neighbours(i))if(dryReach[j] && seen.Add(j))q.Enqueue(j);
            }
            return p;
        }
    }
}
