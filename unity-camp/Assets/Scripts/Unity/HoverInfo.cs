using UnityEngine;
namespace DalnyRubezh {
 public partial class GameHud {
    Recipe hoverRecipe;
    WorkTask hoverTask;
    Rect hintAnchor;
    readonly string[] priorities={"Пауза","Средний","Высокий"};
    readonly string[] states={"Ждёт","В пути","Работа","Пауза","Готово","Отмена"};

    float DrawTaskPanel(){
        const float row=29, width=342;
        float x=HudInset+12;
        float y=CompactHeader?106:66;
        int count=0;
        foreach(var t in c.Sim.Tasks)if(t.Active)count++;
        if(count==0){scrollTasks=Vector2.zero;return y-8;}
        float height=34+Mathf.Min(count,5)*row;
        var panel=new Rect(x,y,width,height);
        Panel(panel);Block(panel);
        FitLabel(new Rect(x+9,y+6,234,24),"Активные задачи",title);
        FitLabel(new Rect(panel.xMax-64,y+2,58,28),count==0?"Нет":count.ToString(),ctr);

        var view=new Rect(x+4,y+31,width-8,height-31);
        float w=view.width-(count>5?18:0);
        var prior=mouseV;
        scrollTasks=GUI.BeginScrollView(view,scrollTasks,new Rect(0,0,w,count*row));
        mouseV=prior-view.position+scrollTasks;
        float top=0;
        foreach(var t in c.Sim.Tasks.ToArray()){
            if(!t.Active)continue;
            bool hot=view.Contains(prior)&&new Rect(0,top,w,row).Contains(mouseV);
            if(hot){
                hoverTask=t;hintAnchor=new Rect(x,y+31+top-scrollTasks.y,width,row);
                Fill(new Rect(0,top,w,row),new Color(.44f,.34f,.18f,.52f));
            }
            Fill(new Rect(0,top,w,1),new Color(.55f,.5f,.4f,.35f));
            bool build=t.Kind==TaskKind.Build && t.Site!=null;
            string name=t.Name;
            if(build)name=t.Site.Kind==BuildingKind.Shelter?"Укрытие":"Костёр";
            else if(t.Kind==TaskKind.Scout)name="Разведка · "+Mathf.RoundToInt(c.Sim.Map.DistKm(c.Sim.Camp.Pos,t.Dest)*1000)+" м";
            else if(t.Kind==TaskKind.Gather && lbl.CalcSize(new GUIContent(name)).x>w-193)name="Сбор ресурсов";
            var style=Mk(13,Cream,FontStyle.Normal,TextAnchor.MiddleLeft);
            style.wordWrap=false;
            FitLabel(new Rect(5,top,w-191,row),name,style);
            style.normal.textColor=t.Status==TaskStatus.Paused?Red:t.Status==TaskStatus.Working?Green:Blue;
            style.alignment=TextAnchor.MiddleCenter;
            string state=t.Block==WorldMap.NoRoute?"Разлив":build?Mathf.RoundToInt(t.Site.Progress*100)+" %":states[(int)t.Status];
            FitLabel(new Rect(w-189,top,64,row),state,style);
            if(Btn(new Rect(w-123,top+3,47,23),"Цель",true,btnSm)){
                c.FocusOn(t.Focus);c.View.HasBeacon=true;c.View.BeaconCell=t.Focus;beaconT=6;
            }
            var control=new Rect(w-72,top+3,70,23);
            if(build){
                if(Btn(control,priorities[t.Priority],true,btnSm,t.Priority==2?Ochre:(Color?)null))
                    c.Sim.SetPriority(t,(t.Priority+1)%3);
            }else if(Btn(control,"Отмена",true,btnSm)) c.Sim.CancelTask(t);
            top+=row;
        }
        GUI.EndScrollView();mouseV=prior;
        return panel.yMax;
    }

