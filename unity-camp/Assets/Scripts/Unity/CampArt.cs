using UnityEngine;
using System.Collections.Generic;
namespace DalnyRubezh {
 public partial class WorldView {
    static Transform Piece(Transform parent,PrimitiveType shape,Color color, Vector3 pos,Vector3 size,float glow=.12f){
        var t=MeshUtil.Prim(shape,parent,color,size,glow).transform;t.localPosition=pos;return t;
    }
    MeshRenderer campField;
    void DressCamp(){
        var v=new List<Vector3>();var c=new List<Color>();var idx=new List<int>();
        var random=new System.Random(sim.Setup.Seed);
        float R()=> (float)random.NextDouble();
        var p=sim.Camp.Pos;
        var center=map.ToWorld(p);Shader.SetGlobalVector("_Camp",center);
        bool dry=sim.Setup.Biome==Biome.Desert||sim.Setup.Biome==Biome.Tundra;
        for(int i=0;i<14500;i++){
            Vector2 uv=p+new Vector2(32*R()-16,32*R()-16);
            float d=Vector2.Distance(p,uv);
            if(!map.Passable((int)uv.x,(int)uv.y)||d<1.6f||d>16||Mathf.PerlinNoise(uv.x*1.6f,uv.y*1.6f)<.38f)continue;
            var w=map.ToWorld(uv)-Vector3.up*.03f;
            float size=.08f+R()*.33f;
            if(i%11==0){
                var col=Color.Lerp(new Color(.29f,.26f,.22f),new Color(.72f,.66f,.49f),R());
                Cone(v,c,idx,w,size*1.6f,size,col,6,false);
            }else if((!dry||i%4==0) && (sim.Setup.Biome!=Biome.Desert || map.Belt[map.Cell(uv)]==Biome.Oasis)){
                var grass=Color.Lerp(new Color(.22f,.33f,.10f),new Color(.85f,.69f,.32f),R());
                for(int j=0;j<3;j++)Cone(v,c,idx,w+new Vector3(R()*.36f,0,R()*.36f),.085f,size*(.6f+R()),grass,3,false);
            }
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();
        var field=new GameObject("Луговая трава");field.transform.SetParent(root,false);
        field.AddComponent<MeshFilter>().sharedMesh=mesh;campField=field.AddComponent<MeshRenderer>();campField.sharedMaterial=MaterialFactory.Vertex();
        var stake=new Color(.39f,.21f,.1f);var fur=new Color(.78f,.51f,.28f);
        for(int k=0;k<3;k++){
            var pack=new GameObject("Поклажа").transform;pack.SetParent(root,false);
            pack.position=map.ToWorld(p+new Vector2(k==0?-1.1f:k==1?.8f:0,k==0?0:k==1?.5f:-.74f));
            pack.localEulerAngles=Vector3.up*(k*120+15);
            for(int j=0;j<5;j++){
                var stick=Piece(pack,PrimitiveType.Cylinder,stake,new Vector3(0,.15f+j%2*.25f,j*.23f),new Vector3(.26f,1.3f,.26f));
                stick.localEulerAngles=new Vector3(0,R()*10,88);
            }
            for(int j=0;j<3;j++){
                var rod=Piece(pack,PrimitiveType.Cylinder,stake,new Vector3(1.7f,1.55f,1),new Vector3(.14f,2,.14f));
                rod.localRotation=Quaternion.Euler(0,120*j,0)*Quaternion.Euler(22,0,0);
            }
            Piece(pack,PrimitiveType.Sphere,fur,new Vector3(1.7f,1.6f,1),new Vector3(.88f,1.25f,.8f));
            Piece(pack,PrimitiveType.Sphere,stake,new Vector3(1.7f,1.9f,1),new Vector3(.83f,.18f,.76f));
        }
    }
    sealed class Walker {
        public readonly Transform[] legs=new Transform[2], arms=new Transform[2];
        public Transform shadow;
        public Vector2 last;
        public float phase;
        public Quaternion facing=Quaternion.identity;
        public bool initialized;
    }
    static Transform Joint(Transform root,string name,Vector3 position){
        var joint=new GameObject(name).transform;
        joint.SetParent(root,false);joint.localPosition=position;
        return joint;
    }
    Walker Figure(Transform t,int id){
        var rig=new Walker();
        var skin=new Color(.78f,.49f,.31f);var hair=new Color(.19f,.105f,.065f);
        var fur=Color.Lerp(new Color(.53f,.24f,.1f),new Color(.93f,.73f,.42f),id%5*.25f);
        rig.shadow=Piece(t,PrimitiveType.Sphere,hair,new Vector3(0,.04f,0),new Vector3(1.05f,.04f,.78f),0);
        Piece(t,PrimitiveType.Capsule,fur,new Vector3(0,1.14f,0),new Vector3(.64f,.52f,.44f));
        Piece(t,PrimitiveType.Sphere,skin,new Vector3(0,1.78f,.05f),Vector3.one*.46f);
        Piece(t,PrimitiveType.Sphere,hair,new Vector3(0,1.88f,-.04f),new Vector3(.5f,.41f,.49f));
        Piece(t,PrimitiveType.Cylinder,hair,new Vector3(0,1.02f,0),new Vector3(.66f,.06f,.49f));
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var leg=rig.legs[i]=Joint(t,"Hip",new Vector3(.16f*side,.86f,0));
            Piece(leg,PrimitiveType.Capsule,hair,new Vector3(0,-.41f,0),new Vector3(.24f,.43f,.26f));
            Piece(leg,PrimitiveType.Sphere,hair,new Vector3(0,-.765f,.075f),new Vector3(.24f,.18f,.38f));
            var arm=rig.arms[i]=Joint(t,"Shoulder",new Vector3(.37f*side,1.48f,0));
            Piece(arm,PrimitiveType.Capsule,skin,new Vector3(0,-.32f,0),new Vector3(.19f,.36f,.2f));
        }
        return rig;
    }
 }
}
