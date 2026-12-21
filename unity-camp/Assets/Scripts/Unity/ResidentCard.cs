using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    int residentTab;
    readonly string[] crafts={"Сбор","Стройка","Разведка","Охота","Ремёсла"};
    void BrowseResident(Settler current,int sign){
        var list=c.Sim.Settlers;
        int n=list.IndexOf(current);
        for(int i=1;i<=list.Count;i++){
            var next=list[(n+sign*i+list.Count)%list.Count];
            if(!next.Alive)continue;
            c.SelSettler=next;c.FocusOn(c.View.VisibleCell(next));break;
        }
    }
    void Meter(float x,float y,float width,float value,Color color){
        Fill(new Rect(x,y,width,6),new Color(.27f,.26f,.22f));
        Fill(new Rect(x,y,width*Mathf.Clamp01(value),6),color);
    }
    void ResidentCard(Settler person){
        float x=HudInset+26,y=H-376,w=336;
        var box=new Rect(x-14,y-12,w+28,370);
        Panel(box);Block(box);Fill(new Rect(box.x,box.y,box.width,3),Ochre);
        var g=c.Sim;
        int age=g.AgeYears(person);
        FitLabel(new Rect(x,y,222,34),person.Nick,Mk(22,Ochre,FontStyle.Bold));
        FitLabel(new Rect(x,y+30,w,24),(person.Sex==Sex.Female?(g.IsChild(person)?"Девочка":"Женщина"):(g.IsChild(person)?"Мальчик":"Мужчина"))+"   ·   "+age+" "+YearWord(age)+(age<GameConfig.LightWorkAge?"   ·   Без работы":age<GameConfig.WorkAge?"   ·   Лёгкий труд":""),lbl);
        if(Btn(new Rect(x+226,y+1,32,28),"‹"))BrowseResident(person,-1);
        if(Btn(new Rect(x+263,y+1,32,28),"›"))BrowseResident(person,1);
        if(Btn(new Rect(x+301,y+1,34,28),"×"))c.SelSettler=null;
        FitLabel(new Rect(x,y+56,w,43),person.Activity??"Отдых",bold);
        residentTab=Grid(new Rect(x,y+99,w,32),residentTab,new[]{"Состояние","Навыки","История"},3);
        float top=y+143;
        if(residentTab==0){
            void Row(int index,string name,string text,bool danger){
                FitLabel(new Rect(x,top+index*25,102,24),name,small);
                FitLabel(new Rect(x+110,top+index*25,226,24),text,danger?warn:lbl);
            }
            Row(0,"Питание",person.MealsMissed>0?"Голод":"В норме",person.MealsMissed>0);
            Row(1,"Вода",person.HalfMissed>0?"Жажда":"В норме",person.HalfMissed>0);
            Row(2,"Здоровье",g.IsInjured(person)?"Восстановление":g.PregMonth(person)>0?"Беременность · "+g.PregMonth(person)+" мес.":g.PostDays(person)>=0?"После родов · день "+(g.PostDays(person)+1):"В норме",g.IsInjured(person));
            FitLabel(new Rect(x,top+77,110,24),"Стресс   "+person.Stress.ToString("0.#"),small);
            Meter(x+112,top+85,218,person.Stress/GameConfig.StressCritical,person.Stress>=6?Red:person.Stress>=3?Ochre:Green);
            string cargo=(person.CarryFood>0?person.CarryFood.ToString("0.#")+" порц.  ":"")+CarryText(person);
            FitLabel(new Rect(x,top+106,w,55),person.Blocker??(person.Carrying?"Несёт   "+cargo:person.Housed?"Есть место в укрытии":"Место в укрытии не занято"),person.Blocker!=null?warn:small);
        }else if(residentTab==1){
            FitLabel(new Rect(x,top,104,21),"Занятие",small);
            FitLabel(new Rect(x+110,top,108,21),"Опыт",small);
            FitLabel(new Rect(x+230,top,106,21),"Склонность",small);
            for(int j=0;j<5;j++){
                float row=top+24+j*26;
                FitLabel(new Rect(x,row,105,24),crafts[j],lbl);
                Meter(x+110,row+9,101,person.Skill[j],Ochre);
                FitLabel(new Rect(x+230,row,106,23),person.Incl[j]>=.6f?"Высокая":person.Incl[j]<.25f?"Низкая":"Средняя",person.Incl[j]>=.6f?good:small);
            }
        }else{
            cy=top;
            if(person.History.Count==0)Txt(x,w,"Записей пока нет",small);
            for(int j=person.History.Count-1;j>=0;j--){
                string entry=person.History[j];
                if(cy+small.CalcHeight(new GUIContent(entry),w)>top+160)break;
                Txt(x,w,entry,small);cy+=6;
            }
        }
        if(Btn(new Rect(x,y+309,w,36),"Показать на карте",true,btn,Ochre))c.FocusOn(c.View.VisibleCell(person));
    }
 }
}
