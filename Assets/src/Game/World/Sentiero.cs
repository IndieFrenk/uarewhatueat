using UnityEngine;
using System.Collections.Generic;

// Raccordo pedonale di gioco di Viale Europa. Punti nel riferimento locale di canolo_nuova.json.
public sealed class Sentiero : MonoBehaviour
{
    static readonly Vector2[] path={
        new Vector2(61.15f,-10.65f), new Vector2(61.15f,-11.65f),
        new Vector2(64,-11.7f), new Vector2(77,-11.7f), new Vector2(81,-19),
        new Vector2(96,-32), new Vector2(103,-39), new Vector2(101,-50),
        new Vector2(94,-63), new Vector2(92,-77), new Vector2(99,-92),
        new Vector2(109,-102), new Vector2(114,-112), new Vector2(119,-114),
        new Vector2(125,-118), new Vector2(126,-124), new Vector2(125,-128), new Vector2(121,-131)
    };

    internal static bool Near(Vector2 p,float margin)
    {
        if(p.x<60-margin || p.x>127+margin || p.y> -10+margin || p.y< -132-margin) return false;
        for(int i=1;i<path.Length;i++)
        {
            var d=path[i]-path[i-1];
            var delta=p-path[i-1];
            float t=Mathf.Clamp01(Vector2.Dot(delta,d)/d.sqrMagnitude);
            if((delta-d*t).sqrMagnitude<margin*margin) return true;
        }
        return false;
    }
    Terrain terrain;
    readonly List<Mesh> meshes=new List<Mesh>();
    Material stone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready+=Build;

    static void Build()
    {
        var area=GameObject.Find("Area giocabile");
        if(!area || !Terrain.activeTerrain || area.GetComponentInChildren<Sentiero>()) return;
        var trail=WorldBuilder.Group("Sentiero della Neve",area.transform).gameObject.AddComponent<Sentiero>();
        trail.terrain=Terrain.activeTerrain;
        trail.Make();
    }

    Vector3 Ground(Vector2 p)
    {
        var v=new Vector3(p.x,0,p.y);
        v.y=terrain.SampleHeight(v)+terrain.transform.position.y+.063f;
        // Il primo tratto raccorda il cordolo. La piazza ha una platea orizzontale.
        v.y+=.087f*Mathf.Clamp01(p.y+11.65f);
        // Il bordo nordovest della platea è a x=79.34, il cordolo raggiunge y=4.76.
        if(p.y> -74) v.y=Mathf.Max(v.y,4.88f-Mathf.Max(0,78.5f-p.x)*.29f);
        return v;
    }

    static Vector2 Side(int i)
    {
        var a=(path[i]-path[Mathf.Max(0,i-1)]).normalized;
        var b=(path[Mathf.Min(path.Length-1,i+1)]-path[i]).normalized;
        var tangent=(a+b).normalized;
        float width=i<2?.62f:i==2?.87f:i==6?2.45f:i==path.Length-1?1.38f:1.13f;
        return new Vector2(-tangent.y,tangent.x)*(width/Vector2.Dot(tangent,i==0?b:a));
    }

