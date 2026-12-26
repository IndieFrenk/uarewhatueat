using UnityEngine;
using System.Collections.Generic;
using N = System.Numerics;

// Sagome a sezioni ellittiche. I giunti sono locali e non spostano il collider di interazione.
public sealed class VillageFigure : MonoBehaviour
{
    static readonly Dictionary<int,Mesh> forms = new Dictionary<int,Mesh>();
    static Mesh Form(int taper,int n)
    {
        int chiave=taper*100+n;
        if(forms.TryGetValue(chiave,out var cached) && cached) return cached;
        Tessuto.Forma(taper,n,out var v,out var tri);
        var mesh=new Mesh { name="Sagoma "+taper };
        mesh.SetVertices(System.Array.ConvertAll(v,U)); mesh.SetTriangles(tri,0); mesh.RecalculateNormals();
        forms[chiave]=mesh;
        return mesh;
    }

    static Vector3 U(N.Vector3 v)=>new Vector3(v.X,v.Y,v.Z);

    internal static Transform Joint(Transform parent,string label,float x,float y,float z)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false); t.localPosition=new Vector3(x,y,z);
        return t;
    }

    internal static Transform Part(Transform parent,string label,int rgb,float x,float y,float z,float w,float h,float d,int taper=0)
    {
        var t=Joint(parent,label,x,y,z);
        t.localScale=new Vector3(w,h,d);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=Form(taper,Sagoma.Lati(w,h,d));
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=WorldBuilder.Mat(BottegaUI.C(rgb));
        return t;
    }

    // Appende i pezzi di Sagoma e le maglie di Tessuto ai giunti che il chiamante ha preparato (gli altri si saltano).
    // Ci vogliono almeno "figura", "bacino", "busto" e "testa".
    internal static Vestito Vesti(Dictionary<string,Transform> giunti,string id,bool child)
    {
        Tessuto.Cuci(id,child,out var soli,out var maglie);
        foreach(var p in soli)
        {
            if(!giunti.TryGetValue(p.Giunto,out var padre)) continue;
            var t=Part(padre,p.Nome,p.Colore,p.X,p.Y,p.Z,p.W,p.H,p.D,p.Rastremazione);
            if(p.Rx!=0 || p.Ry!=0 || p.Rz!=0) t.localRotation=Quaternion.Euler(p.Rx,p.Ry,p.Rz);
        }
        return new Vestito(giunti,Aspetto.Per(id,child),maglie);
    }

    /// <summary>Le maglie di una persona: quelle morbide seguono i giunti, la bocca segue l'espressione.</summary>
    internal sealed class Vestito
    {
        static readonly Dictionary<Maglia,Mesh> unite=new Dictionary<Maglia,Mesh>();
        static readonly string[] nomiGiunti={"bacino","busto","testa","braccio0","braccio1","gomito0","gomito1","polso0","polso1",
            "anca0","anca1","ginocchio0","ginocchio1","caviglia0","caviglia1"};

        readonly Aspetto a;
        readonly Transform figura;
        readonly Transform[] ossa=new Transform[Tessuto.Giunti];
        readonly N.Vector3[] riposo,pos=new N.Vector3[Tessuto.Giunti];
        readonly N.Quaternion[] rot=new N.Quaternion[Tessuto.Giunti];
        sealed class Morbida { public Maglia m; public Mesh mesh; public Vector3[] v,n; public N.Vector3[] piegati,normali; }
        readonly List<Morbida> morbide=new List<Morbida>();
        readonly Mesh[] bocca=new Mesh[3];
        readonly GameObject[] dentroBocca=new GameObject[2];
        Renderer spia;
        bool posato;
        float detto=float.NaN,aperto;

        internal Vestito(Dictionary<string,Transform> giunti,Aspetto aspetto,List<Maglia> maglie)
        {
            a=aspetto; riposo=Tessuto.Riposo(a); figura=giunti["figura"];
            for(int i=0;i<ossa.Length;i++) giunti.TryGetValue(nomiGiunti[i],out ossa[i]);
            foreach(var m in maglie)
            {
                if(!giunti.TryGetValue(m.Giunto,out var padre)) continue;
                if(m.Zona==Zona.Braccio && !ossa[Tessuto.Spalla]) continue; // il protagonista ha le braccia di Arto
                var t=Joint(padre,m.Nome,m.Centro.X,m.Centro.Y,m.Centro.Z);
                t.localScale=U(m.Misura);
                Mesh mesh;
                if(m.Zona==Zona.Rigida)
                {
                    if(!unite.TryGetValue(m,out mesh) || !mesh) unite[m]=mesh=Nuova(m);
                }
                else
                {
                    mesh=Nuova(m); mesh.MarkDynamic();
                    // limiti larghi e fissi: non si ricalcolano a ogni posa
                    var scala=U(m.Misura);
                    mesh.bounds=new Bounds(Div(new Vector3(0,.9f,0)-U(m.Centro),scala),Div(new Vector3(1.8f,2.3f,1.8f),scala));
                    morbide.Add(new Morbida{m=m,mesh=mesh,v=new Vector3[m.V.Length],n=new Vector3[m.V.Length],piegati=new N.Vector3[m.V.Length],normali=new N.Vector3[m.V.Length]});
                }
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=WorldBuilder.Mat(BottegaUI.C(m.Colore));
                if(m.Nome=="Cardigan") spia=r;
            }
            var testa=giunti["testa"];
            for(int i=0;i<3;i++)
            {
                var t=Joint(testa,i==0?"Labbra":i==1?"Bocca":"Denti",0,0,0);
                var mesh=bocca[i]=new Mesh { name=t.name };
                mesh.MarkDynamic();
                mesh.vertices=new Vector3[i==0?Tessuto.BoccaVertici:Tessuto.BoccaScuro];
                mesh.triangles=Tessuto.Nastro(i==0?2:1);
                mesh.bounds=new Bounds(new Vector3(0,.06f,.11f),Vector3.one*.14f);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=WorldBuilder.Mat(BottegaUI.C(i==0?a.Labbra:i==1?0x1a0b0a:0xe6dccb));
                if(i>0) dentroBocca[i-1]=t.gameObject;
            }
            Bocca(0,0);
        }

        static Vector3 Div(Vector3 v,Vector3 s)=>new Vector3(v.x/s.x,v.y/s.y,v.z/s.z);

        static Mesh Nuova(Maglia m)
        {
            var mesh=new Mesh { name=m.Nome };
            var v=new Vector3[m.V.Length];
            var n=new Vector3[m.V.Length];
            for(int i=0;i<v.Length;i++) { v[i]=Div(U(m.V[i]-m.Centro),U(m.Misura)); n[i]=Vector3.Scale(U(m.N[i]),U(m.Misura)).normalized; }
            mesh.vertices=v; mesh.normals=n; mesh.triangles=m.Tri;
            return mesh;
        }

        /// <summary>Angoli della bocca (-1 giù, 1 sorriso) e apertura (0-1).</summary>
        internal void Bocca(float sorriso,float aperta)
        {
            float chiave=Mathf.Round(sorriso*40)*100+Mathf.Round(aperta*40);
            if(chiave==detto) return;
            detto=chiave; aperto=aperta;
            var labbra=new N.Vector3[Tessuto.BoccaVertici];
            var dentro=new N.Vector3[Tessuto.BoccaScuro];
            var denti=new N.Vector3[Tessuto.DentiVertici];
            Tessuto.Bocca(a,sorriso,aperta,labbra,dentro,denti);
            var tutti=new[] { labbra,dentro,denti };
            for(int i=0;i<3;i++)
            {
                bocca[i].vertices=System.Array.ConvertAll(tutti[i],U);
                bocca[i].RecalculateNormals();
            }
            dentroBocca[0].SetActive(aperto>.04f);
            dentroBocca[1].SetActive(aperto>.14f);
        }

        /// <summary>Ripiega le maglie sui giunti, solo se si vedono e si sono mossi.</summary>
        internal void Aggiorna(bool sempre=false)
        {
            if(!sempre && posato && spia && !spia.isVisible) return;
            var inversa=Quaternion.Inverse(figura.rotation);
            bool mosso=!posato;
            for(int i=0;i<ossa.Length;i++)
            {
                var o=ossa[i];
                if(!o) continue;
                var p=figura.InverseTransformPoint(o.position);
                var q=inversa*o.rotation;
                var np=new N.Vector3(p.x,p.y,p.z);
                var nq=new N.Quaternion(q.x,q.y,q.z,q.w);
                if(N.Vector3.DistanceSquared(np,pos[i])>1e-7f || Mathf.Abs(N.Quaternion.Dot(nq,rot[i]))<.999998f) { mosso=true; pos[i]=np; rot[i]=nq; }
            }
            if(!mosso) return;
            posato=true;
            foreach(var s in morbide)
            {
                Tessuto.Piega(s.m,a,riposo,pos,rot,s.piegati,s.normali);
                var c=s.m.Centro; var k=s.m.Misura;
                for(int i=0;i<s.v.Length;i++)
                {
                    var p=(s.piegati[i]-c)/k; var n=s.normali[i]*k;
                    s.v[i]=new Vector3(p.X,p.Y,p.Z); s.n[i]=new Vector3(n.X,n.Y,n.Z);
                }
                s.mesh.vertices=s.v; s.mesh.normals=s.n;
            }
        }

        internal void Distruggi()
        {
            foreach(var s in morbide) Destroy(s.mesh);
            foreach(var m in bocca) Destroy(m);
        }
    }

    readonly Transform[] legs=new Transform[2], arms=new Transform[2], knees=new Transform[2], elbows=new Transform[2],
        wrists=new Transform[2], fingers=new Transform[2], ankles=new Transform[2];
    Transform figure, pelvis, head, torso, sign;
    readonly Transform[] eyes=new Transform[2], pupils=new Transform[2], brows=new Transform[2], lids=new Transform[2], cheeks=new Transform[2];
    readonly Vector3[] browRest=new Vector3[2], lidRest=new Vector3[2], cheekRest=new Vector3[2];
    bool young;
    Aspetto aspetto;
    Vestito vestito;
    Transform bastone;
    float taglia; // misura "di gioco" (collider e sedute), indipendente dalla statura disegnata
    Villager person;
    Vector3 previous;
    float stride, amount, amountVel, offset;
    float sit, kneel, lastTime, greetUntil, nextGreet;
    static float anyGreet;
    Transform bag, broom, cup, cigarette, tray, book, pen, ladle, pot;

    // angoli smorzati: la spalla parte, il gomito segue, il polso arriva per ultimo
    const int Spalle=0, Gomiti=2, Dentro=4, Fuori=6, Polsi=8, Dita=10, Busto=12, Torsione=13, Capo=14, Salto=15, Passetto=16, Gambe=17,
        TestaY=18, TestaX=19, CorpoY=20, Canali=21;
    readonly float[] ora=new float[Canali], vel=new float[Canali];
    static readonly float[] tempi={ .11f,.11f, .16f,.16f, .13f,.13f, .12f,.12f, .22f,.22f, .2f,.2f, .2f, .18f, .16f, .05f, .2f, .1f, .2f, .2f, .42f };

    // sguardo
    Vector3 attentoA;
    float attentoFino, occhiataFino, prossimaOcchiata, prossimoVago, vagoY, vagoX;

    // --- volto e voce ---
    public Villager Persona => person;
    public Transform Testa => head;
    /// <summary>I giunti del polso: per mettere in mano qualcosa.</summary>
    public Transform ManoDestra, ManoSinistra;
    float voice; // quanto è aperta la bocca (0-1)
    Volto volto;

    /// <summary>Dice una cosa: nuvoletta, bocca e versetti.</summary>
    public void Parla(string testo,float portata=0) => Fumetto.Di(this,testo,1,portata);

    /// <summary>Si volta verso chi gli parla, anche a gioco fermo: il corpo se è in piedi, la testa se è seduto.</summary>
    internal void Guarda(Vector3 dove)
    {
        var d=dove-transform.position; d.y=0;
        if(d.sqrMagnitude<.01f) return;
        attentoA=dove+Vector3.up*1.55f; attentoFino=Time.time+5;
        if(!Seated) transform.rotation=Quaternion.LookRotation(d);
        ora[TestaY]=Seated?Mathf.Clamp(Vector3.SignedAngle(transform.forward,d,Vector3.up),-70,70):0;
        ora[CorpoY]=vel[TestaY]=vel[CorpoY]=0;
        head.localRotation=Quaternion.Euler(2,ora[TestaY],0);
    }

    // lo chiama Fumetto, anche a gioco fermo (dialoghi)
    internal void Bocca(float aperta)
    {
        voice=aperta;
        Labbra();
    }

    void Labbra()
    {
        float riso=Umore==Umore.Ride?.65f+.35f*Mathf.Sin(Time.time*11+offset):1;
        vestito.Bocca(volto.Sorriso,Mathf.Clamp01(Mathf.Max(voice,volto.Aperta*riso)));
    }

    // Cosa fa da fermo (la borsa si porta anche camminando); chi lo muove li imposta, il modello resta indipendente.
    public Gesture Gesto { get; set; }
    Umore? umore;
    /// <summary>L'espressione del viso (bocca, sopracciglia, palpebre). Se nessuno la decide, quella solita della persona.</summary>
    public Umore Umore
    {
        get => umore ?? (Gesto==Gesture.Gioca?Umore.Ride:Gesto==Gesture.Abbraccia?Umore.Sorride:Volto.Solito(person.Id));
        set => umore=value;
    }
    /// <summary>Dove guarda, se chi dirige la scena lo decide; altrimenti sceglie da sé, e non fissa il giocatore.</summary>
    public Transform Sguardo { get; set; }
    public bool Seated { get; set; }
    public Transform Partner { get; set; }

    public static VillageFigure Build(GameObject root,Villager v,bool child=false)
    {
        var f=root.AddComponent<VillageFigure>();
        f.person=v;
        f.previous=root.transform.position;
        f.Create(v.Id,child);
        f.lastTime=Time.time;
        return f;
    }

    void Create(string id,bool child)
    {
        young=child;
        var a=aspetto=Aspetto.Per(id,child);
        foreach(char letter in id) offset=(offset*17+letter)%101;
        figure=Joint(transform,"Figura",0,0,0);
        figure.localScale=Vector3.one*a.Statura;
        taglia=child?.71f:id=="vecchia"||id=="parroco"||id=="salvatore"?.95f:1f;
        var hit=gameObject.AddComponent<CapsuleCollider>();
        hit.height=1.79f*taglia; hit.radius=.265f*taglia; hit.center=Vector3.up*hit.height*.5f;
        hit.isTrigger=!child;
        pelvis=Joint(figure,"Bacino",0,a.Bustoy,0);
        torso=Joint(figure,"Busto",0,a.Bustoy,0);
        head=Joint(torso,"Testa",0,.58f+a.Collo,.012f+.0022f*a.Avanti);
        head.localScale=new Vector3(a.Larga,a.Lunga,1)*(child?1.13f:1f);
        var giunti=new Dictionary<string,Transform> { ["figura"]=figure, ["bacino"]=pelvis, ["busto"]=torso, ["testa"]=head };
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            eyes[i]=giunti["occhio"+i]=Joint(head,"Occhio",side*a.Occhi,.14f,.116f);
            arms[i]=giunti["braccio"+i]=Joint(torso,"Spalla",side*Sagoma.SpallaX(a),.45f,0);
            elbows[i]=giunti["gomito"+i]=Joint(arms[i],"Gomito",0,-.27f,0);
            wrists[i]=giunti["polso"+i]=Joint(elbows[i],"Polso",0,-.225f,0);
            fingers[i]=giunti["dita"+i]=Joint(wrists[i],"Falangi",0,-.092f,.008f);
            legs[i]=giunti["anca"+i]=Joint(pelvis,"Anca",side*Sagoma.AncaX(a),a.Bacinoy-a.Bustoy,0);
            knees[i]=giunti["ginocchio"+i]=Joint(legs[i],"Ginocchio",0,-.415f*a.Gambe,0);
            ankles[i]=giunti["caviglia"+i]=Joint(knees[i],"Caviglia",0,-(.43f*a.Gambe-.03f),0);
        }
        ManoSinistra=wrists[0]; ManoDestra=wrists[1];
        vestito=Vesti(giunti,id,child);
        for(int i=0;i<2;i++)
        {
            pupils[i]=eyes[i].Find("Iride");
            Part(pupils[i],"Riflesso",0xe5d5ba,.15f,.18f,.5f,.19f,.17f,.11f);
        }
        // a coppie, sinistra poi destra
        int ciglia=0, palpebre=0, guance=0;
        foreach(Transform t in head)
        {
            if(t.name=="Sopracciglio" && ciglia<2) { browRest[ciglia]=t.localPosition; brows[ciglia++]=t; }
            else if(t.name=="Palpebra" && palpebre<2) { lidRest[palpebre]=t.localPosition; lids[palpebre++]=t; }
            else if((t.name=="Guancia" || t.name=="Gota") && guance<2) { cheekRest[guance]=t.localPosition; cheeks[guance++]=t; }
        }
        volto=Volto.Di(Umore);
        Labbra();
        sign=Joint(head,"Marchio",0,.192f,.121f);
        InscriptionGlyphs.Forehead(sign);
        sign.gameObject.SetActive(person.HasVisibleMark); // subito: nato a gioco fermo LateUpdate non lo spegne
        // il bastone sta accanto alla mano destra, piantato a terra
        if(id=="vecchia")
        {
            bastone=Joint(figure,"Bastone",Sagoma.SpallaX(a)+.075f,0,.2f);
            Part(bastone,"Legno",0x5a3d22,0,.37f,0,.032f,.74f,.032f);
            Part(bastone,"Manico",0x5a3d22,0,.745f,-.03f,.04f,.038f,.1f);
        }
    }

    void OnDestroy() => vestito?.Distruggi();

    // oggetti di scena, creati solo se servono
    void Show(ref Transform prop,bool on,Transform parent,int rgb,Vector3 pos,Vector3 size,float piega=0)
    {
        if(!prop) { if(!on) return; prop=Part(parent,"Oggetto",rgb,pos.x,pos.y,pos.z,size.x,size.y,size.z); prop.localRotation=Quaternion.Euler(piega,0,0); }
        if(prop.gameObject.activeSelf!=on) prop.gameObject.SetActive(on);
    }

    // i passi di clienti, paesani e Giulia: solo vicino, al massimo tre per volta
    float daPasso;
    static readonly float[] piede = new float[3];

    void Calpesta(float d, float away, float dt)
    {
        if (away > 64 || d <= 0 || d > dt * 3 || Regia.InScena || Mezzo.Guidato) return;
        if ((daPasso += d) < .7f) return;
        daPasso = 0;
        for (int i = 0; i < piede.Length; i++)
        {
            if (Time.time < piede[i] && piede[i] - Time.time < 1) continue;
            piede[i] = Time.time + .25f;
            Suono.Fai(VillageSound.Passo(transform.position), transform.position, .5f, 8);
            return;
        }
    }

    // Occhi prima della testa, testa prima del corpo: qui solo dove si vuole arrivare.
    void Mira(Transform player,Gesture act,float now,out float imbardata,out float becco)
    {
        bool vicino=false;
        Vector3 suoi=Vector3.zero;
        if(player)
        {
            suoi=player.position+Vector3.up*1.55f;
            var l=transform.InverseTransformPoint(player.position);
            vicino=l.x*l.x+l.z*l.z<12 && l.z>0;
        }
        // un'occhiata di uno o due secondi ogni tanto, non di più
        if(vicino && now>prossimaOcchiata && act!=Gesture.Fissa && act!=Gesture.Prega)
        {
            occhiataFino=now+Random.Range(1f,2f); prossimaOcchiata=now+Random.Range(6f,13f);
        }
        Vector3? mira=null;
        if(Sguardo) mira=Sguardo.position;
        else if(now<attentoFino) mira=attentoA;
        else if((act==Gesture.Parla || voice>.02f) && Partner) mira=Partner.position+Vector3.up*1.5f*taglia;
        else if(voice>.02f && vicino) mira=suoi;
        else if(player && act!=Gesture.Fissa && (now<occhiataFino || now<greetUntil)) mira=suoi;

        if(mira.HasValue)
        {
            var d=transform.InverseTransformPoint(mira.Value)-transform.InverseTransformPoint(head.position)-Vector3.up*.14f;
            imbardata=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            becco=Mathf.Clamp(Mathf.Atan2(-d.y,Mathf.Sqrt(d.x*d.x+d.z*d.z))*Mathf.Rad2Deg,-30,35);
            if(Sguardo || Mathf.Abs(imbardata)<115) return;
        }
        // altrimenti quello che fa, o un punto della stanza
        if(now>prossimoVago)
        {
            vagoY=Random.Range(-34f,34f); vagoX=Random.Range(-4f,9f); prossimoVago=now+Random.Range(2f,5.5f);
        }
        bool preso=act==Gesture.Lavora || act==Gesture.Spazza || act==Gesture.Scrive || act==Gesture.Cucina;
        float quanto=act==Gesture.Fissa || act==Gesture.Prega?0:preso?.12f:1;
        imbardata=vagoY*quanto; becco=vagoX*quanto;
    }

    void LateUpdate()
    {
        var player=WorldAnchors.Player;
        float away=player ? (player.position-transform.position).sqrMagnitude : 0;
        // lontano si anima un fotogramma su tre
        if(away>900 && (Time.frameCount+(int)offset)%3!=0) return;
        float now=Time.time, dt=Mathf.Min(now-lastTime,.2f);
        bool primo=lastTime==0; // appena nato: subito in posa (seduto), anche se si apre un menu
        lastTime=now;
        if(dt<=0) return;

        float distance=Vector3.Distance(previous,transform.position);
        previous=transform.position;
        if(distance>1) distance=0; // teletrasporto
        Calpesta(distance,away,dt);
        // falcata proporzionale allo spazio percorso: i piedi non pattinano
        amount=Mathf.SmoothDamp(amount,Mathf.Clamp01(distance/dt/.8f),ref amountVel,.12f,Mathf.Infinity,dt);
        var a=aspetto;
        stride+=distance*4.25f/(a.Falcata*a.Gambe);
        bool still=amount<.05f;
        float t=now+offset, breath=Mathf.Sin(now*1.8f+offset);

        var act=still || Gesto==Gesture.Borsa ? Gesto : Gesture.Nessuno;
        if(still && Partner && t%14<8 && act!=Gesture.Prega && act<Gesture.Scrive) act=Gesture.Parla;

        // un saluto quando passa il giocatore
        float reach=GlobalConfig.Instance.villageSaluteDistance;
        if(player && act!=Gesture.Fissa && !young && now>nextGreet && now>anyGreet && away<reach*reach && away>2
            && Vector3.Dot(transform.forward,player.position-transform.position)>0)
        {
            greetUntil=now+1.6f; nextGreet=now+45; anyGreet=now+4; // uno alla volta
        }

        sit=Mathf.MoveTowards(sit,still && Seated?1:0,primo?1:dt*1.6f);
        float prayer=t%16;
        kneel=Mathf.MoveTowards(kneel,act==Gesture.Prega && prayer>4 && prayer<8?1:0,dt*1.3f);
        float giu=Mathf.SmoothStep(0,1,sit);

        var p=Atto.Di(act,t,breath);
        bool dietro=a.ManiDietro && act==Gesture.Nessuno && !Seated;
        if(dietro) { p.Braccio0=p.Braccio1=24+breath; p.Gomito0=p.Gomito1=-4; p.Dentro0=p.Dentro1=-6; }
        if(bastone && act==Gesture.Nessuno) p.Braccio1=-14;
        if(now<greetUntil && (act<=Gesture.Parla || act==Gesture.Siede || act==Gesture.Borsa))
        {
            var s=Atto.Di(Gesture.Saluta,t,breath);
            p.Braccio1=s.Braccio1; p.Gomito1=s.Gomito1; p.Fuori1=s.Fuori1; p.Polso1=s.Polso1; p.Dita1=s.Dita1;
        }

        Mira(player,act,now,out float yaw,out float pitch);
        float testaY=Mathf.Clamp(yaw*.85f,-68,68);
        float corpoY=still && Mathf.Abs(yaw)>35?Mathf.Clamp((yaw-Mathf.Sign(yaw)*35)*.45f,-20,20):0;

        Vai(Spalle,p.Braccio0,primo,dt); Vai(Spalle+1,p.Braccio1,primo,dt);
        Vai(Gomiti,p.Gomito0,primo,dt); Vai(Gomiti+1,p.Gomito1,primo,dt);
        Vai(Dentro,p.Dentro0,primo,dt); Vai(Dentro+1,p.Dentro1,primo,dt);
        Vai(Fuori,p.Fuori0,primo,dt); Vai(Fuori+1,p.Fuori1,primo,dt);
        Vai(Polsi,p.Polso0,primo,dt); Vai(Polsi+1,p.Polso1,primo,dt);
        Vai(Dita,p.Dita0,primo,dt); Vai(Dita+1,p.Dita1,primo,dt);
        Vai(Busto,p.Busto,primo,dt); Vai(Torsione,p.Torsione,primo,dt); Vai(Capo,p.Capo,primo,dt);
        Vai(Salto,p.Salto,primo,dt); Vai(Passetto,p.Passetto,primo,dt); Vai(Gambe,p.Gambe,primo,dt);
        Vai(TestaY,testaY,primo,dt); Vai(TestaX,pitch,primo,dt); Vai(CorpoY,corpoY,primo,dt);

        float passo=Mathf.Sin(stride), riso=Umore==Umore.Ride?Mathf.Abs(Mathf.Sin(now*11+offset)):0;
        // da seduti il bacino sta sempre all'altezza di prima, qualunque sia la statura
        figure.localPosition=new Vector3(ora[Passetto],
            -(a.Bacinoy*a.Statura-.52f*taglia)*giu-.4f*a.Statura*Mathf.SmoothStep(0,1,kneel)+ora[Salto],0);

        // da fermi il peso passa da una gamba all'altra
        float weight=still && !Seated && act!=Gesture.Fissa ? Mathf.Sin(t*a.Ritmo) : 0;
        float bob=.018f*amount*Mathf.Abs(Mathf.Cos(stride));
        torso.localPosition=Vector3.up*(a.Bustoy+.004f*breath+bob+.004f*riso);
        pelvis.localPosition=Vector3.up*(a.Bustoy+bob*.6f);
        // il bacino gira col passo e le spalle al contrario
        pelvis.localRotation=Quaternion.Euler(0,7*amount*passo,2.5f*amount*Mathf.Cos(stride)+.8f*weight);
        float curva=a.Curva*(1-.5f*sit);
        torso.localRotation=Quaternion.Euler(ora[Busto]+curva+sit*-3+2.5f*amount,ora[Torsione]+ora[CorpoY]-5*amount*passo,1.6f*weight);
        head.localRotation=Quaternion.Euler(2+breath+ora[Capo]+ora[TestaX]+volto.China+4*voice-curva*.75f-ora[Busto]*.3f,ora[TestaY],-1.2f*weight);

        Viso(now,dt,primo,yaw-ora[TestaY]-ora[CorpoY],pitch-ora[TestaX]);
        if(sign.gameObject.activeSelf!=person.HasVisibleMark) sign.gameObject.SetActive(person.HasVisibleMark);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            float swing=side*amount*passo;
            float hip=24*a.Falcata*swing+3*side*weight*(i==0?1:0)-ora[Gambe]*.5f, bend=30*amount*Mathf.Max(0,side*Mathf.Cos(stride))+ora[Gambe];
            // genuflessione: il ginocchio destro va a terra, il sinistro resta davanti
            hip=Mathf.Lerp(hip,i==0?-85:12,kneel); bend=Mathf.Lerp(bend,i==0?88:95,kneel);
            hip=Mathf.Lerp(hip,-86,sit); bend=Mathf.Lerp(bend,86,sit);
            legs[i].localRotation=Quaternion.Euler(hip,side*a.Apertura,0);
            knees[i].localRotation=Quaternion.Euler(bend,0,0);
            // il piede appoggia piatto
            float piatta=Mathf.Clamp(-hip-bend,-40,40)+9*amount*Mathf.Max(0,side*passo);
            ankles[i].localRotation=Quaternion.Euler(Mathf.Lerp(piatta,i==1?30:piatta,kneel),0,-side*(1-sit)*(i==0?.8f:-.8f)*weight);

            // il braccio oscilla, l'avambraccio e la mano seguono in ritardo
            float frena=act==Gesture.Borsa && i==1 || bastone && i==1?3:dietro?3:18*a.Falcata;
            float arm=ora[Spalle+i]-frena*side*amount*Mathf.Sin(stride-.15f);
            float z=side*((dietro?-9:a.Braccia)+ora[Fuori+i]);
            arms[i].localRotation=Quaternion.Euler(arm,-side*ora[Dentro+i],z);
            elbows[i].localRotation=Quaternion.Euler(ora[Gomiti+i]-(frena>5?10*amount-9*amount*Mathf.Min(0,side*Mathf.Sin(stride-.7f)):0),0,0);
            wrists[i].localRotation=Quaternion.Euler(ora[Polsi+i]+7*side*amount*Mathf.Sin(stride-1.3f),0,0);
            fingers[i].localRotation=Quaternion.Euler(0,0,-side*ora[Dita+i]);
        }

        if(bastone) { bool usa=!Seated && kneel<.05f && still | amount>=.05f; if(bastone.gameObject.activeSelf!=usa) bastone.gameObject.SetActive(usa); }
        Show(ref bag,act==Gesture.Borsa,wrists[1],0x6b4a2c,new Vector3(.02f,-.2f,.01f),new Vector3(.13f,.22f,.3f));
        Show(ref cup,act==Gesture.Beve,wrists[1],0xd9d2bd,new Vector3(-.02f,-.08f,.06f),new Vector3(.065f,.09f,.065f));
        Show(ref cigarette,act==Gesture.Fuma,wrists[1],0xe8e2d4,new Vector3(-.01f,-.1f,.07f),new Vector3(.012f,.012f,.085f));
        Show(ref tray,act==Gesture.Serve,torso,0x8a8d90,new Vector3(.2f,.19f,.36f),new Vector3(.34f,.025f,.26f));
        Show(ref book,act==Gesture.Scrive,torso,0xe9e2cc,new Vector3(-.02f,.2f,.37f),new Vector3(.19f,.014f,.14f),-32);
        Show(ref pen,act==Gesture.Scrive,wrists[1],0x1f3350,new Vector3(-.025f,-.09f,-.03f),new Vector3(.01f,.01f,.12f),35);
        Show(ref pot,act==Gesture.Cucina,torso,0x3a3c40,new Vector3(.02f,.1f,.38f),new Vector3(.22f,.11f,.22f));
        Show(ref ladle,act==Gesture.Cucina,wrists[1],0x8a6a42,new Vector3(-.02f,-.08f,-.08f),new Vector3(.018f,.018f,.19f));
        Show(ref broom,act==Gesture.Spazza,torso,0x7a5a34,new Vector3(.03f,-.3f,.42f),new Vector3(.035f,1.15f,.035f));
        if(broom && broom.gameObject.activeSelf) broom.localRotation=Quaternion.Euler(-30,0,12);
        vestito.Aggiorna();
    }

    // smorzamento critico: parte e arriva piano
    void Vai(int i,float meta,bool subito,float dt)
    {
        if(subito) { ora[i]=meta; vel[i]=0; }
        else ora[i]=Mathf.SmoothDamp(ora[i],meta,ref vel[i],tempi[i],Mathf.Infinity,dt);
    }

    // espressione, ciglia e pupille
    void Viso(float now,float dt,bool primo,float occhioY,float occhioX)
    {
        var meta=Volto.Di(Umore);
        float k=primo?1:1-Mathf.Exp(-5*dt);
        volto.Sorriso=Mathf.Lerp(volto.Sorriso,meta.Sorriso,k); volto.Aperta=Mathf.Lerp(volto.Aperta,meta.Aperta,k);
        volto.Alza=Mathf.Lerp(volto.Alza,meta.Alza,k); volto.Interno=Mathf.Lerp(volto.Interno,meta.Interno,k);
        volto.Palpebra=Mathf.Lerp(volto.Palpebra,meta.Palpebra,k); volto.Guance=Mathf.Lerp(volto.Guance,meta.Guance,k);
        volto.China=Mathf.Lerp(volto.China,meta.China,k);
        Labbra();

        float blink=Mathf.Repeat(now+offset,3.8f+.17f*(offset%8));
        float open=Mathf.Clamp(Mathf.Abs(blink-.079f)/.078f,.09f,1);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            eyes[i].localScale=new Vector3(1,open*(1-.25f*volto.Palpebra),1);
            pupils[i].localPosition=new Vector3(Mathf.Clamp(occhioY,-32,32)*.00022f,Mathf.Clamp(-occhioX,-20,20)*.0001f,.007f);
            lids[i].localPosition=lidRest[i]+Vector3.down*(.007f*volto.Palpebra+.012f*(1-open));
            brows[i].localPosition=browRest[i]+new Vector3(-side*volto.Interno*.00018f,volto.Alza,0);
            brows[i].localRotation=Quaternion.Euler(0,0,side*(aspetto.AngSoprac-volto.Interno));
            // sorridendo le gote salgono ed escono
            if(cheeks[i]) cheeks[i].localPosition=cheekRest[i]+new Vector3(0,.006f,cheeks[i].name=="Gota"?.013f:.004f)*volto.Guance;
        }
    }
}
