using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Prototype only: procedural character art and approximate gameplay values.
// No external assets or editor setup are required to enter play mode.
public sealed class CampPrototype : MonoBehaviour
{
    const string MapVersion = "MAP-2026-12-18-W";
    const int GridSize = 256;
    const float CellSize = 8f;
    const float MapSize = GridSize * CellSize; // 2048 metres; gathering cell side reduced fourfold.
    const float TerrainHeight = 600f;
    const float DaySeconds = 90f;
    static readonly int[] ZoneSizes = { 16, 32, 64 };
    enum ResourceKind { Berries, Wood, Stone, Water }
    sealed class ResourceNode
    {
        public Vector3 Position;
        public ResourceKind Kind;
        public int Amount;
        public GameObject Visual;
        public bool Reserved;
    }
    sealed class RiverView
    {
        public Mesh Mesh;
        public Vector3[] Vertices, BaseVertices;
        public RiverFlow Flow;
        public Renderer Renderer;
    }
    sealed class Building
    {
        public Vector3 Position;
        public int Type,Level;
        public int Priority=1; // 0 paused, 1 medium, 2 high
        public float Work;
        public GameObject Site, Structure;
        public bool Complete,Upgrading;
    }
    sealed class Worker
    {
        public Transform Visual;
        public ResourceNode Target;
        public float Work;
        public bool Returning;
        public Vector3 Home;
        public Transform LeftArm, RightArm, LeftLeg, RightLeg;
        public float HeightOffset, Phase;
        public bool Child;
        public string PortraitGroup;
        public int PortraitIndex, DisplayNumber, ModelVariant;
        public Demography.Person Person;
        public GameObject PregnancyMarker;
        public Building BuildTarget;
    }
    readonly List<ResourceNode> nodes = new List<ResourceNode>();
    readonly List<Worker> workers = new List<Worker>();
    readonly List<Building> buildings = new List<Building>();
    readonly List<Mesh> buildingMeshes = new List<Mesh>();
    int buildingMode=-1,era;bool constructionExpanded;
    int speedIndex; static readonly float[] GameSpeeds={1f,1.5f,2f};
    static readonly float[] AvoidanceTurns={0f,45f,-45f,85f,-85f};
    GameObject buildPreview; Material previewMaterial; int previewType=-1,previewEra=-1;
    readonly List<GameObject> previewObjects=new List<GameObject>();
    readonly List<Mesh> previewMeshes=new List<Mesh>();
    Material shelterThatchMat,shelterHideMat,daubMat,brickMat,stoneWallMat,concreteMat,splitTimberMat,ashMat,reedsMat,furMat,packedEarthMat;
    readonly List<RiverView> riverViews = new List<RiverView>();
    float riverAccumulator, riverVisualAccumulator;
    readonly List<GameObject> objects = new List<GameObject>();
    readonly Dictionary<ResourceKind, int> stocks = new Dictionary<ResourceKind, int>();
    Terrain terrain;
    Camera cam;
    Light sun;
    LineRenderer outline;
    WorldRandom random;
    long startedUtcTicks;float autoSaveTimer;bool confirmNew;string saveStatus="";
    int seed, zoneIndex = 1, day = 1, health = 3;
    int zoneX, zoneZ;
    bool inMenu = true, hasZone, paused, finished, success, terrainTexturesReady;
    float zoneCheckAt, zoneNotificationUntil;Vector3 exhaustedZonePosition;
    float dayTime, yaw = 35f, pitch = 55f, distance = 190f;
    bool draggingMap;
    Vector3 dragAnchor;
    float dragPlaneHeight;
    Vector3 cameraTarget, camp;
    string message = "Выберите размер зоны и отметьте место на карте.";
    Material grassMat, rockMat, woodMat, berryMat, waterMat, humanMat, skinMat, hairMat, elderHairMat, eyeMat, outlineMat;
    Material scannedBoulderMat; GameObject scannedBoulderPrefab;
    Mesh foliageMesh, bodyMesh, garmentMesh;
    GameObject detailedTreePrefab;
    const int StreamCount=7;
    readonly float[,] streamProfiles = new float[StreamCount,257];
    readonly float[] lakeLevels = new float[2];
    GUIStyle titleStyle, labelStyle, boxStyle;
    GUISkin eraSkin; int skinEra=-1; readonly List<Texture2D> uiTextures=new List<Texture2D>();
    Texture2D minimapTexture;
    readonly Dictionary<string,Texture2D> portraitPages=new Dictionary<string,Texture2D>();
    bool populationExpanded;
    Vector2 populationScroll, familyScroll, constructionScroll, mainScroll;
    Worker selectedResident;
    bool familyExpanded;
    readonly Dictionary<Material,Material> seasonalLeafMaterials=new Dictionary<Material,Material>();
    readonly Dictionary<Material,Color> seasonalLeafBaseColors=new Dictionary<Material,Color>();
    readonly Dictionary<Material,Color> seasonalBarkBaseColors=new Dictionary<Material,Color>();
    readonly List<Transform> seasonalFallbackCrowns=new List<Transform>();
    readonly List<Vector3> fallbackCrownScales=new List<Vector3>();
    readonly List<GameObject> leafCarpets=new List<GameObject>();
    readonly List<Vector3> leafCarpetScales=new List<Vector3>();
    readonly List<SeasonSnowRoof> snowRoofs=new List<SeasonSnowRoof>();
    float[,,] seasonalGroundBase;
    Material fallenLeavesMat,flowersMat;
    GameObject flowerPatches;
    float seasonalTimer, snowAmount, snowClock, currentTemperature;
    int lastSnowStep=-1;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindObjectOfType<CampPrototype>() == null)
            new GameObject("Far Horizon Prototype").AddComponent<CampPrototype>();
    }
    void Start()
    {
        SetupMaterials();
        cam = Camera.main;
        if (cam == null) { var go = new GameObject("Main Camera"); go.tag = "MainCamera"; cam = go.AddComponent<Camera>(); }
        cam.nearClipPlane = 0.5f; cam.farClipPlane = 4500f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.60f, .70f, .73f);
        var lightObject = new GameObject("Sun"); sun = lightObject.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(47, -30, 0);
        RenderSettings.ambientLight = new Color(.54f, .57f, .52f); RenderSettings.fog = true;
        RenderSettings.fogColor = cam.backgroundColor; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .00035f;
        foliageMesh = MakeConeMesh(); bodyMesh = MakeBodyMesh(); garmentMesh = MakeGarmentMesh();
        detailedTreePrefab = Resources.Load<GameObject>("RealTree/ForestTree");
    }
    Material Mat(Color c)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");
        var m = new Material(shader); m.color = c; return m;
    }
    void SetupMaterials()
    {
        grassMat = Mat(new Color(.35f,.43f,.29f)); rockMat = Mat(new Color(.47f,.47f,.43f));
        woodMat = Mat(new Color(.31f,.24f,.17f)); berryMat = Mat(new Color(.48f,.20f,.16f));
        waterMat = Mat(new Color(.26f,.43f,.46f)); humanMat = Mat(new Color(.57f,.44f,.31f));
        // One subdued water material for all lakes and channels, not the tiled colour atlas.
        var waterShader=Shader.Find("FarHorizon/Water");
        if(waterShader!=null){
            Destroy(waterMat);waterMat=new Material(waterShader);
            var ripples=Resources.Load<Texture2D>("RealWater/ripples");
            if(ripples!=null){ripples.wrapMode=TextureWrapMode.Repeat;waterMat.SetTexture("_Ripple",ripples);}
        }else{waterMat.color=new Color(.12f,.26f,.27f);if(waterMat.HasProperty("_Glossiness"))waterMat.SetFloat("_Glossiness",.82f);}
        skinMat = Mat(new Color(.82f,.75f,.65f)); hairMat=Mat(new Color(.14f,.10f,.075f));
        elderHairMat=Mat(new Color(.52f,.51f,.47f));eyeMat=Mat(new Color(.06f,.04f,.03f));
        var skin=Resources.Load<Texture2D>("skin");var hide=Resources.Load<Texture2D>("hide");
        if(skin!=null) {skin.wrapMode=TextureWrapMode.Repeat;skinMat.mainTexture=skin;}
        if(hide!=null) {hide.wrapMode=TextureWrapMode.Repeat;humanMat.mainTexture=hide;humanMat.color=Color.white;}
        var bark = LoadNatureTexture("bark"); var needles = LoadNatureTexture("foliage");
        if (bark != null) { bark.wrapMode = TextureWrapMode.Repeat; woodMat.mainTexture = bark; woodMat.color = Color.white; ApplySurfaceNormal(woodMat,bark.name=="bark_atlas"?"bark_atlas":"bark"); }
        var rockTexture=Resources.Load<Texture2D>("alpine_rock");
        if(rockTexture!=null){rockTexture.wrapMode=TextureWrapMode.Repeat;rockMat.mainTexture=rockTexture;rockMat.color=Color.white;ApplySurfaceNormal(rockMat,"alpine_rock");}
        ApplyRealMaterial(woodMat,"bark"); ApplyRealMaterial(rockMat,"rock");
        scannedBoulderMat=Mat(Color.white); ApplyRealMaterial(scannedBoulderMat,"boulder");
        scannedBoulderPrefab=Resources.Load<GameObject>("RealBoulder/boulder");
        if (needles != null) { needles.wrapMode = TextureWrapMode.Repeat; grassMat.mainTexture = needles; grassMat.color = Color.white; ApplySurfaceNormal(grassMat,needles.name=="foliage_atlas"?"foliage_atlas":"foliage"); }
        shelterThatchMat=Mat(Color.white);shelterHideMat=Mat(Color.white);
        daubMat=NatureMaterial("house_daub");brickMat=NatureMaterial("house_brick");
        stoneWallMat=NatureMaterial("house_stone");ApplyRealMaterial(stoneWallMat,"stone_wall");concreteMat=NatureMaterial("house_concrete");
        splitTimberMat=NatureMaterial("timber_split");ashMat=NatureMaterial("hearth_ash");
        reedsMat=NatureMaterial("building_woven_reeds");furMat=NatureMaterial("building_fur");packedEarthMat=NatureMaterial("building_clay");
        var thatch=Resources.Load<Texture2D>("shelter_thatch");var shelterHide=Resources.Load<Texture2D>("shelter_hide");
        if(thatch!=null){thatch.wrapMode=TextureWrapMode.Repeat;shelterThatchMat.mainTexture=thatch;}
        if(shelterHide!=null){shelterHide.wrapMode=TextureWrapMode.Repeat;shelterHideMat.mainTexture=shelterHide;}
        ApplySurfaceNormal(shelterThatchMat,"shelter_thatch");ApplySurfaceNormal(shelterHideMat,"shelter_hide");
        fallenLeavesMat=Mat(new Color(.53f,.36f,.13f));flowersMat=Mat(new Color(.98f,.72f,.78f));
        outlineMat = new Material(Shader.Find("Sprites/Default")); outlineMat.color = new Color(1f,.83f,.39f,1f);
    }
    Material NatureMaterial(string name)
    {
        var m=Mat(Color.white);var texture=Resources.Load<Texture2D>(name);
        if(texture!=null){texture.wrapMode=TextureWrapMode.Repeat;m.mainTexture=texture;}
        else Debug.LogWarning("Не найдена текстура здания: "+name);
        ApplySurfaceNormal(m,name);return m;
    }
    void ApplyRealMaterial(Material material,string name)
    {
        string folder=name=="boulder"?"RealBoulder/":"RealMaterials/"+name+"/";
        var color=Resources.Load<Texture2D>(folder+"albedo");
        var normal=Resources.Load<Texture2D>(folder+"normal");
        if(color==null || normal==null)return; // Retain the existing material as fallback.
        color.wrapMode=TextureWrapMode.Repeat; normal.wrapMode=TextureWrapMode.Repeat;
        material.mainTexture=color; material.color=Color.white;
        if(material.HasProperty("_BumpMap")){material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.7f);material.EnableKeyword("_NORMALMAP");}
    }
    void ApplySurfaceNormal(Material material,string name)
    {
        // Normal maps are estimated from albedo, not measured PBR scans.
        if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",0f);
        if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.12f);
        if(!material.HasProperty("_BumpMap"))return;
        var normal=Resources.Load<Texture2D>("SurfaceNormals/"+name+"_normal");
        if(normal==null){Debug.LogWarning("Не найдена карта рельефа материала: "+name);return;}
        normal.wrapMode=TextureWrapMode.Repeat;material.SetTexture("_BumpMap",normal);
        if(material.HasProperty("_BumpScale"))material.SetFloat("_BumpScale",.45f);
        material.EnableKeyword("_NORMALMAP");
    }
    Texture2D LoadNatureTexture(string name)
    {
        // Atlases contain ten related variations in a repeating 4x4 layout.
        // Keep the original as a fallback if an atlas is not imported.
        var texture=Resources.Load<Texture2D>("TextureAtlases/"+name+"_atlas");
        return texture!=null?texture:Resources.Load<Texture2D>(name);
    }
    float Noise(float x, float z, float frequency, float offset)
    {
        return Mathf.PerlinNoise(x * frequency + offset, z * frequency + offset * .71f);
    }
    float SoftMask(float inner, float outer, float distance)
    { return 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(inner,outer,distance)); }
    float StreamCenter(int stream, float z)
    {
        float phase=(seed%100000)*.001f;
        if(stream>=3){
            int parent=stream<=4?0:2;Vector2 range=StreamRange(stream);
            float join=range.y*MapSize;
            float distance=Mathf.Clamp01((join-z)/(Mathf.Max(.01f,range.y-range.x)*MapSize));
            float bend=Mathf.SmoothStep(0f,1f,distance);
            float side=(stream%2==1?-1f:1f);
            return StreamCenter(parent,z)+side*bend*(165f+35f*Mathf.Sin(z*.006f+phase+stream));
        }
        float main=MapSize*.34f + Mathf.Sin(z*.0032f+phase)*95f + Mathf.Sin(z*.008f+phase*.7f)*38f + Mathf.Sin(z*.014f+phase*.4f)*12f;
        if(stream==0)return main;
        if(stream==1){
            // Tributary bends into the first stream near its downstream end.
            float separation=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.64f,.18f,z/MapSize));
            return main+separation*(235f+Mathf.Sin(z*.004f+phase+2f)*32f);
        }
        return MapSize*.73f+Mathf.Sin(z*.0038f+phase+4f)*85f+Mathf.Sin(z*.009f+phase)*28f;
    }
    Vector2 StreamRange(int stream)
    {
        if(stream==0)return new Vector2(.06f,.92f);
        if(stream==1)return new Vector2(.13f,.66f);
        if(stream==2)return new Vector2(.10f,.86f);
        if(stream==3)return new Vector2(.14f,.34f);
        if(stream==4)return new Vector2(.44f,.62f);
        if(stream==5)return new Vector2(.15f,.36f);
        return new Vector2(.57f,.80f);
    }
    int LakeStream(int lake){return lake==0?0:2;}
    Vector2 LakeCenter(int lake)
    {
        int stream=LakeStream(lake);float z=MapSize*(lake==0?.42f:.63f);
        return new Vector2(StreamCenter(stream,z),z);
    }
    float LakeEdge(int lake,float angle)
    {
        float phase=(seed%100000)*.001f+lake*2f;
        return (lake==0?55f:270f)*(1f+.10f*Mathf.Sin(angle*3f+phase)+.055f*Mathf.Sin(angle*5f-phase)+.025f*Mathf.Sin(angle*9f+phase));
    }
    float LakeMask(int lake,float x,float z)
    {
        Vector2 c=LakeCenter(lake);float dx=x-c.x,dz=(z-c.y)*(lake==0?1.22f:1.55f);
        float radius=LakeEdge(lake,Mathf.Atan2(dz,dx));return SoftMask(radius*.83f,radius+18f,Mathf.Sqrt(dx*dx+dz*dz));
    }
    float StreamEndFactor(int stream,float z)
    {
        Vector2 range=StreamRange(stream);float t=z/MapSize;
        return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(range.x,range.x+.025f,t)) *
            (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(range.y-.025f,range.y,t)));
    }
    float StreamWidth(int stream,float z)
    {
        float phase=(seed%100000)*.001f+stream*3f;
        float baseWidth=stream>=3?2.8f:stream==1?3.8f:stream==2?5.5f:8f;
        return baseWidth*(1f+.22f*Mathf.Sin(z*.006f+phase)+.10f*Mathf.Sin(z*.013f+phase))*StreamEndFactor(stream,z);
    }
    float StreamMask(int stream,float x,float z)
    {
        float ends=StreamEndFactor(stream,z);if(ends<=0f)return 0f;
        float width=StreamWidth(stream,z);return SoftMask(width*.75f,width+35f,Mathf.Abs(x-StreamCenter(stream,z)))*ends;
    }
    float WaterMask(float x,float z)
    {
        float result=0f;for(int i=0;i<StreamCount;i++)result=Mathf.Max(result,StreamMask(i,x,z));
        for(int i=0;i<2;i++)result=Mathf.Max(result,LakeMask(i,x,z));return result;
    }
    float RawStreamSurface(int stream,float z)
    {
        float f=Mathf.Clamp01(z/MapSize)*256f;int a=Mathf.Min(Mathf.FloorToInt(f),255);
        return Mathf.Lerp(streamProfiles[stream,a],streamProfiles[stream,a+1],f-a);
    }
    float StreamSurface(int stream,float z)
    {
        float height=RawStreamSurface(stream,z);
        // Match tributary height to its parent as it reaches the confluence.
        if(stream>=3){int parent=stream<=4?0:2;float join=StreamRange(stream).y*MapSize;
            height=Mathf.Lerp(height,StreamSurface(parent,z),SoftMask(0f,90f,Mathf.Abs(z-join)));}
        if(stream==1)height=Mathf.Lerp(height,StreamSurface(0,z),SoftMask(0f,150f,Mathf.Abs(z-MapSize*.64f)));
        for(int i=0;i<2;i++)if(LakeStream(i)==stream){
            float delta=Mathf.Abs(z-LakeCenter(i).y);height=Mathf.Lerp(height,lakeLevels[i],SoftMask(i==0?55f:210f,i==0?130f:310f,delta));
        }
        return height;
    }
    void PrepareWaterProfiles()
    {
        // Sample the uncarved landscape instead of forcing every river to sea level.
        for(int stream=0;stream<StreamCount;stream++)for(int i=0;i<=256;i++){
            float z=MapSize*i/256f,sum=0f;
            for(int n=-2;n<=2;n++){float q=Mathf.Clamp(z+n*24f,0f,MapSize);sum+=BaseHeightAt(StreamCenter(stream,q),q)*TerrainHeight;}
            streamProfiles[stream,i]=sum/5f-.7f;
        }
        for(int i=0;i<2;i++)lakeLevels[i]=RawStreamSurface(LakeStream(i),LakeCenter(i).y);
    }
    // Stylized small-scale biome patches, not a claim about a real geographic region.
    // x = forest, y = steppe, z = savanna-like open woodland.
    Vector3 BiomeWeights(float x,float z)
    {
        float off=(seed%100000)*.001f;float variation=Noise(x,z,.003f,off+71f);
        Vector2 p=new Vector2(x,z);
        float steppe=SoftMask(90f,370f,Vector2.Distance(p,new Vector2(MapSize*.26f,MapSize*.30f)))*Mathf.Lerp(.72f,1f,variation);
        float savanna=SoftMask(90f,340f,Vector2.Distance(p,new Vector2(MapSize*.74f,MapSize*.22f)))*Mathf.Lerp(.72f,1f,variation);
        float sum=steppe+savanna;if(sum>1f){steppe/=sum;savanna/=sum;}
        return new Vector3(Mathf.Max(0f,1f-steppe-savanna),steppe,savanna);
    }
    TerrainLayer MakeTerrainLayer(string textureName)
    {
        var layer=new TerrainLayer();var atlas=textureName!="snow_ground"&&textureName!="alpine_rock"?Resources.Load<Texture2D>("TextureAtlases/"+textureName+"_atlas"):null;
        var tex=atlas!=null?atlas:Resources.Load<Texture2D>(textureName);
        string realName=textureName=="forest_floor"?"forest_floor":textureName=="steppe_soil"?"dry_ground":null;
        var realColor=realName!=null?Resources.Load<Texture2D>("RealMaterials/"+realName+"/albedo"):null;
        if(realColor!=null){tex=realColor;atlas=null;}
        if(tex==null){terrainTexturesReady=false;Debug.LogWarning("Не найдена текстура рельефа: Resources/"+textureName);}
        layer.diffuseTexture=tex!=null?tex:Texture2D.whiteTexture;
        string normalName=textureName+(atlas!=null?"_atlas":"");
        var normal=realColor!=null?Resources.Load<Texture2D>("RealMaterials/"+realName+"/normal"):Resources.Load<Texture2D>("SurfaceNormals/"+normalName+"_normal");
        if(normal!=null){normal.wrapMode=TextureWrapMode.Repeat;layer.normalMapTexture=normal;layer.normalScale=.45f;}
        layer.diffuseRemapMin=Vector4.zero;
        layer.diffuseRemapMax=tex!=null?Vector4.one:(textureName=="forest_floor"?new Vector4(.26f,.43f,.20f,1f):new Vector4(.54f,.48f,.34f,1f));
        layer.metallic=0;layer.smoothness=0;layer.tileSize=atlas!=null?new Vector2(56,56):new Vector2(14,14);return layer;
    }
    void ApplyTerrainMaterials(TerrainData data)
    {
        terrainTexturesReady=true;
        data.terrainLayers=new[]{MakeTerrainLayer("forest_floor"),MakeTerrainLayer("steppe_soil"),MakeTerrainLayer("savanna_soil"),MakeTerrainLayer("cliff"),MakeTerrainLayer("snow_ground"),MakeTerrainLayer("alpine_rock")};
        data.alphamapResolution=256;int res=data.alphamapResolution;var maps=new float[res,res,6];
        for(int z=0;z<res;z++)for(int x=0;x<res;x++){
            float u=(float)x/(res-1),v=(float)z/(res-1);Vector3 biome=BiomeWeights(u*MapSize,v*MapSize);
            float slope=data.GetSteepness(u,v),height=data.GetInterpolatedHeight(u,v);
            float alpine=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(175f,290f,height));
            float rock=Mathf.Max(Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(22f,45f,slope)),alpine*.75f);
            float summit=0f; // Snow is seasonal everywhere and disappears by spring day ten.
            float bare=1f-summit;
            maps[z,x,0]=biome.x*(1f-rock)*bare;maps[z,x,1]=biome.y*(1f-rock)*bare;
            maps[z,x,2]=biome.z*(1f-rock)*bare;maps[z,x,3]=rock*(1f-alpine)*bare;
            maps[z,x,4]=summit;maps[z,x,5]=rock*alpine*bare;
        }
        seasonalGroundBase=maps;data.SetAlphamaps(0,0,maps);
    }
    float MountainMass(float x,float z,float centerX,float centerZ,float angle,float length,float width,float phase)
    {
        // Broad, warped ridge envelope; the fine noise breaks up a straight ridge line.
        float dx=x-centerX,dz=z-centerZ,c=Mathf.Cos(angle),sn=Mathf.Sin(angle);
        float along=dx*c+dz*sn,across=-dx*sn+dz*c;
        across+=Mathf.Sin(along*.006f+phase)*38f;
        float envelope=SoftMask(.1f,1f,Mathf.Sqrt((along/length)*(along/length)+(across/width)*(across/width)));
        float crags=Noise(x,z,.0035f,phase+53f);
        float ridged=1f-Mathf.Abs(Noise(x,z,.006f,phase+97f)*2f-1f);
        return envelope*Mathf.Clamp01(.56f+.26f*crags+.22f*ridged);
    }
    float BaseHeightAt(float x, float z)
    {
        float off = (seed % 100000) * .001f;
        float n = Noise(x,z,.0015f,off), detail = Noise(x,z,.006f,off+23f);
        float u=x/MapSize, v=z/MapSize;
        // Blend distinct landforms into one continuous world: lowland, plain,
        // hills, upland plateau, mountains and a meandering ravine.
        float lowland=.100f + n*.018f;
        float hills=.13f+n*.12f+detail*.025f;
        float mountainMask=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.30f,.82f,v)) * Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.12f,.60f,u));
        float ridge=1f-Mathf.Abs(Noise(x,z,.0015f,off+37f)*2f-1f);
        float mountains=.18f+Mathf.Pow(ridge,3f)*.34f+detail*.045f;
        float plateauMask=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.48f,.72f,u))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.36f,.57f,v)));
        float plateau=.24f+detail*.014f;
        float h=Mathf.Lerp(lowland,hills,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.05f,.55f,v)));
        h=Mathf.Lerp(h,plateau,plateauMask*.8f);
        h=Mathf.Lerp(h,mountains,mountainMask);
        float ravineX=MapSize*.79f+Mathf.Sin(z*.004f+off)*65f;
        float ravine=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(12f,70f,Mathf.Abs(x-ravineX)));
        h-=ravine*.065f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.15f,.50f,v));
        // Two separated upland massifs keep room for the existing rivers and camp.
        float east=MountainMass(x,z,MapSize*.84f,MapSize*.80f,-.65f,430f,180f,off);
        float west=MountainMass(x,z,MapSize*.13f,MapSize*.80f,.75f,340f,160f,off+17f);
        h+=Mathf.Max(east,west)*.62f;
        // Broad glacial trough with a relatively flat floor, inspired by Lakeland valleys.
        float valleyX=MapSize*.62f+Mathf.Sin(z*.0018f+off)*45f;
        float valleyDistance=Mathf.Abs(x-valleyX);
        float trough=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(100f,255f,valleyDistance));
        float valleyExtent=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.48f,.68f,v));
        h=Mathf.Lerp(h,Mathf.Min(h,.16f+detail*.015f),trough*valleyExtent*.75f);
        return Mathf.Clamp01(h);
    }
    float HeightAt(float x,float z)
    {
        float height=BaseHeightAt(x,z);
        // Only carve a shallow bed relative to each local water surface; a wide,
        // gently blended bank avoids the old deep channel cut to one plane.
        for(int i=0;i<StreamCount;i++){
            float mask=StreamMask(i,x,z);if(mask>0f)height=Mathf.Lerp(height,(StreamSurface(i,z)-1.4f)/TerrainHeight,mask);
        }
        for(int i=0;i<2;i++){
            float mask=LakeMask(i,x,z);if(mask>0f)height=Mathf.Lerp(height,(lakeLevels[i]-1.8f)/TerrainHeight,mask);
        }
        return Mathf.Clamp01(height);
    }
    void CreateWaterSurfaces()
    {
        const int samples=192;
        for(int stream=0;stream<StreamCount;stream++){
            var vertices=new Vector3[(samples+1)*2];var uv=new Vector2[vertices.Length];var triangles=new int[samples*6];Vector2 range=StreamRange(stream);
            for(int i=0;i<=samples;i++){
                float z=MapSize*Mathf.Lerp(range.x,range.y,(float)i/samples), x=StreamCenter(stream,z);
                float tangent=StreamCenter(stream,Mathf.Min(MapSize,z+2f))-StreamCenter(stream,Mathf.Max(0f,z-2f));
                Vector2 side=new Vector2(4f,-tangent).normalized;float width=StreamWidth(stream,z);float y=StreamSurface(stream,z)+.06f;
                vertices[i*2]=new Vector3(x-side.x*width,y,z-side.y*width);vertices[i*2+1]=new Vector3(x+side.x*width,y,z+side.y*width);
                uv[i*2]=new Vector2(0,i*.12f);uv[i*2+1]=new Vector2(width/6f,i*.12f);
                if(i<samples){int a=i*2,k=i*6;triangles[k]=a;triangles[k+1]=a+2;triangles[k+2]=a+1;triangles[k+3]=a+1;triangles[k+4]=a+2;triangles[k+5]=a+3;}
            }
            // Finite-volume water cells follow the generated riverbed.
            var bed=new float[samples+1];for(int i=0;i<bed.Length;i++)bed[i]=vertices[i*2].y-.06f-1.4f;
            float spacing=0f;for(int i=0;i<samples;i++){
                Vector3 a=(vertices[i*2]+vertices[i*2+1])*.5f,b=(vertices[(i+1)*2]+vertices[(i+1)*2+1])*.5f;
                spacing+=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
            }spacing/=samples;
            RiverView view=CreateWaterMesh("Stream "+(stream+1),vertices,uv,triangles);
            view.Flow=new RiverFlow(bed,spacing,1.4f);riverViews.Add(view);
        }
        const int sides=96;
        for(int lake=0;lake<2;lake++){
            var vertices=new Vector3[sides+2];var uv=new Vector2[vertices.Length];var triangles=new int[sides*3];Vector2 c=LakeCenter(lake);
            vertices[0]=new Vector3(c.x,lakeLevels[lake]+.09f,c.y);uv[0]=new Vector2(c.x/14f,c.y/14f);
            for(int i=0;i<=sides;i++){
                float a=i*Mathf.PI*2f/sides,r=LakeEdge(lake,a)*.84f;
                vertices[i+1]=new Vector3(c.x+Mathf.Cos(a)*r,lakeLevels[lake]+.09f,c.y+Mathf.Sin(a)*r/(lake==0?1.22f:1.55f));
                uv[i+1]=new Vector2(vertices[i+1].x/14f,vertices[i+1].z/14f);
                if(i<sides){int k=i*3;triangles[k]=0;triangles[k+1]=i+2;triangles[k+2]=i+1;}
            }
            CreateWaterMesh("Lake "+(lake+1),vertices,uv,triangles);
        }
    }
    RiverView CreateWaterMesh(string objectName,Vector3[] vertices,Vector2[] uv,int[] triangles)
    {
        var mesh=new Mesh();mesh.name=objectName;mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var water=new GameObject(objectName);water.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=water.AddComponent<MeshRenderer>();renderer.sharedMaterial=waterMat;objects.Add(water);mesh.MarkDynamic();
        return new RiverView{Mesh=mesh,Vertices=vertices,BaseVertices=(Vector3[])vertices.Clone(),Renderer=renderer};
    }
    void GenerateWorld()
    {
        ClearBuildPreview();
        if(flowerPatches!=null){var filter=flowerPatches.GetComponent<MeshFilter>();if(filter!=null&&filter.sharedMesh!=null)Destroy(filter.sharedMesh);flowerPatches=null;}
        foreach (var obj in objects) if (obj != null) Destroy(obj); objects.Clear();
        if (terrain != null) { Destroy(terrain.gameObject); Destroy(terrain.terrainData); }
        if (outline != null) Destroy(outline.gameObject);
        foreach(var river in riverViews)if(river.Mesh!=null)Destroy(river.Mesh);riverViews.Clear();riverAccumulator=0f;riverVisualAccumulator=0f;
        foreach(var material in seasonalLeafMaterials.Values)if(material!=null)Destroy(material);
        seasonalLeafMaterials.Clear();seasonalLeafBaseColors.Clear();seasonalBarkBaseColors.Clear();seasonalFallbackCrowns.Clear();fallbackCrownScales.Clear();leafCarpets.Clear();leafCarpetScales.Clear();snowRoofs.Clear();
        seasonalTimer=0f;snowClock=0f;lastSnowStep=-1;
        foreach(var mesh in buildingMeshes)if(mesh!=null)Destroy(mesh);buildingMeshes.Clear();buildings.Clear();buildingMode=-1;era=0;constructionExpanded=false;
        nodes.Clear(); workers.Clear(); random = new WorldRandom(seed);
        stocks.Clear(); stocks[ResourceKind.Berries]=20; stocks[ResourceKind.Water]=20; stocks[ResourceKind.Wood]=10; stocks[ResourceKind.Stone]=10;
        zoneNotificationUntil=0f;zoneCheckAt=0f;
        day=1; dayTime=0; speedIndex=0; health=3; paused=false; finished=false; success=false; hasZone=false;populationExpanded=false;populationScroll=Vector2.zero;selectedResident=null;familyExpanded=false;familyScroll=Vector2.zero;
        TerrainData data = new TerrainData(); data.heightmapResolution=257; data.size=new Vector3(MapSize,TerrainHeight,MapSize);
        PrepareWaterProfiles();
        var heights = new float[257,257];
        for (int z=0;z<257;z++) for (int x=0;x<257;x++) heights[z,x]=HeightAt(x*MapSize/256f,z*MapSize/256f);
        data.SetHeights(0,0,heights);
        BuildMinimap(data);
        ApplyTerrainMaterials(data);
        var terrainObject=Terrain.CreateTerrainGameObject(data); terrain=terrainObject.GetComponent<Terrain>(); terrain.name="Generated terrain"; terrain.heightmapPixelError=5; terrain.basemapDistance=1800f;
        CreateWaterSurfaces();
        camp=Ground(new Vector3(MapSize*.48f,0,MapSize*.45f)); cameraTarget=camp;
        // Cluster woodland and leave the small dry clearings much more open.
        int trees=0;
        for(int i=0;i<4000;i++)
        {
            float x=(float)random.NextDouble()*MapSize,z=(float)random.NextDouble()*MapSize; Vector3 p=Ground(new Vector3(x,0,z));
            if(WaterMask(x,z)>.35f || Vector3.Distance(p,camp)<36f || data.GetSteepness(x/MapSize,z/MapSize)>38f || p.y>260f) continue;
            Vector3 biome=BiomeWeights(x,z);float grove=Noise(x,z,.004f,(seed%100000)*.001f+91f);
            double r=random.NextDouble();
            if(r < biome.x*Mathf.Lerp(.30f,.94f,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.30f,.70f,grove))) + biome.y*.025f + biome.z*.13f && trees<650) { CreateNode(ResourceKind.Wood,p); trees++; }
            else if(r<.82f) CreateNode(ResourceKind.Berries,p);
            else if(r<.92f) CreateNode(ResourceKind.Stone,p);
        }
        // Water tasks are placed on the same generated stream centre lines and lakes.
        for(int stream=0;stream<StreamCount;stream++){
            Vector2 range=StreamRange(stream);
            for(int i=0;i<12;i++){
                float z=MapSize*Mathf.Lerp(range.x+.06f,range.y-.06f,(float)i/11f);
                CreateNode(ResourceKind.Water,new Vector3(StreamCenter(stream,z),StreamSurface(stream,z)+.2f,z));
            }
        }
        for(int i=0;i<2;i++){Vector2 lake=LakeCenter(i);CreateNode(ResourceKind.Water,new Vector3(lake.x,lakeLevels[i]+.2f,lake.y));}
        for(int i=0;i<10;i++) { Vector3 p=Ground(camp+new Vector3((i%5-2f)*12,0,(i/5)*12)); workers.Add(CreatePerson(p,i)); }
        CreateFlowerPatches();
        var campMarker=Primitive(PrimitiveType.Cylinder,camp+Vector3.up*.3f,new Vector3(5,.3f,5),woodMat,"Camp");
        var lineObj=new GameObject("Gathering zone"); outline=lineObj.AddComponent<LineRenderer>(); outline.useWorldSpace=true; outline.positionCount=65; outline.startWidth=2; outline.endWidth=2; outline.sharedMaterial=outlineMat; outline.enabled=false;
        UpdateSeasonVisuals(true);
        message="Нажмите Alt + ПКМ на карте, чтобы указать зону сбора.";
    }
    Vector3 Ground(Vector3 p){ p.x=Mathf.Clamp(p.x,0,MapSize);p.z=Mathf.Clamp(p.z,0,MapSize);p.y=terrain.SampleHeight(p)+terrain.transform.position.y;return p; }
    GameObject Primitive(PrimitiveType type, Vector3 position, Vector3 scale, Material material, string name)
    {
        var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.position=position; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=material;
        var collider=go.GetComponent<Collider>(); if(collider!=null) Destroy(collider); objects.Add(go); return go;
    }
    Mesh MakeConeMesh()
    {
        const int segments=12;
        var vertices=new Vector3[segments*3]; var triangles=new int[segments*3]; var uv=new Vector2[segments*3];
        for(int i=0;i<segments;i++){
            float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;int k=i*3;
            vertices[k]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));vertices[k+1]=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));vertices[k+2]=new Vector3(0,1,0);
            triangles[k]=k;triangles[k+1]=k+2;triangles[k+2]=k+1;
            uv[k]=new Vector2((float)i/segments,0);uv[k+1]=new Vector2((float)(i+1)/segments,0);uv[k+2]=new Vector2((i+.5f)/segments,1);
        }
        var mesh=new Mesh();mesh.name="Procedural fir foliage";mesh.vertices=vertices;mesh.triangles=triangles;mesh.uv=uv;mesh.RecalculateNormals();return mesh;
    }
    Mesh MakeBodyMesh()
    {
        // Shared smooth, UV-mapped organic surface; proportions come from part scale.
        const int rings=24, slices=32; var vertices=new Vector3[(rings+1)*(slices+1)];
        var uv=new Vector2[vertices.Length]; var triangles=new int[rings*slices*6];
        for(int y=0;y<=rings;y++) for(int x=0;x<=slices;x++){
            float v=(float)y/rings,u=(float)x/slices,angle=u*Mathf.PI*2f,polar=v*Mathf.PI;
            int k=y*(slices+1)+x;vertices[k]=new Vector3(Mathf.Sin(polar)*Mathf.Cos(angle),Mathf.Cos(polar),Mathf.Sin(polar)*Mathf.Sin(angle))*.5f;
            uv[k]=new Vector2(u,v);
        }
        int t=0;for(int y=0;y<rings;y++)for(int x=0;x<slices;x++){
            int a=y*(slices+1)+x,b=a+slices+1;triangles[t++]=a;triangles[t++]=a+1;triangles[t++]=b;
            triangles[t++]=a+1;triangles[t++]=b+1;triangles[t++]=b;
        }
        var mesh=new Mesh();mesh.name="Procedural human part";mesh.vertices=vertices;mesh.triangles=triangles;mesh.uv=uv;mesh.RecalculateNormals();return mesh;
    }
    Mesh MakeGarmentMesh()
    {
        // Irregular hem gives the hide wrap a natural outline without modern clothing.
        const int sides=20;var verts=new Vector3[(sides+1)*2];var uv=new Vector2[verts.Length];var tris=new int[sides*6];
        for(int i=0;i<=sides;i++){
            float u=(float)i/sides,a=u*Mathf.PI*2f,c=Mathf.Cos(a),z=Mathf.Sin(a);
            verts[i*2]=new Vector3(c*.19f,.15f,z*.12f);verts[i*2+1]=new Vector3(c*.23f,-.22f-(i%3)*.025f,z*.15f);
            uv[i*2]=new Vector2(u,1);uv[i*2+1]=new Vector2(u,0);
        }
        for(int i=0;i<sides;i++){int k=i*6,a=i*2;tris[k]=a;tris[k+1]=a+2;tris[k+2]=a+1;tris[k+3]=a+1;tris[k+4]=a+2;tris[k+5]=a+3;}
        var mesh=new Mesh();mesh.name="Hide wrap";mesh.vertices=verts;mesh.triangles=tris;mesh.uv=uv;mesh.RecalculateNormals();return mesh;
    }
    Transform ModelPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 offset, Vector3 scale)
    {
        var part=new GameObject(name);part.transform.SetParent(parent,false);part.transform.localPosition=offset;part.transform.localScale=scale;
        part.AddComponent<MeshFilter>().sharedMesh=mesh;part.AddComponent<MeshRenderer>().sharedMaterial=mat;return part.transform;
    }
    Transform Joint(Transform parent,string name,Vector3 position)
    { var joint=new GameObject(name).transform;joint.SetParent(parent,false);joint.localPosition=position;return joint; }
    Worker CreatePerson(Vector3 p,int variant)
    {
        bool child=variant>=8, elder=variant==6||variant==7;float scale = (child ? 0.72f : 1f) * 4f;
        var root=new GameObject(child?"Child":"Inhabitant");root.transform.position=p+Vector3.up*scale;root.transform.localScale=Vector3.one*scale;objects.Add(root);
        Transform body=root.transform;
        bool female=variant%2==1;
        int age=child?random.Next(4,13):(elder?random.Next(45,56):random.Next(18,41));
        var person=Demography.Create(random,female,day-age*SeasonCalendar.DaysPerYear);
        ModelPart(body,"Torso",bodyMesh,skinMat,new Vector3(0,.16f,0),new Vector3(female?.38f:.47f,.62f,female?.24f:.28f));
        ModelPart(body,"Pelvis",bodyMesh,skinMat,new Vector3(0,-.18f,0),new Vector3(.37f,.31f,.25f));
        ModelPart(body,"Head",bodyMesh,skinMat,new Vector3(0,.65f,0),new Vector3(.22f,.29f,.22f));
        Material hair=elder?elderHairMat:hairMat;
        ModelPart(body,"Hair",bodyMesh,hair,new Vector3(0,.71f,-.025f),new Vector3(.235f,.23f,.235f));
        if(female)ModelPart(body,"Long hair",bodyMesh,hair,new Vector3(0,.53f,-.105f),new Vector3(.22f,.40f,.14f));
        if(!female&&!child)ModelPart(body,"Beard",bodyMesh,hair,new Vector3(0,.57f,.075f),new Vector3(.18f,.14f,.13f));
        ModelPart(body,"Left eye",bodyMesh,eyeMat,new Vector3(-.047f,.66f,.102f),new Vector3(.025f,.016f,.012f));
        ModelPart(body,"Right eye",bodyMesh,eyeMat,new Vector3(.047f,.66f,.102f),new Vector3(.025f,.016f,.012f));
        ModelPart(body,"Hide wrap",garmentMesh,humanMat,new Vector3(0,-.17f,0),Vector3.one);
        if(female)ModelPart(body,"Hide top",bodyMesh,humanMat,new Vector3(0,.23f,0),new Vector3(.44f,.28f,.265f));
        var leftArm=Joint(body,"Left shoulder",new Vector3(-.25f,.37f,0));var rightArm=Joint(body,"Right shoulder",new Vector3(.25f,.37f,0));
        var leftLeg=Joint(body,"Left hip",new Vector3(-.10f,-.29f,0));var rightLeg=Joint(body,"Right hip",new Vector3(.10f,-.29f,0));
        foreach(var arm in new[]{leftArm,rightArm}){
            ModelPart(arm,"Upper arm",bodyMesh,skinMat,new Vector3(0,-.14f,0),new Vector3(.12f,.30f,.13f));
            ModelPart(arm,"Forearm",bodyMesh,skinMat,new Vector3(0,-.39f,0),new Vector3(.10f,.27f,.10f));
            ModelPart(arm,"Hand",bodyMesh,skinMat,new Vector3(0,-.54f,0),new Vector3(.10f,.13f,.05f));
        }
        foreach(var leg in new[]{leftLeg,rightLeg}){
            ModelPart(leg,"Thigh",bodyMesh,skinMat,new Vector3(0,-.19f,0),new Vector3(.18f,.42f,.19f));
            ModelPart(leg,"Calf",bodyMesh,skinMat,new Vector3(0,-.53f,0),new Vector3(.13f,.34f,.14f));
            ModelPart(leg,"Foot",bodyMesh,skinMat,new Vector3(0,-.72f,.055f),new Vector3(.12f,.09f,.24f));
        }
        string group=child?(variant%2==0?"boy":"girl"):(variant%2==0?"man":"woman");
        int ordinal=0;foreach(var resident in workers)if(resident.PortraitGroup==group)ordinal++;
        int capacity=child?200:300;
        int portrait=(ordinal*2+(elder?1:0))%capacity;
        var marker=Primitive(PrimitiveType.Sphere,p+Vector3.up*(scale*2f),new Vector3(1.2f,1.2f,1.2f),berryMat,"Pregnancy marker");
        marker.transform.SetParent(body,true);marker.SetActive(false);
        return new Worker{Visual=body,Home=p,Child=child,HeightOffset=scale,Phase=variant*.55f,
            LeftArm=leftArm,RightArm=rightArm,LeftLeg=leftLeg,RightLeg=rightLeg,
            PortraitGroup=group,PortraitIndex=portrait,DisplayNumber=workers.Count+1,ModelVariant=variant,Person=person,PregnancyMarker=marker};
    }
    void AnimateWorker(Worker w,bool moving,float dt)
    {
        w.Phase+=dt*8f;float angle=moving?Mathf.Sin(w.Phase)*25f:0f;
        w.LeftArm.localRotation=Quaternion.Euler(angle,0,0);w.RightArm.localRotation=Quaternion.Euler(-angle,0,0);
        w.LeftLeg.localRotation=Quaternion.Euler(-angle,0,0);w.RightLeg.localRotation=Quaternion.Euler(angle,0,0);
    }
    void CreateNode(ResourceKind kind, Vector3 p)
    {
        GameObject obj=null;
        if(kind==ResourceKind.Wood){
            float height=16f+(float)random.NextDouble()*10f;
            if(detailedTreePrefab!=null){
                // The source prefab has an authored rotation and offset; use its rendered
                // bounds to put its base on the ground at a plausible height.
                obj=new GameObject("Detailed tree");obj.transform.position=p;objects.Add(obj);
                var tree=Instantiate(detailedTreePrefab,obj.transform);tree.transform.localPosition=Vector3.zero;
                tree.transform.localRotation=detailedTreePrefab.transform.localRotation;
                var renderers=tree.GetComponentsInChildren<Renderer>();
                foreach(var renderer in renderers)AssignSeasonalLeaves(renderer);
                if(renderers.Length>0){
                    Bounds bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    float factor=height/Mathf.Max(bounds.size.y,.01f);tree.transform.localScale*=factor;
                    bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    tree.transform.position+=new Vector3(p.x-bounds.center.x,p.y-bounds.min.y,p.z-bounds.center.z);
                    // A simple distant representation; the detailed imported tree remains LOD0.
                    var farTrunk=Primitive(PrimitiveType.Cylinder,p+Vector3.up*(height*.25f),new Vector3(1.5f,height*.25f,1.5f),woodMat,"Tree LOD trunk");
                    farTrunk.transform.SetParent(obj.transform,true);
                    var farLeaves=new GameObject("Tree LOD foliage");farLeaves.transform.position=p+Vector3.up*(height*.28f);
                    farLeaves.transform.localScale=new Vector3(height*.30f,height*.72f,height*.30f);farLeaves.transform.SetParent(obj.transform,true);
                    seasonalFallbackCrowns.Add(farLeaves.transform);fallbackCrownScales.Add(farLeaves.transform.localScale);
                    farLeaves.AddComponent<MeshFilter>().sharedMesh=foliageMesh;var farRenderer=farLeaves.AddComponent<MeshRenderer>();farRenderer.sharedMaterial=grassMat;
                    var lod=obj.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.08f,renderers),new LOD(.012f,new Renderer[]{farTrunk.GetComponent<Renderer>(),farRenderer})});lod.RecalculateBounds();
                    obj.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360f,0);
                }
            }else{
                // Keep the prototype usable if the separately imported prefab is unavailable.
                obj=Primitive(PrimitiveType.Cylinder,p+Vector3.up*(height*.27f),new Vector3(1.5f,height*.27f,1.5f),woodMat,"Fir trunk");
                for(int i=0;i<4;i++){
                    var crown=new GameObject("Fir needle layer");crown.transform.position=p+Vector3.up*(height*(.24f+i*.15f));
                    crown.transform.localScale=new Vector3(5.8f-i*.95f,height*.38f,5.8f-i*.95f);
                    crown.AddComponent<MeshFilter>().sharedMesh=foliageMesh;crown.AddComponent<MeshRenderer>().sharedMaterial=grassMat;
                    crown.transform.SetParent(obj.transform,true);
                    seasonalFallbackCrowns.Add(crown.transform);fallbackCrownScales.Add(crown.transform.localScale);
                }
            }
            if(obj!=null){
                var carpet=Primitive(PrimitiveType.Cylinder,p+Vector3.up*.12f,new Vector3(height*.34f,.04f,height*.34f),fallenLeavesMat,"Fallen leaves");
                carpet.transform.SetParent(obj.transform,true);carpet.SetActive(false);leafCarpets.Add(carpet);leafCarpetScales.Add(carpet.transform.localScale);
            }
        }
        else if(kind==ResourceKind.Berries) obj=Primitive(PrimitiveType.Sphere,p+Vector3.up*1.5f,new Vector3(4,3,4),berryMat,"Berry bush");
        else if(kind==ResourceKind.Stone) {
            // The original scan is 66k triangles; limit its use until LODs are authored.
            int sample=(Mathf.FloorToInt(p.x)*31+Mathf.FloorToInt(p.z)*17)&15;
            if(scannedBoulderPrefab!=null && sample==0){
                obj=Instantiate(scannedBoulderPrefab,p,Quaternion.Euler(0f,(sample+p.x+p.z)%360f,0f));
                obj.name="Scanned boulder";obj.transform.localScale=Vector3.one*2.5f;
                foreach(var renderer in obj.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=scannedBoulderMat;
            } else obj=Primitive(PrimitiveType.Sphere,p+Vector3.up*1.5f,new Vector3(4,3,3),rockMat,"Stone");
        }
        nodes.Add(new ResourceNode{Position=p,Kind=kind,Amount=kind==ResourceKind.Water?int.MaxValue:24,Visual=obj});
    }
    void Update()
    {
        if(inMenu || terrain==null) { draggingMap=false; return; }
        CameraControls();
        UpdateBuildPreview();
        if(!paused&&!finished&&buildingMode>=0&&Input.GetMouseButtonDown(0)&&!PointerOverUI()){
            RaycastHit buildHit;
            if(Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition),out buildHit,5000f)&&buildHit.collider.GetComponent<TerrainCollider>()!=null)
                {if(buildingMode==100)StartUpgrade(buildHit.point);else PlaceConstruction(buildHit.point);}
        }
        if(!paused && !finished && buildingMode<0 && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) && Input.GetMouseButtonDown(1) && !PointerOverUI())
        {
            RaycastHit hit; if(Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition),out hit,5000f) && hit.collider.GetComponent<TerrainCollider>()!=null) SetZone(hit.point);
        }
        if(Input.GetKeyDown(KeyCode.Escape)){if(buildingMode>=0){buildingMode=-1;message="Строительство отменено.";}else paused=!paused;}
        if(buildingMode<0 || buildingMode==100)ClearBuildPreview();
        if(paused||finished){autoSaveTimer+=Time.unscaledDeltaTime;if(autoSaveTimer>=30f){autoSaveTimer=0f;SaveGame(false);}return;}
        float dt=Time.deltaTime*GameSpeeds[speedIndex]; dayTime+=dt;
        UpdateRiverSimulation(dt);
        snowClock+=dt;seasonalTimer+=dt;if(seasonalTimer>=1f){seasonalTimer=0f;UpdateSeasonVisuals(false);}
        foreach(var worker in workers) UpdateWorker(worker,dt);
        CheckZoneDepletion();
        while(dayTime>=DaySeconds&&!finished){dayTime-=DaySeconds;EndDay();}
        autoSaveTimer+=Time.unscaledDeltaTime;if(autoSaveTimer>=30f){autoSaveTimer=0f;SaveGame(false);}
    }
    void UpdateRiverSimulation(float dt)
    {
        // Bounded fixed steps maintain a stable, frame-rate-independent simulation.
        const float step=.1f;riverAccumulator+=Mathf.Min(dt,.4f);riverVisualAccumulator+=dt;
        while(riverAccumulator>=step){foreach(var river in riverViews)river.Flow.Step(step);riverAccumulator-=step;}
        if(riverVisualAccumulator<.2f)return;
        riverVisualAccumulator=0f;
        foreach(var river in riverViews){
            for(int i=0;i<river.Flow.Count;i++){
                int left=i*2,right=left+1;float y=river.Flow.Surface(i)+.06f;
                float wet=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.01f,.2f,river.Flow.Depth(i)));
                Vector3 middle=(river.BaseVertices[left]+river.BaseVertices[right])*.5f;
                river.Vertices[left]=Vector3.Lerp(middle,river.BaseVertices[left],wet);
                river.Vertices[right]=Vector3.Lerp(middle,river.BaseVertices[right],wet);
                river.Vertices[left].y=y;river.Vertices[right].y=y;
            }
            river.Mesh.vertices=river.Vertices;river.Mesh.RecalculateNormals();river.Mesh.RecalculateBounds();

        }
    }
    float UIScale { get { return Mathf.Clamp(Mathf.Min(Screen.width/1280f,Screen.height/800f)*1.12f,.75f,2f); } }
    const float LeftScale=1f/1.5f;
    float UIWidth { get { return Screen.width/UIScale; } }
    float UIHeight { get { return Screen.height/UIScale; } }
    Rect MainPanelRect(){return new Rect(10,10,300,410);}
    Rect MinimapRect()
    {
        float size=Mathf.Clamp(UIWidth*.20f,140f,220f);
        return new Rect(UIWidth-size-10f,10f,size,size);
    }
    Rect TimelineRect()
    {
        Rect map=MinimapRect();return new Rect(map.x,map.yMax+6f,map.width,90f);
    }
    bool PointerOverUI()
    {
        Vector3 p=Input.mousePosition;Vector2 guiPoint=new Vector2(p.x/UIScale,(Screen.height-p.y)/UIScale);
        Vector2 leftPoint=guiPoint/LeftScale;
        return (ZoneNotificationActive()&&ZoneNotificationRect().Contains(guiPoint))||MainPanelRect().Contains(leftPoint)||MinimapRect().Contains(guiPoint)||TimelineRect().Contains(guiPoint)
            ||PopulationTabRect().Contains(leftPoint)||(populationExpanded&&PopulationPanelRect().Contains(leftPoint))
            ||(selectedResident!=null&&ResidentPanelRect().Contains(leftPoint))||ConstructionTabRect().Contains(leftPoint)
            ||(constructionExpanded&&ConstructionPanelRect().Contains(leftPoint));
    }
    bool CursorPointOnDragPlane(float height,out Vector3 point)
    {
        var plane=new Plane(Vector3.up,new Vector3(0f,height,0f));
        Ray ray=cam.ScreenPointToRay(Input.mousePosition);float enter;
        if(plane.Raycast(ray,out enter)){point=ray.GetPoint(enter);return true;}
        point=Vector3.zero;return false;
    }
    void CameraControls()
    {
        float dt=Time.unscaledDeltaTime;float speed=distance*.6f*dt;
        Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward,right=Quaternion.Euler(0,yaw,0)*Vector3.right;
        cameraTarget+=(forward*Input.GetAxisRaw("Vertical")+right*Input.GetAxisRaw("Horizontal"))*speed;
        if(Input.GetMouseButton(2)){yaw+=Input.GetAxis("Mouse X")*3;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*3,25,80);}
        if(!PointerOverUI())distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*distance*.1f,60,900);
        ClampCameraTarget();ApplyCameraTransform();
        // A drag begun on the UI cannot move the map. The initial world point
        // stays under the pointer until release, independent of zoom and yaw.
        if(buildingMode<0 && Input.GetMouseButtonDown(0) && !PointerOverUI()){
            dragPlaneHeight=cameraTarget.y;
            draggingMap=CursorPointOnDragPlane(dragPlaneHeight,out dragAnchor);
        }
        if(!Input.GetMouseButton(0))draggingMap=false;
        if(draggingMap){
            Vector3 underCursor;
            if(CursorPointOnDragPlane(dragPlaneHeight,out underCursor)){
                Vector3 delta=dragAnchor-underCursor;cameraTarget+=new Vector3(delta.x,0f,delta.z);
                ClampCameraTarget();ApplyCameraTransform();
            }
        }
    }
    void ClampCameraTarget()
    {
        cameraTarget.x=Mathf.Clamp(cameraTarget.x,0,MapSize);cameraTarget.z=Mathf.Clamp(cameraTarget.z,0,MapSize);cameraTarget.y=Ground(cameraTarget).y;
    }
    void ApplyCameraTransform()
    {
        Quaternion rotation=Quaternion.Euler(pitch,yaw,0);cam.transform.position=cameraTarget-rotation*Vector3.forward*distance;cam.transform.rotation=rotation;
    }
    void SetZone(Vector3 p)
    {
        int size=ZoneSizes[zoneIndex]; int cx=Mathf.FloorToInt(p.x/CellSize), cz=Mathf.FloorToInt(p.z/CellSize);
        zoneX=Mathf.Clamp(cx-size/2,0,GridSize-size); zoneZ=Mathf.Clamp(cz-size/2,0,GridSize-size); hasZone=true;
        float x=zoneX*CellSize,z=zoneZ*CellSize, side=size*CellSize;
        // Sample all four sides so the outline follows uneven ground.
        var points=new Vector3[65];
        for(int i=0;i<=64;i++){
            int edge=Mathf.Min(i/16,3);float t=(i-edge*16)/16f;
            float px=edge==0?x+side*t:edge==1?x+side:edge==2?x+side*(1-t):x;
            float pz=edge==0?z:edge==1?z+side*t:edge==2?z+side:z+side*(1-t);
            points[i]=Ground(new Vector3(px,0,pz));points[i].y+=3f;
        }
        outline.SetPositions(points);outline.enabled=false;zoneCheckAt=Time.unscaledTime+1f;
        message="Зона создана. Жители самостоятельно выбирают ресурсы.";
    }
    bool InZone(ResourceNode n){return hasZone && n.Position.x>=zoneX*CellSize && n.Position.x<(zoneX+ZoneSizes[zoneIndex])*CellSize && n.Position.z>=zoneZ*CellSize && n.Position.z<(zoneZ+ZoneSizes[zoneIndex])*CellSize;}
    bool ZoneNotificationActive(){return zoneNotificationUntil>Time.unscaledTime;}
    Rect ZoneNotificationRect(){return new Rect((UIWidth-330f)*.5f,20f,330f,48f);}
    void CheckZoneDepletion()
    {
        if(!hasZone||Time.unscaledTime<zoneCheckAt)return;
        zoneCheckAt=Time.unscaledTime+1f;
        // Reserved nodes still count, including a worker currently carrying their last load.
        foreach(var node in nodes)if(InZone(node)&&node.Amount>0)return;
        exhaustedZonePosition=Ground(new Vector3((zoneX+ZoneSizes[zoneIndex]*.5f)*CellSize,0,(zoneZ+ZoneSizes[zoneIndex]*.5f)*CellSize));
        hasZone=false;if(outline!=null)outline.enabled=false;
        zoneNotificationUntil=Time.unscaledTime+20f;
        message="";
    }
    bool SiteHasBuilder(Building site,Worker except)
    {
        foreach(var worker in workers)if(worker!=except && worker.BuildTarget==site)return true;
        return false;
    }
    // Local collision avoidance, not full pathfinding. Each short segment is checked
    // against other residents so a long frame cannot tunnel through another body.
    Vector2 MoveResident(Worker worker,Vector2 target,float distance)
    {
        Vector3 world=worker.Visual.position;Vector2 current=new Vector2(world.x,world.z);
        int steps=Mathf.Clamp(Mathf.CeilToInt(distance),1,64);float stride=distance/steps;
        for(int step=0;step<steps;step++){
            Vector2 delta=target-current;if(delta.sqrMagnitude<.0001f)break;
            Vector2 forward=delta.normalized;bool moved=false;
            foreach(float turn in AvoidanceTurns){
                float angle=turn*Mathf.Deg2Rad;Vector2 dir=new Vector2(forward.x*Mathf.Cos(angle)-forward.y*Mathf.Sin(angle),forward.x*Mathf.Sin(angle)+forward.y*Mathf.Cos(angle));
                Vector2 next=current+dir*Mathf.Min(stride,delta.magnitude);
                next=new Vector2(Mathf.Clamp(next.x,0f,MapSize),Mathf.Clamp(next.y,0f,MapSize));bool clear=true;
                foreach(var other in workers){
                    if(other==worker||other.Visual==null)continue;
                    Vector2 q=new Vector2(other.Visual.position.x,other.Visual.position.z);
                    float before=Vector2.Distance(current,q),after=Vector2.Distance(next,q);
                    Vector2 segment=next-current;float t=segment.sqrMagnitude<.0001f?0f:Mathf.Clamp01(Vector2.Dot(q-current,segment)/segment.sqrMagnitude);
                    float closest=Vector2.Distance(current+t*segment,q);
                    if(before<3.6f ? after<before+.001f : closest<3.6f){clear=false;break;}
                }
                if(clear){current=next;moved=true;break;}
            }
            if(!moved)break;
        }
        return current;
    }
    void UpdateWorker(Worker w,float dt)
    {
        if(w.BuildTarget!=null){
            if(w.BuildTarget.Priority==0||(w.BuildTarget.Complete&&!w.BuildTarget.Upgrading))w.BuildTarget=null;
            else{UpdateBuilder(w,dt);return;}
        }
        if(w.Target==null)
        {
            if(!w.Child){
                Building bestSite=null;float nearest=float.MaxValue;int bestPriority=0;
                foreach(var site in buildings)if((!site.Complete||site.Upgrading)&&site.Priority>0&&!SiteHasBuilder(site,w)){
                    float d=(site.Position-w.Visual.position).sqrMagnitude;
                    if(CampTaskRules.IsPreferred(site.Priority,d,bestPriority,nearest)){nearest=d;bestPriority=site.Priority;bestSite=site;}
                }
                if(bestSite!=null){w.BuildTarget=bestSite;UpdateBuilder(w,dt);return;}
            }
            ResourceNode best=null;float bestDist=float.MaxValue;
            foreach(var node in nodes) if(InZone(node)&&!node.Reserved&&node.Amount>0&&(!w.Child||node.Kind==ResourceKind.Berries)){float d=(node.Position-w.Visual.position).sqrMagnitude;if(d<bestDist){best=node;bestDist=d;}}
            if(best==null){AnimateWorker(w,false,dt);return;}w.Target=best;best.Reserved=true;w.Work=0;w.Returning=false;
        }
        Vector3 target=w.Returning?w.Home:w.Target.Position; Vector3 p=w.Visual.position; Vector2 planar=MoveResident(w,new Vector2(target.x,target.z),12f*dt);
        Vector3 next=Ground(new Vector3(planar.x,0,planar.y));next.y+=w.HeightOffset;w.Visual.position=next;
        Vector3 facing=new Vector3(target.x-p.x,0,target.z-p.z);if(facing.sqrMagnitude>.1f)w.Visual.rotation=Quaternion.LookRotation(facing);
        AnimateWorker(w,Vector2.Distance(planar,new Vector2(target.x,target.z))>2f,dt);
        if(Vector2.Distance(planar,new Vector2(target.x,target.z))>2f)return;
        if(!w.Returning){w.Work+=dt;if(w.Work>=3f)w.Returning=true;}
        else{int bonus=ConstructionRules.HaulBonus((int)w.Target.Kind,HasCompletedBuilding(2),HasCompletedBuilding(4),
                HasCompletedBuilding(5),HasCompletedBuilding(6),HasCompletedBuilding(7));
            int amount=Mathf.Min(4+bonus,w.Target.Amount);stocks[w.Target.Kind]+=amount;if(w.Target.Kind!=ResourceKind.Water)w.Target.Amount-=amount;w.Target.Reserved=false;if(w.Target.Amount<=0&&w.Target.Visual!=null)w.Target.Visual.SetActive(false);w.Target=null;}
    }
    void EndDay()
    {
        int need=workers.Count*2;bool shortage=stocks[ResourceKind.Berries]<need||stocks[ResourceKind.Water]<need;
        stocks[ResourceKind.Berries]=Mathf.Max(0,stocks[ResourceKind.Berries]-need);stocks[ResourceKind.Water]=Mathf.Max(0,stocks[ResourceKind.Water]-need);
        if(shortage){health--;message="Не хватает еды или воды.";}else if(health<3)health++;day++;
        UpdateDemography();
        if(health<=0){finished=true;success=false;message="Община не справилась. Создайте новый мир и попробуйте снова.";}
        else if(!success&&day>=5&&stocks[ResourceKind.Berries]>=30&&stocks[ResourceKind.Water]>=20){success=true;message="Община пережила первые дни! Можно продолжать игру.";}
    }
    bool ValidBuildSite(Vector3 position)
    {
        float nearest=Vector2.Distance(new Vector2(position.x,position.z),new Vector2(camp.x,camp.z));
        foreach(var site in buildings)nearest=Mathf.Min(nearest,Vector2.Distance(new Vector2(position.x,position.z),new Vector2(site.Position.x,site.Position.z)));
        foreach(var node in nodes)if(node.Visual!=null&&node.Visual.activeInHierarchy)
            nearest=Mathf.Min(nearest,Vector2.Distance(new Vector2(position.x,position.z),new Vector2(node.Position.x,node.Position.z)));
        float slope=terrain.terrainData.GetSteepness(position.x/MapSize,position.z/MapSize);
        return ConstructionRules.SiteAllowed(position.x,position.z,MapSize,slope,WaterMask(position.x,position.z),nearest);
    }
    void PlaceConstruction(Vector3 position)
    {
        if(!ValidBuildSite(position)){
            message="Место занято, слишком крутое или рядом с водой. Выберите другое.";return;
        }
        if(!ConstructionRules.CanAfford(stocks[ResourceKind.Wood],stocks[ResourceKind.Stone])){
            message="Недостаточно дерева или камня.";buildingMode=-1;return;
        }
        stocks[ResourceKind.Wood]-=ConstructionRules.WoodCost;stocks[ResourceKind.Stone]-=ConstructionRules.StoneCost;
        var marker=Primitive(PrimitiveType.Cylinder,position+Vector3.up*.12f,new Vector3(9f,.10f,9f),outlineMat,"Construction site");
        buildings.Add(new Building{Position=Ground(position),Type=buildingMode,Level=era,Site=marker});
        buildingMode=-1;message="Площадка создана. Один свободный взрослый займётся стройкой.";
    }
    void ClearBuildPreview()
    {
        foreach(var obj in previewObjects){objects.Remove(obj);if(obj!=null)Destroy(obj);}
        foreach(var mesh in previewMeshes){buildingMeshes.Remove(mesh);if(mesh!=null)Destroy(mesh);}
        previewObjects.Clear();previewMeshes.Clear();buildPreview=null;previewType=-1;previewEra=-1;
    }
    void UpdateBuildPreview()
    {
        if(buildingMode<0||buildingMode>ConstructionRules.MaxBuildingType||paused||finished||PointerOverUI()){
            if(buildPreview!=null)buildPreview.SetActive(false);return;
        }
        RaycastHit hit;
        if(!Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition),out hit,5000f)||hit.collider.GetComponent<TerrainCollider>()==null){
            if(buildPreview!=null)buildPreview.SetActive(false);return;
        }
        if(buildPreview==null||previewType!=buildingMode||previewEra!=era){
            ClearBuildPreview();int firstObject=objects.Count,firstMesh=buildingMeshes.Count;
            buildPreview=MakeEraBuilding(Ground(hit.point),buildingMode,era);previewType=buildingMode;previewEra=era;
            for(int i=firstObject;i<objects.Count;i++)previewObjects.Add(objects[i]);
            for(int i=firstMesh;i<buildingMeshes.Count;i++)previewMeshes.Add(buildingMeshes[i]);
            foreach(var collider in buildPreview.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var snow in buildPreview.GetComponentsInChildren<SeasonSnowRoof>(true)){snow.SetSnow(0f);Destroy(snow);}
            if(previewMaterial==null){
                var shader=Shader.Find("Standard");if(shader==null)shader=Shader.Find("Diffuse");previewMaterial=new Material(shader);
                if(previewMaterial.HasProperty("_Mode")){
                    previewMaterial.SetFloat("_Mode",3);previewMaterial.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
                    previewMaterial.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);previewMaterial.SetInt("_ZWrite",0);
                    previewMaterial.DisableKeyword("_ALPHATEST_ON");previewMaterial.EnableKeyword("_ALPHABLEND_ON");
                    previewMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");previewMaterial.renderQueue=3000;
                }
            }
            foreach(var renderer in buildPreview.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=previewMaterial;
        }
        buildPreview.SetActive(true);buildPreview.transform.position=Ground(hit.point);
        bool allowed=ValidBuildSite(hit.point)&&ConstructionRules.CanAfford(stocks[ResourceKind.Wood],stocks[ResourceKind.Stone]);
        previewMaterial.color=allowed?new Color(.35f,1f,.55f,.48f):new Color(1f,.25f,.20f,.48f);
    }
    void UpdateBuilder(Worker w,float dt)
    {
        Building site=w.BuildTarget;Vector3 p=w.Visual.position;
        Vector2 target=new Vector2(site.Position.x,site.Position.z);
        Vector2 planar=MoveResident(w,target,12f*dt);
        Vector3 next=Ground(new Vector3(planar.x,0,planar.y));next.y+=w.HeightOffset;w.Visual.position=next;
        Vector3 facing=new Vector3(target.x-p.x,0,target.y-p.z);if(facing.sqrMagnitude>.1f)w.Visual.rotation=Quaternion.LookRotation(facing);
        bool moving=Vector2.Distance(planar,target)>5f;AnimateWorker(w,moving,dt);if(moving)return;
        site.Work+=dt*(HasCompletedBuilding(3)?1.25f:1f);
        if(site.Work>=ConstructionRules.RequiredWork&&(!site.Complete||site.Upgrading)){
            if(site.Upgrading){if(site.Structure!=null)Destroy(site.Structure);site.Level++;site.Upgrading=false;}
            site.Complete=true;if(site.Site!=null)site.Site.SetActive(false);
            site.Structure=MakeEraBuilding(site.Position,site.Type,site.Level);
            message="Постройка готова: "+SocietyProgress.Names[site.Level]+".";
        }
        if(site.Complete&&!site.Upgrading)w.BuildTarget=null;
    }
    void StartUpgrade(Vector3 position)
    {
        Building closest=null;float distance=12f;
        foreach(var site in buildings){float d=Vector2.Distance(new Vector2(position.x,position.z),new Vector2(site.Position.x,site.Position.z));
            if(site.Complete&&!site.Upgrading&&site.Level<era&&d<distance){closest=site;distance=d;}}
        if(closest==null){message="Рядом нет доступной для улучшения постройки.";return;}
        if(!ConstructionRules.CanAfford(stocks[ResourceKind.Wood],stocks[ResourceKind.Stone])){message="Недостаточно дерева или камня.";buildingMode=-1;return;}
        stocks[ResourceKind.Wood]-=ConstructionRules.WoodCost;stocks[ResourceKind.Stone]-=ConstructionRules.StoneCost;
        closest.Upgrading=true;closest.Work=0;buildingMode=-1;
        message="Улучшение начато: старое здание останется до окончания работ.";
    }
    int CountBuildings(int type,int level)
    {
        int count=0;foreach(var b in buildings)if(b.Complete&&!b.Upgrading&&b.Level==level&&b.Type==type)count++;return count;
    }
    bool HasCompletedBuilding(int type)
    {
        foreach(var b in buildings)if(b.Complete&&b.Type==type)return true;return false;
    }
    int HomesInCurrentEra(){return CountBuildings(0,era)+CountBuildings(1,era);}
    void AdvanceEra()
    {
        if(paused||finished){message="Снимите паузу для развития.";return;}
        if(!SocietyProgress.CanAdvance(era,HomesInCurrentEra(),CountBuildings(2,era),CountBuildings(3,era),
            stocks[ResourceKind.Wood],stocks[ResourceKind.Stone],stocks[ResourceKind.Berries],stocks[ResourceKind.Water])){
            message="Нужны два жилища, склад, мастерская текущей эпохи и запасы.";return;}
        stocks[ResourceKind.Wood]-=SocietyProgress.WoodCost(era);stocks[ResourceKind.Stone]-=SocietyProgress.StoneCost(era);era++;
        message="Доступны постройки эпохи: "+SocietyProgress.Names[era]+". Старые здания сохранены.";
    }
    GameObject MakeUtilityBuilding(Vector3 position,int type,int level)
    {
        // Purpose-specific parts are hand-generated prototype geometry, not scanned models.
        if(type>=5)return MakeOutdoorWorkplace(position,type,level);
        var root=level==0?new GameObject(type==2?"Early store":type==3?"Early workshop":"Early hearth"):
            MakeEraBuilding(position,0,level);
        if(level==0){root.transform.position=position;objects.Add(root);}
        if(type==4){
            var ash=Primitive(PrimitiveType.Cylinder,position+Vector3.up*.08f,new Vector3(4,.08f,4),ashMat,"Ash bed");ash.transform.SetParent(root.transform,true);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12f;var rock=Primitive(PrimitiveType.Sphere,position+new Vector3(Mathf.Cos(a)*2f,.35f,Mathf.Sin(a)*2f),new Vector3(.8f,.65f,.7f),rockMat,"Hearth stone");rock.transform.SetParent(root.transform,true);
            }
            for(int i=0;i<3;i++){
                var log=Primitive(PrimitiveType.Cylinder,position+new Vector3((i-1)*.5f,.22f,0),new Vector3(.3f,1f,.3f),splitTimberMat,"Hearth wood");
                log.transform.rotation=Quaternion.Euler(90,i*35,0);log.transform.SetParent(root.transform,true);
            }
        }else if(type==2){
            for(int i=0;i<3;i++){
                var log=Primitive(PrimitiveType.Cylinder,position+new Vector3((i-1)*1.2f,.45f,-5.1f),new Vector3(.6f,1.7f,.6f),splitTimberMat,"Stored timber");
                log.transform.rotation=Quaternion.Euler(0,0,90);log.transform.SetParent(root.transform,true);
            }
        }else{
            var table=Primitive(PrimitiveType.Cube,position+new Vector3(0,1.2f,-5.5f),new Vector3(3,.25f,1.4f),splitTimberMat,"Work surface");table.transform.SetParent(root.transform,true);
            for(int i=-1;i<=1;i+=2){var leg=Primitive(PrimitiveType.Cylinder,position+new Vector3(i*1.1f,.6f,-5.5f),new Vector3(.22f,.6f,.22f),woodMat,"Work support");leg.transform.SetParent(root.transform,true);}
            var stone=Primitive(PrimitiveType.Sphere,position+new Vector3(.5f,1.45f,-5.5f),new Vector3(.6f,.3f,.5f),rockMat,"Working stone");stone.transform.SetParent(root.transform,true);
        }
        return root;
    }
    GameObject AddWorkPart(GameObject root,PrimitiveType primitive,Vector3 localPosition,Vector3 scale,Material material,string name)
    {
        var part=Primitive(primitive,root.transform.position+localPosition,scale,material,name);
        part.transform.SetParent(root.transform,true);return part;
    }
    GameObject MakeOutdoorWorkplace(Vector3 position,int type,int level)
    {
        // Reusable practical equipment; later-era forms remain provisional.
        var root=new GameObject(type==5?"Water carriers":type==6?"Drying rack":"Stone knapping area");
        root.transform.position=position;objects.Add(root);
        AddWorkPart(root,PrimitiveType.Cylinder,new Vector3(0,.10f,0),new Vector3(7f,.08f,6f),packedEarthMat,"Compacted working ground");
        if(type==5){
            // Hide containers suspended from a timber carrier.
            for(int i=-1;i<=1;i+=2){
                AddWorkPart(root,PrimitiveType.Cylinder,new Vector3(i*2.5f,1.6f,0),new Vector3(.25f,1.6f,.25f),splitTimberMat,"Carrier post");
                AddWorkPart(root,PrimitiveType.Sphere,new Vector3(i*1.15f,1.5f,0),new Vector3(1.1f,1.5f,.8f),shelterHideMat,"Water skin");
            }
            var beam=AddWorkPart(root,PrimitiveType.Cylinder,new Vector3(0,3.15f,0),new Vector3(.22f,2.65f,.22f),splitTimberMat,"Carrier beam");beam.transform.rotation=Quaternion.Euler(0,0,90);
            AddWorkPart(root,PrimitiveType.Cube,new Vector3(0,.16f,1.6f),new Vector3(3.8f,.1f,1.2f),reedsMat,"Woven mat");
        }else if(type==6){
            for(int i=-1;i<=1;i+=2)AddWorkPart(root,PrimitiveType.Cylinder,new Vector3(i*2.6f,1.6f,0),new Vector3(.24f,1.6f,.24f),splitTimberMat,"Rack post");
            for(int j=0;j<2;j++){
                var beam=AddWorkPart(root,PrimitiveType.Cylinder,new Vector3(0,2.3f+j*.75f,0),new Vector3(.18f,2.7f,.18f),splitTimberMat,"Rack rail");beam.transform.rotation=Quaternion.Euler(0,0,90);
            }
            for(int i=-1;i<=1;i++){
                AddWorkPart(root,PrimitiveType.Cube,new Vector3(i*1.35f,2.2f,0),new Vector3(1.1f,.08f,1.0f),reedsMat,"Drying mat");
                for(int j=-1;j<=1;j++)AddWorkPart(root,PrimitiveType.Sphere,new Vector3(i*1.35f+j*.28f,2.33f,0),new Vector3(.22f,.20f,.22f),berryMat,"Drying berries");
            }
            AddWorkPart(root,PrimitiveType.Cube,new Vector3(-2.65f,1.2f,0),new Vector3(.08f,1.3f,1f),furMat,"Hide windbreak");
        }else{
            AddWorkPart(root,PrimitiveType.Cylinder,new Vector3(0,.14f,0),new Vector3(4.4f,.08f,4.4f),reedsMat,"Working mat");
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI*2/6f;
                AddWorkPart(root,PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*1.6f,.25f,Mathf.Sin(a)*1.6f),new Vector3(.6f,.35f,.45f),rockMat,"Stone blank");
            }
            AddWorkPart(root,PrimitiveType.Sphere,new Vector3(0,.45f,0),new Vector3(1.3f,.65f,1.0f),rockMat,"Working stone");
        }
        return root;
    }
    GameObject MakeEraBuilding(Vector3 position,int type,int level)
    {
        if(type>=2)return MakeUtilityBuilding(position,type,level);
        if(level==0)return MakeShelter(position,type);
        // Placeholder reconstructions. They are intentionally identified as
        // prototypes, not photorealistic or verified archaeological models.
        var root=new GameObject(SocietyProgress.Names[level]+" building");root.transform.position=position;objects.Add(root);
        bool round=level==2||level==3;float wallHeight=level==6?6f:3.6f;
        Material wall=level==5?brickMat:level==6?concreteMat:level==4?stoneWallMat:daubMat;
        var body=Primitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube,position+Vector3.up*(wallHeight*.5f),
            round?new Vector3(9f,wallHeight*.5f,9f):new Vector3(9f,wallHeight,8f),wall,"Building walls");body.transform.SetParent(root.transform,true);
        if(level<=4){
            Mesh roofMesh=round?foliageMesh:MakeGableRoof();
            var roof=new GameObject("Roof");roof.transform.SetParent(root.transform,false);
            roof.transform.localPosition=Vector3.up*wallHeight;roof.transform.localScale=round?new Vector3(5f,3.4f,5f):Vector3.one;
            roof.AddComponent<MeshFilter>().sharedMesh=roofMesh;roof.AddComponent<MeshRenderer>().sharedMaterial=shelterThatchMat;
            var snow=roof.AddComponent<SeasonSnowRoof>();snow.SetSnow(snowAmount);
        }else{
            var roof=Primitive(PrimitiveType.Cube,position+Vector3.up*(wallHeight+.2f),new Vector3(9.4f,.4f,8.4f),level==5?stoneWallMat:concreteMat,"Flat roof");
            roof.transform.SetParent(root.transform,true);var snow=roof.AddComponent<SeasonSnowRoof>();snow.SetSnow(snowAmount);
        }
        var door=Primitive(PrimitiveType.Cube,position+new Vector3(0,1.25f,round?-4.53f:-4.03f),new Vector3(1.4f,2.5f,.12f),woodMat,"Door");door.transform.SetParent(root.transform,true);
        if(level>=4){
            for(int i=-1;i<=1;i+=2){var window=Primitive(PrimitiveType.Cube,position+new Vector3(i*2.5f,wallHeight*.62f,round?-4.53f:-4.03f),new Vector3(1.2f,1.1f,.12f),waterMat,"Window");window.transform.SetParent(root.transform,true);}
        }
        return root;
    }
    Mesh MakeGableRoof()
    {
        var mesh=new Mesh();mesh.name="Gable roof";
        mesh.vertices=new[]{new Vector3(-5f,0,-4.6f),new Vector3(5f,0,-4.6f),new Vector3(0,3f,-4.6f),
            new Vector3(-5f,0,4.6f),new Vector3(5f,0,4.6f),new Vector3(0,3f,4.6f)};
        mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(.5f,1),new Vector2(0,0),new Vector2(1,0),new Vector2(.5f,1)};
        mesh.triangles=new[]{0,3,2,3,5,2,1,2,4,4,2,5,0,2,1,3,4,5};
        mesh.RecalculateNormals();mesh.RecalculateBounds();buildingMeshes.Add(mesh);return mesh;
    }
    GameObject MakeShelter(Vector3 position,int type)
    {
        // A reconstruction-inspired stylized brush or hide structure, not an
        // exact archaeological reconstruction or a photorealistic asset.
        var root=new GameObject(type==0?"Brush shelter":"Hide shelter");root.transform.position=position;objects.Add(root);
        const int sides=32,rings=12;float radius=type==0?5f:4.2f,height=type==0?5.5f:4.3f;
        var vertices=new Vector3[(sides+1)*(rings+1)];var uv=new Vector2[vertices.Length];var triangles=new List<int>();
        for(int y=0;y<=rings;y++)for(int x=0;x<=sides;x++){
            float t=(float)y/rings,a=(float)x/sides*Mathf.PI*2f;
            float r=ShelterRadius(radius,t,a,position);
            vertices[y*(sides+1)+x]=new Vector3(Mathf.Cos(a)*r,height*t,Mathf.Sin(a)*r*.87f);
            uv[y*(sides+1)+x]=new Vector2((float)x/sides*3,t*2);
        }
        for(int y=0;y<rings;y++)for(int x=0;x<sides;x++){
            // Opening at the front; absence of geometry permits a real doorway.
            if(y<6&&(x==23||x==24))continue;
            int a=y*(sides+1)+x,b=a+sides+1;
            triangles.Add(a);triangles.Add(b);triangles.Add(a+1);
            triangles.Add(a+1);triangles.Add(b);triangles.Add(b+1);
        }
        var mesh=new Mesh();mesh.name="Shelter roof";mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();buildingMeshes.Add(mesh);
        var roof=new GameObject("Shelter covering");roof.transform.SetParent(root.transform,false);
        roof.AddComponent<MeshFilter>().sharedMesh=mesh;roof.AddComponent<MeshRenderer>().sharedMaterial=type==0?shelterThatchMat:shelterHideMat;
        var snow=roof.AddComponent<SeasonSnowRoof>();snow.SetSnow(snowAmount);
        // Combine curved ribs into one mesh to keep renderer count bounded.
        var template=GameObject.CreatePrimitive(PrimitiveType.Cylinder);template.SetActive(false);
        var cylinder=template.GetComponent<MeshFilter>().sharedMesh;var parts=new List<CombineInstance>();
        for(int i=0;i<10;i++){
            float a=i*Mathf.PI*2f/10f;
            for(int segment=0;segment<3;segment++){
                float t0=segment*.27f,t1=(segment+1)*.27f;
                float r0=ShelterRadius(radius,t0,a,position)*1.015f,r1=ShelterRadius(radius,t1,a,position)*1.015f;
                Vector3 lower=new Vector3(Mathf.Cos(a)*r0,height*t0,Mathf.Sin(a)*r0*.87f);
                Vector3 upper=new Vector3(Mathf.Cos(a)*r1,height*t1,Mathf.Sin(a)*r1*.87f);
                parts.Add(new CombineInstance{mesh=cylinder,transform=Matrix4x4.TRS((lower+upper)*.5f,
                    Quaternion.FromToRotation(Vector3.up,upper-lower),new Vector3(.15f,Vector3.Distance(lower,upper)*.5f,.15f))});
            }
        }
        var ribMesh=new Mesh();ribMesh.name="Shelter branch frame";ribMesh.CombineMeshes(parts.ToArray(),true,true);buildingMeshes.Add(ribMesh);Destroy(template);
        var frame=new GameObject("Shelter branch frame");frame.transform.SetParent(root.transform,false);
        frame.AddComponent<MeshFilter>().sharedMesh=ribMesh;frame.AddComponent<MeshRenderer>().sharedMaterial=woodMat;
        return root;
    }
    float ShelterRadius(float radius,float t,float angle,Vector3 position)
    {
        // Small deterministic unevenness, with no extra RNG calls when loading a world.
        float phase=position.x*.013f+position.z*.007f;
        float variation=1f+.04f*Mathf.Sin(5f*angle+phase)*Mathf.Sin(Mathf.PI*t)+.02f*Mathf.Sin(9f*angle+phase);
        return radius*Mathf.Sqrt(Mathf.Max(0f,1f-t*t))*variation;
    }
    Vector3 FindBirthPlace(Vector3 origin)
    {
        for(int ring=1;ring<=8;ring++)for(int i=0;i<16;i++){
            float angle=i*Mathf.PI*2f/16f;Vector3 p=Ground(origin+new Vector3(Mathf.Cos(angle)*ring*4f,0,Mathf.Sin(angle)*ring*4f));
            bool clear=true;foreach(var other in workers)if(other.Visual!=null && Vector2.Distance(new Vector2(p.x,p.z),new Vector2(other.Visual.position.x,other.Visual.position.z))<3.6f){clear=false;break;}
            if(clear)return p;
        }
        return Ground(origin+Vector3.right*36f);
    }
    void UpdateDemography()
    {
        // Births are handled after the normal worker update, never during its iteration.
        int existing=workers.Count;
        for(int i=0;i<existing;i++){
            Worker mother=workers[i];var person=mother.Person;
            if(person.Pregnant && day>=person.DueDay){
                var father=person.PregnancyFather;
                bool female=random.Next(2)==1;
                Vector3 birthPlace=FindBirthPlace(mother.Visual.position);
                var child=CreatePerson(birthPlace,female?9:8);
                child.Person=Demography.Create(random,female,day,person,father);
                child.Home=birthPlace;workers.Add(child);
                person.PregnancyFather=null;person.NextPregnancyDay=day+Demography.RecoveryDays;
                if(mother.PregnancyMarker!=null)mother.PregnancyMarker.SetActive(false);
                message="В общине родился ребёнок.";
            }
        }
        foreach(var resident in workers)UpdateGrowth(resident);
        if(day%30!=1)return;
        int reserved=workers.Count;foreach(var w in workers)if(w.Person.Pregnant)reserved++;
        foreach(var mother in workers){
            if(reserved>=Demography.PopulationLimit)break;
            var p=mother.Person;
            if(!p.Female||p.Pregnant||p.Infertile||p.Age(day)<Demography.AdultYears||day<p.NextPregnancyDay)continue;
            var candidates=new List<Worker>();
            foreach(var father in workers){var f=father.Person;
                if(!f.Female&&!f.Infertile&&f.Age(day)>=Demography.AdultYears&&!Demography.Related(p,f))candidates.Add(father);
            }
            if(candidates.Count==0)continue;
            Worker partner=candidates[random.Next(candidates.Count)];
            if(Demography.TryConceive(p,partner.Person,day,random)){
                reserved++;if(mother.PregnancyMarker!=null)mother.PregnancyMarker.SetActive(true);
            }
        }
    }
    void UpdateGrowth(Worker w)
    {
        int age=w.Person.Age(day);bool child=age<Demography.AdultYears;
        float scale=4f*Mathf.Lerp(.4f,1f,Mathf.Clamp01((float)age/Demography.AdultYears));
        w.Visual.localScale=Vector3.one*scale;w.HeightOffset=scale;
        Vector3 pos=w.Visual.position;pos.y=Ground(pos).y+scale;w.Visual.position=pos;
        if(w.Child&&!child){
            w.PortraitGroup=w.Person.Female?"woman":"man";
            int count=0;foreach(var resident in workers)if(resident!=w&&resident.PortraitGroup==w.PortraitGroup)count++;
            w.PortraitIndex=(count*2)%300;
            if(!w.Person.Female)ModelPart(w.Visual,"Beard",bodyMesh,hairMat,new Vector3(0,.57f,.075f),new Vector3(.18f,.14f,.13f));
        }
        w.Child=child;
    }
    void SelectResident(Worker resident)
    {
        selectedResident=resident;familyExpanded=false;familyScroll=Vector2.zero;
        cameraTarget=resident.Visual.position;ClampCameraTarget();ApplyCameraTransform();
    }
    Rect ResidentPanelRect()
    {
        float width=300f;float x=Mathf.Min(320f,Mathf.Max(0f,UIWidth/LeftScale-width-10f));
        return new Rect(x,90,width,Mathf.Max(260f,Mathf.Min(620f,UIHeight/LeftScale-100f)));
    }
    Worker FindResident(Demography.Person person)
    {
        if(person==null)return null;foreach(var w in workers)if(w.Person==person)return w;return null;
    }
    bool IsSibling(Demography.Person a,Demography.Person b)
    {
        return a!=b&&((a.Mother!=null&&a.Mother==b.Mother)||(a.Father!=null&&a.Father==b.Father));
    }
    void DrawResidentPanel()
    {
        if(selectedResident==null)return;
        Rect panel=ResidentPanelRect();GUI.Box(panel,GUIContent.none,boxStyle);
        GUILayout.BeginArea(new Rect(panel.x+10,panel.y+8,panel.width-20,panel.height-16));
        GUILayout.BeginHorizontal();GUILayout.Label("ЖИТЕЛЬ "+selectedResident.DisplayNumber,titleStyle);
        if(GUILayout.Button("×",GUILayout.Width(28))){selectedResident=null;GUILayout.EndHorizontal();GUILayout.EndArea();return;}GUILayout.EndHorizontal();
        var p=selectedResident.Person;
        Rect portrait=GUILayoutUtility.GetRect(64,64,GUILayout.Width(64));DrawPortrait(selectedResident,portrait);
        int lived=Mathf.Max(0,day-p.BirthDay);int years=lived/SeasonCalendar.DaysPerYear,months=(lived%SeasonCalendar.DaysPerYear)/30;
        GUILayout.Label("Возраст: "+years+" лет, "+months+" мес.",labelStyle);
        GUILayout.Label("Интеллект: "+p.Intelligence+" / 100    Сила: "+p.Strength+" / 100",labelStyle);
        GUILayout.Label("Ловкость: "+p.Dexterity+" / 100    Плодовитость: "+p.Fertility+" / 10",labelStyle);
        GUILayout.Label("Состояния: "+Demography.DiseaseNames[p.Diseases[0]]+", "+Demography.DiseaseNames[p.Diseases[1]],labelStyle);
        if(p.Pregnant)GUILayout.Label("Беременность: осталось "+Mathf.Max(0,p.DueDay-day)+" дн. · маркер на карте",labelStyle);
        if(GUILayout.Button(familyExpanded?"▼ Семейное древо":"▶ Семейное древо"))familyExpanded=!familyExpanded;
        if(familyExpanded){
            var relatives=new List<Worker>();var labels=new List<string>();
            // Traverse known parent/child links, so grandparents and later generations
            // remain reachable. Founders have no invented relatives.
            var visited=new HashSet<Demography.Person>();var queue=new Queue<Demography.Person>();
            visited.Add(p);queue.Enqueue(p);
            while(queue.Count>0){
                var current=queue.Dequeue();
                foreach(var candidate in workers){var other=candidate.Person;
                    bool linked=current.Mother==other||current.Father==other||other.Mother==current||other.Father==current;
                    if(!linked||!visited.Add(other))continue;
                    queue.Enqueue(other);string relation="Родственник";
                    if(other==p.Mother)relation="Мать";else if(other==p.Father)relation="Отец";
                    else if(other.Mother==p||other.Father==p)relation="Ребёнок";
                    else if(IsSibling(p,other))relation="Брат / сестра";
                    else if((p.Mother!=null&&(other==p.Mother.Mother||other==p.Mother.Father))||
                            (p.Father!=null&&(other==p.Father.Mother||other==p.Father.Father)))relation="Бабушка / дедушка";
                    AddRelative(relatives,labels,candidate,relation);
                }
            }
            if(relatives.Count==0)GUILayout.Label("Родственники не записаны",labelStyle);
            else{
                float available=Mathf.Max(70f,panel.height-335f);
                familyScroll=GUILayout.BeginScrollView(familyScroll,GUILayout.Height(available));
                for(int i=0;i<relatives.Count;i++){
                    Rect row=GUILayoutUtility.GetRect(220,48,GUILayout.ExpandWidth(true));
                    if(GUI.Button(row,GUIContent.none,boxStyle))SelectResident(relatives[i]);
                    DrawPortrait(relatives[i],new Rect(row.x+2,row.y+2,44,44));
                    GUI.Label(new Rect(row.x+52,row.y+4,row.width-55,40),labels[i]+" · Житель "+relatives[i].DisplayNumber,labelStyle);
                }
                GUILayout.EndScrollView();
            }
        }
        GUILayout.EndArea();
    }
    void AddRelative(List<Worker> relatives,List<string> labels,Worker relative,string label)
    {if(relative!=null){relatives.Add(relative);labels.Add(label);}}
    void BuildMinimap(TerrainData data)
    {
        // Static overview regenerated with the world; markers are drawn separately.
        if(minimapTexture!=null)Destroy(minimapTexture);
        const int resolution=256;
        minimapTexture=new Texture2D(resolution,resolution,TextureFormat.RGB24,false);
        minimapTexture.name="World minimap";minimapTexture.wrapMode=TextureWrapMode.Clamp;
        var colors=new Color[resolution*resolution];
        for(int z=0;z<resolution;z++)for(int x=0;x<resolution;x++){
            float u=(x+.5f)/resolution,v=(z+.5f)/resolution;
            float wx=u*MapSize,wz=v*MapSize;Vector3 biome=BiomeWeights(wx,wz);
            Color color=new Color(.24f,.37f,.22f)*biome.x+new Color(.65f,.60f,.37f)*biome.y+new Color(.69f,.56f,.31f)*biome.z;
            float slope=data.GetSteepness(u,v);
            float height=data.GetInterpolatedHeight(u,v);
            color=Color.Lerp(color,new Color(.48f,.48f,.44f),Mathf.Max(Mathf.InverseLerp(24f,48f,slope),Mathf.InverseLerp(75f,135f,height)*.8f));
            float shade=Mathf.Lerp(.8f,1.15f,height/TerrainHeight);
            color*=shade;color.a=1f;
            if(WaterMask(wx,wz)>.47f)color=new Color(.25f,.48f,.57f);
            colors[z*resolution+x]=color;
        }
        minimapTexture.SetPixels(colors);minimapTexture.Apply(false,true);
    }
    Vector2 MinimapPoint(Rect map,Vector3 world)
    {
        return new Vector2(map.x+Mathf.Clamp01(world.x/MapSize)*map.width,map.yMax-Mathf.Clamp01(world.z/MapSize)*map.height);
    }
    void DrawMinimap()
    {
        Rect map=MinimapRect();GUI.Box(map,GUIContent.none,boxStyle);
        if(minimapTexture!=null)GUI.DrawTexture(map,minimapTexture,ScaleMode.StretchToFill);
        GUI.BeginGroup(map);Rect local=new Rect(0,0,map.width,map.height);
        Color old=GUI.color;
        if(hasZone){
            float side=ZoneSizes[zoneIndex]*CellSize;
            Vector2 topLeft=MinimapPoint(local,new Vector3(zoneX*CellSize,0,zoneZ*CellSize+side));
            float extent=side/MapSize*local.width;
            DrawMapOutline(new Rect(topLeft.x,topLeft.y,extent,extent),new Color(1f,.84f,.35f,1f));
        }
        Vector2 home=MinimapPoint(local,camp),cameraPoint=MinimapPoint(local,cameraTarget);
        GUI.color=new Color(1f,.75f,.3f);GUI.DrawTexture(new Rect(home.x-3,home.y-3,6,6),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.DrawTexture(new Rect(cameraPoint.x-3,cameraPoint.y-3,6,6),Texture2D.whiteTexture);
        GUI.color=old;GUI.EndGroup();
    }
    void DrawMapOutline(Rect r,Color color)
    {
        Color old=GUI.color;GUI.color=color;
        GUI.DrawTexture(new Rect(r.x,r.y,r.width,2),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x,r.yMax-2,r.width,2),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x,r.y,2,r.height),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax-2,r.y,2,r.height),Texture2D.whiteTexture);GUI.color=old;
    }
    void OnDestroy(){
        ClearBuildPreview();if(previewMaterial!=null)Destroy(previewMaterial);
        DestroyEraSkin();
        if(minimapTexture!=null)Destroy(minimapTexture);
        if(flowerPatches!=null){var filter=flowerPatches.GetComponent<MeshFilter>();if(filter!=null&&filter.sharedMesh!=null)Destroy(filter.sharedMesh);}
        foreach(var material in seasonalLeafMaterials.Values)if(material!=null)Destroy(material);
        if(fallenLeavesMat!=null)Destroy(fallenLeavesMat);if(flowersMat!=null)Destroy(flowersMat);
        if(reedsMat!=null)Destroy(reedsMat);if(furMat!=null)Destroy(furMat);if(packedEarthMat!=null)Destroy(packedEarthMat);
        if(splitTimberMat!=null)Destroy(splitTimberMat);if(ashMat!=null)Destroy(ashMat);
        if(daubMat!=null)Destroy(daubMat);if(brickMat!=null)Destroy(brickMat);if(stoneWallMat!=null)Destroy(stoneWallMat);if(concreteMat!=null)Destroy(concreteMat);
        if(shelterThatchMat!=null)Destroy(shelterThatchMat);if(shelterHideMat!=null)Destroy(shelterHideMat);
        foreach(var mesh in buildingMeshes)if(mesh!=null)Destroy(mesh);
    }
    void AssignSeasonalLeaves(Renderer renderer)
    {
        var materials=renderer.sharedMaterials;
        for(int i=0;i<materials.Length;i++){
            var original=materials[i];if(original==null)continue;
            string name=original.name.ToLowerInvariant();bool isLeaf=name.Contains("branch"),isBark=name.Contains("trunk");if(!isLeaf&&!isBark)continue;
            Material seasonal;
            if(!seasonalLeafMaterials.TryGetValue(original,out seasonal)){
                seasonal=new Material(original);seasonal.name=original.name+" seasonal";
                seasonalLeafMaterials.Add(original,seasonal);
                if(isLeaf)seasonalLeafBaseColors.Add(seasonal,seasonal.HasProperty("_Color")?seasonal.color:Color.white);
                else seasonalBarkBaseColors.Add(seasonal,seasonal.HasProperty("_Color")?seasonal.color:Color.white);
            }
            materials[i]=seasonal;
        }
        renderer.sharedMaterials=materials;
    }
    // Prototype values, continuously interpolated through the year; no gameplay effects.
    void UpdateSeasonVisuals(bool force)
    {
        var calendar=new SeasonCalendar(day,dayTime/DaySeconds);
        float t=calendar.SeasonProgress;t=t*t*(3f-2f*t);
        int season=calendar.SeasonIndex;
        float[] snow={1f,0f,0f,1f,1f};
        float[] leaves={.05f,1f,1f,.02f,.05f};
        float[] litter={.8f,0f,0f,1f,.8f};
        float[] temperature={-4f,19f,11f,-12f,-4f};
        snowAmount=season==0 ? SeasonCalendar.SpringSnow(calendar.DayInSeason,dayTime/DaySeconds) : Mathf.Lerp(snow[season],snow[season+1],t);
        float leafAmount=Mathf.Lerp(leaves[season],leaves[season+1],t);
        float leafLitter=Mathf.Lerp(litter[season],litter[season+1],t);
        currentTemperature=Mathf.Lerp(temperature[season],temperature[season+1],t);
        float autumn=season==2?t:0f;
        Color foliage=Color.Lerp(Color.white,new Color(1f,.72f,.25f),autumn);
        if(season==1)foliage=Color.Lerp(Color.white,new Color(1f,.96f,.82f),.35f);
        foreach(var pair in seasonalLeafBaseColors){
            if(pair.Key==null || !pair.Key.HasProperty("_Color"))continue;
            Color c=pair.Value*foliage;
            // Different imported branch materials shed at different points.
            int number=0;foreach(char ch in pair.Key.name)if(ch>='0'&&ch<='9')number=(number*10+(ch-'0'))%97;
            float threshold=.2f+(number%7)*.09f;
            c.a=pair.Value.a*Mathf.Clamp01(.5f+(leafAmount-threshold)*3f);pair.Key.color=c;
        }
        foreach(var pair in seasonalBarkBaseColors)if(pair.Key!=null&&pair.Key.HasProperty("_Color")){
            Color c=Color.Lerp(pair.Value,new Color(.87f,.91f,.94f,pair.Value.a),snowAmount*.75f);pair.Key.color=c;
        }
        grassMat.color=Color.Lerp(Color.white,new Color(.80f,.85f,.87f),snowAmount*.8f);
        woodMat.color=Color.Lerp(Color.white,new Color(.80f,.85f,.89f),snowAmount*.7f);
        for(int i=0;i<seasonalFallbackCrowns.Count;i++)if(seasonalFallbackCrowns[i]!=null)
            seasonalFallbackCrowns[i].localScale=fallbackCrownScales[i]*Mathf.Max(.001f,leafAmount);
        fallenLeavesMat.color=Color.Lerp(new Color(.53f,.36f,.13f),new Color(.82f,.84f,.82f),snowAmount);
        for(int i=0;i<leafCarpets.Count;i++)if(leafCarpets[i]!=null){
            leafCarpets[i].SetActive(leafLitter>.05f&&snowAmount<.6f);
            Vector3 original=leafCarpetScales[i];float scale=Mathf.Sqrt(leafLitter);
            leafCarpets[i].transform.localScale=new Vector3(original.x*scale,original.y,original.z*scale);
        }
        if(flowerPatches!=null)flowerPatches.SetActive(season==0&&t>.25f&&snowAmount<.25f);
        var layers=terrain.terrainData.terrainLayers;
        Color groundTint=season==1?new Color(1f,.98f,.90f):Color.white;
        for(int i=0;i<3;i++)if(layers[i]!=null)layers[i].diffuseRemapMax=new Vector4(groundTint.r,groundTint.g,groundTint.b,1f);
        int snowStep=Mathf.RoundToInt(snowAmount*40f);
        if(force||snowStep!=lastSnowStep){ApplySnowToGround(snowStep/40f);lastSnowStep=snowStep;}
        // Roof components are discovered for both new and restored structures.
        snowRoofs.Clear();snowRoofs.AddRange(FindObjectsOfType<SeasonSnowRoof>());
        foreach(var roof in snowRoofs)if(roof!=null)roof.SetSnow(snowAmount);
    }
    void ApplySnowToGround(float snow)
    {
        if(terrain==null||seasonalGroundBase==null)return;
        int res=seasonalGroundBase.GetLength(0);var maps=new float[res,res,6];
        for(int z=0;z<res;z++)for(int x=0;x<res;x++){
            for(int layer=0;layer<6;layer++){
                if(layer!=4)maps[z,x,layer]=seasonalGroundBase[z,x,layer]*(1f-snow);
            }
            maps[z,x,4]=seasonalGroundBase[z,x,4]*(1f-snow)+snow;
        }
        terrain.terrainData.SetAlphamaps(0,0,maps);
    }
    void CreateFlowerPatches()
    {
        // One combined mesh keeps the small decorative spring flowers inexpensive.
        var vertices=new List<Vector3>();var triangles=new List<int>();
        for(int i=0;i<220;i++){
            float x=(float)random.NextDouble()*MapSize,z=(float)random.NextDouble()*MapSize;
            if(WaterMask(x,z)>.25f||terrain.terrainData.GetInterpolatedHeight(x/MapSize,z/MapSize)>105f)continue;
            Vector3 p=Ground(new Vector3(x,0,z))+Vector3.up*.22f;
            for(int petal=0;petal<5;petal++){
                float angle=petal*Mathf.PI*2f/5f;float r=.65f;
                Vector3 center=p+new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);
                float radius=.48f;int n=vertices.Count;
                vertices.Add(center+new Vector3(-radius,0,0));vertices.Add(center+new Vector3(0,0,-radius));
                vertices.Add(center+new Vector3(radius,0,0));vertices.Add(center+new Vector3(0,0,radius));
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+1);triangles.Add(n);triangles.Add(n+3);triangles.Add(n+2);
            }
        }
        var mesh=new Mesh();mesh.name="Spring flowers";mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
        flowerPatches=new GameObject("Spring flower patches");flowerPatches.AddComponent<MeshFilter>().sharedMesh=mesh;
        flowerPatches.AddComponent<MeshRenderer>().sharedMaterial=flowersMat;objects.Add(flowerPatches);
    }
    void DrawSnowfall()
    {
        if(snowAmount<.2f)return;
        Color previous=GUI.color;GUI.color=new Color(1f,1f,1f,Mathf.Clamp01((snowAmount-.2f)*.8f));
        int count=45;for(int i=0;i<count;i++){
            float x=Mathf.Repeat(i*97.13f+Mathf.Sin(snowClock*.37f+i)*15f,UIWidth);
            float y=Mathf.Repeat(i*149.71f+snowClock*(15f+(i%4)*7f),UIHeight);
            float size=2f+(i%3);GUI.DrawTexture(new Rect(x,y,size,size),Texture2D.whiteTexture);
        }GUI.color=previous;
    }
    Rect ConstructionTabRect(){return new Rect(160,426,150,31);}
    Rect ConstructionPanelRect(){return new Rect(10,462,290,Mathf.Max(90f,Mathf.Min(345f,UIHeight/LeftScale-470f)));}
    void DrawConstruction()
    {
        if(GUI.Button(ConstructionTabRect(),(constructionExpanded?"▼":"▶")+" ПОСТРОЙКИ")){
            constructionExpanded=!constructionExpanded;if(constructionExpanded)populationExpanded=false;
        }
        if(!constructionExpanded)return;
        Rect panel=ConstructionPanelRect();GUI.Box(panel,GUIContent.none,boxStyle);
        GUILayout.BeginArea(new Rect(panel.x+8,panel.y+7,panel.width-16,panel.height-14));
        constructionScroll=GUILayout.BeginScrollView(constructionScroll);
        GUILayout.Label("Эпоха: "+SocietyProgress.Names[era],labelStyle);
        GUILayout.Label(SocietyProgress.Context[era],labelStyle);
        DrawConstructionTasks();
        for(int i=0;i<=ConstructionRules.MaxBuildingType;i++){
            Rect row=GUILayoutUtility.GetRect(220,56,GUILayout.ExpandWidth(true));
            string cost="Стоимость: "+ConstructionRules.WoodCost+" дерева, "+ConstructionRules.StoneCost+" камня";
            if(GUI.Button(row,new GUIContent("",cost),boxStyle)){
                buildingMode=i;constructionExpanded=false;message="Выберите место ЛКМ. Esc — отмена.";
            }
            var icon=Resources.Load<Texture2D>("BuildingIcons/"+i);
            if(icon!=null)GUI.DrawTexture(new Rect(row.x+4,row.y+4,48,48),icon,ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(row.x+59,row.y+9,row.width-64,40),BuildingName(i,era),labelStyle);
        }
        if(GUILayout.Button("Улучшить выбранное здание")){buildingMode=100;constructionExpanded=false;message="Укажите ЛКМ землю рядом со старой постройкой.";}
        if(era<SocietyProgress.MaxEra){
            GUILayout.Label("Для развития: жилища "+HomesInCurrentEra()+"/2, склад "+CountBuildings(2,era)+"/1, мастерская "+CountBuildings(3,era)+"/1.",labelStyle);
            GUILayout.Label("Запасы: "+SocietyProgress.WoodCost(era)+" дерева, "+SocietyProgress.StoneCost(era)+" камня, "+SocietyProgress.FoodRequired(era)+" еды, "+SocietyProgress.WaterRequired(era)+" воды.",labelStyle);
            if(GUILayout.Button("Следующая эпоха"))AdvanceEra();
        }
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
    string BuildingName(int type,int level)
    {
        switch(type){
            case 0:return level==0?"Шалаш":"Жилище";
            case 1:return level==0?"Укрытие":"Жилище 2";
            case 2:return "Склад";case 3:return "Мастерская";case 4:return "Очаг";
            case 5:return "Запас воды";case 6:return "Сушилка";case 7:return "Обработка камня";
            default:return "Постройка";
        }
    }
    void DrawConstructionTasks()
    {
        int active=0;foreach(var b in buildings)if(!b.Complete||b.Upgrading)active++;
        if(active==0){GUILayout.Label("Нет текущих строек",labelStyle);return;}
        GUILayout.Label("СТРОЙКИ · "+active,titleStyle);
        foreach(var site in buildings){
            if(site.Complete&&!site.Upgrading)continue;
            Worker builder=null;foreach(var w in workers)if(w.BuildTarget==site){builder=w;break;}
            string status=site.Priority==0?"Приостановлено":builder==null?"Ожидает жителя":
                Vector2.Distance(new Vector2(builder.Visual.position.x,builder.Visual.position.z),new Vector2(site.Position.x,site.Position.z))>5f?"В пути":"Строит";
            int percent=Mathf.RoundToInt(Mathf.Clamp01(site.Work/ConstructionRules.RequiredWork)*100f);
            GUILayout.Label((site.Upgrading?"Улучшение: ":"")+BuildingName(site.Type,site.Level)+" #"+(buildings.IndexOf(site)+1)+" · "+status+" · "+percent+"%",labelStyle);
            int priority=GUILayout.SelectionGrid(site.Priority,new[]{"Пауза","Обычн.","Высок."},3);
            if(priority!=site.Priority){
                site.Priority=priority;
                if(priority==0&&builder!=null)builder.BuildTarget=null;
            }
        }
    }
    Rect PopulationTabRect(){return new Rect(10,426,144,31);}
    Rect PopulationPanelRect()
    {
        float height=Mathf.Max(50f,Mathf.Min(420f,UIHeight/LeftScale-470f));
        return new Rect(10,462,265,height);
    }
    void DrawPopulation()
    {
        if(GUI.Button(PopulationTabRect(),(populationExpanded?"▼":"▶")+" ЖИТЕЛИ  "+workers.Count)){
            populationExpanded=!populationExpanded;if(populationExpanded)constructionExpanded=false;
        }
        if(!populationExpanded)return;
        Rect panel=PopulationPanelRect();GUI.Box(panel,GUIContent.none,boxStyle);
        const float rowHeight=64f;
        Rect viewport=new Rect(panel.x+5,panel.y+5,panel.width-10,panel.height-10);
        Rect content=new Rect(0,0,viewport.width-20,workers.Count*rowHeight);
        populationScroll=GUI.BeginScrollView(viewport,populationScroll,content);
        for(int i=0;i<workers.Count;i++){
            Worker resident=workers[i];Rect row=new Rect(0,i*rowHeight,content.width,rowHeight-2);
            if(GUI.Button(row,GUIContent.none,boxStyle))SelectResident(resident);
            DrawPortrait(resident,new Rect(row.x+5,row.y+4,54,54));
            string description=resident.PortraitGroup=="man"?"Мужчина":resident.PortraitGroup=="woman"?"Женщина":resident.PortraitGroup=="boy"?"Мальчик":"Девочка";
            GUI.Label(new Rect(row.x+67,row.y+9,row.width-70,44),"Житель "+resident.DisplayNumber+"\n"+description,labelStyle);
        }
        GUI.EndScrollView();
    }
    void DrawPortrait(Worker resident,Rect frame)
    {
        GUI.Box(frame,GUIContent.none,boxStyle);
        int page=resident.PortraitIndex/100,slot=resident.PortraitIndex%100;
        string key=resident.PortraitGroup+"_"+page.ToString("00");Texture2D texture;
        if(!portraitPages.TryGetValue(key,out texture)){
            texture=Resources.Load<Texture2D>("Portraits/"+key);portraitPages[key]=texture;
            if(texture==null)Debug.LogWarning("Не найден атлас портретов: "+key);
        }
        if(texture==null)return;
        float cell=.1f;Rect uv=new Rect((slot%10)*cell,1f-(slot/10+1)*cell,cell,cell);
        GUI.DrawTextureWithTexCoords(new Rect(frame.x+2,frame.y+2,frame.width-4,frame.height-4),texture,uv);
    }
    void DrawSeasonTimeline()
    {
        var calendar=new SeasonCalendar(day,dayTime/DaySeconds);
        Rect panel=TimelineRect();float width=panel.width;const float tileWidth=92f;
        GUI.Box(panel,GUIContent.none,boxStyle);
        GUI.BeginGroup(panel);
        var info=new GUIStyle(labelStyle){alignment=TextAnchor.MiddleCenter,fontSize=11,fontStyle=FontStyle.Bold};
        GUI.Label(new Rect(0,3,width,21),"ГОД "+calendar.Year+"  ·  ДЕНЬ "+day+"  ·  "+SeasonCalendar.Names[calendar.SeasonIndex],info);
        GUI.Label(new Rect(0,23,width,19),"ТЕМПЕРАТУРА  "+Mathf.RoundToInt(currentTemperature)+" °C",info);
        Rect track=new Rect(9,46,width-18,34);GUI.BeginGroup(track);
        float center=track.width*.5f,scroll=calendar.AbsoluteSeason+calendar.SeasonProgress;
        int first=Mathf.Max(0,calendar.AbsoluteSeason-3),last=calendar.AbsoluteSeason+3;
        var card=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=10,fontStyle=FontStyle.Bold};
        var previous=GUI.color;
        for(int i=first;i<=last;i++){
            float x=center+(i-scroll)*tileWidth;
            if(x>track.width||x+tileWidth<0)continue;
            GUI.color=i==calendar.AbsoluteSeason?new Color(.78f,.86f,.68f,1f):new Color(.65f,.69f,.63f,.8f);
            GUI.Box(new Rect(x,0,tileWidth-2,33),SeasonCalendar.Names[i%SeasonCalendar.SeasonsPerYear]+" · "+(i/SeasonCalendar.SeasonsPerYear),card);
        }
        GUI.color=new Color(1f,.84f,.43f,1f);GUI.DrawTexture(new Rect(center-1f,0,2f,34f),Texture2D.whiteTexture);
        GUI.color=previous;GUI.EndGroup();GUI.EndGroup();
    }
    string SavePath{get{return Path.Combine(Application.persistentDataPath,"camp-save-v1.json");}}
    int PersonIndex(Demography.Person p)
    {if(p==null)return -1;for(int i=0;i<workers.Count;i++)if(workers[i].Person==p)return i;return -1;}
    CampSaveData CaptureSave()
    {
        var data=new CampSaveData{seed=seed,day=day,dayTime=dayTime,health=health,zoneIndex=zoneIndex,zoneX=zoneX,zoneZ=zoneZ,hasZone=hasZone,era=era,
            paused=paused,finished=finished,success=success,speedIndex=speedIndex,yaw=yaw,pitch=pitch,distance=distance,cameraTarget=cameraTarget,
            generatorVersion=3,startedUtcTicks=startedUtcTicks,randomState=random.State,stocks=new[]{stocks[ResourceKind.Berries],stocks[ResourceKind.Water],stocks[ResourceKind.Wood],stocks[ResourceKind.Stone]},
            nodeAmounts=new int[nodes.Count],residents=new SavedResident[workers.Count],buildings=new SavedBuilding[buildings.Count],rivers=new SavedRiver[riverViews.Count]};
        for(int i=0;i<nodes.Count;i++)data.nodeAmounts[i]=nodes[i].Amount;
        for(int i=0;i<buildings.Count;i++){var b=buildings[i];data.buildings[i]=new SavedBuilding{position=b.Position,type=b.Type,level=b.Level,work=b.Work,complete=b.Complete,upgrading=b.Upgrading,priorityCode=CampTaskRules.EncodePriority(b.Priority)};}
        for(int i=0;i<riverViews.Count;i++)data.rivers[i]=new SavedRiver{depth=riverViews[i].Flow.CopyDepth(),flux=riverViews[i].Flow.CopyFlux()};
        for(int i=0;i<workers.Count;i++){
            var w=workers[i];var p=w.Person;
            data.residents[i]=new SavedResident{position=w.Visual.position,home=w.Home,female=p.Female,child=w.Child,displayNumber=w.DisplayNumber,
                portraitIndex=w.PortraitIndex,portraitGroup=w.PortraitGroup,modelVariant=w.ModelVariant,birthDay=p.BirthDay,intelligence=p.Intelligence,strength=p.Strength,dexterity=p.Dexterity,fertility=p.Fertility,
                mother=PersonIndex(p.Mother),father=PersonIndex(p.Father),pregnancyFather=PersonIndex(p.PregnancyFather),dueDay=p.DueDay,nextPregnancyDay=p.NextPregnancyDay,diseases=(int[])p.Diseases.Clone(),
                target=w.Target==null?-1:nodes.IndexOf(w.Target),buildTarget=w.BuildTarget==null?-1:buildings.IndexOf(w.BuildTarget),returning=w.Returning,heightOffset=w.HeightOffset,phase=w.Phase,work=w.Work};
        }return data;
    }
    bool SaveGame(bool announce)
    {
        if(inMenu||terrain==null||random==null||startedUtcTicks<=0)return false;
        try{
            string path=SavePath,tmp=path+".tmp",backup=path+".bak";
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(tmp,JsonUtility.ToJson(CaptureSave()));
            if(File.Exists(path)){
                try{File.Replace(tmp,path,backup);}
                catch(PlatformNotSupportedException){File.Copy(path,backup,true);File.Copy(tmp,path,true);File.Delete(tmp);}
            }else File.Move(tmp,path);
            saveStatus="";if(announce)message="Игра сохранена.";return true;
        }catch(Exception e){saveStatus="Не удалось сохранить: "+e.Message;message=saveStatus;Debug.LogError(saveStatus);return false;}
    }
    void OnApplicationPause(bool isPaused){if(isPaused&&!inMenu)SaveGame(false);}
    void OnApplicationQuit(){if(!inMenu)SaveGame(false);}
    static bool ValidIndex(int i,int count){return i>=-1&&i<count;}
    void ValidateSave(CampSaveData s)
    {
        if(s!=null && s.generatorVersion!=3)throw new InvalidDataException("Сохранение создано старым генератором карты. Начните новую игру; старый файл не изменён.");
        if(s==null||s.version!=1||s.seed<=0||s.day<1||s.zoneIndex<0||s.zoneIndex>=ZoneSizes.Length||s.era<0||s.era>SocietyProgress.MaxEra||s.startedUtcTicks<=0||s.randomState==0||
           s.stocks==null||s.stocks.Length!=4||s.nodeAmounts==null||s.residents==null||s.residents.Length>Demography.PopulationLimit||s.buildings==null||s.rivers==null)
            throw new InvalidDataException("Неподдерживаемый или повреждённый файл сохранения.");
        if(s.speedIndex<0||s.speedIndex>=GameSpeeds.Length)throw new InvalidDataException("Некорректная скорость времени.");
        if(s.startedUtcTicks>DateTime.MaxValue.Ticks||float.IsNaN(s.dayTime)||float.IsInfinity(s.dayTime)||s.dayTime<0f||s.dayTime>=DaySeconds)
            throw new InvalidDataException("Некорректная дата или время.");
        foreach(int stock in s.stocks)if(stock<0)throw new InvalidDataException("Некорректные запасы.");
        foreach(int amount in s.nodeAmounts)if(amount<0)throw new InvalidDataException("Некорректный ресурс.");
        foreach(var b in s.buildings)if(b==null||b.type<0||b.type>ConstructionRules.MaxBuildingType||b.level<0||b.level>s.era||!CampTaskRules.ValidPriorityCode(b.priorityCode)||(b.upgrading&&(!b.complete||b.level>=s.era))||float.IsNaN(b.work)||float.IsInfinity(b.work)||b.work<0)throw new InvalidDataException("Некорректная постройка.");
        foreach(var w in s.residents){
            if(w==null||w.modelVariant<0||w.modelVariant>9||w.portraitIndex<0||w.portraitIndex>=300||
               (w.portraitGroup!="man"&&w.portraitGroup!="woman"&&w.portraitGroup!="boy"&&w.portraitGroup!="girl")||
               float.IsNaN(w.heightOffset)||float.IsInfinity(w.heightOffset)||w.heightOffset<=0||
               w.diseases==null||w.diseases.Length!=2||w.intelligence<1||w.intelligence>100||w.strength<1||w.strength>100||
               w.dexterity<1||w.dexterity>100||w.fertility<1||w.fertility>10||!ValidIndex(w.mother,s.residents.Length)||!ValidIndex(w.father,s.residents.Length)||
               !ValidIndex(w.pregnancyFather,s.residents.Length)||!ValidIndex(w.target,s.nodeAmounts.Length)||!ValidIndex(w.buildTarget,s.buildings.Length))throw new InvalidDataException("Некорректный житель.");
            foreach(int d in w.diseases)if(d<0||d>=Demography.DiseaseNames.Length)throw new InvalidDataException("Некорректное состояние жителя.");
        }
    }
    void LoadGame()
    {
        try{
            var data=JsonUtility.FromJson<CampSaveData>(File.ReadAllText(SavePath));ValidateSave(data);
            seed=data.seed;GenerateWorld();
            if(nodes.Count!=data.nodeAmounts.Length||riverViews.Count!=data.rivers.Length)throw new InvalidDataException("Мир не совпадает с версией генератора.");
            foreach(var w in workers)if(w.Visual!=null)Destroy(w.Visual.gameObject);workers.Clear();
            day=data.day;dayTime=data.dayTime;speedIndex=data.speedIndex;health=data.health;zoneIndex=data.zoneIndex;era=data.era;paused=data.paused;finished=data.finished;success=data.success;
            startedUtcTicks=data.startedUtcTicks;yaw=data.yaw;pitch=data.pitch;distance=data.distance;cameraTarget=data.cameraTarget;
            stocks[ResourceKind.Berries]=data.stocks[0];stocks[ResourceKind.Water]=data.stocks[1];stocks[ResourceKind.Wood]=data.stocks[2];stocks[ResourceKind.Stone]=data.stocks[3];
            for(int i=0;i<nodes.Count;i++){nodes[i].Amount=data.nodeAmounts[i];nodes[i].Reserved=false;if(nodes[i].Visual!=null)nodes[i].Visual.SetActive(nodes[i].Amount>0);}
            for(int i=0;i<data.buildings.Length;i++){
                var saved=data.buildings[i];var b=new Building{Position=saved.position,Type=saved.type,Level=saved.level,Work=saved.work,Complete=saved.complete,Upgrading=saved.upgrading,Priority=CampTaskRules.DecodePriority(saved.priorityCode)};
                if(b.Complete)b.Structure=MakeEraBuilding(b.Position,b.Type,b.Level);
                else b.Site=Primitive(PrimitiveType.Cylinder,b.Position+Vector3.up*.12f,new Vector3(9f,.10f,9f),outlineMat,"Construction site");
                buildings.Add(b);
            }
            foreach(var saved in data.residents){
                var w=CreatePerson(saved.position,saved.modelVariant);w.Person=new Demography.Person{Female=saved.female,BirthDay=saved.birthDay,Intelligence=saved.intelligence,Strength=saved.strength,
                    Dexterity=saved.dexterity,Fertility=saved.fertility,Diseases=saved.diseases,DueDay=saved.dueDay,NextPregnancyDay=saved.nextPregnancyDay};
                w.Home=saved.home;w.Child=saved.child;w.DisplayNumber=saved.displayNumber;w.PortraitGroup=saved.portraitGroup;w.PortraitIndex=saved.portraitIndex;
                if(saved.modelVariant>=8&&!saved.child&&!saved.female)ModelPart(w.Visual,"Beard",bodyMesh,hairMat,new Vector3(0,.57f,.075f),new Vector3(.18f,.14f,.13f));
                w.HeightOffset=saved.heightOffset;w.Visual.localScale=Vector3.one*saved.heightOffset;w.Visual.position=saved.position;w.Phase=saved.phase;w.Work=saved.work;w.Returning=saved.returning;
                workers.Add(w);
            }
            for(int i=0;i<workers.Count;i++){
                var saved=data.residents[i];var w=workers[i];var p=w.Person;
                if(saved.mother>=0)p.Mother=workers[saved.mother].Person;if(saved.father>=0)p.Father=workers[saved.father].Person;
                if(saved.pregnancyFather>=0){p.PregnancyFather=workers[saved.pregnancyFather].Person;w.PregnancyMarker.SetActive(true);}
                if(saved.target>=0){w.Target=nodes[saved.target];w.Target.Reserved=true;}if(saved.buildTarget>=0 && buildings[saved.buildTarget].Priority>0 && !SiteHasBuilder(buildings[saved.buildTarget],w))w.BuildTarget=buildings[saved.buildTarget];
            }
            for(int i=0;i<riverViews.Count;i++)riverViews[i].Flow.Restore(data.rivers[i].depth,data.rivers[i].flux);
            random.State=data.randomState;
            if(data.hasZone){float x=(data.zoneX+ZoneSizes[zoneIndex]/2f)*CellSize,z=(data.zoneZ+ZoneSizes[zoneIndex]/2f)*CellSize;SetZone(new Vector3(x,0,z));}
            else{hasZone=false;outline.enabled=false;}
            ClampCameraTarget();ApplyCameraTransform();UpdateSeasonVisuals(true);riverVisualAccumulator=1f;UpdateRiverSimulation(0f);
            inMenu=false;saveStatus="";message="Игра загружена.";
        }catch(Exception e){saveStatus="Не удалось загрузить: "+e.Message;Debug.LogError(saveStatus);inMenu=true;}
    }
    Texture2D MakeUITexture(Color fill,Color edge)
    {
        const int size=32;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            int d=Mathf.Min(Mathf.Min(x,y),Mathf.Min(size-1-x,size-1-y));
            // Subtle handmade grain without random state or large texture files.
            float grain=(((x*37+y*23+x*y*3)%19)-9)*.003f;
            Color c=d<2?edge:fill; c.r=Mathf.Clamp01(c.r+grain);c.g=Mathf.Clamp01(c.g+grain);c.b=Mathf.Clamp01(c.b+grain);
            pixels[y*size+x]=c;
        }
        tex.SetPixels(pixels);tex.Apply(false,true);uiTextures.Add(tex);return tex;
    }
    void DestroyEraSkin()
    {
        if(eraSkin!=null)Destroy(eraSkin);eraSkin=null;
        foreach(var texture in uiTextures)if(texture!=null)Destroy(texture);uiTextures.Clear();
    }
    void EnsureEraSkin()
    {
        int currentEra=inMenu?0:era;
        if(eraSkin!=null&&skinEra==currentEra)return;
        DestroyEraSkin();skinEra=currentEra;
        // Early materials evoke hide, clay and wood; later palettes shift towards
        // parchment, dark iron and modern slate. They are design motifs, not period artefacts.
        Color panel,edge,button;
        if(currentEra<=1){panel=new Color(.20f,.145f,.10f,.95f);edge=new Color(.57f,.40f,.24f);button=new Color(.34f,.235f,.15f);}
        else if(currentEra<=3){panel=new Color(.25f,.20f,.145f,.96f);edge=new Color(.68f,.53f,.31f);button=new Color(.38f,.30f,.20f);}
        else if(currentEra<=5){panel=new Color(.16f,.17f,.16f,.96f);edge=new Color(.48f,.42f,.31f);button=new Color(.27f,.27f,.24f);}
        else{panel=new Color(.10f,.15f,.17f,.96f);edge=new Color(.38f,.52f,.53f);button=new Color(.20f,.28f,.30f);}
        var panelTex=MakeUITexture(panel,edge);var normal=MakeUITexture(button,edge);
        var hover=MakeUITexture(Color.Lerp(button,edge,.34f),edge);
        var active=MakeUITexture(Color.Lerp(button,edge,.55f),Color.Lerp(edge,Color.white,.25f));
        eraSkin=Instantiate(GUI.skin);eraSkin.name="Era interface";
        eraSkin.box.normal.background=panelTex;eraSkin.box.border=new RectOffset(6,6,6,6);
        eraSkin.button.normal.background=normal;eraSkin.button.hover.background=hover;eraSkin.button.active.background=active;
        eraSkin.button.onNormal.background=active;eraSkin.button.onHover.background=active;eraSkin.button.onActive.background=active;
        eraSkin.button.border=new RectOffset(6,6,6,6);eraSkin.button.fontSize=13;eraSkin.button.fontStyle=FontStyle.Bold;
        eraSkin.button.padding=new RectOffset(5,5,5,5);
        Color ink=new Color(.96f,.90f,.78f);
        eraSkin.button.normal.textColor=ink;eraSkin.button.hover.textColor=Color.white;eraSkin.button.active.textColor=Color.white;
        eraSkin.button.onNormal.textColor=Color.white;eraSkin.button.onHover.textColor=Color.white;eraSkin.button.onActive.textColor=Color.white;
        labelStyle=new GUIStyle(eraSkin.label){fontSize=14,wordWrap=true};labelStyle.normal.textColor=ink;
        titleStyle=new GUIStyle(labelStyle){fontSize=18,fontStyle=FontStyle.Bold};titleStyle.normal.textColor=new Color(1f,.84f,.56f);
        boxStyle=new GUIStyle(eraSkin.box);
    }
    void OnGUI()
    {
        var previousSkin=GUI.skin;var previousMatrix=GUI.matrix;
        EnsureEraSkin();GUI.skin=eraSkin;
        GUI.matrix=Matrix4x4.Scale(new Vector3(UIScale,UIScale,1f));
        DrawInterface();
        GUI.matrix=previousMatrix;GUI.skin=previousSkin;
    }
    void DrawCenterHint()
    {
        if(string.IsNullOrEmpty(message))return;
        float width=Mathf.Min(440f,UIWidth*.5f);var hint=new GUIStyle(labelStyle){fontSize=11,alignment=TextAnchor.MiddleCenter,wordWrap=true};
        Rect panel=new Rect((UIWidth-width)*.5f,(UIHeight-44f)*.5f,width,44f);
        GUI.Box(panel,GUIContent.none,boxStyle);GUI.Label(new Rect(panel.x+8,panel.y+3,panel.width-16,panel.height-6),message,hint);
    }
    void DrawZoneNotification()
    {
        if(!ZoneNotificationActive())return;
        if(GUI.Button(ZoneNotificationRect(),"Ресурсы в зоне закончились\nНажмите, чтобы перейти к месту")){
            cameraTarget=exhaustedZonePosition;ClampCameraTarget();ApplyCameraTransform();
        }
    }
    void DrawCursorTooltip()
    {
        if(string.IsNullOrEmpty(GUI.tooltip))return;
        Vector2 p=new Vector2(Input.mousePosition.x/UIScale,(Screen.height-Input.mousePosition.y)/UIScale);
        float width=210f,height=42f;
        Rect r=new Rect(Mathf.Clamp(p.x+14f,0f,Mathf.Max(0f,UIWidth-width)),Mathf.Clamp(p.y+18f,0f,Mathf.Max(0f,UIHeight-height)),width,height);
        GUI.Box(r,GUIContent.none,boxStyle);var style=new GUIStyle(labelStyle){fontSize=11,alignment=TextAnchor.MiddleCenter};
        GUI.Label(new Rect(r.x+5,r.y+3,r.width-10,r.height-6),GUI.tooltip,style);
    }
    void DrawInterface()
    {
        if(inMenu)
        {
            float w=440,h=410;Rect menu=new Rect((UIWidth-w)/2,(UIHeight-h)/2,w,h);GUI.Box(menu,GUIContent.none,boxStyle);
            GUILayout.BeginArea(new Rect(menu.x+24,menu.y+22,w-48,h-44));
            GUILayout.Label("ДАЛЬНИЙ РУБЕЖ · НОВАЯ ИГРА",titleStyle);GUILayout.Space(8);
            GUILayout.Label("Мир: 2048 × 2048 м. Густой лес, степь, редколесье в стиле саванны, горы, овраги, реки и озёра создаются вместе.",labelStyle);
            GUILayout.Space(8);GUILayout.Label("Размер зоны сбора (клетка 8 × 8 м):",labelStyle);
            zoneIndex=GUILayout.SelectionGrid(zoneIndex,new[]{"16 × 16","32 × 32","64 × 64"},3);
            GUILayout.Label("Зоны: 128 × 128 / 256 × 256 / 512 × 512 м",labelStyle);
            GUILayout.Label("Seed выбирается случайно при создании мира.",labelStyle);GUILayout.FlexibleSpace();
            if(File.Exists(SavePath)&&GUILayout.Button("ПРОДОЛЖИТЬ",GUILayout.Height(34)))LoadGame();
            if(File.Exists(SavePath)&&!confirmNew){if(GUILayout.Button("НОВАЯ ИГРА",GUILayout.Height(34)))confirmNew=true;}
            else if(GUILayout.Button(confirmNew?"ПОДТВЕРДИТЬ: НАЧАТЬ ЗАНОВО":"НАЧАТЬ ИГРУ",GUILayout.Height(34))){
                seed=new System.Random(Guid.NewGuid().GetHashCode()).Next(1,1000000);startedUtcTicks=DateTime.UtcNow.Ticks;GenerateWorld();inMenu=false;confirmNew=false;SaveGame(false);
            }
            if(confirmNew&&GUILayout.Button("Отмена"))confirmNew=false;
            if(!string.IsNullOrEmpty(saveStatus))GUILayout.Label(saveStatus,labelStyle);
            GUILayout.EndArea();return;
        }
        DrawSnowfall();
        DrawMinimap();
        DrawSeasonTimeline();
        var worldMatrix=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(UIScale*LeftScale,UIScale*LeftScale,1f));
        DrawLeftInterface();
        GUI.matrix=worldMatrix;
        DrawCenterHint();DrawZoneNotification();DrawCursorTooltip();
    }
    void DrawLeftInterface()
    {
        GUI.Box(MainPanelRect(),GUIContent.none,boxStyle);GUILayout.BeginArea(new Rect(22,20,275,390));
        mainScroll=GUILayout.BeginScrollView(mainScroll,false,true);
        GUILayout.Label("ДАЛЬНИЙ РУБЕЖ · ЛАГЕРЬ",titleStyle);
        GUILayout.Label(MapVersion+" · Seed: "+seed,labelStyle);
        if(!terrainTexturesReady) GUILayout.Label("ВНИМАНИЕ: не найдены текстуры рельефа!",labelStyle);
        GUILayout.Label("Зона сбора (в клетках):",labelStyle);
        int next=GUILayout.SelectionGrid(zoneIndex,new[]{"16 × 16","32 × 32","64 × 64"},3);
        if(next!=zoneIndex){zoneIndex=next;hasZone=false;if(outline!=null)outline.enabled=false;message="Размер изменён. Нажмите Alt + ПКМ на карте.";}
        GUILayout.Label(string.Format("Еда: {0}   Вода: {1}   Дерево: {2}   Камень: {3}",stocks[ResourceKind.Berries],stocks[ResourceKind.Water],stocks[ResourceKind.Wood],stocks[ResourceKind.Stone]),labelStyle);
        GUILayout.Label(string.Format("День {0}   Жители: {1}   Состояние: {2}/3",day,workers.Count,health),labelStyle);

        GUILayout.Label("СКОРОСТЬ ВРЕМЕНИ",labelStyle);
        speedIndex=GUILayout.SelectionGrid(speedIndex,new[]{"×1", "×1,5", "×2"},3);
        if(finished||success)GUILayout.Label(success?"ПЕРВЫЕ ДНИ ПРЕОДОЛЕНЫ":"ПОРАЖЕНИЕ",titleStyle);
        GUILayout.BeginHorizontal();if(GUILayout.Button(paused?"Продолжить":"Пауза"))paused=!paused;
        if(GUILayout.Button("Сохранить"))SaveGame(true);
        if(GUILayout.Button("В меню")){if(SaveGame(false))inMenu=true;}GUILayout.EndHorizontal();
        GUILayout.EndScrollView();GUILayout.EndArea();
        DrawPopulation();
        DrawConstruction();
        DrawResidentPanel();
    }
}
