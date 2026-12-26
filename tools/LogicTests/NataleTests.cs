// Dieci giorni su molti semi con quattro modi di giocare; finali, sere, indizi, discorsi.
using System;
using System.Collections.Generic;
using System.Linq;

static class NataleTests
{
    const int Semi = 400;
    static void Check(bool ok, string msg) { if (!ok) throw new Exception("Natale: " + msg); }

    static GameState Nuova(int seed)
    {
        var s = new GameState(seed, 500000);
        Roster.Populate(s);
        return s;
    }

    static void Parla(GameState s)
    {
        s.MetConspiracist = s.Day >= Roster.ConspAppearDay;
        foreach (var chi in s.Villagers.Select(v => v.Id).Append("figlia").ToList())
        {
            var c = Discorsi.Prossima(s, chi);
            while (c != null)
            {
                Check(chi == "figlia" || !s.Find(chi)?.Taken != false, "parla un preso " + chi);
                var scelta = c.Scelte.OrderByDescending(x => (x.Passo >= 0 ? 10 : 0) + (c.Gradisce.IndexOf(x.Tono) >= 0 ? 4 : 0)
                    + (x.Tono == 'C' || x.Tono == 'V' ? 3 : x.Tono == 'D' ? 2 : x.Tono == 'S' ? -9 : 0)).First();
                c = Discorsi.Rispondi(s, c, scelta);
            }
        }
    }

    class Stile
    {
        public string Nome;
        public int Attento = 99;      // dal giorno in cui si mette a fare sul serio
        public bool Beve;
        public Func<int, Cena> Cena;  // null: secondo «Attento»
    }

    class Esito
    {
        public Dictionary<Finale, int> Finali = new Dictionary<Finale, int>();
        public double[] Sere = new double[9];
        public double Vivi;
        public int MinVivi = 99, SenzaPrima, Capito;
        public double Quota(Finale f) => Finali.TryGetValue(f, out int n) ? n / (double)Semi : 0;
    }

    static Esito Gioca(Stile stile)
    {
        var e = new Esito();
        for (int seed = 1; seed <= Semi; seed++)
        {
            var s = Nuova(seed);
            for (s.Day = 1; s.Day < GameState.LastDay; s.Day++)
            {
                bool attento = s.Day >= stile.Attento;
                if (s.Day > 1) Indizi.Mattina(s);
                if (attento)
                {
                    Parla(s);
                    foreach (var r in Natale.Quaderno) Natale.MettiDaParte(s, r.Id);
                }
                var sera = attento ? Sera.Novena : Sera.Bar;
                Natale.ScegliSera(s, sera);
                Indizi.Serata(s, sera);
                var cena = stile.Cena != null ? stile.Cena(s.Day) : attento ? Cena.Vera : Cena.Confezionata;
                Natale.Cenare(s, cena);
                if (cena == Cena.Vera) Indizi.Ricettario(s);
                if (stile.Beve) s.Protagonist.EatenToday.Add(FoodKind.Alcohol);
                s.Stock["merendine"] = 1;
                Natale.Dolci(s, .6);
                e.Sere[s.Day - 1] += Natale.AllaNovena(s, s.Day).Count / (double)Semi;
                foreach (var x in Night.Resolve(s))
                {
                    Check(x != s.Daughter, "Giulia presa di notte");
                    if (x == s.Protagonist)
                        Check(s.Day >= Natale.PrimaNotteProtagonista && Natale.Bevute(s) >= Natale.SereDiBevute, "protagonista preso senza bere");
                }
                if (s.Day == 3 && !s.Villagers.Any(v => v.Taken)) e.SenzaPrima++;
                if (s.Day == 1) Check(!s.Villagers.Any(v => v.Taken), "preso la prima notte");
                if (s.Protagonist.Taken) break;
            }
            if (!s.Protagonist.Taken)
            {
                s.Day = GameState.LastDay;
                Indizi.Mattina(s);
                if (stile.Attento <= GameState.LastDay) foreach (var r in Natale.Quaderno) Natale.AggiungiPiatto(s, r.Id);
                else foreach (var c in Natale.Confezioni) Natale.AggiungiPiatto(s, c);
                Check(Natale.Piatti(s).Count == 5, "le ricette sono cinque");
            }
            var presi = s.Villagers.Where(v => v.Taken).Select(v => v.Id).ToList();
            Check(presi.All(id => Discorsi.Prossima(s, id) == null), "parla un preso");
            var finale = Natale.Decidi(s);
            Check(finale == Natale.Decidi(s), "finale non ripetibile");
            Check(Endings.Body(finale, s).Length > 0 && Natale.TgEpilogo(finale).Length > 0, "finale senza testo");
            e.Finali.TryGetValue(finale, out int n);
            e.Finali[finale] = n + 1;
            int vivi = s.Villagers.Count(v => !v.Taken);
            e.Vivi += vivi / (double)Semi;
            e.MinVivi = Math.Min(e.MinVivi, vivi);
            if (Indizi.Raccolti(s).Select(i => i.Verita).Distinct().Count() == 3) e.Capito++;
            else Check(s.Protagonist.Taken && s.Day < 7, "indizi mancanti, " + stile.Nome);
        }
        Console.WriteLine($"{stile.Nome,-22} " + string.Join(" ", ((Finale[])Enum.GetValues(typeof(Finale))).Select(f => $"{f} {e.Quota(f),4:P0}"))
            + $" | vivi {e.Vivi:0.0} (min {e.MinVivi}) | novena {string.Join(" ", e.Sere.Select(x => x.ToString("0.0")))}");
        return e;
    }

