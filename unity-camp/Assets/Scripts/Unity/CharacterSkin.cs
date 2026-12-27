using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace DalnyRubezh {
 public partial class WorldView {
    // Blender export: rest pivots, rigid skin, per-face colours and 24 Hz local rotations.
    sealed class Motion {
        public Vector3[] offsets;
        public Quaternion[] rotations;
    }
    sealed class SkinData {
        public Mesh mesh;
        public string[] names;
        public int[] parents;
        public Vector3[] pivots;
        public float scale;
        public readonly Dictionary<string,Motion> clips=new Dictionary<string,Motion>();
        static Vector3 Point(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public SkinData(string name){
            var asset=Resources.Load<TextAsset>("Rigs/"+name);
            using(var r=new BinaryReader(new MemoryStream(asset.bytes))){
                int format=r.ReadInt32();if(format!=1 && format!=2)throw new InvalidDataException(name);
                scale=r.ReadSingle();
                int count=r.ReadByte();
                names=new string[count];parents=new int[count];pivots=new Vector3[count];
                var bind=new Matrix4x4[count];
                for(int j=0;j<count;j++){
                    names[j]=r.ReadString();parents[j]=r.ReadSByte();pivots[j]=Point(r);
                    bind[j]=Matrix4x4.Translate(-pivots[j]);
                }
                int nv=r.ReadInt32(),n=r.ReadInt32()*3;
                var normals=format==2?new Vector3[nv]:null;var pos=new Vector3[nv];var ids=new byte[nv];
                for(int j=0;j<nv;j++){pos[j]=Point(r);ids[j]=r.ReadByte();if(normals!=null)normals[j]=Point(r);}
                var smooth=normals!=null?new Vector3[n]:null;var coords=normals!=null?new Vector2[n]:null;var verts=new Vector3[n];var weights=new BoneWeight[n];var colors=new Color32[n];var triangles=new int[n];
                for(int k=0;k<n;k+=3){
                    for(int j=k;j<k+3;j++){
                        int id=r.ReadUInt16();verts[j]=pos[id];
                        if(normals!=null){
                            smooth[j]=normals[id];
                            var p=pos[id];
                            coords[j]=new Vector2(p.x+.71f*p.z,p.y+.36f*p.z);
                        }triangles[j]=j;
                        weights[j]=new BoneWeight{boneIndex0=ids[id],weight0=1};
                    }
                    colors[k]=colors[k+1]=colors[k+2]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                }
                mesh=new Mesh{indexFormat=n>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,name=name,vertices=verts,colors32=colors,triangles=triangles,bindposes=bind,boneWeights=weights};
                if(smooth==null)mesh.RecalculateNormals();else{mesh.normals=smooth;mesh.uv2=coords;}mesh.RecalculateBounds();
                int nc=r.ReadByte();
                for(int i=0;i<nc;i++){
                    string label=r.ReadString();int frames=r.ReadUInt16();
                    var clip=new Motion{offsets=new Vector3[frames],rotations=new Quaternion[count*frames]};
                    for(int f=0;f<frames;f++){
                        clip.offsets[f]=Point(r);
                        for(int j=0;j<count;j++)clip.rotations[f*count+j]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    }
                    clips.Add(label,clip);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(name);
            }
        }
    }
    sealed class Skin {
        public Transform[] joints;
        public SkinData data;
        public Transform Bone(string name)=>joints[System.Array.IndexOf(data.names,name)];
        public void Sample(string label,float t,float weight=1){
            var clip=data.clips[label];
            float frame=Mathf.Repeat(t,1)*clip.offsets.Length;
            int a=(int)frame%clip.offsets.Length,b=(a+1)%clip.offsets.Length;
            float f=frame-Mathf.Floor(frame);
            var offset=data.pivots[0]+Vector3.Lerp(clip.offsets[a],clip.offsets[b],f);
            joints[0].localPosition=Vector3.Lerp(joints[0].localPosition,offset,weight);
            for(int j=0;j<joints.Length;j++){
                var rot=Quaternion.Lerp(clip.rotations[a*joints.Length+j],clip.rotations[b*joints.Length+j],f);
                joints[j].localRotation=weight>=1?rot:Quaternion.Lerp(joints[j].localRotation,rot,weight);
            }
        }
    }
    readonly Dictionary<string,SkinData> skins=new Dictionary<string,SkinData>();
    Skin Dress(Transform parent,string name){
        if(!skins.TryGetValue(name,out var data))skins[name]=data=new SkinData(name);
        var far=data;
        bool detailed=name=="Resident_04" || name=="Mammoth";
        if(detailed && !skins.TryGetValue(name+"Detail",out data))
            skins[name+"Detail"]=data=new SkinData(name+"Detail");
        var js=new Transform[data.names.Length];
        for(int j=0;j<js.Length;j++){
            int p=data.parents[j];
            js[j]=Joint(p<0?parent:js[p],data.names[j],data.pivots[j]-(p<0?Vector3.zero:data.pivots[p]));
        }
        var renderer=parent.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.bones=js;renderer.rootBone=js[0];renderer.sharedMesh=data.mesh;
        renderer.sharedMaterial=MaterialFactory.Solid(Color.white,.115f);
        renderer.localBounds=new Bounds(Vector3.up*.92f,Vector3.one*5.5f);
        if(detailed){
            var low=Joint(parent,"Distant",Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
            low.bones=js;low.rootBone=js[0];low.sharedMesh=far.mesh;
            low.localBounds=renderer.localBounds;low.sharedMaterial=renderer.sharedMaterial;
            var lod=parent.gameObject.AddComponent<LODGroup>();
            lod.localReferencePoint=Vector3.up*(name=="Mammoth"?.78f:1f);
            lod.size=2;
            lod.SetLODs(new[]{new LOD(.084f,new Renderer[]{renderer}),new LOD(0,new Renderer[]{low})});
        }
        return new Skin{data=data,joints=js};
    }
    void ReleaseSkins(){
        foreach(var data in skins.Values)if(data.mesh)Destroy(data.mesh);
        skins.Clear();
    }
    Walker DressResident(Transform parent,Settler who,bool child){
        bool female=who.Sex==Sex.Female;
        string model=child?(female?"Girl":"Boy"):female?(who.Id%2==0?"Resident_03":"Resident_05"):
            who.Id%3==0?"Resident_01":who.Id%3==1?"Resident_02":"Resident_04";
        var skin=Dress(parent,model);
        var r=new Walker{torso=skin.Bone("Spine"),head=skin.Bone("Neck"),child=child};
        for(int i=0;i<2;i++){
            string side=i==0?".L":".R";
            r.legs[i]=skin.Bone("Hip"+side);r.knees[i]=skin.Bone("Knee"+side);
            r.arms[i]=skin.Bone("Shoulder"+side);r.elbows[i]=skin.Bone("Elbow"+side);
        }
        r.shadow=Oval(parent,Coat("332721"),0,.024f,0,1.04f,.035f,.77f);
        r.tool=Joint(r.elbows[1],"Mallet",new Vector3(0,-.31f,.052f));
        Bone(r.tool,Coat("4C301F"),new Vector3(0,0,-.1f),new Vector3(0,0,.43f),.066f);
        Oval(r.tool,Coat("716962"),0,-.025f,.41f,.177f,.28f,.149f);
        r.load=Joint(r.torso,"Bundle",new Vector3(0,.43f,-.322f));
        for(int j=-1;j<=1;j++)Bone(r.load,Coat("91633B"),new Vector3(j*.11f,-.37f,0),new Vector3(j*.18f,.45f,-.06f),.12f);
        Bone(r.load,Coat("402824"),new Vector3(-.21f,0,-.074f),new Vector3(.21f,0,-.074f),.065f);
        return r;
    }
 }
}
