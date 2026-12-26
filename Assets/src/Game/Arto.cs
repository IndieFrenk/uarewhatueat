using UnityEngine;

/// <summary>Un braccio a due ossa (manica continua, polsino, mano con le dita): lo stesso in prima persona e sul corpo nello specchio.</summary>
internal sealed class Arto
{
    const float Su=.28f, Giu=.26f;
    internal readonly Transform radice;
    readonly Transform avambraccio, mano, oggetto, manica;
    readonly Transform[] dita=new Transform[5], punte=new Transform[5];
    float chiusura=.3f;
    // la manica è un tubo solo, ricalcolato a ogni posa: spalla, gomito arrotondato e polso senza stacchi
    const int Giri=10, Anelli=19;
    readonly Mesh tubo=new Mesh{name="Manica"};
    readonly Vector3[] vertici=new Vector3[Anelli*Giri], assi=new Vector3[Anelli];
    readonly int lato; // -1 sinistro, 1 destro

    internal Arto(Transform padre,int lato,int stoffa,int pelle)
    {
        this.lato=lato;
        radice=VillageFigure.Joint(padre,lato<0?"Braccio sinistro":"Braccio destro",0,0,0);
        manica=VillageFigure.Part(radice,"Manica",stoffa,0,0,0,1,1,1);
        var lati=new int[(Anelli-1)*Giri*6];
        for(int a=0,k=0;a<Anelli-1;a++)
            for(int g=0;g<Giri;g++)
            {
                int p=a*Giri+g, q=a*Giri+(g+1)%Giri;
                lati[k++]=p; lati[k++]=q; lati[k++]=p+Giri;
                lati[k++]=q; lati[k++]=q+Giri; lati[k++]=p+Giri;
            }
        tubo.vertices=vertici; tubo.triangles=lati; tubo.MarkDynamic();
        manica.GetComponent<MeshFilter>().sharedMesh=tubo;
        avambraccio=VillageFigure.Joint(radice,"Avambraccio",0,0,0);
        VillageFigure.Part(avambraccio,"Polsino",0xeee0bf,0,-.24f,0,.072f,.048f,.08f);
        mano=VillageFigure.Joint(radice,"Mano",0,0,0);
        VillageFigure.Part(mano,"Palmo",pelle,0,-.042f,0,.076f,.092f,.034f,12);
        for(int i=0;i<4;i++)
        {
            float lungo=i==1||i==2?.062f:.052f;
            dita[i]=VillageFigure.Joint(mano,"Dito",(i-1.5f)*.018f,-.08f,0);
            VillageFigure.Part(dita[i],"Falange",pelle,0,-lungo*.28f,0,.019f,lungo*.62f,.022f,8);
            punte[i]=VillageFigure.Joint(dita[i],"Punta",0,-lungo*.55f,0);
            VillageFigure.Part(punte[i],"Falange",pelle,0,-lungo*.23f,0,.018f,lungo*.52f,.02f,20);
        }
        // il pollice sta verso l'interno
        dita[4]=VillageFigure.Joint(mano,"Pollice",lato*.034f,-.025f,.008f);
        VillageFigure.Part(dita[4],"Falange",pelle,0,-.018f,0,.025f,.042f,.026f,8);
        punte[4]=VillageFigure.Joint(dita[4],"Punta",0,-.036f,0);
        VillageFigure.Part(punte[4],"Falange",pelle,0,-.013f,0,.022f,.032f,.023f,20);
        oggetto=VillageFigure.Joint(mano,"In mano",0,-.085f,.035f);
    }

    static Quaternion Verso(Vector3 dir,Vector3 faccia)
    {
        var avanti=Vector3.ProjectOnPlane(faccia,dir);
        if(avanti.sqrMagnitude<1e-4f) avanti=Vector3.ProjectOnPlane(Vector3.forward+Vector3.up,dir);
        return Quaternion.LookRotation(avanti,-dir);
    }

