using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Il protagonista a figura intera, con le stesse sagome dei paesani: di mezza età, grembiule, aria stanca, marchio in fronte.
/// Si vede solo negli specchi (layer a parte); l'ombra la fanno copie "solo ombra" sul layer normale. Lo muove Braccia.
/// </summary>
internal sealed class Corpo
{
    internal const int Maglia=0x56615c, Pelle=0xbf8a68;

    readonly Transform player, radice, figura, busto, testa, segno;
    readonly Transform[] anche=new Transform[2], ginocchia=new Transform[2], occhi=new Transform[2];
    readonly Arto[] arti=new Arto[2];
    readonly Camera cam;
    readonly CharacterController cc;
    Material inchiostro;
    Vector3 prima;
    float passo, ampiezza, giu;

    static Transform Joint(Transform p,string nome,float x,float y,float z) => VillageFigure.Joint(p,nome,x,y,z);
    static Transform Part(Transform p,string nome,int rgb,float x,float y,float z,float w,float h,float d,int taper=0)
        => VillageFigure.Part(p,nome,rgb,x,y,z,w,h,d,taper);

    internal Corpo(Transform player,Camera cam)
    {
        this.player=player; this.cam=cam;
        cc=player.GetComponent<CharacterController>();
        prima=player.position;
        const int capelli=0x2f251f, grigio=0x8a8275, scuro=0x251d1b, lana=0xeee0bf, pantaloni=0x3a3833, grembiule=0xcdbb99;

        radice=Joint(player,"Corpo del protagonista",0,0,-.11f); // gli occhi appena davanti al viso
        figura=Joint(radice,"Figura",0,0,0);
        // gli occhi della figura stanno a 1,62: si scala su quelli della camera
        figura.localScale=Vector3.one*((cam.transform.position.y-player.position.y)/1.62f);
        busto=Joint(figura,"Busto",0,.89f,0);
        Part(busto,"Maglia",Maglia,0,.26f,0,.45f,.6f,.28f,18);
        Part(busto,"Colletto",lana,0,.525f,0,.28f,.07f,.24f,-28);
        Part(busto,"Collo",Pelle,0,.57f,0,.15f,.158f,.155f);
        Part(busto,"Grembiule",grembiule,0,.01f,.118f,.37f,.72f,.09f,-36);
        Part(busto,"Pettorina",grembiule,0,.36f,.132f,.22f,.19f,.03f);
        Part(busto,"Laccio",grembiule,-.085f,.48f,.128f,.022f,.13f,.014f);
        Part(busto,"Laccio",grembiule,.085f,.48f,.128f,.022f,.13f,.014f);
        Part(busto,"Tasca",0xb3a080,0,-.08f,.166f,.2f,.11f,.014f);

        testa=Joint(busto,"Testa",0,.58f,.012f);
        Part(testa,"Viso",Pelle,0,.144f,0,.253f,.293f,.231f,22);
        Part(testa,"Capelli",capelli,0,.276f,-.022f,.286f,.096f,.265f,-20);
        Part(testa,"Nuca",capelli,0,.16f,-.09f,.274f,.19f,.112f);
        Part(testa,"Naso",Pelle,0,.11f,.115f,.044f,.072f,.051f,-44);
        Part(testa,"Labbra",0x783c36,0,.061f,.1045f,.063f,.009f,.012f);
        Part(testa,"Barba di due giorni",0x8d6a58,0,.042f,.066f,.17f,.07f,.09f,30);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            occhi[i]=Joint(testa,"Occhio",side*.052f,.14f,.108f);
            Part(occhi[i],"Sclera",0xc9ac91,0,0,0,.037f,.017f,.013f);
            Part(occhi[i],"Iride",scuro,0,0,.007f,.016f,.017f,.008f);
            Part(testa,"Sopracciglio",capelli,side*.052f,.161f,.107f,.05f,.009f,.01f).localRotation=Quaternion.Euler(0,0,side*7);
            Part(testa,"Occhiaia",0x96664f,side*.052f,.121f,.108f,.038f,.007f,.006f);
            Part(testa,"Orecchio",Pelle,side*.122f,.117f,0,.034f,.069f,.05f);
            Part(testa,"Tempia",grigio,side*.124f,.19f,-.012f,.026f,.09f,.11f);

            var anca=anche[i]=Joint(figura,"Anca",side*.103f,.91f,0);
            Part(anca,"Pantaloni",pantaloni,0,-.2f,0,.19f,.496f,.209f,20);
            var ginocchio=ginocchia[i]=Joint(anca,"Ginocchio",0,-.415f,0);
            Part(ginocchio,"Gamba",pantaloni,0,-.19f,0,.147f,.43f,.154f,24);
            Part(ginocchio,"Scarpa",scuro,0,-.43f,.045f,.155f,.13f,.277f);
            arti[i]=new Arto(busto,side,Maglia,Pelle);
        }
        segno=Joint(testa,"Marchio",0,.192f,.121f);
        InscriptionGlyphs.Forehead(segno);
        inchiostro=segno.GetComponentInChildren<MeshRenderer>().material; // copia: la trasparenza è solo del protagonista
        foreach(var i in arti) i.Attrezzo(Gesto.Caffe,true);
        foreach(var i in arti) i.Attrezzo(Gesto.Scrivi,true); // creati subito, così prendono il layer