    string RecipePurpose(Recipe recipe){
        switch(recipe.Id){
            case "shelter": return "Даёт ночлег четырём жителям.";
            case "campfire": return "Обогревает стоянку. Для поддержания огня нужны ветки.";
            case "waterskin": return "Кожаная ёмкость для переноски воды.";
            case "shell": return "Изготовление — 3 чел.-ч. Взрослые приносят с берега 2 порции воды. В лагере можно пить из запаса.";
            case "shaman": return "Отдельное укрытие для шамана общины.";
            case "knife": return "Позволяет снять шкуру с добычи после удачной охоты.";
            case "spear": return "Повышает шансы на успешную охоту.";
            case "axe": return "Ускоряет стройку и увеличивает добычу брёвен.";
            case "torch": return "Увеличивает обзор разведчика ночью. Расходуется при использовании.";
            default: return recipe.Desc??"";
        }
    }

    string TaskDetails(WorkTask t){
        string text=Loc.Status(t.Status);
        if(t.Kind==TaskKind.Gather){
            var n=c.Sim.StageCounts(t);
            text+="\nВ пути "+n[0]+"  ·  Сбор "+n[1]+"  ·  Перенос "+n[2]+"  ·  Доставка "+n[3]+"\nДоставлено — "+c.Sim.DeliveredSummary(t);
        }else if(t.Kind==TaskKind.Scout)
            text+="\nПуть туда и обратно ≈ "+(t.RoundTripMin/60).ToString("0.#")+" ч\nПровизия — "+t.ProvisionsNeed.ToString("0")+" порц.";
        else if(t.Site!=null)
            text+="\nТрудозатраты ≈ "+t.Site.LaborHours.ToString("0.#")+" чел.-ч\nПриоритет — "+priorities[t.Priority].ToLower()+". Нажмите на него для смены.";
        else if(t.Herd!=null)text+="\n"+t.Herd.RangeText()+"  ·  Охотников на месте "+t.Present.Count;
        if(!string.IsNullOrEmpty(t.Block))text+="\n"+t.Block;
        if(!string.IsNullOrEmpty(t.NextStep))text+="\n"+t.NextStep;
        else if(t.Status==TaskStatus.Waiting && t.Detour!=null)text+="\n"+t.Detour;
        return text;
    }

    void DrawHint(){
        var r=hoverRecipe;
        if(r==null && hoverTask==null)return;
        if(r==null){
            string name=hoverTask.Name,desc=TaskDetails(hoverTask);
            const float inner=266;
            float height=32+title.CalcHeight(new GUIContent(name),inner)+lbl.CalcHeight(new GUIContent(desc),inner);
            var hint=new Rect(hintAnchor.xMax+10,Mathf.Clamp(hintAnchor.y,8,H-height-100),292,height);
            Panel(hint);cy=hint.y+10;Txt(hint.x+13,inner,name,title);Txt(hint.x+13,inner,desc,lbl);
            return;
        }
        int tool=System.Array.IndexOf(GameSim.Craftables,r);
        var costs=c.Sim.Materials(r);
        string heading=c.Sim.RecipeName(r);
        string line=RecipePurpose(r);
        if(tool>=0)line+="\nЗапас "+c.Sim.Stock[tool]+"   ·   В очереди "+c.Sim.Queue.FindAll(n=>n==tool).Count;
        if(r==Recipe.Bowl)line+=$"\nВода в лагере — {c.Sim.StoredWater}/{c.Sim.WaterCapacity}";
        string note=!r.Buildable?"Недоступно":r.NeedFire&&!c.Sim.FireMastered?"Нужно освоить огонь":"";
        const float w=224;
        float h=24+title.CalcHeight(new GUIContent(heading),w)+small.CalcHeight(new GUIContent(line),w)+costs.Count*18+(note==""?0:19);
        var box=new Rect(hintAnchor.center.x-w/2-10,hintAnchor.y-h-6,w+20,h);
        Panel(box);cy=box.y+7;float x=box.x+10;
        Txt(x,w,heading,title);Txt(x,w,line,small);
        foreach(var it in costs){
            float have=c.Sim.Camp.Get(it.Item);
            FitLabel(new Rect(x,cy,w-65,18),c.Sim.MaterialName(it.Item),small);
            FitLabel(new Rect(x+w-62,cy,62,18),have.ToString("0.#")+" / "+it.Qty,have+.001f>=it.Qty?good:warn);
            cy+=18;
        }
        if(note!="")Txt(x,w,note,warn);
    }
 }
}
