using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>
/// Le nuvolette sopra chi parla, con la bocca che si muove e i versetti sillaba per sillaba.
/// Canvas nel mondo: la UI in quel caso rispetta la profondità, quindi muri e persone coprono il testo.
/// Tre nuvolette riusate, più un posto per chi parla dentro una finestra di dialogo (solo bocca e voce).
/// </summary>
public sealed class Fumetto : MonoBehaviour
{
    sealed class Posto
    {
        public RectTransform foglio;
        public CanvasGroup velo;
        public RectTransform bordo, carta;
        public Text testo;
        public AudioSource voce;

        public VillageFigure chi;
        public Voce.Timbro timbro;
        public AudioClip[] versi;
        public readonly List<string> pagine = new List<string>();
        public int pagina, lettere, importanza, nata; // nata = fotogramma, il tasto che l'ha aperta non la scorre
        public float[] quando = new float[96];
        public bool[] sillaba = new bool[96];
        public float t, durata, inizioVerso, portata; // portata = fin dove si legge
        public bool muto, dialogo, domanda; // muto = senza nuvoletta; dialogo = parla a gioco fermo; domanda = aspetta una risposta
    }

    const int Nuvolette = 3;
    readonly Posto[] posti = new Posto[Nuvolette + 1]; // l'ultimo è quello dei dialoghi
    static readonly Dictionary<string, AudioClip[]> clip = new Dictionary<string, AudioClip[]>();
    readonly System.Random caso = new System.Random(); // i suoni non toccano la simulazione
    static Fumetto io;

