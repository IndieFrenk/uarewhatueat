using UnityEngine;
using System.Collections.Generic;

public sealed class VillageDay : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()=>GameBootstrap.Ready+=()=>new GameObject("Vita del paese").AddComponent<VillageDay>();
    class Walk
    {
        public Villager person;
        public Transform actor;
        public Vector3[] stops;
        public int index;
        public float wait;
    }
    readonly List<Walk> walks=new List<Walk>();
    NPCManager people;

    void Start()
    {
        people=FindAnyObjectByType<NPCManager>();
        var s=GameState.Current;
        var residents=s.Villagers.FindAll(x=>x.Id!="parroco" && !x.Taken);
        void Add(Villager v,params Vector3[] stops)
        {
            if(v==null || v.Taken)return;
            var actor=new GameObject(v.Name).transform;
            actor.SetParent(transform,false);
            actor.position=stops[0];
            VillageFigure.Build(actor.gameObject,v);
            walks.Add(new Walk{person=v,actor=actor,stops=stops,wait=Time.time+2+walks.Count});
        }
        Add(s.Villagers.Find(v=>v.Id=="parroco"),new Vector3(103,5.1f,-39),new Vector3(102,5.1f,-44),new Vector3(101,5.1f,-50));
        if(residents.Count>0)Add(residents[s.Day%residents.Count],new Vector3(26,-.08f,-12),new Vector3(27,-.08f,-11),new Vector3(33,-.08f,-11),new Vector3(34,-.08f,-12.9f),new Vector3(33,-.08f,-11));
        if(residents.Count>1)Add(residents[(s.Day+1)%residents.Count],new Vector3(5,0,-3.3f),new Vector3(12,0,-3.3f),new Vector3(21,0,-3.3f),new Vector3(12,0,-3.3f));
    }

    void Update()
    {
        if(!people || !WorldAnchors.Player || UIKit.MenuOpen)return;
        var s=GameState.Current;
        foreach(var w in walks)
        {
            bool church=w.person.Id=="parroco";
            bool present=!w.person.Taken && !people.Active.Exists(c=>c && c.V==w.person) &&
                (church?s.Phase!=GamePhase.Lunch:GlobalConfig.Instance.currentHour<19) &&
                (WorldAnchors.Player.position-w.actor.position).sqrMagnitude<10000;
            if(w.actor.gameObject.activeSelf!=present)w.actor.gameObject.SetActive(present);
            if(!present || Time.time<w.wait)continue;
            var goal=w.stops[w.index];
            var delta=goal-w.actor.position;
            if(delta.sqrMagnitude<.005f){
                w.index=(w.index+1)%w.stops.Length;
                w.wait=Time.time+(church?8:4)+(s.Day+w.index)%4;
                continue;
            }
            w.actor.rotation=Quaternion.RotateTowards(w.actor.rotation,Quaternion.LookRotation(delta),155*Time.deltaTime);
            var toward=WorldAnchors.Player.position-w.actor.position;
            if(toward.sqrMagnitude<1.1f && Vector3.Dot(delta,toward)>0)continue;
            w.actor.position=Vector3.MoveTowards(w.actor.position,goal,(church?.61f:.94f)*Time.deltaTime);
        }
    }
}
