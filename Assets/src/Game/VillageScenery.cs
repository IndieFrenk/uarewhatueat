using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Le cose attorno ai paesani: tavolini e sedie, legnaia e orto, finestre e persiane delle case,
/// portone e campana della chiesa. Chi è stato preso lascia un posto vuoto, le persiane chiuse e nessuna luce.
/// </summary>
public sealed class VillageScenery : MonoBehaviour
{
    class House
    {
        public Home home;
        public Villager person;
        public GameObject light;
        public Transform left,right;
        public float shut;
        public bool scared;
    }
    class Empty
    {
        public Villager person;
        public Transform chair;    // si scosta dal tavolo
        public GameObject token;   // bicchiere rovesciato o fiore
    }
    readonly List<House> houses=new List<House>();
    readonly List<Empty> places=new List<Empty>();
    readonly Color wood=new Color(.22f,.12f,.06f), cloth=new Color(.62f,.55f,.45f), green=new Color(.1f,.2f,.13f);
    GameObject church;
    float lastHour=-1;
    int day;

    static Transform Block(Transform parent,string label,float x,float y,float z,float w,float h,float d,Color color)
        =>CounterTools.Part(parent,label,new Vector3(x,y,z),new Vector3(w,h,d),color);

    // chi scarta per la precedenza non entra in tavoli e sedie (e il giocatore non ci passa attraverso)
    static void Solid(Transform part)=>part.GetComponent<Collider>().enabled=true;

    Transform Root(string label,float x,float z,float yaw=0)
    {
        var t=new GameObject(label).transform;
        t.SetParent(transform,false);
        t.SetPositionAndRotation(new Vector3(x,VillageDay.Ground(x,z,Canolo.GroundAt(x,z)),z),Quaternion.Euler(0,yaw,0));
        return t;
    }

