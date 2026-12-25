using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>Il macello (primo della lista), il 26 dicembre, il titolo e il riepilogo.</summary>
public static class FinaleScena
{
    public static void Avvia(Action ricomincia)
    {
        var finale = Natale.Decidi(GameState.Current);
        Regia.Avvia(finale == Finale.PrimoDellaLista ? Macello(ricomincia) : Epilogo(finale, ricomincia));
    }

    internal static IEnumerator Epilogo(Finale finale, Action ricomincia)
    {
        var s = GameState.Current;
        Regia.Inizia("epilogo");
        Regia.Velo(Color.black);
        AudioListener.volume = 1;
        if (finale == Finale.Passeggiata) // quello che gli dicono, prima del telegiornale (la prima frase è nel testo finale)
        {
            yield return Regia.Dici(null, "", Natale.SettaDopo[1], 6);
            yield return Regia.Dici(null, "", Natale.SettaDopo[2], 6);
        }
        yield return Telegiornale(finale);

        if (finale == Finale.Passeggiata && WorldAnchors.HomeSpawn)
        {
            // due posti vuoti a tavola, due foto sul mobile
            var root = new GameObject("Il giorno dopo").transform;
            Tavola.Apparecchia(root);
            NataleModelli.Metti(NataleModelli.Panettone, root, Tavola.Centro + Vector3.up * Tavola.Piano, new Vector3(.18f, .16f, .18f), new Color(.75f, .5f, .2f));
            var foto = (NataleInPaese.FotoGiulia + NataleInPaese.FotoAnna) / 2 + Vector3.up * .12f;
            AudioListener.volume = 0;
            Regia.Occhi(Tavola.Padre + Vector3.up * 1.35f, Tavola.Centro + Vector3.up * Tavola.Piano);
            yield return Regia.Sfuma(Color.clear, 2f);
            yield return Regia.Aspetta(4);
            yield return Regia.Sfuma(Color.black, 1.5f);
            Regia.Occhi(foto + new Vector3(0, .3f, 1.1f), foto);
            yield return Regia.Sfuma(Color.clear, 1.5f);
            yield return Regia.Aspetta(6);
            yield return Regia.Sfuma(Color.black, 3f);
            UnityEngine.Object.Destroy(root.gameObject);
        }
        yield return Titolo(finale, ricomincia);
    }

    static IEnumerator Telegiornale(Finale finale)
    {
        yield return Regia.Scegli("Telegiornale, " + Natale.DataScritta(Natale.GiornoEpilogo), string.Join("\n\n", Natale.TgEpilogo(finale)),
            new[] { "Spegni" }, null, UIKit.Page.News);
    }

    static IEnumerator Titolo(Finale finale, Action ricomincia)
    {
        var s = GameState.Current;
        Regia.Velo(Color.black);
        AudioListener.volume = 0;
        yield return new WaitForSecondsRealtime(2);
        if (finale == Finale.Passeggiata || finale == Finale.PrimoDellaLista) MusicaGioco.Finale(false);
        Regia.Titolo("YOU ARE WHAT YOU EAT");
        yield return new WaitForSecondsRealtime(5);
        Regia.Titolo("");
        AudioListener.volume = 1;
        var restano = s.Villagers.Where(v => !v.Taken).Select(v => v.Name).ToList();
        if (!s.Daughter.Taken && finale != Finale.Passeggiata) restano.Insert(0, "Giulia");
        var riuscite = Natale.Piatti(s).Where(p => p.Presente).Select(p => "• " + p.Nome).ToList();
        s.SetPhase(GamePhase.Ending);
        yield return Regia.Scegli(Endings.Title(finale), // niente racconto: l'ha appena visto
            "Chi c'è ancora: " + (restano.Count == 0 ? "Nessuno." : string.Join(", ", restano)) + "\n\nLe ricette di Anna riuscite: " + riuscite.Count + "\n" + string.Join("\n", riuscite),
            new[] { "Ricomincia" }, _ => Crediti.Apri(() => { Regia.Velo(Color.clear); Regia.Fine(); ricomincia(); }), UIKit.Page.Letter); // i crediti scorrono dopo, si saltano
    }

    // ---------------------------------------------------------------- il primo della lista

