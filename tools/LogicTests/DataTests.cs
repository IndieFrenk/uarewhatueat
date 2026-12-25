using System;
using System.Collections.Generic;
using System.Linq;

public static class DataTests
{
    public static void Run()
    {
        Console.WriteLine("=== DataTests ===");

        // Test 1: Catalog ha almeno 20 prodotti con id univoci
        TestCatalogCount();

        // Test 2: Margini confrontati
        TestMargins();

        // Test 3: Almeno 4 Sweet
        TestSweets();

        // Test 4: Roster.Populate riempie tutto
        TestRosterPopulation();
    }

    private static void TestCatalogCount()
    {
        if (Catalog.All.Count < 20)
            throw new Exception($"Catalog ha {Catalog.All.Count} prodotti, minimo 20");

        var ids = Catalog.All.Select(p => p.Id).ToList();
        var uniqueIds = new HashSet<string>(ids);
        if (ids.Count != uniqueIds.Count)
            throw new Exception($"Catalog ha id duplicati");

        Console.WriteLine($"✓ Catalog: {Catalog.All.Count} prodotti, id univoci");
    }

    private static void TestMargins()
    {
        var naturals = Catalog.All.Where(p => p.Kind == FoodKind.Natural).ToList();
        var industrials = Catalog.All.Where(p => p.Kind == FoodKind.Industrial).ToList();

        if (naturals.Count == 0 || industrials.Count == 0)
            throw new Exception("Mancano prodotti Natural o Industrial");

        double naturalAvgMargin = naturals.Average(p => (double)(p.BasePrice - p.Cost) / p.Cost);
        double industrialAvgMargin = industrials.Average(p => (double)(p.BasePrice - p.Cost) / p.Cost);

        if (naturalAvgMargin >= industrialAvgMargin)
            throw new Exception($"Natural avg margin {naturalAvgMargin:F2} >= Industrial avg margin {industrialAvgMargin:F2}");

        Console.WriteLine($"✓ Margini: Natural {naturalAvgMargin:F2} < Industrial {industrialAvgMargin:F2}");
    }

    private static void TestSweets()
    {
        var sweets = Catalog.All.Count(p => p.Sweet);
        if (sweets < 4)
            throw new Exception($"Solo {sweets} prodotti Sweet, minimo 4");

        Console.WriteLine($"✓ Sweets: {sweets} prodotti");
    }

    private static void TestRosterPopulation()
    {
        var state = new GameState(seed: 1234, startingSavings: 100000);

        Roster.Populate(state);

        if (state.Protagonist == null)
            throw new Exception("Protagonist non inizializzato");
        if (state.Protagonist.Id != "protagonista")
            throw new Exception($"Protagonist id errato: {state.Protagonist.Id}");

        if (state.Daughter == null)
            throw new Exception("Daughter non inizializzato");
        if (state.Daughter.Id != "figlia")
            throw new Exception($"Daughter id errato: {state.Daughter.Id}");

        if (state.Villagers.Count < 12)
            throw new Exception($"Roster ha {state.Villagers.Count} paesani, minimo 12");

        // Verifica id univoci tra Protagonist, Daughter e Villagers
        var allIds = new List<string> { state.Protagonist.Id, state.Daughter.Id };
        allIds.AddRange(state.Villagers.Select(v => v.Id));

        var uniqueIds = new HashSet<string>(allIds);
        if (allIds.Count != uniqueIds.Count)
            throw new Exception("Roster ha id duplicati");

        // Verifica id fissi
        var fixedIds = new[] { "protagonista", "figlia", "parroco", "barista", "macellaio", "fioraia", "oste", "vecchia", "vittorio", "lucia" };
        var rosterIds = new HashSet<string>(allIds);
        foreach (var fixedId in fixedIds)
        {
            if (!rosterIds.Contains(fixedId))
                throw new Exception($"Id fisso mancante: {fixedId}");
        }

        // Verifica Habits per tutti
        foreach (var v in state.Everyone())
        {
            if (v.Habits == null || v.Habits.Count != 4)
                throw new Exception($"Villager {v.Id} Habits non completo");
        }

        Console.WriteLine($"✓ Roster: Protagonist, Daughter, {state.Villagers.Count} paesani, id univoci");
    }
}
