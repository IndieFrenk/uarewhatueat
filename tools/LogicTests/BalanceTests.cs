using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// Un mese di bottega: clienti come NPCManager, domanda di Scorte, scadenze, riordino serale.
// I parametri si leggono da GlobalConfig.cs, così un ritocco non lascia il test indietro.
static class BalanceTests
{
    const int Trials = 200;
    static string config;

    static float Cfg(string name)
    {
        if (config == null)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(dir.FullName, "Assets/src/GlobalConfig.cs"))) dir = dir.Parent;
            config = File.ReadAllText(Path.Combine(dir.FullName, "Assets/src/GlobalConfig.cs"));
        }
        return float.Parse(Regex.Match(config, name + @"\s*=\s*([0-9.]+)f?;").Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture);
    }

    static int UnitCost(Product p) => (int)Math.Round(p.Cost * (p.Kind == FoodKind.Industrial ? 1f - Cfg("truckIndustrialDiscount")
        : p.Kind == FoodKind.Natural ? 1f + Cfg("truckSurchargeNatural") : 1f));

    static int Costo(Product p, int giorno) => p.Kind == FoodKind.Natural ? (int)Math.Round(UnitCost(p) + p.Cost * Quarantena.RincaroFresco(giorno)) : UnitCost(p);

    class Item { public Product P; public int Day, Price; }

    class Week { public double Ricavi, Acquisti, Buttato, Venduti, Utile, Saldo, Presi; }

    static Week Play(int seed, Product[] listino, int par, float ricarico)
    {
        var s = new GameState(seed, (int)Cfg("startingSavings"));
        Roster.Populate(s);
        s.Botteghe.Seme = seed; // la spesa dei paesani nelle botteghe entra con Night.Resolve
        float margine = Cfg("priceFreeMargin"), zero = Cfg("priceZeroAt"), sconto = Cfg("discountWeightBonus");
        float spawnMin = Cfg("customerSpawnMin"), spawnMax = Cfg("customerSpawnMax");
        int fissi = (int)(Cfg("dailyRent") + Cfg("dailyBills"));
        int Price(Product p, Freschezza f) => Cassa.Arrotonda((int)(p.BasePrice * ricarico * (f == Freschezza.InScadenza ? .7f : 1f)));
        var shelf = new List<Item>();
        var week = new Week();
        int complaints = 0;
        for (s.Day = 1; s.Day <= GameState.LastDay; s.Day++)
        {
            foreach (var i in shelf.Where(i => Scorte.Stato(i.P, i.Day, s.Day) == Freschezza.Scaduto).ToList())
            {
                week.Buttato += UnitCost(i.P);
                shelf.Remove(i);
            }
            // consegna del mattino: si riporta ogni prodotto al livello di scorta
            foreach (var p in listino)
                for (int n = shelf.Count(i => i.P == p); n < par && s.Money.Savings >= Costo(p, s.Day); n++)
                {
                    week.Acquisti += s.Money.Spend(Costo(p, s.Day));
                    shelf.Add(new Item { P = p, Day = s.Day });
                }
            foreach (var i in shelf) i.Price = Price(i.P, Scorte.Stato(i.P, i.Day, s.Day));

            float footfall = PriceRules.FootfallFactor(complaints, Cfg("gossipPerComplaint"), Cfg("gossipMaxPenalty"));
            complaints = 0;
            int entrati = 0;
            for (int phase = 0; phase < (Giornata.BottegaAperta(s.Day, GamePhase.ShopAfternoon) ? 2 : Giornata.BottegaAperta(s.Day, GamePhase.ShopMorning) ? 1 : 0); phase++) // mattina e pomeriggio: 4,5 ore = 270 secondi l'una
            {
                var seen = new HashSet<Villager>();
                for (double t = 3; t < 270 && entrati < Clientela.Totale(s.Day); t += (spawnMin + (spawnMax - spawnMin) * s.Rng.NextDouble()) * Clientela.Pausa(s.Day) / footfall)
                {
                    var free = s.Villagers.Where(v => !v.Taken && !seen.Contains(v)).ToList();
                    if (free.Count == 0) continue;
                    var v = free[s.Rng.Next(free.Count)];
                    seen.Add(v);
                    entrati++;
                    var basket = new List<Item>();
                    var refused = new HashSet<Product>();
                    float habits = v.Habits.Values.Sum();
                    for (int visit = s.Rng.Next(1, 4); visit > 0; visit--)
                    {
                        var pool = shelf.Where(i => !refused.Contains(i.P)).ToList();
                        if (pool.Count == 0) break;
                        float Weight(Item i) => (v.Habits.TryGetValue(i.P.Kind, out float w) ? Math.Max(0, w) : .1f)
                            * PriceRules.DiscountWeight(i.Price, i.P.BasePrice, sconto);
                        double r = s.Rng.NextDouble() * pool.Sum(Weight);
                        var pick = pool[pool.Count - 1];
                        foreach (var i in pool) { r -= Weight(i); if (r <= 0) { pick = i; break; } }
                        v.Habits.TryGetValue(pick.P.Kind, out float habit);
                        if (s.Rng.NextDouble() >= Scorte.Domanda(pick.Price, pick.P, Scorte.Stato(pick.P, pick.Day, s.Day),
                                habits > 0 ? habit / habits : 0, margine, zero))
                        {
                            refused.Add(pick.P);
                            continue;
                        }
                        shelf.Remove(pick);
                        basket.Add(pick);
                    }
                    if (basket.Count == 0) { if (refused.Count > 0) complaints++; continue; }
                    int tot = Cassa.Arrotonda(basket.Sum(i => i.Price));
                    s.Money.Earn(tot);
                    week.Ricavi += tot;
                    week.Venduti += basket.Count;
                    week.Utile += tot - basket.Sum(i => UnitCost(i.P));
                    foreach (var i in basket) v.EatenToday.Add(i.P.Kind);
                }
            }
            s.Money.Spend(Giornata.CostiFissi(s.Day, fissi));
            Night.Resolve(s);
        }
        week.Utile -= week.Buttato + Enumerable.Range(1, GameState.LastDay).Sum(g => Giornata.CostiFissi(g, fissi));
        week.Saldo = s.Money.Savings;
        week.Presi = s.Villagers.Count(v => v.Taken);
        return week;
    }

    static Week Average(Product[] listino, int par, float ricarico)
    {
        var sum = new Week();
        for (int seed = 1; seed <= Trials; seed++)
        {
            var w = Play(seed, listino, par, ricarico);
            sum.Ricavi += w.Ricavi / Trials; sum.Acquisti += w.Acquisti / Trials; sum.Buttato += w.Buttato / Trials;
            sum.Venduti += w.Venduti / Trials; sum.Utile += w.Utile / Trials;
            sum.Saldo += w.Saldo / Trials; sum.Presi += w.Presi / Trials;
        }
        return sum;
    }

    internal static void Run()
    {
        var natural = Catalog.All.Where(p => p.Kind == FoodKind.Natural).ToArray();
        var all = Catalog.All.ToArray();
        double bestNatural = double.MinValue, bestAll = double.MinValue;
        Console.WriteLine("Mese medio (lire)       prezzo scorta   ricavi  acquisti  buttato venduti   utile    saldo presi");
        foreach (var (nome, listino) in new[] { ("solo naturale", natural), ("tutto", all) })
            foreach (float ricarico in new[] { 1f, 1.2f })
                foreach (int par in new[] { 1, 2, 3, 5 })
                {
                    var w = Average(listino, par, ricarico);
                    Console.WriteLine($"{nome,-22}{ricarico,7:0.0}{par,7}{w.Ricavi,9:0}{w.Acquisti,10:0}{w.Buttato,9:0}{w.Venduti,8:0}{w.Utile,8:0}{w.Saldo,9:0}{w.Presi,6:0.0}");
                    if (listino == all) bestAll = Math.Max(bestAll, w.Utile);
                    if (listino == natural) bestNatural = Math.Max(bestNatural, w.Utile);
                }
        if (bestNatural < 0) throw new Exception("Con la sola merce naturale non si va più in pari.");
        if (bestAll < bestNatural * 1.2) throw new Exception("L'industriale non tenta abbastanza.");
    }
}
