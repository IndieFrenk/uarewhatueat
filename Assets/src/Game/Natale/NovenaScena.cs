using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>La Novena con Giulia: un minuto o poco più in chiesa. L'ultima è la messa di mezzanotte.</summary>
public static class NovenaScena
{

    public static void Avvia(Action fine, bool tardi = false) => Regia.Avvia(Novena(fine, tardi));

    static IEnumerator Novena(Action fine, bool tardi)
    {
        yield return null;
        while (Door.Occupata) yield return null; // si è appena entrati
        var s = GameState.Current;
        if (!BottegheScena.DaScena(Botteghe.Chiesa, out var o, out var dati, out _, out var vivi, out _)) { fine(); yield break; }
        int giorno = Mathf.Clamp(s.Day, 1, 9);
        bool mezzanotte = giorno == Natale.UltimoGiorno - 1;
        Regia.Inizia("novena");
        var chi = WorldAnchors.Player;
        Vector3 dovEra = chi ? chi.position : Vector3.zero;
        var comEra = chi ? chi.rotation : Quaternion.identity;
        Regia.Velo(Color.black);
        if (vivi) vivi.gameObject.SetActive(false);
        var root = new GameObject("Novena").transform;
        Vector3 P(string n) => o + dati[n].pos;

        var musica = root.gameObject.AddComponent<AudioSource>();
        musica.volume = .7f;
        Regia.Avvia(Musica.Suona(musica));
        var presepePos = new Vector3(P("ambone").x - .4f, o.y + .12f, P("ambone").z + 1.2f);
        NataleModelli.Metti(NataleModelli.PresepeChiesa, root, presepePos, new Vector3(.9f, .5f, .5f), new Color(.5f, .35f, .2f), 180);
        for (int i = 1; i <= 15; i++)
            NataleModelli.Cosa(root, P("candela_" + i) + Vector3.up * .08f, new Vector3(.02f, .04f, .02f), new Color(1f, .75f, .3f), true);

        var don = s.Find("parroco") is Villager v && !v.Taken ? Regia.Figura(root, v, P("altare") + new Vector3(0, 0, -.9f), 180) : null;
        var posti = new List<string>();
        for (int r = 1; r <= 6; r++) for (int k = 4; k <= 6; k++) { posti.Add($"panca_{r}_{k}"); if (r > 1) posti.Add($"panca_{r}_{7 - k}"); }
        var presenti = Natale.AllaNovena(s, s.Day).Where(id => id != "parroco").Select(s.Find).Where(x => x != null).ToList();
        for (int i = 0; i < presenti.Count && i < posti.Count; i++)
            Regia.Figura(root, presenti[i], P(posti[i]), dati[posti[i]].yaw, true, Gesture.Prega);

        // per mano lungo la navata
        Vector3 inizio = o + dati.comparsa.pos, posto = P("panca_1_3"), corsia = new Vector3(o.x + dati.larghezza / 2, o.y, posto.z);
        var giulia = Regia.Figura(root, s.Daughter, inizio + new Vector3(-.5f, 0, .15f), 0);
        Regia.Occhi(inizio + Vector3.up * 1.6f, corsia + Vector3.up * 1.6f);
        Regia.Mano(giulia);
        Regia.Didascalia(Natale.DataScritta(s.Day) + (mezzanotte ? ". La messa di mezzanotte." : ". La Novena."));
        yield return Regia.Sfuma(Color.clear, 1.5f);
        if (mezzanotte) VillageSound.ChurchBell(P("altare") + Vector3.up * 6);
        if (tardi) UIKit.Toast("La messa è già cominciata. Qualcuno si volta mentre entrate.", 5f);
        yield return Regia.Cammina(corsia + Vector3.up * 1.6f, tardi ? 4f : 7f, giulia.transform);
        Regia.Didascalia("");

        // seduti accanto
        yield return Regia.Sfuma(Color.black, .5f);
        Regia.Mano(giulia, false);
        giulia.transform.SetPositionAndRotation(P("panca_1_2"), Quaternion.identity);
        giulia.Seated = true;
        Vector3 occhi = posto + Vector3.up * 1.15f, altare = P("altare") + Vector3.up * 1.3f;
        Regia.Occhi(occhi, altare);
        yield return Regia.Sfuma(Color.clear, .8f);

        yield return Regia.Dici(don, "Don Mario", Natale.Predica(giorno).Trim('«', '»'), 9);
        yield return Regia.Aspetta(4);
        if (!Regia.Salta)
        {
            int gesto = 0;
            yield return Regia.Scegli("Accanto a te", "Giulia dondola i piedi.", new[] { "Accendete una candela", "Indicale il presepe", "Guardala" }, i => gesto = i);
            if (gesto == 0)
            {
                var candela = occhi + new Vector3(0, -.35f, .55f);
                NataleModelli.Cosa(root, candela, new Vector3(.03f, .1f, .03f), new Color(.92f, .88f, .76f));
                yield return Regia.Guarda(candela, .8f);
                Braccia.Fai(Gesto.Posa, candela + Vector3.up * .08f);
                NataleModelli.Cosa(root, candela + Vector3.up * .13f, new Vector3(.02f, .045f, .02f), new Color(1f, .75f, .3f), true);
                yield return Regia.Dici(giulia, "Giulia", "La tengo io. Non si spegne.");
            }
            else if (gesto == 1)
            {
                yield return Regia.Guarda(presepePos + Vector3.up * .3f, 1.2f);
                Braccia.Fai(Gesto.Tocca, presepePos);
                yield return Regia.Dici(giulia, "Giulia", "Il bambinello non c'è ancora. Arriva alla fine.");
            }
            else
            {
                giulia.Guarda(occhi);
                yield return Regia.Guarda(giulia.Testa.position, .8f);
                yield return Regia.Dici(null, "", "Si accorge che la guardi e ti fa la linguaccia.");
            }
            yield return Regia.Guarda(altare, 1f);
        }
        yield return Regia.Aspetta(mezzanotte ? 12 : 8);
        if (mezzanotte) VillageSound.ChurchBell(P("altare") + Vector3.up * 6);
        yield return Regia.Aspetta(3);

        yield return Regia.Sfuma(Color.black, 1.5f);
        UnityEngine.Object.Destroy(root.gameObject);
        if (vivi) vivi.gameObject.SetActive(true);
        if (chi) { chi.SetPositionAndRotation(dovEra, comEra); Physics.SyncTransforms(); } // resta dove era arrivato
        float ora = GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f;
        TimeManager.SetClock(Mathf.Min(Giornata.FineOrologio, Mathf.Max(ora, GameFlow.Campana) + 1f));
        Regia.Velo(Color.clear);
        Regia.Fine();
        fine();
    }
}
