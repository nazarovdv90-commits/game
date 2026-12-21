using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    bool inkShadow,pausedBeforeTree;

    internal void ToggleTree(){
        if(c.Overlay==Overlay.Skills){c.Overlay=Overlay.None;c.Paused=pausedBeforeTree;return;}
        pausedBeforeTree=c.Paused;c.Paused=true;c.Overlay=Overlay.Skills;
        c.Held.Clear(); c.Painting=false; menu=Menu.None;
    }
    void DrawGoals(){
        var sim=c.Sim;
        var button=new Rect(HudInset+12,CompactHeader?66:12,158,32);
        Block(button);
        if(Btn(button,"Навыки общины",sim.Result==Outcome.Playing,btn,Ochre))ToggleTree();
        cy=DrawTaskPanel()+12; inkShadow=true;
        bool heading=false;
        foreach(var o in sim.GetObjectives()){
            if(o.Done)continue;
            if(!heading){Txt(HudInset+18,338,"ЦЕЛИ ЭТАПА",title);heading=true;}
            cy+=3;
            float top=cy;
            Diamond(HudInset+23,top+10,4);
            Txt(HudInset+36,308,o.Title,bold);
            if(c.SelSettler==null && new Rect(HudInset+14,top,330,cy-top).Contains(mouseV)){
                headerAnchor=new Rect(HudInset+14,top,330,cy-top);
                headerTitle="Цель этапа";
                headerTip=o.Detail;
            }
        }
        cy+=7;
        if(!sim.SettlingEnded)Txt(HudInset+18,338,"Становление   ·   "+sim.SettledStreak+" / "+GameConfig.SettledDaysNeeded+" дн. подряд",small);
        inkShadow=false;

    }
    void DrawTree(){
        var r=Window(1060,590,"Навыки общины");
        if(Btn(new Rect(r.xMax-140,r.y+10,124,32),"Закрыть   ·   Esc",true,btnSm))ToggleTree();
        var sim=c.Sim;
        int mastered=0;
        foreach(var sk in sim.Skills.Values)if(sk.State==SkillState.Mastered)mastered++;
        bool ready=sim.Skills[SkillId.Observation].State==SkillState.Mastered;
        FitLabel(new Rect(r.x+20,r.y+47,320,26),"Освоено    "+mastered+" / 5",bold);
        float mid=r.center.x,bar=r.y+256;
        Color line=ready?Ochre:new Color(.46f,.43f,.34f);
        Fill(new Rect(mid-1,bar-44,2,44),line);
        Fill(new Rect(mid-381,bar,762,2),line);
        Diamond(mid,bar+1,9);
        SkillCard(0,new Rect(mid-182,r.y+56,364,158),false);
        for(int i=1;i<=4;i++){
            float center=mid+(i-2.5f)*254;
            Fill(new Rect(center-1,bar,2,40),line);
            SkillCard(i,new Rect(center-120,bar+40,240,217),!ready);
        }
        FitLabel(new Rect(r.x+24,r.yMax-62,r.width-48,40),ready?"Жители развивают навыки за работой в разные дни.":"Наблюдение за природой открывает все четыре направления.",ctr);
    }
    void SkillCard(int i,Rect r,bool locked){
        var sim=c.Sim;
        var sk=sim.Skills[(SkillId)i];
        bool done=sk.State==SkillState.Mastered;
        Color accent=done?Green:locked?Dim:Ochre;
        Fill(r,Color.Lerp(new Color(.2f,.21f,.17f),accent,locked?.2f:.7f));
        Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),done?new Color(.12f,.18f,.12f):new Color(.14f,.14f,.115f));
        Fill(new Rect(r.x,r.y,r.width,3),accent);
        float x=r.x+13,y=r.y+8,w=r.width-26;
        int a=i==0?sim.TotalContacts:sk.Actions,b=i==0?sim.TypesSeen.Count:sk.Days.Count;
        FitLabel(new Rect(x,y,w,26),locked?"ЗАКРЫТО":done?"ОСВОЕНО":a>0?"ИЗУЧАЕТСЯ":"ДОСТУПНО",Mk(11,accent,FontStyle.Bold,TextAnchor.MiddleCenter));
        y+=24;
        FitLabel(new Rect(x,y,w,i==0?28:51),sk.Name,Mk(16,locked?Dim:Cream,FontStyle.Bold,TextAnchor.MiddleCenter));
        y+=i==0?33:61;
        FitLabel(new Rect(x,y,w,24),units[i]+"   "+Mathf.Min(a,3)+"/3        "+(i==0?"Виды объектов":"Дни")+"   "+Mathf.Min(b,2)+"/2",ctr);
        y+=30;
        for(int j=0;j<5;j++)Fill(new Rect(x+j*(w+4)/5,y,(w-16)/5,5),(!locked&&(j<3?j<a:j-3<b))?accent:new Color(.32f,.32f,.26f));
        FitLabel(new Rect(x,y+12,w,i==0?35:63),done?(i==2?"Костёр доступен в лагере":"Условия выполнены"):guidance[i],Mk(13,locked?Dim:Cream,FontStyle.Normal,TextAnchor.MiddleCenter));
    }
 }
}
