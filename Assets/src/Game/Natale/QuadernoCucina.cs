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
        var pronte = daFare.Where(r => Giulia.Manca(s, r.Id) == null).Select(r => (r.Id, r.Nome)).ToList();
        if (Giulia.Manca(s, "zeppole") == null) pronte.Add(("zeppole", "Zeppole della Vigilia"));
        string testo = string.Join("\n", Natale.Quaderno.Select(r =>
            (daFare.Contains(r) ? "• " : "✓ ") + r.Nome + (daFare.Contains(r) ? " — " + Stato(s, r) : "") + "\n<i>" + r.Nota + "</i>"));
        testo = Giulia.NotaFarina(s) + "\n" + testo;
        UIKit.Choices("Il quaderno di Anna", testo, pronte.Select(r => "Cucina: " + r.Nome).Append("Come si fanno").Append("Chiudi").ToArray(), i =>
        {
            if (i < pronte.Count) { UIKit.CloseMenu(); Cucina(pronte[i].Id, pos); }
            else if (i == pronte.Count) ComeSiFanno(pos);
        }, UIKit.Page.Book, UIKit.CloseMenu);
    }

    /// <summary>La pagina dei procedimenti: si leggono anche quelli dei piatti che non si possono più fare.</summary>
    static void ComeSiFanno(Vector3 pos) =>
        UIKit.Choices("Come si fanno", string.Join("\n", Natale.Quaderno.Select(r => "• " + r.Nome + "\n<i>" + r.Testo + "</i>")),
            new[] { "Torna alle ricette" }, _ => Apri(pos), UIKit.Page.Book, UIKit.CloseMenu);

    /// <summary>Cosa manca e da chi si trova.</summary>
    static string Stato(GameState s, Ricetta r)
    {
        if (s.Clues.Contains("dispensa:" + r.Id)) return r.Ingrediente + ": in dispensa";
        var v = s.Find(r.Chi);
        if (v == null || v.Taken) return "manca " + r.Ingrediente + ": " + (v?.Name ?? "chi l'aveva") + " non c'è più";
        if (Natale.SiPuoFare(s, r.Id)) return Giulia.Manca(s, r.Id) ?? r.Ingrediente + ": da " + v.Name;
        return "manca " + r.Ingrediente + ": da " + v.Name + ", che ancora non si fida";
    }

    // L'unico punto in cui si cucina.
    static void Cucina(string id, Vector3 pos)
    {
        Braccia.Fai(Gesto.Posa, pos + Vector3.up * .1f);
        CucinaInsieme.Avvia(id);
    }
}
