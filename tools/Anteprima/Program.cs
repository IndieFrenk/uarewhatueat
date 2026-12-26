using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;

// Mette in posa le figure con la stessa matematica del gioco (Tessuto) e le esporta a triangoli per rendi.py.
// Controlla anche i vincoli: segno in fronte libero, triangoli contati, altezza.
int errori = 0;
foreach (var id in Aspetto.Tutti)
{
    bool bambino = id == "figlia" || id.StartsWith("bimbo");
    var a = Aspetto.Per(id, bambino);
    Tessuto.Cuci(id, bambino, out var soli, out var maglie);
    var viso = Viso.Di(id, bambino);
    int tri = soli.Sum(p => Sagoma.Lati(p.W, p.H, p.D) * 8 - 4) + maglie.Sum(m => m.Tri.Length / 3) + viso.Tri.Sum(t => t.Length / 3);
    var capo = maglie.Where(m => m.Giunto == "testa" || m.Giunto.StartsWith("occhio")).ToArray();
    int triTesta = viso.Tri.Sum(t => t.Length / 3) + capo.Sum(m => m.Tri.Length / 3) + soli.Where(p => p.Giunto == "testa").Sum(p => Sagoma.Lati(p.W, p.H, p.D) * 8 - 4);
    Console.WriteLine($"{id,-13} {soli.Count,3} pezzi {maglie.Count,3} maglie {tri,5} triangoli, testa {triTesta,5} (viso {viso.Tri.Sum(t => t.Length / 3)}, vertici {viso.Vertici})");
    if (tri > 9000 || triTesta > 1500) { Console.WriteLine("  TROPPI triangoli"); errori++; }
    var pezzi = Sagoma.Pezzi(id, bambino);
    // il segno occupa x ±0,056, y 0,170-0,214 a filo della fronte: niente davanti, e la pelle gli sta subito dietro
    var vv = new Vector3[viso.Vertici];
    foreach (var u in Enum.GetValues<Umore>())
    {
        viso.Posa(Volto.Di(u), 0, 0, vv, new Vector3[vv.Length]);
        for (int i = 0; i <= 8; i++)
            for (int k = 0; k <= 4; k++)
            {
                float x = -.056f + .014f * i, y = .170f + .011f * k, z = Viso.FronteZ(x, y);
                float pelle = viso.Tri.Max(t => Davanti(vv, t, x, y)), altro = capo.Max(m => Davanti(m.V, m.Tri, x, y));
                if (k > 0 && (pelle > z + .0018f || pelle < z - .004f)) { Console.WriteLine($"  segno staccato dalla pelle ({u}) in {x:0.000} {y:0.000}: {pelle - z:0.0000}"); errori++; }
                if (altro > z) { Console.WriteLine($"  COPRE il segno in {x:0.000} {y:0.000}"); errori++; }
            }
    }
    // altezza disegnata, cappelli e capelli compresi: al massimo 1,82
    float cima = capo.Where(m => m.Giunto == "testa").Max(m => m.V.Max(v => v.Y)) * a.Lunga * (bambino ? 1.13f : 1);
    float alto = a.Statura * (a.Bustoy + (.58f + a.Collo + cima) * MathF.Cos(a.Curva * MathF.PI / 180));
    if (alto > 1.821f) { Console.WriteLine($"  TROPPO alto {alto:0.00}: statura massima {a.Statura * 1.82f / alto:0.000}"); errori++; }
}
if (args.Length == 0) return errori == 0 ? 0 : 1;

