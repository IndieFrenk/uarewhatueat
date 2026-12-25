using UnityEngine;

/// <summary>Un braccio a due ossa (manica, polsino, mano con le dita): lo stesso in prima persona e sul corpo nello specchio.</summary>
internal sealed class Arto
{
    const float Su=.28f, Giu=.26f;
    internal readonly Transform radice;
    readonly Transform braccio, avambraccio, mano, oggetto;
    readonly Transform[] dita=new Transform[5];
    readonly int lato; // -1 sinistro, 1 destro

    internal Arto(Transform padre,int lato,int stoffa,int pelle)
    {
        this.lato=lato;
        radice=VillageFigure.Joint(padre,lato<0?"Braccio sinistro":"Braccio destro",0,0,0);
        braccio=VillageFigure.Joint(radice,"Omero",0,0,0);
        VillageFigure.Part(braccio,"Manica",stoffa,0,-Su*.5f,0,.1f,Su+.05f,.11f,20);
        avambraccio=VillageFigure.Joint(radice,"Avambraccio",0,0,0);
        VillageFigure.Part(avambraccio,"Manica",stoffa,0,-.115f,0,.08f,.24f,.09f,24);
        VillageFigure.Part(avambraccio,"Polsino",0xeee0bf,0,-.24f,0,.072f,.048f,.08f);
        mano=VillageFigure.Joint(radice,"Mano",0,0,0);
        VillageFigure.Part(mano,"Palmo",pelle,0,-.042f,0,.076f,.092f,.034f,12);
        for(int i=0;i<4;i++)
        {
            dita[i]=VillageFigure.Joint(mano,"Dito",(i-1.5f)*.018f,-.08f,0);
            float lungo=i==1||i==2?.062f:.052f;
            VillageFigure.Part(dita[i],"Falange",pelle,0,-lungo*.5f,0,.019f,lungo,.021f,16);
        }
        // il pollice sta verso l'interno
        dita[4]=VillageFigure.Joint(mano,"Pollice",lato*.034f,-.025f,.008f);
        VillageFigure.Part(dita[4],"Falange",pelle,0,-.03f,0,.024f,.064f,.025f,16);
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
        float lungo=Mathf.Clamp(d.magnitude,.05f,Su+Giu-.005f);
        var dir=d.sqrMagnitude<1e-6f?Vector3.down:d.normalized;
        float cos=Mathf.Clamp((Su*Su+lungo*lungo-Giu*Giu)/(2*Su*lungo),-1,1);
        var fuori=Vector3.ProjectOnPlane(polo,dir).normalized;
        var gomito=spalla+dir*(Su*cos)+fuori*(Su*Mathf.Sqrt(1-cos*cos));
        polso=spalla+dir*lungo;
        var su=(gomito-spalla).normalized;
        var giu=(polso-gomito).normalized;
        braccio.SetPositionAndRotation(spalla,Verso(su,palmo));
        avambraccio.SetPositionAndRotation(gomito,Verso(giu,palmo));
        mano.SetPositionAndRotation(polso,Verso(giu,palmo));
        for(int i=0;i<4;i++) dita[i].localRotation=Quaternion.Euler(-Mathf.Lerp(12,62,presa),0,0);
        dita[4].localRotation=Quaternion.Euler(-25*presa,0,lato*Mathf.Lerp(42,12,presa));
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
