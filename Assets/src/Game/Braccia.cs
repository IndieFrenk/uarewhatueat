using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Cosa fanno le mani. Fronte, Viso e Grembiule si vedono solo nello specchio.</summary>
public enum Gesto { Tocca, Prendi, Posa, Lancia, Porta, Tasto, Cassetto, Soldi, Riponi, Resto, Prezzatrice, Scrivi, Saluta, TV, Caffe, Specchio, Fronte, Viso, Grembiule, Accarezza, Mescola, Impasta }

/// <summary>
/// Le braccia in prima persona (figlie della camera, fuori campo a riposo) e il corpo del protagonista, che ripete gli stessi gesti.
/// I bersagli sono in coordinate camera: Braccia.Fai(Gesto.Prendi, puntoNelMondo). L'azione di gioco non aspetta mai.
/// </summary>
[DefaultExecutionOrder(200)]
public sealed class Braccia : MonoBehaviour
{
    // layer di ProjectSettings/TagManager: il corpo si vede solo negli specchi, le braccia solo dalla camera principale
    internal const int LayerCorpo=9, LayerPrimaPersona=10;

    static Gesto gesto;
    static Vector3? punto;
    static float inizio=-10, durata=.3f;
    static readonly Transform[] tenute=new Transform[2];
    static readonly Vector3[] scarti=new Vector3[2];

    /// <summary>Vero durante il primo piano allo specchio: davanti alla camera niente mani.</summary>
    internal static bool Nascoste;

    // il gesto continuo (tasto tenuto): la mano va sul punto, ci resta lavorando e torna quando si lascia
    static Gesto continuo;
    static System.Func<Vector3> dovecontinuo;
    static bool tiene;
    float pesoTiene;
    Vector3 centro;

