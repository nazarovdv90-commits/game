using UnityEngine;

namespace DalnyRubezh {
    public partial class WorldMap {
        // Surface cover only. Preserve floodplain, paths and the simulation random stream.
        byte[] sand;
        public float SandCover(int cell)=>sand==null || T[cell]==TerrainType.Water ? 0f : sand[cell]/255f;
        public bool Beach(int cell)=>SandCover(cell)>.48f;
        void GenerateBeaches(){
            sand=new byte[T.Length];
            int seed=unchecked(Seed*137+791);
            foreach(var edge in Shore){
                int x=(int)edge.x,y=(int)edge.y,k=y*N+x;
                if(Relief[k]!=Landform.Floodplain)continue;
                int wet=-1;
                for(int a=0;a<4;a++){
                    int u=x+(a==0?1:a==1?-1:0),v=y+(a==2?1:a==3?-1:0);
                    if(!In(u,v))continue;
                    int j=v*N+u;
                    if(T[j]==TerrainType.Water && (Relief[j]==Landform.Lake || Relief[j]==Landform.River)){
                        wet=j;break;
                    }
                }
                if(wet<0 || H[k]-H[wet]>2.1f)continue;
                float pocket=Noise.Fbm(x*.041f,y*.041f,seed,3);
                float extent=Mathf.InverseLerp(.51f,.78f,pocket);
                if(extent<=0)continue;
                float radius=.45f+extent*(Relief[wet]==Landform.Lake?5.1f:3.9f);
                int reach=Mathf.CeilToInt(radius);
                for(int dy=-reach;dy<=reach;dy++)for(int dx=-reach;dx<=reach;dx++){
                    if(!In(x+dx,y+dy))continue;
                    int i=k+dy*N+dx;
                    if(Relief[i]!=Landform.Floodplain || T[i]==TerrainType.Steep || !Passable(x+dx,y+dy))continue;
                    float slope=H[i]-H[wet];
                    if(slope>3.2f || slope<0)continue;
                    float cover=Mathf.SmoothStep(0,1,(radius-Mathf.Sqrt(dx*dx+dy*dy))*.72f)
                        *Mathf.Clamp01(extent*4)*Mathf.Clamp01((3.2f-slope)*1.7f);
                    sand[i]=(byte)Mathf.Max(sand[i],Mathf.RoundToInt(255*cover));
                }
            }
        }
    }
}
