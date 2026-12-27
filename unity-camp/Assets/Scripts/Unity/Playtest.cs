using UnityEngine;
using System.Collections;
using System.IO;
namespace DalnyRubezh {
 public partial class GameHud {
    internal Vector2? testCursor;
    internal void TestMarker(HerdArea h){testCursor=MarkerRect(h).center;}
    internal void TestRegion(int region){setBiome=region;setSeason=0;}
    internal Vector2 RecipeSpot(int index)=>RecipeRect(index,structures.Length).center;
    internal void PreviewList(int index){
        menu=index<0?Menu.None:index==0?Menu.Camp:Menu.Tools;
        testCursor=index<0?(Vector2?)null:RecipeRect(0,index==0?structures.Length:GameSim.Tools.Length).center;
    }
 }
 public partial class WorldView {
    internal bool RangeDrawn(HerdArea h)=>herdLR.TryGetValue(h.Id,out var line) && line.enabled;
    internal Transform TestWalker(int id)=>setGO[id].transform;
    internal int CheckSpacing(){
        int checks=0;
        foreach(var a in sim.Settlers){
            if(!a.Alive)continue;
            var model=setGO[a.Id].transform;
            var centre=model.position;
            if(a.State==SState.Sleeping)centre+=model.up*model.localScale.x;
            var pos=map.ToCell(centre);
            if(Vector2.Distance(pos,VisibleCell(a))>.001f || (!a.HasPrevious && anchors[a.Id]!=a.Pos))Debug.LogError("POSE_FAIL "+a.Id);
            if(!Dry(pos,BodyRadius(a)/GameConfig.CellMeters))Debug.LogError("SHORE_FAIL");
            foreach(var b in sim.Settlers){
                if(!b.Alive||b.Id>=a.Id)continue;
                var other=setGO[b.Id].transform;
                var point=other.position;
                if(b.State==SState.Sleeping)point+=other.up*other.localScale.x;
                if(Vector2.Distance(pos,map.ToCell(point))*GameConfig.CellMeters+.002f<BodyRadius(a)+BodyRadius(b))
                    Debug.LogError("SPACING_FAIL "+a.Id+" "+b.Id);
                checks++;
            }
        }
        return checks;
    }
 }
 public class Playtest : MonoBehaviour {
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Init(){if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-motionTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-workTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wideTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-valleyTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-winterTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-housingTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rangeTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-coastTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-uiTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-headerTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-herdTest")>=0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-predatorTest")>=0)new GameObject("Test").AddComponent<Playtest>();}
  IEnumerator Capture(string file){
    yield return new WaitForEndOfFrame();
    var t=ScreenCapture.CaptureScreenshotAsTexture();
    File.WriteAllBytes(Path.Combine(Application.dataPath,"..",file+".jpg"),t.EncodeToJPG(90)); Destroy(t);
  }
  IEnumerator InterfaceTest(GameController c){
    var ui=c.GetComponent<GameHud>();
    ui.testSaveFolder=Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath,"slots-"+System.Guid.NewGuid().ToString("N"))).FullName;
    var g=GameSim.Create(new GameSetup{Seed=7});
    c.StartGame(g.Setup,g);g.Advance(100);
    foreach(var item in new[]{Recipe.Shelter,Recipe.Campfire,Recipe.Waterskin,Recipe.Bowl,Recipe.ShamanHut,Recipe.Knife,Recipe.Axe,Recipe.Spear,Recipe.Torch})
        if(!ui.RecipeIcon(item))Debug.LogError("ICON_FAIL "+item.Name);
    ui.PreviewList(0);yield return null;yield return Capture("recipesCamp");
    ui.testCursor=ui.RecipeSpot(3);yield return null;yield return Capture("bowl19");
    ui.PreviewList(1);yield return null;yield return Capture("recipesTools");
    ui.PreviewList(-1);c.Overlay=Overlay.Pause;yield return null;yield return Capture("pause54");
    ui.OpenSaves(true);ui.PickSlot(0);
    g.Advance(200);c.ToMenu();ui.ResetFront();
    yield return null;yield return Capture("home54");
    ui.OpenSaves(true);yield return null;yield return Capture("slots54");ui.PickSlot(1);
    ui.OpenSaves(true);ui.PickSlot(0);yield return null;yield return Capture("overwrite54");
    if(Chronicle.Read(Path.Combine(ui.testSaveFolder,"camp-v2.json")).Book.ticks!=100)Debug.LogError("OVERWRITE_FAIL");
    ui.OpenSaves(false);yield return null;yield return Capture("load54");
    ui.PickSlot(0);ui.PickSlot(0);
    if(c.Sim==null || c.Sim.Book.ticks!=100)Debug.LogError("LOAD_FAIL");
    ui.OpenSaves(false);ui.PickSlot(1);ui.PickSlot(1);
    if(c.Sim==null || c.Sim.Book.ticks!=200)Debug.LogError("SUSPEND_FAIL");
    c.SelSettler=c.Sim.Settlers[0];yield return null;yield return Capture("resident54");
    ui.ToggleTree();yield return null;yield return Capture("tree54");
    ui.ToggleTree();
    ui.OpenSaves(true);ui.PickSlot(0);ui.PickSlot(0);
    var rewritten=Chronicle.Read(Path.Combine(ui.testSaveFolder,"camp-v2.json"));
    if(rewritten.Book.ticks!=200 || !File.Exists(Path.Combine(ui.testSaveFolder,"camp-v2.json.bak")))Debug.LogError("REWRITE_FAIL");
    Debug.Log("UI_TEST_DONE "+Screen.width+" "+c.Sim.Book.ticks);
  }
  IEnumerator CoastTest(GameController c){
        bool river=false,lake=false,flood=false;
        for(int seed=1;seed<=12 && !(river&&lake&&flood);seed++){
            var g=GameSim.Create(new GameSetup{Seed=seed,Biome=Biome.MixedForest});
            var m=g.Map;
            int count=0;
            foreach(var p in m.Shore)if(m.Beach(m.Cell(p)))count++;
            Debug.Log("COAST seed "+seed+" sand "+count+" / "+m.Shore.Count);
            foreach(var kind in new[]{Landform.Lake,Landform.River}){
                if(kind==Landform.Lake?lake:river)continue;
                Vector2 spot=Vector2.zero;float best=0;
                foreach(var p in m.Shore){
                    int i=m.Cell(p);
                    if(p.x<32 || p.y<32 || p.x>m.N-32 || p.y>m.N-32 || !m.Beach(i))continue;
                    if(m.Relief[i-1]!=kind && m.Relief[i+1]!=kind && m.Relief[i-m.N]!=kind && m.Relief[i+m.N]!=kind)continue;
                    float score=0;
                    for(int v=-5;v<=5;v++)for(int u=-5;u<=5;u++)score+=m.SandCover(i+v*m.N+u);
                    if(score>best){spot=p;best=score;}
                }
                if(best==0)continue;
                m.Reveal(spot,90);
                c.StartGame(g.Setup,g);g.Notices.Clear();c.Toast=null;
                c.FocusPos=m.ToWorld(spot);c.Dist=143;c.Pitch=59;
                yield return null;yield return null;yield return Capture("coast"+kind);
                if(kind==Landform.Lake)lake=true;else river=true;
                Debug.Log("COAST_VIEW "+kind+" seed "+seed+" "+spot);
            }
            if(!flood && count>0){
                m.SetWater(2);
                int under=0;
                for(int i=0;i<m.T.Length;i++)if(m.Flooded(i)){
                    if(m.Beach(i))Debug.LogError("FAIL wet sand");under++;
                }
                m.SetWater(0);
                int back=0;foreach(var p in m.Shore)if(m.Beach(m.Cell(p)))back++;
                flood=under>0 && count==back;
            }
        }
        Debug.Log("COAST_DONE river "+river+" lake "+lake+" flood "+flood);
        Application.Quit(river&&lake&&flood?0:1);yield break;
  }
  IEnumerator RangeTest(GameController c){
    GameSim game=null;
    for(int seed=1;seed<=20;seed++){
        game=GameSim.Create(new GameSetup{Seed=seed,Biome=Biome.MixedForest});
        if(game.Map.Springs.Count>0 && game.Map.Herds.Count>0)break;
    }
    var ui=c.GetComponent<GameHud>();
    var m=game.Map;
    var h=m.Herds.Find(a=>a.Species==Species.Deer)??m.Herds[0];
    var source=m.Springs[0];
    m.Reveal(source,100);m.Reveal(h.Center,70);h.Confirmed=true;
    c.StartGame(game.Setup,game);game.Notices.Clear();c.Toast=null;ui.testCursor=Vector2.zero;
    c.FocusPos=m.ToWorld(source);c.Pitch=72;c.Dist=356;
    yield return null;yield return null;yield return Capture("headwater");
    c.FocusPos=m.ToWorld(h.Center);c.Dist=h.Radius*18;
    yield return null;yield return null;ui.TestMarker(h);
    yield return null;yield return Capture("rangeHover");
    if(c.View.RangeDrawn(h))Debug.LogError("FAIL visible before click");
    ui.ToggleRange(h);yield return null;yield return null;yield return Capture("rangeShow");
    if(!c.View.RangeDrawn(h))Debug.LogError("FAIL missing range");
    ui.ToggleRange(h);yield return null;yield return null;
    if(c.View.RangeDrawn(h))Debug.LogError("FAIL still visible");
    c.HuntHerd=h;c.Overlay=Overlay.HuntConfirm;yield return null;yield return Capture("huntSmall");
    c.OpenScout(h.Center);yield return null;yield return Capture("scoutSmall");
    c.ReqRecipe=Recipe.Shelter;c.Overlay=Overlay.Requirements;yield return null;yield return Capture("requirementsSmall");
    c.Overlay=Overlay.None;ui.PreviewList(0);yield return null;yield return Capture("smallCamp");
    ui.PreviewList(1);yield return null;yield return Capture("smallTools");
    Debug.Log("RANGE_OK "+game.Setup.Seed+" "+source+" "+h.Species);
    Application.Quit();
  }
  IEnumerator HousingTest(GameController c){
    var ui=c.GetComponent<GameHud>();
    foreach(var region in new[]{Biome.Steppe,Biome.Tundra,Biome.Desert,Biome.Jungle}){
        var g=GameSim.Create(new GameSetup{Seed=1,Biome=region,StartSeason=region==Biome.Tundra?SeasonId.Winter:ClimateProfile.Get(region).Cycle[0].Season,Southern=region==Biome.Jungle});
        c.StartGame(g.Setup,g);g.Notices.Clear();c.Toast=null;
        ui.PreviewList(-1);ui.testCursor=Vector2.zero;
        c.Dist=46;yield return null;yield return null;
        if(region==Biome.Steppe){
            yield return Capture("residentsIdle");
            var person=g.Settlers[0];
            var point=c.ToScreen(c.View.VisibleWorld(person)+Vector3.up*(g.IsChild(person)?1:1.55f));
            c.WorldClick(point.Value,false);yield return null;
            if(c.SelSettler!=person)Debug.LogError("HOUSING_FAIL select");
            yield return Capture("residentClick");
            c.WorldClick(new Vector2(25,80),false);yield return null;
            if(c.SelSettler!=null)Debug.LogError("HOUSING_FAIL deselect");
        }
        ui.PreviewList(0);yield return null;yield return Capture("home"+region);
        if(g.BrushMaterials){
            ui.testCursor=ui.RecipeSpot(1);
            yield return null;yield return Capture("fire"+region);
        }
        Debug.Log("HOME_VIEW "+region+" "+g.Map.Housing.Name);
    }
    Application.Quit();
  }
  IEnumerator MotionTest(GameController c){
    var g=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.Steppe,Children=2});
    var p=g.Camp.Pos;
    int kids=0;
    foreach(var s in g.Settlers){
        if(g.IsChild(s)){s.Sex=kids==0?Sex.Male:Sex.Female;s.Pos=p+new Vector2(-.39f+.76f*kids,-1.7f);kids++;}
        else{
            s.Sex=s.Id==2||s.Id==3?Sex.Female:Sex.Male;
            s.Pos=p+new Vector2((s.Id%5-2)*.79f,-2.5f-s.Id/5);
            if(s.Id==1||s.Id==3){s.State=SState.Working;s.Next=s.Id==1?Arrive.Build:Arrive.Gather;}
        }
    }
    c.StartGame(g.Setup,g);c.Toast=null;g.Notices.Clear();
    c.FocusPos=g.Map.ToWorld(p-Vector2.up*2.7f);c.Dist=25;c.Pitch=19;c.Yaw=175;
    yield return null;yield return null;yield return Capture("tribe14");
    var hud=c.GetComponent<GameHud>();
    hud.enabled=false;
    var resident=g.Settlers.Find(s=>!g.IsChild(s) && s.Sex==Sex.Male && s.Id%3==2);
    if(resident!=null){
        c.FocusPos=c.View.VisibleWorld(resident);c.Cam.fieldOfView=17;
        yield return null;yield return Capture("resident16");
    }
    c.Cam.fieldOfView=45;hud.enabled=true;
    var male=c.View.transform.GetComponentsInChildren<SkinnedMeshRenderer>();
    bool boy=false,girl=false;
    foreach(var sk in male){boy|=sk.sharedMesh.name=="Boy";girl|=sk.sharedMesh.name=="Girl";}
    bool ok=boy&&girl&&c.View.CheckSkins();
    g.Settlers[0].BirthDay=-25*360;
    c.Paused=false;c.SpeedIdx=0;
    yield return new WaitForSecondsRealtime(.42f);
    int before=g.Book.ticks;c.SpeedIdx=3;
    yield return new WaitForSecondsRealtime(.5f);
    c.Paused=true;int after=g.Book.ticks;
    yield return new WaitForSecondsRealtime(.22f);
    ok &= before>0 && after>before && after==g.Book.ticks;
    Debug.Log("MOTION speed "+before+" "+after+" "+g.Book.ticks);
    c.View.ShowCases(p);
    c.FocusPos=g.Map.ToWorld(p+Vector2.up*2.9f);c.Pitch=22;c.Yaw=0;
    yield return null;yield return Capture("animals14");
    hud.enabled=false;c.Cam.fieldOfView=27;
    c.FocusPos=g.Map.ToWorld(p+new Vector2(-2.45f,3.5f));
    yield return null;yield return Capture("mammoth16");
    c.Cam.fieldOfView=45;hud.enabled=true;
    c.FocusPos=g.Map.ToWorld(p+Vector2.up*2.9f);
    c.View.ShowCases(p,true);
    yield return null;yield return Capture("feed14");
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-motionReel")>=0){
        c.GetComponent<GameHud>().enabled=false;
        string folder=Path.Combine(Application.dataPath,"..","MotionFrames");
        Directory.CreateDirectory(folder);
        for(int frame=0;frame<336;frame++){
            c.View.ReelFrame(c,p,frame);
            yield return new WaitForEndOfFrame();
            var img=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),img.EncodeToJPG(94));Destroy(img);
        }
    }
    Debug.Log(ok?"MOTION_OK":"MOTION_FAIL");
    Application.Quit(ok?0:1);
  }
  IEnumerator WorkTest(GameController c){
    var g=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.MixedForest});
    var p=g.Camp.Pos;
    var hut=new Building{Id=1,Kind=BuildingKind.Shelter,Done=true,Pos=p+new Vector2(1,1)};
    g.Camp.Buildings.Add(hut);
    g.Camp.Buildings.Add(new Building{Id=2,Kind=BuildingKind.Campfire,Lit=true,Done=true,Fuel=8,Pos=p+new Vector2(-1,1)});
    c.StartGame(g.Setup,g);c.Toast=null;g.Notices.Clear();
    c.FocusPos=g.Map.ToWorld(p);c.Dist=25;c.Pitch=26;c.Yaw=38;
    for(int i=0;i<4;i++){
        var s=g.Settlers[i];s.State=SState.Working;
        s.Next=new[]{Arrive.Build,Arrive.Gather,Arrive.Craft,Arrive.FireExp}[i];
        s.Pos=p+new Vector2(1.1f-i*.7f,-.27f);s.HasPrevious=false;
    }
    yield return null;yield return null;yield return Capture("campWork");
    g.Book.ticks+=3;
    yield return null;yield return Capture("campPose");
    foreach(var h in g.Map.Herds)if(h.Species!=Species.Hare && h.Count>0){
        h.Confirmed=true;g.Map.Reveal(h.Center,48);c.FocusPos=g.Map.ToWorld(h.Center);
        c.Pitch=39;c.Yaw=115;yield return null;yield return null;yield return Capture("campWild");break;
    }
    var night=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.MixedForest});
    night.Camp.Buildings.Add(hut);
    night.Cal.Minutes=night.Cal.Dusk*60+1;
    night.Advance(480);
    c.StartGame(night.Setup,night);c.Toast=null;night.Notices.Clear();
    c.FocusPos=night.Map.ToWorld(hut.Pos);c.Pitch=55;c.Dist=26;c.Yaw=15;
    yield return null;yield return null;
    int inside=0,outside=0;
    Settler first=null;
    foreach(var s in night.Settlers){
        var model=c.View.TestWalker(s.Id);
        if(s.State!=SState.Sleeping || model.forward.y<.99f || !model.Find("Grass bed").gameObject.activeInHierarchy)
            throw new System.Exception("SLEEP_FAIL pose "+s.Id+" "+s.Activity);
        if(s.Housed){
            if(s.Pos!=hut.Pos || !hut.Occupants.Contains(s.Id) || !s.Path.Contains(hut.Entrance) ||
                Vector2.Distance(c.View.VisibleCell(s),hut.Pos)>.4f)throw new System.Exception("SLEEP_FAIL bed");
            inside++;
        }else{outside++;first=s;}
    }
    if(inside!=4 || outside==0)throw new System.Exception("SLEEP_FAIL capacity");
    yield return Capture("sleepCamp");
    c.FocusPos=c.View.VisibleWorld(first);c.Dist=10;c.Pitch=49;
    yield return null;yield return Capture("sleepOutside");
    night.Cal.Minutes=night.Cal.Dawn*60+1;night.Advance(night.Book.ticks+2);
    yield return null;yield return null;
    foreach(var s in night.Settlers)
        if(s.Housed || c.View.TestWalker(s.Id).Find("Grass bed").gameObject.activeSelf)
            throw new System.Exception("SLEEP_FAIL wake");
    for(int x=-4;x<=4 && night.Camp.Buildings.Count<3;x++)
        for(int y=-4;y<=4 && night.Camp.Buildings.Count<3;y++){
            var site=night.Camp.Pos+new Vector2(x,y);
            if(night.PlacementProblem(site)==null)
                night.Camp.Buildings.Add(new Building{Id=3+night.Camp.Buildings.Count,Kind=BuildingKind.Shelter,Done=true,Pos=site});
        }
    night.Cal.Minutes=night.Cal.Dusk*60+1;
    night.Advance(night.Book.ticks+480);
    c.FocusPos=night.Map.ToWorld(night.Camp.Pos);c.Dist=48;
    yield return null;yield return null;
    foreach(var s in night.Settlers){
        var bed=night.Camp.Buildings.Find(b=>b.Occupants.Contains(s.Id));
        Debug.Log("BED "+s.Id+" "+s.Activity+" pos "+s.Pos+" home "+bed?.Pos+" shown "+c.View.VisibleCell(s));
        }
    foreach(var s in night.Settlers){
        var bed=night.Camp.Buildings.Find(b=>b.Occupants.Contains(s.Id));
        if(bed==null || s.State!=SState.Sleeping || s.Pos!=bed.Pos ||
            Vector2.Distance(c.View.VisibleCell(s),bed.Pos)>.4f)
            throw new System.Exception("SLEEP_FAIL full camp "+s.Id);
    }
    Debug.Log("SLEEP_OK inside "+inside+" outside "+outside+" full camp "+night.Settlers.Count);
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-shelterArt")>=0){
        c.GetComponent<GameHud>().enabled=false;
        foreach(var biome in new[]{Biome.MixedForest,Biome.Steppe,Biome.Tundra,Biome.Jungle}){
            var site=GameSim.Create(new GameSetup{Seed=1,Biome=biome});
            var house=new Building{Id=1,Done=true,Kind=BuildingKind.Shelter,Pos=site.Camp.Pos+new Vector2(2,2)};
            site.Camp.Buildings.Add(house);
            site.Cal.Minutes=720;
            c.StartGame(site.Setup,site);c.FocusPos=site.Map.ToWorld(house.Pos);
            c.Dist=25;c.Pitch=18;c.Yaw=16;c.Cam.fieldOfView=24;
            yield return null;yield return null;yield return Capture("shelter17"+biome);
            Debug.Log("SHELTER_VIEW "+biome+" "+site.Map.Housing.Id);
        }
    }
    Debug.Log("WORK_OK");Application.Quit();
  }
  IEnumerator Start(){
    Application.runInBackground=true; Debug.Log("CAMP_BEGIN"); yield return new WaitForSeconds(.5f);
    var c=Object.FindAnyObjectByType<GameController>();
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-motionTest")>=0){
        yield return MotionTest(c);yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-workTest")>=0){
        yield return WorkTest(c);yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wideTest")>=0){
        var hudWide=c.GetComponent<GameHud>();
        string tag="wide"+Screen.width+"x"+Screen.height;
        yield return Capture(tag+"Home");
        yield return new WaitForSecondsRealtime(2);
        yield return Capture(tag+"Mist");
        hudWide.front=GameHud.Front.Options;
        yield return null;yield return Capture(tag+"Video");
        hudWide.ResetFront();
        c.StartGame(new GameSetup{Seed=1,Biome=Biome.Steppe});
        c.Toast=null;c.Sim.Notices.Clear();
        yield return null;yield return Capture(tag+"Game");
        if(Mathf.Abs(c.Cam.aspect-(float)Screen.width/Screen.height)>.002f)Debug.LogError("WIDE FAIL aspect");
        Debug.Log("WIDE "+tag+" aspect "+c.Cam.aspect+" FOV "+c.Cam.fieldOfView);
        Application.Quit();yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-valleyTest")>=0){

        yield return Capture("valleyStart");
        yield return new WaitForSecondsRealtime(3);
        yield return Capture("valleyEnd");
        Debug.Log("VALLEY OK");
        Application.Quit();yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-winterTest")>=0){
        c.StartGame(new GameSetup{Seed=1,Biome=Biome.Tundra,StartSeason=SeasonId.Winter});
        var winterHud=c.GetComponent<GameHud>();
        void Tab(EventType type){winterHud.SpeedTab(new Event{type=type,keyCode=KeyCode.Tab});}
        c.Overlay=Overlay.Pause;
        Tab(EventType.KeyDown);Tab(EventType.KeyUp);
        bool ok=c.SpeedIdx==0 && c.Paused;
        c.Overlay=Overlay.None;
        foreach(int i in new[]{1,2,3,0}){
            Tab(EventType.KeyDown);Tab(EventType.KeyDown);Tab(EventType.KeyUp);
            ok &= c.SpeedIdx==i && !c.Paused;
        }
        Debug.Log(ok?"WINTER Tab OK":"WINTER Tab FAIL");
        yield return new WaitForSeconds(.7f);yield return Capture("winter");
        Application.Quit(ok?0:1);yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-housingTest")>=0){
        yield return HousingTest(c);yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rangeTest")>=0){
        yield return RangeTest(c);yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-predatorTest")>=0){
        var raid=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.Steppe});
        raid.TrialDay=1;
        raid.Camp.Food.Add(FoodType.Plant,120,0);
        c.StartGame(raid.Setup,raid);
        raid.Advance((int)((raid.Cal.Dusk*60-raid.Cal.Minutes)*4)+5);
        var pack=raid.Pack;
        if(pack==null || pack.Stage!=RaidStage.Approaching){Debug.LogError("PRED_FAIL no attack");Application.Quit(1);yield break;}
        while(Vector2.Distance(pack.Position,raid.Camp.Pos)>12 && pack.Stage==RaidStage.Approaching && raid.Book.ticks<5800)
            raid.Advance(raid.Book.ticks+1);
        raid.Map.Reveal(pack.Position,22);
        c.Dist=34;c.Pitch=29;c.Yaw=45;
        raid.Notices.Clear();c.Toast=null;
        for(int frame=0;frame<36;frame++){
            c.FocusPos=raid.Map.ToWorld(pack.Point(1));
            yield return null;
            if(frame==15)yield return Capture("predators");
        }
        Debug.Log("PRED_VIEW "+pack.Name+" "+pack.Stage+" "+pack.Count);
        Application.Quit();yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-coastTest")>=0){
        yield return CoastTest(c);yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-headerTest")>=0){
        var game=GameSim.Create(new GameSetup{Seed=1,Biome=Biome.Steppe});
        c.StartGame(game.Setup,game);
        var testHud=c.GetComponent<GameHud>();
        game.Notices.Clear();c.Toast=null;testHud.testCursor=Vector2.zero;
        yield return null;yield return Capture("header"+Screen.width);
        for(int i=0;i<3;i++)game.Camp.Buildings.Add(new Building{Kind=BuildingKind.Shelter,Done=true,Pos=game.Camp.Pos+new Vector2(5,i*4)});
        game.Camp.Add(Item.Logs,28);game.Camp.Add(Item.DryGrass,19);
        game.Camp.Add(Item.Hide,5);game.Camp.Food.Add(FoodType.Plant,120,0);
        float width=Screen.width/Mathf.Min(Screen.height/900f,Screen.width/1200f);
        testHud.testCursor=new Vector2(width/2+312+Mathf.Min(398,width/2-324)*.3f,40);
        yield return null;yield return Capture("headerBuilt"+Screen.width);
        game.Camp.Food.Consume(game.Camp.Food.Total);
        testHud.testCursor=new Vector2(width/2-312-Mathf.Min(336,width/2-304-(width<1480?20:206))*.5f,40);
        yield return null;yield return Capture("headerLow"+Screen.width);
        testHud.PreviewList(0);yield return null;yield return Capture("compactCamp"+Screen.width);
        testHud.PreviewList(1);yield return null;yield return Capture("compactTools"+Screen.width);
        testHud.PreviewList(-1);
        game.Cal.Minutes=22*60;
        testHud.testCursor=new Vector2(width/2+70,862);
        yield return null;yield return null;yield return Capture("compactNight"+Screen.width);
        Debug.Log("HEADER_OK "+Screen.width+" beds "+game.ShelterCapacity);
        Application.Quit();yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-herdTest")>=0){
        var run=GameSim.Create(new GameSetup{Seed=14,Biome=Biome.Steppe});
        c.StartGame(run.Setup,run);
        HerdArea herd=null;
        while(herd==null && run.Book.ticks<12000){
            run.Advance(run.Book.ticks+20);
            herd=run.Map.Herds.Find(a=>a.Migrating);
        }
        if(herd==null){Debug.LogError("HERD_FAIL no route");Application.Quit(1);yield break;}
        run.Advance(run.Book.ticks+160);
        c.Dist=61;c.Pitch=36;c.Yaw=45;
        var start=herd.Center;
        run.Map.Reveal(start,48);herd.Confirmed=true;
        run.Notices.Clear();c.Toast=null;
        for(int frame=0;frame<100;frame++){
            run.Advance(run.Book.ticks+1);
            c.FocusPos=run.Map.ToWorld(herd.Track(herd.Count/2));
            yield return null;
            if(frame==15 || frame==85)yield return Capture("migration"+frame);
        }
        Debug.Log("HERD_VIEW "+herd.Species+" length "+Vector2.Distance(start,herd.Center)+" moving "+herd.Migrating);
        Application.Quit();yield break;
    }
    if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-uiTest")>=0){
        yield return InterfaceTest(c);Application.Quit();yield break;
    }
    yield return Capture("menu");
    foreach(var source in c.GetComponents<AudioSource>())if(source.clip!=null)Debug.Log("AUDIO "+source.clip.name+" "+source.isPlaying+" "+source.volume);
    var ui=c.GetComponent<GameHud>();
    ui.front=GameHud.Front.Options;
    for(int i=0;i<3;i++){ui.optionTab=i;yield return null; yield return Capture("options"+i);}
    ui.front=GameHud.Front.Setup;
    foreach(int seed in new[]{1,2,7,8,12,20,35,11,13,14,27,28,17}){
        ui.mapSize=seed==17?WorldMap.VastSize:seed==11?WorldMap.WideSize:seed==13?WorldMap.LargeSize:WorldMap.StandardSize;
        ui.TestRegion(seed==27?7:seed==28?8:seed==11?3:seed==14?2:0);
        ui.climatePreview=seed==11||seed==14||seed==27||seed==28;
        ui.setSeed=seed.ToString();
        float until=Time.realtimeSinceStartup+22;
        while((ui.previewWorld==null||ui.previewWorld.Seed!=seed) && Time.realtimeSinceStartup<until)yield return null;
        yield return null;
        if(ui.previewWorld==null || ui.previewWorld.Seed!=seed){
            Debug.LogError("PREVIEW_FAIL timeout "+seed+" (requires window repaint)");
            Application.Quit(1);yield break;
        }
        yield return Capture(seed==17?"setup":"world"+seed);
        Debug.Log("PREVIEW "+seed+" "+ui.previewWorld.LandscapeName+" "+ui.previewWorld.N);
    }
    ui.mystery=true;yield return null;yield return Capture("random");
    ui.mystery=false;
    ui.ResetFront();
    c.StartGame(ui.SelectedWorld(17));
    var p=ui.previewWorld; var m=c.Sim.Map;
    if(p==null||p.Start!=m.Start||!System.Linq.Enumerable.SequenceEqual(p.H,m.H)||!System.Linq.Enumerable.SequenceEqual(p.T,m.T))Debug.LogError("PREVIEW_FAIL");else Debug.Log("PREVIEW_MATCH");
    yield return new WaitForSeconds(.6f);
    yield return Capture("camp");
    c.SelSettler=c.Sim.Settlers[0];yield return null;yield return Capture("resident");c.SelSettler=null;
    var hud=c.GetComponent<GameHud>();
    hud.ToggleTree(); yield return null; yield return Capture("skills");
    hud.ToggleTree();
    if(!c.Paused||c.Overlay!=Overlay.None)Debug.LogError("TREE_FAIL");
    c.Overlay=Overlay.Settings;hud.optionTab=3;yield return null;yield return Capture("gameOptions");c.Overlay=Overlay.None;
    hud.ToggleAtlas();yield return null;yield return Capture("atlas");
    hud.layer=2;yield return null;yield return Capture("belts");hud.ToggleAtlas();
    hud.layer=3;hud.ToggleAtlas();yield return null;yield return Capture("heat");hud.ToggleAtlas();
    c.Dist=950;c.Pitch=46;
    yield return null;yield return Capture("valley");c.Dist=72;c.Pitch=44;
    var g=c.Sim;
    c.BeginTool(Tool.Zone);c.NearCamp(); Debug.Log("ZONE "+c.Zone.Count);c.ConfirmZone();
    g.Advance(4*3100);
    if(g.Map.WaterKnown)g.ToggleFish();
    
    foreach(var tool in GameSim.Tools)g.OrderTool(tool);
    g.Advance(4*3210);
    if(g.Book.orders.Count<3)foreach(var tool in GameSim.Tools)g.OrderTool(tool);
    string build=g.TryPlace(Recipe.Shelter,g.Camp.Pos+new Vector2(4,1));
    Debug.Log("SHELTER "+(build??"started"));
    if(build==null)g.SetPriority(g.Tasks.Find(t=>t.Site!=null),2);
    string fire=g.TryPlace(Recipe.Campfire,g.Camp.Pos+new Vector2(0,3));
    Debug.Log("FIRE "+(fire??"started"));
    hud.PreviewList(0); yield return null; yield return Capture("campHint");
    hud.PreviewList(1); yield return null; yield return Capture("toolHint");
    hud.PreviewList(-1); yield return null; yield return Capture("taskRows");
    g.Advance(4*4750);
    Debug.Log("BUILT "+g.ShelterCapacity+" water "+g.Map.WaterKnown+" fire "+g.FireMastered);
    Debug.Log("CRAFT "+g.Camp.Get(Item.Flake)+" "+g.Camp.Get(Item.Cord)+" queue "+g.Queue.Count);var save=Path.Combine(Application.temporaryCachePath,"roundtrip-v9.json");
    string v8=Path.Combine(Application.temporaryCachePath,"roundtrip-v8.json");
    if(File.Exists(v8))Debug.Log("OLDER_SAVE "+Chronicle.Read(v8).Book.version);
    string v7=Path.Combine(Application.temporaryCachePath,"roundtrip-v7.json");
    if(File.Exists(v7))Debug.Log("OLDER_SAVE "+Chronicle.Read(v7).Book.version);
    string v6=Path.Combine(Application.temporaryCachePath,"roundtrip-v6.json");
    if(File.Exists(v6))Debug.Log("OLDER_SAVE "+Chronicle.Read(v6).Book.version);
    var previous=Path.Combine(Application.temporaryCachePath,"roundtrip.json");
    if(File.Exists(previous)){
        var old=Chronicle.Read(previous);
        Debug.Log("LEGACY "+old.Map.N+" "+old.Cal.Minutes+" "+old.Camp.Food.Total);
    }
    string v5=Path.Combine(Application.temporaryCachePath,"roundtrip-v5.json");
    if(File.Exists(v5))Debug.Log("OLDER_SAVE "+Chronicle.Read(v5).Book.version);
    string v4=Path.Combine(Application.temporaryCachePath,"roundtrip-v4.json");
    if(File.Exists(v4))Debug.Log("OLDER_SAVE "+Chronicle.Read(v4).Book.version);
    string v3=Path.Combine(Application.temporaryCachePath,"roundtrip-v3.json.bak");
    if(File.Exists(v3)){
        var old3=Chronicle.Read(v3);
        Debug.Log("OLDER_SAVE "+old3.Book.version+" "+old3.Map.N+" "+old3.Cal.Minutes+" "+old3.Camp.Food.Total);
    }
    g.Book.Write(save);
    var restored=Chronicle.Read(save);
    Debug.Log("RESTORE "+restored.Cal.Minutes+" "+restored.Camp.Food.Total+" "+g.Camp.Food.Total+" tools "+string.Join(",",g.Stock)+" orders "+g.Book.orders.Count+" tasks "+g.Tasks.Count);
    if(g.Map.N!=restored.Map.N||g.Map.Start!=restored.Map.Start||g.Tasks.Count!=restored.Tasks.Count||g.Camp.Food.Total!=restored.Camp.Food.Total||restored.Cal.Minutes!=g.Cal.Minutes||string.Join(",",g.Stock)!=string.Join(",",restored.Stock))Debug.LogError("SAVE_FAIL");
    c.Paused=false;c.SpeedIdx=2; c.Dist=65;
    yield return new WaitForSeconds(2);
    yield return Capture("near"); hud.ToggleTree(); yield return null; yield return Capture("progress");
    hud.ToggleTree();
    if(c.Paused||c.Overlay!=Overlay.None) Debug.LogError("TREE_FAIL");else Debug.Log("TREE_RESUME_OK");
    // Exercise sub-centimetre motion after the replay checks, without changing any save.
    c.Paused=true;
    var person=g.Settlers.Find(a=>a.Alive && !g.IsChild(a));
    var model=c.View.TestWalker(person.Id);
    person.Pos=g.Camp.Pos+new Vector2(3,3);
    person.HasPrevious=true;person.State=SState.Walking;
    c.FocusPos=g.Map.ToWorld(person.Pos);c.Dist=25;c.Pitch=22;c.Yaw=45;
    int passed=0;
    for(int dir=0;dir<8;dir++){
        float angle=dir*Mathf.PI/4;
        var step=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
        for(int j=0;j<5;j++){
            person.VisualPrevious=person.Pos;person.Pos+=step*.0018f;
            yield return null;
            if(Vector3.Dot(model.forward,new Vector3(step.x,0,step.y))>.999f)passed++;
        }
    }
    if(passed!=40)Debug.LogError("HEADING_FAIL "+passed);
    else Debug.Log("HEADING_OK "+passed);
    for(int j=0;j<15;j++){
        person.VisualPrevious=person.Pos;person.Pos+=Vector2.right*.018f;
        yield return null;
        if(j==3||j==13)yield return Capture("walk"+j);
    }
    int checks=0;
    c.Dist=31;c.Pitch=54;c.Yaw=15;
    var ford=System.Array.IndexOf(m.Relief,Landform.Ford);
    var crossing=ford<0?g.Camp.Pos:new Vector2(ford%m.N+.5f,ford/m.N+.5f);
    var points=new[]{g.Camp.Pos,g.Campfire?.Pos??g.Camp.Pos,g.Camp.Buildings.Count>0?g.Camp.Buildings[0].Pos:g.Camp.Pos,crossing};
    for(int scenario=0;scenario<points.Length;scenario++){
        var centre=points[scenario];c.FocusPos=m.ToWorld(centre);
        foreach(var a in g.Settlers){
            a.HasPrevious=false;a.Pos=centre;
            a.State=scenario==2?SState.Sleeping:SState.Working;
        }
        yield return new WaitForEndOfFrame();
        checks+=c.View.CheckSpacing();
        Debug.Log("SPACING_CASE "+scenario+" "+checks);
        yield return Capture("crowd"+scenario);
    }
    for(int j=0;j<=90;j++){
        foreach(var a in g.Settlers){
            float theta=a.Id*2*Mathf.PI/g.Settlers.Count;
            a.State=SState.Walking;a.HasPrevious=true;
            Vector2 dir=new Vector2(Mathf.Sin(theta),Mathf.Cos(theta));
            a.Pos=g.Camp.Pos+dir*((45-j)*.036f);
            a.VisualPrevious=a.Pos+dir*.036f;
        }
        yield return new WaitForEndOfFrame();
        checks+=c.View.CheckSpacing();
    }
    Debug.Log("SPACING_CHECKS "+checks+" ford "+ford);
    foreach(var herd in m.Herds)Debug.Log("HERD "+herd.Species+" "+herd.Count);
    var watch=GameSim.Create(new GameSetup{Seed=14,Biome=Biome.Steppe,Size=WorldMap.StandardSize,StartSeason=SeasonId.Spring});
    c.StartGame(watch.Setup,watch);c.Dist=31;c.Pitch=24;c.Yaw=15;
    foreach(Species sp in System.Enum.GetValues(typeof(Species))){
        var herd=watch.Map.Herds.Find(h=>h.Species==sp);
        if(herd==null){Debug.Log("NO_HERD "+sp);continue;}
        watch.Map.Reveal(herd.Center,18);herd.Confirmed=true;
        c.FocusPos=watch.Map.ToWorld(herd.Center);
        yield return null; yield return Capture("wild"+sp);
    }
    for(int seed=1;seed<=24;seed++){
        var south=GameSim.Create(new GameSetup{Seed=seed,Southern=true,Biome=Biome.TropicalForest,Size=WorldMap.StandardSize,StartSeason=SeasonId.Dry});
        if(!south.Map.CatDen.HasValue)continue;
        c.StartGame(south.Setup,south);var den=south.Map.CatDen.Value;
        south.Map.Reveal(den,12);c.FocusPos=south.Map.ToWorld(den);c.Dist=25;c.Pitch=30;c.Yaw=15;
        yield return null; yield return Capture("wildCat");Debug.Log("CAT_SEED "+seed);break;
    }
    foreach(var region in new[]{Biome.MixedForest,Biome.Savanna,Biome.ConiferForest,Biome.Tundra,Biome.TropicalForest}){
        var profile=ClimateProfile.Get(region);
        var trial=GameSim.Create(new GameSetup{Seed=region==Biome.Savanna?28:27,Biome=region,StartSeason=profile.Cycle[0].Season});
        c.StartGame(trial.Setup,trial);
        int count=System.Array.FindAll(trial.Map.Belt,b=>b==region).Length;
        if(count==0||!trial.Map.WaterKnown)Debug.LogError("REGION_FAIL "+region);
        Debug.Log("REGION "+region+" cells "+count+" start "+trial.Map.Belt[trial.Map.Cell(trial.Map.Start)]);
        c.Dist=105;c.Pitch=46;c.Yaw=15;
        yield return null;yield return Capture("region"+region);
        hud.ToggleAtlas();hud.layer=2;yield return null;yield return Capture("atlas"+region);hud.ToggleAtlas();
    }
    var flood=GameSim.Create(new GameSetup{Seed=14,Biome=Biome.BirchForest,StartSeason=SeasonId.Spring});
    c.StartGame(flood.Setup,flood);
    c.BeginTool(Tool.Zone);c.NearCamp();c.ConfirmZone();flood.ToggleFish();
    hud.layer=1;hud.ToggleAtlas();yield return null;yield return Capture("waterBefore");hud.ToggleAtlas();
    flood.Advance(5*5760);
    if(flood.Map.FloodStage!=2)Debug.LogError("FLOOD_FAIL day "+flood.Cal.DayNumber);
    hud.ToggleAtlas();yield return null;yield return Capture("waterPeak");hud.ToggleAtlas();
    c.Dist=215;c.Pitch=54;
    yield return new WaitForSeconds(.65f);yield return Capture("floodCamp");
    flood.Advance(7*5760);
    if(flood.Map.FloodStage!=0 || flood.Cal.DayNumber!=8)Debug.LogError("DRAIN_FAIL");
    hud.ToggleAtlas();yield return null;yield return Capture("waterAfter");hud.ToggleAtlas();
    Debug.Log("CAMP_TEST "+c.Sim.Settlers.Count+" "+c.Sim.Cal.Minutes);
    Application.Quit();
  }
 }
}
