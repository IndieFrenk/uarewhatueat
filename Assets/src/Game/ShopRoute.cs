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

    static bool Clear(Vector3 from,Vector3 to)
    {
        var line=new Ray(from,to-from);
        float length=Vector3.Distance(from,to);
        if(length<.001f) return true;
        foreach(var box in furniture)
            if(box.IntersectRay(line,out float d) && d<length) return false;
        return true;
    }

    internal Vector3 Next(Vector3 from,Vector3 to)
    {
        float y=to.y;
        from.y=to.y=0;
        if(destination!=to)
        {
            destination=to;
            index=count=0;
            if(!Clear(from,to))
            {
                float best=float.PositiveInfinity;
                foreach(var a in corners)
                {
                    if(!Clear(from,a)) continue;
                    foreach(var b in corners)
                    {
                        if(!Clear(a,b) || !Clear(b,to)) continue;
                        float length=Vector3.Distance(from,a)+Vector3.Distance(a,b)+Vector3.Distance(b,to);
                        if(length>=best) continue;
                        best=length;
                        via[0]=a;
                        via[1]=b;
                        count=a==b?1:2;
                    }
                }
            }
        }
        while(index<count && (from-via[index]).sqrMagnitude<.0025f) index++;
        var next=index<count?via[index]:to;
        next.y=y;
        return next;
    }
}
