using System;
using System.Collections.Generic;
using System.Numerics;

// La testa: una sola superficie scolpita per persona (cranio, orbite, naso, labbra, mascella), con sopracciglia,
// baffi e rughe legati ai suoi triangoli, più capelli e cappelli costruiti come gusci sullo stesso cranio.
// Niente UnityEngine: la usa anche tools/Anteprima. Spazio del giunto "testa" (prima di Larga e Lunga).
public sealed class Viso
{
    /// <summary>Centro dell'occhio (giunto "occhio"): il bulbo ha raggio Raggio * OcchioG.</summary>
    public const float OcchioY = .14f, Raggio = .024f;
    public static float OcchioZ(Aspetto a) => .1105f - Raggio * a.OcchioG;

    public int[] Colori;
    public int[][] Tri;
    /// <summary>Vertici della maglia: è la misura del vettore da passare a Posa.</summary>
    public int Vertici => corpo + extra.Count + legati.Count;

    // ---------------- righe e colonne della griglia ----------------
    // Righe dal collo al vertice; colonne da 0 (naso) a 11 (nuca), negative a sinistra.
    // Sul viso le righe seguono labbra e palpebre, dietro si fondono: pochi triangoli dove non serve.
    const int Righe = 25, Giro = 22;
    const int Solco = 4, LabbroGiu = 5, BoccaGiu = 6, BoccaSu = 7, LabbroSu = 8, Base = 9, PuntaGiu = 10, PuntaSu = 11, Dorso = 12,
        Borsa = 13, CiglioGiu = 14, CiglioSu = 15, Piega = 16, Arcata = 17, Fronte = 18, Polo = 24;
    static readonly int[] dietro = { 0, 1, 3, 3, 3, 6, 6, 6, 6, 9, 9, 12, 12, 12, 15, 15, 15, 18, 18, 20, 20, 22, 22, 23, 24 };
    static readonly float[] altezze = { .026f, .014f, .023f, .037f, .0515f, .0562f, .0625f, .0625f, .0692f, .084f, .096f, .107f, .1185f, .129f,
        .134f, .147f, .155f, .1665f, .184f, .204f, .225f, .246f, .267f, .285f, .297f };

    readonly Aspetto a;
    readonly float bw, ew, su, giu; // mezza bocca, mezzo occhio, apertura delle palpebre
    readonly int[,] indice = new int[Righe, Giro];
    readonly List<Vector3> fermi = new List<Vector3>();
    readonly List<(int r, int c)> dove = new List<(int, int)>();
    int corpo;
    // vertici in più fermi (orecchie) e vertici legati a un triangolo della pelle: (tre vertici, due pesi, quanto sporgono)
    readonly List<Vector3> extra = new List<Vector3>();
    readonly List<(int i, int j, int k, float u, float v, float fuori)> legati = new List<(int, int, int, float, float, float)>();
    readonly List<int> pelle = new List<int>();
    readonly List<(int i, int su, int giu)> fianchi = new List<(int, int, int)>(); // dove i triangoli sono lunghi e stretti le normali si mediano
    readonly SortedDictionary<int, List<int>> facce = new SortedDictionary<int, List<int>>();
    // bocca e ciglia si ricavano dai bordi ogni volta
    int cavo, ciglia;

    static readonly Dictionary<string, Viso> fatte = new Dictionary<string, Viso>();
    public static Viso Di(string id, bool bambino)
    {
        string k = id + (bambino ? "*" : "");
        if (!fatte.TryGetValue(k, out var t)) fatte[k] = t = new Viso(id, Aspetto.Per(id, bambino), bambino);
        return t;
    }

    static float G(float x) => (float)Math.Exp(-x * x);
    static float M(float k) => k <= 0 ? 0 : k >= 1 ? 1 : k * k * (3 - 2 * k);
    static float L(float a, float b, float k) => a + (b - a) * k;
    static float Rad(float gradi) => gradi * .0174533f;
    static int Misto(int a, int b, float k)
    {
        int C(int s) => (int)((a >> s & 255) * (1 - k) + (b >> s & 255) * k);
        return C(16) << 16 | C(8) << 8 | C(0);
    }

    // ---------------- cranio ----------------

    // altezza, mezza larghezza (la mascella la decide la persona), davanti, dietro
    static readonly float[] py = { .012f, .024f, .038f, .06f, .09f, .12f, .15f, .18f, .21f, .235f, .26f, .28f, .292f, .297f };
    static readonly float[] pf = { .088f, .102f, .110f, .1115f, .1125f, .1125f, .1145f, .1185f, .1195f, .1145f, .099f, .073f, .040f, .001f };
    static readonly float[] pb = { .076f, .081f, .086f, .096f, .110f, .119f, .125f, .128f, .127f, .121f, .106f, .080f, .046f, .001f };
    static readonly float[] pw = { 0, 0, 0, 0, 0, .1235f, .1255f, .1265f, .1255f, .1195f, .103f, .077f, .042f, .001f };

    static float Larghezza(Aspetto a, int i)
    {
        float m = a.Mascella * .5f;
        return i == 0 ? m * .72f : i == 1 ? m * .88f : i == 2 ? m * .99f : i == 3 ? L(m * 1.04f, .121f, .32f) : i == 4 ? L(m * 1.05f, .1235f, .72f) : pw[i];
    }

    /// <summary>La sezione del cranio a un'altezza (mezza larghezza, davanti, dietro).</summary>
    static Vector3 Sezione(Aspetto a, float y)
    {
        int n = py.Length;
        if (y >= py[n - 1]) return new Vector3(.001f);
        y = Math.Max(y, py[0]);
        int i = 0;
        while (i < n - 2 && y > py[i + 1]) i++;
        Vector3 P(int j) { j = Math.Max(0, Math.Min(n - 1, j)); return new Vector3(Larghezza(a, j), pf[j], pb[j]); }
        float Y(int j) => py[Math.Max(0, Math.Min(n - 1, j))];
        // cubica con le pendenze dei vicini
        Vector3 p = P(i), q = P(i + 1);
        float d = py[i + 1] - py[i], t = (y - py[i]) / d;
        var mp = (q - P(i - 1)) / (Y(i + 1) - Y(i - 1)) * d;
        var mq = (P(i + 2) - p) / (Y(i + 2) - Y(i)) * d;
        float t2 = t * t, t3 = t2 * t;
        return p * (2 * t3 - 3 * t2 + 1) + mp * (t3 - 2 * t2 + t) + q * (-2 * t3 + 3 * t2) + mq * (t3 - t2);
    }

