using System.Collections.Generic;
using UnityEngine;

// Visibilità nei corridoi della bottega. Coordinate del layout di WorldBuilder in metri.
// I punti di svolta sono esterni all'ingombro dei mobili più lo spazio delle spalle.
internal sealed class ShopRoute
{
    static readonly Vector3[] corners={
        new Vector3(3.05f,0,2.08f), new Vector3(4.96f,0,2.08f),
        new Vector3(3.05f,0,6.12f), new Vector3(4.96f,0,6.12f),
        new Vector3(2.42f,0,5.72f), new Vector3(3.03f,0,.8f)
    };
    static readonly Bounds[] furniture={
        new Bounds(new Vector3(4,0,4.1f),new Vector3(1.54f,3,3.64f)),
        new Bounds(new Vector3(1.45f,0,3.95f),new Vector3(1.54f,3,3.14f)),
        new Bounds(new Vector3(4.9f,0,1.2f),new Vector3(1.44f,3,1.24f)),
        new Bounds(new Vector3(1.5f,0,1.1f),new Vector3(1.44f,3,2.24f))
    };
    readonly Vector3[] via=new Vector3[2];
    Vector3 destination;
    int index,count;

    IReadOnlyList<(float x,float z)> avoid;

    // clienti fermi o in arrivo: il tratto li scansa, a meno che stiano proprio agli estremi
    static bool Clear(Vector3 from,Vector3 to,IReadOnlyList<(float x,float z)> people=null)
    {
        float length=Vector3.Distance(from,to);
        if(length<.001f) return true;
        var line=new Ray(from,to-from);
        foreach(var box in furniture)
            if(box.IntersectRay(line,out float d) && d<length) return false;
        if(people!=null)
            foreach(var p in people)
            {
                var o=new Vector3(p.x,from.y,p.z);
                if((o-from).sqrMagnitude<.5f || (o-to).sqrMagnitude<.36f) continue;
                var closest=from+line.direction*Mathf.Clamp(Vector3.Dot(o-from,line.direction),0,length);
                if((o-closest).sqrMagnitude<Precedenza.Gap*Precedenza.Gap) return false;
            }
        return true;
    }

    /// <summary>Dove si può mettere il centro di una figura (anche per scartare): fuori dai mobili, nella stanza o nel corridoio della porta.</summary>
    internal static bool Free(float x,float z)
    {
        if(z<-2.4f) return true; // in strada
        if(z<.45f) return x>2.8f && x<3.3f;
        if(x<.3f || x>5.2f || z>7.7f) return false; // a destra c'è la scaffalatura a muro
        foreach(var box in furniture)
            if(Mathf.Abs(x-box.center.x)<box.extents.x+.06f && Mathf.Abs(z-box.center.z)<box.extents.z+.06f) return false; // le mani sporgono
        return true;
    }

    /// <summary>Bloccato: rifà la strada girando attorno alle persone.</summary>
    internal void Avoid(IReadOnlyList<(float x,float z)> people){ avoid=people; destination=Vector3.positiveInfinity; }

    bool Plan(Vector3 from,Vector3 to,IReadOnlyList<(float x,float z)> people)
    {
        index=count=0;
        if(Clear(from,to,people)) return true;
        float best=float.PositiveInfinity;
        foreach(var a in corners)
        {
            if(!Clear(from,a,people)) continue;
            foreach(var b in corners)
            {
                if(!Clear(a,b,people) || !Clear(b,to,people)) continue;
                float length=Vector3.Distance(from,a)+Vector3.Distance(a,b)+Vector3.Distance(b,to);
                if(length>=best) continue;
                best=length;
                via[0]=a;
                via[1]=b;
                count=a==b?1:2;
            }
        }
        if(count>0 || people!=null) return count>0;
        // nessuna strada in due svolte: intanto all'angolo libero più vicino alla meta
        foreach(var a in corners)
        {
            float length=Vector3.Distance(a,to);
            if(length>=best || (a-from).sqrMagnitude<.01f || !Clear(from,a)) continue;
            best=length; via[0]=a; count=1;
        }
        return count>0;
    }

    internal Vector3 Next(Vector3 from,Vector3 to)
    {
        float y=to.y;
        from.y=to.y=0;
        // nuova meta, oppure uno scarto ha portato dove il tratto taglierebbe un mobile
        if(destination!=to || !Clear(from,index<count?via[index]:to))
        {
            destination=to;
            if(avoid==null || !Plan(from,to,avoid)) Plan(from,to,null);
            avoid=null;
        }
        while(index<count && (from-via[index]).sqrMagnitude<.0025f) index++;
        var next=index<count?via[index]:to;
        next.y=y;
        return next;
    }
}
