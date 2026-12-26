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
        Suono.Instrada(source, loop || name=="Campana" ? Canale.Ambiente : Canale.Effetti).ignoreListenerPause = loop;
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
        if(!current || !current.bell) return;
        if(Suono.Ha("porte/bottega_campanello")) Suono.Fai("porte/bottega_campanello", current.bell.transform.position);
        else if(!current.bell.isPlaying) current.bell.Play();
    }

    AudioSource church;

    /// <summary>Tre rintocchi dal campanile (suono sintetizzato: niente file).</summary>
    internal static void ChurchBell(Vector3 from)
    {
        if(!current) return;
        if(Suono.Ha("paese/campana_ora")) { Suono.Fai("paese/campana_ora", from, 1, 320); return; }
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

    // il terreno sotto i piedi: stanza, neve che si vede posata, sentiero, strada
    static Understory strade; // le vie salvate nella scena cotta

    /// <summary>Il suono del passo in quel punto ("passi/..."): per il giocatore, i paesani e Giulia.</summary>
    public static string Passo(Vector3 pos) => "passi/" + Terreno(pos);

    static string Terreno(Vector3 pos)
    {
        var luogo=GameFlow.LuogoDi(pos);
        // quello che c'è sotto, per nome: il bagno piastrellato dentro casa, marciapiedi e piazzale della chiesa fuori
        string sotto="";
        if(Physics.Raycast(pos+Vector3.up*.2f,Vector3.down,out var h,2,~0,QueryTriggerInteraction.Ignore))
        {
            var r=h.collider.GetComponent<Renderer>();
            sotto=(h.collider.name+" "+(r && r.sharedMaterial ? r.sharedMaterial.name : "")).ToLowerInvariant();
        }
        if(sotto.Contains("piastrell") || sotto.Contains("bagno")) return "piastrelle";
        if(luogo==Luogo.Casa || luogo==Luogo.Bar) return "legno";
        if(luogo==Luogo.Chiesa || luogo==Luogo.ExCinema) return "pietra";
        if(pos.x>3000 || pos.x>0 && pos.x<WorldBuilder.ShopW && pos.z>0 && pos.z<WorldBuilder.ShopD) return "piastrelle";
        if(NataleInPaese.SullaNeve(pos.x,pos.z)) return "neve";
        if(Sentiero.Near(new Vector2(pos.x,pos.z),1.3f)) return "ghiaia";
        if(sotto.Contains("marciapied") || sotto.Contains("piazzale_chiesa")) return "selciato";
        if(pos.x>9.8f && pos.x<46.2f && pos.z>-15.3f && pos.z<-8.8f) return "asfalto"; // piazzale del bar (canolo_nuova.json)
        if(!strade) strade=FindAnyObjectByType<Understory>();
        // il raggio salvato è mezza carreggiata più 2 m di banchina
        if(strade && strade.SuVia(pos.x,pos.z,2)) return "asfalto";
        return strade && strade.SuVia(pos.x,pos.z) ? "selciato" : "terra";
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
        wind.volume=Mathf.MoveTowards(wind.volume,Suono.Ha("meteo/vento_giorno")?0:mix*(inside?.085f:.58f),rate); // con i file nuovi ci pensa Ambienti
        room.volume=Mathf.MoveTowards(room.volume,Suono.Ha("ambiente/bottega")?0:mix*(shop?.68f:house?.48f:0),rate);
        if(paused || FPSController.InputBlocked || Mezzo.Guidato || moved>1.8f || !body.isGrounded)
        {
            distance=0;
            return;
        }
        distance+=moved;
        bool corre=moved>1.9f*Time.deltaTime; // si cammina a 1,5 m/s, si corre a 2,4
        float falcata=corre?.82f:.74f;
        if(distance<falcata) return;
        distance%=falcata;
        string terreno=Passo(pos);
        if(Suono.Ha(terreno)) Suono.Fai(terreno,null,(corre?1:.65f)*(inside?.82f:1));
        else
        {
            feet.pitch=(inside?1.06f:.92f)+.04f*Mathf.Sin(step*2.39f);
            feet.PlayOneShot((step++&1)==0?left:right,inside?.48f:.58f);
        }
    }
}