    Transform Chair(string spot)
    {
        var s=VillageRoutine.Spots[spot];
        var t=Root("Sedia "+spot,s.X,s.Z,s.Face);
        Solid(Block(t,"Seduta",0,.43f,0,.42f,.05f,.42f,wood));
        Block(t,"Schienale",0,.72f,-.2f,.42f,.55f,.045f,wood);
        for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2) Block(t,"Gamba",i*.17f,.21f,j*.17f,.04f,.42f,.04f,wood);
        return t;
    }

    void Table(float x,float z)
    {
        var t=Root("Tavolino",x,z);
        Solid(Block(t,"Piano",0,.72f,0,.54f,.045f,.6f,cloth)); // stretto: ginocchia e mani di chi siede restano fuori
        Block(t,"Gamba",0,.36f,0,.07f,.7f,.07f,wood);
        Block(t,"Piede",0,.02f,0,.3f,.035f,.3f,wood);
    }

    void Vacant(string who,Transform chair,Vector3 at)
    {
        var token=Block(transform,"Posto vuoto",at.x,at.y,at.z,.08f,.08f,.17f,new Color(.45f,.08f,.07f)).gameObject;
        token.SetActive(false);
        places.Add(new Empty{person=Find(who),chair=chair,token=token});
    }

    static Villager Find(string id)=>GameState.Current.Villagers.Find(v=>v.Id==id);

    void Start()
    {
        // tavolini del chiosco e della trattoria
        Table(24,-12.9f); Table(-25.25f,-1); Table(-22,-1);
        Transform a=Chair("tavolo_a"), b=Chair("tavolo_b"), c=Chair("tratt_a1"), d=Chair("tratt_a2");
        Chair("tratt_b1"); Chair("tratt_b2");
        Vacant("salvatore",a,new Vector3(23.82f,a.position.y+.79f,-12.9f));
        Vacant("mimmo",b,new Vector3(24.18f,b.position.y+.79f,-12.9f));
        Vacant("macellaio",c,new Vector3(-25.45f,c.position.y+.79f,-1));
        Vacant("salvatore",d,new Vector3(-25.05f,d.position.y+.79f,-1));

        // panchina del sagrato e posti fissi: un fiore dove non si siede più nessuno
        var bench=Root("Panca del sagrato",107.8f,-29.2f,180);
        Block(bench,"Seduta",0,.43f,0,1.7f,.06f,.42f,wood);
        Block(bench,"Schienale",0,.74f,-.22f,1.7f,.3f,.05f,wood);
        Block(bench,"Fianco",-.75f,.21f,0,.07f,.42f,.4f,wood);
        Block(bench,"Fianco",.75f,.21f,0,.07f,.42f,.4f,wood);
        float seat=bench.position.y+.5f;
        Vacant("vecchia",null,new Vector3(108.3f,seat,-29.2f));
        Vacant("rosa",null,new Vector3(107.3f,seat,-29.2f));
        Vacant("vecchia",null,new Vector3(-2.9f,Canolo.GroundAt(-2.9f,-9.9f)+.52f,-9.9f));

        // legnaia e orto
        var logs=Root("Legnaia",45.5f,-15.85f);
        for(int i=0;i<12;i++) Block(logs,"Ceppo",-.6f+.24f*(i%6)+.12f*(i/6),.1f+.19f*(i/6),0,.2f,.18f,.55f,i%3==0?cloth:wood);
        var garden=Root("Orto",2.75f,-22);
        for(int i=0;i<12;i++)
        {
            Block(garden,"Zolla",.45f*(i/4),.03f,-.75f+.5f*(i%4),.34f,.06f,.44f,wood);
            Block(garden,"Cavolo",.45f*(i/4),.13f,-.75f+.5f*(i%4),.18f,.16f,.18f,green);
        }

        foreach(var home in VillageRoutine.Homes)
        {
            if(home.Who=="oste")continue; // sopra la trattoria c'è già l'insegna
            var h=new House{home=home,person=Find(home.Who)};
            float y=(home.WindowLow+home.WindowHigh)/2, tall=home.WindowHigh-home.WindowLow-.2f;
            var t=new GameObject("Finestra di "+h.person.Name).transform;
            t.SetParent(transform,false);
            t.position=new Vector3(home.WindowX,y,-.49f);
            var lit=Block(t,"Luce",0,0,0,.86f,tall,.02f,Color.white);
            lit.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat(new Color(.5f,.33f,.13f),true);
            Block(lit,"Traversa",0,0,-.6f,.06f,1,.3f,wood);
            h.light=lit.gameObject;
            // persiane: cardine sul bordo, si chiudono allargandosi verso il centro
            Transform Shutter(int side)
            {
                var hinge=new GameObject("Persiana").transform;
                hinge.SetParent(t,false);
                hinge.localPosition=new Vector3(side*.47f,0,-.045f);
                Block(hinge,"Anta",-side*.235f,0,0,.47f,tall+.06f,.035f,green);
                hinge.localScale=new Vector3(0,1,1);
                return hinge;
            }
            h.left=Shutter(-1); h.right=Shutter(1);
            houses.Add(h);
        }

        // portone della chiesa aperto, con la luce calda (parete di ponente, x = 111,8)
        var door=Root("Portone aperto",111.7f,-31.1f,270);
        church=door.gameObject;
        var glow=Block(door,"Interno",0,1.4f,0,1.1f,2.5f,.05f,Color.white);
        glow.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat(new Color(.55f,.34f,.12f),true);
        for(int i=-1;i<=1;i+=2)
        {
            var leaf=Block(door,"Anta",i*.72f,1.4f,.24f,.07f,2.5f,.55f,wood);
            leaf.localRotation=Quaternion.Euler(0,i*20,0);
        }
        WorldBuilder.Lamp(door,door.TransformPoint(new Vector3(0,2.3f,.7f)),new Color(1,.68f,.34f),1.6f,9);
        church.SetActive(false);
    }

    void Update()
    {
        var s=GameState.Current;
        var cfg=GlobalConfig.Instance;
        float hour=cfg.currentHour+cfg.currentMinute/60f;
        bool sunday=cfg.currentDayOfWeek==6;
        if(day!=s.Day){ day=s.Day; foreach(var h in houses) h.scared=false; }

        // campana a ore fisse
        float before=hour<lastHour?0:lastHour;
        if(lastHour>=0 && (Struck(before,hour,7) || Struck(before,hour,12) || Struck(before,hour,18) || sunday && Struck(before,hour,9.5f)))
            VillageSound.ChurchBell(church.transform.position+new Vector3(1.5f,13,4));
        lastHour=hour;

        bool open=sunday && hour>=8 && hour<12.5f || hour>=17.5f && hour<23;
        if(church.activeSelf!=open)church.SetActive(open);

        foreach(var p in places)
        {
            bool gone=p.person.Taken;
            if(p.token.activeSelf==gone)continue;
            p.token.SetActive(gone);
            if(p.chair){ p.chair.position+=p.chair.forward*(gone?-.3f:.3f); p.chair.Rotate(0,gone?35:-35,0); }
        }

        var player=WorldAnchors.Player;
        for(int i=0;i<houses.Count;i++)
        {
            var h=houses[i];
            bool gone=h.person.Taken;
            bool evening=hour>=17.5f || hour<7.5f;
            // una casa a sera, dal terzo giorno, chiude le persiane quando ci passi sotto
            if(!h.scared && player && s.Day>=3 && hour>=20 && i==(s.Day*7)%houses.Count
               && Mathf.Abs(player.position.x-h.home.WindowX)<7 && Mathf.Abs(player.position.z+2)<9) h.scared=true;
            float target=gone || h.scared?1:0;
            if(h.shut!=target)
            {
                h.shut=Mathf.MoveTowards(h.shut,target,Time.deltaTime*.9f);
                h.left.localScale=h.right.localScale=new Vector3(h.shut,1,1);
            }
            // ognuno spegne alla sua ora, fra le 21,30 e le 23
            bool lit=!gone && evening && h.shut<.5f && (hour<7.5f || hour<21.5f+.5f*((i*3+s.Day)%4)) && !VillageDay.IsOut(h.person.Id);
            if(h.light.activeSelf!=lit)h.light.SetActive(lit);
        }
    }

    static bool Struck(float before,float now,float hour)=>before<hour && now>=hour && now-hour<.6f;
}
