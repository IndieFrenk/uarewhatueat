using System;
using System.Collections;
using UnityEngine;

/// <summary>Dopo cena si sceglie con le mani: il cappotto di Giulia (Novena), giacca e chiavi (bar), il volantino (ex cinema).</summary>
public static class SeraScena
{
    public static void Scegli(Action aCasa, Action alBar) => Regia.Avvia(Scelta(aCasa, alBar));

    static IEnumerator Scelta(Action aCasa, Action alBar)
    {
        var s = GameState.Current;
        var casa = WorldAnchors.HomeSpawn;
        if (casa == null) { aCasa(); yield break; }
        yield return null; // il menu della cena si sta chiudendo
        Vector3 o = Regia.Casa;
        var root = new GameObject("Sera").transform;
        Sera? scelta = null;
        bool volantino = s.Day >= Fede.GiornoApertura;

        Spot(root, o + new Vector3(2.65f, 1.15f, .14f), new Vector3(.45f, .7f, .12f), new Color(.55f, .12f, .16f), "Prendi il cappotto di Giulia (Novena)", () => scelta = Sera.Novena);
        Spot(root, o + new Vector3(4.45f, 1.25f, .14f), new Vector3(.5f, .75f, .12f), new Color(.2f, .2f, .18f), "Prendi giacca e chiavi (bar)", () => scelta = Sera.Bar);
        Spot(root, o + new Vector3(3.55f, 1.0f, .14f), new Vector3(.3f, .3f, .12f), new Color(.85f, .75f, .55f), "Resta a casa con Giulia", () => scelta = Sera.Giulia);
        if (volantino)
            Spot(root, o + new Vector3(1.4f, 1.03f, .28f), new Vector3(.2f, .015f, .28f), new Color(.95f, .85f, .5f), "Prendi il volantino (ex cinema)", () => scelta = Sera.ExCinema);
        VillageSound.ChurchBell(o + new Vector3(3.5f, 6, 20));
        UIKit.Toast("La campana della Novena. Il cappotto di Giulia, la tua giacca" + (volantino ? ", quel volantino" : "") + ": una cosa sola.", 8f);

        while (scelta == null)
        {
            if ((WorldAnchors.Player.position - casa.position).sqrMagnitude > 100) { Door.Place(casa); UIKit.Toast("Prima decidi cosa fare stasera."); }
            yield return null;
        }
        UnityEngine.Object.Destroy(root.gameObject);
        Braccia.Fai(Gesto.Prendi);
        Natale.ScegliSera(s, scelta.Value);
        if (scelta == Sera.Giulia) GiornataGiulia.Scegli(aCasa);
        else if (scelta == Sera.Novena) NovenaScena.Avvia(aCasa);
        else if (scelta == Sera.Bar) alBar();
        else yield return ExCinema(aCasa);
    }

    static IEnumerator ExCinema(Action fine)
    {
        if (!BottegheScena.DaScena(Botteghe.Setta, out var o, out var dati, out var comparsa, out _, out _)) { fine(); yield break; }
        TimeManager.SetClock(21f);
        Door.Place(comparsa);
        UIKit.Toast("L'ex cinema. Giulia è a casa da sola. [N] torni a dormire.", 8f);
        yield return null;
        var s = GameState.Current;
        UIKit.Choices("L'ex cinema", Natale.ExCinema(s.Day), new[] { "Bevi e mangia con loro", "Ascolta soltanto" }, i =>
        {
            if (i != 0) return;
            s.Protagonist.EatenToday.Add(FoodKind.Alcohol); s.Protagonist.EatenToday.Add(FoodKind.Industrial);
            Braccia.Fai(Gesto.Prendi);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
        while (UIKit.MenuOpen || !Input.GetKeyDown(KeyCode.N) && Mathf.Abs(WorldAnchors.Player.position.x - o.x - dati.larghezza / 2) < dati.larghezza)
            yield return null;
        fine();
    }

    static void Spot(Transform root, Vector3 pos, Vector3 size, Color colore, string testo, Action uso)
    {
        NataleModelli.Cosa(root, pos, size, colore);
        var t = WorldBuilder.Group(testo, root);
        t.position = pos;
        CounterSpot.Add(t, Vector3.zero, size + Vector3.one * .1f, () => testo, uso);
    }
}
