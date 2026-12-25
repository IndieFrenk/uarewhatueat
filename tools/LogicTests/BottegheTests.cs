using System;
using System.Linq;

static class BottegheTests
{
    static void Check(bool ok, string cosa) { if (!ok) throw new Exception("Botteghe: " + cosa); }

    static GameState Nuova()
    {
        var s = new GameState(1, 500000);
        Roster.Populate(s);
        return s;
    }

    internal static void Run()
    {
        const int lun = 0, dom = 6;
        var s = Nuova();
        var b = s.Botteghe;

        // orari: aperto nelle due soste a orologio fermo (7.00 e 12.30)
        foreach (var n in Botteghe.Negozi)
        {
            Check(Botteghe.Aperto(s, n, lun, 7) && Botteghe.Aperto(s, n, lun, 12.5f), n + " chiuso a risveglio o pranzo");
            Check(Botteghe.Aperto(s, n, dom, 7) && !Botteghe.Aperto(s, n, dom, 10.5f), n + " domenica");
            Check(!Botteghe.Aperto(s, n, lun, 22), n + " aperto di notte");
        }
        Check(!Botteghe.Aperto(s, Botteghe.Panificio, lun, 17) && Botteghe.Aperto(s, Botteghe.Macelleria, lun, 17), "pomeriggio");
        Check(Botteghe.Messa(dom, 10) && !Botteghe.Messa(lun, 10) && Botteghe.Rosario(18.5f), "funzioni");

        // tutti i prodotti del banco esistono
        foreach (var n in Botteghe.Negozi)
            foreach (var m in Botteghe.Banco(n)) Check(Catalog.Get(m.Id) != null && Catalog.Get(m.Id).Kind == FoodKind.Natural, "merce " + m.Id);
        Check(Catalog.Paese.All(p => !Catalog.All.Exists(q => q.Id == p.Id)), "id doppi nel catalogo");

        // prezzo: sopra listino (+margine libero), mai meno di quanto paga la trattoria, più caro del camion
        foreach (var n in Botteghe.Negozi)
            foreach (var m in Botteghe.Banco(n))
            {
                var p = Catalog.Get(m.Id);
                int prezzo = Botteghe.Prezzo(p, 1.15f, 300);
                Check(prezzo > p.BasePrice * 1.05f, "rivendendo a listino si guadagna: " + p.Id);
                Check(prezzo >= p.BasePrice + 300, "la trattoria lo paga più di quanto costa: " + p.Id);
                Check(prezzo > p.Cost * 1.12f, "costa meno che dal camion: " + p.Id);
            }

        // scorte e acquisti: finite, e tornano il giorno dopo
        int lire = s.Money.Savings, comprati = 0;
        while (b.Compra(s, Botteghe.Fioraia, "erbe", 7, 1800)) comprati++;
        Check(comprati > 0 && comprati <= 3 && s.Money.Savings == lire - comprati * 1800, "scorta erbe");
        Check(!b.Compra(s, Botteghe.Fioraia, "ortaggi", 7, 3450, 9), "più pezzi di quanti ce ne sono");
        Check(!b.Compra(s, Botteghe.Fioraia, "ortaggi", 22, 3450), "comprato a negozio chiuso");
        s.Day = 2;
        Check(b.Rimasti(s, Botteghe.Fioraia, "erbe", 7) == 3, "scorta non rinnovata");
        var povero = new GameState(1, 100);
        Roster.Populate(povero);
        Check(!povero.Botteghe.Compra(povero, Botteghe.Panificio, "pane_forno", 7, 1600) && povero.Money.Savings == 100, "comprato senza soldi");

        // clienti: stessi a parità di seme, mai un negoziante, e la spesa entra nella dieta
        var giro = b.Clienti(s);
        Check(giro.Count == 5 && giro.SequenceEqual(b.Clienti(s)), "giro dei clienti");
        Check(giro.Select(c => c.who).Distinct().Count() == giro.Count, "cliente doppio");
        Check(giro.All(c => Botteghe.Negozi.All(n => Botteghe.Negoziante(n) != c.who)), "negoziante in coda");
        Check(b.Rimasti(s, Botteghe.Panificio, "pane_forno", 12.5f) == 2, "i clienti non prendono il pane");
        b.FineGiorno(s);
        Check(giro.All(c => s.Find(c.who).EatenToday.SequenceEqual(new[] { FoodKind.Natural })), "dieta dei clienti");

        // routine
        Check(b.AlChiuso(s, "macellaio", 9) && !b.AlChiuso(s, "macellaio", 14), "negoziante al chiuso");
        s.Day = 7;
        var messa = b.Turni(s, 10.5f);
        Check(messa.Any(t => t.Who == "parroco") && messa.Count >= 6 && messa.All(t => t.Luogo == Botteghe.Chiesa), "messa");
        Check(messa.Select(t => t.Who).Distinct().Count() == messa.Count, "fedele doppio");

        // negoziante preso: chiuso, niente turni, niente clienti
        s.Day = 2;
        s.Find("macellaio").Taken = true;
        Check(!Botteghe.Aperto(s, Botteghe.Macelleria, lun, 9) && !b.Compra(s, Botteghe.Macelleria, "carne_paese", 9, 12650), "macelleria aperta senza Rocco");
        Check(b.Turni(s, 9).All(t => t.Luogo != Botteghe.Macelleria) && b.Clienti(s).All(c => c.luogo != Botteghe.Macelleria), "turni a negozio chiuso");
        s.Find("parroco").Taken = true;
        Check(Botteghe.Aperto(s, Botteghe.Chiesa, lun, 9), "la chiesa resta aperta");

        // offerte e candele: si pagano, restano, non toccano nessun marchio
        var marchi = s.Everyone().Select(v => v.Mark).ToArray();
        lire = s.Money.Savings;
        Check(b.Offri(s, 5000) && b.Accendi(s, 3, 500) && !b.Accendi(s, 3, 500), "offerta o candela");
        s.Day = 3;
        b.Rimasti(s, Botteghe.Panificio, "pane_forno", 7); // giorno nuovo
        Check(b.Candele.Contains(3) && b.TotaleOfferte == 5000 && b.Offerte[0].giorno == 2 && s.Money.Savings == lire - 5500, "registro");
        Check(marchi.SequenceEqual(s.Everyone().Select(v => v.Mark)), "le offerte cambiano il marchio");
        Check(!povero.Botteghe.Offri(povero, 1000), "offerta senza soldi");

        // gesti una volta al giorno
        Check(b.Segna(3, "piatto") && !b.Segna(3, "piatto") && b.Segna(4, "piatto"), "gesti del giorno");

        // salvataggio vecchio: nessun campo delle botteghe, si parte pieni
        var vecchio = Nuova();
        vecchio.Day = 4;
        Check(vecchio.Botteghe.Rimasti(vecchio, Botteghe.Fioraia, "ortaggi", 7) == 3 && vecchio.Botteghe.TotaleOfferte == 0, "salvataggio vecchio");

        Console.WriteLine("Botteghe: ok");
    }
}
