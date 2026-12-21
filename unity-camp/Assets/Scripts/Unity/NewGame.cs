using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    internal bool mystery;
    internal bool climatePreview;
    readonly string[] sizes={"3 × 3 км","4 × 4 км","5 × 5 км","6 × 6 км"};
    internal int mapSize=WorldMap.StandardSize;
    internal WorldMap previewWorld;
    System.Threading.Tasks.Task<WorldMap> pendingPreview;
    bool Matches(WorldMap m,int seed) => m!=null && m.N==mapSize && m.Seed==seed && m.Biome==WorldMap.Regions[setBiome] && m.Southern==(setHemi==1);
    void UpdatePreview(int seed){
        if(pendingPreview!=null){
            if(!pendingPreview.IsCompleted)return;
            var completed=pendingPreview; pendingPreview=null;
            if(completed.IsFaulted){Debug.LogException(completed.Exception);return;}
            if(Matches(completed.Result,seed))previewWorld=completed.Result;
        }
        if(!Matches(previewWorld,seed)){
            int length=mapSize;bool south=setHemi==1;Biome biome=WorldMap.Regions[setBiome];
            pendingPreview=System.Threading.Tasks.Task.Run(()=>WorldMap.Generate(seed,biome,south,length));
        }else if(cached!=previewWorld || drawn!=(climatePreview?2:0)){
            int old=layer;layer=climatePreview?2:0; Raster(previewWorld,true); layer=old;
        }
    }
    string lastSeed;
    float previewTime;
    int Stepper(float x,float y,string name,string text,int value,int count){
        FitLabel(new Rect(x,y+8,154,26),name,lbl);
        if(Btn(new Rect(x+156,y,35,37),"‹")) value=(value+count-1)%count;
        FitLabel(new Rect(x+192,y,176,37),text,ctr);
        if(Btn(new Rect(x+369,y,35,37),"›")) value=(value+1)%count;
        return value;
    }
    internal GameSetup SelectedWorld(int seed){
        var rng=new System.Random(unchecked(seed*31+7));
        Biome biome=mystery?WorldMap.Regions[rng.Next(WorldMap.Regions.Length)]:WorldMap.Regions[setBiome];
        var seasons=ClimateProfile.Get(biome).SeasonList();
        return new GameSetup{Size=mapSize,Seed=seed,Biome=biome,Southern=mystery?rng.Next(2)==1:setHemi==1,
            StartSeason=seasons[mystery?rng.Next(seasons.Length):setSeason],Population=setPop,Children=setKids};
    }
    void DrawSetup(){
        var r=Window(840,608,"Новая игра");
        FrontBack(r);
        float x=r.x+32,y=r.y+59;
        mystery=Grid(new Rect(x,y,404,40),mystery?1:0,new[]{"Своя карта","Случайная карта"},2)==1;
        if(!mystery){
            int biome=Stepper(x,y+60,"Биом",Loc.BiomeName(WorldMap.Regions[setBiome]),setBiome,WorldMap.Regions.Length);
            if(biome!=setBiome){setBiome=biome;setSeason=0;}
            var seasons=ClimateProfile.Get(WorldMap.Regions[setBiome]).SeasonList();
            setSeason=Stepper(x,y+110,"Сезон",Loc.SeasonName(seasons[setSeason]),setSeason,seasons.Length);
            setHemi=Stepper(x,y+160,"Полушарие",setHemi==0?"Северное":"Южное",setHemi,2);
            FitLabel(new Rect(x,y+219,145,30),"Код мира",lbl);
            setSeed=GUI.TextField(new Rect(x+156,y+211,143,36),setSeed,9,new GUIStyle(GUI.skin.textField){fontSize=16,alignment=TextAnchor.MiddleCenter});
            if(Btn(new Rect(x+306,y+211,98,36),"Новый код",true,btnSm))setSeed=Random.Range(1,99999999).ToString();
        }else{
            string[] labels={"Биом","Сезон","Полушарие","Код мира"};
            for(int i=0;i<4;i++){
                FitLabel(new Rect(x,y+68+50*i,150,30),labels[i],lbl);
                FitLabel(new Rect(x+156,y+68+50*i,230,30),"Случайный выбор",dim);
            }
        }
        FitLabel(new Rect(x,y+272,340,26),"СОСТАВ ОБЩИНЫ",title);
        setPop=10+Stepper(x,y+307,"Всего жителей",setPop.ToString(),setPop-10,3);
        setKids=Stepper(x,y+357,"Из них детей",setKids.ToString(),setKids,3);
        if(!mystery && WorldMap.Regions[setBiome]==Biome.Desert)FitLabel(new Rect(x,y+407,408,35),"Пустыня   /   Максимальная сложность",Mk(15,Red,FontStyle.Bold));
        else FitLabel(new Rect(x,y+407,416,42),mystery?"Климат и сложность определит случай":"Размер карты   ·   "+(mapSize/200)*(mapSize/200)+" км²",lbl);
        mapSize=600+200*Grid(new Rect(x+444,y+411,332,36),(mapSize-600)/200,sizes,4);
        if(!mystery)climatePreview=Grid(new Rect(x+444,y,332,34),climatePreview?1:0,new[]{"Рельеф","Биомы"},2)==1;
        var map=new Rect(x+444,y+40,332,332);
        Fill(new Rect(map.x-1,map.y-1,334,334),new Color(.65f,.51f,.28f));
        Fill(map,new Color(.075f,.096f,.082f));
        bool valid=int.TryParse(setSeed,out int seed);
        if(lastSeed!=setSeed){lastSeed=setSeed;previewTime=Time.unscaledTime+.25f;}
        if(mystery){
            FitLabel(map,"?",Mk(110,Ochre,FontStyle.Normal,TextAnchor.MiddleCenter));
        }else if(valid){
            if(Time.unscaledTime>=previewTime && Event.current.type==EventType.Repaint)UpdatePreview(seed);
            if(Matches(previewWorld,seed) && cached==previewWorld){
                GUI.DrawTexture(map,plate);
                Vector2 home=previewWorld.Start/previewWorld.N;
                float px=map.x+home.x*map.width,py=map.yMax-home.y*map.height;
                Fill(new Rect(px-8,py-8,16,16),Color.black); Diamond(px,py,10);
            }else FitLabel(map,"Создание карты…",ctr);
        }else FitLabel(map,"Введите числовой код мира",ctr);
        string caption=mystery?"Карта откроется при старте":"";
        if(!mystery && valid && Matches(previewWorld,seed)){
            caption=previewWorld.LandscapeName+"  ·  "+previewWorld.Waterscape+"\nРомб — стоянка";
            if(climatePreview && map.Contains(mouseV)){
                int i=previewWorld.Cell(new Vector2((mouseV.x-map.x)/map.width,(map.yMax-mouseV.y)/map.height)*previewWorld.N);
                caption=previewWorld.T[i]==TerrainType.Water?"Пресная вода":Loc.BiomeName(previewWorld.Belt[i])+"  ·  "+Mathf.RoundToInt(previewWorld.H[i])+" м";
            }
        }
        FitLabel(new Rect(map.x,y+372,332,36),caption,ctr);
        Fill(new Rect(x,y+458,776,1),new Color(.68f,.53f,.31f,.45f));
        FitLabel(new Rect(x,y+492,415,30),"СТОЯНКА     /     10 000 ДО Н. Э.",title);
        if(Btn(new Rect(x+444,y+475,332,52),"Разбить лагерь",mystery||valid,btn,Ochre)){
            var setup=SelectedWorld(mystery?Random.Range(1,99999999):seed);
            var prepared=!mystery && Matches(previewWorld,seed)?previewWorld:null;
            previewWorld=null; cached=null;
            ResetFront();c.StartGame(setup,prepared==null?null:GameSim.Create(setup,prepared));
        }
    }
 }
}
