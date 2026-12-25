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
        if(paused || FPSController.InputBlocked || moved>1.8f || !body.isGrounded)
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
