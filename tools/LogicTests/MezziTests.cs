using System;
using System.Collections.Generic;
using System.Linq;

static class MezziTests
{
    static void Check(bool ok, string cosa) { if (!ok) throw new Exception("Mezzi: " + cosa); }

    public static void Run()
    {
        var vivi = VillageRoutine.Homes.Select(h => h.Who).ToList();
        for (int giorno = 1; giorno <= 28; giorno++)
        {
            var oggi = Consegne.DelGiorno(1994, giorno, vivi);
            Check(oggi.Count == (giorno == 1 || giorno == Giornata.Domenica ? 0 : giorno == 2 ? 1 : 2), "consegne: nessuna il primo giorno e la domenica, poi una, poi due");
            Check(oggi.Select(c => c.Chi).Distinct().Count() == oggi.Count, "una consegna a testa");
            foreach (var c in oggi)
                Check(vivi.Contains(c.Chi) && c.Quantita <= Consegne.Cassone && c.Paga > c.Quantita * Catalog.Get(c.Prodotto).Cost, "paga sopra il costo");
            var bis = Consegne.DelGiorno(1994, giorno, vivi);
            Check(oggi.Select(c => c.Chi + c.Prodotto + c.Quantita).SequenceEqual(bis.Select(c => c.Chi + c.Prodotto + c.Quantita)), "stesso seme stesse consegne");
            var cassa = Consegne.Fornitore(giorno);
            Check(cassa.Count <= Consegne.Cassone && cassa.All(id => Catalog.Get(id) != null), "cassa del fornitore");
        }
        Check(Consegne.DelGiorno(1, 3, new List<string>()).Count == 0, "nessuno in vita, nessuna consegna");

        Check(!Quarantena.Attiva(Quarantena.GiornoConfini - 1) && Quarantena.Attiva(Quarantena.GiornoConfini), "inizio dei confini chiusi");
        foreach (var s in VillageRoutine.Spots.Values) Check(Isolamento.Dentro(s.X, s.Z), "punto del paese fuori dal perimetro: " + s.Id);
        foreach (var p in Isolamento.Posti)
        {
            Check(Isolamento.Dentro(p.X - p.FuoriX * 6, p.Z - p.FuoriZ * 6), "dietro il blocco si sta dentro: " + p.Id);
            Check(!Isolamento.Dentro(p.X + p.FuoriX * 4, p.Z + p.FuoriZ * 4), "oltre il blocco si e' fuori: " + p.Id);
        }

        // urto: cordoli si', muretti no; la fascia che tocca copre 25, 60 e 120 cm
        Check(!Urto.Scalino(0, .15f) && Urto.Scalino(0, .3f) && !Urto.Scalino(.3f, 0), "gradino dei mezzi");
        Check(Urto.Basso <= .25f && Urto.Alto >= 1.2f, "altezze d'urto");
        // muro in x = 1: di sbieco si striscia lungo il muro, di fronte ci si ferma
        float mx = .95f, mz = 0;
        bool Muro(float x, float z, float v) { if (x >= 1) return false; mx = x; mz = z; return true; }
        for (int i = 0; i < 40; i++) Urto.Scivola(mx, mz, 45, .1f, Muro);
        Check(mx < 1 && mz > 1, "si scivola lungo il muro");
        Check(Urto.Scivola(.999f, 0, 90, .1f, Muro) == 0, "di fronte non si passa");

        // i mezzi parcheggiati non stanno sui passaggi dei paesani (mezza larghezza del mezzo + mezza persona)
        foreach (var (parcheggio, mezzaW, mezzaL) in new[] { (Consegne.ParcheggioApecar, .68f, 1.38f), (Consegne.ParcheggioVespina, .38f, .93f) })
            foreach (var (a, da, b, fino) in VillageRoutine.Edges())
                for (float t = 0; t <= 1; t += .02f)
                {
                    float x = da[0] + (fino[0] - da[0]) * t - parcheggio[0], z = da[1] + (fino[1] - da[1]) * t - parcheggio[1];
                    double r = parcheggio[2] * Math.PI / 180;
                    double lato = x * Math.Cos(r) - z * Math.Sin(r), lungo = x * Math.Sin(r) + z * Math.Cos(r);
                    Check(Math.Abs(lato) > mezzaW + .3f || Math.Abs(lungo) > mezzaL + .3f, $"parcheggio sul passaggio {a}-{b}");
                }
    }
}
