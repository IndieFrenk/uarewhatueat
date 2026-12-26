// La giornata a spostamenti fisici: orologio, cartello, sera nel posto dove si arriva, dieci giorni senza stalli.
using System;
using System.Linq;

static class GiornataTests
{
    const float Pranzo = 12.5f, Riapertura = 15.5f, Chiusura = 20f;
    static void Check(bool ok, string msg) { if (!ok) throw new Exception("Giornata: " + msg); }

    static GameState Nuova()
    {
        var s = new GameState(7, 500000);
        Roster.Populate(s);
        return s;
    }

    // la messa vissuta: la frase da seduti o a metà, durata sempre finita, la pace una volta a testa
    static void Messa()
    {
        Check(Giornata.OraDellaFrase(0, true) && Giornata.OraDellaFrase(.5f, false) && !Giornata.OraDellaFrase(.49f, false), "la frase arriva da seduti o a metà");
        Check(Giornata.DurataMessa(20, false) == 1 && Giornata.DurataMessa(20, true) > 1, "durata della messa");
        Check(Giornata.DurataMessa(23.5f, true) + 23.5f < Giornata.FineOrologio && Giornata.DurataMessa(23.9f, false) > 0, "la messa finisce prima dell'orologio");
        foreach (var (x, z) in new[] { (73f, 92f), (107f, 106f), (119f, 124f), (112f, 112f) }) Check(Isolamento.Dentro(x, z), $"il bosco dei funghi è fuori dal confine: {x} {z}");
        Check(Enumerable.Range(1, 9).Select(g => Natale.Lettura(g).testo).Distinct().Count() == 9, "una lettura diversa ogni sera");
        var s = Nuova();
        var quattro = s.Villagers.Take(4).ToList();
        foreach (var v in quattro) v.Fiducia = .5f;
        foreach (var v in quattro) Check(Natale.Pace(s, v.Id) && !Natale.Pace(s, v.Id), "la pace si dà una volta");
        Check(quattro.Count(v => v.Fiducia > .5f) == 3, "la pace conta per tre: " + string.Join(" ", quattro.Select(v => v.Id + "=" + v.Fiducia)));
    }

    static void FineSettimana()
    {
        // calendario
        Check(Giornata.BottegaAperta(6, GamePhase.ShopMorning) && !Giornata.BottegaAperta(6, GamePhase.Lunch), "sabato solo mattina");
        Check(!Giornata.BottegaAperta(7, GamePhase.Morning), "domenica chiusa");
        Check(Giornata.Cartello(GamePhase.Morning, false, 7) == null && Giornata.Cartello(GamePhase.Lunch, false, 6) == null, "cartello");
        Check(Giornata.Cartello(GamePhase.ShopMorning, true, 6) == GamePhase.Lunch && Giornata.Cartello(GamePhase.Lunch, false, 8) == GamePhase.ShopAfternoon, "cartello feriale");
        Check(Giornata.Scadenza(GamePhase.ShopMorning, 6, 18f, 13f, 16f, 20f) == GamePhase.Lunch, "sabato niente riapertura");

        // ritrovamento garantito: notte, giorno dopo, lontananza
        var s = new GameState(7, 500000);
        Roster.Populate(s);
        s.Day = 6;
        s.SetPhase(GamePhase.Lunch);
        Gita.Accetta(s);
        Check(Gita.Accettata(s) && !Gita.Raccogli(s, 1) && Gita.Raccogli(s, 2), "si perde al secondo fungo");
        Gita.Perdi(s);
        Check(Gita.Persa(s) && !Gita.TornaDaSola(s, 10) && Gita.TornaDaSola(s, 100), "lontano torna");
        s.SetPhase(GamePhase.Evening);
        Check(Gita.TornaDaSola(s, 10), "di sera torna");

        // indizio del rifugio: una volta sola, e va nel quaderno (ha spazi)
        Check(Gita.VediRifugio(s) && !Gita.VediRifugio(s) && s.Clues.Contains(Gita.RigaRifugio), "indizio");
        Gita.Trova(s);
        Check(!Gita.Persa(s), "trovata");

        // i funghi: la cena vera riesce
        s.Daughter.Fiducia = 0;
        Giornata.Cenare(s, Cena.Vera);
        Check(s.Daughter.EatenToday.Contains(FoodKind.Natural) && !s.Daughter.EatenToday.Contains(FoodKind.Industrial), "cena coi funghi");
    }

    public static void Run()
    {
        FineSettimana();
        Messa();
        Console.WriteLine("=== GiornataTests ===");
        SeraUnaVoltaPerLuogo();
        ChiNonFaNulla();
        CartelloEScuola();
        PrimiGiorni();
        DieciGiorni();
        Console.WriteLine("Giornata: ok");
    }