    void Make()
    {
        var vertices=new List<Vector3>();
        var uvs=new List<Vector2>();
        var indices=new List<int>();
        var timber=new List<CombineInstance>();
        var sides=new List<CombineInstance>();
        var beam=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var unit=beam.GetComponent<MeshFilter>().sharedMesh;
        DestroyImmediate(beam);
        void Rail(Vector3 a,Vector3 b,float w,float h)
        {
            timber.Add(new CombineInstance { mesh=unit,transform=Matrix4x4.TRS((a+b)*.5f,
                Quaternion.FromToRotation(Vector3.forward,(b-a).normalized),new Vector3(w,h,(b-a).magnitude+.015f)) });
        }
        // Staccionata solo dove il selciato e' rialzato (si cadrebbe); altrove si entra e si esce da ogni lato.
        void Fence(Vector3 a,Vector3 b)
        {
            var diff=b-a;
            var mid=(a+b)*.5f;
            float alto=mid.y-(terrain.SampleHeight(mid)+terrain.transform.position.y);
            sides.Add(new CombineInstance { mesh=unit,transform=Matrix4x4.TRS(mid-Vector3.up*1.2f,
                Quaternion.LookRotation(diff),new Vector3(.14f,2.38f,diff.magnitude+.11f)) });
            if(alto<.35f) return;
            bool parapetto=alto>.66f;
            var barrier=WorldBuilder.Group("Bordo",transform);
            barrier.gameObject.layer=2;
            barrier.SetPositionAndRotation(mid,Quaternion.LookRotation(Vector3.ProjectOnPlane(diff,Vector3.up)));
            var box=barrier.gameObject.AddComponent<BoxCollider>();
            // sotto il selciato rialzato non ci si infila; il parapetto sale di 1,4 m
            box.size=new Vector3(.085f,parapetto?3.6f:2.2f,diff.magnitude+.08f);
            box.center=Vector3.up*(parapetto?.3f:-1.14f);
            if(!parapetto) return;
            Rail(a-Vector3.up*.29f,a+Vector3.up*.91f,.083f,.083f);
            Rail(a+Vector3.up*.78f,b+Vector3.up*.78f,.067f,.097f);
            Rail(a+Vector3.up*.38f,b+Vector3.up*.38f,.051f,.071f);
            Rail(b-Vector3.up*.29f,b+Vector3.up*.91f,.083f,.083f);
        }
        float length=0;
        Vector3 l0=default,r0=default;
        for(int i=1;i<path.Length;i++)
        {
            float segment=Vector2.Distance(path[i-1],path[i]);
            int spans=Mathf.CeilToInt(segment/2.5f);
            for(int j=i==1?0:1;j<=spans*4;j++)
            {
                float t=j/(4f*spans);
                Vector2 center=Vector2.Lerp(path[i-1],path[i],t);
                Vector2 side=Vector2.Lerp(Side(i-1),Side(i),t);
                Vector3 l=Ground(center+side),r=Ground(center-side);
                int n=vertices.Count;
                vertices.Add(l); vertices.Add(r);
                uvs.Add(new Vector2(0,length+t*segment));
                uvs.Add(new Vector2(side.magnitude*2,length+t*segment));
                if(n>0) indices.AddRange(new[]{n-2,n,n-1,n,n+1,n-1});
                if(j%4!=0) continue;
                if(n>0) { Fence(l0,l); Fence(r0,r); }
                l0=l; r0=r;
            }
            length+=segment;
        }
        var paving=new Mesh{name="Selciato del sentiero"};
        paving.SetVertices(vertices); paving.SetUVs(0,uvs); paving.SetTriangles(indices,0); paving.RecalculateNormals();
        meshes.Add(paving);
        stone=new Material(WorldBuilder.Mat(new Color(.54f,.5f,.44f))) {
            mainTexture=Resources.Load<Texture2D>("Models/v4/texture/selciato") };
        gameObject.AddComponent<MeshFilter>().sharedMesh=paving;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=stone;
        gameObject.AddComponent<MeshCollider>().sharedMesh=paving;
        var fence=new Mesh{name="Staccionata"};
        fence.CombineMeshes(timber.ToArray());
        meshes.Add(fence);
        var rails=WorldBuilder.Group("Castagno",transform).gameObject;
        rails.AddComponent<MeshFilter>().sharedMesh=fence;
        rails.AddComponent<MeshRenderer>().sharedMaterial=WorldBuilder.Mat(new Color(.29f,.22f,.155f));
        var footing=new Mesh{name="Spallette"};
        footing.CombineMeshes(sides.ToArray());
        meshes.Add(footing);
        var wall=WorldBuilder.Group("Spallette",transform).gameObject;
        wall.AddComponent<MeshFilter>().sharedMesh=footing;
        wall.AddComponent<MeshRenderer>().sharedMaterial=WorldBuilder.Mat(new Color(.33f,.31f,.29f));
        Board(new Vector2(60.32f,-10.42f),Vector3.forward,"MADONNA DELLA NEVE\nPANIFICIO",PuntoPaese.Tipo.Sentiero);
        Board(path[6]+new Vector2(1.7f,0),Vector3.left,"MADONNA DELLA NEVE",PuntoPaese.Tipo.Chiesa);
        Board(path[path.Length-1]+new Vector2(-.52f,-.39f),new Vector3(1,0,.75f),"PANE AMORE E FANTASIA",PuntoPaese.Tipo.Forno);
        foreach(int i in new[]{3,5,7,9,11,13,15})
            Lantern(path[i]+Side(i),i==7);
    }

