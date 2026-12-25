using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Il pranzo di Natale: in due, le ricette di Anna. Si portano i piatti dalla cucina, si guarda, ci si siede, si mangia.
/// Poi si esce di casa dalla porta, e comincia la passeggiata.
/// </summary>
public static class PranzoScena
{
    /// <summary>La tavola è apparecchiata e non si è ancora finito di mangiare.</summary>
    public static bool InCorso { get; private set; }
    /// <summary>Si è mangiato: resta da uscire.</summary>
    public static bool Mangiato { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => InCorso = Mangiato = false;

    public static void Avvia(Action ricomincia)
    {
        if (!InCorso && !Mangiato) Regia.Avvia(Pranzo(ricomincia, null, null));
    }

    /// <summary>Per le prove: piatti e finale forzati (null = dalla logica).</summary>
    internal static IEnumerator Pranzo(Action ricomincia, List<PiattoTavola> piatti, Finale? forzato)
    {
        var s = GameState.Current;
        piatti = piatti ?? Natale.Piatti(s);
        InCorso = true; Mangiato = false;
        yield return Regia.Sfuma(Color.black, .6f);
        var root = new GameObject("Pranzo").transform;
        Tavola.Apparecchia(root);
        var figlia = UnityEngine.Object.FindAnyObjectByType<Daughter>();
        var giulia = figlia ? figlia.GetComponent<VillageFigure>() : null;
        PerMano.Lascia();
        PerMano.Siede(Tavola.Giulia, 180);
        var tipo = Natale.Pranzo(s);
        Vector3 mio = Tavola.Davanti(Tavola.Padre), suo = Tavola.Davanti(Tavola.Anna);

        CounterSpot Cosa(string nome, Vector3 dove, Vector3 misura, Func<string> etichetta, Action usa)
        {
            var t = WorldBuilder.Group(nome, root);
            t.position = dove;
            return CounterSpot.Add(t, Vector3.zero, misura, etichetta, usa);
        }

        // i piatti aspettano in cucina e si portano uno alla volta
        Transform inMano = null;
        int daServire = 0, numero = 0;
        var arrivo = Vector3.zero;
        for (int i = 0; i < piatti.Count; i++)
        {
            if (!piatti[i].Presente) continue;
            var dove = Tavola.Ricetta(root, i, new PiattoTavola { Nome = piatti[i].Nome }, tipo); // solo il posto
            var piatto = WorldBuilder.Group(piatti[i].Nome, root);
            piatto.position = dove;
            Tavola.Ricetta(piatto, i, piatti[i], tipo);
            foreach (var c in piatto.GetComponentsInChildren<Collider>()) c.enabled = false;
            var piano = Regia.Casa + new Vector3(1.35f + .32f * numero++, 1.7f, 4.3f);
            piano.y = Physics.Raycast(piano, Vector3.down, out var sotto, 1.2f, ~0, QueryTriggerInteraction.Ignore) ? sotto.point.y + .01f : Regia.Casa.y + .92f;
            piatto.position = piano;
            daServire++;
            string nome = piatti[i].Nome;
            CounterSpot.Add(piatto, Vector3.up * .06f, new Vector3(.28f, .2f, .28f), () => inMano ? null : "Porta a tavola: " + nome, () =>
            {
                inMano = piatto; arrivo = dove;
                piatto.GetComponent<BoxCollider>().enabled = false;
                piatto.SetParent(WorldAnchors.Player.GetComponent<PlayerInteraction>().holdPosition);
                piatto.localPosition = Vector3.zero; piatto.localRotation = Quaternion.identity;
            });
        }

        var tavola = Cosa("Tavola da servire", Tavola.Centro + Vector3.up * (Tavola.Piano + .1f), new Vector3(1.8f, .3f, 1.1f), () => "Metti in tavola", () =>
        {
            Braccia.Fai(Gesto.Posa, arrivo);
            inMano.SetParent(root);
            inMano.SetPositionAndRotation(arrivo, Quaternion.identity);
            inMano = null;
            daServire--;
        }).GetComponent<Collider>();
        tavola.enabled = false;

        Cosa("Il posto di Anna", suo + Vector3.up * .06f, new Vector3(.3f, .2f, .3f), () => "Guarda il suo posto",
            () => { MusicaGioco.Silenzio(8); Regia.Avvia(ScenaViva.Di(null, "", "Il piatto pulito, il bicchiere pieno. Il suo scialle sulla sedia.", 4.5f)); });
        Cosa("La foto", NataleModelli.Posto("foto_anna", new Vector3(4.8f, Tavola.Piano, 2.8f)) + Vector3.up * .12f, new Vector3(.24f, .3f, .24f), () => "Guarda la foto",
            () => Regia.Avvia(ScenaViva.Di(null, "", "Anna. Rideva mentre scattavi.", 4)));
        Cosa("La tua sedia", Tavola.Padre + Vector3.up * .55f, new Vector3(.6f, .9f, .6f), () => Cose.Seduto || daServire > 0 ? null : "Siediti a mangiare",
            () => Cose.Siedi(Tavola.Padre + new Vector3(-.2f, .63f, 0), 90, null));
        int bocconi = 0;
        string[] mangia = { "Mangia", "Ancora un boccone", "Finisci il piatto" };
        Cosa("Il tuo piatto", mio + Vector3.up * .06f, new Vector3(.34f, .22f, .34f), () => Cose.Seduto && bocconi < mangia.Length ? mangia[bocconi] : null, () =>
        {
            bocconi++;
            Braccia.Fai(Gesto.Caffe, mio);
        });

        yield return Regia.Sfuma(Color.clear, 1f);
        UIKit.Toast(daServire > 0 ? "Il pranzo di Natale. I piatti sono in cucina, da portare a tavola." : "Il pranzo di Natale. In cucina non c'è niente da portare.", 6f);

        while (daServire > 0) { tavola.enabled = inMano; yield return null; }
        tavola.enabled = false;

        // il primo assaggio è per la mamma
        NataleModelli.Cosa(root, suo + Vector3.up * .03f, Vector3.one * .05f, new Color(.7f, .45f, .2f));
        yield return ScenaViva.Di(giulia, "Giulia", "Il primo pezzo è per la mamma.", 3.5f);
        while (!Cose.Seduto) yield return null;
        if (giulia) giulia.Guarda(Camera.main.transform.position);
        if (tipo == Portata.Confezionata)
        {
            yield return ScenaViva.Di(giulia, "Giulia", "Papà, è bellissimo! Come in televisione!", 3.5f);
            yield return ScenaViva.Di(giulia, "Giulia", "Posso prenderne ancora?", 3.5f);
        }
        else if (tipo == Portata.Povera)
        {
            yield return ScenaViva.Di(giulia, "Giulia", "Tutto qui? È Natale.", 3.5f);
            yield return ScenaViva.Di(null, "", "Spinge il piatto. Non ti guarda.", 3.5f);
        }
        else
        {
            yield return ScenaViva.Di(giulia, "Giulia", "L'hai fatto tu? Dal quaderno della mamma?", 3.5f);
            yield return ScenaViva.Di(giulia, "Giulia", "Sa di quello di mamma.", 3.5f);
        }
        while (bocconi < mangia.Length) yield return null;
        yield return new WaitForSeconds(1);
        Natale.Mangia(s);
        InCorso = false; Mangiato = true;
        yield return ScenaViva.Di(giulia, "Giulia", "Andiamo a fare due passi? Nevica.", 4);

        // ti alzi, ti dà la mano, e si esce dalla porta di casa
        while (Cose.Seduto) yield return null;
        PerMano.Prendi();
        while (!ScenaViva.Dentro(Luogo.Fuori) || Door.Occupata)
        {
            if (!PerMano.Tenuta && !ScenaViva.Dentro(Luogo.Casa)) PerMano.Prendi(); // non esce senza di lei
            yield return null;
        }
        var finale = forzato ?? Natale.Decidi(s);
        yield return Regia.Sfuma(Color.black, 1f);
        PerMano.Lascia();
        UnityEngine.Object.Destroy(root.gameObject);
        yield return PasseggiataScena.Passeggia(finale, ricomincia);
    }
}
