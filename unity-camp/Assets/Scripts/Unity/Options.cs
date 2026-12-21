using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    internal int optionTab;
    int binding=-1;
    string bindError="";
    readonly KeyCode[] defaults={KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.Q,KeyCode.E,
        KeyCode.M,KeyCode.K,KeyCode.Home,KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4};
    readonly string[] actions={"Вперёд","Назад","Влево","Вправо","Поворот влево","Поворот вправо",
        "Атлас","Древо навыков","К стоянке","Скорость ×1","Скорость ×2","Скорость ×4","Скорость ×8"};
    KeyCode[] keys;
    float master;
    int frameMode;
    static readonly int[] windowHeights={720,900,1080,1440};
    static Vector2Int DesktopSize(){
        var display=Screen.mainWindowDisplayInfo;
        return display.width>0 && display.height>0
            ? new Vector2Int(display.width,display.height)
            : new Vector2Int(Display.main.systemWidth,Display.main.systemHeight);
    }
    static void FitDesktop(Vector2Int desktop){
        Screen.SetResolution(desktop.x,desktop.y,FullScreenMode.FullScreenWindow);
    }
    static Vector2Int WindowSize(Vector2Int desktop,int targetHeight){
        float aspect=(float)desktop.x/desktop.y;
        int height=Mathf.Min(targetHeight,Mathf.FloorToInt(desktop.y*.88f));
        return new Vector2Int(Mathf.RoundToInt(height*aspect),height);
    }
    void Start(){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Explicit launch arguments and the player's saved display choice take precedence.
        var desktop=DesktopSize();
        if(desktop.x>2*desktop.y && !PlayerPrefs.HasKey("wideDisplayInitialized") &&
           !System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a.StartsWith("-screen-") || a=="-popupwindow")){
            FitDesktop(desktop);
            PlayerPrefs.SetInt("wideDisplayInitialized",1);
        }
