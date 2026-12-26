using UnityEngine;
using UnityEngine.UI;

// Misure tipografiche sul canvas di riferimento 1600 × 900. Origine locale in alto a sinistra.
internal static class BottegaUI
{
    internal static readonly Color Ink = C(0x242920), Red = C(0x943c2e), Paper = C(0xf1e5c7),
        Petrol = C(0x172b29), Gold = C(0xe4b879), Milk = C(0xfff3d9), Light = C(0xc3ebbe);
    internal static readonly Vector2 TL = new Vector2(0,1), TR = Vector2.one, BL = Vector2.zero,
        BR = new Vector2(1,0), Center = new Vector2(.5f,.5f);

    static Font type, serif;
    static Sprite paper, page;
    static Texture2D fade;
    internal static Font Type => type ? type : type = Font.CreateDynamicFontFromOSFont(
        new[]{"Courier New","Liberation Mono","Menlo","Consolas","Arial"},28);
    internal static Font Serif => serif ? serif : serif = Font.CreateDynamicFontFromOSFont(
        new[]{"Georgia","Liberation Serif","Times New Roman","Arial"},34);

    internal static Color C(int rgb,float alpha=1) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(255*alpha));

    internal static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h,Vector2? pivot=null)
    {
        var r = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        return At(r,x,y,w,h,pivot);
    }

    internal static RectTransform At(RectTransform r,float x,float y,float w,float h,Vector2? pivot=null)
    {
        r.anchorMin=r.anchorMax=r.pivot=pivot??TL;
        r.anchoredPosition=new Vector2(x,-y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }

    internal static Image Box(Transform parent,Color c,float x,float y,float w,float h)
    {
        var img=Rect(parent,"Stampa",x,y,w,h).gameObject.AddComponent<Image>();
        img.color=c;
        img.raycastTarget=false;
        return img;
    }

    internal static Text Print(Transform p,string s,int size,Color c,float x,float y,float w,float h,
        TextAnchor align=TextAnchor.MiddleLeft,Font font=null,bool bold=false)
    {
        var t=UIKit.Label(p,s,size,align);
        At(t.rectTransform,x,y,w,h);
        t.font=font?font:Type;
        t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        t.color=c;
        t.raycastTarget=false;
        t.verticalOverflow=VerticalWrapMode.Truncate;
        return t;
    }

    // Carta termica, bordi dentellati e fibre sottili. Una sola texture condivisa.
    internal static void Sheet(RectTransform root,Color tint,bool torn=true)
    {
        if (!(torn?paper:page))
        {
            const int w=512,h=384;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false) {name="Carta della bottega",wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[w*h];
            var rng=new System.Random(1994);
            for (int j=0;j<h;j++)
            for (int i=0;i<w;i++)
            {
                int edge=Mathf.Abs(i%16-8);
                byte tone=(byte)(rng.Next(240,251)+4*Mathf.PerlinNoise(i*.03f,j*.15f));
                px[j*w+i]=new Color32(tone,tone,tone,(byte)(torn && (j<edge || h-1-j<edge) ? 0 : 255));
            }
            tex.SetPixels32(px); tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,w,h),Center,100,0,SpriteMeshType.FullRect,new Vector4(8,10,8,10));
            if(torn) paper=sprite; else page=sprite;
        }
        var image=root.gameObject.AddComponent<Image>();
        image.sprite=torn?paper:page; image.type=Image.Type.Sliced; image.color=tint; image.raycastTarget=false;
        var shadow=root.gameObject.AddComponent<Shadow>();
        shadow.effectDistance=new Vector2(3,-5);
        shadow.effectColor=C(0x0b0704,.48f);
    }

    // Bordo della visuale sfumato per mantenere il testo leggibile davanti alle finestre.
    internal static void Shade(Transform p,bool top,float height,float opacity)
    {
        if(!fade)
        {
            fade=new Texture2D(1,128,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            for(int i=0;i<128;i++) fade.SetPixel(0,i,new Color(1,1,1,Mathf.Pow(1-i/127f,1.65f)));
            fade.Apply(false,true);
        }
        var r=Rect(p,"Penombra",0,0,0,height,top?TL:BL);
        r.anchorMax=new Vector2(1,top?1:0);
        var image=r.gameObject.AddComponent<RawImage>();
        image.texture=fade;
        if(top) image.uvRect=new Rect(0,1,1,-1);
        image.color=C(0x0e0b09,opacity);
        image.raycastTarget=false;
    }

    internal static T Shadowed<T>(T graphic) where T:Graphic
    {
        var effect=graphic.gameObject.AddComponent<Shadow>();
        effect.effectColor=C(0x070503,.94f);
        effect.effectDistance=new Vector2(1.5f,-2);
        return graphic;
    }

    static Sprite disco, anello;
    /// <summary>Un cerchio pieno (teste, occhi) o il solo bordo (il tasto da tenere).</summary>
    internal static Sprite Tondo(bool bordo=false)
    {
        var gia=bordo?anello:disco;
        if(gia) return gia;
        const int n=128;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
        for(int j=0;j<n;j++) for(int i=0;i<n;i++)
        {
            float d=Vector2.Distance(new Vector2(i+.5f,j+.5f),new Vector2(n/2f,n/2f));
            float a=Mathf.Clamp01(n/2f-d);
            if(bordo) a*=Mathf.Clamp01(d-n*.39f);
            tex.SetPixel(i,j,new Color(1,1,1,a));
        }
        tex.Apply(false,true);
        var s=Sprite.Create(tex,new Rect(0,0,n,n),Center);
        if(bordo) anello=s; else disco=s;
        return s;
    }

    internal static Text Key(Transform p,string key,float x,float y)
    {
        var border=C(0xe4d7b8,.79f);
        Box(p,C(0x161310,.7f),x,y,34,34);
        Box(p,border,x,y,34,2); Box(p,border,x,y+32,34,2);
        Box(p,border,x,y,2,34); Box(p,border,x+32,y,2,34);
        var t=Print(p,key,23,Milk,x+2,y,30,34,TextAnchor.MiddleCenter,Type,true);
        t.resizeTextForBestFit=true; t.resizeTextMinSize=8; t.resizeTextMaxSize=23; // «Spazio», «Maiusc»
        return t;
    }
}
