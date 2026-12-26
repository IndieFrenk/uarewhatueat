using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Flusso della giornata, a spostamenti fisici: la bottega si apre e si chiude dal cartello, la sera comincia
/// nel posto dove si arriva, si cena in cucina e il giorno finisce a letto. Le regole stanno in Core/Giornata.cs.
/// </summary>
public class GameFlow : MonoBehaviour
{
    static void Make() => new GameObject(nameof(GameFlow)).AddComponent<GameFlow>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += Make;

    public static GameFlow Io { get; private set; }
    /// <summary>L'ora in cui suona la campana della Novena: quando chiudono le botteghe.</summary>
    public static float Campana => Quarantena.ChiusuraNegozio(GameState.Current.Day, GlobalConfig.Instance.eveningCloseTime);
    static float Ora => GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f;
    Luogo prima = Luogo.Casa;

    GameState s;
    GlobalConfig cfg;
    GameObject blackout;
    string rollCall = ""; // chi manca all'appello, scoperto la mattina dopo

    void Start()
    {
        Io = this;
        s = GameState.Current;
        cfg = GlobalConfig.Instance;
        if (FindAnyObjectByType<TimeManager>() == null) new GameObject(nameof(TimeManager)).AddComponent<TimeManager>();
        cfg.currentDayOfWeek = (cfg.startDayOfWeek + s.Day - 1) % 7;
        Enter(GamePhase.Morning);
        if (MenuPrincipale.Diretto) { MenuPrincipale.Diretto = false; Comincia(); }
        else MenuPrincipale.Apri(Continua, NuovaPartita);
    }

    void Continua()
    {
        if (s.Day < GameState.LastDay) FindAnyObjectByType<Daughter>()?.ShowMorningSigns();
        if (!string.IsNullOrEmpty(MorningSave.Loaded?.news)) UIKit.Toast(MorningSave.Loaded.news, 10f, true);
    }

    // dal menu: se c'è un salvataggio si chiede prima di cancellarlo
    void NuovaPartita()
    {
        if (MorningSave.Loaded == null) { Comincia(); return; }
        UIKit.Choices("Ricominciare dal 16 dicembre?", "Perderai i giorni salvati.",
            new[] { "Annulla", "Cancella e ricomincia" }, j =>
            {
                if (j == 0) MenuPrincipale.Schermata();
                else Restart(true);
            }, UIKit.Page.Letter, MenuPrincipale.Schermata);
    }

    void Comincia()
    {
        s.PrologoVisto = true;
        Prologo.Avvia(() => { Enter(GamePhase.Morning); if (MorningSave.Vecchio) UIKit.Toast("La partita salvata era di una versione vecchia. Si ricomincia dal 16 dicembre.", 8, true); }); // solo a partita nuova
    }

    // dopo un finale si torna al menu principale; da «Nuova partita» si riparte subito
    void Restart() => Restart(false);

    void Restart(bool diretto)
    {
        if (!MorningSave.Clear())
        {
            Suono.Ui("errore");
            UIKit.Choices("Registro occupato", "Impossibile cancellare il salvataggio.", new[]{"Riprova"}, _=>Restart(diretto));
            return;
        }
        MenuPrincipale.Diretto = diretto;
        MenuPrincipale.Ricarica();
    }

    void OnDestroy()
    {
        TimeManager.Paused = false;
        TimeManager.Rate = 1;
    }

    /// <summary>In che posto si trova un punto: le stanze sono isole oltre il terreno.</summary>
    public static Luogo LuogoDi(Vector3 p)
    {
        if (p.x < 3000) return Luogo.Fuori;
        return p.x < 3150 ? Luogo.Casa : p.x < 3250 ? Luogo.Bar : p.x < 3350 ? Luogo.Chiesa : p.x > 3650 && p.x < 3750 ? Luogo.ExCinema : Luogo.Fuori;
    }

