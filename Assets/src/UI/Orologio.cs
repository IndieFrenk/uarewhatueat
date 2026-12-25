using UnityEngine;
using UnityEngine.UI;

// Display a sette segmenti. Una sola mesh, aggiornata al cambio del minuto.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class Orologio : MaskableGraphic
{
    static readonly byte[] cifre={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f};
    int minute=-1;
    public void SetTime(int h,int m)
    {
        if (minute==60*h+m) return;
        minute=60*h+m;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r=rectTransform.rect;
        void Bar(float x,float y,float dx,float dy,bool lit)
        {
            var a=new Vector2(r.xMin+x,r.yMax-y);
            var d=new Vector2(dx,-dy);
            var u=d.normalized*2.15f;
            var v=new Vector2(-u.y,u.x);
            if(!lit) return;
            var col=color;
            int k=vh.currentVertCount;
            void V(Vector2 p) => vh.AddVert(p,col,Vector2.zero);
            V(a); V(a+u+v); V(a+d-u+v); V(a+d); V(a+d-u-v); V(a+u-v);
            for (int i=1;i<=4;i++) vh.AddTriangle(k,k+i,k+i+1);
        }
        int hour=Mathf.Max(0,minute)/60, min=Mathf.Max(0,minute)%60;
        for(int i=0;i<4;i++)
        {
            int mask=cifre[i==0?hour/10:i==1?hour%10:i==2?min/10:min%10];
            float x=3+27*i+(i>=2?12:0);
            Bar(x+1,3,18,0,(mask&1)!=0);
            Bar(x+20,4,0,18,(mask&2)!=0);
            Bar(x+20,24,0,18,(mask&4)!=0);
            Bar(x+1,43,18,0,(mask&8)!=0);
            Bar(x,24,0,18,(mask&16)!=0);
            Bar(x,4,0,18,(mask&32)!=0);
            Bar(x+1,23,18,0,(mask&64)!=0);
        }
        Bar(59,10,0,6,true); Bar(59,30,0,6,true);
    }
}
