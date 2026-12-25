using System;
using System.Collections.Generic;

static class RulesTests
{
    static void Check(bool cond, string msg)
    {
        if (!cond) throw new Exception($"Test fallito: {msg}");
    }

    public static void Run()
    {
        // Test: Spend non va sotto zero
        {
            var econ = new Economy(100);
            int speso = econ.Spend(50);
            Check(speso == 50, "Spend: dovrebbe spendere 50");
            Check(econ.Savings == 50, "Spend: Savings dovrebbe essere 50");

            speso = econ.Spend(100);
            Check(speso == 50, "Spend: dovrebbe spendere solo 50 rimasti");
            Check(econ.Savings == 0, "Spend: Savings dovrebbe essere 0");
            Check(econ.Savings >= 0, "Spend: Savings non deve andare sotto zero");
        }

        // Test: Earn funziona e ignora negativi
        {
            var econ = new Economy(100);
            econ.Earn(50);
            Check(econ.Savings == 150, "Earn: dovrebbe aggiungere 50");
            Check(econ.EarnedToday == 50, "Earn: EarnedToday dovrebbe essere 50");

            econ.EarnedToday = 0;
            econ.Earn(-10);
            Check(econ.Savings == 150, "Earn: negativi dovrebbero essere ignorati");
            Check(econ.EarnedToday == 0, "Earn: EarnedToday dovrebbe rimanere 0");
        }

        // Test: SpentToday accumula
        {
            var econ = new Economy(1000);
            econ.Spend(100);
            econ.Spend(50);
            Check(econ.SpentToday == 150, "Spend: SpentToday dovrebbe accumulare");
        }

        // Test: Mark clamp 0..1
        {
            var v = new Villager { Mark = 0.5f, Drinker = false, Smoker = false };
            v.EatenToday.Add(FoodKind.Natural);
            MarkRules.ApplyDay(v);
            Check(v.Mark >= 0f && v.Mark <= 1f, "ApplyDay: Mark deve stare in 0..1");
            Check(v.Mark > 0.5f, "ApplyDay: Natural dovrebbe aumentare il marchio");
        }

        // Test: Cibo naturale alza il marchio
        {
            var v = new Villager { Mark = 0.3f, Drinker = false, Smoker = false };
            v.EatenToday.Add(FoodKind.Natural);
            MarkRules.ApplyDay(v);
            Check(v.Mark == 0.3f + MarkRules.NaturalGain, "ApplyDay: Natural +0.08");
            Check(v.EatenToday.Count == 0, "ApplyDay: EatenToday deve essere svuotato");
        }

        // Test: Industriale abbassa il marchio
        {
            var v = new Villager { Mark = 0.5f, Drinker = false, Smoker = false };
            v.EatenToday.Add(FoodKind.Industrial);
            MarkRules.ApplyDay(v);
            Check(v.Mark == 0.5f + MarkRules.IndustrialLoss, "ApplyDay: Industrial -0.07");
        }

        // Test: Alcol abbassa il marchio
        {
            var v = new Villager { Mark = 0.5f, Drinker = false, Smoker = false };
            v.EatenToday.Add(FoodKind.Alcohol);
            MarkRules.ApplyDay(v);
            Check(v.Mark == 0.5f + MarkRules.AlcoholLoss, "ApplyDay: Alcohol -0.09");
        }

        // Test: Fumo abbassa il marchio
        {
            var v = new Villager { Mark = 0.5f, Drinker = false, Smoker = false };
            v.EatenToday.Add(FoodKind.Tobacco);
            MarkRules.ApplyDay(v);
            Check(v.Mark == 0.5f + MarkRules.TobaccoLoss, "ApplyDay: Tobacco -0.09");
        }

        // Test: Drinker abituale abbassa il marchio
        {
            var v = new Villager { Mark = 0.5f, Drinker = true, Smoker = false };
            MarkRules.ApplyDay(v);
            Check(v.Mark == 0.5f + MarkRules.DrinkerDaily, "ApplyDay: Drinker -0.04");
        }

        // Test: Smoker abituale abbassa il marchio
        {
            var v = new Villager { Mark = 0.5f, Drinker = false, Smoker = true };
            MarkRules.ApplyDay(v);
            Check(v.Mark == 0.5f + MarkRules.SmokerDaily, "ApplyDay: Smoker -0.04");
        }

        // Test: Mark pieno (>= VisibleThreshold) → prob <= 0.02
        {
            var v = new Villager { Mark = 1f, Taken = false };
            float prob = MarkRules.TakeProbability(v, 7);
            Check(prob <= 0.02f, "TakeProbability: Mark pieno deve limitare a max 0.02");
        }

        // Test: Mark 0 alla nona notte → probabilità alta
        {
            var v = new Villager { Mark = 0f, Taken = false };
            float prob = MarkRules.TakeProbability(v, 9);
            Check(prob > 0.15f, "TakeProbability: Mark 0, ultima settimana → probabilità alta");
        }

        // Test: Taken → probabilità 0
        {
            var v = new Villager { Mark = 0f, Taken = true };
            float prob = MarkRules.TakeProbability(v, 7);
            Check(prob == 0f, "TakeProbability: Taken deve dare 0");
        }

        // Test: il tetto cumulato ferma le prese anche con tutti senza marchio; Giulia mai
        {
            var s = new GameState(42, 0);
            Roster.Populate(s);
            for (s.Day = 1; s.Day <= GameState.LastDay; s.Day++)
            {
                foreach (var v in s.Villagers) v.Mark = 0f;
                foreach (var v in MarkRules.ResolveNight(s)) { v.Taken = true; v.TakenOnDay = s.Day; }
                int presi = s.Villagers.FindAll(v => v.Taken).Count;
                Check(presi <= s.Par.maxPresiEntro[System.Math.Min(s.Day, 9) - 1], "ResolveNight: tetto sforato il giorno " + s.Day);
                Check(!s.Protagonist.Taken && !s.Daughter.Taken, "chi non beve e Giulia non si toccano");
            }
        }

        Console.WriteLine("RulesTests: 14 test passed.");
    }
}
