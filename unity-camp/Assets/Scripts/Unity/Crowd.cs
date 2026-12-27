using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh {
 public partial class WorldView {
    // All coordinates here are in map cells. Simulation destinations remain shared.
    struct Footprint {
        public Vector2 point;
        public float radius;
        public Footprint(Vector2 p,float metres){point=p;radius=metres/GameConfig.CellMeters;}
    }
    readonly List<Footprint> occupied=new List<Footprint>();
    readonly Dictionary<int,Vector2> centres=new Dictionary<int,Vector2>();
    readonly Dictionary<int,Vector2> anchors=new Dictionary<int,Vector2>();
    public Vector2 VisibleCell(Settler s)=>centres.TryGetValue(s.Id,out var p)?p:s.Pos;
    public Vector3 VisibleWorld(Settler s)=>map.ToWorld(VisibleCell(s));
    static float ModelScale(bool child)=>child?.94f:1.4f;
    float BodyRadius(Settler s)=>ModelScale(sim.IsChild(s))*(s.State==SState.Sleeping?1.38f:.71f);

    bool Dry(Vector2 p,float r){
        if(p.x<r || p.y<r || p.x>=map.N-r || p.y>=map.N-r)return false;
        for(int x=(int)(p.x-r); x<=(int)(p.x+r);x++)
            for(int y=(int)(p.y-r); y<=(int)(p.y+r);y++)
                if(!map.Passable(x,y))return false;
        return true;
    }
    bool Fits(Vector2 p,float r){
        if(!Dry(p,r))return false;
        foreach(var other in occupied){
            float sep=other.radius+r;
            if((p-other.point).sqrMagnitude<sep*sep)return false;
        }
        return true;
    }
    Vector2 Reserve(Settler s,Vector2 target,float r){
        bool known=centres.TryGetValue(s.Id,out var prior);
        Vector2 delta=known?target-anchors[s.Id]:Vector2.zero;
        float stride=delta.magnitude;
        bool nearby=known && stride<2;
        if(nearby && stride==0 && Fits(prior,r))return prior;
        Vector2 p=nearby?Vector2.MoveTowards(prior,target,stride*1.25f):target;
        float angle=s.Id*2.399963f;
        Vector2 fallback=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        Vector2 right=stride>0?new Vector2(delta.y,-delta.x)/stride:fallback;
        // Project out of occupied circles. A lateral bias lets opposing walkers pass.
        for(int pass=0;pass<6;pass++){
            if(Fits(p,r))return p;
            foreach(var other in occupied){
                var away=p-other.point;
                float sep=r+other.radius;
                if(away.sqrMagnitude>=sep*sep)continue;
                if(nearby && stride>0 && Vector2.Dot(away,delta)<0)
                    away+=right*Mathf.Min(stride*.85f,sep*.4f);
                p=other.point+(away.sqrMagnitude<1e-8f?fallback:away.normalized)*(sep+.002f);
            }
            if(!Dry(p,r))break;
        }
        // At a crowded destination or shore, check dry spots in expanding rings.

        float best=float.MaxValue; Vector2 pick=target;
        for(int ring=1;ring<=24;ring++){
            float distance=ring*.16f;
            int samples=ring*8;
            for(int k=0;k<samples;k++){
                float a=angle+k*(Mathf.PI*2/samples);
                Vector2 q=target+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*distance;
                float score=distance+(nearby?2*Vector2.Distance(prior,q):0);
                if(score<best && Fits(q,r)){best=score;pick=q;}
            }
            if(best<float.MaxValue && (ring+1)*.16f>=best)return pick;
        }
        if(best<float.MaxValue)return pick;
        // Even a narrow, isolated ledge must never force two bodies into one spot.
        for(int d=1;d<map.N;d++)
            for(int dx=-d;dx<=d;dx++)
                for(int dy=-d;dy<=d;dy+=Mathf.Abs(dx)==d?1:d*2){
                    Vector2 q=new Vector2(Mathf.Floor(target.x)+dx+.5f,Mathf.Floor(target.y)+dy+.5f);
                    if(Fits(q,r))return q;
                }
        throw new System.InvalidOperationException("No free ground for resident");
    }

    Building BedFor(Settler s){
        if(s.Housed && (s.State==SState.Sleeping || s.Next==Arrive.Bed))
            foreach(var b in sim.Camp.Buildings)
                if(b.Done && b.Kind==BuildingKind.Shelter && b.Occupants.Contains(s.Id))return b;
        return null;
    }

    void ArrangeResidents(float frame){
        occupied.Clear();
        // The camp has three permanent stacks of supplies (DressCamp).
        for(int k=0;k<3;k++){
            var stack=sim.Camp.Pos+new Vector2(k==0?-1.1f:k==1?.8f:0,k==0?0:k==1?.5f:-.74f);
            occupied.Add(new Footprint(stack,1.65f));
        }
        foreach(var b in sim.Camp.Buildings)
            occupied.Add(new Footprint(b.Pos,b.Kind==BuildingKind.Shelter?2.85f:1.25f));
        // Stationary people keep their places while walkers go around them.
        for(int group=0;group<2;group++)
            foreach(var s in sim.Settlers){
                if(!s.Alive || (s.State==SState.Walking)!=(group==1))continue;
                Vector2 target=s.HasPrevious?Vector2.Lerp(s.VisualPrevious,s.Pos,frame):s.Pos;
                var home=BedFor(s);
                if(home!=null && s.State==SState.Sleeping){
                    // Four parallel beds within the existing shelter footprint.
                    var offset=home.Orientation*Vector3.right*((home.Occupants.IndexOf(s.Id)-1.5f)*1.02f);
                    centres[s.Id]=home.Pos+new Vector2(offset.x,offset.z)/GameConfig.CellMeters;
                    anchors[s.Id]=target;
                    continue;
                }
                if(home!=null && s.State==SState.Walking && sim.Book.version>=14 &&
                   s.PathI==s.Path.Count-1 && s.Path.Count>=2 && s.Path[s.PathI-1]==home.Entrance){
                    centres[s.Id]=anchors[s.Id]=target;
                    continue;
                }
                float metres=BodyRadius(s);
                Vector2 spot=Reserve(s,target,metres/GameConfig.CellMeters);
                centres[s.Id]=spot; anchors[s.Id]=target;
                occupied.Add(new Footprint(spot,metres));
            }
    }
 }
}
