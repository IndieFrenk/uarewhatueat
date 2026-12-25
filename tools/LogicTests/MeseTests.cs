using System;
using System.Collections.Generic;
using System.Linq;

// Un mese intero su molti semi, con e senza il giocatore che parla; discorsi, domeniche, salvataggi.
static class MeseTests
{
    const int Semi = 400;
    static void Check(bool ok, string msg) { if (!ok) throw new Exception("Mese: " + msg); }

    class Esito
    {
        public double[] Prese = new double[4], Chiesa = new double[4], Setta = new double[4];
        public double Vivi, Alleanze, Famiglia;
        public int MinVivi = 99, MaxPrimaSettimana;
        public Dictionary<Ending, int> Finali = new Dictionary<Ending, int>();
    }

    static GameState Nuova(int seed)
    {
        var s = new GameState(seed, 500000);
        Roster.Populate(s);
        return s;
    }

    /// <summary>Il giocatore che ci prova: per ognuno la risposta che porta verso chiesa, cibo vero o dubbio.</summary>
    static void Parla(GameState s)
    {
        s.MetConspiracist = s.Day >= Roster.ConspAppearDay;
        foreach (var chi in s.Villagers.Select(v => v.Id).Append("figlia").ToList())
        {
            var c = Discorsi.Prossima(s, chi);
            while (c != null)
            {
                var scelta = c.Scelte.OrderByDescending(x => (x.Passo >= 0 ? 10 : 0) + (c.Gradisce.IndexOf(x.Tono) >= 0 ? 4 : 0)
                    + (x.Tono == 'C' || x.Tono == 'V' ? 3 : x.Tono == 'D' ? 2 : x.Tono == 'S' ? -9 : 0)).First();
                c = Discorsi.Rispondi(s, c, scelta);
            }
        }
    }

    static void Domenica(GameState s, Esito e)
    {
        if (s.Day % 7 != 0) return;
        e.Chiesa[s.Day / 7 - 1] += Fede.InChiesa(s, s.Day).Count / (double)Semi;
        e.Setta[s.Day / 7 - 1] += Fede.NellaSetta(s, s.Day).Count / (double)Semi;
    }

    static Esito Gioca(bool parla, bool bene)
    {
        var e = new Esito();
        for (int seed = 1; seed <= Semi; seed++)
        {
            var s = Nuova(seed);
            for (s.Day = 1; s.Day <= GameState.LastDay; s.Day++)
            {
                if (parla) Parla(s);
                s.FamilyDinner(bene ? FoodKind.Natural : FoodKind.Industrial);
                if (s.Rng.NextDouble() < (bene ? .2 : .6)) s.Daughter.EatenToday.Add(FoodKind.Industrial);
                Domenica(s, e);
                foreach (var v in Night.Resolve(s))
                    if (v != s.Daughter && v != s.Protagonist) e.Prese[(s.Day - 1) / 7] += 1.0 / Semi;
                    else { Check(s.Day > s.Par.giorniProtetti, "famiglia presa la prima settimana"); e.Famiglia += 1.0 / Semi; }
                if (s.Day == 7) e.MaxPrimaSettimana = Math.Max(e.MaxPrimaSettimana, s.Villagers.Count(v => v.Taken));
                if (s.Daughter.Taken || s.Protagonist.Taken) break;
            }
            // il paese si conta a fine mese anche se la famiglia è caduta prima
            for (s.Day = Math.Min(s.Day + 1, GameState.LastDay + 1); s.Day <= GameState.LastDay; s.Day++)
            {
                if (parla) Parla(s);
                Domenica(s, e);
                foreach (var v in Night.Resolve(s))
                    if (v != s.Daughter && v != s.Protagonist) e.Prese[(s.Day - 1) / 7] += 1.0 / Semi;
            }
            s.Day = GameState.LastDay;
            int vivi = s.Villagers.Count(v => !v.Taken);
            e.Vivi += vivi / (double)Semi;
            e.MinVivi = Math.Min(e.MinVivi, vivi);
            if (s.Alleanza == Discorsi.AlleanzaRiuscita) e.Alleanze += 1.0 / Semi;
            var f = Endings.Evaluate(s);
            Check(Endings.Body(f, s).Length > 0, "finale senza testo");
            e.Finali.TryGetValue(f, out int n);
            e.Finali[f] = n + 1;
        }
        return e;
    }

