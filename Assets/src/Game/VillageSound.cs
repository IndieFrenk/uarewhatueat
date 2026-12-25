using UnityEngine;

// I suoni non consumano numeri casuali della simulazione.
public sealed class VillageSound : MonoBehaviour
{
    AudioSource wind, room, feet, bell;
    AudioClip left,right;
    CharacterController body;
    Vector3 previous;
    float distance;
    int step;
    bool paused;
    static VillageSound current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject("Suoni del paese").AddComponent<VillageSound>();

    AudioSource Source(string name,string clip=null,bool loop=false)
    {
        var go=new GameObject(name);
        go.transform.SetParent(transform,false);
        var source=go.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.loop=loop;
        if(clip!=null) source.clip=Resources.Load<AudioClip>("CanoloAudio/"+clip);
        if(loop)
        {
            source.volume=0;
            source.Play();
        }
        return source;
    }

    void Start()
    {
        current=this;
        previous=WorldAnchors.Player.position;
        body=WorldAnchors.Player.GetComponent<CharacterController>();
        wind=Source("Vento","village",true);
        room=Source("Interni","room",true);
        feet=Source("Passi");
        bell=Source("Campanello","bell");
        bell.spatialBlend=1;
        bell.minDistance=2;
        bell.maxDistance=14;
        bell.rolloffMode=AudioRolloffMode.Linear;
        bell.volume=.64f;
        bell.transform.position=WorldAnchors.ShopSpawn.position+Vector3.up*1.8f;
        left=Resources.Load<AudioClip>("CanoloAudio/left");
        right=Resources.Load<AudioClip>("CanoloAudio/right");
    }

    internal static void ShopBell()
    {
        if(current && current.bell && !current.bell.isPlaying) current.bell.Play();
    }

    AudioSource church;

    /// <summary>Tre rintocchi dal campanile (suono sintetizzato: niente file).</summary>
    internal static void ChurchBell(Vector3 from)
    {
        if(!current) return;
        if(!current.church)
        {
            var source=current.church=current.Source("Campana");
            source.spatialBlend=1;
            source.minDistance=30;
            source.maxDistance=320;
            source.rolloffMode=AudioRolloffMode.Linear;
            const int rate=22050;
            var data=new float[rate*8];
            float[] partial={ 196,392,466,588,784 }, weight={ .35f,.3f,.16f,.11f,.08f };
            for(int strike=0;strike<3;strike++)
                for(int i=strike*rate*2;i<data.Length;i++)
                {
                    float t=(i-strike*rate*2)/(float)rate, ring=0;
                    for(int p=0;p<partial.Length;p++) ring+=weight[p]*Mathf.Sin(2*Mathf.PI*partial[p]*t)*Mathf.Exp(-t*(.8f+.35f*p));
                    data[i]+=ring*.45f*Mathf.Min(1,t*200);
                }
            var clip=AudioClip.Create("campana",data.Length,1,rate,false);
            clip.SetData(data,0);
            source.clip=clip;
        }
        current.church.transform.position=from;
        current.church.Play();
    }

    void LateUpdate()
    {
        if(!body) return;
        var pos=body.transform.position;
        float moved=Vector3.ProjectOnPlane(pos-previous,Vector3.up).magnitude;
        previous=pos;
        if(paused!=(Time.timeScale==0))
        {
            paused=!paused;
            if(paused) { feet.Pause(); bell.Pause(); }
            else { feet.UnPause(); bell.UnPause(); }
        }
        bool house=(pos-WorldAnchors.HomeSpawn.position).sqrMagnitude<576;
        bool shop=pos.x>0 && pos.x<6 && pos.z>0 && pos.z<11.5f;
        bool inside=shop || house;
        float mix=paused?.27f:1;
        float rate=Time.unscaledDeltaTime*.55f;
        wind.volume=Mathf.MoveTowards(wind.volume,mix*(inside?.085f:.58f),rate);
        room.volume=Mathf.MoveTowards(room.volume,mix*(shop?.68f:house?.48f:0),rate);
        if(paused || FPSController.InputBlocked || Mezzo.Guidato || moved>1.8f || !body.isGrounded)
        {
            distance=0;
            return;
        }
        distance+=moved;
        if(distance<.84f) return;
        distance%=.84f;
        feet.pitch=(inside?1.06f:.92f)+.04f*Mathf.Sin(step*2.39f);
        feet.PlayOneShot((step++&1)==0?left:right,inside?.48f:.58f);
    }
}
