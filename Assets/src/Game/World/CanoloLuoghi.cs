using System.Collections.Generic;
using UnityEngine;

public static partial class Canolo
{
    static void Luoghi(Transform parent)
    {
        var luoghi = WorldBuilder.Group("Luoghi di Canolo Nuova", parent);
        // Il fronte della bacheca e della cabina guarda a +Z, verso Viale Europa.
        Facciata Punto(string nome, PuntoPaese.Tipo tipo, Vector3 pos, Vector3 size, float offset)
        {
            var t = WorldBuilder.Group(nome, luoghi);
            t.position = pos;
            t.gameObject.AddComponent<PuntoPaese>().tipo = tipo;
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0,size.y/2,offset);
            col.size = size;
            return new Facciata(pos, Vector3.forward);
        }
        void Testo(Facciata f, string testo, float x, float y, float z, float altezza, Color colore)
        {
            var t = WorldBuilder.Group(testo, luoghi);
            t.SetPositionAndRotation(f.P(x,y,z),Quaternion.Euler(0,180,0));
            var label = t.gameObject.AddComponent<TextMesh>();
            label.font = UIKit.DefaultFont;
            label.fontSize = 64;
            label.characterSize = altezza * 10 / 64;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = colore;
            label.text = testo;
            var renderer = t.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = label.font.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        var b = Punto("Bacheca del parco", PuntoPaese.Tipo.Bacheca, new Vector3(-5.4f,Ground(-5.4f,-10.17f)+.15f,-10.17f),
            new Vector3(2.12f,2.14f,.22f),0);
        foreach (int i in new[]{-1,1})
        {
            b.Blocco(legno,i*.93f,1.02f,0,.115f,2.12f,.135f);
            b.Blocco(ferro,i*.93f,.13f,0,.14f,.27f,.16f);
        }
        b.Blocco(verde,0,1.406f,0,2.08f,1.29f,.115f);
        b.Blocco(legno,0,2.1f,0,2.2f,.09f,.42f);
        b.Blocco(ferro,0,2.156f,0,2.23f,.028f,.46f);
        b.Blocco(panna,-.304f,1.32f,.065f,1.32f,.965f,.012f);
        Testo(b,"CANOLO  NUOVA",0,1.93f,.068f,.174f,panna);
        // Pianta locale in scala, con il viale orizzontale. Il visitatore guarda verso -Z.
        Vector3 Carta(float x, float z) => b.P(-.304f-(x-12)*.018f,1.32f-(z+11)*.018f,.075f);
        foreach (Dictionary<string,object> strada in L(lay["strade"]))
        {
            var pts = L(strada["pts"]);
            for (int j=1;j<pts.Count;j++)
            {
                var a = V2(pts[j-1]); var c = V2(pts[j]);
                if (!ClipCarta(ref a,ref c)) continue;
                var u = Carta(a.x,a.y); var v = Carta(c.x,c.y);
                var w = Vector3.Cross(v-u,Vector3.forward).normalized * .022f;
                b.Materiale(legno).Quad(u+w,v+w,v-w,u-w,Vector3.forward);
            }
        }
        void Segno(float x, float z, Color colore, float larghezza)
        {
            b.Blocco(colore,-.304f-(x-12)*.018f,1.32f-(z+11)*.018f,.082f,larghezza,.068f,.008f);
        }
        foreach (Dictionary<string,object> it in L(lay["arredo"]))
        {
            string m = (string)it["m"];
            float x=F(it["x"]), z=F(it["z"]);
            if (x < -19 || x > 43 || z < -34 || z > 12) continue;
            if (m.StartsWith("nuova/casa_")) Segno(x,z+3,legno,.093f);
            if (m=="nuova/chiosco_bar") Segno(x,z-2,rosso,.15f);
            if (m.StartsWith("nuova/parco_giochi")) Segno(x,z,verde,.18f);
            if (m=="nuova/fontana_tettoia") Segno(x,z,verde,.055f);
        }
        Segno(3,2,rosso,.1f);
        Segno(-5.4f,-10.17f,rosso,.052f);
        var ink = new Color(.028f,.023f,.02f);
        Testo(b,"ALIMENTARI",-.15f,.966f,.093f,.076f,ink);
        Testo(b,"PARCO",.106f,1.612f,.093f,.078f,ink);
        Testo(b,"CHIOSCO",-.605f,1.55f,.093f,.078f,ink);
        Testo(b,"VIALE EUROPA",-.675f,1.304f,.093f,.056f,ink);
        Testo(b,"SEI QUI",.176f,1.30f,.093f,.059f,ink);
        for (int i=0;i<2;i++)
        {
            float y=1.57f-i*.5f;
            b.Blocco(panna,.687f,y,.071f,.538f,.438f,.016f);
            b.Blocco(rosso,.687f,y+.185f,.09f,.024f,.024f,.014f);
            Testo(b,i==0 ? "AVVISO" : "MADONNA\nDELLA NEVE",.687f,y+.089f,.092f,.068f,ink);
            for (int j=0;j<4;j++) b.Blocco(legno,.687f,y-.025f-j*.036f,.085f,.2f+.21f*Hash(i,j),.009f,.006f);
        }

        var tel = Punto("Cabina SIP",PuntoPaese.Tipo.Telefono,new Vector3(34,Ground(34,-14.5f)+.04f,-14.5f),
            new Vector3(1.02f,2.38f,1),.47f);
        tel.Blocco(ferro,0,.054f,.47f,1.04f,.108f,1.03f);
        tel.Blocco(verde,0,1.14f,0,1,2.18f,.06f);
        tel.Blocco(rosso,0,2.29f,.47f,1.09f,.265f,1.1f);
        tel.Blocco(ferro,0,2.445f,.47f,1.13f,.052f,1.14f);
        Testo(tel,"S I P",0,2.3f,1.027f,.22f,panna);
        for (int i=-1;i<=1;i+=2)
        {
            foreach (float z in new[]{0f,.47f,.94f}) tel.Blocco(rosso,i*.47f,1.14f,z,.055f,2.16f,.055f);
            tel.Blocco(ferro,i*.47f,.42f,.47f,.04f,.63f,.93f);
            tel.Blocco(rosso,i*.47f,.8f,.47f,.06f,.08f,.98f);
            tel.Blocco(rosso,i*.47f,1.82f,.47f,.06f,.04f,.98f);
        }
        tel.Blocco(ferro,0,1.32f,.17f,.51f,.68f,.27f);
        tel.Blocco(panna,0,1.35f,.31f,.454f,.52f,.035f);
        tel.Blocco(ferro,.086f,1.52f,.34f,.16f,.028f,.032f);
        for(int i=0;i<12;i++) tel.Blocco(ferro,.023f+.059f*(i%3),1.414f-.06f*(i/3),.345f,.047f,.045f,.045f);
        tel.Blocco(rosso,-.14f,1.35f,.373f,.068f,.38f,.072f);
        for(int i=-1;i<=1;i+=2) tel.Blocco(rosso,-.14f,1.35f+i*.17f,.39f,.104f,.084f,.126f);
        tel.Blocco(legno,0,.94f,.205f,.79f,.058f,.42f);
        Testo(tel,"TELEFONO PUBBLICO",0,1.91f,.04f,.075f,panna);

    }

    // Ritaglia un segmento stradale sul rettangolo della pianta prima della proiezione.
    static bool ClipCarta(ref Vector2 a, ref Vector2 b)
    {
        Vector2 d = b-a;
        float start=0, end=1;
        for(int i=0;i<2;i++)
        {
            float min=i==0 ? -22 : -35, max=i==0 ? 46 : 13;
            if(Mathf.Abs(d[i])<.0001f)
            {
                if(a[i]<min || a[i]>max) return false;
                continue;
            }
            float t=(min-a[i])/d[i], u=(max-a[i])/d[i];
            start=Mathf.Max(start,Mathf.Min(t,u));
            end=Mathf.Min(end,Mathf.Max(t,u));
        }
        if(start>=end) return false;
        b=a+d*end;
        a+=d*start;
        return true;
    }
}
