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

    static Transform Joint(Transform parent,string label,float x,float y,float z)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false); t.localPosition=new Vector3(x,y,z);
        return t;
    }

    static Transform Part(Transform parent,string label,int rgb,float x,float y,float z,float w,float h,float d,int taper=0)
    {
        var t=Joint(parent,label,x,y,z);
        t.localScale=new Vector3(w,h,d);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=Form(taper);
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=WorldBuilder.Mat(BottegaUI.C(rgb));
        return t;
    }

    readonly Transform[] legs=new Transform[2], arms=new Transform[2], knees=new Transform[2];
    Transform figure, head, torso, sign;
    readonly Transform[] eyes=new Transform[2], pupils=new Transform[2], brows=new Transform[2];
    bool young;
    Villager person;
    Vector3 previous;
    float stride, amount, offset;

    public static void Build(GameObject root,Villager v,bool child=false)
    {
        var f=root.AddComponent<VillageFigure>();
        f.person=v;
        f.previous=root.transform.position;
        f.Create(v.Id,child);
    }

    void Create(string id,bool child)
    {
        young=child;
        bool grey=id=="vecchia"||id=="parroco"||id=="salvatore";
        bool longHair=child||id=="fioraia"||id=="lucia"||id=="rosa"||id=="concetta"||id=="vecchia";
        int coat=id switch {
            "figlia"=>0x8c3741,"parroco"=>0x24242b,"macellaio"=>0x795141,"fioraia"=>0x725072,
            "vittorio"=>0x535b39,"vecchia"=>0x3e373c,"lucia"=>0x446577,"mimmo"=>0x385169,
            "rosa"=>0x854a36,"concetta"=>0x4c5b52,"oste"=>0x6a453f,_=>0x484441 };
        int hair=grey?0x8a8275:id=="rosa"||child?0x48271d:0x2a211e;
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
        if(child) head.localScale=Vector3.one*1.13f;
        Part(head,"Viso",skin,0,.144f,0,.249f,.293f,.231f,22);
        Part(head,"Capelli",hair,0,.272f,-.017f,.288f,.108f,.275f,-20);
        Part(head,"Nuca",hair,0,.16f,-.09f,.274f,longHair?.35f:.185f,.112f);
        Part(head,"Naso",skin,0,.11f,.115f,.04f,.072f,.051f,-44);
        Part(head,"Labbra",0x783c36,0,.061f,.102f,.063f,.009f,.012f);
        sign=Joint(head,"Marchio",0,.192f,.121f);
        InscriptionGlyphs.Forehead(sign);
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
            Part(arm,"Manica",coat,0,-.222f,0,.132f,.56f,.164f,35);
            Part(arm,"Polsino",wool,0,-.476f,0,.117f,.049f,.13f);
            Part(arm,"Mano",skin,0,-.554f,.013f,.094f,.142f,.111f,22);
            var leg=legs[i]=Joint(figure,"Anca",side*.103f,.91f,0);
            Part(leg,"Pantaloni",denim,0,-.2f,0,.19f,.496f,.209f,20);
            var knee=knees[i]=Joint(leg,"Ginocchio",0,-.415f,0);
            Part(knee,"Gamba",child?wool:denim,0,-.19f,0,.147f,.43f,.154f,24);
            Part(knee,"Scarpa",dark,0,-.43f,.045f,.155f,.13f,.277f);
        }
    }

    void LateUpdate()
    {
        float distance=Vector3.Distance(previous,transform.position);
        previous=transform.position;
        amount=Mathf.MoveTowards(amount,distance>.0001f?1:0,Time.deltaTime*6);
        stride+=distance*4.55f;
        float breath=Mathf.Sin(Time.time*1.8f+offset);
        torso.localPosition=Vector3.up*(.89f+.004f*breath+.02f*amount*Mathf.Abs(Mathf.Cos(stride)));
        float look=0,pitch=2+breath;
        if(WorldAnchors.Player)
        {
            Vector3 local=transform.InverseTransformPoint(WorldAnchors.Player.position);
            if(local.sqrMagnitude<10 && local.z>0)
            {
                look=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-38,38);
                if(young) pitch-=Mathf.Clamp(26-local.magnitude*5,0,22);
            }
        }
        head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.Euler(pitch,look,0),Time.deltaTime*5);
        float blink=Mathf.Repeat(Time.time+offset,3.8f+.17f*(offset%8));
        float open=Mathf.Clamp(Mathf.Abs(blink-.079f)/.078f,.09f,1);
        if(sign.gameObject.activeSelf!=person.HasVisibleMark) sign.gameObject.SetActive(person.HasVisibleMark);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            eyes[i].localScale=new Vector3(1,open,1);
            pupils[i].localPosition=new Vector3(look*.00011f,0,.007f);
            brows[i].localRotation=Quaternion.Euler(0,0,side*(young?-8:5));
            float swing=side*amount*Mathf.Sin(stride);
            legs[i].localRotation=Quaternion.Euler(24*swing,0,0);
            knees[i].localRotation=Quaternion.Euler(28*amount*Mathf.Max(0,side*Mathf.Cos(stride)),0,0);
            arms[i].localRotation=Quaternion.Euler(-5-18*swing+breath,0,side*6);
        }
    }
}
