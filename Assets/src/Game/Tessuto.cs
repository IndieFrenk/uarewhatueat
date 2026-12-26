using System;
using System.Collections.Generic;
using System.Numerics;

// Le parti morbide di una persona (busto, collo, braccia, gambe, gonne, stoffe appoggiate) e la loro
// deformazione, più le pose dei gesti e le espressioni. Niente UnityEngine: la usa anche tools/Anteprima.

public enum Umore { Neutro, Sorride, Ride, Triste, Preoccupato, Stanco }

/// <summary>Il viso di un umore: angoli della bocca, apertura, sopracciglia (alzata e punta interna), palpebre, guance, capo.</summary>
public struct Volto
{
    public float Sorriso, Aperta, Alza, Interno, Palpebra, Guance, China;
    public Volto(float s, float a, float alza, float interno, float palpebra, float guance, float china)
    { Sorriso = s; Aperta = a; Alza = alza; Interno = interno; Palpebra = palpebra; Guance = guance; China = china; }

    public static Volto Di(Umore u) => u switch
    {
        Umore.Sorride => new Volto(1, 0, .001f, 0, .15f, 1, 0),
        Umore.Ride => new Volto(1.3f, .5f, .005f, 0, .45f, 1.3f, -5),
        Umore.Triste => new Volto(-1, 0, 0, 15, .35f, 0, 9),
        Umore.Preoccupato => new Volto(-.5f, .08f, .006f, 19, 0, 0, 2),
        Umore.Stanco => new Volto(-.3f, 0, -.004f, 3, .55f, 0, 7),
        _ => default
    };

    /// <summary>L'umore di un paesano quando nessuno lo decide.</summary>
    public static Umore Solito(string id) => id switch
    {
        "predicatore0" or "predicatore1" or "fioraia" or "concetta" or "anna" or "figlia" or "bimbo1" or "bimbo2" or "bimbo4" => Umore.Sorride,
        "protagonista" or "vecchia" or "salvatore" or "agente1" => Umore.Stanco,
        "lucia" => Umore.Preoccupato,
        _ => Umore.Neutro
    };
}

/// <summary>Angoli di un gesto (gradi): x negativa = avanti; "Dentro" porta le mani verso il centro; [0] sinistra, [1] destra.</summary>
public struct Atto
{
    public float Braccio0, Braccio1, Gomito0, Gomito1, Dentro0, Dentro1, Fuori0, Fuori1, Polso0, Polso1, Dita0, Dita1;
    public float Busto, Torsione, Capo, Salto, Passetto, Gambe;

    public static Atto Di(Gesture g, float t, float respiro)
    {
        var p = new Atto { Braccio0 = -5 + respiro, Braccio1 = -5 + respiro, Gomito0 = -9, Gomito1 = -9, Dita0 = 22, Dita1 = 22 };
        switch (g)
        {
            case Gesture.Parla:
                if (t % 3.4f < 2.2f) { p.Braccio1 = -24 + 9 * S(t * 3.1f); p.Gomito1 = -62 + 22 * S(t * 4.3f); p.Polso1 = -16 * S(t * 4.3f - .9f); p.Dita1 = 8; p.Capo = 3 * S(t * 5); }
                break;
            case Gesture.Beve:
                p.Gomito0 = p.Gomito1 = -35; p.Dita1 = 65;
                if (t % 7 < 1.8f) { p.Braccio1 = -38; p.Gomito1 = -112; p.Capo = -12; p.Dentro1 = 18; } else p.Braccio1 = -18;
                break;
            case Gesture.Fuma:
                p.Dita1 = 45;
                if (t % 6 < 1.6f) { p.Braccio1 = -32; p.Gomito1 = -118; p.Dentro1 = 24; } else { p.Braccio1 = -8; p.Gomito1 = -30; }
                break;
            case Gesture.Siede: p.Braccio0 = p.Braccio1 = -28; p.Gomito0 = p.Gomito1 = -38; p.Polso0 = p.Polso1 = 10; break;
            case Gesture.Borsa: p.Braccio1 = -3; p.Gomito1 = -4; p.Dita1 = 80; break;
            case Gesture.Spazza:
                p.Torsione = 16 * S(t * 2.2f); p.Busto = 12; p.Braccio0 = -40; p.Gomito0 = -35; p.Braccio1 = -22; p.Gomito1 = -55;
                p.Dentro0 = 26; p.Dentro1 = 8; p.Dita0 = p.Dita1 = 75; p.Capo = 10;
                break;
            case Gesture.Prega:
                float prega = t % 16;
                p.Capo = 16; p.Dita1 = 6;
                if (prega < 3) // segno della croce: fronte, petto, spalle
                {
                    p.Braccio1 = -42; p.Gomito1 = prega < .8f ? -128 : prega < 1.6f ? -95 : -105; p.Torsione = prega < 1.6f ? 0 : prega < 2.3f ? -4 : 4;
                    p.Dentro1 = prega < 1.6f ? 30 : prega < 2.3f ? 55 : 5;
                }
                else { p.Braccio0 = p.Braccio1 = -24; p.Gomito0 = p.Gomito1 = -85; p.Dentro0 = p.Dentro1 = 34; p.Dita0 = p.Dita1 = 4; } // mani giunte
                break;
            case Gesture.Fissa: p.Capo = -3; p.Braccio0 = p.Braccio1 = -2; break;
            case Gesture.Serve: p.Braccio1 = -22; p.Gomito1 = -72; p.Polso1 = 14; p.Dita1 = 45; break;
            case Gesture.Lavora:
                p.Busto = 30 + 9 * S(t * 2.6f); p.Braccio0 = -45 + 22 * S(t * 2.6f); p.Braccio1 = p.Braccio0 - 10; p.Gomito0 = p.Gomito1 = -22;
                p.Polso0 = p.Polso1 = -12 * S(t * 2.6f - 1); p.Dita0 = p.Dita1 = 50;
                break;
            case Gesture.Scrive: // il quaderno nella sinistra, la penna nella destra, testa china
                p.Braccio0 = -20; p.Gomito0 = -78; p.Dentro0 = 28; p.Polso0 = -8; p.Dita0 = 35;
                p.Braccio1 = -22 + S(t * 9) * (t % 5 < 3.6f ? 1.2f : 0); p.Gomito1 = -80; p.Dentro1 = 30 + 3 * S(t * 1.3f);
                p.Polso1 = t % 5 < 3.6f ? 5 * S(t * 11) : -6; p.Dita1 = 68; p.Capo = 27; p.Busto = 6;
                break;
            case Gesture.Abbraccia:
                p.Braccio0 = p.Braccio1 = -74 + 3 * S(t * 1.4f); p.Gomito0 = p.Gomito1 = -48; p.Dentro0 = 42; p.Dentro1 = 36;
                p.Fuori0 = p.Fuori1 = 8; p.Polso0 = p.Polso1 = -20; p.Dita0 = p.Dita1 = 30; p.Busto = 10; p.Capo = 8;
                break;
            case Gesture.Gioca: // saltelli e finte rincorse sul posto
                float salto = Math.Abs(S(t * 5.2f));
                p.Salto = .11f * salto; p.Passetto = .13f * S(t * 1.9f); p.Gambe = 40 * (1 - salto);
                p.Braccio0 = -55 + 45 * S(t * 5.2f); p.Braccio1 = -55 - 45 * S(t * 5.2f); p.Gomito0 = p.Gomito1 = -55;
                p.Fuori0 = p.Fuori1 = 18; p.Torsione = 18 * S(t * 2.6f); p.Busto = 8; p.Dita0 = p.Dita1 = 5; p.Capo = -6;
                break;
            case Gesture.Cucina: // la sinistra tiene la pentola, la destra gira il mestolo
                p.Braccio0 = -26; p.Gomito0 = -55; p.Dentro0 = 10; p.Dita0 = 65;
                p.Braccio1 = -30 + 7 * S(t * 3.4f); p.Gomito1 = -68; p.Dentro1 = 18 + 14 * C(t * 3.4f);
                p.Polso1 = 9 * S(t * 3.4f - .7f); p.Dita1 = 75; p.Capo = 17; p.Busto = 7;
                break;
            case Gesture.Saluta:
                p.Braccio1 = -95; p.Gomito1 = -70; p.Fuori1 = 18 * S(t * 9); p.Polso1 = 20 * S(t * 9 - 1); p.Dita1 = 4;
                break;
        }
        return p;
    }