    Camera cam;
    Corpo corpo;
    PlayerInteraction mani;
    Transform radice;
    readonly Arto[] arti=new Arto[2];
    readonly float[] peso=new float[2];
    readonly Vector3[] tenuta=new Vector3[2];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        Nascoste=false; inizio=-10; tiene=false; dovecontinuo=null; tenute[0]=tenute[1]=null;
        new GameObject(nameof(Braccia)).AddComponent<Braccia>();
    };

    /// <summary>Un gesto verso un punto del mondo (senza punto: davanti a sé).</summary>
    public static void Fai(Gesto g,Vector3? dove=null)
    {
        // richiamato mentre è ancora in corso: si aggiorna il punto, il movimento non riparte da capo
        if(g!=gesto || Time.unscaledTime-inizio>=durata) inizio=Time.unscaledTime;
        gesto=g;
        // tenuto rispetto alla camera: una porta sposta subito il giocatore e il punto nel mondo resterebbe indietro
        var occhi=Camera.main;
        punto=dove.HasValue && occhi ? occhi.transform.InverseTransformPoint(dove.Value) : null;
        durata=g switch {
            Gesto.Tasto=>.25f, Gesto.Lancia or Gesto.Soldi or Gesto.Riponi or Gesto.Prezzatrice=>.3f,
            Gesto.Tocca or Gesto.Prendi or Gesto.Posa=>.38f,
            Gesto.Fronte or Gesto.Viso or Gesto.Grembiule=>1.1f, _=>.5f };
    }

    /// <summary>Gesto continuo sul punto del mondo "dove" (letto a ogni fotogramma), finché non si chiama Lascia.</summary>
    public static void Tieni(Gesto g,System.Func<Vector3> dove)
    {
        continuo=g; dovecontinuo=dove; tiene=true;
    }

    public static void Lascia() { tiene=false; dovecontinuo=null; }

    /// <summary>La mano (0 sinistra, 1 destra) regge l'oggetto finché resta attivo.</summary>
    internal static void Reggi(int lato,Transform cosa,Vector3 scarto)
    {
        tenute[lato]=cosa; scarti[lato]=scarto;
    }

    [ContextMenu("Prova tutti i gesti")]
    void Prova() => StartCoroutine(Giro());
    IEnumerator Giro()
    {
        foreach(Gesto g in System.Enum.GetValues(typeof(Gesto)))
        {
            Debug.Log("Gesto: "+g);
            Fai(g,cam.transform.TransformPoint(.1f,-.1f,.6f));
            yield return new WaitForSecondsRealtime(1.5f);
        }
    }

    bool Pronte()
    {
        if(corpo!=null && cam) return true;
        var player=WorldAnchors.Player;
        cam=Camera.main;
        if(!player || !cam) return false;
        mani=player.GetComponent<PlayerInteraction>();
        cam.cullingMask=cam.cullingMask & ~(1<<LayerCorpo) | (1<<LayerPrimaPersona);
        corpo=new Corpo(player,cam);
        radice=VillageFigure.Joint(cam.transform,"Braccia",0,0,0);
        for(int i=0;i<2;i++) arti[i]=new Arto(radice,i*2-1,Corpo.Maglia,Corpo.Pelle);
        foreach(var t in radice.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=LayerPrimaPersona;
        foreach(var r in radice.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode=ShadowCastingMode.Off;
        return true;
    }

    static float Liscio(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

    // il punto toccato portato alla lunghezza del braccio e dentro l'inquadratura, senza entrare nei muri
    Vector3 Portata(int s)
    {
        var p=punto ?? new Vector3(.12f*s,-.08f,.5f);
        p=p.normalized*Mathf.Min(p.magnitude,.55f);
        float z=Mathf.Clamp(p.z,.34f,.5f);
        // sotto e di fianco al mirino, mai fuori dal bordo (le maniglie stanno in basso: la mano si vedeva solo così)
        p=new Vector3(s*Mathf.Clamp(s*p.x/z,.16f,.6f)*z, Mathf.Clamp(p.y/z,-.4f,-.17f)*z, z);
        var mondo=cam.transform.TransformPoint(p)-cam.transform.position;
        if(Physics.Raycast(cam.transform.position,mondo,out var muro,mondo.magnitude+.1f,~0,QueryTriggerInteraction.Ignore))
            p*=Mathf.Clamp((muro.distance-.07f)/mondo.magnitude,.5f,1);
        return p;
    }

    // il lavoro della mano s durante un gesto continuo, in coordinate camera
    Vector3 Lavoro(int s)
    {
        float t=Time.unscaledTime, x=0, y=0, z=0;
        switch(continuo)
        {
            case Gesto.Accarezza: x=.015f*Mathf.Sin(t*2.6f); y=.012f*Mathf.Cos(t*5.2f); z=.055f*Mathf.Sin(t*2.6f); break;
            case Gesto.Scrivi: x=.018f*Mathf.Sin(t*9)+.025f*Mathf.Sin(t*.9f); y=.004f*Mathf.Sin(t*23); z=.008f*Mathf.Sin(t*13); break;
            case Gesto.Mescola: x=.06f*Mathf.Cos(t*4.5f); z=.045f*Mathf.Sin(t*4.5f); break;
            case Gesto.Impasta: float f=t*3.4f+s*1.2f; x=.08f*s; y=-.04f*Mathf.Max(0,Mathf.Sin(f)); z=.045f*Mathf.Cos(f); break;
            default: x=.025f*Mathf.Sin(t*3.1f); y=.012f*Mathf.Sin(t*4.7f); z=.02f*Mathf.Cos(t*2.3f); break;
        }
        // portata: se il punto è lontano la mano si ferma a gomito ancora piegato
        var spalla=new Vector3(.24f*s,-.32f,-.04f);
        var p=centro+new Vector3(x,y,z);
        p.z=Mathf.Max(p.z,.28f);
        return spalla+Vector3.ClampMagnitude(p-spalla,.54f);
    }

    // dove va la mano s (-1/1) al momento u (0-1) del gesto, in coordinate camera
    Vector3 Bersaglio(int s,float u)
    {
        float colpo=Mathf.Sin(u*Mathf.PI), t=Time.unscaledTime;
        var fianco=new Vector3(.24f*s,-.24f,.42f);
        switch(gesto)
        {
            case Gesto.Prendi: case Gesto.Soldi: return Vector3.Lerp(Portata(s),fianco,Liscio(.45f,1,u));
            case Gesto.Posa: return Vector3.Lerp(fianco,Portata(s),Liscio(0,.5f,u));
            case Gesto.Porta: case Gesto.Cassetto: return Vector3.Lerp(Portata(s),new Vector3(.2f*s,-.2f,.32f),Liscio(.5f,1,u));
            case Gesto.Lancia: return Vector3.Lerp(new Vector3(.24f*s,-.1f,.28f),new Vector3(.14f*s,-.08f,.58f),Liscio(.15f,.55f,u));
            case Gesto.Tasto: case Gesto.TV: return Portata(s)+Vector3.down*(.025f*Mathf.Abs(Mathf.Sin(u*Mathf.PI*2)));
            case Gesto.Resto: return new Vector3(.06f*s,-.12f,.56f);
            case Gesto.Scrivi: return new Vector3(.08f+.02f*Mathf.Sin(t*25),-.13f+.008f*Mathf.Sin(t*40),.44f);
            case Gesto.Saluta: return new Vector3(.2f*s+.05f*Mathf.Sin(t*19),-.03f,.44f);
            case Gesto.Caffe: return Vector3.Lerp(new Vector3(.18f*s,-.24f,.4f),new Vector3(.05f*s,-.06f,.25f),colpo);
            case Gesto.Prezzatrice: return tenuta[s<0?0:1]+Vector3.forward*(.035f*colpo);
            // davanti al viso, per lo specchio
            case Gesto.Fronte: return new Vector3(.06f*s+.015f*Mathf.Sin(t*11),.085f,.07f);
            case Gesto.Viso: return new Vector3(.035f*s,Mathf.Lerp(.02f,-.14f,Liscio(.2f,.8f,u)),.07f);
            case Gesto.Grembiule: return new Vector3(.11f*s,-.56f-.07f*Mathf.Sin(t*13),.12f);
            default: return Portata(s)+Vector3.forward*(.03f*colpo);
        }
    }

    void LateUpdate()
    {
        if(!Pronte()) return;
        corpo.Anima(Time.unscaledDeltaTime);
        var oggetto=mani ? mani.GetHeldItem() : null;
        float dt=Time.unscaledDeltaTime, u=(Time.unscaledTime-inizio)/durata;
        bool attivo=u<1;
        // il lato del gesto: sinistra solo se il bersaglio sta chiaramente a sinistra o è la prezzatrice
        if(tiene && dovecontinuo!=null)
        {
            var qui=cam.transform.InverseTransformPoint(dovecontinuo());
            centro=pesoTiene<=0 ? qui : Vector3.Lerp(centro,qui,1-Mathf.Exp(-12*dt));
        }
        pesoTiene=Mathf.MoveTowards(pesoTiene,tiene?1:0,dt*3);
        float wt=Mathf.SmoothStep(0,1,pesoTiene);
        int latoTiene=centro.x<-.12f ? 0 : 1;
        float x=punto?.x ?? 0;
        int lato=gesto==Gesto.Prezzatrice || x<-.12f ? 0 : 1;
        bool viso=gesto==Gesto.Fronte || gesto==Gesto.Viso || gesto==Gesto.Grembiule;

        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            // cosa regge: l'oggetto preso (destra), oppure prezzatrice e lire
            Transform cosa=tenute[i] && tenute[i].gameObject.activeInHierarchy ? tenute[i] : null;
            var scarto=scarti[i];
            if(i==1 && oggetto)
            {
                cosa=oggetto.transform;
                var box=oggetto.GetComponent<BoxCollider>();
                scarto=new Vector3(0,box ? -box.size.y*.5f*oggetto.transform.lossyScale.y-.02f : -.08f,0);
            }
            var riposo=new Vector3(.3f*s,-.75f,.15f);
            if(cosa) tenuta[i]=cam.transform.InverseTransformPoint(cosa.position)+scarto;
            peso[i]=Mathf.MoveTowards(peso[i],cosa?1:0,dt*5);

            bool usa=attivo && (lato==i || gesto==Gesto.Grembiule);
            float w=usa ? Mathf.Min(Liscio(0,.35f,u),Liscio(0,.4f,1-u)) : 0;
            var meta=Vector3.Lerp(riposo,tenuta[i],Mathf.SmoothStep(0,1,peso[i]));
            if(usa) meta=Vector3.Lerp(meta,Bersaglio(s,u),w);
            float totale=Mathf.Max(w,peso[i]);
            float presa=usa && (gesto==Gesto.Tocca || gesto==Gesto.Tasto || gesto==Gesto.TV || gesto==Gesto.Saluta || gesto==Gesto.Specchio || viso) ? .1f : .75f;
            bool lavora=wt>0 && (continuo==Gesto.Impasta || latoTiene==i);
            if(lavora)
            {
                meta=Vector3.Lerp(meta,Lavoro(s),wt);
                totale=Mathf.Max(totale,wt);
                presa=continuo==Gesto.Accarezza ? .1f : continuo==Gesto.Impasta ? .35f : .8f;
            }
            else if(cosa && cosa.TryGetComponent<BoxCollider>(out var presaSu)) // le dita si chiudono quanto serve all'oggetto
            {
                var lati=Vector3.Scale(presaSu.size,cosa.lossyScale);
                presa=Mathf.Lerp(.95f,.35f,Mathf.InverseLerp(.03f,.2f,Mathf.Min(lati.x,lati.z)));
            }
            var gestoMano=lavora ? continuo : gesto;

            bool vedi=totale>.01f && !Nascoste && !(usa && viso) && GlobalConfig.Instance.bracciaAttive;
            arti[i].radice.gameObject.SetActive(vedi);
            var guida=!usa && !cosa && !lavora ? Mezzo.Guida : null; // alla guida le mani stanno sul manubrio
            if(guida) { meta=cam.transform.InverseTransformPoint(guida.Impugnatura(s)); vedi=GlobalConfig.Instance.bracciaAttive; arti[i].radice.gameObject.SetActive(vedi); presa=1; }
            var palmo=usa && gesto==Gesto.Saluta ? Vector3.forward : usa && viso ? Vector3.back : Vector3.down;
            if(vedi)
            {
                // alla guida le spalle stanno col busto sul mezzo: ci si può guardare intorno senza staccare le mani
                var spalla=guida ? guida.Spalla(s) : cam.transform.TransformPoint(.24f*s,-.32f,-.04f);
                var mondo=cam.transform.TransformPoint(meta);
                var polso=mondo-(mondo-spalla).normalized*.085f;
                var polo=guida ? guida.transform.TransformDirection(s,-1,-.3f) : cam.transform.TransformDirection(s,-1,-.3f);
                arti[i].Posa(spalla,polso,polo,cam.transform.TransformDirection(palmo),presa);
                if(guida && s>0) arti[i].Gira(guida.Gas); // il polso destro gira la manopola
                arti[i].Attrezzo(gestoMano,usa || lavora);
            }
            corpo.Braccio(i,cam.transform.TransformPoint(meta),totale,cam.transform.TransformDirection(palmo),presa,gestoMano,usa || lavora);
        }
    }
}