    void Update()
    {
        if (s == null) return;
        TimeManager.Paused = UIKit.MenuOpen || Regia.InScena || s.Phase == GamePhase.Night || s.Phase == GamePhase.Ending;
        float ritmo = Giornata.Ritmo(s.Phase, s.Day, Ora, cfg.isShopOpen);
        if (ritmo > 0 && NovenaScena.InCorso) TimeManager.Rate = Cose.PassaIlTempo ? 3 : .4f; // la messa: due minuti e mezzo
        else TimeManager.Rate = ritmo > 0 && Cose.PassaIlTempo && !cfg.isShopOpen ? 30 : ritmo; // seduti il tempo passa, mai oltre il giorno
        if (UIKit.MenuOpen || Regia.InScena || Door.Occupata || !WorldAnchors.Player) return;

        var fase = Giornata.Scadenza(s.Phase, s.Day, Ora, cfg.lunchCloseTime, cfg.afternoonOpenTime, Campana);
        if (fase != s.Phase)
        {
            Enter(fase);
            return;
        }
        if (s.Phase == GamePhase.Bar && cfg.isBarOpen && Ora >= Mathf.Min(Quarantena.ChiusuraBar(s.Day, cfg.barCloseTime), Giornata.FineOrologio - .05f))
        {
            cfg.isBarOpen = false;
            UIKit.Toast("Il barista tira giù la serranda a metà. «Si va a casa.»", 6f);
        }

        var qui = LuogoDi(WorldAnchors.Player.position);
        Scuola(qui);
        if (Giornata.SeraDelLuogo(s, qui, PerMano.Tenuta) is Sera sera) Serata(sera);
        else if (qui != prima && qui == Luogo.Chiesa && s.Phase == GamePhase.Evening && Natale.SeraDi(s, s.Day) == null)
            UIKit.Toast("La Novena si sente insieme: Giulia ti aspetta, se le dai la mano.", 6f);
        prima = qui;
        Ronda(qui);
    }

    // chi la porta la vede entrare; chi esce senza di lei la lascia andare da sola
    void Scuola(Luogo qui)
    {
        if (!Giornata.AspettaScuola(s)) return;
        var p = WorldAnchors.Player.position;
        if (PerMano.Tenuta && qui == Luogo.Fuori && AllaScuola(p))
        {
            string come = Mezzo.Guida == null ? "«Mi vieni a prendere tu?»" : Mezzo.Guida.Id == "apecar" ? "«Dietro stavo come le casse.»" : "«Domani suono io il clacson!»";
            Giornata.VaAScuola(s, false);
            PerMano.Lascia();
            UIKit.Toast("Il portone della scuola. Giulia: " + come, 6f);
        }
        else if (!PerMano.Tenuta && prima == Luogo.Casa && qui != Luogo.Casa && Giornata.VaAScuola(s, true))
            UIKit.Toast("Giulia si mette la cartella. «Allora vado da sola.»", 6f);
    }

    /// <summary>Davanti al portone della scuola (edificio OSM 947602180), giù per Via Manzoni.</summary>
    public static readonly Vector2 PortoneScuola = new Vector2(47f, -161f);
    static bool AllaScuola(Vector3 p) => (new Vector2(p.x, p.z) - PortoneScuola).sqrMagnitude < 81;

    /// <summary>La serata comincia qui: l'unico posto in cui si registra arrivando.</summary>
    void Serata(Sera sera)
    {
        bool tardi = Ora > Campana + Giornata.RitardoMessa && s.Day != Natale.UltimoGiorno - 1; // alla messa di mezzanotte non si arriva tardi
        bool conLei = PerMano.Tenuta;
        Natale.ScegliSera(s, sera, conLei, tardi);
        if (sera == Sera.Novena) NovenaScena.Avvia(tardi);
        else if (sera == Sera.ExCinema) SeraScena.ExCinema();
        else if (sera == Sera.Bar) Enter(GamePhase.Bar);
    }

    // in quarantena la pattuglia dice di rientrare, e non blocca
    void Ronda(Luogo qui)
    {
        if (qui != Luogo.Fuori || !Giornata.Serale(s.Phase) || Quarantena.Livello(s.Day) == 0 || Ora < Campana + 1.5f
            || !s.Clues.Add($"ronda:{s.Day}")) return;
        UIKit.Toast("Una pattuglia rallenta, il finestrino si abbassa: «C'è il coprifuoco. Rientrate, per favore.»", 8f);
    }