var chi = new[] { "anna", "figlia", "protagonista", "vecchia", "parroco", "oste", "concetta" };
var pose = new[] { "piedi", "passo", "seduta", "gomito", "scrive" };
var scene = new Dictionary<string, object>
{
    ["pose"] = pose.Select(p => chi.Select(id => Figura(id, p, default, false)).ToArray()).ToArray(),
    ["gesti"] = new[] { "Abbraccia", "Gioca", "Cucina", "Saluta", "Prega" }.Select(p => new[] { "anna", "figlia", "protagonista", "rosa", "macellaio", "bimbo2", "vittorio" }.Select(id => Figura(id, p, default, false)).ToArray()).ToArray(),
    ["tutti"] = Aspetto.Tutti.Chunk(8).Select(r => r.Select(id => Figura(id, "piedi", default, false)).ToArray()).ToArray(),
    // tutti, otto per tavola: sei umori, poi mentre parla e a occhi chiusi
    ["volti"] = Aspetto.Tutti.Chunk(6).Select(g => g.Select(id => Enum.GetValues<Umore>().Select(u => Figura(id, "piedi", Volto.Di(u), true))
        .Append(Figura(id, "piedi", default, true, .7f)).Append(Figura(id, "piedi", default, true, 0, 1)).ToArray()).ToArray()).ToArray()
};
File.WriteAllText(args[0], JsonSerializer.Serialize(scene));
return errori == 0 ? 0 : 1;

// quanto sporge una maglia in un punto visto di fronte
static float Davanti(Vector3[] v, int[] tri, float x, float y)
{
    float meglio = -9;
    for (int t = 0; t < tri.Length; t += 3)
    {
        Vector3 p = v[tri[t]], q = v[tri[t + 1]], r = v[tri[t + 2]];
        float det = (q.X - p.X) * (r.Y - p.Y) - (r.X - p.X) * (q.Y - p.Y);
        if (det <= 1e-9f) continue; // girato dall'altra parte
        float u = ((x - p.X) * (r.Y - p.Y) - (r.X - p.X) * (y - p.Y)) / det, w = ((q.X - p.X) * (y - p.Y) - (x - p.X) * (q.Y - p.Y)) / det;
        if (u >= 0 && w >= 0 && u + w <= 1) meglio = MathF.Max(meglio, p.Z + (q.Z - p.Z) * u + (r.Z - p.Z) * w);
    }
    return meglio;
}

static object Figura(string id, string posa, Volto volto, bool soloTesta, float aperta = 0, float chiuse = 0)
{
    bool bambino = id == "figlia" || id.StartsWith("bimbo");
    var a = Aspetto.Per(id, bambino);
    var r = Tessuto.Riposo(a);
    Tessuto.Cuci(id, bambino, out var soli, out var maglie);

