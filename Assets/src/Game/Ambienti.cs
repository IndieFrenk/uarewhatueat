using UnityEngine;

/// <summary>
/// I letti d'ambiente per luogo, il meteo, il riverbero e gli eventi sparsi del paese. Qui anche lo stato del mix e la pausa.
/// La regola: il paese perde suoni man mano che i paesani vengono presi. I casi sono suoi, mai quelli della simulazione.
/// </summary>
public sealed class Ambienti : MonoBehaviour
{
    class Letto { public AudioSource a; public float v, meta; public Canale canale; }

    enum L { VentoGiorno, VentoNotte, Neve, Bottega, Neon, Casa, Stufa, Bar, Chiesa, Setta, Cella, Forno, Fioraia, Brusio, Quanti }

    readonly Letto[] letti = new Letto[(int)L.Quanti];
    readonly System.Random caso = new System.Random();
    readonly float[] attesa = { 8, 40, 20, 6 }; // uccelli, cane, galline, banchi
    AudioReverbZone eco;
    AudioSource ronzio;
    Transform orecchio;
    NPCManager clienti;
    float prossimo, vivi = 1;
    int stanza = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject("Ambienti").AddComponent<Ambienti>();

    void Start()
    {
        Metti(L.VentoGiorno, "meteo/vento_giorno");
        Metti(L.VentoNotte, "meteo/vento_notte");
        Metti(L.Neve, "meteo/neve_fitta");
        Metti(L.Bottega, "ambiente/bottega");
        Metti(L.Neon, "bottega/neon_ronzio");
        Metti(L.Casa, "ambiente/casa");
        Metti(L.Stufa, "casa/stufa");
        Metti(L.Bar, "ambiente/bar");
        Metti(L.Chiesa, "ambiente/chiesa");
        Metti(L.Setta, "ambiente/setta");
        Metti(L.Cella, "ambiente/botteghe", 0);
        Metti(L.Forno, "ambiente/botteghe", 1);
        Metti(L.Fioraia, "ambiente/botteghe", 2);
        Metti(L.Brusio, "voci/brusio");

        // fissi nel mondo (il mondo è cotto nella scena: si cercano all'avvio, non quando lo si costruisce)
        foreach (var nome in new[] { "Frigo", "FrigoGelati" })
            if (GameObject.Find(nome) is GameObject f) Suono.Continuo("bottega/frigo", f.transform, .7f, 5);
        foreach (var p in FindObjectsByType<PuntoPaese>(FindObjectsSortMode.None))
            if (p.tipo == PuntoPaese.Tipo.Fontana) Suono.Continuo("paese/fontana", p.transform, 1, 14);

        ronzio = Suono.Continuo("paese/cabina_ronzio", transform, 0, 6);
        ronzio.Stop();

        eco = new GameObject("Riverbero").AddComponent<AudioReverbZone>();
        eco.transform.SetParent(transform, false);
        eco.minDistance = 20; eco.maxDistance = 30;
        eco.reverbPreset = AudioReverbPreset.User;
        eco.reflections = -2600;
        eco.reverb = 0;
    }

    void Metti(L l, string id, int variante = -1)
    {
        var a = Suono.Continuo(id, transform, 0);
        if (variante >= 0) a.clip = Suono.Variante(id, variante);
        a.ignoreListenerPause = true; // a gioco fermo restano, più bassi
        a.bypassReverbZones = true;
        a.Stop();
        letti[(int)l] = new Letto { a = a, canale = Suono.CanaleDi(id) };
    }

    void Vuole(L l, float quanto) => letti[(int)l].meta = quanto;

