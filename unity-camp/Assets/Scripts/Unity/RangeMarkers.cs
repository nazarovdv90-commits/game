using UnityEngine;
using System.Collections.Generic;

namespace DalnyRubezh {
 public partial class GameHud {
    readonly Texture2D[] herdSymbols=new Texture2D[4];
    readonly List<Rect> markerRects=new List<Rect>();

    Rect MarkerRect(HerdArea h){
        var screen=c.ToScreen(c.Sim.Map.ToWorld(h.Center));
        if(!screen.HasValue)return Rect.zero;
        var g=ToGui(screen.Value);
        return new Rect(g.x-19,g.y-57,38,38);
    }

    void DrawRangeMarkers(){
        markerRects.Clear();
        HerdArea hovered=null;
        Rect anchor=Rect.zero;
        foreach(var h in c.Sim.Map.Herds){
            if(!h.Confirmed || h.Count<=0)continue;
            var r=MarkerRect(h);
            if(r.width==0 || r.x<0 || r.xMax>W || r.y<60 || r.yMax>H-6)continue;
            // Keep map markers clear of controls and separate nearby herds at low zoom.
            for(int step=0;step<5;step++){
                bool collides=false;
                foreach(var other in markerRects)if(other.Overlaps(r)){collides=true;break;}
                if(!collides)break;
                r.y-=40;
            }
            if(r.y<60)continue;
            bool behind=false;
            foreach(var ui in blocks)if(ui.Overlaps(r)){behind=true;break;}
            if(behind)continue;
            markerRects.Add(r);
            bool hot=r.Contains(mouseV),selected=c.View.SelectedRange==h;
            int kind=(int)h.Species;
            if(!herdSymbols[kind])herdSymbols[kind]=MakeBadge(8+kind);
            var old=GUI.color;
            GUI.color=hot||selected?new Color(1,.87f,.51f):new Color(.76f,.57f,.29f);
            GUI.DrawTexture(r,circle);
            GUI.color=selected?new Color(.28f,.17f,.07f):new Color(.085f,.083f,.064f,.98f);
            GUI.DrawTexture(new Rect(r.x+2,r.y+2,34,34),circle);
            GUI.color=old;
            GUI.DrawTexture(new Rect(r.x+4,r.y+4,30,30),herdSymbols[kind]);
            Diamond(r.center.x,r.yMax+2,4);
            if(c.Tool!=Tool.None && c.Tool!=Tool.Hunt)continue;
            Block(r);
            if(!hot)continue;
            hovered=h;anchor=r;
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0){
                ToggleRange(h);e.Use();
            }
        }
        if(hovered==null || hoverTask!=null || headerTip!=null || hoverRecipe!=null)return;
        var box=new Rect(anchor.xMax+8,Mathf.Clamp(anchor.center.y-46,62,H-104),210,92);
        if(box.xMax>W-6)box.x=anchor.x-218;
        Panel(box);
        float x=box.x+10;
        FitLabel(new Rect(x,box.y+6,190,22),Loc.Species(hovered.Species),title);
        int metres=Mathf.RoundToInt(c.Sim.Map.DistKm(c.Sim.Camp.Pos,hovered.Center)*1000);
        FitLabel(new Rect(x,box.y+29,190,19),hovered.RangeText()+"   ·   "+metres+" м",lbl);
        bool scarce=c.Sim.Book.version>=8 && hovered.Scarce;
        string state=hovered.Migrating?"Стадо в пути":c.Sim.Map.CutOff(hovered.Center)?"Путь затоплен":scarce?"Мало животных":"На месте";
        FitLabel(new Rect(x,box.y+49,190,18),state,scarce?warn:small);
        FitLabel(new Rect(x,box.y+69,190,18),c.View.SelectedRange==hovered?"Щелчок · скрыть границу":"Щелчок · показать границу",tiny);
    }
    internal void ToggleRange(HerdArea h){
        c.View.SelectedRange=c.View.SelectedRange==h?null:h;
    }
 }
}
