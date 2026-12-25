using UnityEngine;
using System.Collections.Generic;

/// <summary>Muove i paesani sui percorsi di VillageRoutine. Chi è in bottega o al bar non compare in strada.</summary>
public sealed class VillageDay : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()=>GameBootstrap.Ready+=()=>new GameObject("Vita del paese").AddComponent<VillageDay>();

    class Walk
    {
        public Villager person;
        public Transform actor;
        public VillageFigure figure;
        public Spot spot;          // null = sta andando a casa
        public List<float[]> path;
        public int index;
        public bool active;        // fuori casa
    }
    readonly List<Walk> walks=new List<Walk>();
    readonly Dictionary<string,Walk> byId=new Dictionary<string,Walk>();
    readonly List<string> available=new List<string>();
    NPCManager people;
    int key=-1;
    static VillageDay current;

    /// <summary>Questo paesano è fuori casa?</summary>
    internal static bool IsOut(string id)=>current && current.byId.TryGetValue(id,out var w) && w.active;

    /// <summary>Il punto del paese dove si è fermato, null se cammina o è a casa.</summary>
    internal static string Dove(string id)=>current && current.byId.TryGetValue(id,out var w) && w.active && w.spot!=null && w.index>=w.path.Count ? w.spot.Id : null;

    /// <summary>Il giocatore è in strada e il punto è inquadrato: lì niente deve comparire o sparire di colpo.</summary>
    internal static bool Seen(Vector3 p)
    {
        var eye=Camera.main;
        if(!eye || eye.transform.position.z>0) return false; // dentro bottega, casa e bar
        var v=eye.WorldToViewportPoint(p+Vector3.up);
        return v.z>0 && v.z<60 && v.x>-.1f && v.x<1.1f && v.y>-.1f && v.y<1.1f;
    }

    /// <summary>La sagoma di questo paesano è sotto gli occhi del giocatore.</summary>
    internal static bool Watched(string id)=>current && current.byId.TryGetValue(id,out var w) && w.actor.gameObject.activeSelf && Seen(w.actor.position);

    /// <summary>Quota del suolo sotto il punto, cercata dall'alto ma sotto tettoie e tetti.</summary>
    internal static float Ground(float x,float z,float near)
    {
        float y=Canolo.GroundAt(x,z);
        if(Mathf.Abs(near-y)<1.5f) y=Mathf.Max(y,near);
        float ground=Canolo.GroundAt(x,z);
        if(!Physics.Raycast(new Vector3(x,y+1.3f,z),Vector3.down,out var hit,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return ground;
        // non si sale sul giocatore né sugli ingombri (panchine, auto)
        return hit.collider is CharacterController || hit.collider is BoxCollider && hit.point.y-ground>.45f ? ground : hit.point.y;
    }

    void Start()
    {
        current=this;
        people=FindAnyObjectByType<NPCManager>();
        foreach(var v in GameState.Current.Villagers)
        {
            var actor=new GameObject(v.Name).transform;
            actor.SetParent(transform,false);
            var w=new Walk{person=v,actor=actor,figure=VillageFigure.Build(actor.gameObject,v)};
            actor.gameObject.AddComponent<Passante>();
            actor.gameObject.SetActive(false);
            walks.Add(w);
            byId[v.Id]=w;
        }
        gameObject.AddComponent<VillageScenery>();
    }

    void Update()
    {
        if(!WorldAnchors.Player || UIKit.MenuOpen)return;
        var s=GameState.Current;
        var cfg=GlobalConfig.Instance;
        int block=VillageRoutine.Block(cfg.currentHour+cfg.currentMinute/60f);
        int taken=0;
        for(int i=0;i<walks.Count;i++) if(walks[i].person.Taken) taken++;
        int now=((s.Day*16+block+1)*16+taken)*2+(s.Phase==GamePhase.Bar?1:0);
        if(now!=key){ key=now; Replan(s,cfg,block); }

        var player=WorldAnchors.Player.position;
        float hide=cfg.villageHideDistance*cfg.villageHideDistance;
        for(int i=0;i<walks.Count;i++)
        {
            var w=walks[i];
            if(!w.active)continue;
            if(w.person.Taken){ Leave(w); continue; }
            float away=(player-w.actor.position).sqrMagnitude;
            bool shown=away<hide && !InShop(w.person);
            if(w.actor.gameObject.activeSelf!=shown)w.actor.gameObject.SetActive(shown);
            if(w.index>=w.path.Count)
            {
                if(w.spot==null){ Leave(w); continue; }
                w.actor.rotation=Quaternion.RotateTowards(w.actor.rotation,Quaternion.Euler(0,w.spot.Face,0),120*Time.deltaTime);
                continue;
            }
            if(w.spot==null && away>1225){ Leave(w); continue; } // rientra lontano dagli occhi
            var node=w.path[w.index];
            var pos=w.actor.position;
            var delta=new Vector3(node[0]-pos.x,0,node[1]-pos.z);
            if(delta.sqrMagnitude<.01f)
            {
                if(++w.index>=w.path.Count) Arrive(w);
                continue;
            }
            w.actor.rotation=Quaternion.RotateTowards(w.actor.rotation,Quaternion.LookRotation(delta),240*Time.deltaTime);
            var toward=player-pos;
            if(toward.sqrMagnitude<1.1f && Vector3.Dot(delta,toward)>0)continue; // si ferma invece di urtare
            float speed=w.person.Id=="vecchia"||w.person.Id=="parroco"?cfg.villageOldWalkSpeed:cfg.villageWalkSpeed;
            var next=Vector3.MoveTowards(pos,new Vector3(node[0],pos.y,node[1]),speed*Time.deltaTime);
            if(shown) next.y=Ground(next.x,next.z,pos.y);
            w.actor.position=next;
        }
    }

    bool InShop(Villager v)
    {
        if(!people)return false;
        var active=people.Active;
        for(int i=0;i<active.Count;i++) if(active[i] && active[i].V==v)return true;
        return false;
    }

    void Replan(GameState s,GlobalConfig cfg,int block)
    {
        bool bar=s.Phase==GamePhase.Bar;
        available.Clear();
        foreach(var w in walks)
        {
            if(w.person.Taken || bar && BarScene.Has(w.person)){ Leave(w); continue; }
            available.Add(w.person.Id);
        }
        var visits=VillageRoutine.Plan(cfg.villageSeed,s.Day,cfg.currentDayOfWeek,block,available);
        foreach(var w in walks)
        {
            if(!available.Contains(w.person.Id))continue;
            Spot spot=null;
            foreach(var v in visits) if(v.Who==w.person.Id) spot=VillageRoutine.Spots[v.Spot];
            if(spot==null && !w.active || spot!=null && w.active && spot==w.spot)continue;
            Send(w,spot);
        }
    }

    void Send(Walk w,Spot spot)
    {
        var home=VillageRoutine.Spots["casa_"+w.person.Id];
        var from=w.active?w.actor.position:new Vector3(home.X,0,home.Z);
        bool bag=w.spot!=null && w.spot.Act==Gesture.Borsa || spot!=null && spot.Act==Gesture.Borsa; // la spesa si porta anche a casa
        w.spot=spot;
        w.path=VillageRoutine.Path(from.x,from.z,spot!=null?spot.Id:home.Id);
        w.index=0;
        w.figure.Seated=false; w.figure.Partner=null;
        w.figure.Gesto=bag?Gesture.Borsa:Gesture.Nessuno;
        var start=from;
        // tragitti lunghi: se il giocatore non può vederlo, riparte dagli ultimi 20 metri
        var player=WorldAnchors.Player.position;
        if(spot!=null && Flat(from,player)>18)
        {
            float left=20;
            for(int i=w.path.Count-1;i>0;i--)
            {
                var a=new Vector3(w.path[i][0],0,w.path[i][1]);
                var b=new Vector3(w.path[i-1][0],0,w.path[i-1][1]);
                float length=Vector3.Distance(a,b);
                if(length<left){ left-=length; continue; }
                var cut=Vector3.MoveTowards(a,b,left);
                if(Flat(cut,player)>18){ start=cut; w.index=i; }
                break;
            }
        }
        if(!w.active || start!=from)
        {
            start.y=Ground(start.x,start.z,Canolo.GroundAt(start.x,start.z));
            w.actor.position=start;
        }
        w.active=true;
    }

    static float Flat(Vector3 a,Vector3 b){ a.y=b.y; return Vector3.Distance(a,b); }

    void Arrive(Walk w)
    {
        var spot=w.spot;
        if(spot==null)return;
        var f=w.figure;
        f.Seated=spot.Act==Gesture.Siede;
        f.Gesto=!f.Seated?spot.Act
            : spot.Id.StartsWith("tratt") || spot.Id.StartsWith("tavolo") ? Gesture.Beve
            : w.person.Smoker && spot.Id.StartsWith("panchina") ? Gesture.Fuma : Gesture.Siede;
        if(spot.Pair==null)return;
        foreach(var other in walks)
            if(other.active && other.spot!=null && other.spot.Id==spot.Pair && other.index>=other.path.Count)
            {
                f.Partner=other.actor; other.figure.Partner=w.actor;
            }
    }

    void Leave(Walk w)
    {
        if(!w.active)return;
        w.active=false;
        foreach(var other in walks) if(other.figure.Partner==w.actor) other.figure.Partner=null;
        w.actor.gameObject.SetActive(false);
    }
}