    /// <summary>Il cartello sulla porta: apre, chiude per pranzo o per la giornata, riapre.</summary>
    public void GiraCartello()
    {
        bool aperto = cfg.isShopOpen;
        if (!(Giornata.Cartello(s.Phase, aperto, s.Day, Ora, cfg.lunchCloseTime) is GamePhase fase))
        {
            if (!Giornata.BottegaAperta(s.Day, s.Phase))
                UIKit.Toast(s.Day == Giornata.Domenica ? "La domenica non si apre." : "Sabato pomeriggio: per oggi basta così.", 4f);
            return;
        }
        Suono.Fai("porte/cartello_giro", WorldAnchors.Player ? (Vector3?)(WorldAnchors.Player.position + WorldAnchors.Player.forward + Vector3.up) : null, 1, 5);
        Braccia.Fai(Gesto.Tocca);
        if (fase == s.Phase && s.Phase == GamePhase.ShopMorning)
        {
            cfg.isShopOpen = !aperto;
            if (cfg.isShopOpen) Cose.Luce(true);
            UIKit.Toast(cfg.isShopOpen ? "APERTO." : "CHIUSO.");
            return;
        }
        if (fase == s.Phase && s.Phase == GamePhase.ShopAfternoon)
        {
            if (aperto)
            {
                Giulia.Chiudi(s);
                cfg.isShopOpen = false;
                UIKit.Toast("CHIUSO. Per oggi non si vende più: spegni la luce, e c'è il pomeriggio.", 6f);
            }
            else
            {
                Giulia.Riapri(s);
                cfg.isShopOpen = true;
                Cose.Luce(true);
                UIKit.Toast("APERTO.");
            }
            return;
        }
        // aprendo in anticipo si aspetta l'ora d'apertura; in ritardo, la mattina è quella che resta
        if (fase == GamePhase.ShopMorning) TimeManager.SetClock(Mathf.Max(Ora, cfg.morningOpenTime));
        if (fase == GamePhase.ShopAfternoon) TimeManager.SetClock(Mathf.Max(Ora, cfg.afternoonOpenTime));
        Enter(fase);
    }

    // prima degli altoparlanti: aspetta che gli altri avvisi del mattino siano spariti
    System.Collections.IEnumerator Radio()
    {
        int giorno = s.Day;
        yield return new WaitForSeconds(3);
        while (UIKit.Avviso || UIKit.MenuOpen) yield return null;
        if (s.Day == giorno && s.Phase == GamePhase.ShopMorning) UIKit.Toast(Quarantena.Annuncio(giorno), 10f);
    }

    void Enter(GamePhase p)
    {
        var da = s.Phase;
        switch (p)
        {
            case GamePhase.Morning:
                TimeManager.SetClock(cfg.wakeUpHour + cfg.wakeUpMinute / 60f);
                cfg.isShopOpen = cfg.isBarOpen = false;
                Cose.Luce(false);
                PerMano.Lascia();
                Risveglio();
                prima = Luogo.Casa;
                var indizio = s.Day > 1 ? Indizi.Mattina(s) : null;
                bool natale = s.Day >= GameState.LastDay; // la mattina si cucina ancora, poi a tavola
                string avviso = Natale.Avvertimento(s);
                UIKit.Toast((s.Day == 1 ? "Lunedì 16 dicembre. Giulia è in cucina con la cartella pronta.\nSe accendi la TV c'è il TG."
                    : $"{rollCall}\n{Calendario.Fatto(s.Day)}")
                    + "\n" + Quarantena.Annuncio(s.Day)
                    + (avviso == null ? "" : "\n" + avviso) + (indizio == null ? "" : "\n" + indizio.Testo)
                    + (natale ? "\nÈ Natale: la bottega resta chiusa. La tavola è di là, quando sei pronto." : ""), 14f);
                rollCall = "";
                break;
            case GamePhase.ShopMorning:
            case GamePhase.ShopAfternoon:
                // dal cartello si apre; a pranzo saltato il negozio è già com'era
                if (da != GamePhase.ShopMorning) { cfg.isShopOpen = true; Cose.Luce(true); }
                break;
            case GamePhase.Lunch:
                cfg.isShopOpen = false;
                break;
            case GamePhase.Evening:
                cfg.isShopOpen = false;
                break;
            case GamePhase.Bar:
                cfg.isBarOpen = true;
                break;
            default: // Night, Ending
                cfg.isShopOpen = false;
                cfg.isBarOpen = false;
                break;
        }
        bool delivery = p == GamePhase.ShopMorning && s.PendingOrder.Count > 0;
        s.SetPhase(p);

        switch (p)
        {
            case GamePhase.ShopMorning:
                UIKit.Toast("APERTO.", append: delivery);
                if (s.Day > 1 && !Quarantena.Attiva(s.Day)) StartCoroutine(Radio());
                break;
            case GamePhase.ShopAfternoon: UIKit.Toast(da == GamePhase.Lunch ? "APERTO." : cfg.isShopOpen ? "Il pomeriggio comincia, e la bottega è ancora aperta." : "È pomeriggio."); break;
            case GamePhase.Lunch: UIKit.Toast(da == GamePhase.ShopMorning ? (s.Day == Giornata.Sabato ? "CHIUSO. È sabato: il pomeriggio è vostro." : "CHIUSO per pranzo. Sei libero.") : "La mattina è andata. La bottega è rimasta chiusa."); break;
            case GamePhase.Evening: Campane(); break;
            case GamePhase.Bar: UIKit.Toast(PerMano.Tenuta ? "Il bar. Giulia si arrampica sullo sgabello accanto." : "Il bar. Tua figlia è a casa da sola."); break;
            case GamePhase.Night: DoNight(); break;
            case GamePhase.Ending: ShowEnding(); break;
        }
    }

