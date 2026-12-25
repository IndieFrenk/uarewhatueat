using UnityEngine;
using System.Collections.Generic;

// Le radure, i fabbricati e le strade sono già esclusi dalla distribuzione dei pini.
public sealed class Understory : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()=>GameBootstrap.Ready+=()=>new GameObject("Sottobosco").AddComponent<Understory>();
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly List<Vector3> verts=new List<Vector3>();
    readonly List<int> tris=new List<int>();
    readonly Material[] colors=new Material[4];

    void Start()
    {
        if(!Terrain.activeTerrain || !Canolo.Layout().TryGetValue("alberi",out var trees))return;
        int[] tones={0x394324,0x596136,0x283b25,0x635539};
        for(int i=0;i<4;i++) colors[i]=WorldBuilder.Mat(BottegaUI.C(tones[i]));
        // Modelli condivisi. La distanza dalla camera decide quali celle materializzare.
        Fern(true);Fern(false);Grass();
        foreach(var entry in (List<object>)trees)
        {
            var a=(List<object>)entry;
            var p=new Vector2((float)(double)a[0],(float)(double)a[1]);
            if(Mathf.Abs(p.x)>160 || p.y< -160 || p.y>110)continue;
            var k=Vector2Int.FloorToInt(p/10);
            if(!cells.TryGetValue(k,out var cell))cells[k]=cell=new Cell();
            cell.pines.Add(p);
        }
    }
    void Blade(Vector3 a,Vector3 b,Vector3 w)
    {
        int n=verts.Count;
        verts.Add(a-w);verts.Add(a+w);verts.Add(b);
        tris.Add(n);tris.Add(n+1);tris.Add(n+2);
        tris.Add(n+3);tris.Add(n+5);tris.Add(n+4);
        verts.Add(a-w);verts.Add(a+w);verts.Add(b);
    }
    void Finish()
    {
        var m=new Mesh();
        m.SetVertices(verts);m.SetTriangles(tris,0);m.RecalculateNormals();
        meshes.Add(m);verts.Clear();tris.Clear();
    }
    void Fern(bool close)
    {
        for(int j=0;j<(close?8:5);j++)
        {
            Vector3 dir=Quaternion.Euler(0,137.51f*j,0)*Vector3.forward;
            Vector3 side=Vector3.Cross(Vector3.up,dir);
            float h=.34f+.09f*(j%3);
            Vector3 Tip(float t)=>dir*t*.54f+Vector3.up*(h*Mathf.Sin(2.33f*t)-.035f);
            if(!close){Blade(Tip(0),Tip(.7f),side*.053f);Blade(Tip(.55f),Tip(1),side*.08f);continue;}
            for(int i=0;i<10;i++)
            {
                float t=i*.1f;
                Blade(Tip(t),Tip(t+.13f),side*.012f);
                if(i<2)continue;
                for(int sign=-1;sign<=1;sign+=2)
                    Blade(Tip(t),Tip(t+.13f)+side*sign*(1.15f-t)*.15f,(Tip(t+.05f)-Tip(t))*.69f);
            }
        }
        Finish();
    }
    void Grass()
    {
        for(int i=0;i<15;i++){
            Vector3 d=Quaternion.Euler(0,i*137.5f,0)*Vector3.right;
            Blade(d*.085f-Vector3.up*.03f,d*(.15f+i*.006f)+Vector3.up*(.15f+i%4*.052f),Vector3.Cross(d,Vector3.up)*.017f);
        }
        Finish();
    }
    class Cell
    {
        public List<Vector2> pines=new List<Vector2>();
        public GameObject root;
        public int lod;
    }
    readonly Dictionary<Vector2Int,Cell> cells=new Dictionary<Vector2Int,Cell>();
    float next;
    void Update()
    {
        if(Time.time<next || !WorldAnchors.Player)return;
        next=Time.time+.35f;
        var pos=WorldAnchors.Player.position;
        foreach(var pair in cells)
        {
            var cell=pair.Value;
            float d=Vector2.Distance(new Vector2(pos.x,pos.z),(Vector2)pair.Key*10+Vector2.one*5);
            int lod=d<19?2:d<47?1:0;
            if(cell.lod==lod)continue;
            if(cell.root){Release(cell.root);cell.root.SetActive(false);Destroy(cell.root);}
            cell.lod=lod;
            if(lod!=0)Grow(cell,pair.Key);
        }
    }
    void Grow(Cell cell,Vector2Int key)
    {
        var terrain=Terrain.activeTerrain;
        var rng=new System.Random(key.x*73856093 ^ key.y*19349663);
        float R()=>(float)rng.NextDouble();
        cell.root=new GameObject("Felci "+key);
        cell.root.transform.SetParent(transform,false);
        var batches=new List<CombineInstance>[4];
        for(int i=0;i<4;i++)batches[i]=new List<CombineInstance>();
        foreach(var pine in cell.pines)
        for(int j=0;j<10;j++)
        {
            float angle=R()*6.283f;
            var p=pine+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*(.45f+R()*.8f);
            float size=.53f+R()*.8f;
            bool fern=j<3;
            int color=rng.Next(fern?3:4);
            if((cell.lod==1 && !fern) || Sentiero.Near(p,2.1f))continue;
            var v=new Vector3(p.x,0,p.y);
            v.y=terrain.SampleHeight(v)+terrain.transform.position.y;
            batches[color].Add(new CombineInstance{mesh=meshes[fern?2-cell.lod:2],transform=Matrix4x4.TRS(v,Quaternion.Euler(0,angle*57,0),Vector3.one*size)});
        }
        for(int i=0;i<4;i++)
        {
            if(batches[i].Count==0)continue;
            var g=WorldBuilder.Group("Fronda",cell.root.transform).gameObject;
            var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.CombineMeshes(batches[i].ToArray());
            g.AddComponent<MeshFilter>().sharedMesh=m;
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=colors[i];
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    static void Release(GameObject root)
    {
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))Destroy(f.sharedMesh);
    }
    void OnDestroy()
    {
        foreach(var c in cells.Values)if(c.root)Release(c.root);
        foreach(var m in meshes)Destroy(m);
    }
}
