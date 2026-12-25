using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Esporta le figure in JSON e controlla i due vincoli: segno in fronte libero e triangoli contati.
var tutte = new List<object>();
int errori = 0;
foreach (var id in Aspetto.Tutti)
{
    bool bambino = id == "figlia" || id.StartsWith("bimbo");
    var a = Aspetto.Per(id, bambino);
    var pezzi = Sagoma.Pezzi(id, bambino);
    int tri = pezzi.Sum(p => Sagoma.Lati(p.W, p.H, p.D) * 8 - 4);
    Console.WriteLine($"{id,-13} {pezzi.Count,3} pezzi {tri,5} triangoli");
    if (tri > 6800) { Console.WriteLine("  TROPPI triangoli"); errori++; }
    // il segno occupa x ±0,056, y 0,170-0,214 a z 0,121 (coordinate della testa)
    foreach (var p in pezzi.Where(p => p.Giunto == "testa"
        && p.Z + p.D / 2 > .1215f && Math.Abs(p.X) - p.W / 2 < .056f && p.Y + p.H / 2 > .171f && p.Y - p.H / 2 < .213f))
    { Console.WriteLine($"  COPRE il segno: {p.Nome}"); errori++; }
    // altezza disegnata, cappelli e capelli compresi: al massimo 1,82
    float cima = pezzi.Where(p => p.Giunto == "testa").Max(p => p.Y + p.H / 2) * a.Lunga * (bambino ? 1.13f : 1);
    float alto = a.Statura * (a.Bustoy + (.58f + a.Collo + cima) * MathF.Cos(a.Curva * MathF.PI / 180));
    if (alto > 1.821f) { Console.WriteLine($"  TROPPO alto {alto:0.00}: statura massima {a.Statura * 1.82f / alto:0.000}"); errori++; }
    tutte.Add(new
    {
        id, bambino, a.Statura, a.Larga, a.Lunga, a.Collo, a.Avanti, a.Curva, a.Braccia, a.Apertura, a.ManiDietro, a.Occhi, a.Gambe, bacino = a.Bacinoy, busto = a.Bustoy,
        spalla = Sagoma.SpallaX(a), anca = Sagoma.AncaX(a),
        pezzi = pezzi.Select(p => new object[] { p.Giunto, p.Nome, p.Colore, p.X, p.Y, p.Z, p.W, p.H, p.D, p.Rastremazione, p.Rx, p.Ry, p.Rz, Sagoma.Lati(p.W, p.H, p.D) })
    });
}
if (args.Length > 0) File.WriteAllText(args[0], JsonSerializer.Serialize(tutte));
return errori == 0 ? 0 : 1;
