using UnityEngine;
using System.Collections.Generic;

namespace DalnyRubezh {
 public partial class WorldView {
    sealed class Beast {
        public Transform body;
        public Skin skin;
#if UNITY_EDITOR
        public Transform head,tail;
        public readonly Transform[] ears=new Transform[2];
        public readonly Quaternion[] earRest=new Quaternion[2];
        public readonly Transform[] legs=new Transform[4];
#endif
        public Vector2 home,anchor;
        public float range,phase,pace;
    }
    readonly Dictionary<int,Beast> animals=new Dictionary<int,Beast>();
    static Color Coat(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static Transform Oval(Transform parent,Color c,float x,float y,float z,float w,float h,float l){
        return Piece(parent,PrimitiveType.Sphere,c,new Vector3(x,y,z),new Vector3(w,h,l),.03f);
    }
    static void Bone(Transform parent,Color c,Vector3 start,Vector3 end,float radius){
        Vector3 v=end-start;
        var bone=Piece(parent,PrimitiveType.Cylinder,c,(start+end)*.5f,new Vector3(radius,v.magnitude*.5f,radius),.03f);
        bone.localRotation=Quaternion.FromToRotation(Vector3.up,v);
    }
    static readonly string[] animalModels={"Hare","Stag","Bison","Mammoth","Smilodon","Wolf"};
    Beast MakeBeast(int kind,int index,Vector2 centre,bool original=false){
        var beast=new Beast();
        Transform t=new GameObject(kind==5?"Волк":kind==4?"Смилодон":Loc.Species((Species)kind)).transform;
        beast.body=t;t.SetParent(root,false);
        if(!original){
            bool doe=kind==1 && index%2!=0;
            beast.skin=Dress(t,doe?"Doe":animalModels[kind]);
            float size=beast.skin.data.scale*(.93f+.04f*(index%4))/(doe?.97f:.93f);
            t.localScale=Vector3.one*size;
            Oval(t,Coat("473828"),0,.015f,0,kind==0?.64f:.66f,.024f,1.34f);
        }
#if UNITY_EDITOR
        else{
        bool hare=kind==0,deer=kind==1,bison=kind==2,mammoth=kind==3,cat=kind==4,wolf=kind==5;
        var fur=Coat(new[]{"A28260","AF6937","704329","513427","C48A46","83888D"}[kind]);
        var dark=Coat("34231D");var ivory=Coat("FFE5AF");
        float size=(hare?.47f:deer?1.32f:bison?1.85f:mammoth?2.65f:1.24f)*(.93f+.04f*(index%4));
        t.localScale=Vector3.one*size;
        float hip=hare?.38f:deer?.84f:.68f;
        Oval(t,fur,0,hip,0,hare?.69f:wolf?.54f:deer?.55f:.86f,hare?.67f:wolf?.61f:deer?.63f:.88f,1.52f);
        if(mammoth||bison)Oval(t,bison?dark:fur,0,hip+.15f,.31f,1,1.05f,1.1f);
        if(deer||hare)Oval(t,ivory,0,hip+.07f,-.69f,.22f,.19f,.24f);
        if(wolf){
            Oval(t,Coat("4C5560"),0,hip+.2f,-.04f,.47f,.28f,1.21f);
            Oval(t,fur,0,hip-.16f,-.92f,.23f,.26f,.88f).localRotation=Quaternion.Euler(-31,0,0);
            Oval(t,ivory,0,hip,.54f,.48f,.65f,.47f);
        }
        if(cat)Bone(t,fur,new Vector3(0,hip,-.6f),new Vector3(0,hip-.18f,-1),.07f);
        if(mammoth || bison){
            beast.tail=Joint(t,"Tail",new Vector3(0,hip+.11f,-.69f));
            var tip=new Vector3(0,-.55f,-.14f);
            Bone(beast.tail,fur,Vector3.zero,tip,.05f);
            Oval(beast.tail,dark,0,tip.y,tip.z,.12f,.18f,.12f);
        }
        float neck=deer?.57f:hare?.32f:bison?-.05f:.19f;
        Bone(t,fur,new Vector3(0,hip,.37f),new Vector3(0,hip+neck,.78f),deer?.32f:.43f);
        var head=beast.head=Joint(t,"Head",new Vector3(0,hip+neck,.82f));
        Oval(head,bison?dark:fur,0,0,0,deer?.34f:.57f,deer?.38f:.56f,.58f);
        Oval(head,cat||wolf?ivory:fur,0,-.08f,wolf?.34f:.23f,deer?.23f:.38f,.24f,wolf?.49f:.33f);
        Oval(head,dark,0,-.06f,wolf?.56f:.38f,.16f,.1f,.09f);
        for(int s=-1;s<=1;s+=2){
            Oval(head,dark,s*(deer?.138f:.22f),.055f,.16f,.062f,.066f,.066f);
            var ear=Oval(head,fur,s*(mammoth?.32f:.15f),mammoth?.02f:hare?.42f:.23f,-.06f,mammoth?.29f:.13f,hare?.68f:mammoth?.51f:wolf?.39f:.21f,.13f);
            ear.localRotation=Quaternion.Euler(hare?-25:0,0,-20*s);
            int side=s<0?0:1;
            beast.ears[side]=ear;
            beast.earRest[side]=ear.localRotation;
            if(deer && index%2==0){
                Vector3 p=new Vector3(s*.09f,.12f,0);
                for(int j=0;j<3;j++){
                    var q=p+new Vector3(s*.106f,.17f,-.083f);
                    Bone(head,ivory,p,q,.052f-.009f*j);
                    Bone(head,ivory,q,q+new Vector3(s*.014f,.14f,.12f),.03f);
                    p=q;
                }
            }
            if(bison){
                var tip=new Vector3(.42f*s,.12f,.02f);
                Bone(head,ivory,new Vector3(s*.21f,.08f,0),tip,.1f);
                Bone(head,ivory,tip,tip+new Vector3(.02f*s,.18f,0),.06f);
            }
            if(cat)Bone(head,ivory,new Vector3(s*.105f,-.08f,.31f),new Vector3(s*.09f,-.34f,.32f),.051f);
            if(mammoth){
                Vector3 start=new Vector3(.14f*s,-.15f,.18f);
                for(int j=1;j<=7;j++){
                    float a=j*.34f;
                    Vector3 q=new Vector3(s*(.14f+.16f*Mathf.Sin(a)),-.15f-.25f*Mathf.Sin(a),.18f+.36f*a);
                    Bone(head,ivory,start,q,.112f-.012f*j);start=q;
                }
            }
        }
        if(mammoth){
            var end=new Vector3(0,-.05f,.24f);
            for(int j=1;j<=7;j++){
                var q=new Vector3(0,-.05f-j*.096f,.26f+.17f*Mathf.Sin(j*.67f));
                Bone(head,fur,end,q,.24f-.02f*j);end=q;
            }
        }
        for(int i=0;i<4;i++){
            float legWidth=mammoth?.245f:hare?.19f:bison?.165f:.094f;
            var leg=beast.legs[i]=Joint(t,"Leg",new Vector3((i%2==0?-1:1)*(deer?.14f:.235f),hip-.08f,(i<2?-.43f:.44f)));
            float len=hip-.08f;
            float muscle=legWidth*(deer?2.16f:1.55f);
            Oval(leg,fur,0,-len*.14f,i<2?-.028f:.02f,muscle,len*.74f,muscle*1.35f);
            Bone(leg,fur,Vector3.zero,new Vector3(0,-len+.065f,0),legWidth);
            Oval(leg,dark,0,-len+.055f,.045f,legWidth*1.1f,.115f,legWidth+.11f);
        }
        }
#endif
        bool small=kind==0;
        beast.anchor=centre;beast.home=centre;
        beast.phase=index*2.39996f;
        beast.pace=small?.42f:kind==3?.11f:.19f;
        // A grazing loop stays on reachable ground within the discovered herd area.
        for(int j=0;j<24;j++){
            float a=beast.phase+j*.68f;
            var p=centre+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(index==0&&j==0?0:1.2f+.39f*index+j*.14f);
            int x=(int)p.x,y=(int)p.y;
            bool clear=true;
            for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++)
                if(!map.Passable(x+u,y+v)||!map.Reach[(y+v)*map.N+x+u])clear=false;
            if(!clear)continue;
            beast.home=p;beast.range=.57f;break;
        }
        return beast;
    }