#endif
        keys=(KeyCode[])defaults.Clone();
        for(int i=0;i<keys.Length;i++) keys[i]=(KeyCode)PlayerPrefs.GetInt("command"+i,(int)defaults[i]);
        ValleySound.Quiet=PlayerPrefs.GetInt("quiet",0)!=0;
        ValleySound.Music=PlayerPrefs.GetFloat("music",.72f);
        master=PlayerPrefs.GetFloat("overall",1);
        ValleySound.Wind=PlayerPrefs.GetFloat("wind",1);
        ValleySound.Birds=PlayerPrefs.GetFloat("birds",1);
        AudioListener.volume=master;
        frameMode=PlayerPrefs.GetInt("frames",0);
        ApplyFrames();
    }
    void ApplyFrames(){
        QualitySettings.vSyncCount=frameMode==0?1:0;
        Application.targetFrameRate=new[]{-1,30,60,120,-1}[frameMode];
    }
    KeyCode GameKey(KeyCode physical){
        int i=System.Array.IndexOf(keys,physical);
        if(i>=0)return defaults[i];
        return System.Array.IndexOf(defaults,physical)>=0?KeyCode.None:physical;
    }
    string KeyLabel(int i){
        var k=keys[i];
        return k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9?((int)k-(int)KeyCode.Alpha0).ToString():k.ToString();
    }
    void CaptureKey(Event e){
        if(binding<0 || e.type!=EventType.KeyDown)return;
        var k=e.keyCode; e.Use();
        if(k==KeyCode.Escape){ binding=-1; bindError=""; return; }
        if(!(k>=KeyCode.A && k<=KeyCode.Z || k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9 || k==KeyCode.Home || k>=KeyCode.F1 && k<=KeyCode.F12)){
            bindError="Доступны A–Z, 0–9, Home и F1–F12";return;
        }
        int other=System.Array.IndexOf(keys,k);
        if(other>=0 && other!=binding){bindError="Уже назначено  ·  "+actions[other];return;}
        keys[binding]=k;
        PlayerPrefs.SetInt("command"+binding,(int)k);
        binding=-1; bindError="";
    }
    void Command(float x,float y,string name,string value,int i=-1){
        Fill(new Rect(x,y+33,382,1),new Color(.83f,.72f,.48f,.16f));
        FitLabel(new Rect(x,y+6,234,26),name,lbl);
        if(i<0) FitLabel(new Rect(x+231,y,150,32),value,ctr);
        else if(Btn(new Rect(x+232,y+2,149,28),binding==i?"Нажмите клавишу":value,true,btnSm,binding==i?Ochre:(Color?)null)){
            binding=i;bindError="";
        }
    }
    void Controls(float x,float y){
        CaptureKey(Event.current);
        FitLabel(new Rect(x,y,380,30),"КАМЕРА",title);
        for(int i=0;i<6;i++)Command(x,y+32+i*36,actions[i],KeyLabel(i),i);
        Command(x,y+248,"Перемещение","Стрелки");
        Command(x,y+284,"Приближение","Колесо мыши");
        Command(x,y+320,"Вращение и наклон","Зажать ПКМ");
        Command(x,y+356,"Сдвиг","Зажать СКМ");
        x+=430;
        FitLabel(new Rect(x,y,380,30),"ОБЩИНА И ВРЕМЯ",title);
        for(int i=6;i<13;i++) Command(x,y+32+(i-6)*36,actions[i],KeyLabel(i),i);
        Command(x,y+284,"Пауза / смена скорости","Пробел / Tab");
        Command(x,y+320,"Подтвердить зону","Enter");
        Command(x,y+356,"Меню / отмена","Esc");
        FitLabel(new Rect(x-430,y+411,580,30),bindError!=""?bindError:binding<0?"Выберите клавишу для замены":"Esc   /   Отменить назначение",bindError!=""?warn:small);
        if(Btn(new Rect(x+158,y+399,224,34),"Сбросить клавиши")){
            binding=-1; bindError="";
            for(int i=0;i<keys.Length;i++){keys[i]=defaults[i];PlayerPrefs.DeleteKey("command"+i);}
        }
    }
    float Volume(float x,float y,string name,float value,string id){
        FitLabel(new Rect(x,y,275,32),name,bold);
        var track=new Rect(x+288,y,356,28);
        int control=GUIUtility.GetControlID(FocusType.Passive,track);
        var e=Event.current;
        bool hover=new Rect(track.x-12,y,track.width+24,28).Contains(mouseV);
        if(e.type==EventType.MouseDown && e.button==0 && hover)GUIUtility.hotControl=control;
        bool held=GUIUtility.hotControl==control;
        float result=value;
        if(held && (e.type==EventType.MouseDrag || e.type==EventType.MouseDown || e.type==EventType.MouseUp)){
            result=Mathf.InverseLerp(track.x,track.xMax,mouseV.x);
            if(e.type==EventType.MouseUp)GUIUtility.hotControl=0;
            e.Use();
        }
        float center=track.center.y, handle=Mathf.Lerp(track.x,track.xMax,result);
        Fill(new Rect(track.x,center-3,track.width,6),new Color(.38f,.37f,.32f));
        Fill(new Rect(track.x,center-3,handle-track.x,6),Ochre);
        var old=GUI.color;
        GUI.color=Color.black; GUI.DrawTexture(new Rect(handle-12,center-12,24,24),circle);
        GUI.color=hover||held?Color.white:Cream; GUI.DrawTexture(new Rect(handle-10,center-10,20,20),circle);
        GUI.color=held?Ochre:new Color(.55f,.34f,.09f); GUI.DrawTexture(new Rect(handle-5,center-5,10,10),circle);
        GUI.color=old;
        FitLabel(new Rect(x+656,y-2,90,32),Mathf.RoundToInt(result*100)+" %",ctr);
        if(result!=value)PlayerPrefs.SetFloat(id,result);
        return result;
    }
    void DrawSettings(){
        var r=Window(880,602,"Настройки");
        if(c.InMenu)FrontBack(r);else CloseButton(r,Overlay.Pause);
        if(c.InMenu?front!=Front.Options:c.Overlay!=Overlay.Settings){binding=-1;bindError="";PlayerPrefs.Save();return;}
        float x=r.x+34,y=r.y+59;
        int next=Grid(new Rect(x,y,812,42),optionTab,c.InMenu?new[]{"Видео","Звук","Управление"}:new[]{"Видео","Звук","Управление","Игра"},c.InMenu?3:4);
        if(next!=optionTab){binding=-1;bindError="";optionTab=next;}
        y+=66;
        if(optionTab==2){Controls(x,y);return;}
        if(optionTab==3 && !c.InMenu){
            FitLabel(new Rect(x,y+10,320,30),"Порча пищи",bold);
            if(Btn(new Rect(x+340,y,320,40),c.Sim.SpoilageEnabled?"Включена":"Выключена"))c.Sim.ChangeSpoilage(!c.Sim.SpoilageEnabled);
            return;
        }
        if(optionTab==1){
            FitLabel(new Rect(x,y,400,30),"АУДИО",title);
            master=Volume(x,y+62,"Общая громкость",master,"overall"); AudioListener.volume=master;
            FitLabel(new Rect(x,y+128,400,30),"МУЗЫКА И ПРИРОДА",title);
            ValleySound.Music=Volume(x,y+178,"Музыка меню",ValleySound.Music,"music");
            ValleySound.Wind=Volume(x,y+230,"Ветер",ValleySound.Wind,"wind");
            ValleySound.Birds=Volume(x,y+282,"Пение птиц",ValleySound.Birds,"birds");
            if(Btn(new Rect(x,y+350,280,42),ValleySound.Quiet?"Включить звук":"Отключить звук")){
                ValleySound.Quiet=!ValleySound.Quiet;
                PlayerPrefs.SetInt("quiet",ValleySound.Quiet?1:0);
            }
            return;
        }
        FitLabel(new Rect(x,y,400,30),"ЭКРАН",title);
        FitLabel(new Rect(x,y+64,270,30),"Режим экрана",bold);
        var desktop=DesktopSize();
        int current=Screen.fullScreen?1:0;
        int mode=Grid(new Rect(x+270,y+54,542,42),current,new[]{"Оконный","Во весь экран"},2);
        if(mode!=current){
            if(mode==1)FitDesktop(desktop);
            else{
                var size=WindowSize(desktop,900);
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
            }
        }
        FitLabel(new Rect(x,y+119,266,42),"Разрешение   ·   "+Screen.width+" × "+Screen.height,bold);
        if(Btn(new Rect(x+270,y+119,542,42),$"По размеру монитора   ·   {desktop.x} × {desktop.y}",true,btn,
               Screen.fullScreen && Screen.width==desktop.x && Screen.height==desktop.y?Ochre:(Color?)null))
            FitDesktop(desktop);
        if(!Screen.fullScreen){
            int last=0,index=0;
            foreach(int height in windowHeights){
                var size=WindowSize(desktop,height);
                if(last==size.y)break;
                last=size.y;
                if(Btn(new Rect(x+270+index++*136,y+168,132,34),$"{size.x} × {size.y}",true,btnSm,
                    Screen.width==size.x && Screen.height==size.y?Ochre:(Color?)null))
                    Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
            }
            FitLabel(new Rect(x,y+168,266,34),"Размер окна",lbl);
        }
        FitLabel(new Rect(x,y+215,440,30),"ПРОИЗВОДИТЕЛЬНОСТЬ",title);
        FitLabel(new Rect(x,y+278,255,36),"Частота кадров",bold);
        int cap=Grid(new Rect(x+270,y+268,542,42),frameMode,new[]{"V-Sync","30","60","120","Без лимита"},5);
        if(cap!=frameMode){frameMode=cap; PlayerPrefs.SetInt("frames",cap);ApplyFrames();}
    }
 }
}