    void Lantern(Vector2 point,bool flicker)
    {
        var basePos=Ground(point);
        void Piece(string name,float y,float width,float height,Color color,bool lamp=false)
        {
            var g=WorldBuilder.Box(name,transform,basePos+Vector3.up*y,new Vector3(width,height,width),color,lamp);
            DestroyImmediate(g.GetComponent<Collider>());
        }
        Piece("Montante",1.25f,.095f,2.62f,BottegaUI.Ink);
        Piece("Ferro",2.57f,.24f,.08f,BottegaUI.Ink);
        Piece("Vetro opalino",2.76f,.19f,.32f,new Color(.73f,.56f,.31f),true);
        Piece("Cappello",2.94f,.32f,.06f,BottegaUI.Ink);
        var bulb=WorldBuilder.Group("Lanterna",transform);
        bulb.position=basePos+Vector3.up*2.7f;
        var light=bulb.gameObject.AddComponent<Light>();
        light.type=LightType.Point;
        light.color=new Color(1,.74f,.43f);
        light.range=11;
        light.intensity=8;
        bulb.gameObject.AddComponent<StreetLamp>().flicker=flicker;
    }

    void Board(Vector2 at,Vector3 normal,string title,PuntoPaese.Tipo tipo)
    {
        var p=WorldBuilder.Group(title,transform);
        p.SetPositionAndRotation(Ground(at),Quaternion.LookRotation(-normal));
        void Part(string label,Vector3 pos,Vector3 size,Color color)
        {
            var obj=WorldBuilder.Box(label,p,p.TransformPoint(pos),size,color);
            obj.transform.rotation=p.rotation;
            obj.AddComponent<PuntoPaese>().tipo=tipo;
        }
        Part("Palo",new Vector3(0,.69f,0),new Vector3(.09f,1.52f,.09f),BottegaUI.Ink);
        Part("Tabella",new Vector3(0,1.44f,-.065f),new Vector3(1.28f,.36f,.058f),BottegaUI.Petrol);
        if(tipo!=PuntoPaese.Tipo.Sentiero)
        {
            Part("Foglio",new Vector3(0,1.12f,-.056f),new Vector3(.21f,.295f,.007f),BottegaUI.Paper);
            Part("Puntina",new Vector3(0,1.235f,-.064f),new Vector3(.018f,.018f,.01f),BottegaUI.Red);
            for(int i=0;i<7;i++)
                Part("Riga",new Vector3(-.013f*(i%3),1.19f-i*.029f,-.061f),
                    new Vector3(.16f-.026f*(i%3),i==0?.009f:.004f,.002f),BottegaUI.Ink);
        }
        var tm=WorldBuilder.Group("Scritta",p).gameObject.AddComponent<TextMesh>();
        tm.transform.localPosition=new Vector3(0,1.44f,-.1f);
        tm.transform.localRotation=Quaternion.identity;
        tm.font=UIKit.DefaultFont;
        Testo.Apply(tm);
        tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
        tm.fontSize=64; tm.characterSize=.013f; tm.text=title; tm.color=BottegaUI.Paper;
    }

    void OnDestroy()
    {
        foreach(var mesh in meshes) if(mesh) Destroy(mesh);
        if(stone) Destroy(stone);
    }
}