    void Update()
    {
        var s = GameState.Current;
        if (s == null || !WorldAnchors.Player) return;

        bool ferma = Time.timeScale == 0; // i suoni del mondo si fermano; ambienti e musica ignorano la pausa
        if (AudioListener.pause != ferma) AudioListener.pause = ferma;
        Suono.Stato(MusicaGioco.NelMenu ? "Normale" : MusicaGioco.Zitta ? "Silenzio" : Fumetto.Parlando || Blocchi.Parlando ? "Dialogo" : UIKit.MenuOpen ? "Menu" : "Normale");

        bool secondo = Time.unscaledTime >= prossimo; // le ricerche costose, ogni mezzo secondo
        if (secondo)
        {
            prossimo = Time.unscaledTime + .5f;
            if (!orecchio) { var l = FindAnyObjectByType<AudioListener>(); if (l) orecchio = l.transform; }
            if (!clienti) clienti = FindAnyObjectByType<NPCManager>();
            int n = 0;
            foreach (var v in s.Villagers) if (!v.Taken) n++;
            vivi = s.Villagers.Count == 0 ? 1 : n / (float)s.Villagers.Count;
        }

        var qui = MusicaGioco.NelMenu ? new Vector3(10.5f, 2, -8.5f) // davanti alla bottega, dove guarda il menu
            : orecchio ? orecchio.position : WorldAnchors.Player.position;
        var luogo = GameFlow.LuogoDi(qui);
        bool fuori = qui.x < 3000;
        bool bottega = qui.x > 0 && qui.x < 6 && qui.z > 0 && qui.z < 11.5f;
        bool notte = s.Phase == GamePhase.Evening || s.Phase == GamePhase.Bar || s.Phase == GamePhase.Night;
        var mia = fuori ? null : BottegheScena.Qui;

        float vento = bottega || mia != null ? .12f : fuori ? 1 : luogo == Luogo.Casa || luogo == Luogo.Bar ? .1f : 0;
        Vuole(L.VentoGiorno, notte ? 0 : vento);
        Vuole(L.VentoNotte, notte ? vento : 0);
        Vuole(L.Neve, NataleInPaese.Tormenta > 1 ? (fuori && !bottega ? 1 : vento > 0 ? .15f : 0) : 0);
        Vuole(L.Bottega, bottega ? 1 : 0);
        var luci = WorldAnchors.ShopLights;
        Vuole(L.Neon, bottega && luci != null && luci.Length > 0 && luci[0] && luci[0].enabled ? .8f : 0);
        Vuole(L.Casa, luogo == Luogo.Casa ? 1 : 0);
        Vuole(L.Stufa, luogo == Luogo.Casa && notte ? .8f : 0);
        Vuole(L.Bar, luogo == Luogo.Bar ? .3f + .7f * vivi : 0); // meno gente, meno voci
        Vuole(L.Chiesa, luogo == Luogo.Chiesa ? 1 : 0);
        Vuole(L.Setta, luogo == Luogo.ExCinema ? 1 : 0);
        Vuole(L.Cella, mia == Botteghe.Macelleria ? 1 : 0);
        Vuole(L.Forno, mia == Botteghe.Panificio ? 1 : 0);
        Vuole(L.Fioraia, mia == Botteghe.Fioraia ? 1 : 0);
        int coda = clienti ? clienti.Queue.Count : 0;
        Vuole(L.Brusio, bottega && coda >= 2 ? Mathf.Clamp01(coda / 5f) : 0);

        float passo = Mathf.Min(Time.unscaledDeltaTime, .1f) / 2.5f; // dissolvenza incrociata, anche a gioco fermo
        foreach (var l in letti)
        {
            l.v = Mathf.MoveTowards(l.v, l.meta, passo);
            l.a.volume = l.v * Suono.Fattore(l.canale);
            if (l.v > 0 && !l.a.isPlaying && l.a.clip) l.a.Play();
            else if (l.v == 0 && l.a.isPlaying) l.a.Stop();
        }

        if (secondo)
        {
            eco.transform.position = qui;
            Riverbero(!fuori && qui.x > Regia.Casa.x + 1400 && qui.x < Regia.Casa.x + 1600 ? 5
                : luogo == Luogo.Chiesa ? 3 : luogo == Luogo.ExCinema ? 4 : luogo == Luogo.Casa || luogo == Luogo.Bar ? 2 : bottega || mia != null ? 1 : 0);
            Lampione(qui);
        }

        if (!ferma) Sparsi(s, qui, fuori && !bottega, notte, luogo);
    }

    // strada, bottega, casa, chiesa, ex cinema, macelleria aliena (direzione_sonora, «Spazi»)
    static readonly int[] Stanza = { -2600, -1800, -1700, -900, -1300, -1200 };
    static readonly float[] Coda = { .2f, .35f, .4f, 2.2f, .9f, 1.4f }, Acuti = { .3f, .7f, .55f, .7f, .4f, 1.2f };

    void Riverbero(int i)
    {
        if (i == stanza) return;
        stanza = i;
        eco.room = Stanza[i];
        eco.decayTime = Coda[i];
        eco.decayHFRatio = Acuti[i];
    }

    void Lampione(Vector3 qui)
    {
        StreetLamp vicino = null;
        float meglio = 36;
        foreach (var l in StreetLamp.All)
        {
            float d = (l.transform.position - qui).sqrMagnitude;
            if (d < meglio && l.Source.enabled) { meglio = d; vicino = l; }
        }
        if (vicino)
        {
            ronzio.transform.position = vicino.transform.position;
            ronzio.volume = .5f;
            if (!ronzio.isPlaying && ronzio.clip) ronzio.Play();
        }
        else if (ronzio.isPlaying) ronzio.Stop();
    }

    // eventi sparsi: più il paese si svuota, più sono radi. Alla vigilia restano neve, vento e campana.
    void Sparsi(GameState s, Vector3 qui, bool fuori, bool notte, Luogo luogo)
    {
        bool paese = fuori && !Regia.InScena && s.Day < Natale.UltimoGiorno - 1;
        Evento(0, 18, 40, paese && !notte, "animali/uccelli", qui, 10, 30, 6, 40);
        Evento(1, 40, 90, paese && notte && s.Day < 4, "animali/cane_lontano", qui, 35, 65, 2, 80); // dal giorno 4 più nessun cane
        Evento(2, 35, 80, paese && !notte, "animali/galline", qui, 5, 12, 0, 15);
        Evento(3, 6, 16, luogo == Luogo.Chiesa && NovenaScena.InCorso, "chiesa/banchi", qui, 2, 7, 0, 15);
    }

    void Evento(int i, float min, float max, bool si, string id, Vector3 qui, float da, float a, float alto, float portata)
    {
        if ((attesa[i] -= Time.deltaTime) > 0) return;
        attesa[i] = Tra(min, max) / Mathf.Max(.12f, vivi * vivi);
        if (!si) return;
        float giro = Tra(0, 6.283f), lontano = Tra(da, a);
        Suono.Fai(id, qui + new Vector3(Mathf.Cos(giro) * lontano, alto, Mathf.Sin(giro) * lontano), 1, portata);
    }

    float Tra(float a, float b) => a + (b - a) * (float)caso.NextDouble();

    void OnDestroy()
    {
        AudioListener.pause = false;
        Suono.Stato("Normale");
    }
}
