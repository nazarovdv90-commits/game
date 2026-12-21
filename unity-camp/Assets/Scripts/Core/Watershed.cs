using UnityEngine;
using System.Collections.Generic;
namespace DalnyRubezh {
 public enum Landform:byte { Plain, Hill, Ridge, Hollow, Lowland, Floodplain, River, Lake, Pass, Gorge, Ford }
 public partial class WorldMap {
    public Landform[] Relief;
    public Biome[] Belt;
    public float[] Rain, Annual;
    public float Latitude;
    public bool Southern;
    public static readonly string[] Forms={"Равнина","Холмы","Горный хребет","Впадина","Низина","Пойма","Река","Озеро","Перевал","Ущелье","Брод"};
    public int Cell(Vector2 p)=>Mathf.Clamp((int)p.y,0,N-1)*N+Mathf.Clamp((int)p.x,0,N-1);
    public float Temperature(int i,SeasonId s){
        float range=Mathf.Abs(Latitude)*.215f+1;
        return Annual[i]+(s==SeasonId.Summer?range:s==SeasonId.Winter?-range:s==SeasonId.Dry?2:s==SeasonId.Wet?-1:0);
    }
    public float YieldAt(Vector2 p){
        int i=Cell(p);
        if(Modern){
            if(Belt[i]==Biome.Oasis)return 1.45f;
            if(Belt[i]==Biome.Desert)return .53f;
            if(Belt[i]==Biome.ColdSteppe)return .78f;
        }
        return Relief[i]==Landform.Floodplain?1.32f:Relief[i]==Landform.Ridge?.55f:Mathf.Lerp(.78f,1.22f,Rain[i]);
    }
    static float Bell(float t)=>Mathf.Exp(-t*t);
    // u crosses the watershed, v follows the river downstream. One cell spans five metres.
    // Pick a dry terrace on either bank using a separate random stream.
    void ChooseStart(){
        var distance=new int[N*N];
        var frontier=new Queue<int>();
        for(int i=0;i<distance.Length;i++){
            if(Relief[i]==Landform.River||Relief[i]==Landform.Lake||Relief[i]==Landform.Ford)frontier.Enqueue(i);
            else distance[i]=999;
        }
        var sites=new List<int>();
        while(frontier.Count>0){
            int i=frontier.Dequeue(),x=i%N,y=i/N,d=distance[i];
            if(d>=14&&x>=55&&y>=55&&x<N-55&&y<N-55&&Relief[i]!=Landform.Ridge&&Relief[i]!=Landform.Hollow)
                sites.Add(i);
            if(d>=18)continue;
            for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++){
                if(!In(x+j,y+k))continue;
                int q=i+j+k*N;
                if(distance[q]<=d+1)continue;
                distance[q]=d+1;frontier.Enqueue(q);
            }
        }
        var roll=new System.Random(unchecked(Seed*173+7919+(int)Biome*157));
        int choice=-1;
        float best=float.MaxValue;
        for(int j=0;j<96 && sites.Count>0;j++){
            int i=sites[roll.Next(sites.Count)];
            float high=H[i],low=H[i];
            for(int a=-6;a<=6;a+=2)for(int b=-6;b<=6;b+=2){
                float h=H[i+a*N+b];high=Mathf.Max(high,h);low=Mathf.Min(low,h);
            }
            float score=high-low+(Belt[i]==Biome?0:4)+(float)roll.NextDouble()*4;
            if(score<best){best=score;choice=i;}
        }
        if(choice<0)throw new System.InvalidOperationException("No safe terrace");
        Start=new Vector2(choice%N+.5f,choice/N+.5f);
        float siteHeight=H[choice];
        for(int a=-12;a<=12;a++)for(int b=-12;b<=12;b++){
            float r=Mathf.Sqrt(a*a+b*b);if(r>=12)continue;
            int k=choice+a*N+b;
            float before=H[k];
            H[k]=Mathf.Lerp(siteHeight,before,Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,12,r)));
            Annual[k]+=(before-H[k])*.0065f;
            if(r<7){Relief[k]=Landform.Plain;if(!RegionalBelts||AridStreams)Belt[k]=Biome;}
        }
    }
    void LegacyWatershed(){
        var rng=new System.Random(Seed^15119);
        int orientation=rng.Next(4);
        float a=R(rng,0,6.28f), b=R(rng,0,6.28f), gain=R(rng,180,330);
        bool dry=Biome==Biome.Desert, tropical=Biome==Biome.Jungle||Biome==Biome.TropicalForest;
        float[] lat={48,58,43,26,68,6,17}, rain={.58f,.64f,.34f,.09f,.39f,.91f,.8f};
        Latitude=(lat[(int)Biome]+R(rng,-2,2))*(Southern?-1:1);
        // Late glacial regional approximation. Stronger cooling at northern high latitudes.
        float latitude=Mathf.Abs(Latitude);
        float mean=27.8f-.18f*latitude-.0041f*latitude*latitude-(Southern?1:1+4*Mathf.InverseLerp(30,65,latitude));
        float precip=rain[(int)Biome];
        float offset=R(rng,32,42);
        float lakeAt=(rng.Next(2)==0?-1:1)*R(rng,56,112);
        float lakeSize=R(rng,13,22);
        float saddle=R(rng,-78,78),pit=R(rng,60,130);
        float Channel(float v){
            float curve=offset+10*Mathf.Sin(v*.045f+a)+6*Mathf.Sin(v*.094f+b)+v*.06f;
            return Mathf.Lerp(24+2*Mathf.Sin(a+v*.08f),curve,Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Abs(v)/58)));
        }
        float lakeX=Channel(lakeAt);
        float shape=R(rng,.68f,1.42f);
        float crossing=lakeAt>0?-62:62;
        for(int row=0;row<N;row++){
            float v=row-N/2;
            float mid=Channel(v);
            float dy=v-lakeAt, slope=Mathf.Sign(dy)*Mathf.Max(0,Mathf.Abs(dy)-lakeSize*1.38f);
            float level=32-slope*.043f;
            float width=1.65f+precip*1.7f+(v+200)*.003f;
            float axis=-120+23*Mathf.Sin(v*.018f+a)+11*Mathf.Sin(v*.049f+b);
            for(int col=0;col<N;col++){
                int x=orientation%2==0?col:row, y=orientation%2==0?row:col;
                if(orientation>=2){x=N-1-x;y=N-1-y;}
                int i=y*N+x;
                float u=col-N/2, d=Mathf.Abs(u-mid);
                float ripple=Noise.Value(x*.05f,y*.05f,Seed+135);
                float bend=dy*.23f*Mathf.Sin(a)+1.85f*Mathf.Sin(dy*.21f+b);
                float lx=(u-lakeX-bend)*shape;
                float lakeD=Mathf.Sqrt(lx*lx+dy*dy*.71f)-lakeSize*(.77f+.37f*ripple);
                float bank=Mathf.Min(d-width,lakeD);
                float valley=Mathf.SmoothStep(0,1,Mathf.Clamp01(bank/38));
                float crest=Bell((u-axis)/39), pass=Bell((v-saddle)/20);
                float ridge=gain*crest*(1-.83f*pass)*(.62f+.57f*Noise.Fbm(x*.025f,y*.025f,Seed+28,3));
                float basin=Bell((u-125)/35)*Bell((v-pit)/34);
                float hills=Noise.Fbm(x*.018f,y*.018f,Seed+119,3);
                float baseHeight=Mathf.Max(level+1.4f,34+(level-32)*.65f+Mathf.Max(0,bank)*.103f+44*hills+ridge-23*basin);
                float h=Mathf.Lerp(level+1.15f+Mathf.Max(0,bank)*.28f,baseHeight,valley);
                
                bool water=bank<=0;
                H[i]=water?level:h;
                float wet=Mathf.Clamp01(precip+.38f*Bell(Mathf.Max(0,bank)/15)+.15f*crest-.23f*Bell((u-axis-44)/30)+.36f*(hills-.5f)+basin*.16f);
                Rain[i]=wet;
                float temp=mean-(h-43)*.0065f-.85f*basin+1.4f*(hills-.5f);
                Annual[i]=temp;
                Belt[i]=temp<4&&ridge>85?Biome.Alpine:
                    !water&&bank<7&&!tropical?Biome.WetMeadow:temp<-.8f?Biome.Tundra:temp<4?Biome.ConiferForest:
                    wet<.18f&&temp>14?Biome.Desert:wet<.42f?Biome.Steppe:
                    dry?Biome.Steppe:tropical&&temp>17?(wet>.83f?Biome.Jungle:Biome.TropicalForest):
                    temp<8&&wet>.65f?Biome.ConiferForest:Biome.BirchForest;
                Relief[i]=water?(lakeD<=0?Landform.Lake:Mathf.Abs(v-crossing)<=1?Landform.Ford:Landform.River):bank<7?Landform.Floodplain:
                    basin>.51f?Landform.Hollow:crest>.48f&&pass>.54f?Landform.Pass:
                    ridge>68?Landform.Ridge:bank<18?Landform.Lowland:hills>.54f?Landform.Hill:Landform.Plain;
            }
        }
        FinishTerrain();
    }
    void FinishTerrain(){
        ChooseStart();
        for(int y=0;y<N;y++)for(int x=0;x<N;x++){
            int i=y*N+x;
            if(Relief[i]==Landform.River||Relief[i]==Landform.Lake){T[i]=TerrainType.Water;continue;}
            if(Relief[i]==Landform.Ford){T[i]=TerrainType.Rough;continue;}
            float grade=Mathf.Max(Mathf.Abs(H[i]-H[y*N+Mathf.Min(N-1,x+1)]),Mathf.Abs(H[i]-H[Mathf.Min(N-1,y+1)*N+x]))/GameConfig.CellMeters;
            bool forest=Belt[i]==Biome.MixedForest||Belt[i]==Biome.BirchForest||Belt[i]==Biome.ConiferForest||Belt[i]==Biome.Jungle||Belt[i]==Biome.TropicalForest;
            T[i]=grade>.8f?TerrainType.Steep:grade>.44f?TerrainType.Rough:
                (forest&&Noise.Value(x*.044f,y*.044f,Seed+17)>.42f)||Relief[i]==Landform.Hill?TerrainType.ForestHills:TerrainType.Flat;
            if(grade>1.8f&&Relief[i]==Landform.Ridge){T[i]=TerrainType.Chasm;Relief[i]=Landform.Gorge;}
            if((x+.5f-Start.x)*(x+.5f-Start.x)+(y+.5f-Start.y)*(y+.5f-Start.y)<49)T[i]=TerrainType.Flat;
        }
    }
 }
}