    const float Squadra = 2.3f;
    static float ZFronte(Vector3 s, float x)
        => s.Y * (float)Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Min(1, Math.Abs(x) / s.X), Squadra)), 1 / Squadra);

    static Vector3 Cranio(Vector3 s, float y, float ang)
    {
        float si = (float)Math.Sin(ang), co = (float)Math.Cos(ang);
        return new Vector3(s.X * Math.Sign(si) * (float)Math.Pow(Math.Abs(si), 2 / Squadra), y,
            (co > 0 ? s.Y : -s.Z) * (float)Math.Pow(Math.Abs(co), 2 / Squadra));
    }

    /// <summary>La pelle della fronte, uguale per tutti: ci si appoggia il segno.</summary>
    public static float FronteZ(float x, float y) => ZFronte(Sezione(Aspetto.Per("protagonista"), y), x);

    // ---------------- scultura ----------------

    static (float y, float sporge, float largo, float gobba, float ala) FormaNaso(Naso n) => n switch
    {
        Naso.Aquilino => (.096f, .031f, .0165f, .0075f, .25f),
        Naso.Patata => (.1005f, .036f, .0255f, -.005f, .62f),
        Naso.Insu => (.1045f, .030f, .0175f, -.004f, .36f),
        Naso.Lungo => (.091f, .036f, .016f, .002f, .25f),
        Naso.Largo => (.0985f, .029f, .031f, .001f, .45f),
        Naso.Adunco => (.0915f, .036f, .0145f, .0095f, .25f),
        _ => (.099f, .031f, .0172f, 0, .32f)
    };

    // la griglia che fonde i vertici dove il dettaglio non serve
    static (int r, int c) Fuso(int r, int c)
    {
        int s = c < 0 ? -1 : 1, k = Math.Abs(c);
        if (r == Polo) return (Polo, 0);
        if (k >= 8) r = dietro[r];
        else if (k == 7) r = r == LabbroGiu || r == BoccaSu || r == LabbroSu ? BoccaGiu : r == PuntaSu ? PuntaGiu : r == CiglioGiu || r == Borsa ? Borsa : r == CiglioSu || r == Piega ? CiglioSu : r;
        else
        {
            if (k > 3 && (r == LabbroGiu || r == BoccaSu || r == LabbroSu)) r = BoccaGiu;
            if (k == 3 && r >= LabbroGiu && r <= LabbroSu) r = BoccaGiu;
            if (k > 3 && r == PuntaSu) r = PuntaGiu;
            if ((k == 2 || k == 6) && r == CiglioSu) r = CiglioGiu; // angoli dell'occhio
            if (k < 2 && r == CiglioGiu) r = Borsa;
        }
        if (r >= Fronte || r < 2) k = k == 1 ? 0 : k == 3 ? 2 : k == 5 ? 6 : k;
        if (r > 21 && k == 4) k = 6;
        if (r > 21 && k == 2) k = 0;
        return (r, k == 0 ? 0 : k == 11 ? 11 : s * k);
    }

    static int Colonna(int q) => q <= 11 ? q : q - Giro;
    int I(int r, int c) => indice[r, (c + Giro) % Giro];

    // palpebre a riposo: u da -1 (naso) a 1 (tempia)
    static float Arco(float u) => (float)Math.Pow(Math.Max(0, 1 - u * u), .75f);

    Vector3 SulBulbo(int lato, float dx, float y, float piu = .0021f)
    {
        float r = Raggio * a.OcchioG + piu, dy = y - OcchioY;
        return new Vector3(lato * (a.Occhi + dx), y, OcchioZ(a) + (float)Math.Sqrt(Math.Max(1e-6f, r * r - dx * dx - dy * dy)));
    }

    Vector3 Scolpito(int r, int c, bool bambino)
    {
        int s = c < 0 ? -1 : 1, k = Math.Abs(c);
        float y = altezze[r], ox = a.Occhi, g = a.OcchioG;
        if (r == Polo) return new Vector3(0, y, 0);
        if (r == 0) { var dentro = Cranio(new Vector3(a.ColloW * .42f, a.ColloW * .36f, a.ColloW * .5f), y, Rad(k * 16.4f)); return new Vector3(s * dentro.X, y, dentro.Z); }

        var sez = Sezione(a, y);
        if (k >= 7)
        {
            float ang = Rad(k == 7 ? 63 : k == 8 ? 92 : k == 9 ? 122 : k == 10 ? 152 : 180);
            if (r == Borsa) y = .1255f; else if (r == CiglioSu) y = .1475f;
            sez = Sezione(a, y);
            var p = Cranio(sez, y, ang);
            float fuori = .009f * a.Guance * G((y - .08f) / .03f) * Math.Max(0, (float)Math.Cos(ang) + .3f)
                + .004f * a.Zigomi * (k == 7 ? 1 : 0) * G((y - .118f) / .018f) - .004f * a.Zigomi * (k == 7 ? 1 : 0) * G((y - .07f) / .02f)
                + .022f * a.DoppioMento * G((y - .012f) / .014f) * Math.Max(0, (float)Math.Cos(ang) + .5f);
            var n = Vector3.Normalize(new Vector3(p.X, 0, p.Z));
            if (a.Barba == Barba.Corta) fuori += .007f * M(Pelo(p) / .012f + .2f);
            p += n * fuori;
            return new Vector3(s * p.X, p.Y, p.Z);
        }

        // ---- davanti: le ascisse seguono bocca, naso e occhi ----
        float w = sez.X, larga = w / .125f;
        float[] bocca = { 0, .36f * bw, .72f * bw, bw, bw + .013f, L(bw + .013f, .086f * larga, .5f), .086f * larga };
        float[] occhio = { 0, .0095f, ox - ew, ox - .55f * ew, ox, ox + .55f * ew, ox + ew };
        float[] fronte = { 0, .017f, .034f, .046f, .058f, .072f, .086f };
        var naso = FormaNaso(a.Naso);
        float N = a.NasoG, P = naso.sporge * (.35f + .65f * N), nl = naso.largo * (.25f + .75f * N);
        float[] gote = { 0, .55f * nl, nl, Math.Max(nl + .008f, .036f), .052f, .068f, .087f * larga };
        float x;
        if (r <= Solco) x = r == Solco ? L(bocca[k], .0125f * k * larga, .4f) : .0127f * k * larga;
        else if (r <= LabbroSu) x = bocca[k];
        else if (r <= PuntaSu) x = r == Base ? (k < 3 ? gote[k] * .92f : L(bocca[k], gote[k], .6f)) : gote[k];
        else if (r == Dorso) x = k < 2 ? L(gote[k], occhio[k], .6f) : k == 2 ? L(nl * 1.1f, ox - ew, .5f) : L(gote[k], occhio[k], .6f);
        else if (r <= Piega) x = occhio[k];
        else if (r == Arcata) x = L(occhio[k], fronte[k], .5f);
        else x = r > 20 ? w * .72f * k / 6 : fronte[k];

        // ---- altezze proprie di naso e occhi ----
        float u = (x - ox) / ew;
        if (k <= 2 && r >= Base && r <= PuntaSu)
        {
            float punta = naso.y;
            y = r == Base ? Math.Min(.0835f, punta - .011f) : r == PuntaGiu ? punta - .005f : punta + .007f;
            if (a.Naso == Naso.Insu && r == Base) y = .0865f;
            if (r == Base && k == 0 && a.Naso == Naso.Adunco) y += .003f;
        }
        else if (k <= 1 && r >= Borsa && r <= Piega) y = r == Borsa ? .1315f : r == CiglioSu ? .1425f : .153f;
        if (r == LabbroSu && k == 0) y -= .0012f;
        if (r == LabbroGiu || r == LabbroSu) y = L(.0625f, y, Labbro * (r == LabbroSu && k == 2 || k == 2 ? .72f : 1));
        if (k >= 2 && r >= CiglioGiu && r <= CiglioSu)
        {
            if (k == 2 || k == 6) { var angolo = SulBulbo(s, (x - ox) * .985f, k == 2 ? .1385f : .1408f); angolo.Z = k == 2 ? angolo.Z + .0035f : Math.Max(angolo.Z, ZFronte(sez, x) - .0032f); return angolo; }
            return SulBulbo(s, x - ox, OcchioY + (r == CiglioSu ? su : -giu) * Arco(u));
        }
        if (k > 2 && k < 6 && r == Piega) return SulBulbo(s, x - ox, OcchioY + su * Arco(u) + .0052f, .0033f);
        if (k >= 2 && r == Borsa) y = OcchioY - giu * Math.Max(.35f, Arco(u)) - .006f;
        if (k == 2 && r == Piega) y = .149f;

        sez = Sezione(a, y);
        float z = ZFronte(sez, x);
        var fuoriDir = Vector3.Normalize(new Vector3((float)Math.Pow(Math.Min(1, x / sez.X), Squadra - 1) / sez.X, 0, (float)Math.Pow(Math.Max(.01f, z / sez.Y), Squadra - 1) / sez.Y));

        // ---- rilievi ----
        float pieno = a.Guance + (bambino ? .35f : 0);
        float f = 0;
        f += (.003f + .013f * pieno) * G((x - .064f) / .028f) * G((y - .086f) / .026f);          // guance
        f += .0075f * a.Zigomi * G((x - .078f) / .022f) * G((y - .114f) / .014f);                 // zigomi
        f -= .005f * a.Zigomi * G((x - .068f) / .022f) * G((y - .074f) / .015f);                  // incavo sotto
        f += (.003f + .013f * a.Mento) * G(x / (.024f + .014f * a.Mento)) * G((y - .034f) / .014f); // mento
        f += .02f * a.DoppioMento * G((y - .012f) / .011f) * G(x / .09f);
        f -= .0012f * G(x / .035f) * G((y - .0515f) / .006f);                                     // solco sotto il labbro
        f -= .0065f * G((x - ox) / .023f) * G((y - .143f) / .014f);                                // orbite
        f += (.0008f + .22f * a.Soprac) * G((x - ox + .008f) / .036f) * G((y - .165f) / .0065f);  // arcata
        f -= .003f * G((x - .1f) / .02f) * G((y - .172f) / .025f);                                // tempie
        if (a.Rughe > 0) f -= .0022f * a.Rughe * G((x - .05f) / .012f) * G((y - .074f) / .014f);  // guance stanche
        // labbra: un rilievo che si chiude agli angoli
        float b = Math.Min(1, x / bw), bordo = Math.Max(0, 1 - b * b * .85f);
        if (r == LabbroGiu || r == LabbroSu) f += .0022f * bordo;
        else if (r == BoccaGiu || r == BoccaSu) f += k <= 3 ? .0052f * bordo - .0018f * b * b : .0f;
        else if (r == Base || r == Solco) f += .001f * bordo;

        // ---- naso, tutt'uno col viso ----
        if (k <= 2 && r >= Base && r <= Piega)
        {
            float quanto = r == Base ? (a.Naso == Naso.Patata ? .36f : .26f) : r == PuntaGiu ? .94f : r == PuntaSu ? 1 : r == Dorso ? .68f : r == Borsa ? .46f : r == CiglioSu ? .3f : .2f;
            float gobba = naso.gobba * (r == Dorso ? 1 : r == Borsa ? .85f : r == CiglioSu ? .45f : r == PuntaSu ? .3f : 0) * N;
            if (a.Naso == Naso.Insu && r == PuntaGiu) quanto = .86f;
            if (a.Naso == Naso.Adunco && r == PuntaGiu) quanto = 1.04f;
            float taglio = k == 0 ? 1 : k == 1 ? (r <= PuntaSu ? .62f + .35f * naso.ala : .6f) : r == Dorso ? .08f : r > Dorso ? 0 : naso.ala;
            if (r == Base && k > 0) taglio = k == 1 ? .8f : .5f;
            f += (P * quanto + gobba) * taglio;
            if (k == 0 || r <= PuntaSu) fuoriDir = Vector3.Normalize(fuoriDir + new Vector3(0, 0, 3));
        }
        var v = new Vector3(x, y, z) + fuoriDir * f;
        if (r == Borsa && k > 1) v.Z = Math.Max(v.Z, SulBulbo(1, x - ox, y).Z); // mai dentro il bulbo
        if (a.Barba == Barba.Corta && !(r >= LabbroGiu && r <= LabbroSu && k <= 3)) v += fuoriDir * .007f * M(Pelo(v) / .012f + .2f);
        return new Vector3(s * v.X, v.Y, v.Z);
    }

    float Labbro => a.Rughe > 1 ? .7f : a.Barba == Barba.Nessuna && a.Labbra != 0x783c36 ? 1.12f : .95f;

    // barba (positiva dentro): dalla basetta alla mascella e su attorno alla bocca
    static readonly Func<float, float> bordoBarba = Linea(0, .0838f, 19, .0826f, 33, .066f, 50, .072f, 68, .112f, 79, .15f, 90, .15f, 97, .06f, 112, .0f);
    float Pelo(Vector3 p) => a.Barba is Barba.Ricrescita or Barba.Corta ? bordoBarba((float)Math.Atan2(p.X, p.Z)) - p.Y : -1;

    Vector3 Fermo(int i)
    {
        if (i < corpo) return fermi[i];
        if (i < corpo + extra.Count) return extra[i - corpo];
        var g = legati[i - corpo - extra.Count];
        Vector3 p = Fermo(g.i), q = Fermo(g.j), r = Fermo(g.k);
        return p + (q - p) * g.u + (r - p) * g.v;
    }

    // colora la parte di pelle dove f > 0, tagliando i triangoli lungo il contorno: è colore, non un pezzo sopra
    void Tingi(int da, int colore, Func<Vector3, float> f)
    {
        if (!facce.TryGetValue(da, out var vecchie)) return;
        facce.Remove(da);
        var tagli = new Dictionary<(int, int), int>();
        int Taglio(int i, int j)
        {
            if (i > j) (i, j) = (j, i);
            if (tagli.TryGetValue((i, j), out int k)) return k;
            Vector3 p = Fermo(i), q = Fermo(j);
            float x = 0, y = 1; bool dentro = f(p) > 0;
            for (int n = 0; n < 12; n++) { float m = (x + y) * .5f; if (f(p + (q - p) * m) > 0 == dentro) x = m; else y = m; }
            legati.Add((i, j, j, x, 0, 0));
            return tagli[(i, j)] = corpo + extra.Count + legati.Count - 1;
        }
        for (int t = 0; t < vecchie.Count; t += 3)
        {
            int i = vecchie[t], j = vecchie[t + 1], k = vecchie[t + 2];
            bool a0 = f(Fermo(i)) > 0, b0 = f(Fermo(j)) > 0, c0 = f(Fermo(k)) > 0;
            if (a0 == b0 && b0 == c0) { Faccia(a0 ? colore : da, i, j, k); continue; }
            while (a0 == b0 || a0 == c0) { (i, j, k) = (j, k, i); (a0, b0, c0) = (b0, c0, a0); } // i è quello da solo
            int ij = Taglio(i, j), ik = Taglio(i, k), solo = a0 ? colore : da, altri = a0 ? da : colore;
            Faccia(solo, i, ij, ik); Faccia(altri, ij, j, k); Faccia(altri, ij, k, ik);
        }
    }

    Viso(string id, Aspetto aspetto, bool bambino)
    {
        a = aspetto;
        bw = a.BoccaW * .5f; ew = .0195f * a.OcchioG;
        float cala = 1 - .42f * a.Palpebra;
        su = .0088f * a.OcchioG * cala; giu = .0068f * a.OcchioG;
        for (int r = 0; r < Righe; r++)
            for (int q = 0; q < Giro; q++)
                if (Fuso(r, Colonna(q)) == (r, Colonna(q))) { indice[r, q] = fermi.Count; dove.Add((r, Colonna(q))); fermi.Add(Scolpito(r, Colonna(q), bambino)); }
                else indice[r, q] = -1;
        for (int r = 0; r < Righe; r++)
            for (int q = 0; q < Giro; q++)
                if (indice[r, q] < 0) { var (rr, cc) = Fuso(r, Colonna(q)); (rr, cc) = Fuso(rr, cc); indice[r, q] = I(rr, cc); }
        corpo = fermi.Count;
        for (int i = 0; i < corpo; i++)
        {
            var (r, c) = dove[i];
            if (Math.Abs(c) < 6 || r < 3 || r > 20) continue;
            int sopra = r, sotto = r;
            while (I(sopra, c) == i) sopra++;
            while (I(sotto, c) == i) sotto--;
            fianchi.Add((i, I(sopra, c), I(sotto, c)));
        }

        int narici = Misto(a.Pelle, 0x3a1810, .09f), livido = Misto(a.Pelle, 0x5a3038, a.Occhiaie > 0 ? .34f : .16f);
        for (int r = 0; r < Righe - 1; r++)
            for (int q = 0; q < Giro; q++)
            {
                int c = Colonna(q), k = c >= 0 ? c : -c - 1; // fascia fra la colonna k e la k+1
                bool labbra = k < 3 && (r == LabbroGiu || r == BoccaSu);
                if (k < 3 && r == BoccaGiu || k >= 2 && k < 6 && r == CiglioGiu) continue; // bocca e occhi sono aperti
                if (Calvo(r, k)) continue;
                int colore = labbra ? a.Labbra
                    : r == Borsa && k >= 2 && k < 6 && (a.Occhiaie > 0 || a.Rughe > 0) ? livido
                    : k < 2 && r == Base ? narici : a.Pelle;
                int p = I(r, c), d = I(r, c + 1), s = I(r + 1, c), t = I(r + 1, c + 1);
                // diagonali a specchio: il viso è simmetrico
                if (c >= 0 != (r == Solco - 1)) { Faccia(colore, p, d, t, true); Faccia(colore, p, t, s, true); }
                else { Faccia(colore, p, d, s, true); Faccia(colore, d, t, s, true); }
            }

        // interno della bocca e denti (vertici ricavati dalle labbra), poi ciglia: vedi Posa
        cavo = corpo; for (int i = 0; i < 7 * 4; i++) extra.Add(Vector3.Zero);
        for (int i = 0; i < 6; i++)
        {
            int c = i - 3;
            int A(int fila, int j) => fila < 0 ? I(fila == -1 ? BoccaSu : BoccaGiu, j - 3) : cavo + fila * 7 + j;
            void Nastro(int col, int sopra, int sotto) { Faccia(col, A(sotto, i), A(sotto, i + 1), A(sopra, i)); Faccia(col, A(sotto, i + 1), A(sopra, i + 1), A(sopra, i)); }
            Nastro(0x3a1512, -1, 0); Nastro(0x1f0c0b, 0, 1); Nastro(0x3a1512, 1, -2);
            Nastro(0xe6dccb, 2, 3);
        }
        ciglia = corpo + extra.Count; for (int i = 0; i < 2 * 5 * 2; i++) extra.Add(Vector3.Zero);
        for (int l = 0; l < 2; l++)
            for (int i = 0; i < 4; i++)
            {
                int p = ciglia + l * 10 + i * 2, d = p + 2; // pari sotto, dispari sopra
                if (l == 1) { Faccia(0x241814, p, d, p + 1); Faccia(0x241814, d, d + 1, p + 1); }
                else { Faccia(0x241814, d, p, p + 1); Faccia(0x241814, d, p + 1, d + 1); }
            }
        if (!OrecchieCoperte(id)) for (int l = -1; l <= 1; l += 2) Orecchio(l);
        Dettagli();
        Tingi(a.Pelle, Misto(a.Pelle, a.Chioma, a.Barba == Barba.Corta ? .92f : .34f), Pelo);
        if (a.Rosso > 0)
        {
            Func<Vector3, float> Gota(float r) => p => { float x = (Math.Abs(p.X) - .066f) / r, y = (p.Y - .091f) / (r * .8f); return p.Z > 0 ? 1 - x * x - y * y : -1; };
            int tenue = Misto(a.Pelle, 0xb8453c, .1f);
            Tingi(a.Pelle, tenue, Gota(.021f)); Tingi(tenue, Misto(a.Pelle, 0xb8453c, .18f), Gota(.0135f));
        }

        Colori = new int[facce.Count]; Tri = new int[facce.Count][];
        int m = 0;
        foreach (var kv in facce) { Colori[m] = kv.Key; Tri[m++] = kv.Value.ToArray(); }
    }

    void Faccia(int colore, int i, int j, int k, bool dellaPelle = false)
    {
        if (i == j || j == k || i == k) return;
        if (!facce.TryGetValue(colore, out var l)) facce[colore] = l = new List<int>();
        l.Add(i); l.Add(j); l.Add(k);
        if (dellaPelle) { pelle.Add(i); pelle.Add(j); pelle.Add(k); }
    }

    // sotto i capelli folti la pelle non si vede: non si disegna
    bool Calvo(int r, int k)
    {
        if (a.Capelli is Capelli.Pelato or Capelli.Riporto or Capelli.Stempiato) return false;
        return r >= 22 || r >= Fronte && k >= 8;
    }

    static bool OrecchieCoperte(string id)
        => id == "vecchia" || Aspetto.Per(id, id.StartsWith("bimbo")).Capelli is Capelli.Caschetto or Capelli.Frangetta or Capelli.Permanente;

    void Orecchio(int lato)
    {
        // contorno visto di lato (z, y), dal davanti in alto girando dietro fino al lobo; "stacco" = quanto si apre
        float[] oz = { .013f, .002f, -.015f, -.023f, -.021f, -.011f, .004f, .013f };
        float[] oy = { .018f, .034f, .035f, .020f, -.002f, -.020f, -.032f, -.016f };
        float[] stacco = { .002f, .009f, .015f, .018f, .017f, .013f, .007f, .002f };
        float o = a.Orecchie, cy = .128f, cz = -.004f;
        int primo = corpo + extra.Count;
        float Pelle(float z, float y)
        {
            var s = Sezione(a, y);
            return s.X * (float)Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(z) / (z > 0 ? s.Y : s.Z), Squadra)), 1 / Squadra);
        }
        void V(float z, float y, float fuori) => extra.Add(new Vector3(lato * (Pelle(z, y) + fuori), y, z));
        for (int i = 0; i < 8; i++) V(cz + oz[i] * o * .82f, cy + oy[i] * o * .86f, -.004f); // attaccatura, dentro la pelle
        for (int i = 0; i < 8; i++) V(cz + oz[i] * o, cy + oy[i] * o, stacco[i] * o + a.Sventola * Math.Max(0, stacco[i] - .004f) * 52);
        for (int i = 0; i < 8; i++) V(cz + oz[i] * o * .62f + .001f, cy + oy[i] * o * .64f + .002f, .0035f + stacco[i] * o * .35f + a.Sventola * Math.Max(0, stacco[i] - .004f) * 28);
        V(cz + .002f, cy, .002f);
        int conca = Misto(a.Pelle, 0x5a2a20, .22f);
        for (int i = 0; i < 8; i++)
        {
            int j = (i + 1) % 8;
            void Q(int col, int p, int q, int r) { if (lato > 0) Faccia(col, primo + p, primo + q, primo + r); else Faccia(col, primo + p, primo + r, primo + q); }
            // visto da destra il contorno gira in senso orario
            Q(a.Pelle, i, 8 + j, 8 + i); Q(a.Pelle, i, j, 8 + j);
            Q(a.Pelle, 8 + i, 8 + j, 16 + i); Q(a.Pelle, 8 + j, 16 + j, 16 + i);
            Q(conca, 16 + i, 16 + j, 24);
        }
    }

    // ---------------- sopracciglia, baffi, rughe: legati ai triangoli della pelle ----------------

    int Lega(float x, float y, float fuori)
    {
        float meglio = -9; (int, int, int, float, float, float) scelto = default;
        for (int t = 0; t < pelle.Count; t += 3)
        {
            Vector3 p = fermi[pelle[t]], q = fermi[pelle[t + 1]], r = fermi[pelle[t + 2]];
            float det = (q.X - p.X) * (r.Y - p.Y) - (r.X - p.X) * (q.Y - p.Y);
            if (Math.Abs(det) < 1e-9f) continue;
            float u = ((x - p.X) * (r.Y - p.Y) - (r.X - p.X) * (y - p.Y)) / det, v = ((q.X - p.X) * (y - p.Y) - (x - p.X) * (q.Y - p.Y)) / det;
            if (u < -.001f || v < -.001f || u + v > 1.001f) continue;
            float z = p.Z + (q.Z - p.Z) * u + (r.Z - p.Z) * v;
            if (z > meglio) { meglio = z; scelto = (pelle[t], pelle[t + 1], pelle[t + 2], u, v, fuori); }
        }
        if (meglio < -1) throw new InvalidOperationException($"nessuna pelle in {x} {y}");
        legati.Add(scelto);
        return corpo + extra.Count + legati.Count - 1;
    }

    // una striscia morbida lungo una linea: bordi a filo della pelle, dorso rialzato
    void Pennello(int colore, int lato, (float x, float y, float alto)[] linea, float dorso, float bordo = -.0006f)
    {
        int primo = 0;
        for (int i = 0; i < linea.Length; i++)
        {
            var p = linea[i]; var prima = linea[Math.Max(0, i - 1)]; var poi = linea[Math.Min(linea.Length - 1, i + 1)];
            float dx = poi.x - prima.x, dy = poi.y - prima.y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = -dy / d * p.alto * .5f, ny = dx / d * p.alto * .5f;
            bool punta = i == 0 && p.alto < .003f || i == linea.Length - 1;
            int k = Lega(lato * (p.x - nx), p.y - ny, bordo); Lega(lato * p.x, p.y, punta ? dorso * .25f : dorso); Lega(lato * (p.x + nx), p.y + ny, bordo);
            if (i == 0) primo = k;
        }
        for (int i = 0; i < linea.Length - 1; i++)
            for (int f = 0; f < 2; f++)
            {
                int p = primo + i * 3 + f, d = p + 3;
                if (lato > 0) { Faccia(colore, p, d, p + 1); Faccia(colore, d, d + 1, p + 1); }
                else { Faccia(colore, d, p, p + 1); Faccia(colore, d, p + 1, d + 1); }
            }
    }

    // un segno di colore piatto sulla pelle
    void Ruga(int lato, float largo, params (float x, float y)[] linea)
    {
        var l = new (float, float, float)[linea.Length];
        for (int i = 0; i < l.Length; i++) l[i] = (linea[i].x, linea[i].y, i == 0 || i == l.Length - 1 ? largo * .25f : largo);
        Pennello(Misto(a.Pelle, 0x4a2018, .3f), lato, l, .0007f, .0004f);
    }

    void Dettagli()
    {
        for (int lato = -1; lato <= 1; lato += 2)
        {
            // sopracciglia: folte verso il naso, sottili verso la tempia
            float tan = (float)Math.Tan(Rad(a.AngSoprac)), h = a.Soprac * .95f + .001f;
            var ciglio = new (float, float, float)[5];
            float[] su = { 0, .0022f, .0034f, .0026f, -.0008f }, alto = { .75f, 1, .95f, .7f, .2f };
            for (int i = 0; i < 5; i++) { float dx = -.026f + .0135f * i; ciglio[i] = (a.Occhi + dx, .1655f + dx * tan * .75f + su[i], h * alto[i]); }
            Pennello(a.Chioma, lato, ciglio, .0022f + .1f * a.Soprac);

            if (a.Rughe > 0) Ruga(lato, .0022f, (.031f, .088f), (.040f, .078f), (.0455f, .067f), (.046f, .058f));
            if (a.Rughe > 1)
            {
                Ruga(lato, .0016f, (.081f, .1425f), (.088f, .1455f), (.094f, .1475f));
                Ruga(lato, .0016f, (.081f, .137f), (.088f, .1355f), (.094f, .133f));
                Ruga(lato, .0018f, (.004f, .222f), (.022f, .2235f), (.042f, .2215f), (.058f, .218f));
            }
            switch (a.Barba)
            {
                case Barba.Baffi: Pennello(a.Chioma, lato, new[] { (.0005f, .0775f, .013f), (.012f, .0775f, .016f), (.024f, .0745f, .0155f), (.035f, .069f, .012f), (.043f, .062f, .003f) }, .0072f); break;
                case Barba.Baffetti: Pennello(a.Chioma, lato, new[] { (.002f, .0755f, .005f), (.012f, .0755f, .0062f), (.024f, .073f, .0055f), (.034f, .0685f, .002f) }, .0026f); break;
                case Barba.Manubrio: Pennello(a.Chioma, lato, new[] { (.0005f, .0785f, .014f), (.014f, .078f, .0185f), (.03f, .073f, .0175f), (.046f, .069f, .013f), (.06f, .073f, .0095f), (.069f, .083f, .0065f), (.069f, .092f, .002f) }, .0092f); break;
            }
        }
    }

    // ---------------- espressione ----------------

    /// <summary>I vertici (e le normali) del viso: umore, bocca aperta 0-1, palpebre chiuse 0-1. Gli stessi vertici, spostati.</summary>
    public void Posa(Volto e, float aperta, float chiuse, Vector3[] v, Vector3[] n)
    {
        float s = Math.Max(-1.3f, Math.Min(1.4f, e.Sorriso + a.Sorriso * .3f)), riso = Math.Max(0, s), ox = a.Occhi;
        float bulbo = OcchioZ(a);
        float chiude = Math.Max(chiuse, .62f * e.Palpebra), basso = .3f * Math.Max(0, e.Guance);
        for (int i = 0; i < corpo; i++)
        {
            var p = fermi[i];
            var (r, c) = dove[i];
            int k = Math.Abs(c), lato = c < 0 ? -1 : 1;
            if (p.Z < .02f || r == 0 || r > 19) { v[i] = p; continue; }
            float ax = Math.Abs(p.X), y = p.Y;
            if (k <= 3 && r >= LabbroGiu && r <= LabbroSu)
            {
                float u = Math.Min(1, ax / bw), q = u * u;
                bool sotto = r <= BoccaGiu && k < 3;
                p.X *= 1 + .15f * riso - .1f * aperta * (1 - Math.Min(1, riso));
                p.Y += s * (.0105f * q - .0035f) + (sotto ? -.0235f * aperta * (1 - .7f * q) : .0022f * aperta * (1 - q));
                if (k == 3) p.Y -= .005f * aperta;
                p.Z -= .004f * Math.Abs(s) * q + (sotto ? .003f * aperta : 0);
                if (r is LabbroGiu or LabbroSu) p.Y += (r == LabbroGiu ? 1 : -1) * .0012f * riso * (1 - q); // tirate, le labbra si assottigliano
                v[i] = p; continue;
            }
            if (k >= 3 && k <= 5 && r >= CiglioGiu && r <= Piega)
            {
                float dx = ax - ox, arco = Arco(dx / ew);
                float su0 = OcchioY + su * arco, giu0 = OcchioY - giu * arco, giu1 = L(giu0, su0, basso * .8f);
                float su1 = L(su0, giu1 + .0002f, chiude);
                v[i] = r == CiglioGiu ? SulBulbo(lato, dx, giu1) : r == CiglioSu ? SulBulbo(lato, dx, su1, .0026f)
                    : SulBulbo(lato, dx, y - .45f * (su0 - su1), .0033f) + new Vector3(0, .5f * e.Alza, 0);
                continue;
            }
            // guance che salgono, angoli della bocca, mandibola, fronte: campi morbidi sulla pelle attorno
            float gota = e.Guance * G((ax - .06f) / .023f) * G((y - .094f) / .02f);
            float ang = G((ax - bw) / .018f) * G((y - .0625f) / .016f);
            float mand = M((.067f - y) / .014f) * M(p.Z / .07f);
            float fr = G((y - .1675f) / .0125f), dal = ox - Math.Min(ax, .085f);
            p.X += lato * (.003f * gota + .0055f * riso * ang);
            p.Y += .0062f * gota + .009f * s * ang - .0225f * aperta * mand + fr * (e.Alza + e.Interno * .0175f * dal * (dal > 0 ? .85f : .5f));
            p.Z += .0065f * gota - .003f * Math.Abs(s) * ang - .004f * aperta * mand;
            if (e.Interno > 0) p.X -= lato * fr * G((ax - .02f) / .012f) * e.Interno * .00012f;
            v[i] = p;
        }
        for (int i = 0; i < extra.Count; i++) v[corpo + i] = extra[i];
        // bocca: dentro le labbra, buia; i denti pendono dal labbro di sopra
        for (int j = 0; j < 7; j++)
        {
            Vector3 sopra = v[I(BoccaSu, j - 3)], sotto = v[I(BoccaGiu, j - 3)];
            float vuoto = sopra.Y - sotto.Y;
            v[cavo + j] = sopra + new Vector3(0, .001f, -.011f);
            v[cavo + 7 + j] = sotto + new Vector3(0, -.001f, -.011f);
            v[cavo + 14 + j] = sopra + new Vector3(0, .0005f, -.0035f);
            v[cavo + 21 + j] = sopra + new Vector3(0, -Math.Min(.0075f, Math.Max(0, vuoto - .005f) * .75f), -.0035f);
        }
        for (int l = 0; l < 2; l++)
            for (int i = 0; i < 5; i++)
            {
                var p = v[I(CiglioSu, (l * 2 - 1) * (i + 2))];
                float spesso = i == 0 ? .0004f : i == 4 ? .0009f : .0012f;
                v[ciglia + l * 10 + i * 2] = p + new Vector3(0, -spesso * .6f, .0008f);
                v[ciglia + l * 10 + i * 2 + 1] = p + new Vector3(0, spesso, .0008f);
            }
        int da = corpo + extra.Count;
        for (int i = 0; i < legati.Count; i++)
        {
            var g = legati[i];
            Vector3 p = v[g.i], q = v[g.j], r = v[g.k];
            v[da + i] = p + (q - p) * g.u + (r - p) * g.v ;
            if (g.fuori != 0) v[da + i] += Vector3.Normalize(Vector3.Cross(q - p, r - p)) * g.fuori;
        }
        // normali: la pelle da sola, come se i contorni di colore non la tagliassero
        Array.Clear(n, 0, n.Length);
        void Somma(int i, int j, int k, int soloDa)
        {
            var f = Vector3.Cross(v[j] - v[i], v[k] - v[i]);
            if (i >= soloDa) n[i] += f;
            if (j >= soloDa) n[j] += f;
            if (k >= soloDa) n[k] += f;
        }
        for (int i = 0; i < pelle.Count; i += 3) Somma(pelle[i], pelle[i + 1], pelle[i + 2], 0);
        foreach (var t in Tri) for (int i = 0; i < t.Length; i += 3) if (Math.Max(t[i], Math.Max(t[i + 1], t[i + 2])) >= corpo) Somma(t[i], t[i + 1], t[i + 2], corpo);
        for (int i = 0; i < corpo; i++) if (n[i] != Vector3.Zero) n[i] = Vector3.Normalize(n[i]);
        for (int giro = 0; giro < 2; giro++) foreach (var (i, su, giu) in fianchi) n[i] = Vector3.Normalize(n[i] + (n[su] + n[giu]) * .6f);
        for (int i = 0; i < n.Length; i++)
        {
            if (i >= da && legati[i - da] is var g && g.fuori == 0) n[i] = n[g.i] + (n[g.j] - n[g.i]) * g.u;
            n[i] = n[i] == Vector3.Zero ? Vector3.UnitZ : Vector3.Normalize(n[i]);
        }
    }

    // ---------------- occhi ----------------

    /// <summary>Il bulbo (giunto "occhio"): bianco, iride, pupilla e un punto di luce, tutti spicchi della stessa sfera.</summary>
    internal static void Occhio(Aspetto a, Func<string, int, Tessuto.Telo> T, Tessuto.Telo bianco, int lato)
    {
        float g = a.OcchioG, r = Raggio * g;
        void Spicchio(Tessuto.Telo t, float raggio, int n, float cx, float cy, params float[] aperture)
        {
            int primo = t.V.Count;
            void V(float ap, int i)
            {
                float x = cx + (float)Math.Sin(i * 6.2832f / n) * ap, y = cy + (float)Math.Cos(i * 6.2832f / n) * ap;
                t.V.Add(new Vector3(x, y, (float)Math.Sqrt(Math.Max(0, raggio * raggio - x * x - y * y))));
            }
            V(0, 0);
            foreach (var ap in aperture) for (int i = 0; i < n; i++) V(ap, i);
            for (int l = 0; l < aperture.Length; l++)
                for (int i = 0; i < n; i++)
                {
                    int p = primo + 1 + l * n + i, d = primo + 1 + l * n + (i + 1) % n;
                    if (l == 0) t.T.AddRange(new[] { primo, d, p }); else t.T.AddRange(new[] { p, p - n, d, d, p - n, d - n });
                }
        }
        
        // il bianco sta fermo dietro le palpebre, girano iride e pupilla
        int da = bianco.V.Count;
        Spicchio(bianco, r, 10, 0, 0, r * .5f, r * .86f);
        for (int i = da; i < bianco.V.Count; i++)
        {
            var p = bianco.V[i]; p.Y *= .6f; p.Z = (float)Math.Sqrt(Math.Max(0, r * r - p.X * p.X - p.Y * p.Y));
            bianco.V[i] = p + new Vector3(lato * a.Occhi, OcchioY, OcchioZ(a));
        }
        Spicchio(T("Iride", 0x5b3a22), r + .0005f, 9, 0, 0, .0083f * g);
        Spicchio(T("Pupilla", 0x140e0c), r + .0008f, 7, 0, 0, .0043f * g);
        Spicchio(T("Riflesso", 0xf4efe4), r + .0012f, 5, -.0028f * g, .0036f * g, .0017f * g);
    }

    // ---------------- capelli e cappelli ----------------

    // una linea attorno alla testa: gradi dal davanti (0) alla nuca (180), specchiata
    static Func<float, float> Linea(params float[] gradiAltezze) => ang =>
    {
        float d = Math.Abs(ang) * 57.29578f;
        for (int i = 2; i < gradiAltezze.Length; i += 2)
            if (d <= gradiAltezze[i])
                return L(gradiAltezze[i - 1], gradiAltezze[i + 1], M((d - gradiAltezze[i - 2]) / (gradiAltezze[i] - gradiAltezze[i - 2])));
        return gradiAltezze[gradiAltezze.Length - 1];
    };

    // Un guscio sul cranio, dal bordo "orlo" a "cima" (se manca, fino al vertice). spesso(ang, k): k 0 al bordo, 1 in cima.
    // Il bordo rientra nella pelle; se è lungo scende dritto e ha anche il rovescio. Le ciocche sono larghe due colonne:
    // cresta e punta sulle pari, solco sulle dispari, due toni alternati; "gira" le fa salire di sbieco (gradi).
    static void Guscio(Func<string, int, Tessuto.Telo> T, string nome, int colore, Aspetto a, int n, int righe, Func<float, float> orlo, Func<float, float, float> spesso,
        Func<float, float> cima = null, float cresta = 0, float punta = 0, float gira = 0, bool riccio = false, bool cappello = false)
    {
        var V = new Vector3[n, righe + 2];
        bool lungo = orlo(3.14159f) < .04f;
        Vector3 Su(float y, float ang, float fuori)
        {
            var s = Sezione(a, y);
            if (lungo && y < .15f) s = Vector3.Max(s, Sezione(a, .15f) * new Vector3(1, .75f, .97f) * (1 - .5f * Math.Max(0, .1f - y)));
            var p = Cranio(s, y, ang);
            if (cappello && y > .228f) fuori = Math.Min(fuori, .004f);
            return p + Vector3.Normalize(p - new Vector3(0, Math.Min(y, .17f), 0)) * fuori;
        }
        int giri = righe + 2;
        for (int i = 0; i < n; i++)
        {
            float ang = i * 6.2831853f / n; if (ang > 3.14160f) ang -= 6.2831853f;
            bool pari = i % 2 == 0;
            float y0 = orlo(ang) + (pari ? -punta : punta) * (cappello && Math.Abs(ang) < 1 ? 0 : 1), y1 = cima == null ? .297f : cima(ang);
            bool giu = lungo && y0 < .165f;
            V[i, 0] = Su(giu ? .165f : y0, ang, giu ? .001f : -.003f);
            V[i, 1] = Su(y0, ang, giu ? Math.Max(-.002f, spesso(ang, 0) * .35f) : -.003f);
            for (int k = 0; k < righe; k++)
            {
                float q = k / (righe - 1f), y = cima == null ? L(y0, y1, 1 - (1 - q) * (1 - q)) : L(y0, Math.Max(y0, y1), q);
                bool polo = cima == null && k == righe - 1;
                float f = cima != null && (k == righe - 1 || y1 <= y0) ? -.003f : spesso(polo ? 0 : ang, q);
                if (riccio) f *= polo ? .9f : !pari && k % 2 == 1 ? .42f : pari && k % 2 == 0 ? 1.16f : 1; // tondi, con una fossetta fra l'uno e l'altro
                else if (f > 0) f = Math.Max(.0015f, f + (pari ? cresta : -cresta) * (1 - q * q));
                V[i, k + 2] = polo ? new Vector3(0, .297f + spesso(0, 1), 0) : Su(y, ang + Rad(gira) * q, f);
            }
        }
        var indici = new Dictionary<(int, int, int), int>();
        for (int i = 0; i < n; i++)
        {
            int d = (i + 1) % n, tono = (cresta > 0 || riccio) && (i + 1) / 2 % (n / 2) % 2 == 1 ? 1 : 0;
            if (cima != null && V[i, giri - 1].Y - V[i, 1].Y < .001f && V[d, giri - 1].Y - V[d, 1].Y < .001f) continue; // qui è chiuso
            var t = T(nome, tono == 0 ? colore : Misto(colore, 0, .13f));
            int P(int c, int k)
            {
                if (cima == null && k == giri - 1) c = 0; // il polo è un punto solo
                if (!indici.TryGetValue((tono, c, k), out int x)) { indici[(tono, c, k)] = x = t.V.Count; t.V.Add(V[c, k]); }
                return x;
            }
            void F(int x, int y, int z) { if (x != y && y != z && x != z && Vector3.Cross(t.V[y] - t.V[x], t.V[z] - t.V[x]).LengthSquared() > 1e-13f) t.T.AddRange(new[] { x, y, z }); }
            for (int k = 0; k < giri - 1; k++)
            {
                if (cappello && V[i, k].Y > .258f) break; // il resto è sotto il cappello
                int p = P(i, k), q = P(d, k), s = P(i, k + 1), u = P(d, k + 1);
                if (i < n / 2) { F(p, q, u); F(p, u, s); } else { F(p, q, s); F(q, u, s); }
            }
        }
    }

    static void Palla(Tessuto.Telo t, Vector3 c, Vector3 r, float rz = 0, float lobi = 0, int n = 8, int righe = 4)
    {
        int primo = t.V.Count;
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Rad(rz));
        for (int k = 0; k <= righe; k++)
            for (int i = 0; i < n; i++)
            {
                float la = (k / (float)righe - .5f) * 3.14159f, lo = i * 6.2832f / n, m = (float)Math.Cos(la) * (1 + (i % 2 == 0 ? lobi : -lobi));
                t.V.Add(c + Vector3.Transform(new Vector3((float)Math.Sin(lo) * m, (float)Math.Sin(la), (float)Math.Cos(lo) * m) * r, q));
            }
        for (int k = 0; k < righe; k++)
            for (int i = 0; i < n; i++)
            {
                int p = primo + k * n + i, d = primo + k * n + (i + 1) % n;
                if (k > 0) t.T.AddRange(new[] { p, d, p + n });
                if (k < righe - 1) t.T.AddRange(new[] { d, d + n, p + n });
            }
    }

    static float Onda(float x) => (float)Math.Cos(x);

    internal static void Chioma(string id, Aspetto a, Func<string, int, Tessuto.Telo> T)
    {
        int c = a.Chioma;
        bool cappello = id is "mimmo" or "agente1" or "agente2" or "salvatore" or "bimbo2" or "vecchia";
        void Folti(int n, int righe, Func<float, float> orlo, Func<float, float, float> spesso, float cresta, float punta, float gira = 0, bool riccio = false, int colore = -1)
            => Guscio(T, "Capelli", colore < 0 ? c : colore, a, n, righe, orlo, spesso, null, cresta, punta, gira, riccio, cappello);
        void Corona(Func<float, float> alto) => Guscio(T, "Capelli", c, a, 24, 5, Linea(62, .2f, 70, .18f, 78, .135f, 88, .158f, 104, .15f, 122, .09f, 180, .05f),
            (ang, k) => .002f + .0105f * (float)Math.Sin(k * 3.1416f) * M((Math.Abs(ang) - 1.05f) / .5f), alto, .002f, .002f);

        switch (a.Capelli)
        {
            case Capelli.Corti:
                Folti(24, 6, Linea(0, .240f, 28, .238f, 48, .243f, 64, .205f, 77, .135f, 88, .16f, 104, .15f, 124, .085f, 180, .05f),
                    (ang, k) => .008f + .012f * M(k * 2) + .008f * G((ang + .35f) / .6f) * M(k * 3) * (1 - k), .0032f, .004f, 34);
                break;
            case Capelli.Stempiato:
                Folti(24, 6, Linea(0, .256f, 14, .262f, 34, .285f, 52, .262f, 66, .2f, 77, .135f, 88, .16f, 104, .15f, 124, .085f, 180, .05f),
                    (ang, k) => .006f + .007f * M(k * 2), .0025f, .003f, 15);
                break;
            case Capelli.Pelato: Corona(Linea(62, .17f, 72, .2f, 95, .207f, 125, .2f, 180, .19f)); break;
            case Capelli.Riporto:
                Corona(Linea(62, .17f, 72, .22f, 95, .238f, 125, .235f, 180, .23f));
                // ciocche tirate da un orecchio all'altro
                for (int i = 0; i < 5; i++)
                {
                    var t = T("Capelli", c);
                    int primo = t.V.Count;
                    float z0 = .052f - .03f * i;
                    for (int j = 0; j <= 6; j++)
                        for (int l = 0; l < 3; l++)
                        {
                            float fi = Rad(-72 + 21 * j), z = z0 + (l - 1) * .0095f * (j == 6 ? .2f : 1) - .012f * (float)Math.Sin(fi);
                            var d = Vector3.Normalize(new Vector3((float)Math.Sin(fi), (float)Math.Cos(fi), z / .125f));
                            t.V.Add(SulCranio(a, d, l == 1 ? .0045f : -.0008f));
                        }
                    for (int j = 0; j < 6; j++) for (int l = 0; l < 2; l++) { int p = primo + j * 3 + l, d = p + 3; t.T.AddRange(new[] { p, p + 1, d, p + 1, d + 1, d }); }
                }
                break;
            case Capelli.Rasati:
                Folti(22, 5, Linea(0, .24f, 40, .238f, 56, .23f, 66, .195f, 77, .145f, 88, .162f, 104, .155f, 124, .09f, 180, .055f), (ang, k) => .0045f, 0, 0, colore: Misto(a.Pelle, c, .66f));
                break;
            case Capelli.Chignon:
                Folti(24, 6, Linea(0, .246f, 30, .236f, 55, .215f, 72, .175f, 90, .15f, 120, .09f, 180, .05f), (ang, k) => .009f + .006f * M(k * 2), .0028f, .0015f);
                if (id != "vecchia") Palla(T("Chignon", c), new Vector3(0, .2f, -.16f), new Vector3(.058f, .054f, .046f), 0, .06f);
                break;
            case Capelli.Raccolto:
                Folti(24, 7, Linea(0, .238f, 25, .234f, 50, .222f, 70, .165f, 84, .14f, 96, .155f, 122, .085f, 180, .055f),
                    (ang, k) => .010f + .028f * M(k * 1.6f), .0035f, .001f, 25);
                Palla(T("Chignon", c), new Vector3(0, .285f, -.12f), new Vector3(.055f, .05f, .048f), 0, .07f);
                break;
            case Capelli.Crocchia:
                Folti(24, 6, Linea(0, .246f, 30, .238f, 55, .22f, 72, .165f, 86, .15f, 100, .155f, 122, .09f, 180, .055f), (ang, k) => .008f + .007f * M(k * 2), .0028f, .001f);
                Palla(T("Crocchia", c), new Vector3(.004f, .338f, -.035f), new Vector3(.062f, .044f, .058f), -7, .08f, 10);
                foreach (int l in new[] { -1, 1 }) // due ciocche sfuggite
                    Tessuto.Tubo(T("Ciocca", c), new[] { new Tessuto.Anello(.07f - .015f * l, .001f, .001f, .001f, l * .124f, .062f), new Tessuto.Anello(.11f, .0042f, .005f, .005f, l * .129f, .058f),
                        new Tessuto.Anello(.16f, .005f, .006f, .006f, l * .123f, .058f), new Tessuto.Anello(.205f, .004f, .005f, .005f, l * .114f, .055f) }, 4, false, false);
                break;
            case Capelli.Ricci:
            case Capelli.Permanente:
            {
                bool perma = a.Capelli == Capelli.Permanente;
                Folti(perma ? 28 : 24, 8, perma ? Linea(0, .240f, 30, .238f, 52, .222f, 68, .16f, 82, .105f, 120, .06f, 180, .045f) : Linea(0, .240f, 30, .238f, 52, .222f, 68, .165f, 84, .12f, 120, .075f, 180, .05f),
                    (ang, k) => (perma ? .031f : .027f) * (.7f + .3f * M(k * 3)), 0, .003f, 0, true);
                break;
            }
            case Capelli.Caschetto:
                Folti(28, 8, ang => Linea(0, .238f, 25, .232f, 45, .226f, 56, .19f, 64, .045f, 75, .02f, 120, .012f, 180, .015f)(ang) + .012f * G((ang + .45f) / .3f),
                    (ang, k) => .010f + .010f * M(k * 2) * (1 - k * .4f) + .008f * G((k - .25f) / .2f), .003f, .0025f);
                break;
            case Capelli.Lunghi:
                // dietro le orecchie, con la riga da una parte e le onde fino alle spalle
                Folti(28, 9, ang => Linea(0, .240f, 40, .236f, 58, .2f, 74, .158f, 90, .165f, 99, .14f, 109, -.005f, 125, -.03f, 180, -.04f)(ang) + .016f * G((ang - .3f) / .28f),
                    (ang, k) => .010f + .012f * M(k * 2) * (1 - .3f * k) + .006f * Onda(k * 13 + 1) * (1 - k), .004f, .0045f, 14);
                break;
            case Capelli.Onde:
                Folti(24, 7, Linea(0, .24f, 25, .236f, 48, .238f, 64, .2f, 77, .135f, 88, .16f, 104, .15f, 124, .085f, 180, .05f),
                    (ang, k) => .009f + .012f * M(k * 2) + .024f * G((ang + .45f) / .75f) * M(k * 3.5f) * (1 - .8f * k), .0045f, .002f, 48);
                break;
            case Capelli.Frangetta:
                Folti(28, 8, Linea(0, .2255f, 34, .2235f, 47, .216f, 56, .17f, 64, .05f, 76, .022f, 120, .016f, 180, .018f),
                    (ang, k) => .011f + .008f * M(k * 2) + .006f * G((k - .25f) / .2f), .0028f, .0028f);
                break;
            case Capelli.Trecce:
            case Capelli.Codini:
                Folti(24, 6, Linea(0, .248f, 20, .242f, 48, .23f, 64, .195f, 76, .15f, 90, .155f, 110, .13f, 125, .085f, 180, .055f), (ang, k) => .009f + .007f * M(k * 2) - .006f * G(ang / .12f) * k, .0025f, .001f);
                foreach (int l in new[] { -1, 1 })
                {
                    if (a.Capelli == Capelli.Codini)
                    {
                        Palla(T("Codino", c), new Vector3(l * .178f, .208f, -.035f), new Vector3(.037f, .062f, .04f), l * 26, .1f);
                        Palla(T("Nastro", a.Cappotto), new Vector3(l * .136f, .25f, -.03f), new Vector3(.013f, .021f, .021f), l * 20, 0, 6, 3);
                        continue;
                    }
                    var anelli = new List<Tessuto.Anello>();
                    for (int k = 0; k <= 9; k++)
                    {
                        float r = (k == 0 ? .004f : k == 1 ? .02f : (k % 2 == 0 ? .0185f : .029f) - .0008f * (9 - k)), y = -.135f + .029f * k;
                        anelli.Add(new Tessuto.Anello(y, r, r, r, l * (.137f + .02f * M((.12f - y) / .2f)), -.035f));
                    }
                    Tessuto.Tubo(T("Treccia", c), anelli, 6);
                    Palla(T("Nastro", a.Cappotto), new Vector3(l * .157f, -.107f, -.035f), new Vector3(.024f, .012f, .024f), 0, 0, 6, 3);
                }
                break;
        }

        // ---- in testa ----
        Tessuto.Anello Fascia(float y, float fuori, float avanti = 0, float alza = 0)
        { var s = Sezione(a, y); return new Tessuto.Anello(y + alza, s.X + fuori, s.Y + fuori + avanti, s.Z + fuori); }
        // calotta dal bordo in su, inclinata all'indietro: la fronte resta scoperta
        void Berretto(string nome, int colore, float pende, params Tessuto.Anello[] anelli)
        {
            var t = T(nome, colore);
            int primo = t.V.Count;
            Tessuto.Tubo(t, anelli, 18, true, true);
            for (int i = primo; i < t.V.Count; i++) { var p = t.V[i]; p.Y += p.Z * pende; t.V[i] = p; }
        }
        void Visiera(int colore, float y, float lunga, float giu, float pende)
        {
            var t = T("Visiera", colore);
            int primo = t.V.Count;
            var s = Sezione(a, y);
            for (int j = 0; j <= 8; j++)
            {
                float ang = Rad(-56 + 14 * j), k = (float)Math.Cos((j - 4) / 4f * 1.5f);
                var p = Cranio(s + new Vector3(.011f), y, ang); p.Y += p.Z * pende;
                var fuori = p + new Vector3(p.X * .12f * k, -giu * k, lunga * k);
                t.V.Add(p); t.V.Add(fuori); t.V.Add(fuori - Vector3.UnitY * .005f); t.V.Add(p - Vector3.UnitY * .007f);
            }
            for (int j = 0; j < 8; j++)
                for (int f = 0; f < 3; f++) { int p = primo + j * 4 + f, d = p + 4; t.T.AddRange(new[] { p, p + 1, d, d, p + 1, d + 1 }); }
        }
        void Occhiali(int colore)
        {
            var t = T("Montatura", colore);
            for (int l = -1; l <= 1; l += 2)
            {
                int primo = t.V.Count;
                const int n = 10;
                for (int i = 0; i < n; i++)
                {
                    float ang = i * 6.2832f / n, si = (float)Math.Sin(ang), co = (float)Math.Cos(ang);
                    float x = Math.Sign(si) * (float)Math.Pow(Math.Abs(si), .8f), y = Math.Sign(co) * (float)Math.Pow(Math.Abs(co), .8f);
                    for (int f = 0; f < 3; f++) // fronte e spessore
                        t.V.Add(new Vector3(l * a.Occhi + x * (f == 0 ? .0265f : .0305f), .1395f + y * (f == 0 ? .0215f : .0255f), .1275f - Math.Abs(l * a.Occhi + x * .03f) * .06f - (f == 2 ? .005f : 0)));
                }
                for (int i = 0; i < n; i++)
                    for (int f = 0; f < 2; f++) { int p = primo + i * 3 + f, d = primo + (i + 1) % n * 3 + f; t.T.AddRange(new[] { p, d, p + 1, d, d + 1, p + 1 }); }
                // stanghetta fin dietro l'orecchio
                Barra(t, new Vector3(l * (a.Occhi + .029f), .1455f, .1225f), new Vector3(l * .1285f, .1475f, .07f), .0022f);
                Barra(t, new Vector3(l * .1285f, .1475f, .07f), new Vector3(l * .1305f, .1475f, -.012f), .0022f);
            }
            Barra(t, new Vector3(-a.Occhi + .0275f, .146f, .1255f), new Vector3(a.Occhi - .0275f, .146f, .1255f), .0022f);
        }
        const int oro = 0xc9a44c;
        // al lobo, appesi all'orecchio vero
        void Orecchini(int colore, Vector3 r, float giu)
        {
            for (int l = -1; l <= 1; l += 2)
                Palla(T("Orecchino", colore), new Vector3(l * (Sezione(a, .098f).X + .0085f * a.Orecchie), .128f - .032f * a.Orecchie - giu, -.001f), r, 0, 0, 6, 4);
        }
        switch (id)
        {
            case "figlia": // fiocco posato sui capelli
                foreach (int l in new[] { -1, 1 }) Palla(T("Nastro", a.Cappotto), SulCranio(a, Vector3.Normalize(new Vector3(-.62f + l * .12f, .62f + l * .06f, .5f)), .024f), new Vector3(.024f, .015f, .012f), 40 + l * 14, 0, 6, 4);
                break;
            case "anna": Orecchini(oro, new Vector3(.005f, .009f, .005f), .006f); break;
            case "concetta": Orecchini(oro, new Vector3(.010f, .012f, .010f), .004f); break;
            case "predicatore1": Orecchini(0xfffaf0, new Vector3(.011f, .011f, .011f), .003f); break;
            case "fioraia":
                Orecchini(oro, new Vector3(.006f, .012f, .006f), .008f);
                Palla(T("Fiore", 0xe8c33a), SulCranio(a, Vector3.Normalize(new Vector3(.8f, .42f, .55f)), .032f), new Vector3(.026f, .024f, .016f), 0, .22f, 10);
                break;
            case "parroco": Occhiali(0x6b5a3a); break;
            case "lucia": Occhiali(0x5a1f1c); break;
            case "bimbo3": Occhiali(0x2a3a5a); break;
            case "vecchia":
                Guscio(T, "Fazzoletto", 0x1c191e, a, 24, 7, Linea(0, .268f, 30, .258f, 55, .232f, 70, .15f, 82, .03f, 100, -.01f, 180, -.03f),
                    (ang, k) => .016f + .006f * M(k * 3) * (1 - k) , null, .002f, .004f);
                break;
            case "mimmo":
                Berretto("Fascia berretto", 0x14181f, .1f, Fascia(.236f, .011f), Fascia(.236f, .0125f, 0, .028f));
                Berretto("Berretto", 0x1f3350, .12f, Fascia(.236f, .012f, 0, .024f), Fascia(.236f, .03f, .004f, .046f), Fascia(.236f, .026f, .002f, .058f), Fascia(.236f, -.02f, 0, .066f));
                Visiera(0x0e0e10, .238f, .046f, .012f, .1f);
                Palla(T("Fregio", oro), new Vector3(0, .2745f, .129f), new Vector3(.015f, .011f, .005f), 0, 0, 6, 3);
                break;
            case "agente1":
            case "agente2":
                Berretto("Fascia berretto", 0xe8e4d8, .1f, Fascia(.236f, .011f), Fascia(.236f, .0125f, 0, .024f));
                Berretto("Berretto", a.Cappotto, .16f, Fascia(.236f, .012f, 0, .021f), Fascia(.236f, .036f, .006f, .048f), Fascia(.236f, .033f, .004f, .058f), Fascia(.236f, -.02f, 0, .066f));
                Visiera(0x0e0e10, .238f, .044f, .014f, .1f);
                Palla(T("Fregio", oro), new Vector3(0, .283f, .139f), new Vector3(.013f, .015f, .005f), 0, 0, 6, 3);
                break;
            case "salvatore":
                Berretto("Coppola", 0x4a4438, .17f, Fascia(.232f, .008f), Fascia(.232f, .016f, .006f, .014f), Fascia(.232f, .015f, .012f, .03f), Fascia(.232f, -.008f, .008f, .049f), Fascia(.232f, -.055f, 0, .058f));
                Visiera(0x3a352c, .234f, .036f, .008f, .17f);
                break;
            case "bimbo2":
                Guscio(T, "Berretta", 0x3562a0, a, 18, 5, ang => .247f, (ang, k) => .012f + .008f * M(k * 2));
                Guscio(T, "Risvolto berretta", 0xd8c23a, a, 18, 3, ang => .234f, (ang, k) => .017f, ang => .26f);
                Palla(T("Pompon", 0xd8c23a), new Vector3(0, .34f, -.01f), new Vector3(.03f, .028f, .03f), 0, .1f, 6);
                break;
        }
    }

    // il punto del cranio in una direzione, dal centro della testa
    static Vector3 SulCranio(Aspetto a, Vector3 d, float fuori)
    {
        var c = new Vector3(0, .17f, 0);
        float dentro = 0, oltre = .2f;
        for (int i = 0; i < 18; i++)
        {
            float m = (dentro + oltre) * .5f; var p = c + d * m; var s = Sezione(a, p.Y);
            bool sta = p.Y < .297f && Math.Pow(Math.Abs(p.X) / s.X, Squadra) + Math.Pow(Math.Abs(p.Z) / (p.Z > 0 ? s.Y : s.Z), Squadra) < 1;
            if (sta) dentro = m; else oltre = m;
        }
        return c + d * (dentro + fuori);
    }

    static void Barra(Tessuto.Telo t, Vector3 da, Vector3 a, float r)
    {
        int primo = t.V.Count;
        var d = Vector3.Normalize(a - da);
        var lato = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d)) * r; var su = Vector3.Normalize(Vector3.Cross(d, lato)) * r;
        foreach (var p in new[] { da, a }) { t.V.Add(p + su); t.V.Add(p + lato - su * .5f); t.V.Add(p - lato - su * .5f); }
        for (int i = 0; i < 3; i++) { int p = primo + i, q = primo + (i + 1) % 3; t.T.AddRange(new[] { p, p + 3, q, q, p + 3, q + 3 }); }
    }
}
