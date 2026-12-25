using UnityEngine;
using System.Collections.Generic;

// Sagome a sezioni ellittiche. I giunti sono locali e non spostano il collider di interazione.
public sealed class VillageFigure : MonoBehaviour
{
    static readonly Dictionary<int,Mesh> forms = new Dictionary<int,Mesh>();
    static Mesh Form(int taper)
    {
        if(forms.TryGetValue(taper,out var cached) && cached) return cached;
        const int n=12;
        var vertices=new List<Vector3>();
        var triangles=new List<int>();
        for(int level=0;level<4;level++)
        {
            float y=level==0?-.5f:level==1?-.34f:level==2?.34f:.5f;
            float radius=(level==0||level==3?.34f:.5f)*(1+y*taper*.01f);
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n;
                vertices.Add(new Vector3(Mathf.Sin(a)*radius,y,Mathf.Cos(a)*radius));
                int j=level*n+i,k=level*n+(i+1)%n;
                if(level<3) triangles.AddRange(new[]{j,k,j+n,k,k+n,j+n});
                if(i>0 && i<n-1 && level==0) triangles.AddRange(new[]{0,k,j});
                if(i>0 && i<n-1 && level==3) triangles.AddRange(new[]{3*n,j,k});
            }
        }
        var mesh=new Mesh { name="Sagoma "+taper };
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals();
        forms[taper]=mesh;
        return mesh;
    }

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
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=Form(taper);
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=WorldBuilder.Mat(BottegaUI.C(rgb));
        return t;
    }

    readonly Transform[] legs=new Transform[2], arms=new Transform[2], knees=new Transform[2], elbows=new Transform[2];
    Transform figure, head, torso, sign;
    readonly Transform[] eyes=new Transform[2], pupils=new Transform[2], brows=new Transform[2];
    bool young;
    Villager person;
    Vector3 previous;
    float stride, amount, offset;
    float sit, kneel, lastTime, greetUntil, nextGreet;
    static float anyGreet;
    Transform bag, broom, cup, cigarette, tray;

    // --- volto e voce ---
    public Villager Persona => person;
    public Transform Testa => head;
    Transform mouth, lip;
    float voice; // quanto è aperta la bocca (0-1)

    /// <summary>Dice una cosa: nuvoletta, bocca e versetti.</summary>
    public void Parla(string testo) => Fumetto.Di(this,testo);

    /// <summary>Si volta verso chi gli parla, anche a gioco fermo: il corpo se è in piedi, la testa se è seduto.</summary>
    internal void Guarda(Vector3 dove)
    {
        var d=dove-transform.position; d.y=0;
        if(d.sqrMagnitude<.01f) return;
        if(!Seated) transform.rotation=Quaternion.LookRotation(d);
        else head.localRotation=Quaternion.Euler(2,Mathf.Clamp(Vector3.SignedAngle(transform.forward,d,Vector3.up),-70,70),0);
    }

    // lo chiama Fumetto, anche a gioco fermo (dialoghi); l'interno scuro resta appena davanti al viso
    internal void Bocca(float aperta)
    {
        voice=aperta;
        if(!mouth)
        {
            if(aperta<=0) return;
            mouth=Part(head,"Bocca",0x1a0b0a,0,.061f,.105f,.04f,.001f,.008f);
            lip=Part(head,"Labbro",0x783c36,0,.061f,.105f,.05f,.008f,.012f);
        }
        bool open=aperta>.02f;
        mouth.gameObject.SetActive(open);
        lip.gameObject.SetActive(open);
        float h=.024f*aperta;
        mouth.localPosition=new Vector3(0,.061f-h*.5f,.105f);
        mouth.localScale=new Vector3(.042f,h,.008f);
        lip.localPosition=new Vector3(0,.059f-h,.105f);
    }

    // Cosa fa da fermo (la borsa si porta anche camminando); chi lo muove li imposta, il modello resta indipendente.
    public Gesture Gesto { get; set; }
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
        bool grey=id=="vecchia"||id=="parroco"||id=="salvatore";
        bool longHair=child||id=="fioraia"||id=="lucia"||id=="rosa"||id=="concetta"||id=="vecchia";
        int coat=id switch {
            "figlia"=>0x8c3741,"anna"=>0x9a5a4a,"parroco"=>0x24242b,"macellaio"=>0x795141,"fioraia"=>0x725072,
            "vittorio"=>0x535b39,"vecchia"=>0x3e373c,"lucia"=>0x446577,"mimmo"=>0x385169,
            "rosa"=>0x854a36,"concetta"=>0x4c5b52,"oste"=>0x6a453f,_=>0x484441 };
        int hair=grey?0x8a8275:id=="anna"?0x5e3620:id=="rosa"||child?0x48271d:0x2a211e;
        int skin=child?0xe5ac85:grey?0xbe896a:0xc38b65;
        const int dark=0x251d1b, wool=0xeee0bf, denim=0x303743;
        foreach(char letter in id) offset=(offset*17+letter)%101;
        figure=Joint(transform,"Figura",0,0,0);
        float scale=child?.71f:grey?.95f:1f;
        figure.localScale=Vector3.one*scale;
        var hit=gameObject.AddComponent<CapsuleCollider>();
        hit.height=1.79f*scale; hit.radius=.265f*scale; hit.center=Vector3.up*hit.height*.5f;
        hit.isTrigger=!child;
        torso=Joint(figure,"Busto",0,.89f,0);
        Part(torso,"Cardigan",coat,0,.26f,0,.432f,.595f,.267f,18);
        Part(torso,"Colletto",wool,0,.525f,0,.285f,.075f,.243f,-28);
        Part(torso,"Collo",skin,0,.57f,0,.146f,.158f,.15f);
        if(child||id=="vecchia") Part(torso,"Gonna",child?0x374963:coat,0,-.076f,0,.49f,.41f,.34f,-48);
        if(id=="macellaio"||id=="oste") Part(torso,"Grembiule",0xcdbb99,0,.026f,.113f,.361f,.73f,.086f,-36);
        else for(int i=0;i<4;i++) Part(torso,"Bottone",0xb69765,0,.13f+.1f*i,.135f,.024f,.024f,.014f);
        head=Joint(torso,"Testa",0,.58f,.012f);
        if(id=="anna") // capelli raccolti, vestito a fiori, scialle: lo stesso aspetto in tutto il gioco
        {
            Part(head,"Chignon",hair,0,.2f,-.16f,.15f,.14f,.12f);
            Part(torso,"Gonna",coat,0,-.13f,0,.52f,.52f,.36f,-50);
            for(int i=0;i<16;i++) Part(torso,"Fiore",i%2==0?0xf3e3b0:0xe89aa0,-.15f+.1f*(i%4),-.3f+.2f*(i/4)+.05f*(i%2),.18f,.028f,.028f,.012f);
            Part(torso,"Scialle",0xd79a3c,0,.42f,-.015f,.47f,.13f,.31f,-30);
            Part(torso,"Scialle",0xd79a3c,0,.3f,-.15f,.28f,.3f,.05f,60);
        }
        if(child) head.localScale=Vector3.one*1.13f;
        Part(head,"Viso",skin,0,.144f,0,.249f,.293f,.231f,22);
        Part(head,"Capelli",hair,0,.272f,-.017f,.288f,.108f,.275f,-20);
        Part(head,"Nuca",hair,0,.16f,-.09f,.274f,longHair?.35f:.185f,.112f);
        Part(head,"Naso",skin,0,.11f,.115f,.04f,.072f,.051f,-44);
        Part(head,"Labbra",0x783c36,0,.061f,.1045f,.063f,.009f,.012f);
        sign=Joint(head,"Marchio",0,.192f,.121f);
        InscriptionGlyphs.Forehead(sign);
        sign.gameObject.SetActive(person.HasVisibleMark); // subito: nato a gioco fermo LateUpdate non lo spegne
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            eyes[i]=Joint(head,"Occhio",side*.052f,.14f,.108f);
            Part(eyes[i],"Sclera",0xc9ac91,0,0,0,.037f,.017f,.013f);
            pupils[i]=Part(eyes[i],"Iride",dark,0,0,.007f,.016f,.017f,.008f);
            Part(pupils[i],"Riflesso",0xe5d5ba,.15f,.18f,.5f,.19f,.17f,.11f);
            brows[i]=Part(head,"Sopracciglio",hair,side*.052f,.162f,.106f,.049f,.008f,.01f);
            if(grey || id=="macellaio") Part(head,"Piega",0x966147,side*.055f,.122f,.106f,.035f,.004f,.007f);
            if(id=="vittorio" || id=="salvatore") Part(head,"Baffi",hair,side*.021f,.078f,.11f,.05f,.015f,.014f,10);
            Part(head,"Orecchio",skin,side*.12f,.117f,0,.034f,.069f,.05f);
            if(longHair) Part(head,"Ciocca",hair,side*.122f,.125f,-.024f,.058f,.295f,.133f);
            if(child)
            {
                Part(head,"Treccia",hair,side*.16f,.028f,-.056f,.062f,.25f,.074f,-15);
                Part(head,"Nastro",coat,side*.16f,-.048f,-.056f,.086f,.031f,.086f);
            }
            var arm=arms[i]=Joint(torso,"Spalla",side*.226f,.45f,0);
            Part(arm,"Manica",coat,0,-.135f,0,.132f,.34f,.164f,20);
            var elbow=elbows[i]=Joint(arm,"Gomito",0,-.27f,0);
            Part(elbow,"Avambraccio",coat,0,-.105f,0,.12f,.25f,.146f,20);
            Part(elbow,"Polsino",wool,0,-.206f,0,.117f,.049f,.13f);
            Part(elbow,"Mano",skin,0,-.284f,.013f,.094f,.142f,.111f,22);
            var leg=legs[i]=Joint(figure,"Anca",side*.103f,.91f,0);
            Part(leg,"Pantaloni",denim,0,-.2f,0,.19f,.496f,.209f,20);
            var knee=knees[i]=Joint(leg,"Ginocchio",0,-.415f,0);
            Part(knee,"Gamba",child?wool:denim,0,-.19f,0,.147f,.43f,.154f,24);
            Part(knee,"Scarpa",dark,0,-.43f,.045f,.155f,.13f,.277f);
        }
    }

    // oggetti di scena, creati solo se servono
    void Show(ref Transform prop,bool on,Transform parent,int rgb,Vector3 pos,Vector3 size)
    {
        if(!prop) { if(!on) return; prop=Part(parent,"Oggetto",rgb,pos.x,pos.y,pos.z,size.x,size.y,size.z); }
        if(prop.gameObject.activeSelf!=on) prop.gameObject.SetActive(on);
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
        // falcata proporzionale allo spazio percorso: i piedi non pattinano
        amount=Mathf.MoveTowards(amount,Mathf.Clamp01(distance/dt/.8f),dt*4);
        stride+=distance*4.25f;
        bool still=amount<.05f;
        float t=now+offset, breath=Mathf.Sin(now*1.8f+offset);

        var act=still || Gesto==Gesture.Borsa ? Gesto : Gesture.Nessuno;
        if(still && Partner && t%14<8 && act!=Gesture.Prega) act=Gesture.Parla;

        float look=0,pitch=2+breath+4*voice; // parlando accenna col capo
        if(player && act!=Gesture.Fissa)
        {
            Vector3 local=transform.InverseTransformPoint(player.position);
            bool near=local.sqrMagnitude<10 && local.z>0;
            if(!near && act==Gesture.Parla && Partner) local=transform.InverseTransformPoint(Partner.position);
            if(near || act==Gesture.Parla && Partner)
                look=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-55,55);
            if(near && young) pitch-=Mathf.Clamp(26-local.magnitude*5,0,22);
            // un saluto quando passa il giocatore
            float reach=GlobalConfig.Instance.villageSaluteDistance;
            if(!young && now>nextGreet && now>anyGreet && away<reach*reach && away>2 && Vector3.Dot(transform.forward,player.position-transform.position)>0)
            {
                greetUntil=now+1.6f; nextGreet=now+45; anyGreet=now+4; // uno alla volta
            }
        }

        sit=Mathf.MoveTowards(sit,still && Seated?1:0,primo?1:dt*1.6f);
        float prayer=t%16;
        kneel=Mathf.MoveTowards(kneel,act==Gesture.Prega && prayer>4 && prayer<8?1:0,dt*1.3f);
        figure.localPosition=Vector3.up*(-.39f*Mathf.SmoothStep(0,1,sit)-.4f*Mathf.SmoothStep(0,1,kneel))*figure.localScale.y;

        // pose delle braccia: x negativa = avanti; [0] sinistra, [1] destra
        float a0=-5+breath, a1=a0, e0=-6, e1=-6, torsoX=sit*-3, torsoY=0;
        switch(act)
        {
            case Gesture.Parla:
                if(t%3.4f<2.2f) { a1=-24+9*Mathf.Sin(t*3.1f); e1=-62+22*Mathf.Sin(t*4.3f); pitch+=3*Mathf.Sin(t*5); }
                break;
            case Gesture.Beve:
                e0=e1=-35;
                if(t%7<1.8f) { a1=-38; e1=-112; pitch-=12; } else a1=-18;
                break;
            case Gesture.Fuma:
                if(t%6<1.6f) { a1=-32; e1=-118; } else { a1=-8; e1=-30; }
                break;
            case Gesture.Siede: a0=a1=-28; e0=e1=-38; break;
            case Gesture.Borsa: a1=-3; e1=-4; break;
            case Gesture.Spazza:
                torsoY=16*Mathf.Sin(t*2.2f); torsoX=12; a0=-40; e0=-35; a1=-22; e1=-55; pitch+=10;
                break;
            case Gesture.Prega:
                pitch+=16;
                if(prayer<3) // segno della croce: fronte, petto, spalle
                {
                    a1=-42; e1=prayer<.8f?-128:prayer<1.6f?-95:-105; torsoY=prayer<1.6f?0:prayer<2.3f?-4:4;
                }
                else { a0=a1=-24; e0=e1=-85; } // mani giunte
                break;
            case Gesture.Fissa: pitch=-3; a0=a1=-2; break;
            case Gesture.Serve: a1=-22; e1=-72; break;
            case Gesture.Lavora:
                torsoX=30+9*Mathf.Sin(t*2.6f); a0=-45+22*Mathf.Sin(t*2.6f); a1=a0-10; e0=e1=-22;
                break;
        }
        float wave=0;
        if(now<greetUntil && act!=Gesture.Prega) { a1=-95; e1=-70; wave=18*Mathf.Sin(now*9); }

        float k=primo?1:1-Mathf.Exp(-9*dt);
        torso.localPosition=Vector3.up*(.89f+.004f*breath+.02f*amount*Mathf.Abs(Mathf.Cos(stride)));
        // da fermi il peso passa da una gamba all'altra
        float weight=still && !Seated && act!=Gesture.Fissa ? Mathf.Sin(t*.45f) : 0;
        torso.localRotation=Quaternion.Slerp(torso.localRotation,Quaternion.Euler(torsoX,torsoY,1.6f*weight),k);
        head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.Euler(pitch,look,0),k*.6f);
        float blink=Mathf.Repeat(t,3.8f+.17f*(offset%8));
        float open=Mathf.Clamp(Mathf.Abs(blink-.079f)/.078f,.09f,1);
        if(sign.gameObject.activeSelf!=person.HasVisibleMark) sign.gameObject.SetActive(person.HasVisibleMark);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            eyes[i].localScale=new Vector3(1,open,1);
            pupils[i].localPosition=new Vector3(look*.00011f,0,.007f);
            brows[i].localRotation=Quaternion.Euler(0,0,side*(young?-8:5));
            float swing=side*amount*Mathf.Sin(stride);
            float hip=24*swing+3*side*weight*(i==0?1:0), bend=28*amount*Mathf.Max(0,side*Mathf.Cos(stride));
            // genuflessione: il ginocchio destro va a terra, il sinistro resta davanti
            hip=Mathf.Lerp(hip,i==0?-85:12,kneel); bend=Mathf.Lerp(bend,i==0?88:95,kneel);
            legs[i].localRotation=Quaternion.Euler(Mathf.Lerp(hip,-86,sit),0,0);
            knees[i].localRotation=Quaternion.Euler(Mathf.Lerp(bend,86,sit),0,0);
            float arm=(i==0?a0:a1)-(act==Gesture.Borsa && i==1?3:18)*swing;
            arms[i].localRotation=Quaternion.Slerp(arms[i].localRotation,Quaternion.Euler(arm,0,side*6+(i==1?wave:0)),k);
            elbows[i].localRotation=Quaternion.Slerp(elbows[i].localRotation,Quaternion.Euler((i==0?e0:e1)-10*amount,0,0),k);
        }

        Show(ref bag,act==Gesture.Borsa,elbows[1],0x6b4a2c,new Vector3(.02f,-.43f,.02f),new Vector3(.13f,.22f,.3f));
        Show(ref cup,act==Gesture.Beve,elbows[1],0xd9d2bd,new Vector3(0,-.33f,.075f),new Vector3(.065f,.09f,.065f));
        Show(ref cigarette,act==Gesture.Fuma,elbows[1],0xe8e2d4,new Vector3(0,-.33f,.09f),new Vector3(.012f,.012f,.085f));
        Show(ref tray,act==Gesture.Serve,torso,0x8a8d90,new Vector3(.2f,.19f,.36f),new Vector3(.34f,.025f,.26f));
        Show(ref broom,act==Gesture.Spazza,torso,0x7a5a34,new Vector3(.03f,-.3f,.42f),new Vector3(.035f,1.15f,.035f));
        if(broom && broom.gameObject.activeSelf) broom.localRotation=Quaternion.Euler(-30,0,12);
    }
}