    void ShowAnimal(int key,int kind,int index,Vector2 centre,bool known,HerdArea herd=null,PredatorPack pack=null){
        if((map.ToWorld(centre)-cam.transform.position).sqrMagnitude>360*360)known=false;
        if(!animals.TryGetValue(key,out var b)){
            if(!known)return;
            animals[key]=b=MakeBeast(kind,index,pack==null?centre:pack.Den);
        }
        float clock=(sim.Book.ticks+GetComponent<GameController>().FrameFraction)*.25f;
        float time=clock+b.phase*3;
        float cycle=Mathf.Repeat(time,12);
        float travel=Mathf.Floor(time/12)*7+Mathf.Min(cycle,7);
        float angle=b.phase+travel*b.pace;
        var dir=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
        float blend=herd==null?0:herd.TravelBlend(index);
        float advance=0;
        if(herd!=null && herd.Migrating && blend>0)
            advance=herd.Speed*GetComponent<GameController>().FrameFraction*.25f;
        var track=herd==null?centre:herd.Track(index,advance);
        var pos=track+((b.home-b.anchor)+dir*b.range)*(1-blend);
        if(blend>0 && index>0){
            // Spread out on open ground, close ranks through a ford.
            var forward=(herd.Track(index,3)-herd.Track(index,-3)).normalized;
            var side=new Vector2(-forward.y,forward.x);
            float offset=2.1f*Mathf.Sin(b.phase)+.45f*Mathf.Sin(clock*.065f+b.phase);
            float width=1;
            for(int j=-4;j<=4;j++){
                var test=herd.Track(index,j);
                if(map.Relief[map.Cell(test)]==Landform.Ford || !Dry(test,2.7f))
                    width=Mathf.Min(width,Mathf.Abs(j)/4f);
            }
            pos+=side*(blend*offset*width);
        }
        float offsetTime=0;
        if(pack!=null && pack.Stage!=RaidStage.Den){
            float deltaTime=GetComponent<GameController>().FrameFraction*.25f;
            offsetTime=pack.Stage==RaidStage.Retreating?-1.45f*deltaTime:
                pack.Stage==RaidStage.Approaching?(pack.Wolves?1.15f:1)*deltaTime:0;
            track=pos=pack.Point(index,offsetTime);
            var heading=(pack.Point(index,.6f)-pack.Point(index,-.6f)).normalized;
            if(index>0 && Dry(pos,1.1f))pos+=new Vector2(-heading.y,heading.x)*(.75f*Mathf.Sin(b.phase));
        }
        if(!map.Passable((int)pos.x,(int)pos.y))pos=track;
        bool visible=known&&map.Passable((int)pos.x,(int)pos.y)&&map.IsExplored(pos)&&(map.ToWorld(pos)-cam.transform.position).sqrMagnitude<320*320;
        if(b.body.gameObject.activeSelf!=visible)b.body.gameObject.SetActive(visible);
        if(!visible)return;
        float gait=travel*(kind==0?1.54f:kind==3?.35f:.66f)+b.phase;
        float motion=Mathf.Clamp01(Mathf.Min(cycle,7-cycle)*3);
        Vector3 facing=new Vector3(dir.y,0,-dir.x);
        if(herd!=null && herd.Migrating){
            Vector2 delta=herd.Track(index,.48f)-herd.Track(index,-.48f);
            if(delta.sqrMagnitude>.00001f){
                facing=Vector3.Slerp(facing,new Vector3(delta.x,0,delta.y).normalized,blend);
                motion=Mathf.Max(motion,blend);
                if(blend>.05f)gait=clock*(kind==3?.49f:.92f)+b.phase;
            }
        }
        if(pack!=null && pack.Stage!=RaidStage.Den){
            var delta=pack.Point(index,offsetTime+.5f)-pack.Point(index,offsetTime-.5f);
            if(pack.Stage==RaidStage.Retreating)delta=-delta;
            if(delta.sqrMagnitude>.00001f)facing=new Vector3(delta.x,0,delta.y);
            motion=pack.Stage==RaidStage.Threatening?0:1;
            gait=clock*1.52f+b.phase;
        }
        bool raid=pack!=null && pack.Stage!=RaidStage.Den;
        bool atStock=raid && pack.Stage==RaidStage.Threatening;
        if(atStock){
            var toFood=sim.Camp.Pos-pos;
            if(toFood.sqrMagnitude>.001f)facing=new Vector3(toFood.x,0,toFood.y);
        }
        b.body.SetPositionAndRotation(map.ToWorld(pos),Quaternion.LookRotation(facing));
        if(atStock){
            // The strike lands near the existing 15-minute theft marks.
            float p=Mathf.Repeat(pack.Pressure+GetComponent<GameController>().FrameFraction*.25f,15);
            float attack=Mathf.Repeat(p+.55f,15);
            if(attack<28f/24)b.skin.Sample("Attack",attack*24/28);
            else b.skin.Sample("Feed",Mathf.Clamp01((p-.62f)/13.83f));
        }else if(raid){
            b.skin.Sample("Run",gait);
        }else{
            float amount=blend>0?Mathf.Lerp(motion,1,blend):motion;
            if(amount<1){
                if(herd!=null)b.skin.Sample("Feed",Mathf.Clamp01((cycle-7)/5));
                else b.skin.Sample("Idle",time/3);
            }
            if(amount>0)b.skin.Sample(kind==0?"Run":"Walk",gait,amount);
        }
    }
    void UpdateAnimals(){
        foreach(var h in map.Herds)
            for(int i=0;i<h.Capacity;i++)ShowAnimal(h.Id*64+i,(int)h.Species,i,h.Center,h.Confirmed&&i<h.Count,h);
        var pack=sim.Pack;
        if(pack!=null){
            for(int i=0;i<pack.Count;i++){
                var point=pack.Point(i);
                ShowAnimal(-1-i,pack.Wolves?5:4,i,point,map.IsExplored(point),null,pack);
            }
        }else if(map.CatDen.HasValue)ShowAnimal(-1,4,0,map.CatDen.Value,map.IsExplored(map.CatDen.Value));
    }
 }
}
