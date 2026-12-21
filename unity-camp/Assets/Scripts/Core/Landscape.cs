using UnityEngine;
using Rng=System.Random;
namespace DalnyRubezh {
 public partial class WorldMap {
    struct RangeShape {
        public float X,Y,Cos,Sin,Length,Width,Height,Pass,Phase;
    }
    struct Pool {
        public float X,Y,Radius,Skew,Aspect;
    }
    public bool IndependentRiver {get; private set;}
    public int RangeCount {get; private set;}
    public string LandscapeName {get; private set;}
    // Mix neighbouring world codes before sampling the first value of each stream.
    static Rng LandscapeStream(int seed,uint salt){
        unchecked {
            uint x=(uint)seed+salt;
            x=(x^(x>>16))*0x7feb352du;
            x=(x^(x>>15))*0x846ca68bu;
            return new Rng((int)(x^(x>>16)));
        }
    }
    // Local vegetation follows exposure, moisture and altitude within the regional climate.
    Biome Vegetation(float temp,float wet,float bank,float crest){
        if(crest>100 && temp<2)return Biome.Alpine;
        if(Biome==Biome.Desert)return bank<9?Biome.Oasis:wet>.42f?Biome.Savanna:Biome.Desert;
        if(temp<-3.5f)return wet<.32f?Biome.ColdSteppe:Biome.Tundra;
        if(temp>=17){
            if(wet<.16f)return Biome.Desert;
            if(wet<.60f)return Biome.Savanna;
            return wet<.84f?Biome.TropicalForest:Biome.Jungle;
        }
        if(bank>0 && bank<7)return Biome.WetMeadow;
        if(wet<.33f && temp<4)return Biome.ColdSteppe;
        if(temp<3.6f)return Biome.ConiferForest;
        if(wet<.43f)return Biome.Steppe;
        if(temp<5.4f && wet>.55f)return Biome.ConiferForest;
        if(Biome==Biome.BirchForest && wet<.68f)return Biome.BirchForest;
        return Biome.MixedForest;
    }
    void GenerateLandscape(){
        // Independent random streams keep the relief stable across seasons and hemispheres.
        var rng=LandscapeStream(Seed,12345);
        int type=rng.Next(100);
        RangeCount=type<43?0:type<72?1:rng.Next(2,5);
        float hillsGain=type<23?R(rng,9,21):R(rng,36,68);
        LandscapeName=type<23?"Равнины":type<43?"Холмистая местность":RangeCount==1?"Предгорья":"Горная страна";
        float half=N*.5f;
        var ranges=new RangeShape[RangeCount];
        for(int j=0;j<ranges.Length;j++){
            float angle=R(rng,0,Mathf.PI),length=R(rng,.12f,.4f)*N;
            float cx=0,cy=0;
            for(int attempt=0;attempt<24;attempt++){
                cx=R(rng,-.42f,.42f)*N;cy=R(rng,-.42f,.42f)*N;
                bool spaced=true;
                for(int k=0;k<j;k++){
                    float dx=cx-ranges[k].X,dy=cy-ranges[k].Y;
                    if(dx*dx+dy*dy<N*N*.065f)spaced=false;
                }
                if(spaced)break;
            }
            ranges[j]=new RangeShape{X=cx,Y=cy,Cos=Mathf.Cos(angle),Sin=Mathf.Sin(angle),Length=length,
                Width=R(rng,31,66),Height=R(rng,175,355),Pass=R(rng,-.68f,.68f)*length,Phase=R(rng,0,6.28f)};
        }
        float basinX=R(rng,-.38f,.38f)*N,basinY=R(rng,-.38f,.38f)*N;
        float basinW=R(rng,31,90),basinH=R(rng,32,93);
        rng=LandscapeStream(Seed,379);
        bool river=rng.Next(100)<(AridStreams?10:76);
        if(VariedRivers && !AridStreams){
            rng=LandscapeStream(unchecked(Seed+5737*(int)Biome),379);
            river=rng.Next(100)<76;
        }
        int orientation=rng.Next(4);
        float offset=R(rng,-.18f,.18f)*N, tilt=R(rng,-.4f,.4f);
        float wave=R(rng,12,54),freq=R(rng,.011f,.027f),phase=R(rng,0,6.28f);
        float width=AridStreams?R(rng,1.65f,2.1f):R(rng,2.4f,6.2f);
        float Channel(float v){
            return Mathf.Clamp(offset+v*tilt+wave*Mathf.Sin(phase+v*freq)
                +9*Mathf.Sin(v*.061f+phase*3)+4*Mathf.Sin(v*.109f-phase),-half+40,half-40);
        }
        var pools=new Pool[AridStreams?(river?0:rng.Next(100)<80?1:2):river?(rng.Next(100)<48?0:1):rng.Next(1,5)];
        var network=VariedRivers && river ? new RiverNetwork(N,Seed,Biome,AridStreams,pools.Length>0) : null;
        Waterscape=network?.Name ?? (AridStreams?"Оазисы":river?"Речная долина":"Озёрный край");
        for(int j=0;j<pools.Length;j++){
            float py=R(rng,-.31f,.31f)*N;
            if(network!=null)py=R(rng,-.07f,.09f)*N;
            pools[j]=new Pool{X=network!=null?network.Main[Mathf.RoundToInt(py+half)]-half:river?Channel(py):R(rng,-.32f,.32f)*N,Y=py,
                Radius=AridStreams?R(rng,8,15):river?R(rng,20,47):R(rng,32,76),Skew=R(rng,-.55f,.55f),Aspect=R(rng,.69f,1.43f)};
        }
        float lakeY=pools.Length>0?pools[0].Y:0,flat=pools.Length>0?pools[0].Radius*1.35f:0;
        // Keep the existing channel geometry and give each inland head a connected basin.
        // A separate stream leaves the original lake and ford draws unchanged.
        if(headwaterLakes && network!=null && network.Sources.Count>0){
            var heads=LandscapeStream(Seed,82507);
            int at=pools.Length;
            System.Array.Resize(ref pools,at+network.Sources.Count);
            foreach(var p in network.Sources){
                float radius=AridStreams?R(heads,8,13):R(heads,12,20);
                pools[at++]=new Pool{X=p.x-half,Y=p.y-half-radius*.28f,
                    Radius=radius,Skew=R(heads,-.46f,.46f),Aspect=R(heads,.83f,1.33f)};
            }
        }
        float fordA=R(rng,-.39f,-.2f)*N,fordB=R(rng,.2f,.39f)*N;
        float[] lat={48,58,43,26,68,6,17}, rain={.58f,.64f,.34f,.09f,.39f,.91f,.8f};
        float centre=Biome==Biome.Savanna?14:Biome==Biome.MixedForest?47:lat[(int)Biome];
        Latitude=(centre+R(rng,-2,2))*(Southern?-1:1);
        float latitude=Mathf.Abs(Latitude);
        float mean=27.8f-.18f*latitude-.0041f*latitude*latitude-(Southern?1:1+4*Mathf.InverseLerp(30,65,latitude));
        float precip=Biome==Biome.Savanna?.39f:Biome==Biome.MixedForest?.65f:rain[(int)Biome];
        bool tropical=Biome==Biome.Jungle||Biome==Biome.TropicalForest;
        var hydro=LandscapeStream(Seed,65783);
        bool hasSource=Modern&&river&&(AridStreams||hydro.Next(100)<64);
        int source=hasSource?Mathf.RoundToInt((AridStreams?-.19f:-.39f)*N):-N;
        int branches=!AridStreams&&Modern&&river?hydro.Next(0,3):0;
        int join=hydro.Next(0,N/5),side=hydro.Next(2)==0?1:-1;
        // In some basins the second valley has its own outlet along the map edge.
        IndependentRiver=!AridStreams&&river&&Modern&&LandscapeStream(Seed,9749).Next(4)==0;
        float climateAngle=R(hydro,0,6.28f);
        float ax=Mathf.Cos(climateAngle),ay=Mathf.Sin(climateAngle);
        Vector2 WorldPoint(float across,float down){
            float xx=orientation%2==0?across:down,yy=orientation%2==0?down:across;
            if(orientation>=2){xx=-1-xx;yy=-1-yy;}
            return new Vector2(Mathf.Round(xx)+half+.5f,Mathf.Round(yy)+half+.5f);
        }
        if(network!=null){
            foreach(var p in network.Sources)Springs.Add(WorldPoint(p.x-half,p.y-half));
            IndependentRiver=network.Twin;
            branches=0;hasSource=false;
        }
        for(int row=0;row<N;row++){
            float v=row-half,mid=Channel(v),delta=v-lakeY;
            float level=river?34-Mathf.Sign(delta)*Mathf.Max(0,Mathf.Abs(delta)-flat)*.034f:34;
            float span=width*(.84f+.32f*row/N+.14f*Mathf.Sin(v*.09f+phase));
            bool ford=Mathf.Abs(v-fordA)<2||Mathf.Abs(v-fordB)<2;
            float branch1=0,branch2=0,from1=-.29f*N,from2=-.19f*N;
            float sideRiver=side*(half-24)+10*Mathf.Sin(v*.032f+phase)+5*Mathf.Sin(v*.09f);
            // Follow the outer half of the interfluve, leaving dry ground between channels.
            sideRiver=Mathf.Lerp(mid,sideRiver,.72f);
            float origin=hasSource?Channel(source):0;
            int sideSource=-N/3;
            if(network==null && IndependentRiver && v==sideSource)Springs.Add(WorldPoint(sideRiver,v));
            if(hasSource&&v==source)Springs.Add(WorldPoint(mid,v));
            if(branches>0){
                float Fork(float end,int dir){
                    float t=Mathf.Clamp01((end-v)/(.24f*N));
                    return Mathf.Lerp(mid,dir*half*.72f+Mathf.Sin(v*.035f+phase)*21,t);
                }
                branch1=Fork(join,side);
                branch2=Fork(join+N*.13f,-side);
                if(v==Mathf.Ceil(from1))Springs.Add(WorldPoint(branch1,v));
                if(branches==2&&v==Mathf.Ceil(from2))Springs.Add(WorldPoint(branch2,v));
            }
            for(int col=0;col<N;col++){
                int x=orientation%2==0?col:row,y=orientation%2==0?row:col;
                if(orientation>=2){x=N-1-x;y=N-1-y;}
                int i=y*N+x;
                float u=col-half, ripple=Noise.Value(x*.05f,y*.05f,Seed+135);
                float riverD=river?Mathf.Abs(u-mid)-span:N;
                bool crossing=ford || (Modern && river && Mathf.Abs(v)<2);
                if(hasSource && v<source)riverD=Mathf.Sqrt((u-origin)*(u-origin)+(v-source)*(v-source))-span;
                if(branches>0){
                    float arm=Mathf.Abs(u-branch1)-2.4f+Mathf.Max(0,from1-v);
                    if(branches==2)arm=Mathf.Min(arm,Mathf.Abs(u-branch2)-2.1f+Mathf.Max(0,from2-v));
                    if(arm<riverD && v<=join+N*.13f){
                        riverD=arm;crossing=ford || Mathf.Abs(v+.1f*N)<2;
                    }
                }
                if(network!=null){
                    riverD=network.Distance[row*N+col];
                    crossing=network.Ford[row*N+col];
                }else if(IndependentRiver){
                    float parallel=Mathf.Abs(u-sideRiver)-3.4f+Mathf.Max(0,sideSource-v);
                    if(parallel<riverD){riverD=parallel;crossing=Mathf.Abs(v-N*.18f)<2||Mathf.Abs(v+N*.15f)<2;}
                }
                float lakeD=N;
                foreach(var pool in pools){
                    float dy=v-pool.Y;
                    if(Mathf.Abs(dy)>pool.Radius*1.4f+115)continue;
                    float dx=(u-pool.X-pool.Skew*dy)*pool.Aspect;
                    lakeD=Mathf.Min(lakeD,Mathf.Sqrt(dx*dx+dy*dy)-pool.Radius*(.8f+.38f*ripple));
                }
                float bank=Mathf.Min(riverD,lakeD);
                bool water=bank<=0;
                float hills=Noise.Fbm(x*.013f,y*.013f,Seed+119,3);
                float warp=(hills-.5f)*49+(ripple-.5f)*12;
                float basin=Bell((u-basinX+warp)/basinW)*Bell((v-basinY)/basinH);
                float ridge=0,shadow=0;
                bool pass=false;
                foreach(var range in ranges){
                    float dx=u-range.X,dy=v-range.Y;
                    float along=dx*range.Cos+dy*range.Sin;
                    if(Mathf.Abs(along)>range.Length*2.2f)continue;
                    float across=dy*range.Cos-dx*range.Sin+warp+18*Mathf.Sin(along*.026f+range.Phase);
                    if(Mathf.Abs(across)>range.Width*3.4f)continue;
                    float taper=Bell(along/range.Length);
                    float gap=Bell((along-range.Pass)/18);
                    float crest=taper*Bell(across/range.Width);
                    float height=range.Height*crest*(1-.72f*gap);
                    if(height>ridge){ridge=height;pass=gap>.62f&&crest>.41f;}
                    shadow=Mathf.Max(shadow,taper*Bell(across/range.Width-1.42f));
                }
                if(ridge>1)ridge*=.56f+.85f*Noise.Fbm(x*.023f,y*.023f,Seed+28,3);
                float distance=Mathf.Max(0,bank);
                float valley=Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/46));
                float upland=level+3+Mathf.Min(distance,100)*.065f+hillsGain*hills+ridge-19*basin;
                float h=water?level:Mathf.Lerp(level+1.15f+distance*.21f,Mathf.Max(level+1.3f,upland),valley);
                H[i]=h;
                float wet=Mathf.Clamp01(precip+.38f*Bell(distance/15)+.15f*Mathf.Clamp01(ridge/160)-.23f*shadow+.36f*(hills-.5f)+basin*.16f);
                float gradient=0;
                if(Modern){
                    gradient=(ax*u+ay*v)/half+.84f*(Noise.Value(x*3.2f/N,y*3.2f/N,Seed+461)-.5f);
                    wet=Mathf.Clamp01(wet+gradient*.39f);
                }
                Rain[i]=wet;
                float temp=mean-(h-43)*.0065f-.85f*basin+1.4f*(hills-.5f);
                if(Modern)temp+=gradient*2.7f+2.2f*(Noise.Value(x*2.1f/N,y*2.1f/N,Seed+918)-.5f);
                Annual[i]=temp;
                if(RegionalBelts)Belt[i]=Vegetation(temp,wet,bank,ridge*valley);
                else Belt[i]=temp<4&&ridge*valley>85?Biome.Alpine:
                    !water&&bank<7&&!tropical?Biome.WetMeadow:temp<-.8f?Biome.Tundra:temp<4?Biome.ConiferForest:
                    wet<.18f&&temp>14?Biome.Desert:wet<.42f?Biome.Steppe:
                    Biome==Biome.Desert?Biome.Steppe:tropical&&temp>17?(wet>.83f?Biome.Jungle:Biome.TropicalForest):
                    temp<8&&wet>.65f?Biome.ConiferForest:Biome.BirchForest;
                if(Modern&&!RegionalBelts){
                    if(Biome==Biome.Desert)
                        Belt[i]=bank<(AridStreams?9:14)?Biome.Oasis:wet>.42f?Biome.Savanna:Biome.Desert;
                    else if(bank>=7 && ridge*valley<85){
                        if(Biome==Biome.Tundra)Belt[i]=wet<.39f?Biome.ColdSteppe:Biome.Tundra;
                        else if(tropical)Belt[i]=wet<.25f?Biome.Desert:wet<.61f?Biome.Savanna:wet<.84f?Biome.TropicalForest:Biome.Jungle;
                        else if(temp<3)Belt[i]=wet<.39f?Biome.ColdSteppe:temp<-.8f?Biome.Tundra:Biome.ConiferForest;
                        else if(wet<.15f&&temp>8)Belt[i]=Biome.Desert;
                    }
                }
                Relief[i]=water?(lakeD<=0?Landform.Lake:crossing?Landform.Ford:Landform.River):bank<7?Landform.Floodplain:
                    AridStreams&&bank<20?Landform.Lowland:pass&&valley>.7f?Landform.Pass:ridge*valley>68?Landform.Ridge:
                    basin>.51f?Landform.Hollow:bank<18?Landform.Lowland:hillsGain>22&&hills>.54f?Landform.Hill:Landform.Plain;
            }
        }
        // A ford can cross a branch but must not turn its headwater into a walkable tile.
        foreach(var spring in Springs){
            int index=Cell(spring);
            if(Relief[index]==Landform.Ford)Relief[index]=Landform.River;
        }
        FinishTerrain();
    }

    // Populate distant parts of the enlarged map independently of the starting area.
    void ScatterFrontier(Rng rng){
        var kinds=new[]{ObjKind.BerryBush,ObjKind.RootPlant,ObjKind.StoneCache,ObjKind.BranchGroup,ObjKind.BoughGroup,ObjKind.GrassTuft,ObjKind.Log};
        for(int y=0;y<N;y+=40)for(int x=0;x<N;x+=40){
            Vector2 p=new Vector2(x+rng.Next(5,35),y+rng.Next(5,35));
            if((p-Start).sqrMagnitude<145*145)continue;
            var kind=kinds[rng.Next(kinds.Length)];
            if(Belt[Cell(p)]==Biome.Desert && rng.Next(3)!=0)kind=ObjKind.StoneCache;
            for(int j=0;j<5;j++){
                int a=(int)p.x+rng.Next(-5,6),b=(int)p.y+rng.Next(-5,6);
                if(Okay(kind,a,b))Add(rng,kind,new Vector2(a+.5f,b+.5f));
            }
        }
    }
 }
}