    static float S(float x) => (float)Math.Sin(x);
    static float C(float x) => (float)Math.Cos(x);
}

/// <summary>Come si piega una maglia.</summary>
public enum Zona { Rigida, Busto, Corpo, Collo, Braccio, Gamba }

/// <summary>Una mesh: sta sul giunto "Giunto" (le morbide su "figura"), nella scatola Centro/Misura, con i vertici a riposo.</summary>
public sealed class Maglia
{
    public string Nome, Giunto;
    public int Colore, Lato;
    public Zona Zona;
    public Vector3 Centro, Misura = Vector3.One;
    public Vector3[] V, N;
    public int[] Tri;
}

public static class Tessuto
{
    // giunti, nell'ordine di Posa: i doppi sono sinistro e destro
    public const int Bacino = 0, Busto = 1, Testa = 2, Spalla = 3, Gomito = 5, Polso = 7, Anca = 9, Ginocchio = 11, Caviglia = 13, Giunti = 15;

    /// <summary>I giunti a riposo (braccia lungo i fianchi), nello spazio della figura.</summary>
    public static Vector3[] Riposo(Aspetto a)
    {
        var r = new Vector3[Giunti];
        r[Bacino] = r[Busto] = new Vector3(0, a.Bustoy, 0);
        r[Testa] = r[Busto] + new Vector3(0, .58f + a.Collo, .012f + .0022f * a.Avanti);
        for (int i = 0; i < 2; i++)
        {
            int lato = i * 2 - 1;
            r[Spalla + i] = r[Busto] + new Vector3(lato * Sagoma.SpallaX(a), .45f, 0);
            r[Gomito + i] = r[Spalla + i] - new Vector3(0, .27f, 0);
            r[Polso + i] = r[Gomito + i] - new Vector3(0, .225f, 0);
            r[Anca + i] = new Vector3(lato * Sagoma.AncaX(a), a.Bacinoy, 0);
            r[Ginocchio + i] = r[Anca + i] - new Vector3(0, .415f * a.Gambe, 0);
            r[Caviglia + i] = r[Ginocchio + i] - new Vector3(0, .43f * a.Gambe - .03f, 0);
        }
        return r;
    }

    // ---------------- prisma dei pezzi rigidi ----------------

    /// <summary>Il prisma arrotondato di lato 1 di tutti i pezzi rigidi.</summary>
    public static void Forma(int taper, int n, out Vector3[] v, out int[] tri)
    {
        var vertici = new List<Vector3>();
        var t = new List<int>();
        for (int livello = 0; livello < 4; livello++)
        {
            float y = livello == 0 ? -.5f : livello == 1 ? -.34f : livello == 2 ? .34f : .5f;
            float raggio = (livello == 0 || livello == 3 ? .34f : .5f) * (1 + y * taper * .01f);
            for (int i = 0; i < n; i++)
            {
                float a = i * (float)Math.PI * 2 / n;
                vertici.Add(new Vector3((float)Math.Sin(a) * raggio, y, (float)Math.Cos(a) * raggio));
                int j = livello * n + i, k = livello * n + (i + 1) % n;
                if (livello < 3) t.AddRange(new[] { j, k, j + n, k, k + n, j + n });
                if (i > 0 && i < n - 1 && livello == 0) t.AddRange(new[] { 0, k, j });
                if (i > 0 && i < n - 1 && livello == 3) t.AddRange(new[] { 3 * n, j, k });
            }
        }
        v = vertici.ToArray(); tri = t.ToArray();
    }