    // la posa, come la compone VillageFigure
    float amount = posa == "passo" ? 1 : 0, stride = 1.15f, sit = posa == "seduta" ? 1 : 0;
    var gesto = Enum.TryParse<Gesture>(posa, out var g0) ? g0 : posa == "seduta" ? Gesture.Siede : posa == "scrive" ? Gesture.Scrive : Gesture.Nessuno;
    var p = Atto.Di(gesto, posa == "Gioca" ? .2f : posa == "Saluta" ? .1f : 1f, 0);
    bool dietro = a.ManiDietro && gesto == Gesture.Nessuno && posa == "piedi";
    if (dietro) { p.Braccio0 = p.Braccio1 = 24; p.Gomito0 = p.Gomito1 = -4; p.Dentro0 = p.Dentro1 = -6; }
    if (posa == "gomito") { p.Braccio0 = p.Braccio1 = -15; p.Gomito0 = p.Gomito1 = -120; }
    var pos = new Vector3[Tessuto.Giunti];
    var rot = new Quaternion[Tessuto.Giunti];
    var locali = new Dictionary<string, (Vector3 pos, Quaternion rot)>();
    Quaternion E(float x, float y, float z) => Quaternion.CreateFromYawPitchRoll(y * .0174533f, x * .0174533f, z * .0174533f);
    void Metti(int i, int padre, Vector3 locale, Quaternion giro)
    {
        pos[i] = padre < 0 ? locale : pos[padre] + Vector3.Transform(locale, rot[padre]);
        rot[i] = padre < 0 ? giro : Quaternion.Concatenate(giro, rot[padre]);
    }
    float passo = MathF.Sin(stride), curva = a.Curva * (1 - .5f * sit);
    float giu = sit * (a.Bacinoy * a.Statura - .52f * (bambino ? .71f : 1)) / a.Statura;
    var radice = new Vector3(p.Passetto, -giu + p.Salto, 0);
    Metti(Tessuto.Bacino, -1, radice + new Vector3(0, a.Bustoy, 0), E(0, 7 * amount * passo, 2.5f * amount * MathF.Cos(stride)));
    Metti(Tessuto.Busto, -1, radice + new Vector3(0, a.Bustoy, 0), E(p.Busto + curva - 3 * sit + 2.5f * amount, p.Torsione - 5 * amount * passo, 0));
    Metti(Tessuto.Testa, Tessuto.Busto, r[Tessuto.Testa] - r[Tessuto.Busto], E(2 + p.Capo + volto.China - .75f * curva - .3f * p.Busto, 0, 0));
    var dita = new Quaternion[2];
    var ditaPos = new Vector3[2];
    for (int i = 0; i < 2; i++)
    {
        int lato = i * 2 - 1;
        float swing = lato * amount * passo;
        float anca = 24 * a.Falcata * swing - p.Gambe * .5f, piega = 30 * amount * MathF.Max(0, lato * MathF.Cos(stride)) + p.Gambe;
        anca += (-86 - anca) * sit; piega += (86 - piega) * sit;
        Metti(Tessuto.Anca + i, Tessuto.Bacino, r[Tessuto.Anca + i] - r[Tessuto.Bacino], E(anca, lato * a.Apertura, 0));
        Metti(Tessuto.Ginocchio + i, Tessuto.Anca + i, r[Tessuto.Ginocchio + i] - r[Tessuto.Anca + i], E(piega, 0, 0));
        Metti(Tessuto.Caviglia + i, Tessuto.Ginocchio + i, r[Tessuto.Caviglia + i] - r[Tessuto.Ginocchio + i], E(Math.Clamp(-anca - piega, -40, 40), 0, 0));
        float braccio = (i == 0 ? p.Braccio0 : p.Braccio1) - (dietro ? 3 : 18 * a.Falcata) * swing;
        Metti(Tessuto.Spalla + i, Tessuto.Busto, r[Tessuto.Spalla + i] - r[Tessuto.Busto],
            E(braccio, -lato * (i == 0 ? p.Dentro0 : p.Dentro1), lato * ((dietro ? -9 : a.Braccia) + (i == 0 ? p.Fuori0 : p.Fuori1))));
        Metti(Tessuto.Gomito + i, Tessuto.Spalla + i, r[Tessuto.Gomito + i] - r[Tessuto.Spalla + i], E((i == 0 ? p.Gomito0 : p.Gomito1) - 10 * amount, 0, 0));
        Metti(Tessuto.Polso + i, Tessuto.Gomito + i, r[Tessuto.Polso + i] - r[Tessuto.Gomito + i], E(i == 0 ? p.Polso0 : p.Polso1, 0, 0));
        ditaPos[i] = pos[Tessuto.Polso + i] + Vector3.Transform(new Vector3(0, -.092f, .008f), rot[Tessuto.Polso + i]);
        dita[i] = Quaternion.Concatenate(E(0, 0, -lato * (i == 0 ? p.Dita0 : p.Dita1)), rot[Tessuto.Polso + i]);
    }