    static void Stampa(string nome, Esito e) => Console.WriteLine(
        $"{nome}: prese per settimana {string.Join(" / ", e.Prese.Select(x => x.ToString("0.0")))}, vivi {e.Vivi:0.0} (min {e.MinVivi}), " +
        $"in chiesa {string.Join("→", e.Chiesa.Select(x => x.ToString("0.0")))}, dalla setta {string.Join("→", e.Setta.Select(x => x.ToString("0.0")))}, " +
        $"alleanza {e.Alleanze:P0}, famiglia presa {e.Famiglia:P0}, finali {string.Join(" ", e.Finali.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value}"))}");

    static void Discorso()
    {
        var tutte = Discorsi.Tutte;
        Check(tutte.Select(c => c.Id).Distinct().Count() == tutte.Count, "id doppi");
        var minimi = new Dictionary<string, int> { ["parroco"] = 8, ["vittorio"] = 8, ["figlia"] = 6, ["profeta_elia"] = 6, ["profeta_nives"] = 6, ["agente1"] = 1, ["agente2"] = 1, ["agente3"] = 1 };
        foreach (var v in Nuova(1).Villagers) if (!minimi.ContainsKey(v.Id)) minimi[v.Id] = 4;
        foreach (var m in minimi) Check(tutte.Count(c => c.Chi == m.Key) >= m.Value, "poche conversazioni per " + m.Key);
        foreach (var c in tutte)
        {
            Check(minimi.ContainsKey(c.Chi), "chi è " + c.Chi);
            Check(c.Scelte.Length >= 2 && c.Scelte.Length <= 5, "scelte " + c.Id);
            foreach (var x in c.Scelte)
            {
                Check(Discorsi.Toni.IndexOf(x.Tono) >= 0 && x.Testo.Length > 0 && x.Testo.Length <= 70 && x.Reazione.Length > 0, "riga " + c.Id + ": " + x.Testo);
                if (x.Poi != null) Check(Discorsi.Trova(x.Poi).Seguito && Discorsi.Trova(x.Poi).Chi == c.Chi, "seguito " + c.Id);
                Check(Battute.Spezza(x.Reazione).Count <= 4, "reazione lunga " + c.Id);
            }
            if (c.Seguito) { Check(tutte.Any(p => p.Scelte.Any(x => x.Poi == c.Id)), "seguito orfano " + c.Id); continue; }

            // raggiungibile: nello stato adatto, fatte le altre, tocca a lei
            var s = Nuova(5);
            s.Day = (c.DaSettimana - 1) * 7 + 3;
            if (c.Chiusi) s.Day = Math.Max(s.Day, Quarantena.GiornoConfini);
            s.MetConspiracist = true;
            if (c.Passo >= 0) s.Alleanza = c.Passo;
            var chi = c.Chi == "figlia" ? s.Daughter : s.Find(c.Chi);
            if (chi != null)
            {
                if (c.Setta) chi.Tendenza = .6f;
                if (c.Chiesa) chi.Tendenza = -.6f;
                if (c.Fiducia) chi.Fiducia = .7f;
                if (c.Sfiducia) chi.Fiducia = .3f;
            }
            if (c.Preso)
            {
                var testo = c.Apertura + string.Join(" ", c.Scelte.Select(x => x.Testo + " " + x.Reazione));
                var preso = s.Villagers.First(v => v.Id != c.Chi && !Fede.Fermo(v.Id) && !Battute.Nomina(testo, new[] { v.Name }));
                preso.Taken = true;
            }
            foreach (var altra in tutte.Where(a => a.Chi == c.Chi && a.Id != c.Id)) s.Clues.Add("disc:" + altra.Id);
            Check(Discorsi.Prossima(s, c.Chi) == c, "irraggiungibile " + c.Id);

            foreach (var x in c.Scelte) // ogni ramo si percorre
            {
                var copia = Nuova(6);
                copia.Day = s.Day;
                var poi = Discorsi.Rispondi(copia, c, x);
                Check((poi == null) == (x.Poi == null), "ramo " + c.Id);
            }
            if (chi != null)
            {
                chi.Taken = true;
                Check(Discorsi.Prossima(s, c.Chi) == null, "parla un preso " + c.Id);
            }
        }

        // un discorso al giorno, ripetere rende meno, chi è sparito non viene nominato
        var g = Nuova(2);
        var rosa = g.Find("rosa");
        var prima = Discorsi.Prossima(g, "rosa");
        Discorsi.Rispondi(g, prima, prima.Scelte[0]);
        Check(Discorsi.Prossima(g, "rosa") == null, "due discorsi lo stesso giorno");
        var mimmo = g.Find("mimmo");
        var spinta = new Scelta { Tono = 'C', Testo = "x", Reazione = "y" };
        var finta = Discorsi.Trova("mimmo_1");
        float t0 = mimmo.Tendenza; Discorsi.Rispondi(g, finta, spinta);
        float d1 = t0 - mimmo.Tendenza, t1 = mimmo.Tendenza; Discorsi.Rispondi(g, finta, spinta);
        Check(d1 > 0 && t1 - mimmo.Tendenza < d1, "rendimenti decrescenti");
        g.Day = 16;
        foreach (var v in g.Villagers) v.Taken = v.Id != "mimmo";
        var dopo = Discorsi.Prossima(g, "mimmo");
        Check(dopo == null || !Battute.Nomina(dopo.Apertura, g.Villagers.Where(v => v.Taken).Select(v => v.Name).ToList()), "nomina un preso");

        // chi va alla setta compra più industriale
        rosa.Tendenza = -.5f; float a = Fede.Peso(rosa, FoodKind.Industrial) / Fede.Peso(rosa, FoodKind.Natural);
        rosa.Tendenza = .8f; float b = Fede.Peso(rosa, FoodKind.Industrial) / Fede.Peso(rosa, FoodKind.Natural);
        Check(b > a * 2, "la tendenza non cambia la spesa");
    }

    static void Contorno()
    {
        var fatti = Enumerable.Range(1, 28).Select(Calendario.Fatto).ToList();
        var comunicati = Enumerable.Range(1, 28).Select(Quarantena.Comunicato).ToList();
        Check(fatti.Distinct().Count() == 28 && comunicati.Distinct().Count() == 28, "giorni ripetuti");
        Check(!Quarantena.Attiva(7) && Quarantena.Attiva(14) && Quarantena.Livello(1) == 0, "quarantena");

        // salvataggio: un vecchio lascia i valori di partenza (MorningSave non chiama Ripristina), uno nuovo li riporta
        var s = Nuova(3);
        var v = s.Find("rosa");
        Check(v.Tendenza < 0 && v.Fiducia > 0 && s.Alleanza == 0 && v.Toni.Length == Discorsi.Toni.Length, "valori di partenza");
        Fede.Ripristina(v, .9f, .4f, 2, null);
        Check(v.Fiducia == .9f && v.Tendenza == .4f && v.PastiVeri == 2 && v.Toni.Length == Discorsi.Toni.Length, "ripristino");
    }

    internal static void Run()
    {
        Contorno();
        Discorso();
        var fermo = Gioca(false, true);
        var parla = Gioca(true, true);
        var male = Gioca(false, false);
        Stampa("senza intervento", fermo);
        Stampa("con intervento  ", parla);
        Stampa("cena confezionata", male);
        Check(fermo.MaxPrimaSettimana <= 1 && parla.MaxPrimaSettimana <= 1 && male.MaxPrimaSettimana <= 1, "più di una presa la prima settimana");
        Check(fermo.Prese[0] < fermo.Prese[1] && fermo.Prese[1] < fermo.Prese[3], "le prese non crescono");
        Check(fermo.Vivi >= 3 && fermo.Vivi <= 5 && fermo.MinVivi >= 3, "sopravvissuti senza intervento: " + fermo.Vivi);
        Check(parla.Vivi > fermo.Vivi + 1.5, "parlare non salva abbastanza");
        for (int i = 1; i < 4; i++) Check(fermo.Chiesa[i] < fermo.Chiesa[i - 1], "la chiesa non si svuota");
        Check(parla.Chiesa[3] > fermo.Chiesa[3] + 1, "la chiesa non si recupera");
        Check(parla.Alleanze > .5, "l'alleanza riesce troppo di rado");
        var finali = fermo.Finali.Keys.Concat(parla.Finali.Keys).Concat(male.Finali.Keys).Distinct().ToList();
        foreach (var f in new[] { Ending.Loss, Ending.SavedAlone, Ending.SharedSalvation }) Check(finali.Contains(f), "finale mai visto " + f);
        // l'amaro dipende dai soldi e dalle risate: si controlla a mano
        var amaro = Nuova(4);
        amaro.Day = 28; amaro.SymbolFragments = GameState.FragmentsToDecode; amaro.Money.Spend(450000);
        foreach (var v in amaro.Villagers) v.Derided = true;
        Check(Endings.Evaluate(amaro) == Ending.Bitter, "finale amaro");
        Console.WriteLine($"✓ {Discorsi.Tutte.Count} conversazioni, {Discorsi.Tutte.Sum(c => c.Scelte.Length)} risposte");
    }
}