    static void PastiESegno()
    {
        var s = Nuova(5);
        s.Day = 1;
        Check(Natale.UltimoPasto(s) == Natale.Pasto.Ignoto && Natale.SegnoCambiato(s) == 0, "primo giorno senza ieri");
        Natale.Cenare(s, Cena.Confezionata);
        s.Day = 2;
        Check(Natale.UltimoPasto(s) == Natale.Pasto.Confezionata, "la cena di ieri");
        Natale.ScegliSera(s, Sera.Bar); // lasciata sola: spinge via il piatto
        Natale.Cenare(s, Cena.Vera);
        Check(Natale.Indisposta(s) && Natale.UltimoPasto(s) == Natale.Pasto.Rifiutata, "piatto rifiutato");
        s.Day = 4;
        Check(Natale.UltimoPasto(s) == Natale.Pasto.Ignoto, "cena vecchia");
        s.Clues.Add("giulia:2:70"); s.Clues.Add("giulia:3:60");
        Check(Natale.SegnoCambiato(s) == -1, "segno più chiaro");
        s.Day = 5; s.Clues.Add("giulia:4:66");
        Check(Natale.SegnoCambiato(s) == 1, "segno più scuro");
        s.Day = 6; s.Clues.Add("giulia:5:66");
        Check(Natale.SegnoCambiato(s) == 0, "segno uguale");
    }

    static void Contorno()
    {
        var giorni = Enumerable.Range(1, GameState.LastDay).ToList();
        Check(GameState.LastDay == 10 && Natale.Data(1) == 16 && Natale.Data(Natale.GiornoEpilogo) == 26, "date");
        Check(new DateTime(1996, 12, 16).DayOfWeek == DayOfWeek.Monday && Natale.DataScritta(7) == "domenica 22 dicembre 1996", "calendario 1996");
        Check(giorni.Select(Calendario.Fatto).Distinct().Count() == 10 && giorni.Select(Quarantena.Comunicato).Distinct().Count() == 10, "giorni ripetuti");
        Check(giorni.All(g => Quarantena.Annuncio(g).Contains(Quarantena.Comunicato(g))) && Quarantena.Annuncio(4).StartsWith("Da una finestra") && Quarantena.Annuncio(5).StartsWith("Altoparlante"), "un comunicato ogni mattina");
        PastiESegno();
        Check(Enumerable.Range(1, 9).Select(Natale.Predica).Distinct().Count() == 9, "prediche");
        Check(!Quarantena.Attiva(4) && Quarantena.Attiva(5) && Quarantena.Livello(1) == 0, "quarantena");
        foreach (Strada strada in Enum.GetValues(typeof(Strada)))
            Check(Indizi.Tutti.Where(i => i.Strada == strada).Select(i => i.Verita).Distinct().Count() >= 2, "strada povera " + strada);
        foreach (Verita cosa in Enum.GetValues(typeof(Verita)))
            Check(Indizi.Tutti.Where(i => i.Verita == cosa).Select(i => i.Strada).Distinct().Count() >= 3, "meno di tre strade per " + cosa);
        foreach (var id in Natale.Confezioni) Check(Catalog.Get(id) != null, "confezione " + id);
        // salvataggio: un vecchio lascia i valori di partenza (MorningSave non chiama Ripristina), uno nuovo li riporta
        var s = Nuova(3);
        var v = s.Find("rosa");
        Check(v.Tendenza < 0 && v.Fiducia > 0 && s.Alleanza == 0 && v.Toni.Length == Discorsi.Toni.Length, "valori di partenza");
        Fede.Ripristina(v, .9f, .4f, 2, null);
        Check(v.Fiducia == .9f && v.Tendenza == .4f && v.PastiVeri == 2 && v.Toni.Length == Discorsi.Toni.Length, "ripristino");
    }