    static void SeraUnaVoltaPerLuogo()
    {
        var casi = new[] { (Luogo.Chiesa, true, Sera.Novena), (Luogo.Bar, false, Sera.Bar), (Luogo.ExCinema, false, Sera.ExCinema) };
        foreach (var (luogo, conLei, attesa) in casi)
        {
            var s = Nuova(); s.Day = 5; s.Phase = GamePhase.Evening;
            Check(Giornata.SeraDelLuogo(s, Luogo.Fuori, conLei) == null, "per strada non comincia niente");
            var sera = Giornata.SeraDelLuogo(s, luogo, conLei);
            Check(sera == attesa, "sera sbagliata in " + luogo);
            Natale.ScegliSera(s, sera.Value, conLei);
            int sole = s.NightsDaughterAlone, segni = s.Clues.Count;
            foreach (Luogo altro in Enum.GetValues(typeof(Luogo)))
                Check(Giornata.SeraDelLuogo(s, altro, conLei) == null, "seconda sera dopo " + luogo);
            Natale.ScegliSera(s, Sera.Bar);
            Check(s.NightsDaughterAlone == sole && s.Clues.Count == segni && Natale.SeraDi(s, 5) == attesa, "registrata due volte " + luogo);
            Check(Giornata.Rifiuto(s, luogo, false) == null, "ci si può rientrare: " + luogo);
            Check(Giornata.Rifiuto(s, luogo == Luogo.Bar ? Luogo.Chiesa : Luogo.Bar, false) != null, "gli altri chiudono");
            Check(Giornata.Rifiuto(s, Luogo.Casa, false) == null, "casa è sempre aperta");
        }
        var t = Nuova(); t.Day = 5; t.Phase = GamePhase.Evening;
        Check(Giornata.SeraDelLuogo(t, Luogo.Chiesa, false) == null, "Novena senza Giulia");
        Check(Giornata.SeraDelLuogo(t, Luogo.ExCinema, true) == null && Giornata.Rifiuto(t, Luogo.ExCinema, true) != null, "Giulia all'ex cinema");
        Check(Giornata.SeraDelLuogo(t, Luogo.Casa, true) == null, "passare da casa a prenderla non è la serata");
        Natale.ScegliSera(t, Sera.Bar, conLei: true);
        Check(t.NightsDaughterAlone == 0, "al bar con lei non è sola");
        t.Phase = GamePhase.Morning; t.Day = 6;
        Check(Giornata.SeraDelLuogo(t, Luogo.Bar, false) == null, "di mattina niente serata");
    }

    // nessuno tocca il cartello: la sera arriva lo stesso e il letto si apre
    static void ChiNonFaNulla()
    {
        var p = GamePhase.Morning;
        for (float ora = 7; ora < 24; ora += .05f) p = Giornata.Scadenza(p, 3, ora, Pranzo, Riapertura, Chiusura);
        Check(p == GamePhase.Evening, "senza aprire si resta in " + p);
        Check(Giornata.Scadenza(GamePhase.ShopMorning, 3, 16, Pranzo, Riapertura, Chiusura) == GamePhase.ShopAfternoon, "pranzo saltato");
        Check(Giornata.Scadenza(GamePhase.ShopAfternoon, 3, 19, Pranzo, Riapertura, 18.5f) == GamePhase.Evening, "chiusura di quarantena");
        Check(Giornata.Scadenza(GamePhase.Morning, GameState.LastDay, 23, Pranzo, Riapertura, Chiusura) == GamePhase.Morning, "il 25 si aspetta la tavola");
        Check(Giornata.Ritmo(GamePhase.Bar, 3, Giornata.FineOrologio, false) == 0, "il giorno cambia solo a letto");
        Check(Giornata.Ritmo(GamePhase.Morning, 3, 8, false) < Giornata.Ritmo(GamePhase.ShopMorning, 3, 8, true), "respiro lento");
    }

