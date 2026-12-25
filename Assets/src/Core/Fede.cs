using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Fiducia (0..1 verso il protagonista) e tendenza (-1 chiesa .. +1 setta) di ogni paesano.
/// Cambiano coi giorni e coi discorsi; decidono dove va la domenica, cosa mangia e quindi quanto rischia.
/// </summary>
public static class Fede
{
    public const int GiornoVoci = 2, GiornoApertura = 4;

    // fiducia, tendenza iniziale, quanto lo attira la setta, legami
    static readonly Dictionary<string, (float fiducia, float tendenza, float presa, string[] legami)> caratteri =
        new Dictionary<string, (float, float, float, string[])>
    {
        ["parroco"] = (.55f, -1f, 0f, new string[0]),
        ["vittorio"] = (.35f, 0f, 0f, new string[0]), // ateo: né l'uno né l'altro
        ["vecchia"] = (.4f, -.6f, .4f, new[] { "rosa", "parroco" }),
        ["rosa"] = (.55f, -.5f, .9f, new[] { "vecchia", "lucia" }),
        ["salvatore"] = (.45f, -.4f, .8f, new[] { "fioraia", "vecchia" }),
        ["fioraia"] = (.65f, -.4f, .6f, new[] { "salvatore", "parroco" }),
        ["macellaio"] = (.4f, -.2f, 1f, new[] { "oste" }),
        ["oste"] = (.5f, -.05f, 1.1f, new[] { "macellaio", "mimmo" }),
        ["lucia"] = (.55f, 0f, 1.2f, new[] { "rosa", "concetta" }),
        ["barista"] = (.5f, .15f, 1.2f, new[] { "mimmo", "concetta" }),
        ["mimmo"] = (.45f, .25f, 1.5f, new[] { "barista", "oste" }),
        ["concetta"] = (.35f, .3f, 1.5f, new[] { "barista", "lucia" }),
    };

    /// <summary>Il parroco e l'ateo non si spostano.</summary>
    public static bool Fermo(string id) => id == "parroco" || id == "vittorio";

    public static void Inizializza(Villager v)
    {
        if (!caratteri.TryGetValue(v.Id, out var c)) { v.Fiducia = .6f; return; }
        v.Fiducia = c.fiducia;
        v.Tendenza = c.tendenza;
    }

    /// <summary>Dal salvataggio. Quelli vecchi non hanno i campi: restano i valori di partenza.</summary>
    public static void Ripristina(Villager v, float fiducia, float tendenza, int pastiVeri, int[] toni)
    {
        v.Fiducia = Limita(fiducia, 0, 1);
        v.Tendenza = Limita(tendenza, -1, 1);
        v.PastiVeri = Math.Max(0, pastiVeri);
        if (toni != null && toni.Length == v.Toni.Length) Array.Copy(toni, v.Toni, toni.Length);
    }

    public static float Limita(float x, float min, float max) => x < min ? min : x > max ? max : x;

    /// <summary>Numero 0..1 stabile per seme, giorno e nome.</summary>
    static float Caso(int seed, int giorno, string chiave)
    {
        unchecked
        {
            uint h = 2166136261u ^ (uint)(seed * 31 + giorno * 977);
            foreach (char c in chiave) h = (h ^ c) * 16777619u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return (h & 0xffffff) / 16777216f;
        }
    }

    static bool VaInChiesa(GameState s, Villager v, int giorno)
    {
        if (v.Id == "parroco") return true;
        if (v.Id == "vittorio") return s.Alleanza == Discorsi.AlleanzaRiuscita; // solo per il pranzo
        // col divieto ci vanno solo i più convinti, a meno che il pranzo di Don Mario non sia riuscito
        float soglia = Quarantena.ChiesaVietata(giorno) && s.Alleanza != Discorsi.AlleanzaRiuscita ? -.3f : .05f;
        return v.Tendenza + (Caso(s.Seed, giorno, v.Id) - .5f) * .2f < soglia;
    }

    /// <summary>Chi (vivo) va in chiesa quel giorno: la domenica alla messa, gli altri giorni al rosario.</summary>
    public static List<string> InChiesa(GameState s, int giorno) =>
        s.Villagers.Where(v => !v.Taken && VaInChiesa(s, v, giorno)).Select(v => v.Id).ToList();