    /// <summary>Cinematica inversa: spalla e polso in coordinate mondo, il gomito piega verso "polo".</summary>
    internal void Posa(Vector3 spalla,Vector3 polso,Vector3 polo,Vector3 palmo,float presa)
    {
        var d=polso-spalla;
        // mai a braccio teso: il gomito resta sempre un po' piegato
        float lungo=Mathf.Clamp(d.magnitude,.05f,Su+Giu-.035f);
        var dir=d.sqrMagnitude<1e-6f?Vector3.down:d.normalized;
        float cos=Mathf.Clamp((Su*Su+lungo*lungo-Giu*Giu)/(2*Su*lungo),-1,1);
        var fuori=Vector3.ProjectOnPlane(polo,dir).normalized;
        var gomito=spalla+dir*(Su*cos)+fuori*(Su*Mathf.Sqrt(1-cos*cos));
        polso=spalla+dir*lungo;
        var giu=(polso-gomito).normalized;
        // il polso piega la mano verso il punto, senza spezzarsi
        var versoMano=Vector3.RotateTowards(giu,dir,.7f,0);
        avambraccio.SetPositionAndRotation(gomito,Verso(giu,palmo));
        mano.SetPositionAndRotation(polso,Verso(versoMano,palmo));
        Manica(spalla,gomito,polso);
        chiusura=Mathf.MoveTowards(chiusura,presa,Time.unscaledDeltaTime*5);
        for(int i=0;i<4;i++)
        {
            dita[i].localRotation=Quaternion.Euler(-Mathf.Lerp(8,55,chiusura),0,0);
            punte[i].localRotation=Quaternion.Euler(-Mathf.Lerp(8,70,chiusura),0,0);
        }
        dita[4].localRotation=Quaternion.Euler(-25*chiusura,0,lato*Mathf.Lerp(42,12,chiusura));
        punte[4].localRotation=Quaternion.Euler(-35*chiusura,0,-lato*25*chiusura);
    }

    /// <summary>La mano gira sul polso (il gas sulla manopola).</summary>
    internal void Gira(Quaternion q) => mano.rotation=q*mano.rotation;

    void Manica(Vector3 spalla,Vector3 gomito,Vector3 polso)
    {
        const float Curva=.085f;
        var su=(gomito-spalla).normalized;
        var giu=(polso-gomito).normalized;
        Vector3 a=gomito-su*Curva, b=gomito+giu*Curva;
        // 0 punta chiusa, 1-5 omero, 6-12 gomito (Bézier), 13-17 avambraccio, 18 punta chiusa
        for(int i=0;i<Anelli;i++)
        {
            float t;
            if(i<6) assi[i]=Vector3.Lerp(spalla,a,Mathf.Max(0,i-1)/5f);
            else if(i<13) { t=(i-6)/6f; assi[i]=Vector3.Lerp(Vector3.Lerp(a,gomito,t),Vector3.Lerp(gomito,b,t),t); }
            else assi[i]=Vector3.Lerp(b,polso+giu*.008f,Mathf.Min(1,(i-12)/5f));
        }
        var lato0=Vector3.Cross(su,giu);
        if(lato0.sqrMagnitude<1e-4f) lato0=Vector3.Cross(su,Mathf.Abs(su.y)<.9f?Vector3.up:Vector3.right);
        lato0.Normalize();
        for(int i=0;i<Anelli;i++)
        {
            var asse=(assi[Mathf.Min(i+1,Anelli-1)]-assi[Mathf.Max(i-1,0)]).normalized;
            var x=Vector3.ProjectOnPlane(lato0,asse).normalized;
            var y=Vector3.Cross(asse,x);
            float f=i/(Anelli-1f);
            float raggio=i==0||i==Anelli-1?0:f<.5f?Mathf.Lerp(.063f,.047f,f*2):Mathf.Lerp(.047f,.032f,f*2-1);
            for(int g=0;g<Giri;g++)
            {
                float ang=g*Mathf.PI*2/Giri;
                vertici[i*Giri+g]=manica.InverseTransformPoint(assi[i]+(x*Mathf.Cos(ang)+y*Mathf.Sin(ang))*raggio);
            }
        }
        tubo.vertices=vertici;
        tubo.RecalculateNormals();
        tubo.RecalculateBounds();
    }

    Transform tazza, matita;
    /// <summary>Tazzina del caffè o matita, create solo se servono.</summary>
    internal void Attrezzo(Gesto g,bool attivo)
    {
        bool caffe=attivo && g==Gesto.Caffe, scrive=attivo && g==Gesto.Scrivi;
        if(caffe && !tazza) tazza=VillageFigure.Part(oggetto,"Tazzina",0xd9d2bd,0,0,0,.05f,.055f,.05f);
        if(scrive && !matita) { matita=VillageFigure.Part(oggetto,"Matita",0xb08a3c,0,-.02f,0,.009f,.12f,.009f); matita.localRotation=Quaternion.Euler(-35,0,0); }
        foreach(var t in oggetto.GetComponentsInChildren<Transform>(true)) // creati dopo: stesso layer del braccio
            if(t.gameObject.layer!=radice.gameObject.layer)
            {
                t.gameObject.layer=radice.gameObject.layer;
                if(t.TryGetComponent<Renderer>(out var r)) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        if(tazza) tazza.gameObject.SetActive(caffe);
        if(matita) matita.gameObject.SetActive(scrive);
    }
}
