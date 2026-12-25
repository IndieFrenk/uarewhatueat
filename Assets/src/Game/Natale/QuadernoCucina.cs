using System.Linq;
using UnityEngine;

/// <summary>Il quaderno di cucina di Anna, in cucina dal primo giorno: le sue ricette, e cucinarne una è un gesto.</summary>
public static class QuadernoCucina
{
    public static void Metti(Transform padre, Vector3 pos)
    {
        NataleModelli.Metti(NataleModelli.Quaderno, padre, pos, new Vector3(.24f, .03f, .18f), new Color(.45f, .2f, .16f), 10);
        var t = WorldBuilder.Group("Quaderno di Anna", padre);
        t.position = pos;
        CounterSpot.Add(t, new Vector3(0, .05f, 0), new Vector3(.3f, .14f, .24f), () => "Apri il quaderno di Anna", () => Apri(pos));
    }

    static void Apri(Vector3 pos)
    {
        var s = GameState.Current;
        var ricette = Natale.Piatti(s);
        string testo = "La sua grafia, le macchie di sugo, le dosi «a occhio».\n\n" + string.Join("\n", ricette.Select(p =>
            (p.Presente ? "✓ " : "• ") + p.Nome + (s.Find(p.Chi) is Villager v ? $"  (ingrediente: {v.Name})" : "")));
        var daFare = ricette.Where(p => !p.Presente).ToList();
        var opzioni = daFare.Select(p => "Cucina: " + p.Nome).Append("Chiudi").ToArray();
        UIKit.Choices("Il quaderno di Anna", testo, opzioni, i =>
        {
            if (i >= daFare.Count) return;
            Natale.AggiungiPiatto(s, daFare[i].Chi); // decide la logica se si può
            var dopo = Natale.Piatti(s).Find(p => p.Chi == daFare[i].Chi);
            if (dopo == null || !dopo.Presente) { UIKit.Toast($"Ti manca l'ingrediente di {s.Find(daFare[i].Chi)?.Name ?? "qualcuno"}."); return; }
            Braccia.Fai(Gesto.Posa, pos + Vector3.up * .1f);
            UIKit.Toast(dopo.Nome + ": pronta per Natale.", 5f);
        }, UIKit.Page.Book, UIKit.CloseMenu);
    }
}