    internal static IEnumerator Macello(Action ricomincia)
    {
        var s = GameState.Current;
        Regia.Inizia("macello");
        Regia.Velo(Color.black);
        var o = new Vector3(Regia.Casa.x + 1500, 0, 0);
        var dati = Interni.Leggi(NataleModelli.Macello, 6, 10, 3.2f);
        var root = new GameObject("Macello").transform;
        Suono.Continuo("scene/macello_cella", root);
        var freddo = new Color(.6f, .85f, .8f);
        Vector3 P(string nome, float px, float py, float pz) => o + (dati.daJson ? dati[nome].pos : new Vector3(px, py, pz));
        if (!WorldBuilder.Model(NataleModelli.Macello + "_interno", root, o))
        {
            Debug.Log("Natale: manca il modello macello_interno, stanza di ripiego.");
            WorldBuilder.Room(root, o.x, 0, o.x + dati.larghezza, dati.profondita, dati.altezza, o.x + dati.porta, new Color(.35f, .42f, .42f), new Color(.2f, .24f, .25f));
            NataleModelli.Cosa(root, P("banco", 4.6f, .45f, 4), new Vector3(.8f, .9f, 3), new Color(.55f, .62f, .62f));
            for (int i = 1; i <= 6; i++) NataleModelli.Cosa(root, P("gancio_" + i, 1.2f + (i % 2) * 3.4f, 2.6f, 1.5f + i), new Vector3(.04f, .5f, .04f), new Color(.6f, .65f, .7f));
        }
        WorldBuilder.Lamp(root, P("luce", 3, 2.8f, 5), freddo, 1.4f, 9);
        var lista = P("lista", 3, 1.5f, 9.9f);
        WorldBuilder.Lamp(root, lista + new Vector3(0, .8f, -1), freddo, .8f, 4);

        // la parete dei prossimi: l'ultima è Giulia
        var prossimi = s.Villagers.Where(v => !v.Taken && v != s.Daughter).Take(11).ToList();
        prossimi.Add(s.Daughter);
        Vector3 ultima = lista, prima = lista;
        for (int i = 0; i < prossimi.Count; i++)
        {
            string nome = "foto_" + (i + 1);
            ultima = dati.daJson ? dati[nome].pos + o : lista + new Vector3(-1.1f + .44f * (i % 6), .3f - .55f * (i / 6), -.03f);
            ultima.z -= .04f; // davanti al fondo della cornice
            if (i == 0) prima = ultima;
            Foto.Quadro(root, prossimi[i], ultima, dati.daJson ? dati[nome].yaw : 0, .5f);
            yield return null;
        }

        var sveglia = P("risveglio", 3, .5f, 2);
        var banco = P("banco", 4.6f, .9f, 4);
        Regia.Occhi(sveglia + Vector3.up * .4f, sveglia + new Vector3(.2f, 2.5f, .8f));
        AudioListener.volume = .4f;
        foreach (var a in new[] { .5f, 1f, .3f, .7f, .25f }) yield return Regia.Sfuma(new Color(.02f, .05f, .05f, a), 1.1f); // vista a fatica
        yield return Regia.Guarda(sveglia + new Vector3(.1f, .2f, 3), 4);
        Suono.Fai("scene/macello_gancio", sveglia + new Vector3(1.2f, 2.4f, 1.5f), 1, 8);
        yield return Regia.Cammina(sveglia + new Vector3(0, 1.3f, 1f), 3);
        Suono.Fai("scene/macello_gancio", sveglia + new Vector3(-1.2f, 2.4f, .5f), 1, 8);
        yield return Regia.Guarda(banco, 2.5f);
        yield return Regia.Premi("Leggi il cartellino");
        yield return Regia.Dici(null, "", $"Un cartellino, scritto ordinato: «{s.Protagonist.Name}. Fronte: pulita. Categoria: commestibile.»", 6);
        yield return Regia.Premi("Leggi il timbro sul registro");
        yield return Regia.Dici(null, "", "Il segno che avevate in fronte, ingrandito. Sotto, a mano: «NON commestibile. Lasciare.»", 6);
        yield return Regia.Dici(null, "", "Non ti chiamavano in cielo.", 3.5f);
        var centro = (prima + ultima) / 2; // la parete delle foto, non il punto del registro
        yield return Regia.Cammina(new Vector3(centro.x, sveglia.y + 1.6f, centro.z - 3.6f), 6);
        yield return Regia.Guarda(centro, 2);
        yield return Regia.Dici(null, "", "I PROSSIMI.", 3.5f);
        yield return Regia.Guarda(ultima, 2);
        yield return Regia.Cammina(new Vector3(ultima.x, sveglia.y + 1.6f, ultima.z - 1.5f), 3); // lei, da vicino
        yield return Regia.Guarda(ultima, 1);
        yield return Regia.Aspetta(2.5f);
        var botto = root.gameObject.AddComponent<AudioSource>();
        botto.clip = Suono.Una("scene/macello_colpo") ?? Musica.Botto(390); Suono.Instrada(botto, Canale.Effetti).ignoreListenerPause = true; botto.Play(); // un rumore alle spalle
        yield return Regia.Aspetta(.8f);
        Regia.Velo(Color.black);
        UnityEngine.Object.Destroy(root.gameObject);
        Regia.Velo(Color.black);
        yield return Telegiornale(Finale.PrimoDellaLista);
        yield return Titolo(Finale.PrimoDellaLista, ricomincia);
    }
}
