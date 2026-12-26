using System;
using System.Linq;

static class RegistroTests
{
    static void Check(bool ok, string msg) { if (!ok) throw new Exception("Registro: " + msg); }

    static GameState Nuova(int seme = 1)
    {
        var s = new GameState(seme, 100000);
        Roster.Populate(s);
        return s;
    }

    public static void Run()
    {
        // bilancia e conto
        Check(Servizio.Giudica(200, 170) == Servizio.Peso.Poco, "170 su 200 è poco");
        Check(Servizio.Giudica(200, 180) == Servizio.Peso.Giusto && Servizio.Giudica(200, 230) == Servizio.Peso.Giusto, "tolleranza");
        Check(Servizio.Giudica(200, 240) == Servizio.Peso.Abbondante, "240 su 200 abbonda");
        Check(Servizio.Conto(18000, 200, 200) == 3600, "due etti a 18.000 al chilo");
        Check(Servizio.Conto(18000, 200, 500) == Servizio.Conto(18000, 200, 230), "l'eccesso non si paga");
        Check(Servizio.Conto(18000, 200, 193) % 50 == 0, "arrotondato a 50 lire");
        Check(Servizio.AlTaglio.All(id => Catalog.Get(id) != null), "prodotti al taglio nel catalogo");

        // consigli: la fiducia conta, mai certezze
        var s = Nuova();
        var v = s.Villagers.First(x => x.Habits.Count > 1);
        v.Fiducia = .1f; float poca = Servizio.Convince(v, FoodKind.Industrial, FoodKind.Natural);
        v.Fiducia = .9f; float tanta = Servizio.Convince(v, FoodKind.Industrial, FoodKind.Natural);
        Check(tanta > poca && poca >= .05f && tanta <= .95f, "la fiducia sposta la probabilità");
        foreach (var x in s.Villagers) { float p = Servizio.Convince(x, FoodKind.Natural, FoodKind.Industrial); Check(p >= .05f && p <= .95f, "mai certo: " + x.Id); }

        // le bugie si scoprono sempre di più
        int prima = 0, terza = 0;
        for (int seme = 0; seme < 600; seme++)
        {
            s = Nuova(seme); v = s.Villagers[0];
            if (!Servizio.Nega(s, v)) prima++;
            Servizio.Nega(s, v);
            if (!Servizio.Nega(s, v)) terza++;
        }
        Check(prima > 40 && prima < 150 && terza > prima * 2, $"bugie scoperte {prima} poi {terza}");

        // libretto: chi manca non paga, il debito resta scritto
        s = Nuova(); v = s.Villagers[0]; v.Fiducia = 1;
        Servizio.Credito(s, v, 4500);
        Check(s.Registro.Debito(v.Id) == 4500 && s.Money.Savings == 100000, "a credito non entra niente");
        Check(!Servizio.ChiedeCredito(s, v, 1000, 1), "chi deve non chiede ancora");
        Check(Servizio.ChiedeCredito(s, s.Villagers[1], 1000, 1) && !Servizio.ChiedeCredito(s, s.Villagers[1], 28500, 1), "spesa grossa: non si segna");
        v.Taken = true;
        Check(s.Registro.Libretto(s).Contains("4.500") && s.Registro.Libretto(s).Contains("non verrà"), "il debito di chi manca");
        v.Taken = false;
        int rientrate = 0;
        for (int i = 0; i < 50 && rientrate == 0; i++) rientrate = Servizio.Salda(s, v);
        Check(rientrate == 4500 && s.Money.Savings == 104500 && s.Registro.Debito(v.Id) == 0, "salda una volta sola");

        // quaderno
        s = Nuova(); v = s.Villagers[0]; v.Mark = .8f;
        s.Registro.Segna(1, v, Catalog.Get("birra"), Mossa.Suo);
        s.Registro.Segna(1, v, Catalog.Get("birra"), Mossa.Suo);
        s.Registro.Segna(2, v, Catalog.Get("pane_forno"), Mossa.Consigliato);
        var scheda = s.Registro.Scheda(s, v.Id);
        Check(scheda.Contains("lun 16, segno scuro: Birra x2") && scheda.Contains("mar 17") && scheda.Contains("consiglio tuo"), "scheda: " + scheda);
        Check(s.Registro.Clienti().SequenceEqual(new[] { v.Id }), "un cliente solo");

        // vetrina
        Check(Servizio.PesoVetrina(s, Catalog.Get("birra")) == 1, "vetrina vuota non sposta niente");
        s.Registro.Vetrina = "farina"; s.Registro.VetrinaArrivo = 1;
        Check(Servizio.PesoVetrina(s, Catalog.Get("farina")) > Servizio.PesoVetrina(s, Catalog.Get("olio_oliva"))
            && Servizio.PesoVetrina(s, Catalog.Get("olio_oliva")) > 1 && Servizio.PesoVetrina(s, Catalog.Get("birra")) == 1, "vetrina tira il suo e i simili");
        s.Registro.Vetrina = "pane_forno"; s.Day = 6;
        Check(Servizio.PesoVetrina(s, Catalog.Get("pane_forno")) == 1, "il pane andato in vetrina non tira");

        // colazione
        s = Nuova();
        Check(Servizio.VogliaDiDolci(s) == 1, "senza colazione tutto come prima");
        Check(Servizio.Colazione(s, true) && !Servizio.Colazione(s, false) && Servizio.VogliaDiDolci(s) < 1 && s.Daughter.EatenToday.Count == 0, "pane e latte, una volta sola");
        s.Day = 2;
        Check(Servizio.Colazione(s, false) && s.Daughter.EatenToday.Count == 1, "la merendina conta");

        // libro dei morti
        s = Nuova();
        Check(Parrocchia.Leggibili(s) == 0, "chiuso all'inizio");
        s.Day = 4; s.Find("parroco").Fiducia = .2f;
        Check(Parrocchia.Leggibili(s) == 1, "chi non si fida mostra una pagina");
        s.Find("parroco").Fiducia = .8f;
        Check(Parrocchia.Leggibili(s) == 2, "chi si fida ne mostra due");
        s.Villagers[1].Taken = true;
        Check(Parrocchia.Leggibili(s) == 3 && Parrocchia.Nota("parrocchia:2") != null && Parrocchia.Nota("parrocchia:9") == null, "le pagine di oggi");
    }
}