    var mesh = new List<object>();
    float cima = a.Statura * (r[Tessuto.Testa].Y + .15f) + radice.Y * a.Statura;
    void Triangoli(int colore, IEnumerable<Vector3> v, int[] tri, IEnumerable<Vector3> n = null)
    {
        var w = v.Select(x => x * a.Statura).ToArray();
        if (soloTesta) tri = tri.Chunk(3).Where(f => f.All(i => w[i].Y > cima - .24f)).SelectMany(f => f).ToArray();
        mesh.Add(new { c = colore, v = w.SelectMany(x => new[] { MathF.Round(x.X, 5), MathF.Round(x.Y, 5), MathF.Round(x.Z, 5) }), t = tri, n = n?.SelectMany(x => new[] { MathF.Round(x.X, 4), MathF.Round(x.Y, 4), MathF.Round(x.Z, 4) }) });
    }
    var scalaTesta = new Vector3(a.Larga, a.Lunga, 1) * (bambino ? 1.13f : 1);
    // dal nome di un giunto a un punto del suo spazio
    Vector3 Mondo(string giunto, Vector3 x)
    {
        int lato = giunto[^1] == '1' ? 1 : 0;
        string nome = giunto.TrimEnd('0', '1');
        if (nome == "occhio")
        {
            var q = new Vector3((lato * 2 - 1) * a.Occhi, Viso.OcchioY, Viso.OcchioZ(a)) + x;
            return Mondo("testa", q);
        }
        if (nome == "dita") return ditaPos[lato] + Vector3.Transform(x, dita[lato]);
        if (nome == "testa") x *= scalaTesta;
        int i = nome switch
        {
            "busto" => Tessuto.Busto, "testa" => Tessuto.Testa, "polso" => Tessuto.Polso + lato, "gomito" => Tessuto.Gomito + lato,
            "braccio" => Tessuto.Spalla + lato, "anca" => Tessuto.Anca + lato, "ginocchio" => Tessuto.Ginocchio + lato, "caviglia" => Tessuto.Caviglia + lato,
            _ => throw new Exception("giunto " + giunto)
        };
        return pos[i] + Vector3.Transform(x, rot[i]);
    }
    foreach (var z in soli)
    {
        Tessuto.Forma(z.Rastremazione, Sagoma.Lati(z.W, z.H, z.D), out var v, out var tri);
        var giro = E(z.Rx, z.Ry, z.Rz);
        var dove = new Vector3(z.X, z.Y, z.Z);
        Triangoli(z.Colore, v.Select(x => Mondo(z.Giunto, dove + Vector3.Transform(x * new Vector3(z.W, z.H, z.D), giro))), tri);
    }
    foreach (var m in maglie)
    {
        if (m.Zona == Zona.Rigida) { Triangoli(m.Colore, m.V.Select(x => Mondo(m.Giunto, x)), m.Tri); continue; }
        var v = new Vector3[m.V.Length];
        Tessuto.Piega(m, a, r, pos, rot, v, new Vector3[m.V.Length]);
        Triangoli(m.Colore, v, m.Tri);
    }
    var viso = Viso.Di(id, bambino);
    var vv = new Vector3[viso.Vertici];
    var vn = new Vector3[vv.Length];
    viso.Posa(volto, MathF.Max(aperta, volto.Aperta), chiuse, vv, vn);
    var visoNormali = vn.Select(x => Vector3.Transform(Vector3.Normalize(x / scalaTesta), rot[Tessuto.Testa])).ToArray();
    var visoMondo = vv.Select(x => Mondo("testa", x)).ToArray();
    for (int i = 0; i < viso.Colori.Length; i++) Triangoli(viso.Colori[i], visoMondo, viso.Tri[i], visoNormali);
    // segno in fronte, a filo della pelle
    foreach (var k in new[] { -1, 0, 1 })
    {
        var v = new List<Vector3>();
        for (int i = 0; i < 4; i++) { float x = k * .036f + (i % 2 - .5f) * .022f, y = .192f + (i / 2 - .5f) * .034f; v.Add(Mondo("testa", new Vector3(x, y, Viso.FronteZ(x, y) + .002f))); }
        Triangoli(0x410d11, v, new[] { 0, 1, 2, 1, 3, 2 });
    }
    return new { id, posa, testa = cima, mesh };
}
