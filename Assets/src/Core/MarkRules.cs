using System;
using System.Collections.Generic;

/// <summary>
/// Regola nascosta del marchio. Logica pura (testabile con tools/LogicTests).
/// Industriale, alcol e fumo lo tolgono; naturale lo mantiene o lo fa comparire.
/// La presa è casuale: il cibo cambia la probabilità, non dà certezze.
/// </summary>
public static class MarkRules
{
    public const float VisibleThreshold = 0.35f;

    // Modificatori del marchio per il cibo
    public const float NaturalGain = 0.08f;
    public const float IndustrialLoss = -0.07f;
    public const float AlcoholLoss = -0.09f;
    public const float TobaccoLoss = -0.09f;

    // Modificatori abituali
    public const float DrinkerDaily = -0.04f;
    public const float SmokerDaily = -0.04f;

    /// <summary>Aggiorna il marchio con quanto mangiato oggi (più fumo/alcol abituali) e svuota EatenToday.</summary>
    public static void ApplyDay(Villager v)
    {
        float delta = 0f;

        // Applica l'effetto del cibo mangiato
        foreach (var food in v.EatenToday)
        {
            switch (food)
            {
                case FoodKind.Natural:
                    delta += NaturalGain;
                    break;
                case FoodKind.Industrial:
                    delta += IndustrialLoss;
                    break;
                case FoodKind.Alcohol:
                    delta += AlcoholLoss;
                    break;
                case FoodKind.Tobacco:
                    delta += TobaccoLoss;
                    break;
            }
        }

        // Applica gli effetti abituali
        if (v.Drinker) delta += DrinkerDaily;
        if (v.Smoker) delta += SmokerDaily;

        // Aggiorna il marchio e clamp a 0..1
        v.Mark = Math.Max(0f, Math.Min(1f, v.Mark + delta));

        // Svuota l'elenco di quanto mangiato
        v.EatenToday.Clear();
    }

    /// <summary>Probabilità (0..1) di essere preso stanotte. Cresce di settimana in settimana e col marchio basso.</summary>
    public static float TakeProbability(Villager v, int day, ParametriMese par = null, bool famiglia = false)
    {
        par = par ?? new ParametriMese();
        if (v.Taken || day < v.FirstTakeDay || famiglia && day <= par.giorniProtetti) return 0f;
        var settimane = par.presaPerSettimana;
        float prob = (1f - v.Mark) * (1f - v.Mark) * settimane[Math.Max(0, Math.Min((day - 1) / 7, settimane.Length - 1))];
        if (v.Mark >= VisibleThreshold) // col segno il rischio è piccolo, mai nullo
        {
            float tetto = famiglia ? par.tettoFamiglia : par.tettoMarchio;
            prob = Math.Max(tetto * .5f, Math.Min(prob, tetto));
        }
        return Math.Max(0f, Math.Min(1f, prob));
    }

    /// <summary>
    /// Notte: ritorna chi viene preso (senza segnarlo). I paesani hanno un tetto cumulato per settimana,
    /// così il paese si svuota piano e non si svuota mai del tutto.
    /// </summary>
    public static List<Villager> ResolveNight(GameState s)
    {
        var taken = new List<Villager>();
        foreach (var v in new[] { s.Protagonist, s.Daughter })
            if (!v.Taken && s.Rng.NextDouble() < TakeProbability(v, s.Day, s.Par, true)) taken.Add(v);

        var par = s.Par;
        int posti = par.maxPresiEntro[Math.Max(0, Math.Min((s.Day - 1) / 7, par.maxPresiEntro.Length - 1))];
        foreach (var v in s.Villagers) if (v.Taken) posti--;
        var ordine = new List<Villager>(s.Villagers); // a sorte: il tetto non favorisce nessuno
        for (int i = ordine.Count - 1; i > 0; i--)
        {
            int j = s.Rng.Next(i + 1);
            var x = ordine[i]; ordine[i] = ordine[j]; ordine[j] = x;
        }
        foreach (var v in ordine)
        {
            if (posti <= 0) break;
            if (!v.Taken && s.Rng.NextDouble() < TakeProbability(v, s.Day, par)) { taken.Add(v); posti--; }
        }
        return taken;
    }
}
