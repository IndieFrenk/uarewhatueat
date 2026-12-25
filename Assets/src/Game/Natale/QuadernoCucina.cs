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
        var daFare = Natale.Quaderno.Where(r => !s.Clues.Contains("piatto:" + r.Id)).ToList();
        var pronte = daFare.Where(r => Natale.SiPuoFare(s, r.Id)).ToList();
        string testo = string.Join("\n", Natale.Quaderno.Select(r =>
            (daFare.Contains(r) ? "• " : "✓ ") + r.Nome + (daFare.Contains(r) ? " — " + Stato(s, r) : "") + "\n<i>" + r.Nota + "</i>"));
        UIKit.Choices("Il quaderno di Anna", testo, pronte.Select(r => "Cucina: " + r.Nome).Append("Chiudi").ToArray(), i =>
        {
            if (i < pronte.Count) Cucina(s, pronte[i], pos);
        }, UIKit.Page.Book, UIKit.CloseMenu);
    }

    /// <summary>Cosa manca e da chi si trova.</summary>
    static string Stato(GameState s, Ricetta r)
    {
        if (s.Clues.Contains("dispensa:" + r.Id)) return r.Ingrediente + ": in dispensa";
        var v = s.Find(r.Chi);
        if (v == null || v.Taken) return "manca " + r.Ingrediente + ": " + (v?.Name ?? "chi l'aveva") + " non c'è più";
        return "manca " + r.Ingrediente + ": da " + v.Name + (Natale.SiPuoFare(s, r.Id) ? "" : ", che ancora non si fida");
    }

    // L'unico punto in cui si cucina: qui si aggancia il minigioco (CucinaInsieme.Avvia).
    static void Cucina(GameState s, Ricetta r, Vector3 pos)
    {
        Natale.AggiungiPiatto(s, r.Id);
        Braccia.Fai(Gesto.Posa, pos + Vector3.up * .1f);
        UIKit.Toast(r.Nome + ": pronta per Natale.", 5f);
    }
}
