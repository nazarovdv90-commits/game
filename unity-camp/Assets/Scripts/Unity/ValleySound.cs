using UnityEngine;
namespace DalnyRubezh {
 public class ValleySound:MonoBehaviour {
    public static bool Quiet;
    public static float Wind=1,Birds=1,Music=.72f;
    AudioSource wind,birds,melody;
    GameController game;
    readonly AudioClip[] playlist=new AudioClip[4];
    int nextTrack;
    void PlayNext(){
        melody.clip=playlist[nextTrack];
        nextTrack=(nextTrack+1)%playlist.Length;
        melody.Play();
    }
    AudioSource Source(string id,float[] samples){
        var clip=AudioClip.Create(id,samples.Length,1,24000,false);clip.SetData(samples,0);
        var a=gameObject.AddComponent<AudioSource>();a.clip=clip;a.loop=true;a.volume=0;a.Play();return a;
    }
    void Start(){
        game=GetComponent<GameController>();
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        melody=gameObject.AddComponent<AudioSource>();
        melody.playOnAwake=false;
        melody.volume=0;
        for(int i=0;i<playlist.Length;i++)
            playlist[i]=Resources.Load<AudioClip>("Menu0"+(i+1));
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-menuMusicTest")>=0){
            melody.mute=true;
            Application.runInBackground=true;
            StartCoroutine(CheckPlaylist());
        }
        var random=new System.Random(987);
        var sound=new float[24000*18];
        float low=0,bass=0;
        for(int i=0;i<sound.Length;i++){
            float t=i/24000f;
            low+=.085f*((float)random.NextDouble()*2-1-low);
            bass+=.012f*(low-bass);
            float fade=Mathf.Min(1,Mathf.Min(t,18-t)*2);
            sound[i]=(low-bass)*(.32f+.17f*Mathf.Sin(.71f*t)+.06f*Mathf.Sin(2.6f*t))*fade;
        }
        wind=Source("Ветер",sound);
        sound=new float[24000*31];
        for(int j=0;j<6;j++){
            int at=24000*(j*5+1)+random.Next(24000);
            for(int k=0;k<3;k++){
                float phase=0;
                for(int i=0;i<3600;i++){
                    float t=i/3600f;
                    phase+=6.283185f*(1750+290*k+330*Mathf.Sin(t*4)+100*j)/24000;
                    sound[at+k*4900+i]=.085f*Mathf.Sin(phase)*Mathf.Sin(t*Mathf.PI);
                }
            }
        }
        birds=Source("Птицы",sound);
    }
    System.Collections.IEnumerator CheckPlaylist(){
        foreach(int n in new[]{1,2,3,4,1}){
            float deadline=Time.realtimeSinceStartup+5;
            while(Time.realtimeSinceStartup<deadline && (!melody.isPlaying || melody.clip.name!="Menu0"+n || melody.time<.12f))
                yield return null;
            if(!melody.isPlaying || melody.clip.name!="Menu0"+n || melody.time<.12f || melody.clip.length<150){
                Debug.LogError("PLAYLIST FAIL "+n);Application.Quit(1);yield break;
            }
            Debug.Log("PLAYLIST "+melody.clip.name+" "+melody.clip.length);
            melody.time=melody.clip.length-.5f;
        }
        Debug.Log("PLAYLIST OK");
        Application.Quit();
    }
    void Update(){
        var g=game.Sim;
        float fade=Time.unscaledDeltaTime*.46f;
        if(g==null && !melody.isPlaying && !AudioListener.pause)PlayNext();
        melody.volume=Mathf.MoveTowards(melody.volume,Quiet||g!=null?0:Music,Quiet?1:fade);
        if(g!=null && melody.volume==0 && melody.isPlaying)melody.Stop();
        wind.volume=Mathf.MoveTowards(wind.volume,Quiet||g==null?0:Wind*(g.Weather!=Weather.Clear?.45f:.19f),Quiet?1:fade);
        birds.volume=Quiet||g==null||g.Cal.IsNight||g.Weather!=Weather.Clear?0:.19f*Birds;
    }
 }
}
