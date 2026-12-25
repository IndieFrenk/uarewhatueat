using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Il pranzo di Natale: in due, le ricette di Anna, si serve e si mangia con le mani.</summary>
public static class PranzoScena
{
    public static void Avvia(Action ricomincia) => Regia.Avvia(Pranzo(ricomincia, null, null));

    /// <summary>Per le prove: piatti e finale forzati (null = dalla logica).</summary>
    internal static IEnumerator Pranzo(Action ricomincia, List<PiattoTavola> piatti, Finale? forzato)
    {
        var s = GameState.Current;
        piatti = piatti ?? Natale.Piatti(s);
        Regia.Inizia("pranzo");
        yield return Regia.Sfuma(Color.black, .8f);
        var root = new GameObject("Pranzo").transform;
        Tavola.Apparecchia(root);
        var giulia = Regia.Figura(root, s.Daughter, Tavola.Giulia, 180, true);
        Vector3 occhi = Tavola.Padre + new Vector3(-.3f, 1.45f, 0), mio = Tavola.Davanti(Tavola.Padre), suo = Tavola.Davanti(Tavola.Anna);
        Regia.Occhi(occhi, Tavola.Centro + new Vector3(0, Tavola.Piano + .1f, .22f)); // Giulia tutta dentro
        Regia.Didascalia(Natale.DataScritta(s.Day) + ". Il pranzo di Natale.");
        yield return Regia.Sfuma(Color.clear, 1.2f);
        yield return Regia.Aspetta(2);
        var tipo = Natale.Pranzo(s);

        for (int i = 0; i < piatti.Count; i++)
        {
            if (!piatti[i].Presente) continue;
            yield return Regia.Premi("Servi: " + piatti[i].Nome);
            Braccia.Fai(Gesto.Posa, Tavola.Ricetta(root, i, piatti[i], tipo));
            yield return Regia.Aspetta(.5f);
        }

        // il primo assaggio è per la mamma
        yield return Regia.Guarda(suo, 1f);
        var assaggio = NataleModelli.Cosa(root, Vector3.Lerp(Tavola.Davanti(Tavola.Giulia), suo, .2f) + Vector3.up * .04f, Vector3.one * .05f, new Color(.7f, .45f, .2f));
        assaggio.transform.position = suo + Vector3.up * .03f;
        yield return Regia.Dici(giulia, "Giulia", "Il primo pezzo è per la mamma.");
        if (!Regia.Salta)
        {
            int cosa = 0;
            do
            {
                yield return Regia.Scegli("A tavola", "Il posto di Anna è apparecchiato.", new[] { "Guarda il suo posto", "Guarda la foto", "Siediti a mangiare" }, i => cosa = i);
                if (cosa == 0) { yield return Regia.Guarda(suo, 1f); yield return Regia.Dici(null, "", "Il piatto pulito, il bicchiere pieno. Il suo scialle sulla sedia."); }
                if (cosa == 1) { yield return Regia.Guarda(NataleModelli.Posto("foto_anna", new Vector3(4.8f, Tavola.Piano, 2.8f)) + Vector3.up * .12f, 1f); yield return Regia.Dici(null, "", "Anna. Rideva mentre scattavi."); }
            } while (cosa != 2);
        }

        yield return Regia.Guarda(giulia.Testa.position, 1f);
        giulia.Guarda(occhi);
        if (tipo == Portata.Confezionata)
        {
            yield return Regia.Dici(giulia, "Giulia", "Papà, è bellissimo! Come in televisione!");
            yield return Regia.Dici(giulia, "Giulia", "Posso prenderne ancora?");
        }
        else if (tipo == Portata.Povera)
        {
            yield return Regia.Dici(giulia, "Giulia", "Tutto qui? È Natale.");
            yield return Regia.Dici(null, "", "Spinge il piatto. Non ti guarda.");
        }
        else
        {
            yield return Regia.Dici(giulia, "Giulia", "L'hai fatto tu? Dal quaderno della mamma?");
            yield return Regia.Dici(giulia, "Giulia", "Sa di quello di mamma.");
        }
        yield return Regia.Guarda(mio, 1f);
        foreach (var boccone in new[] { "Mangia", "Ancora un boccone", "Finisci il piatto" })
        {
            yield return Regia.Premi(boccone);
            Braccia.Fai(Gesto.Caffe, occhi + new Vector3(.25f, -.18f, 0));
            yield return Regia.Aspetta(.9f);
        }
        Natale.Mangia(s);
        yield return Regia.Dici(giulia, "Giulia", "Andiamo a fare due passi? Nevica.");
        var finale = forzato ?? Natale.Decidi(s);
        yield return Regia.Sfuma(Color.black, 1f);
        UnityEngine.Object.Destroy(root.gameObject);
        yield return PasseggiataScena.Passeggia(finale, ricomincia);
    }
}
