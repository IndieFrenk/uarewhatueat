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
    int tri = soli.Sum(p => Sagoma.Lati(p.W, p.H, p.D) * 8 - 4) + maglie.Sum(m => m.Tri.Length / 3);
    Console.WriteLine($"{id,-13} {soli.Count,3} pezzi {maglie.Count,3} maglie {tri,5} triangoli {maglie.Where(m => m.Zona != Zona.Rigida).Sum(m => m.V.Length),5} vertici morbidi");
    if (tri > 9000) { Console.WriteLine("  TROPPI triangoli"); errori++; }
    var pezzi = Sagoma.Pezzi(id, bambino);
    // il segno occupa x ±0,056, y 0,170-0,214 a z 0,121 (coordinate della testa)
    foreach (var p in pezzi.Where(p => p.Giunto == "testa"
        && p.Z + p.D / 2 > .1215f && Math.Abs(p.X) - p.W / 2 < .056f && p.Y + p.H / 2 > .171f && p.Y - p.H / 2 < .213f))
    { Console.WriteLine($"  COPRE il segno: {p.Nome}"); errori++; }
    // altezza disegnata, cappelli e capelli compresi: al massimo 1,82
    float cima = pezzi.Where(p => p.Giunto == "testa").Max(p => p.Y + p.H / 2) * a.Lunga * (bambino ? 1.13f : 1);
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
    ["volti"] = new[] { "protagonista", "anna", "figlia", "oste", "vecchia", "predicatore1" }.Select(id => Enum.GetValues<Umore>().Select(u => Figura(id, "piedi", Volto.Di(u), true)).ToArray()).ToArray()
};
File.WriteAllText(args[0], JsonSerializer.Serialize(scene));
return errori == 0 ? 0 : 1;

static object Figura(string id, string posa, Volto volto, bool soloTesta)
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
    void Triangoli(int colore, IEnumerable<Vector3> v, int[] tri)
    {
        var w = v.Select(x => x * a.Statura).ToArray();
        if (soloTesta) tri = tri.Chunk(3).Where(f => f.All(i => w[i].Y > cima - .24f)).SelectMany(f => f).ToArray();
        mesh.Add(new { c = colore, v = w.SelectMany(x => new[] { MathF.Round(x.X, 5), MathF.Round(x.Y, 5), MathF.Round(x.Z, 5) }), t = tri });
    }
    var scalaTesta = new Vector3(a.Larga, a.Lunga, 1) * (bambino ? 1.13f : 1);
    // dal nome di un giunto a un punto del suo spazio
    Vector3 Mondo(string giunto, Vector3 x)
    {
        int lato = giunto[^1] == '1' ? 1 : 0;
        string nome = giunto.TrimEnd('0', '1');
        if (nome == "occhio")
        {
            var q = new Vector3((lato * 2 - 1) * a.Occhi, .14f, .116f) + x * new Vector3(1, 1 - .25f * volto.Palpebra, 1);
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
        if (z.Nome == "Sopracciglio") { int l = Math.Sign(z.X); dove += new Vector3(-l * volto.Interno * .00018f, volto.Alza, 0); giro = E(0, 0, l * (a.AngSoprac - volto.Interno)); }
        if (z.Nome == "Palpebra") dove.Y -= .007f * volto.Palpebra;
        if (z.Nome == "Gota" || z.Nome == "Guancia") dove += new Vector3(0, .006f, z.Nome == "Gota" ? .013f : .004f) * volto.Guance;
        Triangoli(z.Colore, v.Select(x => Mondo(z.Giunto, dove + Vector3.Transform(x * new Vector3(z.W, z.H, z.D), giro))), tri);
        if (z.Nome == "Iride")
        {
            Tessuto.Forma(0, 5, out var rv, out var rt);
            Triangoli(0xe5d5ba, rv.Select(x => Mondo(z.Giunto, dove + (new Vector3(.15f, .18f, .5f) + x * new Vector3(.19f, .17f, .11f)) * new Vector3(z.W, z.H, z.D))), rt);
        }
    }
    foreach (var m in maglie)
    {
        if (m.Zona == Zona.Rigida) { Triangoli(m.Colore, m.V.Select(x => Mondo(m.Giunto, x)), m.Tri); continue; }
        var v = new Vector3[m.V.Length];
        Tessuto.Piega(m, a, r, pos, rot, v, new Vector3[m.V.Length]);
        Triangoli(m.Colore, v, m.Tri);
    }
    var labbra = new Vector3[Tessuto.BoccaVertici];
    var dentro = new Vector3[Tessuto.BoccaScuro];
    var denti = new Vector3[Tessuto.DentiVertici];
    Tessuto.Bocca(a, volto.Sorriso, volto.Aperta, labbra, dentro, denti);
    Triangoli(a.Labbra, labbra.Select(x => Mondo("testa", x)), Tessuto.Nastro(2));
    if (volto.Aperta > .04f) Triangoli(0x1a0b0a, dentro.Select(x => Mondo("testa", x)), Tessuto.Nastro(1));
    if (volto.Aperta > .14f) Triangoli(0xe6dccb, denti.Select(x => Mondo("testa", x)), Tessuto.Nastro(1));
    // segno in fronte
    foreach (var k in new[] { -1, 0, 1 })
    {
        Tessuto.Forma(0, 5, out var v, out var tri);
        Triangoli(0x410d11, v.Select(x => Mondo("testa", new Vector3(k * .036f, .192f, .121f) + x * new Vector3(.024f, .036f, .003f))), tri);
    }
    return new { id, posa, testa = cima, mesh };
}
