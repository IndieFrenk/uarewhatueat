using System;
using System.Collections.Generic;
using System.Linq;

public static class DialoghiTests
{
    static void Check(bool ok, string msg) { if (!ok) throw new Exception("Dialoghi: " + msg); }

    // le pagine delle nuvolette e le frasi del telegiornale
    static void Pagine()
    {
        var f = Battute.Frasi("(Sigla. Si tossisce.)\n\nBuongiorno. «Non guardare...» Cerca le parole.");
        Check(string.Join("|", f.Select(x => (x.muto ? "*" : "") + x.testo)) == "*Sigla.|*Si tossisce.|Buongiorno.|«Non guardare...»|Cerca le parole.", "frasi: " + string.Join("|", f));
        var lungo = string.Join(" ", Enumerable.Repeat("parola", 40));
        var pagine = Battute.Spezza(lungo);
        Check(pagine.Count > 1 && pagine.All(p => p.Split('\n').Length <= 3), "pagine lunghe");
        Check(string.Join(" ", pagine).Replace('\n', ' ') == lungo, "nessuna parola persa");
        Check(Battute.Lettura(lungo) > Battute.Lettura("Sì."), "più testo, più tempo");
        Check(Battute.Lettura(lungo, 1.5f) < Battute.Lettura(lungo), "veloce = meno tempo");
    }

    public static void Run()
    {
        Console.WriteLine("=== DialoghiTests ===");
        var stato = new GameState(1, 0);
        Roster.Populate(stato);
        var chiParla = stato.Villagers.Select(v => v.Id).Append("figlia").Append(Battute.Cliente).ToList();
        var tuttiContesti = (Contesto[])Enum.GetValues(typeof(Contesto));
        Pagine();

        // ognuno ha la sua battuta per ogni contesto, anche nei primi giorni (senza trama)
        foreach (var id in chiParla)
        {
            Check(Battute.Dati.TryGetValue(id, out var lista), "manca " + id);
            var contesti = id == "figlia" ? new[] { Contesto.Saluto, Contesto.Luogo, Contesto.Ora, Contesto.Dopo }
                : id == Battute.Cliente ? tuttiContesti.Where(c => c != Contesto.Luogo).ToArray() : tuttiContesti;
            foreach (var c in contesti)
                Check(lista.Any(b => b.Ctx == c && b.DalGiorno == 1), $"{id} senza {c}");
        }

        // tre righe per nuvoletta, al massimo due nuvolette
        var testi = Battute.Dati.Values.SelectMany(l => l).Select(b => b.Testo.Replace("{0}", "Nonna Caterina"))
            .Concat(Battute.Scambi.SelectMany(s => s.Righe)).ToList();
        foreach (var t in testi)
        {
            var pagine = Battute.Spezza(t);
            Check(pagine.Count >= 1 && pagine.Count <= 2, "troppo lunga: " + t);
            Check(pagine.All(p => p.Split('\n').Length <= 3 && p.Split('\n').All(r => r.Length <= 30)), "righe: " + t);
            Check(string.Join(" ", pagine).Replace("\n", " ") == t, "testo perso: " + t);
        }

        // chi è stato preso non viene nominato; nessuna ripetizione di fila
        foreach (var preso in stato.Villagers)
        {
            var presi = new List<string> { preso.Name };
            Battute.Reset();
            foreach (var id in chiParla.Where(x => x != preso.Id))
                foreach (var c in tuttiContesti)
                    for (int giorno = 1; giorno <= 7; giorno++)
                    {
                        string prima = null;
                        int scelte = Battute.Dati[id].Count(b => b.Ctx == c && b.DalGiorno == 1 && b.Tag == null && !Battute.Nomina(b.Testo, presi));
                        for (int i = 0; i < 6; i++)
                        {
                            var t = Battute.Scegli(id, c, c == Contesto.Luogo ? "bar" : "sera", giorno, 1994, presi);
                            Check(!t.Contains("{0}"), "segnaposto: " + t);
                            if (c != Contesto.Dopo) Check(!Battute.Nomina(t, presi), $"nomina {preso.Name}: {t}");
                            if (scelte > 1) Check(t != prima, $"ripetuta da {id}: {t}");
                            prima = t;
                        }
                    }
            var s = Battute.Coppia("barista", "mimmo", 7, 1994, presi);
            Check(s != null && !s.Righe.Any(r => Battute.Nomina(r, presi)), "scambio con preso");
        }
        Check(!Battute.Nomina("Dico il rosario", new[] { "Rosa" }), "rosario non è Rosa");

        // niente allusioni i primi due giorni
        Battute.Reset();
        var allusioni = Battute.Dati.Values.SelectMany(l => l).Where(b => b.DalGiorno > 1).Select(b => b.Testo).ToList();
        foreach (var id in chiParla)
            for (int i = 0; i < 20; i++)
                Check(!allusioni.Contains(Battute.Scegli(id, Contesto.Saluto, null, 2, 5)), "allusione prima del giorno 3");

        // stesso seme, stessa sequenza
        Func<List<string>> cinque = () =>
        {
            Battute.Reset();
            return Enumerable.Range(0, 5).Select(_ => Battute.Scegli("rosa", Contesto.Saluto, null, 4, 7)).ToList();
        };
        Check(cinque().SequenceEqual(cinque()), "non deterministica");

        // versetti: brevi, senza scatti ai bordi
        foreach (var id in chiParla)
        {
            var timbro = Voce.Di(id);
            for (int v = 0; v < Voce.Vocali; v++)
            {
                var d = Voce.Sintetizza(timbro, v);
                float ms = d.Length * 1000f / Voce.Frequenza;
                Check(ms >= 59 && ms <= 111, $"durata {id} {ms}");
                Check(d[0] == 0 && d[d.Length - 1] == 0 && d.All(x => Math.Abs(x) <= 1), "bordi o volume " + id);
            }
        }
        var quando = new float[32];
        var verso = new bool[32];
        float durata = Voce.Tempi("Ciao, come va?", .15f, quando, verso);
        Check(verso.Count(x => x) == 4 && durata > quando[13] && quando[5] - quando[4] > .15f, "sillabe e pause");
        Console.WriteLine($"✓ {testi.Count} battute, voci di {chiParla.Count} personaggi");
    }

