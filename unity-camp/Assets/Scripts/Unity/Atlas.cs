using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    public bool atlas;
    bool pausedBeforeMap;
    public int layer;
    int drawn=-1, drawnWater=-1;
    WorldMap cached;
    SeasonId atlasSeason;
    Texture2D plate;
    readonly string[] captions={"Рельеф","Вода","Биомы","Тепло"};
    readonly string[] legends={"Долины    /    холмы    /    вершины","Сухо    /    влажно    /    пойма","Местные природные зоны","−10 °C        ·        +10 °C        ·        +30 °C"};
    readonly Color32[] palette={new Color32(131,163,91,255),new Color32(48,106,82,255),new Color32(208,171,94,255),new Color32(224,195,150,255),new Color32(173,190,192,255),new Color32(28,92,55,255),new Color32(59,138,84,255),new Color32(126,130,155,255),new Color32(141,198,144,255),new Color32(209,140,61,255),new Color32(114,146,153,255),new Color32(38,194,163,255),new Color32(86,144,107,255)};
    readonly int[] cover=new int[13];
    int dryCells;
    public void ToggleAtlas(){
        if(atlas){atlas=false;c.Paused=pausedBeforeMap;return;}
        pausedBeforeMap=c.Paused; atlas=true;c.Paused=true;c.Held.Clear();c.Painting=false;menu=Menu.None;
    }
    Color Tone(float t){
        if(layer==1)return Color.Lerp(new Color(.76f,.52f,.26f),new Color(.13f,.61f,.48f),t);
        if(layer==3)return t<.5f?Color.Lerp(new Color(.21f,.4f,.78f),new Color(.93f,.86f,.52f),t*2):Color.Lerp(new Color(.93f,.86f,.52f),new Color(.79f,.25f,.12f),2*t-1);
        return t<.32f?Color.Lerp(new Color(.26f,.45f,.29f),new Color(.66f,.66f,.4f),t/.32f):Color.Lerp(new Color(.55f,.42f,.31f),new Color(.87f,.85f,.81f),(t-.32f)/.68f);
    }
    void Raster(WorldMap m,bool preview=false){
        int n=m.N;
        if(plate && plate.width!=n){ Destroy(plate);plate=null; }
        if(!plate)plate=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        System.Array.Clear(cover,0,cover.Length);dryCells=0;
        var pixels=new Color32[n*n];
        for(int i=0;i<n*n;i++){
            if(m.T[i]!=TerrainType.Water && m.Relief[i]!=Landform.Ford){cover[(int)m.Belt[i]]++;dryCells++;}
            float z=m.H[i], dx=m.H[i%n==0?i:i-1]-z,dy=m.H[i<n*(n-1)?i+n:i]-z;
            float light=Mathf.Clamp(.94f+(dx+dy)*.055f,.53f,1.18f);
            Color col=layer==2?(Color)palette[(int)m.Belt[i]]:Tone(layer==0?Mathf.Pow(Mathf.Clamp01((z-30)/310),.65f):layer==1?m.Rain[i]:(m.Temperature(i,c.Sim.Season)+10)/40);
            if(layer==0&&m.Relief[i]==Landform.Floodplain)col=new Color(.58f,.72f,.41f);
            if(layer==0 && m.Modern && z<115)col=Color.Lerp(col,palette[(int)m.Belt[i]],.43f);
            col*=layer==0?light:Mathf.Lerp(1,light,.38f);
            if(layer==0&&z>90&&Mathf.Repeat(z,35)<.75f)col*=.8f;
            if(layer==1 && m.SeasonalWater && m.Relief[i]==Landform.Floodplain)col=new Color(.63f,.83f,.62f);
            if(layer==1 && m.CutOff(i))col=Color.Lerp(col,new Color(.63f,.28f,.22f),.72f);
            if(m.Flooded(i))col=m.Relief[i]==Landform.Ford ? new Color(1f,.35f,.2f) : new Color(.21f,.82f,.91f);
            else if(m.Relief[i]==Landform.Ford)col=new Color(.97f,.81f,.46f);
            else if(m.T[i]==TerrainType.Water)col=m.Relief[i]==Landform.Lake?new Color(.06f,.31f,.49f):new Color(.12f,.46f,.65f);
            else if(layer==0 && m.Beach(i))col=new Color(.95f,.81f,.55f);
            col.a=1;pixels[i]=col;
        }
        plate.SetPixels32(pixels);plate.Apply();cached=m;drawn=layer;drawnWater=m.WaterRevision;if(!preview)atlasSeason=c.Sim.Season;
    }
    void DrawAtlas(Event e){
        var m=c.Sim.Map; int n=m.N;
        Fill(new Rect(0,0,W,H),new Color(.03f,.05f,.04f,.84f));
        float w=Mathf.Min(W-24,1160),x=(W-w)*.5f,side=Mathf.Min(740,w-340);
        var box=new Rect(x,48,w,806);Panel(box);
        var area=new Rect(x+30,80,side,side);
        float left=area.xMax+26, span=box.xMax-left-24;
        FitLabel(new Rect(left,80,span,38),"АТЛАС  /  СТОЯНКА",Mk(24,Ochre,FontStyle.Bold));
        FitLabel(new Rect(left,119,span,34),"10 000 до н. э.    ·    "+m.Dimensions+"    ·    Мир "+m.Seed,lbl);
        for(int j=0;j<4;j++)if(Btn(new Rect(left+(j%2)*(span+6)/2,158+(j/2)*42,(span-6)/2,36),captions[j],true,btn,j==layer?Ochre:(Color?)null))layer=j;
        if(cached!=m||drawnWater!=m.WaterRevision||layer!=drawn||atlasSeason!=c.Sim.Season)Raster(m);
        GUI.DrawTexture(area,plate);
        foreach(var spring in m.Springs){
            float sx=area.x+side*spring.x/n,sy=area.yMax-side*spring.y/n;
            Fill(new Rect(sx-5,sy-5,10,10),Color.white);
            Fill(new Rect(sx-3,sy-3,6,6),new Color(.06f,.43f,.74f));
        }
        var home=new Vector2(area.x+side*m.Start.x/n,area.yMax-side*m.Start.y/n);
        Fill(new Rect(home.x-8,home.y-8,16,16),Color.black);Fill(new Rect(home.x-5,home.y-5,10,10),Ochre);
        FitLabel(new Rect(left,255,span,28),legends[layer],bold);
        if(layer==2){
            int row=0;
            for(int j=0;j<palette.Length;j++){
                if(cover[j]==0)continue;
                float xx=left,yy=285+row++*20;
                Fill(new Rect(xx,yy+4,13,13),palette[j]);FitLabel(new Rect(xx+18,yy,span-93,20),Loc.BiomeName((Biome)j),small);
                float share=100f*cover[j]/dryCells;
                FitLabel(new Rect(xx+span-72,yy,72,20),share<.1f?"< 0,1 %":share.ToString("0.#")+" %",small);
            }
        }else for(int j=0;j<100;j++)Fill(new Rect(left+j*span/100,288,span/100+1,13),Tone(j/99f));
        Vector2 cell=area.Contains(mouseV)?new Vector2((mouseV.x-area.x)/side*n,(area.yMax-mouseV.y)/side*n):m.Start;
        int i=m.Cell(cell);
        if(layer==1 && m.SeasonalWater){
            cy=315;
            Txt(left,span,c.Sim.WaterStatus ?? "Обычный уровень воды",bold);
            Txt(left,span,m.FloodStage>0 ? "Бирюзовый — разлив, красный — закрытый брод. Бурым отмечена отрезанная суша." : "Светло-зелёный — пойма. При подъёме воды низины и броды могут стать непроходимыми.",small);
        }
        cy=layer==2?Mathf.Max(431,290+20*System.Array.FindAll(cover,v=>v>0).Length):431;
        Txt(left,span,(m.Beach(i)?"Песчаный пляж":WorldMap.Forms[(int)m.Relief[i]])+"   /   "+Mathf.RoundToInt(m.H[i])+" м",title);
        cy+=6;Txt(left,span,Loc.BiomeName(m.Belt[i])+"   ·   "+Mathf.Abs(m.Latitude).ToString("0.#")+"° "+(m.Southern?"ю. ш.":"с. ш."),lbl);
        Txt(left,span,"За сезон  "+m.Temperature(i,c.Sim.Season).ToString("+0.0;-0.0;0")+" °C     ·     Индекс влаги  "+Mathf.RoundToInt(m.Rain[i]*100)+"/100",lbl);
        cy+=10;Txt(left,span,m.Flooded(i)?(m.Relief[i]==Landform.Ford?"Брод затоплен. Дождитесь спада воды.":"Затоплено. Проход временно закрыт."):m.CutOff(i)?WorldMap.NoRoute:m.T[i]==TerrainType.Water?"Пресная вода. Ищите доступный берег.":!m.Reach[i]?"Нет сухопутного пути из лагеря.":"Путь ×"+GameConfig.TerrainMult(m.T[i]).ToString("0.##")+"     ·     Сбор растений ×"+m.YieldAt(cell).ToString("0.##"),info);
        cy+=14;Txt(left,span,m.Explored[i]?"Местность разведана":"Общий прогноз. Для поиска ресурсов нужна разведка.",small);
        cy=Mathf.Max(cy+6,610);Txt(left,span,"Золотой квадрат — стоянка. Голубой с белой рамкой — исток. Золотая полоса — брод. Щелчок перенесёт камеру.",lbl);
        cy+=10;Txt(left,span,m.SeasonalWater ? m.Waterscape+"  ·  Слой «Вода» показывает риск разлива и закрытые пути." : "Поздний плейстоцен   /   Местный климат зависит от высоты, воды и дождевой тени гор.",small);
        if(Btn(new Rect(left,770,span,44),"Вернуться   ·   "+KeyLabel(6),true,btn,Ochre))ToggleAtlas();
        if(e.type==EventType.MouseDown&&e.button==0&&area.Contains(mouseV)){c.FocusOn(cell);ToggleAtlas();e.Use();}
    }
 }
}
