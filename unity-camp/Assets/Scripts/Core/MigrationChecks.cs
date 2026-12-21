#if UNITY_EDITOR
using UnityEngine;
using System.Linq;
using System.IO;
namespace DalnyRubezh
{
    public partial class GameSim
    {
        public static void CheckHerds(){
            void Check(bool ok,string msg){if(!ok)throw new System.Exception("HERD_FAIL "+msg);}
            int moved=0,steps=0,returns=0;
            var kinds=new System.Collections.Generic.HashSet<Species>();
            foreach(var region in WorldMap.Regions){
                var g=Create(new GameSetup{Seed=14,Biome=region,StartSeason=ClimateProfile.Get(region).Cycle[0].Season});
                foreach(var h in g.Map.Herds){
                    var origin=h.Center;
                    h.Confirmed=true;
                    g.Tasks.Add(new WorkTask{Kind=TaskKind.Hunt,Herd=h});
                    Check(!g.StartMigration(h),"active hunt");
                    g.Tasks.Clear();
                    if(g.StartMigration(h)){
                        Check(h.Species!=Species.Hare,"hare");
                        moved++;kinds.Add(h.Species);
                        Check(g.CreateHunt(h,out string error)==null && error!=null,"moving hunt");
                        for(int k=0;k<1200 && h.Migrating;k++){
                            Vector2 prev=h.Center;
                            h.Walk(1);steps++;
                            Check(Vector2.Distance(prev,h.Center)<.36f,"jump");
                            for(int j=0;j<h.Count;j++){
                                var p=h.Track(j);Check(g.Map.Passable((int)p.x,(int)p.y),"crossing");
                            }
                        }
                        Check(!h.Migrating && g.Map.Habitat(h.Species,g.Map.Cell(h.Center)),"destination");
                        if(g.StartMigration(h)){
                            h.Walk(1500);Check(h.Center==origin,"return");returns++;
                        }
                    }
                    h.Count=0;h.Recover();Check(h.Count==0,"empty");
                    h.Count=1;h.Recover();Check(h.Count>1 && h.Count<=h.Capacity,"recovery");
                    h.Count=h.Capacity;h.Recover();Check(h.Count==h.Capacity,"limit");
                }
            }
            Check(kinds.Count==3 && returns>0,"species");
            var sim=Create(new GameSetup{Seed=14,Biome=Biome.Steppe});
            bool started=false;
            for(int i=0;i<120;i++){
                sim.Advance(sim.Book.ticks+100);
                if(sim.Map.Herds.Any(h=>h.Migrating)){started=true;break;}
            }
            Check(started,"calendar");
            var save=Path.Combine(Application.temporaryCachePath,"herd-v8-test.json");
            sim.Book.Write(save);
            var replay=Chronicle.Read(save);
            for(int i=0;i<3;i++){
                foreach(var h in sim.Map.Herds){
                    var other=replay.Map.Herds[h.Id];
                    Check(h.Center==other.Center && h.Confirmed==other.Confirmed && h.Track(2)==other.Track(2) && h.Migrating==other.Migrating,"replay");
                }
                sim.Advance(sim.Book.ticks+2000);replay.Advance(replay.Book.ticks+2000);
            }
            var legacy=Create(new GameSetup{Seed=14,Biome=Biome.Steppe,WorldVersion=7});
            var original=legacy.Map.Herds.Select(h=>h.Center).ToArray();
            legacy.Advance(14000);
            Check(original.SequenceEqual(legacy.Map.Herds.Select(h=>h.Center)),"legacy");
            Debug.Log("HERDS_OK moves "+moved+" returns "+returns+" species "+kinds.Count+" steps "+steps+" replay "+sim.Book.ticks);
        }
    }
}
#endif
