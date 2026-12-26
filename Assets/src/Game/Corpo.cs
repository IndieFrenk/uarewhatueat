using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Il protagonista a figura intera, con le stesse sagome dei paesani: di mezza età, grembiule, aria stanca, marchio in fronte.
/// Si vede solo negli specchi (layer a parte); l'ombra la fanno copie "solo ombra" sul layer normale. Lo muove Braccia.
/// </summary>
internal sealed class Corpo
{
    internal const int Maglia=0x56615c, Pelle=0xbf8a68;

    readonly Transform player, radice, figura, bacino, busto, testa, segno;
    readonly Transform[] anche=new Transform[2], ginocchia=new Transform[2], caviglie=new Transform[2];
    readonly VillageFigure.Vestito vestito;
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
        var a=Aspetto.Per("protagonista");

        radice=Joint(player,"Corpo del protagonista",0,0,-.11f); // gli occhi appena davanti al viso
        figura=Joint(radice,"Figura",0,0,0);
        // gli occhi della figura stanno a 1,62: si scala su quelli della camera
        figura.localScale=Vector3.one*((cam.transform.position.y-player.position.y)/1.62f);
        bacino=Joint(figura,"Bacino",0,.89f,0);
        busto=Joint(figura,"Busto",0,.89f,0);
        testa=Joint(busto,"Testa",0,.58f+a.Collo,.012f);
        testa.localScale=new Vector3(a.Larga,a.Lunga,1);
        var giunti=new System.Collections.Generic.Dictionary<string,Transform> { ["figura"]=figura, ["bacino"]=bacino, ["busto"]=busto, ["testa"]=testa };
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            giunti["occhio"+i]=Joint(testa,"Occhio",side*a.Occhi,Viso.OcchioY,Viso.OcchioZ(a));
            anche[i]=giunti["anca"+i]=Joint(bacino,"Anca",side*Sagoma.AncaX(a),.02f,0);
            ginocchia[i]=giunti["ginocchio"+i]=Joint(anche[i],"Ginocchio",0,-.415f,0);
            caviglie[i]=giunti["caviglia"+i]=Joint(ginocchia[i],"Caviglia",0,-.4f,0);
            arti[i]=new Arto(busto,side,Maglia,Pelle);
        }
        vestito=VillageFigure.Vesti(giunti,"protagonista",false); // stesse regole dei paesani
        vestito.Espressione(Volto.Di(Umore.Stanco),0,0,true);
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
            o.sharedMaterials=r.sharedMaterials;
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
        float molleggio=.018f*ampiezza*Mathf.Abs(Mathf.Cos(passo));
        busto.localPosition=Vector3.up*(.89f+.004f*Mathf.Sin(t*1.8f)+molleggio);
        bacino.localPosition=Vector3.up*(.89f+molleggio*.6f);
        bacino.localRotation=Quaternion.Euler(0,7*ampiezza*Mathf.Sin(passo),0);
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
            caviglie[i].localRotation=Quaternion.Euler(Mathf.Clamp(-24*swing+62*giu-28*ampiezza*Mathf.Max(0,side*Mathf.Cos(passo))-108*giu,-40,40),0,0); // piede piatto
        }
        vestito.Espressione(Volto.Di(Umore.Stanco),0,batte<.14f?1:0); // palpebre pesanti

        // marchio: pieno, sbiadito o assente
        float m=GameState.Current?.Protagonist?.Mark ?? 0;
        bool visibile=m>=MarkRules.VisibleThreshold;
        if(segno.gameObject.activeSelf!=visibile) segno.gameObject.SetActive(visibile);
        var c=inchiostro.color;
        c.a=Mathf.Lerp(.35f,1,Mathf.InverseLerp(MarkRules.VisibleThreshold,.75f,m));
        inchiostro.color=c;
        vestito.Aggiorna(true); // l'ombra usa le stesse maglie, anche senza specchi in vista
    }
}
