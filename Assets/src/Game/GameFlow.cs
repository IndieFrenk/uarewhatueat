using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Flusso della giornata: Morning → ShopMorning → Lunch → ShopAfternoon → Evening → (Bar) → Night → giorno dopo.
/// Le fasi di respiro (Morning, Lunch, Bar) hanno l'orologio fermo e si lasciano con N o con GameState.RequestAdvance().
/// Le fasi negozio finiscono da sole all'orario di chiusura. Sera e notte sono menu UIKit.
/// </summary>
public class GameFlow : MonoBehaviour
{
    static void Make() => new GameObject(nameof(GameFlow)).AddComponent<GameFlow>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += Make;

    GameState s;
    GlobalConfig cfg;
    GameObject blackout;
    string rollCall = ""; // chi manca all'appello, scoperto la mattina dopo

    void Start()
    {
        s = GameState.Current;
        cfg = GlobalConfig.Instance;
        if (FindAnyObjectByType<TimeManager>() == null) new GameObject(nameof(TimeManager)).AddComponent<TimeManager>();
        cfg.currentDayOfWeek = (cfg.startDayOfWeek + s.Day - 1) % 7;
        s.AdvanceRequested += OnAdvanceRequested;
        Enter(GamePhase.Morning);
        if (MorningSave.Loaded != null) ResumeMenu();
        else if (MorningSave.ReadError) UIKit.Toast(MorningSave.Vecchio ? "La partita salvata era di una versione più lunga (28 giorni). Si ricomincia dal 16 dicembre." : "Salvataggio illeggibile. Si ricomincia dal 16 dicembre.",8);
        if (MorningSave.Loaded == null) { s.PrologoVisto = true; Prologo.Avvia(() => Enter(GamePhase.Morning)); } // solo a partita nuova
    }

    void ResumeMenu()
    {
        var save = MorningSave.Loaded;
        UIKit.Choices("Il registro di famiglia", $"Risparmi   L. {HUD.Lire(s.Money.Savings)}\n\n{save.news}",
            new[] { "Continua", "Nuova partita" }, i =>
            {
                if (i == 0) { if (s.Day < GameState.LastDay) FindAnyObjectByType<Daughter>()?.ShowMorningSigns(); return; }
                UIKit.Choices("Ricominciare dal 16 dicembre?", "Perderai i giorni salvati.",
                    new[] { "Torna al registro", "Cancella e ricomincia" }, j =>
                    {
                        if(j==0) ResumeMenu();
                        else Restart();
                    });
            });
    }

    void Restart()
    {
        if (!MorningSave.Clear())
        {
            UIKit.Choices("Registro occupato", "Impossibile cancellare il salvataggio.", new[]{"Riprova"}, _=>Restart());
            return;
        }
        UIKit.Choices("Si riparte dal 16 dicembre", "Caricamento in corso…", System.Array.Empty<string>(), null);
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
    }

    void OnDestroy()
    {
        if (s != null) s.AdvanceRequested -= OnAdvanceRequested;
        TimeManager.Paused = false;
    }

    static bool IsRest(GamePhase p) => p == GamePhase.Morning || p == GamePhase.Lunch || p == GamePhase.Bar;

    void Update()
    {
        if (s == null) return;
        if (s.Phase == GamePhase.ShopMorning || s.Phase == GamePhase.ShopAfternoon)
        {
            TimeManager.Paused = UIKit.MenuOpen;
            if (TimeManager.Paused) return;
        }
        bool rest = IsRest(s.Phase) && !Regia.InScena && !UIKit.MenuOpen && !FPSController.InputBlocked;
        if (rest && Input.GetKeyDown(KeyCode.N)) Next();
        float hour = cfg.currentHour + cfg.currentMinute / 60f;
        if (s.Phase == GamePhase.ShopMorning && hour >= cfg.lunchCloseTime) Next();
        else if (s.Phase == GamePhase.ShopAfternoon && hour >= Quarantena.ChiusuraNegozio(s.Day, cfg.eveningCloseTime)) Next();
        else if (s.Phase == GamePhase.Bar)
        {
            TimeManager.Paused = UIKit.MenuOpen; // nei dialoghi il tempo sta fermo
            // ponytail: a 24:00 TimeManager riavvolge e cambia giorno; si chiude un soffio prima
            if (hour >= Mathf.Min(Quarantena.ChiusuraBar(s.Day, cfg.barCloseTime), 23.98f)) Next();
        }
    }

    public static string PromptFor(GamePhase p)
    {
        switch (p)
        {
            case GamePhase.Morning: return GameState.Current?.Day >= GameState.LastDay ? "Siediti a tavola" : "Apri il negozio";
            case GamePhase.Lunch: return "Riapri il negozio";
            case GamePhase.Bar: return "Vai a dormire";
            default: return "";
        }
    }

    // Gli altri sistemi chiedono di avanzare solo dalle fasi di respiro.
    void OnAdvanceRequested() { if (IsRest(s.Phase) && !Regia.InScena) Next(); }

    void Next()
    {
        switch (s.Phase)
        {
            case GamePhase.Morning:
                if (s.Day >= GameState.LastDay) PranzoScena.Avvia(Restart); else Enter(GamePhase.ShopMorning);
                break;
            case GamePhase.ShopMorning: Enter(GamePhase.Lunch); break;
            case GamePhase.Lunch: Enter(GamePhase.ShopAfternoon); break;
            case GamePhase.ShopAfternoon: Enter(GamePhase.Evening); break;
            case GamePhase.Bar: Enter(GamePhase.Night); break;
        }
    }

