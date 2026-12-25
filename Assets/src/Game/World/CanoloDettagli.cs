using UnityEngine;

// Arredi fusi nelle mesh del paese. Coordinate locali in metri, z positivo verso la strada.
public static partial class Canolo
{
    static readonly Color ferro = new Color(.15f,.17f,.16f), legno = new Color(.38f,.26f,.18f),
        cotto = new Color(.55f,.26f,.16f), panna = new Color(.78f,.73f,.59f),
        verde = new Color(.18f,.31f,.23f), rosso = new Color(.52f,.13f,.10f);

    class Facciata
    {
        readonly Vector3 origine, destra, fuori;
        public Facciata(Vector3 pos, Vector3 normale)
        {
            origine = pos;
            fuori = normale.normalized;
            destra = Vector3.Cross(fuori, Vector3.up);
        }

        public Vector3 P(float x, float y, float z) => origine + destra*x + Vector3.up*y + fuori*z;
        public MB Materiale(Color c) => M(c, origine.x, origine.z);

        public void Blocco(Color c, float x, float y, float z, float w, float h, float d)
        {
            var m = Materiale(c);
            var p = P(x,y,z);
            var a = destra * (w/2);
            var b = Vector3.up * (h/2);
            var f = fuori * (d/2);
            void Lato(Vector3 n, Vector3 u, Vector3 v) =>
                m.Quad(p+n-u-v, p+n+u-v, p+n+u+v, p+n-u+v, n);
            Lato(a,b,f); Lato(-a,b,f); Lato(b,a,f); Lato(-b,a,f); Lato(f,a,b); Lato(-f,a,b);
        }

        public void Vaso(float x, float y, float z, int seed)
        {
            const int lati = 9;
            var p = P(x,y,z);
            var vaso = Materiale(cotto);
            var foglie = Materiale(verde);
            var terra = Materiale(ferro);
            Vector3 R(int i) => Quaternion.Euler(0, i*360f/lati, 0) * Vector3.right;
            var alto = p + Vector3.up*.29f;
            for (int i = 0; i < lati; i++)
            {
                var a = R(i); var b = R(i+1);
                var u = alto + a*.19f; var v = alto + b*.19f;
                vaso.Quad(p+a*.12f, p+b*.12f, v, u, a+b);
                vaso.Quad(u, v, v+Vector3.up*.04f, u+Vector3.up*.04f, a+b);
                terra.Tri(alto, u, v, Vector3.up);
                var punta = alto + a*.23f + Vector3.up*(.12f+.32f*Hash(seed,i));
                var lato = Vector3.Cross(a,Vector3.up)*.055f;
                foglie.Tri(alto-lato,alto+lato,punta,Vector3.up);
                foglie.Tri(alto-lato,alto+lato,punta,Vector3.down);
                if (i%3 == 0 && seed%2 == 0)
                    Blocco(rosso, x + Vector3.Dot(punta-p,destra), y + punta.y-p.y, z + Vector3.Dot(punta-p,fuori), .065f,.052f,.065f);
            }
        }

        public void Sedia(float x, float y)
        {
            foreach (int i in new[]{-1,1})
            {
                Blocco(legno,x+i*.18f,y+.43f,.16f,.045f,.86f,.045f);
                Blocco(legno,x+i*.18f,y+.21f,.51f,.045f,.42f,.045f);
                Blocco(legno,x+i*.18f,y+.16f,.335f,.03f,.035f,.35f);
            }
            for (int k=0;k<4;k++) Blocco(legno,x,y+.44f,.20f+.097f*k,.43f,.035f,.089f);
            for (int k=0;k<2;k++) Blocco(verde,x,y+.67f+.13f*k,.17f,.405f,.09f,.035f);
        }

