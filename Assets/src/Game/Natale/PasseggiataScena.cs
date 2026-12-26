using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>La passeggiata dopo pranzo: uguale per tutti fino all'ultimo. Giulia non si vede mai mentre le succede qualcosa.</summary>
public static partial class PasseggiataScena
{
    static Vector3 Lungo(List<Vector3> via, float m)
    {
        for (int i = 1; ; i++)
        {
            float l = Vector3.Distance(via[i - 1], via[i]);
            if (m <= l || i == via.Count - 1)
            {
                var p = Vector3.LerpUnclamped(via[i - 1], via[i], l > 0 ? m / l : 0);
                p.y = VillageDay.Ground(p.x, p.z, Canolo.GroundAt(p.x, p.z));
                return p;
            }
            m -= l;
        }
    }

    static void Impronta(Transform root, Vector3 p, Vector3 avanti, bool piccola, float lato)
    {
        var pos = p + Vector3.Cross(Vector3.up, avanti) * lato;
        if (Physics.Raycast(pos + Vector3.up, Vector3.down, out var h, 2, ~0, QueryTriggerInteraction.Ignore)) pos.y = h.point.y;
        pos.y += .035f; // sopra il manto
        float yaw = Quaternion.LookRotation(avanti).eulerAngles.y;
        var m = NataleModelli.Prova($"impronta_{(piccola ? "bambina" : "adulto")}_{(lato % 1 > 0 ? "dx" : "sx")}", root, pos, yaw);
        if (!m)
        {
            m = NataleModelli.Cosa(root, pos, piccola ? new Vector3(.08f, .008f, .16f) : new Vector3(.12f, .008f, .27f), Color.white);
            m.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
        var ombra = WorldBuilder.Mat(new Color(.3f, .36f, .5f)); // l'ombra dentro la neve: si devono leggere
        foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = ombra;
    }

    internal static IEnumerator Passeggia(Finale finale, Action ricomincia)
    {
        var s = GameState.Current;
        Regia.Inizia("passeggiata");
        Regia.Velo(Color.black);
        TimeManager.SetClock(15.5f);
        var root = new GameObject("Passeggiata di Natale").transform;
        var via = new List<Vector3>(Percorso);
        Vector3 Dir(float m) { var d = Lungo(via, m + .5f) - Lungo(via, m); d.y = 0; return d.sqrMagnitude > 0 ? d.normalized : Vector3.forward; }
        VillageDay.Deserto = true;
        // nessuno in giro: i paesani spariscono finché dura la passeggiata
        var nascosti = new List<Renderer>();
        foreach (var f in UnityEngine.Object.FindObjectsByType<VillageFigure>(FindObjectsInactive.Include, FindObjectsSortMode.None)) // anche chi è in casa e uscirebbe a metà scena
            foreach (var r in f.GetComponentsInChildren<Renderer>(true)) if (r.enabled) { r.enabled = false; nascosti.Add(r); }
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) // le zolle dell'orto finiscono in mezzo alla strada
            if (r.enabled && r.name == "Zolla") { r.enabled = false; nascosti.Add(r); }
        var giulia = Regia.Figura(root, s.Daughter, Lungo(via, 0), 0);
        foreach (var c in giulia.GetComponentsInChildren<Collider>()) c.enabled = false; // niente [E] in scena
        PrologoMusica.SuonaTemaLento(root);
        float metri = 0, passo = 0;

        void Passo()
        {
            var a = Dir(metri); var p = Lungo(via, metri);
            var lato = Vector3.Cross(Vector3.up, a);
            giulia.transform.SetPositionAndRotation(p - lato * .4f + a * 1.1f, Quaternion.LookRotation(a)); // mezzo passo avanti: la vedi
            Regia.Occhi(p + lato * .15f + Vector3.up * 1.62f, Lungo(via, metri + 8) + Vector3.up * 1.6f);
            if (metri - passo > .45f) { passo = metri; Suono.Fai("scene/passi_neve_giulia", giulia.transform.position, 1, 6); float zampa = (int)(metri / .45f) % 2 == 0 ? .09f : -.09f; Impronta(root, p, a, false, .15f + zampa); Impronta(root, p, a, true, -.45f + zampa); }
        }

        NataleInPaese.Tormenta = 1.5f;
        AudioListener.volume = .5f;
        Passo();
        Regia.Mano(giulia);
        yield return Regia.Sfuma(Color.clear, 2f);
        Regia.Didascalia($"Neve. Nessuno in giro.  [{Tasti.Nome(Azione.Avanti)}] cammina");
        while (metri < 30 && !Regia.Salta)
        {
            if (Prologo.Auto || Tasti.Tenuto(Azione.Avanti)) { metri += Time.deltaTime * 1.1f; Passo(); Regia.Didascalia(""); }
            yield return Regia.Aspetta(0);
        }
        metri = 30; Passo();
        Regia.Didascalia("");

        // si stacca e corre avanti
        Regia.Mano(giulia, false);
        giulia.Parla("Guarda, papà!");
        metri += 1.1f; // parte da dove stava
        var avanti = Dir(metri);
        float zampe = metri;
        for (float t = 0; t < 4 && !Regia.Salta; t += Time.deltaTime)
        {
            float corsa = metri + t * 2.8f;
            var p = Lungo(via, corsa);
            giulia.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Dir(corsa)));
            if (corsa - zampe > .5f) { zampe = corsa; Impronta(root, p, Dir(corsa), true, (int)(corsa * 2) % 2 == 0 ? .08f : -.08f); }
            var occhiQui = Camera.main.transform.position;
            Regia.Occhi(occhiQui, Vector3.Lerp(Lungo(via, metri + 8) + Vector3.up * 1.6f, p + Vector3.up * .7f, t)); // la segui con gli occhi
            yield return null;
        }
        var lei = Lungo(via, metri + 11.2f);
        giulia.transform.position = lei;

        // la luce sopra la valle
        var alto = lei + avanti * 25 + Vector3.up * 18;
        var luce = new GameObject("La luce").AddComponent<Light>();
        luce.transform.SetParent(root);
        luce.transform.position = alto;
        luce.range = 70; luce.color = new Color(.85f, .9f, 1f); luce.intensity = 0;
        var disco = NataleModelli.Cosa(root, alto, Vector3.one * 2.5f, Color.white, true, PrimitiveType.Sphere);
        yield return Regia.Guarda(alto, 3f);
        for (float t = 0; t < 2 && !Regia.Salta; t += Time.deltaTime) { luce.intensity = 40 * t; yield return null; }

        if (finale == Finale.Passeggiata) yield return Persa(root, giulia, lei, avanti, luce, disco);
        else yield return Salvi(giulia, Lungo(via, metri + 2.5f) - Vector3.Cross(Vector3.up, avanti) * .45f, avanti, luce, disco, finale == Finale.Tavola);

        yield return Regia.Sfuma(Color.black, 2.5f);
        VillageDay.Deserto = false;
        UnityEngine.Object.Destroy(root.gameObject); foreach (var r in nascosti) if (r) r.enabled = true;
        Braccia.Reggi(0, null, Vector3.zero);
        NataleInPaese.Tormenta = 1;
        if (finale == Finale.TavolaLunga) yield return Bussano();
        yield return FinaleScena.Epilogo(finale, ricomincia);
    }

    static IEnumerator Persa(Transform root, VillageFigure giulia, Vector3 lei, Vector3 avanti, Light luce, GameObject disco)
    {
        var s = GameState.Current;
        var occhi = Camera.main.transform.position;
        yield return Regia.Guarda(lei + Vector3.up, 1.5f);
        NataleInPaese.Tormenta = 8;
        var bianco = new Color(.9f, .92f, .95f, 1);
        float volume = AudioListener.volume;
        // la neve la nasconde: sparisce solo quando è tutto bianco
        for (float t = 0; t < 5 && !Regia.Salta; t += Time.deltaTime)
        {
            Regia.Velo(new Color(bianco.r, bianco.g, bianco.b, t / 4));
            AudioListener.volume = volume * (1 - t / 5);
            yield return null;
        }
        Regia.Velo(bianco);
        giulia.gameObject.SetActive(false);
        luce.enabled = false; disco.SetActive(false);
        AudioListener.volume = 0;
        yield return Regia.Aspetta(2);
        NataleInPaese.Tormenta = 1;
        yield return Regia.Sfuma(new Color(bianco.r, bianco.g, bianco.b, 0), 4f);
        yield return Regia.Guarda(lei - avanti * 1.2f, 2.5f);
        Regia.Didascalia("Le sue impronte si fermano.");
        yield return Regia.Aspetta(4);
        Regia.Didascalia("");

        AudioListener.volume = .6f;
        var setta = new List<VillageFigure>();
        foreach (var v in s.Villagers)
        {
            if (v.Taken || v.Tendenza <= 0 || setta.Count >= 3) continue;
            var p = lei - avanti * (2.5f + setta.Count % 2) + Vector3.Cross(Vector3.up, avanti) * (setta.Count - 1) * 1.1f;
            setta.Add(Regia.Figura(root, v, p, Quaternion.LookRotation(Vector3.ProjectOnPlane(occhi - p, Vector3.up)).eulerAngles.y));
        }
        var chi = setta.Count > 0 ? setta[0] : null;
        if (chi) yield return Regia.Guarda(chi.Testa.position, 2f);
        yield return Regia.Dici(chi, chi ? chi.Persona.Name : "Una voce", "Sorridi. È in paradiso.", 4);
        yield return Regia.Dici(setta.Count > 1 ? setta[1] : chi, "Le Fronti Pulite", "Beata lei, proprio a Natale.", 4);
    }

    static IEnumerator Salvi(VillageFigure giulia, Vector3 accanto, Vector3 avanti, Light luce, GameObject disco, bool bacio)
    {
        // la luce si ferma su di voi e passa oltre
        var sopra = Camera.main.transform.position + Vector3.up * 14 + avanti * 3;
        var da = luce.transform.position;
        for (float t = 0; t < 3 && !Regia.Salta; t += Time.deltaTime) { disco.transform.position = luce.transform.position = Vector3.Lerp(da, sopra, t / 3); yield return null; }
        yield return Regia.Aspetta(2.5f);
        for (float t = 0; t < 3 && !Regia.Salta; t += Time.deltaTime)
        {
            disco.transform.position = luce.transform.position = sopra - avanti * (t * 25) + Vector3.up * (t * 8);
            luce.intensity = 80 * (1 - t / 3);
            yield return null;
        }
        luce.enabled = false; disco.SetActive(false);
        yield return Regia.Guarda(giulia.transform.position + Vector3.up, 1f);
        for (float t = 0; t < 2 && !Regia.Salta; t += Time.deltaTime) { giulia.transform.position = Vector3.MoveTowards(giulia.transform.position, accanto, Time.deltaTime * 4); yield return null; }
        giulia.transform.position = accanto;
        var verso = Camera.main.transform.position - accanto; verso.y = 0;
        giulia.transform.rotation = Quaternion.LookRotation(verso); // ti guarda
        Regia.Mano(giulia);
        yield return Regia.Guarda(giulia.Testa.position, 1f);
        MusicaGioco.Finale(true);
        yield return Regia.Dici(giulia, "Giulia", "Dammi la mano, papà, sei gelato.");
        if (bacio) yield return Bacio(giulia);
        yield return Regia.Guarda(Camera.main.transform.position + Vector3.Cross(Vector3.up, avanti) * 10 + Vector3.up, 2.5f);
        yield return Regia.Dici(null, "", "Le finestre del paese sono buie. Quasi tutte.", 5);
    }

    // il bacio in fronte, come faceva Anna: nessuna parola
    static IEnumerator Bacio(VillageFigure giulia)
    {
        var fronte = giulia.Testa.position + Vector3.up * .13f;
        var da = Camera.main.transform.position;
        var vicino = fronte + (da - fronte).normalized * .22f;
        yield return Regia.Guarda(fronte, 1f);
        for (float t = 0; t < 1.6f && !Regia.Salta; t += Time.deltaTime) { Regia.Occhi(Vector3.Lerp(da, vicino, Mathf.SmoothStep(0, 1, t / 1.6f)), fronte); yield return null; }
        Suono.Fai("scene/bacio");
        yield return Regia.Aspetta(1.5f);
        for (float t = 0; t < 1.4f && !Regia.Salta; t += Time.deltaTime) { Regia.Occhi(Vector3.Lerp(vicino, da, Mathf.SmoothStep(0, 1, t / 1.4f)), fronte); yield return null; }
        Regia.Occhi(da, fronte);
    }

    // il finale della tavola lunga: bussano, ognuno entra con la sua sedia; il posto di Anna resta il suo
    static IEnumerator Bussano()
    {
        var s = GameState.Current;
        Door.Place(WorldAnchors.HomeSpawn);
        var root = new GameObject("Tavola lunga").transform;
        Tavola.Apparecchia(root);
        var giulia = Regia.Figura(root, s.Daughter, Tavola.Giulia, 180, true);
        Vector3 occhi = Tavola.Padre + Vector3.up * 1.35f, porta = Regia.Casa + new Vector3(3.5f, 1.3f, .1f);
        Regia.Occhi(occhi, Tavola.Centro + Vector3.up * Tavola.Piano);
        AudioListener.volume = 1;
        yield return Regia.Sfuma(Color.clear, 1.5f);
        var toc = root.gameObject.AddComponent<AudioSource>();
        toc.clip = Suono.Una("porte/bussano") ?? Musica.Botto(700, 3); Suono.Instrada(toc, Canale.Effetti).ignoreListenerPause = true; toc.Play();
        yield return Regia.Dici(giulia, "Giulia", "Papà, bussano.");
        yield return Regia.Guarda(porta, 1f);
        VillageSound.ChurchBell(porta + Vector3.forward * 30);
        var asse = NataleModelli.Metti(NataleModelli.Asse, root, Tavola.Centro + new Vector3(1.55f, 0, 0), new Vector3(1.3f, .05f, .9f), new Color(.85f, .8f, .72f));
        var capotavola = Sedia.Vicina(Tavola.Centro + new Vector3(1.1f, 0, 0));
        if (capotavola) capotavola.Sostituta = asse; // l'asse allunga il tavolo da quella parte
        int n = 0;
        foreach (var v in s.Villagers)
        {
            if (v.Taken || n >= 6) continue;
            var posto = NataleModelli.Posto("sedia_extra_" + (n + 1), new Vector3(5.45f + .5f * (n / 2), 0, n % 2 == 0 ? 3.95f : 2.45f));
            float yaw = n % 2 == 0 ? 180 : 0;
            NataleModelli.Metti(NataleModelli.Sedia + (n + 1), root, posto, new Vector3(.4f, .45f, .4f), Color.HSVToRGB(.05f + .02f * n, .6f, .35f), yaw);
            Regia.Figura(root, v, posto, yaw, true);
            n++;
            yield return Regia.Aspetta(1.2f);
        }
        yield return Regia.Guarda(Tavola.Centro + new Vector3(.8f, 1f, 0), 2f);
        yield return Regia.Dici(null, "", "La tavola si allunga. Il posto di Anna resta il suo.", 6);
        yield return Regia.Sfuma(Color.black, 2.5f);
        UnityEngine.Object.Destroy(root.gameObject);
    }
}
