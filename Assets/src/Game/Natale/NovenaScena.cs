using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// La Novena con Giulia, vissuta: si cammina, ci si siede dove c'è posto, si accendono candele, si parla sottovoce, si esce quando si vuole.
/// Va avanti con l'orologio del gioco. La frase di Don Mario arriva quando ti siedi, o a metà funzione. L'ultima è la messa di mezzanotte.
/// </summary>
public static class NovenaScena
{
    /// <summary>La funzione è in corso (anche se sei uscito un momento).</summary>
    public static bool InCorso { get; private set; }
    const float OraMezzanotte = 22.5f;
    static bool pace, finita;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => InCorso = pace = finita = false;

    public static void Avvia(bool tardi = false)
    {
        if (InCorso || !BottegheScena.DaScena(Botteghe.Chiesa, out _, out _, out _, out _, out _)) return;
        InCorso = true;
        BottegheScena.Aggiorna(); // via i fedeli di sempre: stasera ci sono quelli della Novena
        Regia.Avvia(Novena(tardi));
    }

    static IEnumerator Novena(bool tardi)
    {
        var s = GameState.Current;
        BottegheScena.DaScena(Botteghe.Chiesa, out var o, out var dati, out _, out _, out _);
        int giorno = Mathf.Clamp(s.Day, 1, 9), sera = s.Day;
        bool mezzanotte = giorno == Natale.UltimoGiorno - 1;
        pace = finita = false;
        Regia.Velo(Color.black);
        var root = new GameObject("Novena").transform;
        Vector3 P(string n) => o + dati[n].pos;

        var musica = root.gameObject.AddComponent<AudioSource>();
        musica.volume = .8f;
        musica.spatialBlend = .6f; musica.rolloffMode = AudioRolloffMode.Linear; musica.minDistance = 6; musica.maxDistance = 40; // fuori non si sente
        root.position = P("altare");
        Suono.Instrada(musica, Canale.Musica).ignoreListenerPause = true;
        var zampogna = Suono.Una("musica/novena");
        if (zampogna) { musica.clip = zampogna; musica.loop = true; musica.Play(); }
        else Regia.Avvia(Musica.Suona(musica));

        // accesa a festa: altare e navata
        WorldBuilder.Lamp(root, P("altare") + new Vector3(0, 2.6f, -1.6f), new Color(1f, .82f, .55f), 1.6f, 9);
        WorldBuilder.Lamp(root, new Vector3(P("altare").x, o.y + 3.4f, P("panca_3_3").z), new Color(1f, .82f, .55f), 1.3f, 10);

        var figlia = UnityEngine.Object.FindAnyObjectByType<Daughter>();
        var giulia = figlia ? figlia.GetComponent<VillageFigure>() : null;

        var presepe = new Vector3(P("ambone").x - .4f, o.y + .12f, P("ambone").z + 1.2f);
        NataleModelli.Metti(NataleModelli.PresepeChiesa, root, presepe, new Vector3(.9f, .5f, .5f), new Color(.5f, .35f, .2f), 180);
        CounterSpot.Add(Punto(root, "Il presepe", presepe), new Vector3(0, .3f, 0), new Vector3(1.1f, .7f, .8f), () => "Guarda il presepe", () =>
        {
            if (giulia && PerMano.Tenuta) giulia.Parla(mezzanotte ? "Stanotte arriva, vero?" : "Il bambinello non c'è ancora. Arriva alla fine.");
            else UIKit.Toast("Sughero, muschio, la farina per la neve. La mangiatoia è vuota.");
        });

        VillageFigure don = null;
        if (s.Find("parroco") is Villager v && !v.Taken)
        {
            don = Regia.Figura(root, v, P("altare"), 180, false, Gesture.Prega);
            Voce(don, () => finita ? "Saluta Don Mario" : null, () => don.Parla(Natale.Congedo(giorno), Regia.Sala));
        }

        var posti = new List<string>();
        for (int r = 1; r <= 6; r++) for (int k = 4; k <= 6; k++) { posti.Add($"panca_{r}_{k}"); if (r > 1) posti.Add($"panca_{r}_{7 - k}"); }
        var fedeli = new List<VillageFigure>();
        foreach (var id in Natale.AllaNovena(s, s.Day))
        {
            if (id == "parroco" || fedeli.Count >= posti.Count || !(s.Find(id) is Villager w)) continue;
            string posto = posti[fedeli.Count];
            var f = Regia.Figura(root, w, P(posto), dati[posto].yaw, true, Gesture.Prega);
            fedeli.Add(f);
            Voce(f, () => pace && !s.Clues.Contains($"pace:{sera}:{w.Id}") ? "Dai la mano a " + w.Name : (finita ? "Saluta " : "Sussurra a ") + w.Name, () =>
            {
                if (pace && Natale.Pace(s, w.Id)) { Braccia.Fai(Gesto.Saluta, f.transform.position + Vector3.up * .6f); f.Parla("La pace sia con te."); }
                else f.Parla(finita ? "Buonanotte a tutti e due." : Sussurro(w, sera));
            });
        }

        if (mezzanotte && Ora() < OraMezzanotte) TimeManager.SetClock(OraMezzanotte); // si aspetta in chiesa, e finisce a mezzanotte
        // l'orologio porta avanti la funzione: chi arriva tardi ne ha già persa un pezzo
        float inizio = Ora() - (tardi ? .4f : 0), durata = Giornata.DurataMessa(inizio, mezzanotte);
        float Avanti() => (Ora() - inizio) / durata;
        var ritornelli = new Queue<float>(new[] { .06f, .36f }.Where(x => x > Avanti()));
        bool letta = false, detta = false, cantato = false;
        AudioSource canto = null, coro = null;
        float pieno = 0;
        float seduto = 0;
        int candele = s.Botteghe.Candele.Count;

        yield return Regia.Sfuma(Color.clear, 1f);
        if (mezzanotte) VillageSound.ChurchBell(P("altare") + Vector3.up * 6);
        UIKit.Toast(tardi ? "La messa è già cominciata. Qualcuno si volta mentre entrate."
            : (mezzanotte ? "La messa di mezzanotte." : "La Novena.") + " Ci si può sedere dove c'è posto.", 6f);

        while (root && s == GameState.Current && s.Day == sera && Giornata.Serale(s.Phase))
        {
            yield return null;
            bool dentro = ScenaViva.Dentro(Luogo.Chiesa);
            if (!dentro) { if (finita || Avanti() >= 1) break; continue; } // uscito: di là continua
            if (UIKit.MenuOpen || Door.Occupata) continue;
            seduto = Cose.Seduto ? seduto + Time.deltaTime : 0;
            float a = Avanti();

            // mentre si canta la zampogna tace, poi riprende piano; a mezzanotte il coro si riempie strada facendo
            bool canta = canto && canto.isPlaying;
            musica.volume = Mathf.MoveTowards(musica.volume, canta ? 0 : cantato ? .5f : .8f, Time.deltaTime * .4f);
            if (coro) coro.volume = Mathf.MoveTowards(coro.volume, pieno, Time.deltaTime * .06f);

            if (s.Botteghe.Candele.Count > candele)
            {
                candele = int.MaxValue; // lo dice una volta
                if (giulia && PerMano.Tenuta) yield return ScenaViva.Di(giulia, "Giulia", "Questa è per la mamma.", 3.5f);
            }
            else if (!letta && (a >= .16f || Giornata.OraDellaFrase(a, seduto > 2)))
            {
                letta = true;
                var (libro, testo) = Natale.Lettura(giorno);
                yield return ScenaViva.Di(don, "Don Mario", libro + ". " + testo, 9);
            }
            else if (!detta && Giornata.OraDellaFrase(a, seduto > 2))
            {
                detta = true;
                yield return ScenaViva.Di(don, "Don Mario", Natale.Predica(giorno).Trim('«', '»'), 9);
            }
            else if (ritornelli.Count > 0 && a >= ritornelli.Peek())
            {
                ritornelli.Dequeue();
                yield return ScenaViva.Di(don, "Don Mario", "Regem venturum Dominum.", 3);
                // risponde chi c'è: quando non c'è più nessuno, risponde solo lei
                foreach (var f in fedeli) f.Parla("Venite, adoremus.");
                if (fedeli.Count > 0) Suono.Fai("chiesa/risposta_fedeli", fedeli.Count > 4 ? 0 : fedeli.Count > 1 ? 1 : 2, P("altare") + Vector3.up, 1, 20);
                if (fedeli.Count > 0) yield return ScenaViva.Di(fedeli.OrderBy(f => (f.transform.position - WorldAnchors.Player.position).sqrMagnitude).First(), "Le panche", "Venite, adoremus.", 3);
                else if (giulia && PerMano.Tenuta) yield return ScenaViva.Di(giulia, "Giulia", "Venite, adoremus.", 3);
            }
            else if (detta && !cantato && a >= (mezzanotte ? .55f : .6f))
            {
                cantato = true;
                int voci = fedeli.Count + (giulia && PerMano.Tenuta ? 1 : 0);
                if (mezzanotte)
                {
                    canto = Canta(root, "musica/mezzanotte_base", .9f);
                    coro = Canta(root, "musica/mezzanotte_pieno", 0);
                    pieno = Mathf.Clamp01(fedeli.Count / 9f); // chi hai tenuto qui, si sente
                }
                else if (voci > 0) canto = Canta(root, voci > 5 ? "musica/canto_pieno" : voci > 1 ? "musica/canto_pochi" : "musica/canto_solo", .9f);
                string verso = mezzanotte ? "Adeste, fideles..." : "Veni, veni, Emmanuel...";
                foreach (var f in fedeli) f.Parla(verso);
                if (fedeli.Count == 0 && voci > 0) yield return ScenaViva.Di(giulia, "Giulia", verso, 3);
            }
            else if (detta && !pace && !finita && a >= .85f)
            {
                pace = true;
                yield return ScenaViva.Di(don, "Don Mario", "Scambiatevi un segno di pace.", 4);
                if (giulia && PerMano.Tenuta) giulia.Parla("La pace sia con te, papà.");
            }
            else if (detta && !finita && a >= 1)
            {
                finita = true;
                VillageSound.ChurchBell(P("altare") + Vector3.up * 6);
                yield return ScenaViva.Di(don, "Don Mario", mezzanotte ? "Buon Natale. Andate in pace." : "La messa è finita. Andate in pace.", 5);
            }
        }

        InCorso = pace = finita = false;
        if (root) UnityEngine.Object.Destroy(root.gameObject); // la gente resta a pregare finché non sei uscito
        BottegheScena.Aggiorna();
    }