    static void PrimiGiorni()
    {
        // chiudere di buon mattino non è il pranzo: riaprendo non si salta alle 15:30
        Check(Giornata.Cartello(GamePhase.ShopMorning, true, 1, 8.2f, 12.5f) == GamePhase.ShopMorning
              && Giornata.Cartello(GamePhase.ShopMorning, true, 1, 12f, 12.5f) == GamePhase.Lunch, "chiusura di buon mattino");
        Check(Giornata.Ritmo(GamePhase.ShopMorning, 3, 9, true) == Giornata.Passo && Giornata.Ritmo(GamePhase.Morning, 1, 7, false) < Giornata.Ritmo(GamePhase.Morning, 2, 7, false), "giornata lunga, prima mattina calma");

        var s = new GameState(1, 1000);
        Check(PrimoGiorno.Corrente(s) == PrimoGiorno.Passo.Sveglia && Giornata.Appunto(s, false) == "Alzarsi.", "si comincia dal letto");
        s.SetPhase(GamePhase.ShopMorning);
        PrimoGiorno.Segna(s, PrimoGiorno.Passo.Apri); // chi salta un passo non resta bloccato
        Check(PrimoGiorno.Corrente(s) == PrimoGiorno.Passo.Prendi, "aperta la bottega si passa alla roba");
        PrimoGiorno.Segna(s, PrimoGiorno.Passo.Cliente);
        Check(PrimoGiorno.Fatto(s, PrimoGiorno.Passo.Prezzo) && PrimoGiorno.Corrente(s) == PrimoGiorno.Passo.Resto, "servito il cliente");
        PrimoGiorno.Segna(s, PrimoGiorno.Passo.Resto);
        PrimoGiorno.Segna(s, PrimoGiorno.Passo.Ordine);
        Check(PrimoGiorno.Corrente(s) == null, "la chiusura aspetta il pomeriggio");
        s.SetPhase(GamePhase.Evening);
        Check(PrimoGiorno.Corrente(s) == PrimoGiorno.Passo.Campana, "la campana");
        s.Day = 2; s.SetPhase(GamePhase.ShopMorning);
        Check(PrimoGiorno.Corrente(s) == PrimoGiorno.Passo.Camion, "il camion");
        for (var p = PrimoGiorno.Passo.Sveglia; p <= PrimoGiorno.Passo.Consegna; p++)
            Check(!string.IsNullOrEmpty(PrimoGiorno.Pensiero(p)) && !string.IsNullOrEmpty(PrimoGiorno.Pensiero(p, true)), "testo " + p);

        for (int g = 1; g < 4; g++)
            Check(Clientela.Totale(g) < Clientela.Totale(g + 1) && Clientela.Pausa(g) > Clientela.Pausa(g + 1) && Clientela.Insieme(g, 9) <= Clientela.Insieme(g + 1, 9), "clienti in crescita " + g);
        Check(Clientela.Insieme(1, 0) == 1 && Clientela.Insieme(1, 5) == 2, "mai più di due il primo giorno");

        var vivi = new[] { "vecchia", "concetta", "salvatore" };
        Check(Consegne.DelGiorno(1, 1, vivi).Count == 0 && Consegne.DelGiorno(1, 2, vivi).Count == 1, "prima consegna il secondo giorno");
    }

    static void CartelloEScuola()
    {
        Check(Giornata.Cartello(GamePhase.Morning, false, 1) == GamePhase.ShopMorning, "apre");
        Check(Giornata.Cartello(GamePhase.ShopMorning, true, 1) == GamePhase.Lunch, "pranzo");
        Check(Giornata.Cartello(GamePhase.Lunch, false, 1) == GamePhase.ShopAfternoon, "riapre");
        Check(Giornata.Cartello(GamePhase.ShopAfternoon, true, 1) == GamePhase.ShopAfternoon, "chiusura anticipata");
        Check(Giornata.Cartello(GamePhase.Evening, false, 1) == null && Giornata.Cartello(GamePhase.Morning, false, GameState.LastDay) == null, "chiuso");

        var s = Nuova(); s.Phase = GamePhase.Morning;
        float f = s.Daughter.Fiducia;
        Check(Giornata.AspettaScuola(s) && Giornata.DoveGiulia(s) == Giulia.Posto.Casa, "aspetta a casa");
        s.Phase = GamePhase.ShopMorning;
        Check(Giornata.DoveGiulia(s) == Giulia.Posto.Casa, "aspetta ancora");
        Check(Giornata.VaAScuola(s, true) && !Giornata.VaAScuola(s, false), "a scuola una volta");
        Check(Giornata.DoveGiulia(s) == Giulia.Posto.Scuola && s.Daughter.Fiducia < f + .001f, "da sola, delusa");
        s.Day = 7;
        Check(!Giornata.AspettaScuola(s), "domenica niente scuola");

        s.Phase = GamePhase.ShopAfternoon;
        Check(Giulia.Chiudi(s) && Giulia.Chiuso(s), "chiude");
        Giulia.Riapri(s);
        Check(!Giulia.Chiuso(s), "riapre");
    }

    static void DieciGiorni()
    {
        for (int stile = 0; stile < 4; stile++)
        {
            var s = Nuova();
            while (s.Day < GameState.LastDay)
            {
                s.Phase = GamePhase.Morning;
                float ora = 7;
                while (s.Phase != GamePhase.Evening && ora < 24)
                {
                    s.Phase = Giornata.Scadenza(s.Phase, s.Day, ora, Pranzo, Riapertura, Chiusura);
                    ora += .25f;
                }
                Check(s.Phase == GamePhase.Evening, "giorno " + s.Day + " senza sera");
                var luogo = stile == 0 ? Luogo.Casa : stile == 1 ? Luogo.Chiesa : stile == 2 ? Luogo.Bar : Luogo.ExCinema;
                if (Giornata.SeraDelLuogo(s, luogo, stile < 2) is Sera sera) Natale.ScegliSera(s, sera, stile < 2);
                if (stile == 1) Giornata.Cenare(s, Cena.Vera);
                Giornata.Coricarsi(s);
                Check(Giornata.Cenato(s) && Natale.SeraDi(s, s.Day) != null, "giorno " + s.Day + " senza cena o sera");
                Check(Giornata.Cenare(s, Cena.Vera) == null, "due cene");
                Check(s.Clues.Count(c => c.StartsWith($"sera:{s.Day}:")) == 1, "due sere il giorno " + s.Day);
                Night.Resolve(s);
                if (s.Protagonist.Taken) break;
                s.Day++;
            }
            Check(s.Day == GameState.LastDay || s.Protagonist.Taken, "non si arriva al 25, stile " + stile);
        }
    }
}
