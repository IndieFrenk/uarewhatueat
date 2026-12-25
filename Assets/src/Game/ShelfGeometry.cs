using System.Collections.Generic;
using UnityEngine;

// La scena cotta contiene un unico box per mobile. Lo sostituiamo solo se ci sono ripiani interni.
internal static class ShelfGeometry
{
    internal static void Prepare(Transform[] slots)
    {
        if(slots==null || !WorldAnchors.Register) return;
        var shop=WorldAnchors.Register.parent;
        Physics.SyncTransforms();
        foreach(int id in new[]{0,1,4})
        {
            var t=shop.Find("Ostacolo"+id);
            if(!t || !t.TryGetComponent<BoxCollider>(out var solid)) continue;
            Bounds b=solid.bounds;
            var levels=new HashSet<int>();
            foreach(var slot in slots)
            {
                if(!slot || !b.Contains(slot.position)) continue;
                levels.Add(Mathf.RoundToInt(slot.position.y*100));
                slot.rotation=Quaternion.Euler(0,id==4?0:90,0);
                var outward=id==4 ? Vector3.back : id==1 && slot.position.x>b.center.x ? Vector3.right : Vector3.left;
                ShelfPrice.Create(slot,outward);
            }
            if(levels.Count==0) continue;
            solid.enabled=false;
            void Panel(Vector3 center,Vector3 size)
            {
                var panel=t.gameObject.AddComponent<BoxCollider>();
                panel.center=t.InverseTransformPoint(center);
                panel.size=t.InverseTransformVector(size);
            }
            foreach(int cm in levels)
                Panel(new Vector3(b.center.x,cm*.01f-.018f,b.center.z),new Vector3(b.size.x,.036f,b.size.z));
            var back=b;
            if(id==4)
            {
                back.center+=Vector3.forward*(b.extents.z-.02f);
                back.size=new Vector3(b.size.x,b.size.y,.04f);
            }
            else
            {
                if(id==0) back.center+=Vector3.right*(b.extents.x-.02f);
                back.size=new Vector3(.04f,b.size.y,b.size.z);
            }
            Panel(back.center,back.size);
        }
    }

    internal static Transform Aim(Ray ray,float range,float height)
    {
        Transform best=null;
        float score=.18f*.18f;
        if(WorldAnchors.ShelfSlots==null) return null;
        foreach(var slot in WorldAnchors.ShelfSlots)
        {
            if(!slot) continue;
            var delta=slot.position+Vector3.up*height-ray.origin;
            float depth=Vector3.Dot(delta,ray.direction);
            if(depth<=0 || depth>range) continue;
            float error=(delta-depth*ray.direction).sqrMagnitude;
            if(error>=score) continue;
            score=error;
            best=slot;
        }
        return best;
    }
}