        foreach(var t in radice.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=Braccia.LayerCorpo;
        foreach(var r in radice.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.shadowCastingMode=ShadowCastingMode.Off;
            if(r.transform.parent==segno) continue;
            var ombra=new GameObject("Ombra");
            ombra.transform.SetParent(r.transform,false);
            ombra.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
            var o=ombra.AddComponent<MeshRenderer>();
            o.sharedMaterial=r.sharedMaterial;
            o.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        }
        foreach(var i in arti) i.Attrezzo(Gesto.Tocca,false);
    }

    /// <summary>Stesso bersaglio delle braccia in prima persona; a riposo pendono lungo i fianchi.</summary>
    internal void Braccio(int i,Vector3 meta,float peso,Vector3 palmo,float presa,Gesto gesto,bool usa)
    {
        int side=i*2-1;
        var spalla=busto.TransformPoint(side*.228f,.45f,0);
        var riposo=spalla+Vector3.down*.53f+radice.right*(side*.05f)
            +radice.forward*(.03f-side*.13f*ampiezza*Mathf.Sin(passo));
        var polso=Vector3.Lerp(riposo,meta-(meta-spalla).normalized*.085f,peso);
        arti[i].Posa(spalla,polso,radice.TransformDirection(side*.6f,-.3f,-1),
            Vector3.Slerp(-side*radice.right,palmo,peso),Mathf.Lerp(.25f,presa,peso));
        arti[i].Attrezzo(gesto,usa);
    }

    internal void Anima(float dt)
    {
        var d=player.position-prima; d.y=0;
        prima=player.position;
        float spazio=d.magnitude>1?0:d.magnitude; // teletrasporto
        float t=Time.time;
        if(dt>0) ampiezza=Mathf.MoveTowards(ampiezza,Mathf.Clamp01(spazio/dt/.8f),dt*4);
        passo+=spazio*4.25f;
        giu=Mathf.MoveTowards(giu,cc && cc.height<1.5f?1:0,dt*5);

        figura.localPosition=Vector3.up*(-.36f*giu);
        busto.localPosition=Vector3.up*(.89f+.004f*Mathf.Sin(t*1.8f)+.02f*ampiezza*Mathf.Abs(Mathf.Cos(passo)));
        busto.localRotation=Quaternion.Euler(2+14*giu,0,0); // spalle un po' curve
        float sguardo=Mathf.DeltaAngle(0,cam.transform.localEulerAngles.x);
        testa.localRotation=Quaternion.Euler(Mathf.Clamp(sguardo,-35,45)-14*giu,0,0);
        float batte=Mathf.Repeat(t,4.3f);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            float swing=side*ampiezza*Mathf.Sin(passo);
            anche[i].localRotation=Quaternion.Euler(24*swing-62*giu,0,0);
            ginocchia[i].localRotation=Quaternion.Euler(28*ampiezza*Mathf.Max(0,side*Mathf.Cos(passo))+108*giu,0,0);
            occhi[i].localScale=new Vector3(1,batte<.14f?.1f:.75f,1); // palpebre pesanti
        }

        // marchio: pieno, sbiadito o assente
        float m=GameState.Current?.Protagonist?.Mark ?? 0;
        bool visibile=m>=MarkRules.VisibleThreshold;
        if(segno.gameObject.activeSelf!=visibile) segno.gameObject.SetActive(visibile);
        var c=inchiostro.color;
        c.a=Mathf.Lerp(.35f,1,Mathf.InverseLerp(MarkRules.VisibleThreshold,.75f,m));
        inchiostro.color=c;
    }
}
