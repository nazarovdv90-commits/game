#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using System.IO;
namespace DalnyRubezh {
 public partial class WorldView {
    [System.Serializable] class ExportPart{
        public string name,shape;
        public int parent;
        public Vector3 position,scale;
        public Quaternion rotation;
        public Color color;
    }
    [System.Serializable] class ExportModel{
        public string name;
        public List<ExportPart> nodes=new List<ExportPart>();
    }
    [System.Serializable] class ExportMesh{
        public string name;
        public Vector3[] v,n;
        public int[] indices;
    }
    [System.Serializable] class ExportSet{
        public List<ExportModel> models=new List<ExportModel>();
        public List<ExportMesh> meshes=new List<ExportMesh>();
    }
    public static void ExportFigures(){
        var target=new GameObject("Export");
        try{
            var view=target.AddComponent<WorldView>();
            view.root=target.transform;
            view.sim=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.Steppe});
            view.map=view.sim.Map;
            var set=new ExportSet();
            void Save(Transform model,string label,Transform skip=null){
                var data=new ExportModel{name=label};
                void Visit(Transform t,int parent){
                    if(t==skip)return;
                    var part=new ExportPart{name=t==model?label:t.name,parent=parent,position=t.localPosition,rotation=t.localRotation,scale=t.localScale};
                    var filter=t.GetComponent<MeshFilter>();
                    if(filter){
                        var mesh=filter.sharedMesh;
                        part.shape=mesh.name;
                        part.color=t.GetComponent<Renderer>().sharedMaterial.GetColor("_Color");
                        if(!set.meshes.Exists(m=>m.name==mesh.name))
                            set.meshes.Add(new ExportMesh{name=mesh.name,v=mesh.vertices,n=mesh.normals,indices=mesh.triangles});
                    }
                    int id=data.nodes.Count;
                    data.nodes.Add(part);
                    foreach(Transform child in t)Visit(child,id);
                }
                Visit(model,-1);
                set.models.Add(data);
            }
            for(int i=0;i<6;i++){
                var t=Joint(view.root,"Resident",Vector3.zero);
                var rig=view.Figure(t,i);
                t.localScale=Vector3.one*ModelScale(i==5);
                rig.tool.SetParent(view.root,false);rig.load.SetParent(view.root,false);
                Save(t,i==5?"Child":"Resident_0"+(i+1),rig.shadow);
                if(i==0){
                    rig.tool.localPosition=rig.load.localPosition=Vector3.zero;
                    Save(rig.tool,"Mallet");Save(rig.load,"Bundle");
                }
            }
            string[] names={"Hare","Stag","Bison","Mammoth","Smilodon","Wolf","Doe"};
            for(int k=0;k<names.Length;k++)
                Save(view.MakeBeast(k==6?1:k,k==6?1:0,view.map.Start,true).body,names[k]);
            Directory.CreateDirectory("Exports");
            File.WriteAllText("Exports/Figures.json",JsonUtility.ToJson(set));
            Debug.Log("EXPORTED "+set.models.Count+" shapes "+set.meshes.Count);
        }finally{DestroyImmediate(target);}
    }
 }
}
#endif