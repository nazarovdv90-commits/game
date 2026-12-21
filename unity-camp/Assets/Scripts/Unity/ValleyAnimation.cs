using UnityEngine;

namespace DalnyRubezh
{
    public partial class GameHud
    {
        Material landscape;
        Texture2D regions, turbulence;


        // Coordinates in the centered 1920 x 1080 reference crop of the square painting.
        // RGB: grasses, canopy, water. Alpha: mist. Feather the edges of every patch.
        static Texture2D ValleyRegions()
        {
            const int size=960;
            var data=new Color32[size*size];
            void Patch(int channel,int x,int y,int rx,int ry,float strength=1f){
                int cx=x/2,cy=(1500-y)/2;
                for(int j=Mathf.Max(0,cy-ry/2);j<=Mathf.Min(size-1,cy+ry/2);j++)
                for(int i=Mathf.Max(0,cx-rx/2);i<=Mathf.Min(size-1,cx+rx/2);i++){
                    float a=2f*(i-cx)/rx,b=2f*(j-cy)/ry;
                    float weight=Mathf.SmoothStep(0,1,(1-a*a-b*b)*1.45f);
                    int k=j*size+i;
                    data[k][channel]=(byte)Mathf.Max(data[k][channel],255*strength*weight);
                }
            }

            Patch(3,1460,200,345,60); Patch(3,1710,161,226,90);
            Patch(3,1260,62,343,94,.8f); 
            var map=new Texture2D(size,size,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp};
            map.SetPixels32(data);map.Apply(false,true);
            return map;
        }

        void PrepareLandscape(){
            var shader=Resources.Load<Shader>("ValleyWind");
            landscape=new Material(shader);
            regions=ValleyRegions();
            landscape.SetTexture("_Regions",regions);
            var random=new System.Random(763);
            var values=new byte[256*256];
            random.NextBytes(values);
            turbulence=new Texture2D(256,256,TextureFormat.R8,false,true){
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear
            };
            turbulence.LoadRawTextureData(values);turbulence.Apply(false,true);
            landscape.SetTexture("_Noise",turbulence);
        }

        void OnDestroy(){
            if(landscape)Destroy(landscape);
            if(regions)Destroy(regions);
            if(turbulence)Destroy(turbulence);
        }

        void DrawValley(){
            if(Event.current.type!=EventType.Repaint)return;
            if(!landscape)PrepareLandscape();
            float w=Screen.width,h=Screen.height;
            float side=Mathf.Max(w,h);
            // Keep the distant forest in frame as a wider crop trims sky and foreground.
            float lift=Mathf.Max(0,9f/16f-h/side)*.23f;
            var uv=new Rect((1-w/side)*.5f,(1-h/side)*.5f+lift,w/side,h/side);
            landscape.SetFloat("_Seconds",Time.unscaledTime);
            var matrix=GUI.matrix;
            GUI.matrix=Matrix4x4.identity;
            Graphics.DrawTexture(new Rect(0,0,w,h),valley,uv,0,0,0,0,landscape);
            GUI.matrix=matrix;
        }
    }
}