    /// <summary>DIALOGHI.md dai dati: dotnet run --project tools/LogicTests -- dialoghi</summary>
    public static void Scrivi(string file)
    {
        var stato = new GameState(1, 0);
        Roster.Populate(stato);
        var nomi = stato.Villagers.ToDictionary(v => v.Id, v => $"{v.Name} ({v.Role})");
        nomi["figlia"] = "Giulia (la figlia)";
        nomi[Battute.Cliente] = "Clienti (ripiego generico)";
        nomi[Battute.Tutti] = "Chiunque (luogo e calendario)";

        var md = new System.Text.StringBuilder();
        md.Append("# Dialoghi\n\nGenerato da `Assets/src/Core/Battute.cs` e `DiscorsiDati.cs` con `dotnet run --project tools/LogicTests -- dialoghi`.\n");
        md.Append("Correggi pure qui: le modifiche vanno poi riportate in `Battute.cs`.\n\n");
        md.Append("**[da approvare]** = allude alla trama (compare dal giorno indicato). `{0}` = nome di chi è stato preso per ultimo.\n");
        foreach (var kv in Battute.Dati)
        {
            md.Append($"\n## {nomi[kv.Key]}\n\n| Quando | Battuta | |\n|---|---|---|\n");
            foreach (var b in kv.Value)
                md.Append($"| {Quando(b.Ctx)}{(b.Tag == null ? "" : ": " + b.Tag)} | {b.Testo} | {Nota(b.DalGiorno)} |\n");
        }
        md.Append("\n## A due\n\n| Chi | Scambio | |\n|---|---|---|\n");
        foreach (var s in Battute.Scambi)
            md.Append($"| {(s.A == "" ? "chiunque" : nomi[s.A] + " e " + nomi[s.B])} | {string.Join(" — ", s.Righe)} | {Nota(s.DalGiorno)} |\n");
        md.Append("\n# Discorsi a scelte\n\nDa `Assets/src/Core/DiscorsiDati.cs`. Tono: R rassicura, D dubbio, C chiesa, S setta, V cibo vero, T tace.\n");
        string ultimo = null;
        foreach (var c in Discorsi.Tutte)
        {
            if (c.Chi != ultimo) md.Append($"\n## {(nomi.TryGetValue(c.Chi, out var n) ? n : c.Chi)}\n");
            ultimo = c.Chi;
            md.Append($"\n**{c.Id}** — {c.Apertura}\n\n");
            foreach (var x in c.Scelte) md.Append($"- [{x.Tono}] {x.Testo} → {x.Reazione}{(x.Passo >= 0 ? $" *(alleanza {x.Passo})*" : "")}\n");
        }
        System.IO.File.WriteAllText(file, md.ToString());
    }

    static string Nota(int giorno) => giorno > 1 ? $"[da approvare] dal giorno {giorno}" : "";

    static string Quando(Contesto c) => c switch
    {
        Contesto.Saluto => "saluto", Contesto.Giusto => "prezzo giusto", Contesto.Caro => "prezzo caro",
        Contesto.Vuoto => "scaffale vuoto", Contesto.Attesa => "attesa", Contesto.Resto => "resto giusto",
        Contesto.RestoPoco => "resto scarso", Contesto.RestoTroppo => "resto in più", Contesto.Luogo => "luogo",
        Contesto.Ora => "ora", _ => "dopo una presa",
    };
}
