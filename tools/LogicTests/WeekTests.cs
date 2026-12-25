using System;

// Confronto a semi appaiati: nessuna vendita, serate in casa, dolci sugli scaffali.
static class WeekTests
{
    const int Trials=400;
    enum Menu { Before, Cooked, Packaged, Mixed }

    static int Count(Menu menu)
    {
        int successes=0;
        for(int seed=1;seed<=Trials;seed++)
        {
            var s=new GameState(seed,500000);
            Roster.Populate(s);
            for(;s.Day<=GameState.LastDay;s.Day++)
            {
                if(menu==Menu.Before)
                {
                    s.Protagonist.EatenToday.Add(FoodKind.Natural);
                    s.Daughter.EatenToday.Add(FoodKind.Natural);
                }
                else s.FamilyDinner(menu==Menu.Cooked || menu==Menu.Mixed && s.Day%2==1
                    ? FoodKind.Natural : FoodKind.Industrial);
                if(s.Rng.NextDouble()<.6f)
                {
                    int sweets=s.Rng.Next(1,3);
                    for(int i=0;i<sweets;i++) s.Daughter.EatenToday.Add(FoodKind.Industrial);
                }
                Night.Resolve(s);
                if(s.Protagonist.Taken || s.Daughter.Taken) break;
                s.Rng=new Random(s.Rng.Next());
            }
            if(s.Day>GameState.LastDay) successes++;
        }
        return successes;
    }

    internal static void Run()
    {
        int before=Count(Menu.Before), home=Count(Menu.Cooked), mixed=Count(Menu.Mixed), ready=Count(Menu.Packaged);
        Console.WriteLine($"Settimane concluse su {Trials}: prima {before}, casa {home}, alternato {mixed}, confezionato {ready}");
        if(home<=before || home>=Trials || mixed>=home || mixed<=ready || ready==0)
            throw new Exception("Le strategie devono incidere sulla settimana senza garantire l'esito.");
    }
}