    Battute.Scambio scambio;
    VillageFigure primo, secondo;
    int riga;
    float prossima;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(Fumetto)).AddComponent<Fumetto>();

    void Awake()
    {
        io = this;
        Battute.Reset();
        for (int i = 0; i < posti.Length; i++) posti[i] = Crea(i);
        prossima = Time.time + 15;
    }

    Posto Crea(int i)
    {
        var p = new Posto();
        var voce = new GameObject("Voce");
        voce.transform.SetParent(transform, false);
        p.voce = voce.AddComponent<AudioSource>();
        Suono.Instrada(p.voce, Canale.Voci);
        p.voce.playOnAwake = false;
        p.voce.spatialBlend = 1;
        p.voce.rolloffMode = AudioRolloffMode.Linear;
        p.voce.minDistance = 1.5f;
        p.voce.maxDistance = 11;
        if (i == Nuvolette) return p;

        var go = new GameObject("Nuvoletta", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.layer = 5; // UI: gli specchi le escludono
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 10 + i; // dopo la nebbia, che altrimenti sbiadisce il testo
        go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
        p.velo = go.AddComponent<CanvasGroup>();
        p.foglio = (RectTransform)go.transform;
        p.foglio.pivot = new Vector2(.5f, 0); // la punta della codina
        p.foglio.sizeDelta = Vector2.zero;

        Color inchiostro = C(0x2b221c);
        Coda(p.foglio, inchiostro, 22, 14);
        p.bordo = Riquadro(p.foglio, inchiostro);
        p.carta = Riquadro(p.foglio, Paper);
        Coda(p.foglio, Paper, 18, 16);
        p.testo = Print(p.foglio, "", 28, inchiostro, 0, 0, 10, 10, TextAnchor.UpperLeft, BottegaUI.Type, true);
        p.testo.horizontalOverflow = HorizontalWrapMode.Overflow;
        p.testo.verticalOverflow = VerticalWrapMode.Overflow;
        go.SetActive(false);
        return p;
    }

    static RectTransform Riquadro(Transform foglio, Color colore)
    {
        var r = Box(foglio, colore, 0, 0, 10, 10).rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 0);
        return r;
    }

    static void Coda(Transform foglio, Color colore, float lato, float y)
    {
        var r = Box(foglio, colore, 0, 0, lato, lato).rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.anchoredPosition = new Vector2(0, y);
        r.localRotation = Quaternion.Euler(0, 0, 45);
    }

    // ---------------------------------------------------------------- chi parla

    /// <summary>Nuvoletta, bocca e versetti. importanza: 0 spontanea, 1 rivolta al giocatore, 2 parla anche a gioco fermo. Con domanda l'ultima pagina resta finché ci sono le risposte.</summary>
    public static void Di(VillageFigure chi, string testo, int importanza = 1, float portata = 0, bool domanda = false)
    {
        if (!io || !chi || string.IsNullOrEmpty(testo)) return;
        var occhio = Camera.main;
        if (!occhio) return;
        float lontano = Vector3.Distance(occhio.transform.position, chi.Testa.position);
        portata = Mathf.Max(portata, GlobalConfig.Instance.fumettoDistanza);
        if (lontano > Mathf.Max(portata, GlobalConfig.Instance.fumettoVuotoDistanza)) return;

        Posto scelto = null;
        float peggiore = float.MaxValue;
        for (int i = 0; i < Nuvolette; i++)
        {
            var p = io.posti[i];
            if (p.chi == chi) { scelto = p; peggiore = float.MinValue; break; }
            float voto = p.chi ? p.importanza * 100 - Vector3.Distance(occhio.transform.position, p.chi.Testa.position) : float.MinValue;
            if (voto < peggiore) { peggiore = voto; scelto = p; }
        }
        if (scelto == null || peggiore >= importanza * 100 - lontano) return; // ce ne sono di più importanti o più vicine
        io.Attacca(scelto, chi, testo, importanza, false, importanza >= 2);
        scelto.portata = portata;
        scelto.domanda = domanda;
    }

    /// <summary>Qualcuno sta parlando adesso: il mix fa posto alla voce.</summary>
    public static bool Parlando
    {
        get
        {
            if (!io) return false;
            foreach (var p in io.posti) if (p != null && p.chi && p.t < p.durata) return true;
            return false;
        }
    }
    
    /// <summary>Solo bocca e versetti. Nei dialoghi (gioco fermo) si leggono le parti tra «».</summary>
    public static void Versi(VillageFigure chi, string testo, bool dialogo = true)
    {
        if (!io || !chi) return;
        var posto = io.posti[Nuvolette];
        io.Libera(posto);
        var detto = TraVirgolette(testo);
        if (detto.Length > 0) io.Attacca(posto, chi, detto, 0, true, dialogo);
    }

    static string TraVirgolette(string testo)
    {
        var detto = new System.Text.StringBuilder();
        for (int da = testo.IndexOf('«'); da >= 0 && detto.Length < 140; da = testo.IndexOf('«', da + 1))
        {
            int a = testo.IndexOf('»', da + 1);
            if (a < 0) break;
            detto.Append(testo, da + 1, a - da - 1).Append(' ');
        }
        if (detto.Length > 140) detto.Length = 140; // ponytail: pochi secondi di versi, non tutto il discorso
        return detto.ToString().Trim();
    }

    /// <summary>Ha ancora qualcosa in bocca?</summary>
    public static bool Sta(VillageFigure chi)
    {
        if (!io || !chi) return false;
        foreach (var p in io.posti)
            if (p.chi == chi) return true;
        return false;
    }

    void Attacca(Posto p, VillageFigure chi, string testo, int importanza, bool muto, bool dialogo)
    {
        p.voce.ignoreListenerPause = dialogo; // nei dialoghi il gioco è fermo ma si parla
        Libera(p);
        for (int i = 0; i < posti.Length; i++) if (posti[i].chi == chi) Libera(posti[i]); // una bocca, una voce
        p.chi = chi;
        p.importanza = importanza;
        p.muto = muto;
        p.dialogo = dialogo;
        p.domanda = false;
        p.nata = Time.frameCount;
        string id = chi.Persona.Id;
        p.timbro = Voce.Di(id);
        if (!clip.TryGetValue(id, out p.versi) || !p.versi[0]) clip[id] = p.versi = Sintesi(id, p.timbro);
        p.pagine.Clear();
        if (muto) p.pagine.Add(testo);
        else p.pagine.AddRange(Battute.Spezza(testo));
        p.voce.volume = GlobalConfig.Instance.voceVolume;
        p.pagina = 0;
        Pagina(p);
    }

    static AudioClip[] Sintesi(string id, Voce.Timbro timbro)
    {
        var versi = new AudioClip[Voce.Vocali];
        for (int v = 0; v < versi.Length; v++)
        {
            var dati = Voce.Sintetizza(timbro, v);
            versi[v] = AudioClip.Create(id + v, dati.Length, 1, Voce.Frequenza, false);
            versi[v].SetData(dati, 0);
        }
        return versi;
    }

    void Pagina(Posto p)
    {
        string testo = p.pagine[p.pagina];
        if (testo.Length > p.quando.Length)
        {
            p.quando = new float[testo.Length];
            p.sillaba = new bool[testo.Length];
        }
        p.durata = Voce.Tempi(testo, p.timbro.Sillaba / Opzioni.VelocitaTesto, p.quando, p.sillaba);
        p.t = 0;
        p.lettere = 0;
        p.inizioVerso = -1;
        if (p.muto) return;

        // il riquadro prende la misura della pagina intera: il testo non balla mentre esce
        p.foglio.gameObject.SetActive(true);
        p.testo.text = testo;
        float w = p.testo.preferredWidth + 4, h = p.testo.preferredHeight + 4;
        p.testo.text = "";
        p.carta.sizeDelta = new Vector2(w + 32, h + 22);
        p.carta.anchoredPosition = new Vector2(0, 16);
        p.bordo.sizeDelta = new Vector2(w + 38, h + 28);
        p.bordo.anchoredPosition = new Vector2(0, 13);
        var r = p.testo.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 0);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(0, 27);
        p.velo.alpha = 0;
        Segui(p);
    }

    void Libera(Posto p)
    {
        if (p.chi) p.chi.Bocca(0);
        p.chi = null;
        p.voce.Stop();
        if (p.foglio) p.foglio.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        bool menu = UIKit.MenuOpen;
        // con Usa si va avanti subito; in cucina il tasto serve ai passi della ricetta
        if (Tasti.Giu(Azione.Usa) && !Tasti.InAscolto && !CucinaInsieme.InCorso && usato != Time.frameCount) Prosegui();
        for (int i = 0; i < posti.Length; i++)
        {
            var p = posti[i];
            if (ReferenceEquals(p.chi, null)) continue;
            if (!p.chi || !p.chi.isActiveAndEnabled || p.dialogo && p.muto && !menu) { Libera(p); continue; }
            if (!p.dialogo && Time.timeScale == 0)
            {
                p.voce.Pause();
                if (p.velo) p.velo.alpha = 0;
                continue;
            }
            p.voce.UnPause();
            Avanza(p, dt);
        }
        if (!menu && Time.timeScale > 0) Chiacchiere();
    }

    // una nuvoletta sola per pressione: quella di chi si sta guardando
    static int usato = -1; // il tasto di questo fotogramma è già servito
    internal static void Usato() => usato = Time.frameCount;

    /// <summary>Chi si sta guardando ha ancora da dire: il tasto manda avanti la nuvoletta, e non fa altro.</summary>
    internal static bool Prosegue()
    {
        if (!io || CucinaInsieme.InCorso || !io.Prosegui()) return false;
        Usato();
        return true;
    }

    bool Prosegui()
    {
        var occhio = Camera.main;
        if (!occhio) return false;
        var guardato = UIKit.MenuOpen ? null : PlayerInteraction.Looking;
        Posto scelto = null;
        float migliore = float.MinValue;
        for (int i = 0; i < Nuvolette; i++)
        {
            var p = posti[i];
            if (!p.chi || p.nata == Time.frameCount || p.velo.alpha < .5f || !p.dialogo && Time.timeScale == 0) continue;
            if (guardato && guardato.GetComponentInParent<VillageFigure>() != p.chi) continue; // il tasto serve a un'altra cosa
            float davanti = Vector3.Dot(occhio.transform.forward, (p.chi.Testa.position - occhio.transform.position).normalized);
            if (davanti < .5f || p.importanza * 10 + davanti <= migliore) continue;
            migliore = p.importanza * 10 + davanti;
            scelto = p;
        }
        if (scelto == null) return false;
        if (scelto.lettere < scelto.pagine[scelto.pagina].Length) scelto.t = Mathf.Max(scelto.t, scelto.durata); // prima tutta la pagina
        else if (scelto.pagina < scelto.pagine.Count - 1) { scelto.pagina++; Pagina(scelto); }
        else if (!scelto.domanda || !UIKit.MenuOpen) Libera(scelto);
        return true;
    }

    void Avanza(Posto p, float dt)
    {
        p.t += dt;
        // la domanda resta leggibile finché le risposte sono sullo schermo
        if (p.domanda && UIKit.MenuOpen && p.pagina == p.pagine.Count - 1) p.t = Mathf.Min(p.t, p.durata);
        string testo = p.pagine[p.pagina];
        int n = p.lettere;
        while (n < testo.Length && p.quando[n] <= p.t)
        {
            if (p.sillaba[n] && p.t - p.quando[n] < .2f) // saltando avanti non suonano tutte insieme
            {
                p.inizioVerso = p.t;
                p.voce.transform.position = p.chi.Testa.position;
                p.voce.pitch = 1 + p.timbro.Cantilena * (float)(caso.NextDouble() * 2 - 1);
                p.voce.PlayOneShot(p.versi[caso.Next(p.versi.Length)]);
            }
            n++;
        }
        if (n != p.lettere)
        {
            p.lettere = n;
            if (!p.muto) p.testo.text = testo.Substring(0, n);
        }

        float fase = p.inizioVerso < 0 ? 1 : (p.t - p.inizioVerso) / p.timbro.Verso;
        p.chi.Bocca(fase < 1 ? .35f + .65f * Mathf.Sin(fase * Mathf.PI) : 0);

        float resta = p.muto ? 0 : Battute.Lettura(testo, Opzioni.VelocitaTesto);
        float fine = p.durata + resta;
        if (!p.muto)
        {
            Segui(p);
            var occhio = Camera.main;
            float lontano = occhio ? Vector3.Distance(occhio.transform.position, p.foglio.position) : float.MaxValue;
            bool vicino = lontano < Mathf.Max(p.portata, GlobalConfig.Instance.fumettoVuotoDistanza);
            // da lontano la nuvoletta è vuota: il testo non si disegna; mezzo metro di margine contro lo sfarfallio
            p.testo.enabled = lontano < p.portata + (p.testo.enabled ? .5f : 0);
            float alfa = !vicino ? 0 : p.pagina == p.pagine.Count - 1 ? Mathf.Clamp01((fine + .35f - p.t) / .35f) : 1;
            p.velo.alpha = Mathf.MoveTowards(p.velo.alpha, alfa, dt * 6);
            if (p.pagina == p.pagine.Count - 1) fine += .35f;
        }
        if (p.t < fine) return;
        if (++p.pagina < p.pagine.Count) Pagina(p);
        else Libera(p);
    }

    // sopra la testa, un palmo verso chi guarda (così i capelli non la tagliano), grande in proporzione alla distanza
    static void Segui(Posto p)
    {
        var occhio = Camera.main;
        if (!occhio) return;
        var sopra = p.chi.Testa.TransformPoint(0, .37f, 0);
        var verso = occhio.transform.position - sopra;
        verso.y = 0;
        sopra += Vector3.ClampMagnitude(verso, 1) * .28f;
        float d = Mathf.Clamp(Vector3.Distance(occhio.transform.position, sopra), 1.2f, Mathf.Max(6f, p.portata > GlobalConfig.Instance.fumettoDistanza ? p.portata : 0)); // chi parla a tutta la sala si legge anche dal fondo
        p.foglio.SetPositionAndRotation(sopra, occhio.transform.rotation);
        p.foglio.localScale = Vector3.one * (.001f * d);
    }

    // ---------------------------------------------------------------- cosa si dice

    static readonly List<string> presi = new List<string>();

    /// <summary>Nomi di chi è stato preso, dal primo all'ultimo.</summary>
    static List<string> Presi()
    {
        presi.Clear();
        var s = GameState.Current;
        for (int giorno = 0; giorno <= s.Day; giorno++)
            foreach (var v in s.Villagers)
                if (v.Taken && v.TakenOnDay == giorno) presi.Add(v.Name);
        return presi;
    }

    public static string Riga(Villager v, Contesto ctx, string tag = null) =>
        Battute.Scegli(v.Id, ctx, tag, GameState.Current.Day, GlobalConfig.Instance.villageSeed, Presi());

    static string Momento()
    {
        var cfg = GlobalConfig.Instance;
        if (cfg.currentDayOfWeek == 6 && cfg.currentHour < 13) return "domenica";
        return cfg.currentHour < 12 ? "mattina" : cfg.currentHour < 18 ? "pomeriggio" : "sera";
    }

    static string Luogo(VillageFigure chi)
    {
        if (chi.GetComponent<BarPatron>()) return "bar";
        if (chi.GetComponent<Daughter>()) return "casa";
        string spot = VillageDay.Dove(chi.Persona.Id);
        if (spot == null) return null;
        if (spot == "banco" || spot.StartsWith("tavolo")) return "chiosco";
        if (spot.StartsWith("tratt")) return "trattoria";
        if (spot.StartsWith("sagrato") || spot.StartsWith("messa")) return "chiesa";
        if (spot.StartsWith("panchina")) return "panchina";
        return spot == "orto" ? "orto" : null;
    }

    // una cosa del posto dove si trova, oppure dell'ora
    string Pensiero(VillageFigure chi)
    {
        string luogo = Luogo(chi);
        return luogo != null && caso.Next(2) == 0 ? Riga(chi.Persona, Contesto.Luogo, luogo) : Riga(chi.Persona, Contesto.Ora, Momento());
    }

    /// <summary>E su un paesano per strada: saluto (o imbarazzo per chi manca) e una battuta.</summary>
    public static void Saluta(VillageFigure chi)
    {
        if (!io || !chi || Sta(chi)) return;
        var s = GameState.Current;
        bool lutto = s.Villagers.Exists(v => v.Taken && v.TakenOnDay >= s.Day - 1);
        string saluto = Riga(chi.Persona, lutto && io.caso.Next(2) == 0 ? Contesto.Dopo : Contesto.Saluto);
        Di(chi, saluto + " " + io.Pensiero(chi));
    }

    // ogni tanto, di rado, qualcuno vicino dice la sua; due che si parlano si rispondono
    void Chiacchiere()
    {
        if (scambio != null)
        {
            if (!primo || !secondo || riga >= scambio.Righe.Length) scambio = null;
            else if (!Sta(primo) && !Sta(secondo))
            {
                Di(riga % 2 == 0 ? primo : secondo, scambio.Righe[riga], 0);
                riga++;
            }
            return;
        }
        if (Regia.InScena || NovenaScena.InCorso || ScenaViva.Dentro(global::Luogo.Chiesa) || Time.time < prossima) return; // nelle scene parla solo chi è in copione
        var cfg = GlobalConfig.Instance;
        prossima = Time.time + Mathf.Lerp(cfg.chiacchiereMin, cfg.chiacchiereMax, (float)caso.NextDouble());
        var occhio = Camera.main;
        if (!occhio) return;
        foreach (var p in posti)
            if (p.chi) return; // il paese è silenzioso: una voce spontanea alla volta

        VillageFigure scelto = null;
        float vicino = 64;
        foreach (var f in FindObjectsByType<VillageFigure>(FindObjectsSortMode.None))
        {
            float d = (f.Testa.position - occhio.transform.position).sqrMagnitude;
            if (d >= vicino || f.Persona.Taken || f.Persona.Id.StartsWith("agente") || f.GetComponent<Customer>() || !SiVede(occhio, f)) continue;
            if (f.TryGetComponent<Daughter>(out var figlia) && !figlia.CanInteract) continue;
            vicino = d;
            scelto = f;
        }
        if (!scelto) return;

        var altro = scelto.Partner ? scelto.Partner.GetComponent<VillageFigure>() : null;
        if (altro && altro.isActiveAndEnabled)
        {
            var s = GameState.Current;
            var trovato = Battute.Coppia(scelto.Persona.Id, altro.Persona.Id, s.Day, cfg.villageSeed, Presi());
            if (trovato != null)
            {
                bool girato = trovato.A == altro.Persona.Id;
                primo = girato ? altro : scelto;
                secondo = girato ? scelto : altro;
                scambio = trovato;
                riga = 0;
                return;
            }
        }
        Di(scelto, Pensiero(scelto), 0);
    }

    static bool SiVede(Camera occhio, VillageFigure f)
    {
        var testa = f.Testa.position;
        var v = occhio.WorldToViewportPoint(testa);
        if (v.z <= 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) return false;
        return !Physics.Linecast(occhio.transform.position, testa, out var colpo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || colpo.transform.IsChildOf(f.transform) || colpo.collider is CharacterController;
    }
}

/// <summary>Un paesano per strada: si saluta con E.</summary>
public sealed class Passante : Interactable
{
    VillageFigure figura;
    VillageFigure Figura => figura ? figura : figura = GetComponent<VillageFigure>();

    public override string Prompt => $"Saluta {Figura.Persona.Name}";
    public override bool CanInteract => !UIKit.MenuOpen && !Figura.Persona.Taken;
    public override void Interact()
    {
        if (!Parlata.Apri(Figura)) Fumetto.Saluta(Figura); // niente di importante: due parole
    }
}
