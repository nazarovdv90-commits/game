using UnityEngine;
using System.Collections.Generic;
namespace DalnyRubezh {
 public partial class WorldView {
    static Transform Piece(Transform parent,PrimitiveType shape,Color color, Vector3 pos,Vector3 size,float glow=.12f){
        var t=MeshUtil.Prim(shape,parent,color,size,glow).transform;t.localPosition=pos;return t;
    }
    MeshRenderer campField;
    int dressedBuildings;
    Vector3[] fieldVertices;
    int[] fieldIndices;
    void ClearBuildingGround(){
        if(!campField || dressedBuildings==sim.Camp.Buildings.Count)return;
        dressedBuildings=sim.Camp.Buildings.Count;
        var keep=new List<int>(fieldIndices.Length);
        for(int i=0;i<fieldIndices.Length;i+=3){
            var p=map.ToCell(fieldVertices[fieldIndices[i]]);
            bool clear=false;
            foreach(var b in sim.Camp.Buildings){
                float radius=(b.Kind==BuildingKind.Shelter?3.55f:1.55f)/GameConfig.CellMeters;
                if((b.Pos-p).sqrMagnitude<radius*radius){clear=true;break;}
            }
            if(!clear){keep.Add(fieldIndices[i]);keep.Add(fieldIndices[i+1]);keep.Add(fieldIndices[i+2]);}
        }
        campField.GetComponent<MeshFilter>().sharedMesh.SetTriangles(keep,0);
    }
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
                for(int j=0;j<5;j++)Blade(v,c,idx,w+new Vector3(R()*.33f,0,R()*.33f),size*(.6f+R()),.039f,j*2.4f+i,grass);
            }
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};campMeshes.Add(mesh);mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();
        // Two-sided blades need a stable light direction on both sides.
        var normals=mesh.normals;
        for(int j=0;j<v.Count;j++)if(normals[j].sqrMagnitude<.1f)normals[j]=Vector3.up;
        mesh.normals=normals;
        fieldVertices=v.ToArray();fieldIndices=idx.ToArray();dressedBuildings=0;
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

    readonly List<Mesh> campMeshes=new List<Mesh>();
    static void Blade(List<Vector3> v,List<Color> c,List<int> idx,Vector3 start,float height,float width,float angle,Color green){
        Vector3 side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*width;
        Vector3 lean=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle))*height;
        int k=v.Count;
        v.Add(start-side);v.Add(start+side);
        v.Add(start+Vector3.up*height*.57f+lean*.14f);
        v.Add(start+Vector3.up*height+lean*.62f-side*.4f);
        c.Add(green*.68f);c.Add(green*.82f);c.Add(green);c.Add(green*1.25f);
        idx.Add(k);idx.Add(k+2);idx.Add(k+1);
        idx.Add(k+1);idx.Add(k+2);idx.Add(k+3);
        idx.Add(k+1);idx.Add(k+2);idx.Add(k);
        idx.Add(k+3);idx.Add(k+2);idx.Add(k+1);
    }

    void DressShelter(Transform parent,Building home){
        var frame=Joint(parent,"Tent",Vector3.zero);
        frame.localRotation=home.Orientation;
        var wood=Coat("603C24");
        int plan=map.Housing.Id;
        bool stone=plan==9 || plan==11 || plan==4;
        bool leafy=plan==5 || plan==1;
        bool dry=plan==8 || plan==10 || plan==3;
        Color cover=stone?Coat("836B58"):leafy?Coat(plan==5?"52733C":"686637"):dry?Coat("BD8752"):Coat("B98B40");
        var random=new System.Random(home.Id*113+map.Seed);
        float R()=>(float)random.NextDouble();
        float height=stone?3.14f:leafy?3.85f:3.52f;
        float Radius(float y)=>2.83f*(1-y/height)+.38f*Mathf.Sin(y/height*Mathf.PI);
        Vector3 Ring(float a,float y,float extra=0)=>new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a))*(Radius(y)+extra)+Vector3.up*y;
        var v=new List<Vector3>();var c=new List<Color>();var idx=new List<int>();
        void Panel(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color tint){
            int k=v.Count;v.Add(a);v.Add(b);v.Add(d);v.Add(e);
            c.Add(tint*.85f);c.Add(tint);c.Add(tint*1.1f);c.Add(tint*.91f);
            idx.AddRange(new[]{k,k+3,k+1,k+1,k+3,k+2,k,k+1,k+3,k+1,k+2,k+3});
        }
        // Curved overlapping courses of bark, leaves or bundled grass.
        int rows=leafy?7:9;
        for(int row=0;row<rows;row++){
            float y=height*row/rows;
            float top=height*(row+1)/rows;
            int count=leafy?38:68;
            float gap=y<1.78f?Mathf.Asin(.62f/Radius(y)):0;
            float angle=(Mathf.PI*2-2*gap)/count;
            for(int j=0;j<count;j++){
                float a=gap+j*angle,b=a+angle;
                float low=y-.06f-R()*.095f;
                var tint=Color.Lerp(cover,Coat("E8C486"),R()*.22f)*(.77f+R()*.36f);
                Panel(Ring(a,y),Ring(b,y),Ring(b,top),Ring(a,top),cover*.62f);
                float lip=.045f+R()*.075f;
                var tip=Ring((a+b)*.5f,low-(leafy?.16f:.042f),lip);
                var ridge=Ring((a+b)*.5f,top,.025f);
                Panel(Ring(a,low,.02f),tip,ridge,Ring(a,top),tint);
                Panel(tip,Ring(b,low,.02f),Ring(b,top),ridge,tint*.86f);
            }
        }
        var roof=new Mesh{name="Shelter cover"};campMeshes.Add(roof);
        roof.SetVertices(v);roof.SetColors(c);roof.SetTriangles(idx,0);var normals=new List<Vector3>(v.Count);
        foreach(var point in v)
            normals.Add((new Vector3(point.x,0,point.z).normalized+Vector3.up*.83f).normalized);
        roof.SetNormals(normals);
        Piece(frame,PrimitiveType.Cylinder,Coat("493423"),new Vector3(0,.012f,0),new Vector3(5.57f,.024f,5.57f));
        frame.gameObject.AddComponent<MeshFilter>().sharedMesh=roof;
        frame.gameObject.AddComponent<MeshRenderer>().sharedMaterial=MaterialFactory.Solid(Color.white,.09f);
        for(int j=0;j<10;j++){
            float a=(j+.5f)*Mathf.PI/5;
            var d=new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a));
            Bone(frame,wood,d*2.85f,Vector3.up*(height+.43f)-d*.32f,.11f);
        }
        int stones=stone?32:12;
        for(int j=0;j<stones;j++){
            float a=.38f+j*(Mathf.PI*2-.76f)/(stones-1);
            var p=Ring(a,0);
            Oval(frame,Color.Lerp(Coat("514740"),Coat("9C8974"),R()),p.x,.09f,p.z,
                 stone?.84f:.44f,stone?.55f+R()*.29f:.28f,stone?.8f:.44f);
        }
        for(int j=0;j<3;j++)
            Piece(frame,PrimitiveType.Cylinder,Coat("AE8041"),Vector3.up*(height-.045f+j*.059f),new Vector3(.51f-j*.04f,.031f,.51f-j*.04f));
        // Entrance posts and lintel follow the opening; the passage stays clear.
        float lintel=height*Mathf.Ceil(1.78f*rows/height)/rows;
        float end=-Mathf.Sqrt(Radius(lintel)*Radius(lintel)-.38f);
        for(int j=-1;j<=1;j+=2){
            Bone(frame,wood,new Vector3(.66f*j,0,-2.94f),new Vector3(.65f*j,lintel+.07f,end-.1f),.145f);
            Bone(frame,wood,new Vector3(.71f*j,0,-3.04f),new Vector3(.71f*j,1.76f,-3.04f),.13f);
            Bone(frame,wood,new Vector3(.71f*j,1.76f,-3.04f),new Vector3(.65f*j,lintel,end),.12f);
        }
        Bone(frame,wood,new Vector3(-.84f,1.75f,-3.04f),new Vector3(.84f,1.75f,-3.04f),.14f);
        for(int j=-6;j<=6;j++)
            Bone(frame,j%2==0?cover:Color.Lerp(cover,wood,.24f),new Vector3(j*.13f,1.78f+R()*.045f,-3.27f-R()*.15f),
                new Vector3(j*.115f,lintel+.04f,end+.13f),.16f);
    }

    sealed class Walker {
        public readonly Transform[] legs=new Transform[2], arms=new Transform[2];
        public Transform shadow,torso,head,tool,load,mat;
        public bool child;
        public readonly Transform[] knees=new Transform[2];
        public readonly Transform[] elbows=new Transform[2];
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
#if UNITY_EDITOR
    Walker Figure(Transform t,int id){
        var rig=new Walker();
        var skin=new Color(.78f,.49f,.31f);var hair=new Color(.19f,.105f,.065f);
        var fur=Color.Lerp(new Color(.53f,.24f,.1f),new Color(.93f,.73f,.42f),id%5*.25f);
        rig.shadow=Piece(t,PrimitiveType.Sphere,hair,new Vector3(0,.04f,0),new Vector3(1.05f,.04f,.78f),0);
        var body=rig.torso=Joint(t,"Spine",new Vector3(0,.88f,0));
        Piece(body,PrimitiveType.Capsule,fur,new Vector3(0,.29f,0),new Vector3(.62f,.48f,.44f));
        var head=rig.head=Joint(body,"Neck",new Vector3(0,.74f,0));
        Oval(head,skin,0,.155f,.05f,.43f,.48f,.43f);
        Oval(head,hair,0,.24f,-.04f,.48f,.38f,.46f);
        if(id%3==0)Oval(head,hair,0,.14f,-.24f,.27f,.32f,.25f);
        else if(id%3==1)Oval(head,hair,0,.012f,.142f,.33f,.222f,.249f);
        Oval(head,skin,0,.127f,.26f,.092f,.11f,.084f);
        Oval(body,Color.Lerp(hair,fur,.42f),0,.587f,-.038f,.85f,.302f,.6f);
        Piece(body,PrimitiveType.Cylinder,hair,new Vector3(0,.14f,0),new Vector3(.66f,.052f,.49f));
        Bone(body,hair,new Vector3(-.25f,.696f,.15f),new Vector3(.23f,.13f,.209f),.078f);
        rig.load=Joint(body,"Bundle",new Vector3(0,.4f,-.32f));
        for(int j=-1;j<=1;j++)
            Bone(rig.load,Coat("91633B"),new Vector3(j*.11f,-.37f,0),new Vector3(j*.18f,.45f,-.06f),.12f);
        Bone(rig.load,hair,new Vector3(-.21f,0,-.074f),new Vector3(.21f,0,-.074f),.065f);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            Oval(head,hair,side*.098f,.169f,.238f,.044f,.039f,.038f);
            var leg=rig.legs[i]=Joint(t,"Hip",new Vector3(.16f*side,.86f,0));
            Piece(leg,PrimitiveType.Capsule,hair,new Vector3(0,-.41f,0),new Vector3(.24f,.43f,.26f));
            Piece(leg,PrimitiveType.Sphere,hair,new Vector3(0,-.765f,.075f),new Vector3(.24f,.18f,.38f));
            var arm=rig.arms[i]=Joint(body,"Shoulder",new Vector3(.35f*side,.59f,0));
            Oval(arm,fur,0,-.15f,0,.206f,.46f,.215f);
            var elbow=rig.elbows[i]=Joint(arm,"Elbow",new Vector3(0,-.32f,0));
            Oval(elbow,skin,0,-.142f,0,.162f,.37f,.166f);
            Oval(elbow,skin,0,-.313f,0,.154f,.177f,.175f);
        }
        rig.tool=Joint(rig.elbows[1],"Mallet",new Vector3(0,-.31f,0));
        Bone(rig.tool,hair,new Vector3(0,0,-.1f),new Vector3(0,0,.43f),.066f);
        Oval(rig.tool,Coat("716962"),0,-.025f,.41f,.177f,.28f,.149f);
        return rig;
    }
#endif
 }
}