    // chi canta sta sulle panche: la voce viene dalla navata
    static AudioSource Canta(Transform root, string id, float volume)
    {
        var clip = Suono.Una(id);
        if (!clip) return null;
        var a = new GameObject("Canto").AddComponent<AudioSource>();
        a.transform.SetParent(root, false);
        a.transform.localPosition = new Vector3(0, 1, -8);
        a.clip = clip; a.volume = volume;
        a.spatialBlend = .5f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 8; a.maxDistance = 40;
        Suono.Instrada(a, Canale.Musica).ignoreListenerPause = true;
        a.PlayScheduled(AudioSettings.dspTime + .15); // i due strati della mezzanotte partono sullo stesso campione
        return a;
    }

    static float Ora() => GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f;

    static Transform Punto(Transform padre, string nome, Vector3 pos)
    {
        var t = WorldBuilder.Group(nome, padre);
        t.position = pos;
        return t;
    }

    static void Voce(VillageFigure f, Func<string> etichetta, Action usa)
    {
        var spot = f.gameObject.AddComponent<CounterSpot>(); // il collider è quello della figura
        spot.Label = etichetta;
        spot.Use = usa;
    }

    static string Sussurro(Villager v, int giorno)
    {
        if (v.Tendenza > .3f) return "Domani sera non so se vengo.";
        string[] frasi = { "Sss. Dopo.", "Ieri qui accanto c'era qualcuno.", "Tua moglie si sedeva là.", "Come cresce, la bambina.", "Senti che freddo, stasera." };
        return frasi[(v.Id.Sum(c => c) + giorno) % frasi.Length];
    }
}