    void Campane()
    {
        VillageSound.ChurchBell(new Vector3(111.75f, Canolo.GroundAt(111.75f, -31.1f) + 6, -31.1f));
        string testo = "Suona la campana della Novena.";
        if (PlayerPrefs.GetInt("sugg_sera", 0) == 0)
        {
            PlayerPrefs.SetInt("sugg_sera", 1);
            testo += "\nLa sera è dove vai. Se Giulia deve venire con te, dalle la mano.";
        }
        UIKit.Toast(testo, 10f, true);
    }

    // ci si sveglia accanto al letto
    static void Risveglio()
    {
        if (!WorldAnchors.Player) return;
        var letto = new GameObject("Risveglio").transform;
        letto.SetPositionAndRotation(Regia.Casa + new Vector3(8.05f, WorldAnchors.HomeSpawn.position.y, 1.85f), Quaternion.Euler(0, 90, 0)); // in camera, accanto al letto
        Door.Place(letto);
        Destroy(letto.gameObject);
    }

    // --- casa ---

    /// <summary>Stare con lei: a casa, e la sera (dopo la campana) è la serata sua.</summary>
    public void Insieme()
    {
        PerMano.Lascia();
        // la serata è sua quando si comincia davvero a fare qualcosa, non aprendo il menu
        GiornataGiulia.Scegli(inizia: () => { if (s.Phase == GamePhase.Evening) Natale.ScegliSera(s, Sera.Giulia); });
    }

