using UnityEngine;
namespace DalnyRubezh {
 public partial class WorldView {
    static void PoseResident(Walker r,Settler s,float swing,float clock){
        bool working=s.State==SState.Working;
        var job=working?s.Next:Arrive.None;
        bool strike=job==Arrive.Build || job==Arrive.Craft;
        bool gather=job==Arrive.Gather;
        bool fishing=job==Arrive.Fish;
        bool friction=job==Arrive.FireExp;
        bool carrying=s.Carrying && !working && s.State!=SState.Sleeping;
        float phase=clock*(strike?4.7f:fishing?1.41f:friction?7f:3.1f)+s.Id*2.39f;
        float cycle=.5f+.5f*Mathf.Sin(phase);
        float bend=gather?30+27*cycle:strike?14+17*cycle:friction?42:fishing?12+5*cycle:carrying?12:0;
        r.torso.localRotation=Quaternion.Euler(bend,gather?12*Mathf.Cos(phase):0,0);
        r.head.localRotation=Quaternion.Euler(-bend*.36f,0,0);
        if(r.tool.gameObject.activeSelf!=strike)r.tool.gameObject.SetActive(strike);
        if(r.load.gameObject.activeSelf!=carrying)r.load.gameObject.SetActive(carrying);
        for(int i=0;i<2;i++){
            float stride=(i==0?1:-1)*swing;
            float shoulder=-22*stride,elbow=-12;
            if(s.State==SState.Sleeping){
                shoulder=-8;elbow=-32;
                r.head.localRotation=Quaternion.Euler(4,s.Id%2==0?21:-21,0);
            }else if(strike){
                shoulder=i==1?-105+62*cycle:-50;
                elbow=i==1?-56+33*cycle:-24;
            }else if(gather || friction){
                shoulder=-bend-13+(i==0?1:-1)*(friction?14:7)*Mathf.Cos(phase);
                elbow=-38+31*cycle;
            }else if(fishing){
                shoulder=-48-15*cycle;
                elbow=-28-18*cycle;
            }
            r.legs[i].localRotation=Quaternion.Euler(27*stride-r.knees[i].localEulerAngles.x*.46f,0,0);
            r.arms[i].localRotation=Quaternion.Euler(shoulder,0,working?(i==0?9:-9):0);
            r.elbows[i].localRotation=Quaternion.Euler(elbow,0,0);
        }
    }
 }
}