    static void Discorso()
    {
        var tutte = Discorsi.Tutte;
        Check(tutte.Select(c => c.Id).Distinct().Count() == tutte.Count, "id doppi");
        var minimi = new Dictionary<string, int> { ["parroco"] = 8, ["vittorio"] = 8, ["figlia"] = 6, ["profeta_elia"] = 6, ["profeta_nives"] = 6, ["agente1"] = 1, ["agente2"] = 1, ["agente3"] = 1 };
        foreach (var v in Nuova(1).Villagers) if (!minimi.ContainsKey(v.Id)) minimi[v.Id] = 3;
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
            s.Day = new[] { 2, 4, 6, 8 }[c.DaSettimana - 1];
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
        g.Day = 7;
        foreach (var v in g.Villagers) v.Taken = v.Id != "mimmo";
        var dopo = Discorsi.Prossima(g, "mimmo");
        Check(dopo == null || !Battute.Nomina(dopo.Apertura, g.Villagers.Where(v => v.Taken).Select(v => v.Name).ToList()), "nomina un preso");

        // chi va alla setta compra più industriale
        rosa.Tendenza = -.5f; float a = Fede.Peso(rosa, FoodKind.Industrial) / Fede.Peso(rosa, FoodKind.Natural);
        rosa.Tendenza = .8f; float b = Fede.Peso(rosa, FoodKind.Industrial) / Fede.Peso(rosa, FoodKind.Natural);
        Check(b > a * 2, "la tendenza non cambia la spesa");
    }


    internal static void Run()
    {
        Contorno();
        Discorso();
        var passivo = Gioca(new Stile { Nome = "passivo" });
        var bevitore = Gioca(new Stile { Nome = "bevitore", Beve = true });
        var meta = Gioca(new Stile { Nome = "attento dal giorno 5", Attento = 5 });
        var ottimo = Gioca(new Stile { Nome = "ottimo", Attento = 1 });
        var tardi = Gioca(new Stile { Nome = "attento dal giorno 8", Attento = 8 });
        var alterno = Gioca(new Stile { Nome = "un giorno sì e uno no", Attento = 1, Cena = g => g % 2 == 0 ? Cena.Vera : Cena.Confezionata });
        Check(passivo.SenzaPrima + meta.SenzaPrima + ottimo.SenzaPrima == 0, "nessuna sparizione entro la terza notte");
        Check(passivo.Vivi >= 3 && passivo.Vivi <= 5, "sopravvissuti senza intervento: " + passivo.Vivi);
        Check(passivo.Sere[8] < passivo.Sere[0] - 4 && passivo.Sere[4] < passivo.Sere[0] && passivo.Sere[8] <= passivo.Sere[4], "la chiesa non si svuota");
        Check(passivo.Quota(Finale.Passeggiata) > .95, "il passivo si salva");
        Check(bevitore.Quota(Finale.PrimoDellaLista) > .95, "il bevitore non viene preso");
        Check(meta.Quota(Finale.Passeggiata) < .1, "dal giorno 5 non ci si salva");
        Check(tardi.Quota(Finale.Passeggiata) > .9, "dal giorno 8 è ancora troppo facile");
        Check(ottimo.Quota(Finale.TavolaLunga) > .7, "la tavola lunga è irraggiungibile");
        Check(meta.Quota(Finale.Tavola) > .1, "la tavola non si vede");
        Check(alterno.Quota(Finale.Passeggiata) > .25 && alterno.Quota(Finale.Passeggiata) < .45, "alternare: circa due su tre si salvano, " + alterno.Quota(Finale.Passeggiata));
        Console.WriteLine($"✓ {Discorsi.Tutte.Count} conversazioni, {Indizi.Tutti.Length} indizi, {Semi} semi per stile");
    }
}