        public void Cassetta(float x, float y)
        {
            for (int i=-1;i<=1;i+=2)
            {
                for (int j=-1;j<=1;j+=2) Blocco(legno,x+i*.26f,y+.14f,.33f+j*.16f,.042f,.28f,.042f);
                for (int k=0;k<3;k++)
                {
                    Blocco(legno,x,y+.05f+.095f*k,.33f+i*.19f,.58f,.075f,.024f);
                    Blocco(legno,x+i*.29f,y+.05f+.095f*k,.33f,.02f,.075f,.38f);
                }
            }
            Blocco(ferro,x,y+.025f,.33f,.54f,.03f,.35f);
        }
    }

    static void CaseViale(string nome, Vector3 pos, Quaternion rot)
    {
        float dx;
        if (nome == "nuova/casa_ocra") dx = 2.3f;
        // Il primo ingresso è occupato da bancale, cartoni e assi del modello.
        else if (nome == "nuova/casa_grigia")
        {
            Ingresso(pos + rot * Vector3.right * .525f, rot * Vector3.back, 1, true);
            return;
        }
        else
        {
            const string prefix = "nuova/casa_schiera_";
            if (!nome.StartsWith(prefix)) return;
            int modello = nome[prefix.Length] - '0';
            dx = (modello == 2 || modello == 5 || modello == 0 ? -1 : 1) * (modello >= 4 ? 1.55f : 1.75f);
        }
        Ingresso(pos + rot * Vector3.right * dx, rot * Vector3.back, dx > 0 ? -1 : 1, true);
    }

    static void Ingresso(Vector3 pos, Vector3 normal, int lato, bool viale)
    {
        var f = new Facciata(pos, normal);
        int seed = Mathf.RoundToInt((pos.x+600)*73 + pos.z*131);
        float x = lato * (viale ? 1.48f : .98f);
        float y = viale ? 0 : Ground(pos.x, pos.z) - pos.y;
        // Cassette con sportellino, feritoia e targhetta, ordinate sotto il civico.
        float posta = viale ? lato*1.20f : (Hash(seed,32) > .5f ? 1 : -1)*.85f;
        float h = viale ? 1.18f : .68f;
        f.Blocco(seed%3 == 0 ? rosso : verde,posta,h,.101f,.30f,.35f,.13f);
        f.Blocco(ferro,posta,h+.095f,.17f,.235f,.029f,.016f);
        f.Blocco(panna,posta,h-.035f,.17f,.145f,.046f,.013f);
        f.Blocco(ferro,posta,h+.18f,.112f,.34f,.03f,.17f);
        if (Hash(seed,33) > .62f) f.Blocco(panna,posta,h+.068f,.19f,.184f,.049f,.018f);

        if (viale || Mathf.Abs(y) < .12f)
        {
            // Le soglie in pietra sporgono fino a 50 cm dal fronte.
            f.Blocco(ferro,0,y+.012f,.75f,.81f,.024f,.43f);
            f.Blocco(legno,0,y+.027f,.75f,.75f,.009f,.37f);
            for (int k=-1;k<=1;k++) f.Blocco(ferro,k*.246f,y+.034f,.75f,.019f,.007f,.36f);
        }
        var piede = f.P(x,0,.33f);
        if (!viale) y = Ground(piede.x,piede.z)-pos.y;
        int tipo = Mathf.FloorToInt(Hash(seed,35)*4);
        if (tipo == 0) f.Sedia(x,y);
        else if (tipo == 1)
        {
            f.Cassetta(x,y);
            if (seed%2 == 0) f.Cassetta(x,y+.28f);
        }
        else f.Vaso(x,y,.32f,seed);
        if (viale)
        {
            if (tipo != 2) f.Vaso(x+lato*.63f,0,.33f,seed+1);
            // Piccolo citofono a pulsanti con griglia metallica.
            float cit = lato*.97f;
            f.Blocco(ferro,cit,1.36f,.065f,.105f,.205f,.075f);
            for (int i=0;i<4;i++) f.Blocco(panna,cit,1.38f+.015f*i,.106f,.07f,.005f,.008f);
            f.Blocco(panna,cit,1.31f,.108f,.045f,.023f,.015f);
        }
    }
}
