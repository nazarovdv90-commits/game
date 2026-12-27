using UnityEngine;
using Rng = System.Random;

namespace DalnyRubezh
{
    public partial class WorldMap
    {
        public const int CurrentVersion = 15;
        bool headwaterLakes;
        bool VariedRivers;
        public string Waterscape { get; private set; }

        // Coordinates are local to the drainage basin. The second axis runs downhill.
        // Stamp overlapping discs along each channel, then extend bank distances inland.
        sealed class RiverNetwork
        {
            readonly int n;
            readonly Rng random;
            readonly int seed;
            public readonly float[] Distance;
            public readonly bool[] Ford;
            public readonly float[] Main;
            public readonly System.Collections.Generic.List<Vector2> Sources = new System.Collections.Generic.List<Vector2>();
            public readonly string Name;
            public readonly bool Twin;

            public RiverNetwork(int size, int code, Biome region, bool desert, bool lake)
            {
                n = size;
                seed = unchecked(code + 5737 * (int)region);
                random = LandscapeStream(seed, 41893);
                Distance = new float[n*n];
                Ford = new bool[n*n];
                System.Array.Fill(Distance, (float)n);
                int shape = desert ? random.Next(3) : random.Next(6);
                Twin = shape == 5;
                Name = new[]{"Излучины","Диагональная долина","Поворот к границе","Слияние рек","Рукава и острова","Две долины"}[shape];
                int sign = random.Next(2)==0 ? -1 : 1;
                float Side(float x) => (.5f + sign*x)*(n-1);
                int top = desert ? random.Next(n/5,n/3) : random.Next(3)==0 ? 0 : random.Next(n/16,n/5);
                int bottom = n-1;
                float start = R(random,-.31f,.31f), end = R(random,-.3f,.3f);
                float bend = R(random,-.17f,.17f);
                if(shape==1){start=-R(random,.26f,.39f);end=R(random,.28f,.4f);bend*=.52f;}
                if(shape==2){start=R(random,-.29f,.08f);end=.57f;bend=-R(random,.17f,.29f);}
                if(shape==3){start=-.27f;end=R(random,-.14f,.22f);bend*=.4f;}
                if(shape==4){start=R(random,-.21f,.1f);end=R(random,-.22f,.11f);bend=-.08f;}
                if(Twin){start=-.29f;end=-.26f;bend=R(random,-.04f,.10f);}
                Main = Curve(top,bottom,Side(start),Side(end),sign*bend*n,shape==0?.14f:.078f);
                float width = desert ? R(random,1.55f,1.96f) : R(random,2.6f,6.6f);
                // Keep one crossing near the head and another below a possible central lake.
                int head = top + random.Next(n/24,n/10);
                int tail = random.Next(78*n/100,92*n/100);
                Draw(Main,top,bottom,width,top>0,head,tail,lake?-1:random.Next(38*n/100,68*n/100));
                if(Twin){
                    int y = random.Next(0,n/4);
                    var stream = Curve(y,bottom,Side(.31f),Side(.22f),sign*R(random,-.09f,.06f)*n,.068f);
                    Draw(stream,y,bottom,R(random,2.2f,4.7f),y>0,y+n/9,random.Next(n/2,9*n/10));
                }
                if(shape==4){
                    int a=random.Next(n/4,n/3), b=random.Next(7*n/10,9*n/10);
                    var split=Curve(a,b,Main[a],Main[b],sign*R(random,.12f,.25f)*n,.044f);
                    Draw(split,a,b,width*.68f,false,b-n/15);
                }
                int arms = desert || Twin ? 0 : shape==3 ? random.Next(1,4) : random.Next(0,3);
                for(int k=0;k<arms;k++){
                    int join = random.Next(40*n/100,76*n/100);
                    int y = random.Next(n/28,join-n/4);
                    int side = k%2==0 ? 1 : -1;
                    float x = Side(side*R(random,.28f,.43f));
                    if(Mathf.Abs(x-Main[y])<.17f*n)x=Side(-side*.38f);
                    var tributary = Curve(y,join,x,Main[join],R(random,-.11f,.11f)*n,.046f);
                    float radius=shape==3 && k==0 ? width*.88f : R(random,1.6f,2.8f);
                    // Stop at the first confluence with a previously drawn channel.
                    // Only the explicit island branch is allowed to split again.
                    for(int row=y;row<join;row++){
                        int col=Mathf.RoundToInt(tributary[row]);
                        if(Distance[row*n+col]<=0){join=row;break;}
                    }
                    if(join-y>=n/16)Draw(tributary,y,join,radius,true,(y+join)/2);
                }
                ExtendBanks();
            }

