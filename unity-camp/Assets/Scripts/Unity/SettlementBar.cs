using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    bool CompactHeader => W<1480;
    string headerTip,headerTitle;
    Rect headerAnchor;
    GUIStyle stockNumber;
    Texture2D[] badges;
    static readonly string[] stockCaptions={"Жители","Укрытия","Места","Пища","Дерево","Камень","Растения","Шкуры"};
    void DrawHeaderSides(Rect center){
        headerTip=null;
        if(badges==null){
            badges=new Texture2D[8];
            for(int i=0;i<8;i++)badges[i]=i==1?RecipeIcon(Recipe.Shelter):MakeBadge(i);
            stockNumber=Mk(15,Cream,FontStyle.Bold,TextAnchor.MiddleCenter);
            stockNumber.wordWrap=false;
        }
        var sim=c.Sim;
        var camp=sim.Camp;
        float leftWidth=Mathf.Min(336,center.x-(CompactHeader?20:206));
        var left=new Rect(center.x-8-leftWidth,center.y,leftWidth,center.height);
        float rightWidth=Mathf.Min(398,W-center.xMax-20);
        var right=new Rect(center.xMax+8,center.y,rightWidth,center.height);
        Panel(left);Block(left);Panel(right);Block(right);
        int built=0,open=0,pending=0;
        foreach(var b in camp.Buildings){
            if(b.Kind!=BuildingKind.Shelter)continue;
            if(!b.Done){pending++;continue;}
            built++;
            if(!sim.Map.CutOff(b.Pos))open++;
        }
        int beds=sim.ShelterCapacity,people=sim.Alive;
        var food=camp.Food;
        float wood=camp.Get(Item.Branches)+camp.Get(Item.Logs);
        float rock=camp.Get(Item.Stones)+camp.Get(Item.Flake);
        float fiber=camp.Get(Item.Boughs)+camp.Get(Item.DryGrass)+camp.Get(Item.Cord);
        for(int i=0;i<8;i++){
            bool housing=i<3;
            var panel=housing?left:right;
            int index=housing?i:i-3;
            float w=panel.width/(housing?3:5);
            var cell=new Rect(panel.x+index*w,panel.y,w,panel.height);
            bool hot=cell.Contains(mouseV);
            if(index>0)Fill(new Rect(cell.x,cell.y+11,1,30),new Color(.72f,.55f,.29f,.34f));
            if(hot){
                Fill(cell,new Color(.8f,.59f,.24f,.15f));
                Fill(new Rect(cell.x,cell.yMax-2,w,2),Ochre);
                headerAnchor=cell;
                headerTitle=stockCaptions[i];
                switch(i){
                    case 0:headerTip=$"Взрослые   {people-sim.AliveChildren}\nДети   {sim.AliveChildren}\nПогибло   {sim.Deaths}";break;
                    case 1:headerTip=$"Доступно   {open} из {built}\nСтроится   {pending}\nОтрезано водой   {built-open}";break;
                    case 2:headerTitle="Места в укрытиях";headerTip=$"Доступно мест   {beds}\nЖителей   {people}\n"+(beds<people?"Не хватает   "+(people-beds):"Свободно   "+(beds-people));break;
                    case 3:headerTitle="Пища в порциях";headerTip=$"Растительная   {food.TotalOf(FoodType.Plant):0.#}\nМясо   {food.TotalOf(FoodType.RawMeat):0.#}\nРыба   {food.TotalOf(FoodType.RawFish):0.#}\nХватит на {sim.FoodDays:0.0} дн.";break;
                    case 4:headerTip=$"Ветки   {camp.Get(Item.Branches):0.#}\n{sim.MaterialName(Item.Logs)}   {camp.Get(Item.Logs):0.#}";break;
                    case 5:headerTip=$"Камни   {camp.Get(Item.Stones):0.#}\nСколы   {camp.Get(Item.Flake):0.#}";break;
                    case 6:headerTitle="Растительные материалы";headerTip=$"{sim.MaterialName(Item.Boughs)}   {camp.Get(Item.Boughs):0.#}" + (sim.BrushMaterials && camp.Get(Item.DryGrass)==0?"":$"\nСухая трава   {camp.Get(Item.DryGrass):0.#}") + $"\nШнур   {camp.Get(Item.Cord):0.#}";break;
                    case 7:headerTip=$"В запасе   {camp.Get(Item.Hide):0.#}";break;
                }
            }
            float total=i==3?food.Total:i==4?wood:i==5?rock:i==6?fiber:camp.Get(Item.Hide);
            string value=i==0?people.ToString():i==1?open+"/"+built:i==2?beds+"/"+people:total.ToString("0.#");
            bool low=i==1&&open<built || i==2&&beds<people || i==3&&food.Total<sim.Reserve;
            stockNumber.normal.textColor=low?Red:Cream;
            float size=housing?29:24;
            float numberWidth=housing?44:Mathf.Clamp(stockNumber.CalcSize(new GUIContent(value)).x+4,22,w-size-3);
            float x=cell.center.x-(size+numberWidth)/2;
            GUI.DrawTexture(new Rect(x,cell.center.y-size/2,size,size),badges[i],ScaleMode.ScaleToFit);
            FitLabel(new Rect(x+size,cell.y,numberWidth,cell.height),value,stockNumber);
        }
    }
    void DrawHeaderTip(){
        if(headerTip==null)return;
        float h=lbl.CalcHeight(new GUIContent(headerTip),218);
        var box=new Rect(Mathf.Clamp(headerAnchor.center.x-120,8,W-248),headerAnchor.yMax+5,240,h+50);
        Panel(box);Fill(new Rect(box.x,box.y,box.width,2),Ochre);
        FitLabel(new Rect(box.x+11,box.y+8,218,23),headerTitle,title);
        FitLabel(new Rect(box.x+11,box.y+34,218,h+4),headerTip,lbl);
    }
    // Small silhouettes on a 32-unit grid, rasterized once at startup.
    static Texture2D MakeBadge(int kind){
        var tex=new Texture2D(96,96,TextureFormat.RGBA32,true);
        tex.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[96*96];
        Color gold=new Color32(230,177,96,255),light=new Color32(255,230,173,255),
              shadow=new Color32(143,83,44,255),mid=new Color32(191,122,60,255);
        void Shape(Color color,params int[] v){
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float u=(x+.5f)/3,t=(y+.5f)/3;
                bool inside=false;
                for(int a=0,b=v.Length-2;a<v.Length;b=a,a+=2)
                    if((v[a+1]>t)!=(v[b+1]>t) && u<v[a]+(t-v[a+1])*(v[b]-v[a])/(v[b+1]-v[a+1]))inside=!inside;
                if(inside)pixels[(95-y)*96+x]=color;
            }
        }
        void Disc(Color color,int cx,int cy,int r){
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float dx=(x+.5f)/3-cx,dy=(y+.5f)/3-cy;
                if(dx*dx+dy*dy<=r*r)pixels[(95-y)*96+x]=color;
            }
        }
        switch(kind){
            case 0:
                Disc(mid,7,12,4);Disc(mid,25,12,4);
                Shape(mid,1,25,2,19,7,16,24,16,30,19,31,25);
                Shape(shadow,6,27,7,19,16,14,25,19,26,27);
                Shape(gold,8,28,9,20,16,16,23,20,24,28);
                Disc(shadow,16,10,6);Disc(light,16,9,5);break;
            case 2:
                Shape(mid,2,8,5,8,5,19,27,19,27,14,30,14,30,28,27,28,27,24,5,24,5,28,2,28);
                Disc(light,9,14,3);Shape(gold,13,12,24,13,26,15,26,18,13,18);
                Shape(light,2,20,30,20,30,22,2,22);break;
            case 3:
                Shape(new Color32(159,190,92,255),15,13,5,9,3,3,12,5,16,10,19,4,29,2,25,9);
                foreach(int x in new[]{10,22,16}){
                    int y=x==16?23:15;
                    Disc(shadow,x,y,7);Disc(new Color32(201,74,55,255),x,y-1,6);
                    Disc(new Color32(255,177,112,255),x-2,y-3,2);
                }break;
            case 4:
                for(int i=0;i<2;i++){
                    int y=12+i*11;
                    Shape(mid,4,y,21,y-10,27,y-9,30,y-3,11,y+7);
                    Shape(gold,4,y,21,y-10,26,y-9,9,y+1);
                    Shape(shadow,11,y+4,30,y-6,30,y-2,11,y+8);
                    Disc(light,8,y+2,6);Disc(shadow,8,y+2,4);Disc(gold,8,y+2,3);
                }break;
            case 5:
                Shape(new Color32(128,133,143,255),1,21,6,10,17,5,26,9,31,22,20,28,7,27);
                Shape(new Color32(221,218,197,255),2,20,6,10,17,5,26,9,14,14);
                Shape(new Color32(173,180,185,255),2,20,14,14,20,27,7,26);
                Shape(new Color32(90,92,105,255),20,27,24,19,30,21);break;
            case 6:
                for(int j=-2;j<=2;j++){
                    int x=16+j*6,y=2+j*j;
                    Shape(j%2==0?light:gold,x-2,y+5,x,y,x+2,y+5,16+j,y+17,16-j*3,29,14-j*3,29,14+j,18);
                }
                Shape(shadow,9,18,22,15,23,19,10,22);Shape(mid,10,16,23,19,22,22,9,19);break;
            case 8: // hare
                Shape(light,12,14,5,7,5,1,9,2,16,13,17,4,21,1,21,7,19,13);
                Disc(gold,16,19,8);Disc(light,21,21,5);
                Disc(shadow,19,17,2);Disc(mid,26,21,1);break;
            case 9: // stag
                for(int side=-1;side<=1;side+=2){
                    int X(int a)=>16+side*a;
                    Shape(gold,X(3),15,X(12),9,X(13),3,X(10),8,X(8),9,X(8),2,X(6),8,X(6),11,X(3),12);
                    Shape(light,X(4),20,X(12),14,X(7),14,X(3),16);
                }
                Shape(light,10,15,16,12,22,15,19,26,16,29,13,26);
                Shape(mid,16,13,21,16,18,26,16,28);
                Disc(shadow,13,18,1);Disc(shadow,19,18,1);Disc(shadow,16,25,2);break;
            case 10: // bison
                Shape(light,8,17,2,12,2,5,5,10,10,12,22,12,27,10,30,5,30,12,24,17);
                Disc(gold,16,13,10);
                Shape(mid,6,13,10,22,16,30,22,22,26,13);
                Disc(light,16,21,5);Disc(shadow,10,15,2);Disc(shadow,22,15,2);
                Disc(shadow,14,21,1);Disc(shadow,18,21,1);break;
            case 11: // mammoth
                Disc(mid,9,15,6);Disc(mid,23,15,6);Disc(gold,16,12,9);
                Shape(gold,10,15,14,23,14,29,21,29,23,25,18,26,19,17,22,14);
                Shape(light,12,18,11,25,5,23,2,17,8,21,9,18);
                Shape(light,20,18,21,25,27,23,30,17,24,21,23,18);
                Disc(shadow,12,13,1);Disc(shadow,20,13,1);break;
            case 7:
                Shape(gold,3,7,8,2,13,6,19,6,24,2,29,7,24,13,24,19,30,26,25,30,19,26,13,26,7,30,2,26,8,19,8,13);
                Shape(mid,6,7,8,5,13,8,19,8,24,5,26,7,22,13,22,20,27,26,25,27,19,24,13,24,7,27,5,26,10,20,10,13);
                Shape(shadow,15,8,18,8,20,22,16,24);break;
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
    }
 }
}
