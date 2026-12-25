using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

// Test dei finali e della dieta notturna. GameState a mano, senza Roster/MarkRules.
static class EndingsTests
{
    static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("Finali: " + msg);
    }

    public static void Run()
    {
        // Ogni finale ha titolo e corpo; la scritta decifrata compare solo se decifrata
        var s = new GameState(1, 500000);
        Roster.Populate(s);
        foreach (Finale f in Enum.GetValues(typeof(Finale)))
        {
            Check(Endings.Title(f) != "" && Endings.Body(f, s) != "", "testo " + f);
            Check(!Endings.Body(f, s).Contains("non commestibile"), "scritta non decifrata " + f);
        }
        s.SymbolFragments = GameState.FragmentsToDecode;
        Check(Endings.Body(Finale.Tavola, s).Contains("non commestibile"), "scritta decifrata");

        // Il segno di Giulia decide la passeggiata: il pranzo pesa forte ma non tutto
        Finale Con(float segno, bool ricco)
        {
            var g = new GameState(1, 0) { Day = GameState.LastDay };
            Roster.Populate(g);
            g.Clues.Add($"giulia:9:{(int)(segno * 100)}");
            if (ricco) foreach (var r in Natale.Quaderno) Natale.AggiungiPiatto(g, r.Id);
            else foreach (var c in Natale.Confezioni) Natale.AggiungiPiatto(g, c);
            Check(Natale.Pranzo(g) == (ricco ? Portata.Vera : Portata.Confezionata), "portata");
            return Natale.Decidi(g);
        }
        Check(Con(.95f, false) != Finale.Passeggiata, "un pranzo solo non condanna");
        Check(Con(.75f, false) == Finale.Passeggiata && Con(.75f, true) == Finale.TavolaLunga, "il pranzo pesa");
        Check(Con(.3f, true) == Finale.Passeggiata, "un pranzo solo non salva");

        // Se chi dà l'ingrediente sparisce la ricetta salta, a meno di averlo messo da parte
        var q = new GameState(1, 0);
        Roster.Populate(q);
        Check(Natale.MettiDaParte(q, "pane"), "dispensa");
        q.Find("rosa").Taken = q.Find("salvatore").Taken = true;
        Check(Natale.SiPuoFare(q, "pane") && !Natale.SiPuoFare(q, "stocco"), "ingrediente");

        // Dieta notturna: 2-3 voci dalle abitudini (fumo e alcol li conta MarkRules), chi ha già mangiato non cambia
        var v = new Villager { Smoker = true, Drinker = true };
        v.Habits[FoodKind.Natural] = 1f;
        Night.FillDiet(v, new Random(3));
        Check(v.EatenToday.Count == 2 || v.EatenToday.Count == 3, "dieta 2-3 voci");
        Check(v.EatenToday.FindAll(k => k == FoodKind.Natural).Count >= 2, "pesca solo dalle abitudini");
        var w = new Villager(); w.Habits[FoodKind.Industrial] = 1f; w.EatenToday.Add(FoodKind.Natural);
        Night.FillDiet(w, new Random(3));
        Check(w.EatenToday.Count == 1, "chi ha già mangiato non viene toccato");
        var z = new Villager(); z.Habits[FoodKind.Industrial] = 9f; z.Habits[FoodKind.Natural] = 0f;
        for (int i = 0; i < 20; i++) Check(Night.Pick(z, new Random(i)) == FoodKind.Industrial, "pesi rispettati");

        // Vittorio non è prendibile prima del giorno in cui appare al bar + 1
        var st = new GameState(1, 0);
        Roster.Populate(st);
        var vitt = st.Find("vittorio");
        for (int d = 1; d < st.Par.vittorioDalGiorno; d++)
            Check(MarkRules.TakeProbability(vitt, d, st.Par) == 0f, "Vittorio al sicuro il giorno " + d);
        Check(MarkRules.TakeProbability(vitt, st.Par.vittorioDalGiorno, st.Par) > 0f, "Vittorio prendibile nell'ultima settimana");
    }
}