/// <summary>Pezzi di scena a giocatore libero: chi parla lo fa mentre ti muovi, niente finestre e niente telecamera guidata.</summary>
public static class ScenaViva
{
    public static bool Dentro(Luogo l) => WorldAnchors.Player && GameFlow.LuogoDi(WorldAnchors.Player.position) == l;

    /// <summary>Una battuta nella nuvoletta di chi parla. In basso solo secondo Regia.Sotto. Non ferma nessuno; a menu aperto aspetta.</summary>
    public static IEnumerator Di(VillageFigure chi, string nome, string testo, float secondi)
    {
        if (chi) chi.Parla(testo, Regia.Sala);
        string scritto = null;
        var qui = WorldAnchors.Player ? GameFlow.LuogoDi(WorldAnchors.Player.position) : Luogo.Fuori;
        bool nuvoletta = Fumetto.Sta(chi);
        for (float t = 0; (t < secondi || t < secondi * 2 && Fumetto.Sta(chi)) && Dentro(qui) && !Regia.InScena;)
        {
            string ora = Regia.Sotto(chi, nome, testo, nuvoletta);
            if (ora != scritto) Regia.Didascalia(scritto = ora);
            yield return null;
            if (!UIKit.MenuOpen) t += Time.deltaTime;
        }
        if (!Regia.InScena) Regia.Didascalia("");
    }

    /// <summary>
    /// Un discorso che arriva quando ti siedi, o quando «meta» dice che è ora. Vale finché «dura».
    /// Una riga per capoverso: «...» la dice «nome», "Nives: «...»" la dice Nives, il resto è quello che si vede.
    /// </summary>
    public static IEnumerator Ascolta(Luogo l, string nome, Func<string, VillageFigure> chi, string testo, Func<bool> meta, Func<bool> dura)
    {
        float seduto = 0;
        while (seduto < 2 && !(Dentro(l) && meta()))
        {
            yield return null;
            if (!dura()) yield break;
            seduto = Cose.Seduto && Dentro(l) && !UIKit.MenuOpen ? seduto + Time.deltaTime : 0;
        }
        foreach (var pagina in testo.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Dentro(l)) yield break;
            float secondi = Mathf.Clamp(pagina.Length * .075f, 3.5f, 11);
            int apre = pagina.IndexOf('«');
            bool detta = pagina.EndsWith("»") && (apre == 0 || apre > 1 && pagina.Substring(apre - 2, 2) == ": ");
            string parla = apre > 1 && detta ? pagina.Substring(0, apre - 2) : nome;
            if (detta) yield return Di(chi(parla), parla, pagina.Substring(apre + 1, pagina.Length - apre - 2), secondi);
            else yield return Di(null, "", pagina, secondi);
        }
    }
}