    void Enter(GamePhase p)
    {
        switch (p)
        {
            case GamePhase.Morning:
                Clock(cfg.wakeUpHour + cfg.wakeUpMinute / 60f, true, false);
                Teleport(WorldAnchors.HomeSpawn);
                var indizio = s.Day > 1 ? Indizi.Mattina(s) : null;
                bool natale = s.Day >= GameState.LastDay; // la mattina si cucina ancora, poi a tavola
                string avviso = Natale.Avvertimento(s);
                UIKit.Toast((s.Day == 1 ? "Lunedì 16 dicembre. Giulia è in cucina, sotto il quaderno di Anna.\nPrima di aprire puoi guardare il TG."
                    : $"{rollCall}\n{Calendario.Fatto(s.Day)}" + (Quarantena.Livello(s.Day) > 0 ? $"\nAltoparlante: «{Quarantena.Comunicato(s.Day)}»" : ""))
                    + (avviso == null ? "" : "\n" + avviso) + (indizio == null ? "" : "\n" + indizio.Testo)
                    + (natale ? "\nÈ Natale. Quando sei pronto, [N] e si va a tavola." : ""), 14f);
                rollCall = "";
                break;
            case GamePhase.ShopMorning: Clock(cfg.morningOpenTime, false, true); break;
            case GamePhase.Lunch: Clock(cfg.lunchCloseTime, true, false); break;
            case GamePhase.ShopAfternoon: Clock(cfg.afternoonOpenTime, false, true); break;
            case GamePhase.Evening:
                Clock(Quarantena.ChiusuraNegozio(s.Day, cfg.eveningCloseTime), true, false);
                Teleport(WorldAnchors.HomeSpawn);
                break;
            case GamePhase.Bar:
                Clock(cfg.barOpenTime, false, false); // l'orologio corre fino alla chiusura del bar
                cfg.isBarOpen = true;
                Teleport(WorldAnchors.BarSpawn);
                break;
            default: // Night, Ending
                TimeManager.Paused = true;
                cfg.isShopOpen = false;
                cfg.isBarOpen = false;
                break;
        }
        bool delivery = p == GamePhase.ShopMorning && s.PendingOrder.Count > 0;
        s.SetPhase(p);

        switch (p)
        {
            case GamePhase.ShopMorning:
            case GamePhase.ShopAfternoon:
                bool far = WorldAnchors.Player != null && WorldAnchors.ShopEntrance != null &&
                           Vector3.Distance(WorldAnchors.Player.position, WorldAnchors.ShopEntrance.position) > cfg.shopFarDistance;
                UIKit.Toast(far ? "Il negozio è aperto. Raggiungi il banco." : "Il negozio è aperto.", append:delivery);
                break;
            case GamePhase.Lunch: UIKit.Toast("Chiuso per pranzo."); break;
            case GamePhase.Evening: Dinner(); break;
            case GamePhase.Bar: UIKit.Toast("Il bar. Tua figlia è a casa da sola."); break;
            case GamePhase.Night: DoNight(); break;
            case GamePhase.Ending: ShowEnding(); break;
        }
    }

    void Clock(float hour, bool paused, bool shopOpen)
    {
        TimeManager.SetClock(hour);
        TimeManager.Paused = paused;
        cfg.isShopOpen = shopOpen;
        cfg.isBarOpen = false;
    }

    static void Teleport(Transform at)
    {
        var p = WorldAnchors.Player;
        if (p == null || at == null) return;
        var cc = p.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false; // altrimenti il controller annulla lo spostamento
        p.SetPositionAndRotation(at.position, at.rotation);
        p.GetComponent<FPSController>()?.ResetView();
        if (cc != null) cc.enabled = true;
    }

    // --- sera ---

    // Prima la scelta, con le mani (SeraScena registra la sera), poi la cena, poi la notte o il bar.
    void Dinner() => SeraScena.Scegli(
        () => CenaPoi(() => Enter(GamePhase.Night)),
        () => CenaPoi(() => Enter(GamePhase.Bar))); // bere è una scelta nel menu del bar

    void CenaPoi(System.Action dopo)
    {
        Teleport(WorldAnchors.HomeSpawn); // dall'ex cinema si torna a casa
        var frase = Natale.SeraDi(s, s.Day) is Sera sera && sera != Sera.Giulia ? Indizi.Serata(s, sera) : null;
        CenaPoi(frase == null ? "" : "\n\n" + frase.Testo, dopo);
    }

    void CenaPoi(string detto, System.Action dopo)
    {
        UIKit.Choices("Cena per tua figlia", "Tua figlia ti aspetta a tavola.\nCosa le prepari?" + detto,
            new[] { "Pasta al sugo e frutta", "Merendine e surgelato", "Salti la cena", "La dispensa di Natale" }, i =>
        {
            if (i == 3) { Dispensa(() => CenaPoi("", dopo)); return; }
            string esito = Natale.Cenare(s, (Cena)i);
            var nota = i == 0 ? Indizi.Ricettario(s) : null; // cucinando si apre il quaderno di Anna
            UIKit.Choices("A tavola", esito + (nota == null ? "" : "\n\n" + nota.Testo), new[] { "Avanti" }, _ => dopo(), UIKit.Page.Dialogue);
        }, UIKit.Page.Dialogue);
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
        int fixedCost = s.Money.Spend(cfg.dailyRent + cfg.dailyBills);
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
