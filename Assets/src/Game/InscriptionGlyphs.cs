using UnityEngine;
using UnityEngine.UI;

internal static class InscriptionGlyphs
{
    // Segni originali su griglia 5×7, uno per lettera di "NOCMESTIBL". Tutti simmetrici, con archi e punti:
    // i primi, a uncini, sulla fronte ricordavano simboli nazisti. Non usare forme rotanti a bracci piegati.
    const string Code="NON COMMESTIBILE";
    static readonly string[] Runes={
        "01110/10001/10101/00100/00100/00000/00100",
        "00100/01010/10001/10101/10001/01010/00100",
        "10001/10001/01110/00100/01110/00000/00100",
        "01010/10101/10101/10001/01110/00000/01010",
        "00100/00000/01110/10001/10101/10001/00000",
        "10001/01010/00100/00000/00100/01010/10001",
        "01110/10001/00000/01110/10001/00000/00100",
        "00100/00100/00000/01010/00000/00100/00100",
        "01110/10101/01110/00000/01110/10001/01110",
        "10001/11011/01010/01010/00100/00100/00100"
    };
    static Texture2D ink;
    static Material material;
    static Texture2D Ink
    {
        get
        {
            if(ink) return ink;
            ink=new Texture2D(Code.Length*7,9,TextureFormat.RGBA32,false)
                { filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Scritta sulle fronti" };
            var pixels=new Color32[ink.width*ink.height];
            for(int i=0;i<Code.Length;i++)
            {
                int k="NOCMESTIBL".IndexOf(Code[i]);
                if(k<0) continue;
                for(int y=0;y<7;y++) for(int x=0;x<5;x++)
                    if(Runes[k][6*y+x]=='1') pixels[(7-y)*ink.width+i*7+x+1]=Color.white;
            }
            ink.SetPixels32(pixels); ink.Apply(false,true);
            return ink;
        }
    }

    internal static void Forehead(Transform parent)
    {
        if(!material) material=new Material(Shader.Find("Sprites/Default"))
            { mainTexture=Ink,color=BottegaUI.C(0x410d11) };
        // Tre glifi centrali, su un velo che segue la curva della fronte (il giunto sta a y .192, z .121).
        if(!shortMesh)
        {
            const int n=8, m=3;
            var v=new Vector3[(n+1)*(m+1)]; var uv=new Vector2[v.Length]; var tri=new int[n*m*6];
            for(int i=0,t=0;i<=n;i++) for(int k=0;k<=m;k++)
            {
                float x=(.5f-(float)i/n)*.112f, y=((float)k/m-.5f)*.044f;
                int j=i*(m+1)+k;
                v[j]=new Vector3(x,y,Viso.FronteZ(x,.192f+y)+.002f-.121f);
                uv[j]=new Vector2(3f/Code.Length*i/n,(float)k/m);
                if(i==n || k==m) continue;
                foreach(int q in new[] { j,j+1,j+m+1,j+1,j+m+2,j+m+1 }) tri[t++]=q;
            }
            shortMesh=new Mesh { name="Segno in fronte",vertices=v,uv=uv,triangles=tri };
            shortMesh.RecalculateNormals(); shortMesh.RecalculateBounds();
        }
        var go=new GameObject("Segno",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        go.GetComponent<MeshRenderer>().sharedMaterial=material;
        go.GetComponent<MeshFilter>().sharedMesh=shortMesh;
    }
    static Mesh shortMesh;

    internal static void Notebook(Text copy,bool partial)
    {
        float size=copy.fontSize;
        float start=partial?4f/Code.Length:0;
        var line=BottegaUI.Rect(copy.transform,"Alfabeto",partial?size*6:0,size*2.35f,
            size*16*(1-start),size*1.35f).gameObject.AddComponent<RawImage>();
        line.texture=Ink;
        line.uvRect=new Rect(start,0,1-start,1);
        line.raycastTarget=false;
        line.color=BottegaUI.Red;
    }
}
