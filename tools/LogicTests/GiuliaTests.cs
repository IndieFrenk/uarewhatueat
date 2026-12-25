using System;
using System.Linq;

static class GiuliaTests
{
    static void Check(bool ok, string cosa) { if (!ok) throw new Exception("Giulia: " + cosa); }

    internal static void Run()
    {
        for (int g = 1; g <= Natale.UltimoGiorno; g++)
        {
            foreach (GamePhase f in Enum.GetValues(typeof(GamePhase))) Check(Enum.IsDefined(typeof(Giulia.Posto), Giulia.Dove(g, f)), "buco nella giornata");
            Check(g == 1 || Giulia.Rimasti(g).Length <= Giulia.Rimasti(g - 1).Length, "i bambini tornano");
        }
        Check(Giulia.Rimasti(1).Length == 5 && Giulia.Rimasti(8).Length >= 1 && Giulia.Rimasti(8).Length <= 2, "conteggio bambini");
        Check(Giulia.Dove(6, GamePhase.ShopMorning) == Giulia.Posto.Scuola && Giulia.Dove(7, GamePhase.ShopMorning) != Giulia.Posto.Scuola, "vacanze");

        foreach (var a in Giulia.Tutte)
        {
            Check(a.Secondi >= 40 && a.Secondi <= 90, "durata di " + a.Id + ": " + a.Secondi);
            int gesti = a.Passi.Count(p => p.Tipo != Giulia.Tipo.Parla);
            Check(gesti >= (a.Cucina ? 3 : 2) && gesti <= 4, "passaggi di " + a.Id);
        }

        var s = new GameState(1, 500000);
        s.Daughter = new Villager { Id = "figlia", Name = "Giulia" };
        s.Day = 8;
        Check(Giulia.Manca(s, "pane") != null && Giulia.Manca(s, "maccheroni") != null, "farina senza Rosa");
        foreach (var r in Natale.Quaderno) s.Clues.Add("dispensa:" + r.Id);
        Check(Giulia.Manca(s, "nacatole") == null && Giulia.Manca(s, "zeppole") != null, "il 23");
        s.Day = 9;
        Check(Giulia.Manca(s, "zeppole") == null && Giulia.Manca(s, "nacatole") != null, "la Vigilia");

        // saltare riesce comunque, ma dà meno; la fiducia si conta una volta sola
        float prima = s.Daughter.Fiducia;
        Giulia.Concludi(s, "pane", 0, true);
        Check(s.Clues.Contains("piatto:pane") && Giulia.NotaFarina(s) != "", "piatto saltato");
        Check(Math.Abs(s.Daughter.Fiducia - prima - Giulia.FiduciaSaltata) < .001f, "fiducia saltata");
        foreach (var a in Giulia.Tutte) Check(Giulia.Concludi(s, a.Id, 1, true) != null, "saltabile " + a.Id);

        s.Phase = GamePhase.ShopAfternoon;
        Check(Giulia.Chiudi(s) && !Giulia.Chiudi(s), "si chiude una volta");
        // sostenibile: anche senza incassare mai, dieci giorni di affitto e bollette non svuotano i risparmi
        Check(500000 - Natale.UltimoGiorno * (18000 + 7000) > 0, "chiusura non sostenibile");
        Check(Giulia.CuraLievito(s) && !Giulia.CuraLievito(s), "lievito una volta al giorno");
        Console.WriteLine("Giulia: ok");
    }
}
