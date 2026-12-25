using System;

public enum Freschezza { Buono, InScadenza, Scaduto }

/// <summary>Scadenze del fresco e domanda sensibile al prezzo. Logica pura.</summary>
public static class Scorte
{
    /// <summary>Scadono solo i freschi (fino a 5 giorni); il resto dura più della settimana.</summary>
    public static Freschezza Stato(Product p, int arrivo, int oggi)
    {
        if (p == null || p.ShelfLifeDays > 5) return Freschezza.Buono;
        int eta = oggi - arrivo;
        return eta > p.ShelfLifeDays ? Freschezza.Scaduto : eta == p.ShelfLifeDays ? Freschezza.InScadenza : Freschezza.Buono;
    }

    /// <summary>
    /// Probabilità di acquisto. Sul genuino e sull'industriale si tira di più sul prezzo, sui vizi meno;
    /// chi compra spesso quel tipo (quota delle sue abitudini, 0..1) sopporta un po' di più.
    /// La merce in scadenza vale il 70% del listino.
    /// </summary>
    public static float Domanda(int prezzo, Product p, Freschezza stato, float quota, float margine, float zero)
    {
        if (stato == Freschezza.Scaduto) return 0f;
        int valore = stato == Freschezza.InScadenza ? p.BasePrice * 7 / 10 : p.BasePrice;
        switch (p.Kind)
        {
            case FoodKind.Natural: zero *= .75f; break;
            case FoodKind.Industrial: margine = 0f; zero *= .6f; break;
            default: margine *= 3f; zero *= 1.5f; break;
        }
        zero = Math.Max(margine + .01f, zero * (.8f + .8f * Math.Min(1f, Math.Max(0f, quota))));
        return PriceRules.BuyChance(prezzo, valore, margine, zero);
    }
}
