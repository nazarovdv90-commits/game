using UnityEngine;

namespace DalnyRubezh
{
    public partial class GameHud
    {
        internal enum Front { Home, Setup, Options, Exit, Saves, Replace }
        internal Front front;
        
        Texture2D shade;
        Font displayFont;
        GUIStyle heading, choice, highlight;

        internal void ResetFront()
        {
            front=Front.Home; fileError=""; bindError=""; scrollTasks=Vector2.zero; menu=Menu.None; miniT=0; binding=-1;
            
        }
        void FrontBack(Rect r)
        {
            if(Btn(new Rect(r.xMax-112,r.y+8,96,28),"Назад")) ResetFront();
        }

        void PrepareFront()
        {
            valley=Resources.Load<Texture2D>("Valley");
            shade=new Texture2D(256,1,TextureFormat.RGBA32,false);
            shade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<256;i++)
                shade.SetPixel(i,0,new Color(.035f,.045f,.04f,Mathf.Lerp(.91f,.025f,Mathf.SmoothStep(0,1,i/178f))));
            shade.Apply();
            displayFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Arial"},64);
            heading=Mk(66,Cream,FontStyle.Normal,TextAnchor.MiddleLeft);
            choice=Mk(26,Cream,FontStyle.Normal,TextAnchor.MiddleLeft);
            if(displayFont) heading.font=choice.font=displayFont;
            highlight=new GUIStyle(choice);
            highlight.normal.textColor=Ochre;
        }

        Texture2D diamondMask;
        void Diamond(float x,float y,float size)
        {
            // Keep the marker in the same scaled GUI space as the text and rules.
            if(!diamondMask){
                const int n=32;
                diamondMask=new Texture2D(n,n,TextureFormat.RGBA32,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
                };
                for(int j=0;j<n;j++)
                    for(int i=0;i<n;i++){
                        float distance=Mathf.Abs(i-15.5f)+Mathf.Abs(j-15.5f);
                        diamondMask.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(16.5f-distance)));
                    }
                diamondMask.Apply(true,true);
            }
            float radius=size*.70710678f;
            var old=GUI.color;
            GUI.color=Ochre;
            GUI.DrawTexture(new Rect(x-radius,y-radius,2*radius,2*radius),diamondMask);
            GUI.color=old;
        }

        bool FrontItem(float x,float y,string label,bool primary=false)
        {
            var r=new Rect(x-22,y,390,54);
            bool hot=r.Contains(mouseV);
            if(hot) Fill(r,new Color(.85f,.63f,.28f,.12f));
            Diamond(x,y+27,hot?10:primary?7:4);
            FitLabel(new Rect(x+(hot?34:25),y,330,54),label,hot||primary?highlight:choice);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        void DrawFront(Event e)
        {
            if(!shade) PrepareFront();
            if(binding<0 && e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape){
                if(front==Front.Home) front=Front.Exit; else if(front==Front.Saves)BackFromSaves(); else ResetFront();
                e.Use();
            }
            DrawValley();
            GUI.DrawTexture(new Rect(0,0,W,Screen.height/scale),shade);
            if(front==Front.Setup){ DrawSetup(); return; }
            if(front!=Front.Home) Fill(new Rect(0,0,W,H),new Color(0,0,0,.4f));
            if(front==Front.Saves){DrawSaves();return;}
            if(front==Front.Options){DrawSettings(); return;}
            if(front==Front.Replace){
                var r=Window(510,182,"Начать новую игру?");
                FitLabel(new Rect(r.x+20,r.y+50,470,52),"После начала новой партии несохранённые изменения в текущей стоянке будут потеряны.",lbl);
                if(Btn(new Rect(r.x+20,r.y+116,225,42),"Назад"))ResetFront();
                if(Btn(new Rect(r.x+265,r.y+116,225,42),"Выбрать карту",true,btn,Ochre))front=Front.Setup;
                return;
            }
            if(front==Front.Exit){
                var r=Window(420,140,"Выйти из игры?");
                if(Btn(new Rect(r.x+20,r.y+65,182,43),"Остаться")) ResetFront();
                if(Btn(new Rect(r.x+218,r.y+65,182,43),"Выйти")) Quit();
                return;
            }
            float x=HudInset+(W-2*HudInset)*.073f;
            FitLabel(new Rect(x-4,164,580,80),"WE WERE",heading);
            FitLabel(new Rect(x-4,235,580,80),"A TRIBE",heading);
            Fill(new Rect(x,342,424,1),Ochre); Diamond(x+212,342.5f,10);
            bool saved=c.Suspended!=null || LatestSlot()!=null;
            float y=389;
            if(saved){
                if(FrontItem(x+8,y,"Продолжить",true)){
                    var g=c.Suspended;
                    if(g!=null){ResetFront();c.StartGame(g.Setup,g);c.ShowToast("Стоянка на паузе. Пробел — продолжить.");}
                    else ResumeCamp(LatestSlot());
                    return;
                }
                y+=58;
            }
            if(FrontItem(x+8,y,"Новая игра",!saved)) front=c.Suspended==null?Front.Setup:Front.Replace;
            if(FrontItem(x+8,y+58,"Сохранить игру"))OpenSaves(true);
            if(FrontItem(x+8,y+116,"Загрузить игру"))OpenSaves(false);
            if(FrontItem(x+8,y+174,"Настройки")){ optionTab=0;front=Front.Options; }
            if(FrontItem(x+8,y+232,"Выход")) front=Front.Exit;
            FitLabel(new Rect(x,752,460,55),fileError,fileError.StartsWith("Игра сохранена")?good:warn);
            FitLabel(new Rect(x,834,380,25),"АЛЬФА    /    0.6.0b.12",small);
        }

        static readonly string[] guidance={
            "Разведайте окрестности стоянки.",
            "Отметьте зону сбора в «Ресурсах».",
            "Для опытов днём нужны камень и местная растопка.",
            "Поставьте укрытие через «Лагерь».",
            "Отправьте жителей на разведку или охоту."
        };
        static readonly string[] units={"Встречи","Сборы","Опыты","Часы работы","Вылазки"};

    }
}