            // Large bends and short meanders have independent wavelengths and phases.
            float[] Curve(int first,int last,float a,float b,float bow,float amplitude)
            {
                var path = new float[n];
                float phase=R(random,0,100), scale=R(random,3.8f,9f);
                for(int y=0;y<n;y++){
                    float t=Mathf.InverseLerp(first,last,y);
                    float wave=Noise.Value(t*scale,phase,seed)-.5f;
                    float detail=Noise.Fbm(y*.033f,phase,seed+29,3)-.5f;
                    float offset=bow+n*amplitude*wave*1.9f+detail*33;
                    float edge=b>=n || b<0 ? 0 : .053f*n;
                    float x=Mathf.Lerp(a,b,t)+4*t*(1-t)*offset;
                    // Ease back into the basin instead of tracing a straight map border.
                    if(edge>0){
                        float margin=Mathf.Min(x,n-1-x);
                        if(margin<2*edge){
                            float inset=edge+edge*edge/(3*edge-margin);
                            x=x<n*.5f ? inset : n-1-inset;
                        }
                    }
                    path[y]=x;
                }
                return path;
            }

            void Draw(float[] path,int first,int last,float width,bool source,params int[] crossings)
            {
                if(source)Sources.Add(new Vector2(Mathf.Round(path[first]),first));
                float phase=R(random,0,100);
                for(int y=first;y<=last;y++){
                    float x=path[y], prev=y==first?x:path[y-1];
                    float r=width*(.63f+.34f*(y-first)/(last-first)+.45f*Noise.Value(y*.027f,phase,seed+17));
                    int steps=Mathf.CeilToInt(Mathf.Abs(prev-x))+1;
                    for(int j=1;j<=steps;j++){
                        float cx=Mathf.Lerp(prev,x,j/(float)steps),cy=y==first?y:y-1+j/(float)steps;
                        int d=Mathf.CeilToInt(r+1);
                        for(int v=Mathf.Max(0,y-d);v<=Mathf.Min(n-1,y+d);v++)
                        for(int u=Mathf.Max(0,(int)cx-d);u<=Mathf.Min(n-1,(int)cx+d);u++){
                            int i=v*n+u;
                            float dist=Mathf.Sqrt((cx-u)*(cx-u)+(cy-v)*(cy-v))-r;
                            if(dist>=Distance[i])continue;
                            Distance[i]=dist;
                            bool ford=false;
                            foreach(int crossing in crossings)if(crossing>=0 && Mathf.Abs(v-crossing)<=2)ford=true;
                            Ford[i]=ford;
                        }
                    }
                }
            }

            void ExtendBanks()
            {
                for(int pass=0;pass<2;pass++){
                    int dir=pass==0?1:-1;
                    for(int k=0;k<n*n;k++){
                        int i=dir>0?k:n*n-1-k, x=i%n, prev=i-dir*n;
                        bool left=x-dir>=0&&x-dir<n, right=x+dir>=0&&x+dir<n;
                        float d=Distance[i];
                        if(left)d=Mathf.Min(d,Distance[i-dir]+1);
                        if(prev>=0&&prev<n*n){
                            d=Mathf.Min(d,Distance[prev]+1);
                            if(left)d=Mathf.Min(d,Distance[prev-dir]+1.414214f);
                            if(right)d=Mathf.Min(d,Distance[prev+dir]+1.414214f);
                        }
                        Distance[i]=d;
                    }
                }
            }
        }
    }
}
