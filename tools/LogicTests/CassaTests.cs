using System;

static class CassaTests
{
    static void Check(bool cond, string msg)
    {
        if (!cond) throw new Exception($"Test fallito: {msg}");
    }

    static int Cut(int lire) => Array.IndexOf(Cassa.Tagli, lire);

    static int[] Pezzi(params int[] valori)
    {
        var p = new int[Cassa.Tagli.Length];
        foreach (var v in valori) p[Cut(v)]++;
        return p;
    }

    public static void Run()
    {
        // tagli e resto con disponibilità limitata
        Check(Cassa.Arrotonda(1310) == 1300 && Cassa.Arrotonda(1330) == 1350, "arrotonda ai 50");
        var scelta = Cassa.Componi(600, Pezzi(500, 200, 200, 200));
        Check(scelta != null && scelta[Cut(200)] == 3 && scelta[Cut(500)] == 0, "600 = 3×200 anche se c'è il 500");
        Check(Cassa.Componi(300, Pezzi(500, 200)) == null, "resto impossibile");
        Check(Cassa.Componi(700, Pezzi(500, 200, 100, 100))[Cut(500)] == 1, "meno pezzi possibile");

        var rng = new Random(3);
        for (int dovuto = 50; dovuto <= 120000; dovuto += 1350)
        {
            int pagato = Cassa.Valore(Cassa.Pagamento(dovuto, rng));
            Check(pagato >= dovuto, "il cliente paga almeno il dovuto");
        }

        // vendita giusta: cassetto e atteso crescono del dovuto, una volta sola
        var c = new Cassa();
        int fondo = c.Atteso;
        var v = new Vendita(c, 1300, Pezzi(2000));
        Check(!v.Chiudi(), "non si chiude coi soldi sul banco");
        v.Prendi(Cut(2000));
        v.Scomparto(Cut(2000));
        Check(v.Manca != null, "manca il resto");
        v.Scomparto(Cut(500));
        v.Scomparto(Cut(200));
        Check(v.Porgi(100) == EsitoResto.Giusto, "700 di resto");
        Check(v.Chiudi() && !v.Chiudi(), "una sola registrazione");
        Check(c.Atteso == fondo + 1300 && Cassa.Valore(c.Cassetto) == c.Atteso, "quadra");

        // resto di meno: protesta, poi di più: contento e ammanco
        v = new Vendita(c, 1000, Pezzi(5000));
        v.Prendi(Cut(5000));
        v.Scomparto(Cut(5000));
        v.Scomparto(Cut(2000));
        Check(v.Porgi(100) == EsitoResto.Poco, "resto scarso rifiutato");
        v.Scomparto(Cut(2000));
        v.Scomparto(Cut(500));
        Check(v.Porgi(100) == EsitoResto.Troppo && v.Chiudi(), "resto in più accettato");
        Check(c.Chiudi() == -500, "ammanco di 500");
        Check(c.Atteso == fondo && Cassa.Valore(c.Cassetto) == fondo, "dopo il versamento resta il fondo");

        // piccola mancanza non notata: eccedenza
        v = new Vendita(c, 900, Pezzi(1000));
        v.Prendi(Cut(1000));
        v.Scomparto(Cut(1000));
        Check(v.Porgi(100) == EsitoResto.Giusto && v.Chiudi(), "100 lire non le guarda");
        Check(c.Chiudi() == 100, "eccedenza");

        // tasto rapido e cliente che se ne va
        var prima = (int[])c.Cassetto.Clone();
        v = new Vendita(c, 3150, Pezzi(10000));
        Check(v.RestoGiusto() && Cassa.Valore(v.Resto) == 6850, "resto giusto in un colpo");
        v.Annulla();
        Check(Cassa.Valore(c.Cassetto) == Cassa.Valore(prima) && !v.Chiudi() && c.Atteso == fondo, "annullata");
        Array.Clear(c.Cassetto, 0, c.Cassetto.Length);
        v = new Vendita(c, 150, Pezzi(200));
        Check(!v.RestoGiusto(), "senza spiccioli non si fa");

        // scadenze
        var pane = Catalog.Get("pane_forno");
        Check(Scorte.Stato(pane, 1, 1) == Freschezza.Buono, "pane di oggi");
        Check(Scorte.Stato(pane, 1, 2) == Freschezza.InScadenza, "pane di ieri");
        Check(Scorte.Stato(pane, 1, 3) == Freschezza.Scaduto, "pane vecchio");
        Check(Scorte.Stato(Catalog.Get("zucchero"), 1, 7) == Freschezza.Buono, "lo zucchero non scade");

        // domanda
        float P(string id, int percento, Freschezza f = Freschezza.Buono, float quota = .25f)
        {
            var p = Catalog.Get(id);
            return Scorte.Domanda(p.BasePrice * percento / 100, p, f, quota, .05f, .4f);
        }
        Check(P("pane_forno", 100) == 1f && P("patatine", 100) == 1f, "a listino si compra");
        Check(P("pane_forno", 120) < .5f && P("patatine", 120) < .2f, "a +20% si esita davvero");
        Check(P("sigarette", 120) > .8f, "il vizio si paga");
        Check(P("pane_forno", 120, quota: .8f) > P("pane_forno", 120, quota: 0), "l'abitudine tollera di più");
        Check(P("pane_forno", 100, Freschezza.InScadenza) == 0f && P("pane_forno", 70, Freschezza.InScadenza) == 1f, "in scadenza va scontato");
        Check(P("pane_forno", 10, Freschezza.Scaduto) == 0f, "scaduto non si vende");
    }
}