    public static Vector3[] Normali(Vector3[] v, int[] tri)
    {
        var n = new Vector3[v.Length];
        for (int i = 0; i < tri.Length; i += 3)
        {
            var f = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]);
            for (int k = 0; k < 3; k++) n[tri[i + k]] += f;
        }
        for (int i = 0; i < n.Length; i++) if (n[i] != Vector3.Zero) n[i] = Vector3.Normalize(n[i]);
        return n;
    }

    static Quaternion Gradi(float x, float y, float z)
        => Quaternion.CreateFromYawPitchRoll(y * .0174533f, x * .0174533f, z * .0174533f); // ordine di Unity

    // ---------------- cucitura ----------------

    internal sealed class Telo
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<int> T = new List<int>();
    }

    internal struct Anello
    {
        public float Y, Rx, Davanti, Dietro, X, Z;
        public Anello(float y, float rx, float davanti, float dietro, float x = 0, float z = 0)
        { Y = y; Rx = rx; Davanti = davanti; Dietro = dietro; X = x; Z = z; }
    }

    // sezione un po' squadrata: la stoffa davanti resta piatta
    const float Squadra = 2.4f;
    static Vector3 Punto(Anello r, float ang)
    {
        float s = (float)Math.Sin(ang), c = (float)Math.Cos(ang);
        float x = Math.Sign(s) * (float)Math.Pow(Math.Abs(s), 2 / Squadra), z = Math.Sign(c) * (float)Math.Pow(Math.Abs(c), 2 / Squadra);
        return new Vector3(r.X + r.Rx * x, r.Y, r.Z + z * (z > 0 ? r.Davanti : r.Dietro));
    }

    // anelli dal basso in alto
    internal static void Tubo(Telo t, IList<Anello> anelli, int n, bool fondo = true, bool cima = true, bool doppio = false)
    {
        int primo = t.V.Count;
        foreach (var r in anelli)
            for (int i = 0; i < n; i++) t.V.Add(Punto(r, i * 6.2831853f / n));
        var facce = new List<int>();
        for (int l = 0; l < anelli.Count - 1; l++)
            for (int i = 0; i < n; i++)
            {
                int j = primo + l * n + i, k = primo + l * n + (i + 1) % n;
                facce.AddRange(new[] { j, k, j + n, k, k + n, j + n });
            }
        void Tappo(int anello, bool sopra)
        {
            var r = anelli[anello];
            int centro = t.V.Count; t.V.Add(new Vector3(r.X, r.Y, r.Z));
            for (int i = 0; i < n; i++)
            {
                int j = primo + anello * n + i, k = primo + anello * n + (i + 1) % n;
                facce.AddRange(sopra ? new[] { centro, j, k } : new[] { centro, k, j });
            }
        }
        if (fondo) Tappo(0, false);
        if (cima) Tappo(anelli.Count - 1, true);
        t.T.AddRange(facce);
        if (!doppio) return;
        // il rovescio: vertici propri, se no le normali si annullano
        int quanti = t.V.Count - primo;
        for (int i = 0; i < quanti; i++) t.V.Add(t.V[primo + i]);
        for (int i = 0; i < facce.Count; i += 3) t.T.AddRange(new[] { facce[i] + quanti, facce[i + 2] + quanti, facce[i + 1] + quanti });
    }

    static Anello Allarga(Anello r, float k) => new Anello(r.Y, r.Rx + k, r.Davanti + k, r.Dietro + k, r.X, r.Z);

    static Anello Tra(IList<Anello> l, float y)
    {
        if (y <= l[0].Y) return l[0];
        for (int i = 1; i < l.Count; i++)
            if (y <= l[i].Y)
            {
                Anello a = l[i - 1], b = l[i];
                float k = (y - a.Y) / (b.Y - a.Y);
                return new Anello(y, a.Rx + (b.Rx - a.Rx) * k, a.Davanti + (b.Davanti - a.Davanti) * k, a.Dietro + (b.Dietro - a.Dietro) * k);
            }
        return l[l.Count - 1];
    }

    // braccia e gambe: anelli (distanza dal giunto, mezza larghezza, mezza profondità); "da/a" = tratto di un colore
    static Anello[] Tratto(Vector3 origine, (float s, float rx, float rz)[] profilo, float da, float a, float piu = 0)
    {
        (float s, float rx, float rz) A(float s)
        {
            for (int i = 1; i < profilo.Length; i++)
                if (s <= profilo[i].s)
                {
                    var p = profilo[i - 1]; var q = profilo[i];
                    float k = Math.Max(0, (s - p.s) / (q.s - p.s));
                    return (s, p.rx + (q.rx - p.rx) * k, p.rz + (q.rz - p.rz) * k);
                }
            var u = profilo[profilo.Length - 1];
            return (s, u.rx, u.rz);
        }
        var punti = new List<(float s, float rx, float rz)> { A(da) };
        foreach (var p in profilo) if (p.s > da + .008f && p.s < a - .008f) punti.Add(p);
        punti.Add(A(a));
        var anelli = new Anello[punti.Count];
        for (int i = 0; i < punti.Count; i++)
        {
            var p = punti[punti.Count - 1 - i];
            anelli[i] = new Anello(origine.Y - p.s, p.rx + piu, p.rz + piu, p.rz + piu, origine.X, origine.Z);
        }
        return anelli;
    }

    // busto: dai fianchi alle spalle, con pancia, petto e gobba
    static Anello[] Tronco(Aspetto a)
    {
        float s = a.Spalle, b = a.Bacino, y0 = a.Bustoy, p = a.Pancia;
        var l = new List<Anello>();
        void R(float y, float rx, float davanti, float dietro)
        {
            if (p > 0)
            {
                float g = (float)Math.Exp(-Math.Pow((y - .13f) / .12f, 2));
                rx += Math.Max(0, .15f + .11f * p - rx) * g;
                davanti += Math.Max(0, .13f + .09f * p - davanti) * g;
            }
            if (a.Petto > 3) davanti += .014f * (float)Math.Exp(-Math.Pow((y - .38f) / .08f, 2));
            if (a.Curva > 10) dietro += .05f * (float)Math.Exp(-Math.Pow((y - .39f) / .1f, 2));
            l.Add(new Anello(y0 + y, rx, davanti, dietro));
        }
        R(-.07f, .13f * b, .09f, .095f);
        R(-.03f, .168f * b, .115f, .12f);
        R(.04f, .172f * b, .12f, .122f);
        R(.11f, .165f * b * (.5f + .5f * s), .12f, .118f);
        R(.18f, .175f * s, .122f, .12f);
        R(.26f, .198f * s, .13f, .125f);
        R(.35f, .218f * s, .134f, .13f);
        R(.44f, .232f * s, .13f, .128f);
        R(.50f, .212f * s, .118f, .116f);
        R(.545f, .15f * s, .09f, .09f);
        R(.568f, a.ColloW * .45f, .055f, .055f);
        return l.ToArray();
    }

    static Anello[] Gonnella(Aspetto a, Pezzo p)
    {
        float cima = a.Bustoy + p.Y, b = a.Bacino;
        float rx0 = .178f * b, rz0 = .128f + (a.Pancia > .5f ? .06f * a.Pancia : 0);
        var l = new Anello[9];
        for (int i = 0; i < 9; i++)
        {
            float k = (8 - i) / 8f, apre = (float)Math.Pow(Math.Min(1, k * 1.7f), .7f); // si apre già sui fianchi
            float rx = rx0 + (p.W * .5f - rx0) * apre, rz = rz0 + (Math.Max(rz0, p.D * .5f) - rz0) * apre;
            l[i] = new Anello(cima - p.H * k, rx, rz, rz);
        }
        return l;
    }

    static int Scuro(int c, float k)
        => (int)((c >> 16 & 255) * k) << 16 | (int)((c >> 8 & 255) * k) << 8 | (int)((c & 255) * k);

    // pezzi del busto che sono stoffa o decorazione appoggiata, non oggetti
    static bool Appoggiato(Pezzo p)
    {
        if (p.Giunto != "busto") return false;
        switch (p.Nome)
        {
            case "Grembiule": case "Scialle": case "Gilet": case "Cintura": case "Fascia": case "Cinturone": return true;
            case "Colletto": case "Cuffia": case "Imbottitura": case "Archetto": case "Spallina": case "Nodo": case "Papillon": return false;
            case "Riga" when p.D > .2f: return true;
            default: return p.D <= .05f && Math.Abs(p.Z) > .08f;
        }
    }

    // quanto sta sopra la stoffa: a strati, per non compenetrarsi
    static float Strato(string nome) => nome switch
    {
        "Camicia" or "Gilet" or "Costa" => .004f,
        "Grembiule" => .009f,
        "Macchia" or "Bottone" or "Farina" or "Tacca" => .014f,
        "Fiore" => .0115f,
        "Cuore" => .0165f,
        _ => .0105f
    };

    static bool Tondo(string nome)
        => nome == "Bottone" || nome == "Fiore" || nome == "Macchia" || nome == "Collana" || nome == "Rosario" || nome == "Farina" || nome == "Spilla" || nome == "Cuore";

    static readonly Dictionary<string, List<Maglia>> cuciti = new Dictionary<string, List<Maglia>>();
    static readonly Dictionary<string, List<Pezzo>> singoli = new Dictionary<string, List<Pezzo>>();

    /// <summary>
    /// I pezzi che restano da soli (si muovono o sono unici) e le maglie cucite: rigide unite per giunto e colore,
    /// e morbide (busto, collo, arti, gonne, stoffe appoggiate).
    /// </summary>
    public static void Cuci(string id, bool bambino, out List<Pezzo> soli, out List<Maglia> maglie)
    {
        string chiave = id + (bambino ? "*" : "");
        if (cuciti.TryGetValue(chiave, out maglie)) { soli = singoli[chiave]; return; }
        var a = Aspetto.Per(id, bambino);
        var pezzi = Sagoma.Pezzi(id, bambino);
        var r = Riposo(a);
        soli = new List<Pezzo>();
        var m = maglie = new List<Maglia>();
        var teli = new Dictionary<(string nome, int colore, Zona zona, int lato, string giunto), Telo>();
        Telo T(string nome, int colore, Zona zona, int lato = 0, string giunto = "figura")
        {
            var k = (nome, colore, zona, lato, giunto);
            if (!teli.TryGetValue(k, out var t)) teli[k] = t = new Telo();
            return t;
        }

        bool Ha(string giunto) => pezzi.Exists(p => p.Giunto == giunto);
        var gonne = pezzi.FindAll(p => p.Giunto == "~gonna");
        bool maniche = Ha("~maniche"), stivali = Ha("~stivali");

        // ---- busto, collo, gonne ----
        var tronco = Tronco(a);
        // fino alla vita sono pantaloni, sopra la maglia
        Tubo(T("Pantaloni", a.Pantaloni, Zona.Busto), new[] { tronco[0], tronco[1], Tra(tronco, a.Bustoy + .045f) }, 18, true, false);
        var maglione = new List<Anello> { Allarga(Tra(tronco, a.Bustoy + .025f), .004f) };
        foreach (var q in tronco) if (q.Y > a.Bustoy + .035f) maglione.Add(q);
        Tubo(T("Cardigan", a.Cappotto, Zona.Busto), maglione, 18, false);
        float collo = a.ColloW * .5f, ty = r[Testa].Y;
        var anelliCollo = new List<Anello>();
        foreach (var y in new[] { -.1f - a.Collo, -.06f, -.035f, -.01f, .015f, .04f, .068f })
            anelliCollo.Add(new Anello(ty + y, collo, collo, collo, 0, r[Testa].Z - .012f));
        Tubo(T("Collo", a.Pelle, Zona.Collo), anelliCollo, 12);
        var gonnelle = new List<Anello[]>();
        foreach (var g in gonne)
        {
            var anelli = Gonnella(a, g);
            gonnelle.Add(anelli);
            Tubo(T(g.Nome, g.Colore, Zona.Corpo), anelli, 20, false, false, true);
        }

        // ---- braccia e gambe ----
        float grosso = .5f + .5f * a.Spalle, spalle = a.Spalle, G = a.Gambe;
        var braccio = new (float, float, float)[]
        {
            (-.045f, .03f * grosso, .04f * grosso), (-.025f, .058f * grosso * spalle, .068f * grosso), (.01f, .07f * grosso * spalle, .082f * grosso),
            (.07f, .068f * grosso * spalle, .081f * grosso), (.15f, .062f * grosso, .076f * grosso), (.22f, .059f * grosso, .072f * grosso),
            (.248f, .058f * grosso, .071f * grosso), (.27f, .058f * grosso, .071f * grosso), (.292f, .058f * grosso, .07f * grosso),
            (.33f, .061f * grosso, .072f * grosso), (.40f, .056f * grosso, .065f * grosso), (.47f, .048f * grosso, .056f * grosso), (.505f, .044f * grosso, .052f * grosso)
        };
        float h = .415f * G, c = .43f * G - .03f, fianco = .095f * (.4f + .6f * a.Bacino), sotto = gonnelle.Count > 0 && !maniche ? .84f : 1;
        if (a.Gambe < 1) grosso *= .94f;
        float attacco = Math.Min(fianco, .172f * a.Bacino - Sagoma.AncaX(a) + .006f);
        var gamba = new (float, float, float)[]
        {
            (-.05f, attacco * .7f * sotto, .075f * sotto), (-.015f, attacco * sotto, .098f * sotto), (.08f, fianco * sotto, .104f * sotto),
            (h * .55f, .084f * sotto, .09f * sotto), (h - .065f, .074f * grosso * sotto, .079f * grosso), (h - .025f, .072f * grosso, .077f * grosso),
            (h, .072f * grosso, .077f * grosso), (h + .025f, .071f * grosso, .076f * grosso), (h + .075f, .072f * grosso, .08f * grosso),
            (h + c * .5f, .066f * grosso, .074f * grosso), (h + c * .82f, .052f * grosso, .057f * grosso), (h + c + .025f, .048f * grosso, .052f * grosso)
        };
        for (int i = 0; i < 2; i++)
        {
            var sp = r[Spalla + i];
            if (maniche) // maniche rimboccate: stoffa fino al gomito, poi la pelle
            {
                Tubo(T("Manica", a.Cappotto, Zona.Braccio, i), Tratto(sp, braccio, -.045f, .30f), 10);
                Tubo(T("Risvolto", a.Cappotto, Zona.Braccio, i), Tratto(sp, braccio, .282f, .345f, .008f), 10);
                Tubo(T("Pelle nuda", a.Pelle, Zona.Braccio, i), Tratto(sp, braccio, .30f, .505f), 10);
            }
            else
            {
                Tubo(T("Manica", a.Cappotto, Zona.Braccio, i), Tratto(sp, braccio, -.045f, .47f), 10);
                Tubo(T("Polsino", a.Sotto, Zona.Braccio, i), Tratto(sp, braccio, .46f, .505f, .002f), 10);
            }
            Tubo(T("Pantaloni", a.Pantaloni, Zona.Gamba, i), Tratto(r[Anca + i], gamba, -.05f, h + c + .025f), 10);
            if (stivali) Tubo(T("Stivale", a.Scarpe, Zona.Gamba, i), Tratto(r[Anca + i], gamba, h + c * .55f, h + c + .03f, .02f), 10);
        }

        // ---- mani, scarpe, capelli e occhi ----
        var mano = pezzi.Find(p => p.Nome == "Mano"); var guanto = pezzi.Find(p => p.Giunto == "~guanto");
        int palmo = guanto.Nome != null ? guanto.Colore : mano.Colore;
        for (int i = 0; i < 2; i++)
        {
            Mano(T("Mano", palmo, Zona.Rigida, 0, "polso" + i), T("Dita", palmo, Zona.Rigida, 0, "dita" + i), i * 2 - 1, mano.W);
            Scarpa(T("Scarpa", a.Scarpe, Zona.Rigida, 0, "caviglia" + i));
            Viso.Occhio(a, (nome, colore) => T(nome, colore, Zona.Rigida, 0, "occhio" + i), T("Sclera", 0xe2d6c6, Zona.Rigida, 0, "testa"), i * 2 - 1);
        }
        Viso.Chioma(id, a, (nome, colore) => T(nome, colore, Zona.Rigida, 0, "testa"));

        // ---- stoffe e dettagli appoggiati alla superficie vera ----
        // profilo davanti/dietro a una data altezza: il più sporgente fra busto e gonne
        void Profilo(float y, out float rx, out float davanti, out float dietro)
        {
            var q = Tra(tronco, Math.Max(y, a.Bustoy - .03f)); // sotto i fianchi la stoffa scende dritta
            rx = q.Rx; davanti = q.Davanti; dietro = q.Dietro;
            foreach (var g in gonnelle)
                if (y >= g[0].Y - .01f && y <= g[g.Length - 1].Y + .005f)
                {
                    var w = Tra(g, y);
                    rx = Math.Max(rx, w.Rx); davanti = Math.Max(davanti, w.Davanti); dietro = Math.Max(dietro, w.Dietro);
                }
        }
        var telaio = pezzi.Find(p => p.Nome == "Grembiule");
        Vector3 Superficie(float x, float y, bool davanti, float sopra)
        {
            Profilo(y, out float rx, out float f, out float b);
            // il grembiule cade piatto, non avvolge i fianchi: chi ci sta sopra segue lo stesso piano
            bool piatto = davanti && telaio.Nome != null && Math.Abs(x) < telaio.W * .5f + .012f && Math.Abs(y - a.Bustoy - telaio.Y) < telaio.H * .5f + .012f;
            float u = Math.Max(-.97f, Math.Min(.97f, (piatto ? x * .72f : x) / rx));
            float z = (davanti ? f : b) * (float)Math.Pow(1 - Math.Pow(Math.Abs(u), Squadra), 1 / Squadra);
            var n = Vector3.Normalize(new Vector3(Math.Sign(u) * (float)Math.Pow(Math.Abs(u), Squadra - 1) / rx * .5f, 0,
                (float)Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(u), Squadra)), 1 - 1 / Squadra) / (davanti ? f : b) * .5f * (davanti ? 1 : -1)));
            return new Vector3(piatto ? x : u * rx, y, davanti ? z : -z) + n * sopra;
        }
        // una fascia attorno al corpo fra due angoli; il bordo basso può cambiare con l'angolo
        void Fascia(Telo t, float alto, Func<float, float> basso, float da, float a1, float sopra, int colonne, int righe)
        {
            int primo = t.V.Count;
            for (int i = 0; i <= colonne; i++)
            {
                float ang = da + (a1 - da) * i / colonne;
                for (int k = 0; k <= righe; k++)
                {
                    float y = basso(ang) + (alto - basso(ang)) * k / righe;
                    Profilo(y, out float rx, out float f, out float b);
                    var p = Punto(new Anello(y, rx + sopra, f + sopra, b + sopra), ang);
                    t.V.Add(p);
                }
            }
            for (int i = 0; i < colonne; i++)
                for (int k = 0; k < righe; k++)
                {
                    int j = primo + i * (righe + 1) + k, q = j + righe + 1;
                    t.T.AddRange(a1 > da ? new[] { j, q, j + 1, q, q + 1, j + 1 } : new[] { j, j + 1, q, q, j + 1, q + 1 });
                }
        }

        foreach (var p in pezzi)
        {
            if (p.Giunto[0] == '~' || !Appoggiato(p)) continue;
            float cx = p.X, cy = a.Bustoy + p.Y, sopra = Strato(p.Nome);
            var t = T(p.Nome, p.Colore, Zona.Corpo);
            if (p.Nome == "Scialle")
            {
                // un solo scialle: sulle spalle, a punta dietro, aperto a V davanti
                if (p.Rx > 0) continue; // il secondo pezzo è la punta, già compresa
                float alto = a.Bustoy + .548f;
                Fascia(t, alto, ang =>
                {
                    float dietro = Math.Max(0, -(float)Math.Cos(ang)), davanti = Math.Max(0, (float)Math.Cos(ang));
                    return a.Bustoy + .385f - .2f * dietro * dietro * dietro + .075f * (float)Math.Pow(davanti, 6);
                }, -3.14159f, 3.14159f, .022f, 28, 4);
                continue;
            }
            if (p.Nome == "Cintura" || p.Nome == "Fascia" || p.Nome == "Cinturone" || p.Nome == "Riga" && p.D > .2f)
            {
                Fascia(t, cy + p.H * .5f, _ => cy - p.H * .5f, -3.14159f, 3.14159f, .008f + (p.Nome == "Riga" ? -.003f : 0), 20, 1);
                continue;
            }
            if (p.Nome == "Gilet")
            {
                int lato = p.X < 0 ? -1 : 1;
                Fascia(t, cy + p.H * .5f, _ => cy - p.H * .5f, lato * .2f, lato * 3.14159f, sopra, 10, 5);
                continue;
            }
            bool davanti = p.Z >= 0;
            float giro = p.Rz * .0174533f, cos = (float)Math.Cos(giro), sin = (float)Math.Sin(giro);
            Vector3 Su(float u, float v) => Superficie(cx + u * cos - v * sin, cy + u * sin + v * cos, davanti, sopra);
            int primo = t.V.Count;
            if (Tondo(p.Nome))
            {
                // i fiori hanno cinque petali; un giro antiorario visto da fuori
                int n = p.Nome == "Fiore" ? 10 : 7;
                t.V.Add(Su(0, 0) + new Vector3(0, 0, davanti ? .0015f : -.0015f));
                for (int i = 0; i < n; i++)
                {
                    float ang = i * 6.2831853f / n * (davanti ? 1 : -1), k = p.Nome == "Fiore" && i % 2 == 1 ? .55f : 1;
                    t.V.Add(Su((float)Math.Cos(ang) * p.W * .5f * k, (float)Math.Sin(ang) * p.H * .5f * k));
                }
                for (int i = 0; i < n; i++) t.T.AddRange(new[] { primo, primo + 1 + i, primo + 1 + (i + 1) % n });
                continue;
            }
            int nx = Math.Max(1, Math.Min(8, (int)Math.Ceiling(p.W / .045f))), ny = Math.Max(1, Math.Min(14, (int)Math.Ceiling(p.H / .05f)));
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= ny; k++)
                    t.V.Add(Su(p.W * ((float)i / nx - .5f), p.H * ((float)k / ny - .5f)));
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < ny; k++)
                {
                    int j = primo + i * (ny + 1) + k, q = j + ny + 1;
                    t.T.AddRange(davanti ? new[] { j, q, j + 1, q, q + 1, j + 1 } : new[] { j, j + 1, q, q, j + 1, q + 1 });
                }
        }

        // ---- rigidi: chi si muove o è unico resta da solo, il resto si unisce per giunto, nome e colore ----
        var rigidi = new Dictionary<(string, string, int), List<Pezzo>>();
        foreach (var p in pezzi)
        {
            if (p.Giunto[0] == '~' || Appoggiato(p)) continue;
            var k = (p.Giunto, p.Nome, p.Colore);
            if (!rigidi.TryGetValue(k, out var l)) rigidi[k] = l = new List<Pezzo>();
            l.Add(p);
        }
        foreach (var k in rigidi)
        {
            var (giunto, nome, colore) = k.Key;
            if (k.Value.Count == 1) { soli.AddRange(k.Value); continue; }
            var t = T(nome, colore, Zona.Rigida, 0, giunto);
            foreach (var p in k.Value)
            {
                Forma(p.Rastremazione, Sagoma.Lati(p.W, p.H, p.D), out var v, out var tri);
                var q = Gradi(p.Rx, p.Ry, p.Rz);
                int primo = t.V.Count;
                foreach (var x in v) t.V.Add(new Vector3(p.X, p.Y, p.Z) + Vector3.Transform(x * new Vector3(p.W, p.H, p.D), q));
                foreach (var i in tri) t.T.Add(primo + i);
            }
        }

        foreach (var kv in teli)
        {
            var g = new Maglia { Nome = kv.Key.nome, Colore = kv.Key.colore, Zona = kv.Key.zona, Lato = kv.Key.lato, Giunto = kv.Key.giunto, V = kv.Value.V.ToArray(), Tri = kv.Value.T.ToArray() };
            g.N = Normali(g.V, g.Tri);
            if (g.Zona == Zona.Rigida)
            {
                Vector3 min = g.V[0], max = min;
                foreach (var x in g.V) { min = Vector3.Min(min, x); max = Vector3.Max(max, x); }
                g.Centro = (min + max) * .5f; g.Misura = Vector3.Max(max - min, new Vector3(.005f));
            }
            // la scatola del primo pezzo con quel nome: chi la riscala (lo scialle del prologo) ingrandisce la maglia
            var p = pezzi.Find(x => x.Nome == g.Nome && x.Giunto == "busto" && Appoggiato(x));
            if (p.Nome != null)
            {
                g.Centro = new Vector3(p.X, a.Bustoy + p.Y, p.Z);
                g.Misura = new Vector3(Math.Max(.01f, p.W), Math.Max(.01f, p.H), Math.Max(.01f, p.D));
                if (g.Nome == "Scialle") g.Centro = new Vector3(0, a.Bustoy + .51f, 0); // così allungandolo scende
            }
            m.Add(g);
        }
        cuciti[chiave] = maglie;
        singoli[chiave] = soli;
    }

    // La mano pende lungo il fianco col palmo verso la coscia: dita in fila da dietro (mignolo) a davanti (indice).
    // Le dita nascono dentro il palmo: chiudendosi non si staccano.
    static void Mano(Telo palmo, Telo dita, int lato, float k)
    {
        Tubo(palmo, new[]
        {
            new Anello(-.106f, .010f * k, .034f * k, .034f * k, 0, .006f), new Anello(-.096f, .0185f * k, .042f * k, .042f * k, 0, .006f), new Anello(-.07f, .0225f * k, .044f * k, .043f * k, 0, .006f),
            new Anello(-.035f, .0245f * k, .042f * k, .040f * k, 0, .004f), new Anello(-.005f, .026f * k, .036f * k, .036f * k), new Anello(.014f, .028f * k, .034f * k, .034f * k)
        }, 10);
        float dentro = -lato * .006f;
        Tubo(palmo, new[] // pollice
        {
            new Anello(-.088f, .005f * k, .005f * k, .005f * k, dentro * 2.6f, .066f * k), new Anello(-.08f, .0105f * k, .0105f * k, .0105f * k, dentro * 2.5f, .063f * k),
            new Anello(-.055f, .012f * k, .0125f * k, .0125f * k, dentro * 2, .053f * k), new Anello(-.022f, .013f * k, .015f * k, .015f * k, dentro, .030f * k)
        }, 6);
        for (int d = 0; d < 4; d++)
        {
            float z = (d - 1.5f) * .0215f * k, lungo = d == 0 ? .046f : d == 2 ? .064f : .058f;
            Tubo(dita, new[]
            {
                new Anello(-lungo, .0045f * k, .005f * k, .005f * k, dentro * .9f, z), new Anello(-lungo + .008f, .0095f * k, .0095f * k, .0095f * k, dentro * .7f, z),
                new Anello(-.024f, .0108f * k, .0108f * k, .0108f * k, 0, z), new Anello(.004f, .0125f * k, .0118f * k, .0118f * k, 0, z), new Anello(.02f, .007f * k, .009f * k, .009f * k, 0, z)
            }, 6);
        }
    }

    // la scarpa: sezioni dal tacco alla punta, suola piatta e tomaia tonda
    static void Scarpa(Telo t)
    {
        (float z, float largo, float alto)[] s =
        { (-.092f, .034f, .040f), (-.080f, .050f, .072f), (-.045f, .058f, .098f), (.005f, .060f, .100f), (.055f, .066f, .078f), (.105f, .070f, .062f), (.150f, .061f, .050f), (.176f, .040f, .036f), (.186f, .018f, .022f) };
        float[] x = { -.93f, -1, -.78f, -.36f, .36f, .78f, 1, .93f }, y = { 0, .3f, .76f, 1, 1, .76f, .3f, 0 };
        int primo = t.V.Count, n = 8;
        foreach (var q in s) for (int i = 0; i < n; i++) t.V.Add(new Vector3(x[i] * q.largo, -.095f + (q.z > .14f ? (q.z - .14f) * .12f : 0) + y[i] * q.alto, q.z));
        for (int l = 0; l < s.Length - 1; l++)
            for (int i = 0; i < n; i++)
            {
                int j = primo + l * n + i, k = primo + l * n + (i + 1) % n;
                t.T.AddRange(new[] { j, j + n, k, k, j + n, k + n });
            }
        int fine = primo + (s.Length - 1) * n;
        for (int i = 1; i < n - 1; i++) { t.T.AddRange(new[] { primo, primo + i, primo + i + 1 }); t.T.AddRange(new[] { fine, fine + i + 1, fine + i }); }
    }

    // ---------------- deformazione ----------------

    static float Morbido(float k) => k <= 0 ? 0 : k >= 1 ? 1 : k * k * (3 - 2 * k);

    /// <summary>Piega una maglia morbida secondo la posa (posizioni e rotazioni dei giunti nello spazio della figura).</summary>
    public static void Piega(Maglia m, Aspetto a, Vector3[] riposo, Vector3[] pos, Quaternion[] rot, Vector3[] v, Vector3[] n)
    {
        int lp = -1, lf = -1; float lw = -1; var lq = Quaternion.Identity;
        // ruota attorno al giunto "perno": nessuna strozzatura come mescolando le posizioni
        Vector3 Snodo(Vector3 p, int perno, int padre, float w, out Quaternion q)
        {
            if (perno != lp || padre != lf || w != lw) { lp = perno; lf = padre; lw = w; lq = w <= 0 ? rot[padre] : w >= 1 ? rot[perno] : Quaternion.Slerp(rot[padre], rot[perno], w); }
            q = lq;
            return pos[perno] + Vector3.Transform(p - riposo[perno], q);
        }
        float coscia = .415f * a.Gambe, stinco = .43f * a.Gambe - .03f;
        // una gamba di gonna o grembiule: con la coscia piegata la stoffa si schiaccia sulla gamba
        Vector3 Falda(Vector3 p, int i)
        {
            var q = rot[Anca + i];
            float piega = Math.Min(1, 1 + Vector3.Transform(-Vector3.UnitY, q).Y); // 0 gamba dritta, 1 coscia orizzontale
            float s = riposo[Anca + i].Y - p.Y;
            var d = p - riposo[Anca + i];
            // schiacciata sì, ma mai dentro la coscia
            float z = d.Z * (1 - .36f * piega);
            if (d.Z > 0) z = Math.Max(z, Math.Min(d.Z, .118f));
            if (s <= coscia - .07f) return pos[Anca + i] + Vector3.Transform(new Vector3(d.X, d.Y, z), q);
            float w = Morbido((s - coscia + .07f) / .14f);
            var g = Quaternion.Slerp(q, rot[Ginocchio + i], w);
            return pos[Ginocchio + i] + Vector3.Transform((p - riposo[Ginocchio + i]) * new Vector3(1, 1, 1 - .36f * piega * (1 - w)), g);
        }
        for (int k = 0; k < m.V.Length; k++)
        {
            var p = m.V[k];
            Vector3 esce; Quaternion giro;
            switch (m.Zona)
            {
                case Zona.Collo:
                    esce = Snodo(p, Testa, Busto, Morbido((p.Y - riposo[Testa].Y + .07f) / .1f), out giro);
                    break;
                case Zona.Braccio:
                {
                    int i = m.Lato;
                    float s = riposo[Spalla + i].Y - p.Y;
                    esce = s < .14f ? Snodo(p, Spalla + i, Busto, Morbido((s + .045f) / .13f), out giro)
                        : s < .41f ? Snodo(p, Gomito + i, Spalla + i, Morbido((s - .19f) / .16f), out giro)
                        : Snodo(p, Polso + i, Gomito + i, Morbido((s - .465f) / .06f), out giro);
                    break;
                }
                case Zona.Gamba:
                {
                    int i = m.Lato;
                    float s = riposo[Anca + i].Y - p.Y;
                    esce = s < coscia * .4f ? Snodo(p, Anca + i, Bacino, Morbido((s + .05f) / .14f), out giro)
                        : s < coscia + stinco * .6f ? Snodo(p, Ginocchio + i, Anca + i, Morbido((s - coscia + .08f) / .16f), out giro)
                        : Snodo(p, Caviglia + i, Ginocchio + i, Morbido((s - coscia - stinco + .04f) / .07f), out giro);
                    break;
                }
                default:
                {
                    float y = p.Y - riposo[Busto].Y;
                    esce = Snodo(p, Busto, Bacino, Morbido((y + .05f) / .28f), out giro);
                    if (m.Zona != Zona.Corpo || y >= .05f) break;
                    // sotto la vita la stoffa segue le cosce: ogni metà la sua gamba, il centro la più sporgente
                    Vector3 sx = Falda(p, 0), dx = Falda(p, 1);
                    float lato = Morbido((p.X + .12f) / .24f);
                    var gambe = Vector3.Lerp(sx, dx, lato);
                    var fuori = (p.Z >= 0) == (sx.Z > dx.Z) ? sx : dx;
                    gambe = Vector3.Lerp(gambe, fuori, (1 - Math.Abs(2 * lato - 1)) * Math.Min(1, Math.Abs(p.Z) / .08f));
                    float quanto = Morbido((.05f - y) / .15f);
                    esce = Vector3.Lerp(esce, gambe, quanto);
                    if (quanto > .5f) giro = rot[lato < .5f ? Anca : Anca + 1];
                    break;
                }
            }
            v[k] = esce;
            n[k] = Vector3.Transform(m.N[k], giro);
        }
    }
}