    public void Colazione()
    {
        UIKit.Choices("La colazione", "Giulia ha già il cucchiaio in mano.", new[] { "Pane e latte caldo", "Una merendina e una bibita", "Non ancora" }, i =>
        {
            if (i == 2 || !Servizio.Colazione(s, i == 0)) return;
            Suono.Fai("casa/cena_piatti");
            UIKit.Toast(i == 0 ? "Inzuppa il pane e conta le bolle nel latte. «Come faceva mamma.»" : "«Davvero? La merendina?» La finisce prima che tu ti giri.", 6f);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    public void Cena()
    {
        var frase = Natale.SeraDi(s, s.Day) is Sera sera && sera != Sera.Giulia ? Indizi.Serata(s, sera) : null;
        Cena(frase == null ? "" : "\n\n" + frase.Testo);
    }

    void Cena(string detto)
    {
        UIKit.Choices("Cena per tua figlia", "Giulia ti aspetta a tavola.\nCosa le prepari?" + detto,
            new[] { s.Clues.Contains(Gita.Raccolto(s.Day)) ? "Pasta coi funghi di ceppo" : "Pasta al sugo e frutta", "Merendine e surgelato", "Salti la cena", "La dispensa di Natale", "Non ancora" }, i =>
        {
            if (i == 4) return;
            if (i == 3) { Dispensa(() => Cena("")); return; }
            string esito = Giornata.Cenare(s, (Cena)i);
            var nota = i == 0 ? Indizi.Ricettario(s) : null; // cucinando si apre il quaderno di Anna
            if (i == 0 && s.Clues.Contains(Gita.Raccolto(s.Day))) esito += " «Li ho trovati io.»";
            Suono.Fai("casa/cena_piatti");
            if (nota != null) Suono.Ui("quaderno");
            UIKit.Choices("A tavola", esito + (nota == null ? "" : "\n\n" + nota.Testo), new[] { "Avanti" }, _ => { }, UIKit.Page.Dialogue);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    public void Letto()
    {
        if (!Giornata.Serale(s.Phase)) return;
        if (Giornata.Cenato(s) || Giornata.GiuliaDorme(Ora, Campana, PerMano.Tenuta)) { Dormi(); return; }
        UIKit.Choices("Il letto", "Giulia non ha ancora cenato.", new[] { "Non ancora", "Vai a dormire lo stesso" }, i =>
        {
            if (i == 1) Dormi();
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    void Dormi()
    {
        PerMano.Lascia();
        Giornata.Coricarsi(s);
        Suono.Fai("casa/letto");
        Enter(GamePhase.Night);
    }

    public void ATavola()
    {
        if (s.Day < GameState.LastDay || s.Phase != GamePhase.Morning) return;
        PerMano.Lascia();
        PranzoScena.Avvia(Restart);
    }

    /// <summary>Le confezioni pronte per il 25. Gli ingredienti di Anna si comprano dai paesani e si cucinano dal quaderno.</summary>
    void Dispensa(System.Action dopo)
    {
        var confezioni = Natale.Confezioni.Where(id => !s.Clues.Contains("piatto:" + id) && s.Money.Savings >= Catalog.Get(id).Cost).Select(Catalog.Get).ToList();
        var presi = Natale.Quaderno.Where(r => s.Clues.Contains("dispensa:" + r.Id)).Select(r => r.Ingrediente).ToList();
        UIKit.Choices("La dispensa di Natale", "Messo da parte: " + (presi.Count == 0 ? "ancora niente." : string.Join(", ", presi) + "."),
            confezioni.Select(p => $"{p.Name} · L. {HUD.Lire(p.Cost)}").Append("Basta così").ToArray(), i =>
        {
            if (i >= confezioni.Count) { dopo(); return; }
            s.Money.Spend(confezioni[i].Cost);
            Natale.AggiungiPiatto(s, confezioni[i].Id);
            Dispensa(dopo);
        }, UIKit.Page.Dialogue);
    }

    // --- notte ---

    void DoNight()
    {
        // affitto e bollette: il saldo non va sotto zero (Spend si ferma a quanto c'è)
        int fixedCost = s.Money.Spend(Giornata.CostiFissi(s.Day, cfg.dailyRent + cfg.dailyBills));
        int earned = s.Money.EarnedToday, spent = s.Money.SpentToday; // Night.Resolve chiude la giornata e li azzera
        int alleanza = s.Alleanza;
        var taken = Night.Resolve(s);
        var names = taken.Where(v => v != s.Daughter && v != s.Protagonist).Select(v => v.Name).ToList();
        rollCall = names.Count == 0 ? "All'appello ci sono tutti." : "All'appello mancano: " + string.Join(", ", names) + ".";
        if (alleanza == Discorsi.AlleanzaPronta)
            rollCall += s.Alleanza == Discorsi.AlleanzaRiuscita ? "\nLa tavola comune è riuscita." : "\nLa tavola comune è andata quasi deserta.";
        Blackout();
        UIKit.Choices("Conti della sera",
            $"Incasso         L. {HUD.Lire(earned)}\nSpese           L. {HUD.Lire(spent)}\n  incluse L. {HUD.Lire(fixedCost)} di affitto e bollette\n\nRisparmi        L. {HUD.Lire(s.Money.Savings)}",
            new[] { "Dormi" }, _ =>
            {
                CloseBlackout();
                if (s.Protagonist.Taken || s.Day >= GameState.LastDay)
                    Enter(GamePhase.Ending);
                else
                {
                    s.Day++;
                    cfg.NextDay();
                    bool saved=MorningSave.Write(s,rollCall);
                    Enter(GamePhase.Morning);
                    if(saved) Suono.Ui("salvataggio");
                    if(names.Count>0) Suono.Fai("eventi/risveglio_appello");
                    UIKit.Toast(saved ? "Partita salvata" : "Salvataggio non riuscito",6f,true);
                }
            },UIKit.Page.Ledger);
    }

    // --- finale ---

    void ShowEnding() => FinaleScena.Avvia(Restart);

    // Sfondo nero a schermo intero sotto il menu (va creato prima di UIKit.Choices).
    void Blackout()
    {
        CloseBlackout();
        blackout = UIKit.Panel(UIKit.Ensure().Canvas.transform, Color.black);
        UIKit.Place((RectTransform)blackout.transform, Vector2.zero, Vector2.one);
    }

    void CloseBlackout() { if (blackout != null) Destroy(blackout); }
}