    /// <summary>Chi (vivo) va all'ex cinema dalle Fronti Pulite. Nessuno prima dell'apertura.</summary>
    public static List<string> NellaSetta(GameState s, int giorno) => giorno < GiornoApertura ? new List<string>()
        : s.Villagers.Where(v => !v.Taken && !Fermo(v.Id) && v.Tendenza + (Caso(s.Seed, giorno, v.Id) - .5f) * .2f > .2f)
            .Select(v => v.Id).ToList();

    /// <summary>Peso di un tipo di cibo quando fa la spesa: le abitudini piegate dalla tendenza.</summary>
    public static float Peso(Villager v, FoodKind k)
    {
        float w = v.Habits.TryGetValue(k, out float h) ? Math.Max(0, h) : .1f;
        float setta = Math.Max(0, v.Tendenza);
        float vero = Math.Max(0, -v.Tendenza) * .5f + Math.Max(0, v.Fiducia - .5f) + (v.PastiVeri > 0 ? 1f : 0f);
        return k == FoodKind.Natural ? w * (1 + vero) : w * (1 + setta * 1.5f) + (k == FoodKind.Tobacco ? 0 : setta * .3f);
    }

    /// <summary>Stasera, prima della notte: rinfreschi della setta, cucina di casa, promesse mantenute.</summary>
    public static void Pasti(GameState s, Villager v)
    {
        if (Fermo(v.Id)) return;
        if (v.Tendenza > 0 && s.Day >= GiornoVoci && s.Rng.NextDouble() < v.Tendenza)
        {
            // al rinfresco ci si riempie: a cena non resta posto per il resto
            for (int i = 0; i < 2; i++) v.EatenToday.Remove(FoodKind.Natural);
            v.EatenToday.Add(FoodKind.Industrial);
            v.EatenToday.Add(FoodKind.Alcohol);
        }
        if (v.Tendenza < -.2f && s.Rng.NextDouble() < -v.Tendenza * .5f) v.EatenToday.Add(FoodKind.Natural);
        if (v.Fiducia > .55f && s.Rng.NextDouble() < (v.Fiducia - .55f) * 2) v.EatenToday.Add(FoodKind.Natural);
        if (v.PastiVeri > 0)
        {
            v.PastiVeri--;
            v.EatenToday.Add(FoodKind.Natural);
            v.EatenToday.Add(FoodKind.Natural);
        }
    }

    /// <summary>La notte la gente ci ripensa: prediche, amici, sedie vuote.</summary>
    public static void Deriva(GameState s, bool qualcunoSparito)
    {
        int settimana = Math.Min(Discorsi.Settimana(s.Day) - 1, s.Par.forzaSetta.Length - 1);
        var chiesa = InChiesa(s, s.Day);
        var setta = NellaSetta(s, s.Day);
        bool domenica = s.Day % 7 == 0;
        foreach (var v in s.Villagers)
        {
            if (v.Taken || Fermo(v.Id) || !caratteri.TryGetValue(v.Id, out var c)) continue;
            float t = v.Tendenza;
            float forza = s.Day < GiornoVoci ? 0 : s.Par.forzaSetta[settimana] * c.presa;
            if (s.Alleanza == Discorsi.AlleanzaRiuscita) forza *= s.Par.frenoAlleanza;
            if (forza > 0) forza *= 1.3f - v.Fiducia * .6f; // chi si fida di te ascolta meno gli altri
            var amici = c.legami.Select(s.Find).Where(a => a != null && !a.Taken).ToList();
            if (amici.Count > 0) t += (amici.Average(a => a.Tendenza) - t) * .025f;
            if (qualcunoSparito) t += t > -.3f ? .03f : -.02f; // il paradiso consola chi vacilla
            t += forza + (float)(s.Rng.NextDouble() - .5) * .03f;
            if (domenica) t += chiesa.Contains(v.Id) ? -.03f : setta.Contains(v.Id) ? .02f : 0;
            v.Tendenza = Limita(t, -1, 1);
        }
    }
}
