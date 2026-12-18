using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Prototype only: primitive placeholder art and approximate gameplay values.
// No external assets or editor setup are required to enter play mode.
public sealed class CampPrototype : MonoBehaviour
{
    const int GridSize = 64;
    const float CellSize = 32f;
    const float MapSize = GridSize * CellSize; // 2048 metres: minimum fitting a 64-cell zone.
    const float TerrainHeight = 260f;
    const float DaySeconds = 90f;
    static readonly int[] ZoneSizes = { 16, 32, 64 };
    static readonly string[] Presets = { "Смешанный", "Горы", "Холмы", "Равнины", "Плоскогорья", "Низменности", "Овраги", "Озёра и реки" };
    enum ResourceKind { Berries, Wood, Stone, Water }
    sealed class ResourceNode
    {
        public Vector3 Position;
        public ResourceKind Kind;
        public int Amount;
        public GameObject Visual;
        public bool Reserved;
    }
    sealed class Worker
    {
        public Transform Visual;
        public ResourceNode Target;
        public float Work;
        public bool Returning;
        public Vector3 Home;
    }
    readonly List<ResourceNode> nodes = new List<ResourceNode>();
    readonly List<Worker> workers = new List<Worker>();
    readonly List<GameObject> objects = new List<GameObject>();
    readonly Dictionary<ResourceKind, int> stocks = new Dictionary<ResourceKind, int>();
    Terrain terrain;
    Camera cam;
    Light sun;
    LineRenderer outline;
    System.Random random;
    int seed = 28431, preset, zoneIndex = 1, day = 1, health = 3;
    int zoneX, zoneZ;
    bool selecting, hasZone, paused, finished, success;
    float dayTime, yaw = 35f, pitch = 55f, distance = 280f;
    Vector3 cameraTarget, camp;
    string message = "Выберите размер зоны и отметьте место на карте.";
    Material grassMat, rockMat, woodMat, berryMat, waterMat, humanMat, outlineMat;
    GUIStyle titleStyle, labelStyle, boxStyle;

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
        GenerateWorld();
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
        outlineMat = new Material(Shader.Find("Sprites/Default")); outlineMat.color = new Color(1f,.83f,.39f,1f);
    }
    float Noise(float x, float z, float frequency, float offset)
    {
        return Mathf.PerlinNoise(x * frequency + offset, z * frequency + offset * .71f);
    }
    float HeightAt(float x, float z)
    {
        float off = (seed % 100000) * .001f;
        float n = Noise(x,z,.0015f,off), detail = Noise(x,z,.006f,off+23f);
        float h = .11f + n*.12f + detail*.022f;
        float ridge = 1f - Mathf.Abs(Noise(x,z,.0011f,off+37f)*2f-1f);
        if (preset == 0 || preset == 1) h += Mathf.Pow(ridge, 4f) * (preset == 1 ? .43f : .23f);
        if (preset == 2) h = .11f+n*.20f+detail*.035f;
        if (preset == 3) h = .12f+n*.025f+detail*.008f;
        if (preset == 4) h = .10f + Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.42f,.55f,n))*.22f + detail*.012f;
        if (preset == 5) h = .045f+n*.035f+detail*.009f;
        if (preset == 6) h = .18f+n*.10f-Mathf.Pow(ridge,12f)*.13f;
        if (preset == 7) h = .085f+n*.035f+detail*.008f;
        // A meandering channel and a shallow lake in every generation type.
        float riverX = MapSize*.34f + Mathf.Sin(z*.0029f + off)*105f + Mathf.Sin(z*.008f+off)*25f;
        float channel = 1f - Mathf.SmoothStep(22f, 85f, Mathf.Abs(x-riverX));
        float lake = 1f - Mathf.SmoothStep(115f,170f,Vector2.Distance(new Vector2(x,z),new Vector2(MapSize*.67f,MapSize*.68f)));
        float waterLevel = .085f;
        h = Mathf.Lerp(h, waterLevel-.007f, Mathf.Max(channel,lake));
        return Mathf.Clamp01(h);
    }
    void GenerateWorld()
    {
        foreach (var obj in objects) if (obj != null) Destroy(obj); objects.Clear();
        if (terrain != null) { Destroy(terrain.gameObject); Destroy(terrain.terrainData); }
        if (outline != null) Destroy(outline.gameObject);
        nodes.Clear(); workers.Clear(); random = new System.Random(seed);
        stocks.Clear(); stocks[ResourceKind.Berries]=20; stocks[ResourceKind.Water]=20; stocks[ResourceKind.Wood]=10; stocks[ResourceKind.Stone]=10;
        day=1; dayTime=0; health=3; paused=false; finished=false; success=false; hasZone=false; selecting=false;
        TerrainData data = new TerrainData(); data.heightmapResolution=257; data.size=new Vector3(MapSize,TerrainHeight,MapSize);
        var heights = new float[257,257];
        for (int z=0;z<257;z++) for (int x=0;x<257;x++) heights[z,x]=HeightAt(x*MapSize/256f,z*MapSize/256f);
        data.SetHeights(0,0,heights);
        var layer = new TerrainLayer(); layer.diffuseTexture=Texture2D.whiteTexture; layer.diffuseRemapMax=new Vector4(.47f,.53f,.40f,1f); layer.tileSize=new Vector2(50,50);
        data.terrainLayers=new[]{layer};
        var terrainObject=Terrain.CreateTerrainGameObject(data); terrain=terrainObject.GetComponent<Terrain>(); terrain.name="Generated terrain"; terrain.heightmapPixelError=5;
        float sea=TerrainHeight*.085f;
        var water=GameObject.CreatePrimitive(PrimitiveType.Plane); water.name="Water level (prototype)"; water.transform.position=new Vector3(MapSize/2f,sea,MapSize/2f); water.transform.localScale=new Vector3(MapSize/10f,1,MapSize/10f); water.GetComponent<Renderer>().sharedMaterial=waterMat; Destroy(water.GetComponent<Collider>()); objects.Add(water);
        camp=Ground(new Vector3(MapSize*.48f,0,MapSize*.45f)); cameraTarget=camp;
        for(int i=0;i<650;i++)
        {
            float x=(float)random.NextDouble()*MapSize,z=(float)random.NextDouble()*MapSize; Vector3 p=Ground(new Vector3(x,0,z));
            if(p.y<sea+2 || Vector3.Distance(p,camp)<36f || data.GetSteepness(x/MapSize,z/MapSize)>38f) continue;
            double r=random.NextDouble(); var kind=r<.60?ResourceKind.Wood:r<.80?ResourceKind.Berries:ResourceKind.Stone;
            CreateNode(kind,p);
        }
        // A dependable water source at the river's edge.
        for(int i=0;i<24;i++) { float z=MapSize*(.12f+i*.032f); float off=(seed%100000)*.001f; float x=MapSize*.34f+Mathf.Sin(z*.0029f+off)*105f+Mathf.Sin(z*.008f+off)*25f; CreateNode(ResourceKind.Water,new Vector3(x,sea+.2f,z)); }
        for(int i=0;i<8;i++) { Vector3 p=Ground(camp+new Vector3((i%4-1.5f)*3,0,(i/4)*3)); var person=Primitive(PrimitiveType.Capsule,p+Vector3.up*1.5f,new Vector3(1.5f,1.5f,1.5f),humanMat,"Inhabitant"); workers.Add(new Worker{Visual=person.transform,Home=p}); }
        var campMarker=Primitive(PrimitiveType.Cylinder,camp+Vector3.up*.3f,new Vector3(5,.3f,5),woodMat,"Camp");
        var lineObj=new GameObject("Gathering zone"); outline=lineObj.AddComponent<LineRenderer>(); outline.useWorldSpace=true; outline.positionCount=5; outline.startWidth=2; outline.endWidth=2; outline.sharedMaterial=outlineMat; outline.enabled=false;
        message="Новый мир создан. Выберите зону сбора.";
    }
    Vector3 Ground(Vector3 p){ p.x=Mathf.Clamp(p.x,0,MapSize);p.z=Mathf.Clamp(p.z,0,MapSize);p.y=terrain.SampleHeight(p)+terrain.transform.position.y;return p; }
    GameObject Primitive(PrimitiveType type, Vector3 position, Vector3 scale, Material material, string name)
    {
        var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.position=position; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=material;
        var collider=go.GetComponent<Collider>(); if(collider!=null) Destroy(collider); objects.Add(go); return go;
    }
    void CreateNode(ResourceKind kind, Vector3 p)
    {
        GameObject obj=null;
        if(kind==ResourceKind.Wood){ obj=Primitive(PrimitiveType.Cylinder,p+Vector3.up*5,new Vector3(2,5,2),woodMat,"Tree trunk"); var crown=Primitive(PrimitiveType.Sphere,p+Vector3.up*13,new Vector3(10,14,10),grassMat,"Tree crown"); crown.transform.SetParent(obj.transform,true); }
        else if(kind==ResourceKind.Berries) obj=Primitive(PrimitiveType.Sphere,p+Vector3.up*1.5f,new Vector3(4,3,4),berryMat,"Berry bush");
        else if(kind==ResourceKind.Stone) obj=Primitive(PrimitiveType.Sphere,p+Vector3.up*1.5f,new Vector3(4,3,3),rockMat,"Stone");
        nodes.Add(new ResourceNode{Position=p,Kind=kind,Amount=kind==ResourceKind.Water?int.MaxValue:24,Visual=obj});
    }
    void Update()
    {
        CameraControls();
        if(selecting && Input.GetMouseButtonDown(0) && !PointerOverUI())
        {
            RaycastHit hit; if(Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition),out hit,5000f) && hit.collider.GetComponent<TerrainCollider>()!=null) SetZone(hit.point);
        }
        if(Input.GetKeyDown(KeyCode.Escape)) {if(selecting) selecting=false; else paused=!paused;}
        if(paused||finished) return;
        float dt=Time.deltaTime; dayTime+=dt;
        foreach(var worker in workers) UpdateWorker(worker,dt);
        if(dayTime>=DaySeconds){dayTime-=DaySeconds;EndDay();}
    }
    bool PointerOverUI(){Vector3 p=Input.mousePosition;return p.x<310 && p.y>Screen.height-510 || p.x>Screen.width-250 && p.y>Screen.height-150;}
    void CameraControls()
    {
        float dt=Time.unscaledDeltaTime; float speed=distance*.6f*dt;
        Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward, right=Quaternion.Euler(0,yaw,0)*Vector3.right;
        cameraTarget+=(forward*Input.GetAxisRaw("Vertical")+right*Input.GetAxisRaw("Horizontal"))*speed;
        cameraTarget.x=Mathf.Clamp(cameraTarget.x,0,MapSize); cameraTarget.z=Mathf.Clamp(cameraTarget.z,0,MapSize); cameraTarget.y=Ground(cameraTarget).y;
        if(Input.GetMouseButton(1)){yaw+=Input.GetAxis("Mouse X")*3; pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*3,25,80);}
        distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*distance*.1f,60,900);
        Quaternion rotation=Quaternion.Euler(pitch,yaw,0); cam.transform.position=cameraTarget-rotation*Vector3.forward*distance;cam.transform.rotation=rotation;
    }
    void SetZone(Vector3 p)
    {
        int size=ZoneSizes[zoneIndex]; int cx=Mathf.FloorToInt(p.x/CellSize), cz=Mathf.FloorToInt(p.z/CellSize);
        zoneX=Mathf.Clamp(cx-size/2,0,GridSize-size); zoneZ=Mathf.Clamp(cz-size/2,0,GridSize-size); hasZone=true;selecting=false;
        float x=zoneX*CellSize,z=zoneZ*CellSize, side=size*CellSize;
        Vector3[] corners={new Vector3(x,0,z),new Vector3(x+side,0,z),new Vector3(x+side,0,z+side),new Vector3(x,0,z+side),new Vector3(x,0,z)};
        for(int i=0;i<corners.Length;i++){corners[i]=Ground(corners[i]);corners[i].y=Mathf.Max(corners[i].y,TerrainHeight*.085f)+3;}
        outline.SetPositions(corners);outline.enabled=true;message="Зона создана. Жители самостоятельно выбирают ресурсы.";
    }
    bool InZone(ResourceNode n){return hasZone && n.Position.x>=zoneX*CellSize && n.Position.x<(zoneX+ZoneSizes[zoneIndex])*CellSize && n.Position.z>=zoneZ*CellSize && n.Position.z<(zoneZ+ZoneSizes[zoneIndex])*CellSize;}
    void UpdateWorker(Worker w,float dt)
    {
        if(w.Target==null)
        {
            ResourceNode best=null;float bestDist=float.MaxValue;
            foreach(var node in nodes) if(InZone(node)&&!node.Reserved&&node.Amount>0){float d=(node.Position-w.Visual.position).sqrMagnitude;if(d<bestDist){best=node;bestDist=d;}}
            if(best==null)return;w.Target=best;best.Reserved=true;w.Work=0;w.Returning=false;
        }
        Vector3 target=w.Returning?w.Home:w.Target.Position; Vector3 p=w.Visual.position; Vector2 planar=Vector2.MoveTowards(new Vector2(p.x,p.z),new Vector2(target.x,target.z),12f*dt);
        Vector3 next=Ground(new Vector3(planar.x,0,planar.y));next.y=Mathf.Max(next.y,TerrainHeight*.085f)+1.5f;w.Visual.position=next;
        if(Vector2.Distance(planar,new Vector2(target.x,target.z))>2f)return;
        if(!w.Returning){w.Work+=dt;if(w.Work>=3f)w.Returning=true;}
        else{int amount=Mathf.Min(4,w.Target.Amount);stocks[w.Target.Kind]+=amount;if(w.Target.Kind!=ResourceKind.Water)w.Target.Amount-=amount;w.Target.Reserved=false;if(w.Target.Amount<=0&&w.Target.Visual!=null)w.Target.Visual.SetActive(false);w.Target=null;}
    }
    void EndDay()
    {
        int need=workers.Count*2;bool shortage=stocks[ResourceKind.Berries]<need||stocks[ResourceKind.Water]<need;
        stocks[ResourceKind.Berries]=Mathf.Max(0,stocks[ResourceKind.Berries]-need);stocks[ResourceKind.Water]=Mathf.Max(0,stocks[ResourceKind.Water]-need);
        if(shortage){health--;message="Не хватает еды или воды.";}else if(health<3)health++;day++;
        if(health<=0){finished=true;success=false;message="Община не справилась. Создайте новый мир и попробуйте снова.";}
        else if(day>=5&&stocks[ResourceKind.Berries]>=30&&stocks[ResourceKind.Water]>=20){finished=true;success=true;message="Община пережила первые дни!";}
    }
    void OnGUI()
    {
        if(labelStyle==null){labelStyle=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};labelStyle.normal.textColor=Color.white;titleStyle=new GUIStyle(labelStyle){fontSize=19,fontStyle=FontStyle.Bold};boxStyle=new GUIStyle(GUI.skin.box);}
        GUI.Box(new Rect(10,10,300,490),GUIContent.none,boxStyle);GUILayout.BeginArea(new Rect(22,20,275,470));
        GUILayout.Label("ДАЛЬНИЙ РУБЕЖ · ЛАГЕРЬ",titleStyle);
        GUILayout.Label("Unity-прототип · модели-заглушки",labelStyle);
        GUILayout.Space(6);GUILayout.Label("Мир: 2048 × 2048 м · клетка 32 × 32 м",labelStyle);
        GUILayout.Label("Тип рельефа:",labelStyle);preset=GUILayout.SelectionGrid(preset,Presets,2,GUILayout.Height(104));
        GUILayout.BeginHorizontal();GUILayout.Label("Seed:",labelStyle,GUILayout.Width(42));string value=GUILayout.TextField(seed.ToString(),GUILayout.Width(90));int parsed;if(int.TryParse(value,out parsed))seed=parsed;
        if(GUILayout.Button("Создать мир")){GenerateWorld();}GUILayout.EndHorizontal();
        GUILayout.Space(4);GUILayout.Label("Зона сбора (в клетках):",labelStyle);
        int next=GUILayout.SelectionGrid(zoneIndex,new[]{"16 × 16","32 × 32","64 × 64"},3);
        if(next!=zoneIndex){zoneIndex=next;hasZone=false;if(outline!=null)outline.enabled=false;message="Размер изменён. Отметьте новую зону.";}
        if(GUILayout.Button(selecting?"Укажите место на карте…":"Отметить зону сбора"))selecting=!selecting;
        GUILayout.Label(string.Format("Еда: {0}   Вода: {1}   Дерево: {2}   Камень: {3}",stocks[ResourceKind.Berries],stocks[ResourceKind.Water],stocks[ResourceKind.Wood],stocks[ResourceKind.Stone]),labelStyle);
        GUILayout.Label(string.Format("День {0}   Жители: {1}   Состояние: {2}/3",day,workers.Count,health),labelStyle);
        GUILayout.Label(message,labelStyle); if(finished)GUILayout.Label(success?"ПОБЕДА":"ПОРАЖЕНИЕ",titleStyle);
        if(GUILayout.Button(paused?"Продолжить":"Пауза"))paused=!paused;
        GUILayout.Label("WASD — камера · ПКМ — вращение · колесо — масштаб · Esc — пауза",labelStyle);
        GUILayout.EndArea();
    }
}
