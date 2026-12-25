using System;
using System.Collections.Generic;
using System.Linq;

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

    /// <summary>Probabilità (0..1) che un paesano sia preso stanotte. Cresce di notte in notte e col marchio basso.</summary>
    public static float TakeProbability(Villager v, int day, ParametriMese par = null)
    {
        par = par ?? new ParametriMese();
        if (v.Taken || day < v.FirstTakeDay) return 0f;
        float prob = (1f - v.Mark) * (1f - v.Mark) * Notte(par.presaPerNotte, day);
        if (v.Mark >= VisibleThreshold) // col segno il rischio è piccolo, mai nullo
            prob = Math.Max(par.tettoMarchio * .5f, Math.Min(prob, par.tettoMarchio));
        return Math.Max(0f, Math.Min(1f, prob));
    }

    static T Notte<T>(T[] valori, int day) => valori[Math.Max(0, Math.Min(day - 1, valori.Length - 1))];

    /// <summary>
    /// Notte: ritorna chi viene preso (senza segnarlo). Giulia mai: si decide alla passeggiata di Natale.
    /// Il protagonista solo se beve. I paesani hanno un tetto cumulato, così il paese non si svuota del tutto;
    /// chi ha il segno debole viene comunque preso secondo il calendario.
    /// </summary>
    public static List<Villager> ResolveNight(GameState s)
    {
        var taken = new List<Villager>();
        if (s.Day >= Natale.UltimoGiorno) return taken;
        if (!s.Protagonist.Taken && Natale.PrendonoTe(s)) taken.Add(s.Protagonist);

        var par = s.Par;
        int gia = s.Villagers.Count(v => v.Taken);
        int posti = Notte(par.maxPresiEntro, s.Day);
        if (s.Alleanza == Discorsi.AlleanzaRiuscita) posti = Math.Min(posti, par.maxPresiAlleanza);
        posti -= gia;
        var ordine = new List<Villager>(s.Villagers); // a sorte: il tetto non favorisce nessuno
        for (int i = ordine.Count - 1; i > 0; i--)
        {
            int j = s.Rng.Next(i + 1);
            var x = ordine[i]; ordine[i] = ordine[j]; ordine[j] = x;
        }
        int presi = 0;
        foreach (var v in ordine)
        {
            if (presi >= posti) break;
            if (s.Rng.NextDouble() < TakeProbability(v, s.Day, par)) { taken.Add(v); presi++; }
        }
        int minimo = Notte(par.minSenzaSegno, s.Day) - gia;
        foreach (var v in s.Villagers.Where(v => !v.Taken && !taken.Contains(v) && s.Day >= v.FirstTakeDay).OrderBy(v => v.Mark))
        {
            bool prima = gia + presi == 0 && s.Day >= 3; // la prima sparizione arriva entro la terza notte
            if (presi >= posti || !prima && (presi >= minimo || v.Mark >= par.segnoSaldo)) break;
            taken.Add(v); presi++;
        }
        return taken;
    }
}
