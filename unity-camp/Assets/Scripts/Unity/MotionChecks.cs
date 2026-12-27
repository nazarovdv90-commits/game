using UnityEngine;
namespace DalnyRubezh {
 public partial class WorldView {
    internal bool CheckSkins(){
        bool ok=true;int count=0;
        foreach(var name in new[]{"Boy","Girl","Resident_01","Resident_02","Resident_03","Resident_04","Resident_05","Wolf","Stag","Doe","Mammoth","Smilodon","Hare","Bison"}){
            var obj=Joint(root,name,Vector3.zero);
            var skin=Dress(obj,name);
            var renderer=obj.GetComponent<SkinnedMeshRenderer>();
            var mesh=new Mesh();
            renderer.BakeMesh(mesh);
            ok &= mesh.vertexCount>100 && mesh.bounds.size.y>.5f;
            foreach(var pair in skin.data.clips){
                count++;
                skin.Sample(pair.Key,0);
                renderer.BakeMesh(mesh);
                var a=mesh.vertices;
                skin.Sample(pair.Key,.43f);
                renderer.BakeMesh(mesh);
                var b=mesh.vertices;
                int changed=0;
                for(int j=0;j<a.Length;j++)if((a[j]-b[j]).sqrMagnitude>1e-7f)changed++;
                if(changed<10 || mesh.bounds.size.magnitude>8){Debug.LogError("MOTION_FAIL "+name+" "+pair.Key);ok=false;}
            }
            Destroy(mesh);Destroy(obj.gameObject);
        }
        Debug.Log("MOTION clips "+count);
        return ok && count==30;
    }

    internal void ReelFrame(GameController c,Vector2 p,int frame){
        int shot=frame/84;
        float t=frame%84/24f;
        for(int i=0;i<cases.Length;i++){
            var model=cases[i];var obj=model.joints[0].parent;
            bool show=shot==1?i==0||i==1:shot==2?i==2||i==3||i==6:shot==3&&(i==4||i==5);
            obj.gameObject.SetActive(show);
            if(!show)continue;
            float x=shot==1?(i==0?-3.8f:3.3f):shot==2?(i==2?-2.65f:i==3?1.73f:3.86f):(i==4?-2.24f:2.24f);
            float z=shot==1?14:shot==2?12:12;
            float walk=Mathf.Min(t,1.4f);
            x+=(walk-.7f)*(shot==3?2.54f:.68f);
            z-=(walk-.7f)*(shot==3?2.23f:.44f);
            obj.SetPositionAndRotation(map.ToWorld(p+new Vector2(x,z)/GameConfig.CellMeters),Quaternion.Euler(0,shot==3?132:123,0));
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.23f,1.55f,t));
            model.Sample(shot==3||i==6?"Run":"Walk",walk*(shot==3?1.5f:.78f)+i*.245f);
            if(blend>0){
                float action=Mathf.Clamp01((t-1.42f)/2.04f);
                if(shot==3)model.Sample("Attack",Mathf.Clamp01((t-1.52f-(i-4)*.26f)*.81f),blend);
                else model.Sample("Feed",action,blend);
            }
        }
        foreach(var pair in setGO)pair.Value.SetActive(shot==0);
        if(shot==0){
            c.FocusPos=map.ToWorld(p-Vector2.up*2.5f-Vector2.right*(7.4f/GameConfig.CellMeters));
            c.Pitch=21;c.Yaw=165+t*4;
            sim.Book.ticks=Mathf.RoundToInt(t*4);
        }else{
            c.FocusPos=map.ToWorld(p+Vector2.up*(shot==1?2.75f:2.38f));
            c.Pitch=19;c.Yaw=-6+t*3;
        }
        c.Cam.fieldOfView=shot==0?26:shot==1?24:shot==2?18:17;
    }
    Skin[] cases;
    internal void ShowCases(Vector2 p,bool feed=false){
        string[] names={"Mammoth","Bison","Stag","Doe","Wolf","Smilodon","Hare"};
        if(!feed)cases=new Skin[names.Length];
        for(int i=0;i<names.Length;i++){
            if(!feed){
                var pos=p+new Vector2(new[]{-2.45f,-.87f,.52f,1.52f,-.4f,.63f,1.57f}[i],i<4?3.5f:2);
                var obj=Joint(root,names[i],map.ToWorld(pos));
                obj.rotation=Quaternion.Euler(0,i==0?124:219,0);
                cases[i]=Dress(obj,names[i]);obj.localScale=Vector3.one*cases[i].data.scale;
            }
            cases[i].Sample(feed?(i==4||i==5?"Attack":"Feed"):(i>=4?"Run":"Walk"),feed?.45f:.12f);
        }
    }
 }
}