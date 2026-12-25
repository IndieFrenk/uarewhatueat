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
        if (MorningSave.Loaded == null) Prologo.Avvia(() => Enter(GamePhase.Morning)); // solo a partita nuova
    }

    void ResumeMenu()
    {
        var save = MorningSave.Loaded;
        UIKit.Choices("Il registro di famiglia", $"Risparmi   L. {HUD.Lire(s.Money.Savings)}\n\n{save.news}",
            new[] { "Continua", "Nuova partita" }, i =>
            {
                if (i == 0) { if (s.Day >= GameState.LastDay) Pranzo(); else FindAnyObjectByType<Daughter>()?.ShowMorningSigns(); return; }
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
        bool rest = IsRest(s.Phase) && !UIKit.MenuOpen && !FPSController.InputBlocked;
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
            case GamePhase.Morning: return "Apri il negozio";
            case GamePhase.Lunch: return "Riapri il negozio";
            case GamePhase.Bar: return "Vai a dormire";
            default: return "";
        }
    }

    // Gli altri sistemi chiedono di avanzare solo dalle fasi di respiro.
    void OnAdvanceRequested() { if (IsRest(s.Phase)) Next(); }

    void Next()
    {
        switch (s.Phase)
        {
            case GamePhase.Morning: Enter(GamePhase.ShopMorning); break;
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
                if (s.Day >= GameState.LastDay) { rollCall = ""; Pranzo(); break; }
                var indizio = s.Day > 1 ? Indizi.Mattina(s) : null;
                string avviso = Natale.Avvertimento(s);
                UIKit.Toast((s.Day == 1 ? "Lunedì 16 dicembre. Giulia è in cucina, sotto il quaderno di Anna.\nPrima di aprire puoi guardare il TG."
                    : $"{rollCall}\n{Calendario.Fatto(s.Day)}" + (Quarantena.Livello(s.Day) > 0 ? $"\nAltoparlante: «{Quarantena.Comunicato(s.Day)}»" : ""))
                    + (avviso == null ? "" : "\n" + avviso) + (indizio == null ? "" : "\n" + indizio.Testo), 14f);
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

    void Dinner()
    {
        SceltaSera();
    }

    /// <summary>Agganci per le scene: se ci sono, sostituiscono i menu di solo testo. Chiamano «dopo» quando finiscono.</summary>
    public static System.Action<GameState, System.Action> ScenaNovena;
    /// <summary>Mattina di Natale: pranzo, passeggiata e finale.</summary>
    public static System.Action<GameState> ScenaNatale;

    // --- sera: una cosa sola, poi la cena ---
    void SceltaSera()
    {
        var scelte = new System.Collections.Generic.List<Sera> { Sera.Novena, Sera.Bar };
        if (s.Day >= Fede.GiornoApertura) scelte.Add(Sera.ExCinema);
        var nomi = scelte.ConvertAll(x => x == Sera.Novena ? (s.Day == 9 ? "Messa di mezzanotte, con Giulia" : "Novena con Giulia")
            : x == Sera.Bar ? "Al bar (lei resta sola)" : "All'ex cinema (senza di lei)");
        UIKit.Choices(Natale.DataScritta(s.Day), "Chiusa la bottega. Stasera c'è tempo per una cosa sola.", nomi.ToArray(), i =>
        {
            var sera = scelte[i];
            Natale.ScegliSera(s, sera);
            var frase = Indizi.Serata(s, sera);
            string detto = frase == null ? "" : "\n\n" + frase.Testo;
            if (sera == Sera.Bar) CenaPoi(detto, () => Enter(GamePhase.Bar)); // bere è una scelta nel menu del bar
            else if (sera == Sera.ExCinema) ExCinema(detto);
            else if (ScenaNovena != null) ScenaNovena(s, () => CenaPoi(detto, () => Enter(GamePhase.Night)));
            else UIKit.Choices("Novena", $"In chiesa siete in {Natale.AllaNovena(s, s.Day).Count + 2}.\n\n{Natale.Predica(s.Day)}{detto}",
                new[] { "Torna a casa" }, _ => CenaPoi("", () => Enter(GamePhase.Night)), UIKit.Page.Dialogue);
        }, UIKit.Page.Dialogue);
    }

    void ExCinema(string detto)
    {
        UIKit.Choices("L'ex cinema", Natale.ExCinema(s.Day) + detto, new[] { "Bevi e mangia con loro", "Ascolta soltanto" }, i =>
        {
            if (i == 0) { s.Protagonist.EatenToday.Add(FoodKind.Alcohol); s.Protagonist.EatenToday.Add(FoodKind.Industrial); }
            CenaPoi("", () => Enter(GamePhase.Night));
        }, UIKit.Page.Dialogue);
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

    /// <summary>Si mette da parte per Natale: gli ingredienti delle ricette di Anna, o le confezioni.</summary>
    void Dispensa(System.Action dopo)
    {
        var nomi = new System.Collections.Generic.List<string>();
        var azioni = new System.Collections.Generic.List<System.Action>();
        foreach (var r in Natale.Quaderno)
        {
            if (s.Clues.Contains("dispensa:" + r.Id) || !Natale.SiPuoFare(s, r.Id) || s.Money.Savings < cfg.ingredienteNatale) continue;
            nomi.Add($"{r.Ingrediente} · L. {HUD.Lire(cfg.ingredienteNatale)}");
            azioni.Add(() => { if (Natale.MettiDaParte(s, r.Id)) s.Money.Spend(cfg.ingredienteNatale); });
        }
        foreach (var id in Natale.Confezioni)
        {
            var p = Catalog.Get(id);
            if (s.Clues.Contains("piatto:" + id) || s.Money.Savings < p.Cost) continue;
            nomi.Add($"{p.Name} · L. {HUD.Lire(p.Cost)}");
            azioni.Add(() => { s.Money.Spend(p.Cost); Natale.AggiungiPiatto(s, p.Id); });
        }
        nomi.Add("Basta così");
        UIKit.Choices("La dispensa di Natale", "Sul quaderno di Anna: cinque ricette per il pranzo del 25.", nomi.ToArray(), i =>
        {
            if (i < azioni.Count) { azioni[i](); Dispensa(dopo); }
            else dopo();
        }, UIKit.Page.Dialogue);
    }

    // --- Natale: versione di solo testo, se la scena non c'è ---
    void Pranzo()
    {
        if (ScenaNatale != null) { ScenaNatale(s); return; }
        UIKit.Choices("Mattina di Natale", "Il quaderno di Anna è aperto sul tavolo. In dispensa c'è anche quello che hai comprato pronto.",
            new[] { "Cucina le ricette di Anna", "Lasagne surgelate e panettone" }, i =>
        {
            if (i == 0) foreach (var r in Natale.Quaderno) Natale.AggiungiPiatto(s, r.Id);
            else foreach (var id in new[] { "lasagne", "panettone", "spumante" }) Natale.AggiungiPiatto(s, id);
            var piatti = string.Join("\n", Natale.Piatti(s).ConvertAll(p => (p.Presente ? "· " : "— manca: ") + p.Nome));
            UIKit.Choices("Il pranzo di Natale", (i == 0 ? piatti : "Lasagne, panettone, spumante. Lei batte le mani.") + "\n\nIl posto di Anna, vuoto, con la sua foto.",
                new[] { "A tavola, poi la passeggiata" }, _ => Enter(GamePhase.Ending));
        });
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

    void ShowEnding()
    {
        var e = Natale.Decidi(s);
        Blackout();
        UIKit.Choices(Endings.TitoloNero, Endings.Title(e) + "\n\n" + Endings.Body(e, s) + "\n\n" + string.Join("\n", Natale.TgEpilogo(e))
            + "\n\n" + Canolo.Credit, new[] { "Ricomincia" }, _ => Restart());
    }

    // Sfondo nero a schermo intero sotto il menu (va creato prima di UIKit.Choices).
    void Blackout()
    {
        CloseBlackout();
        blackout = UIKit.Panel(UIKit.Ensure().Canvas.transform, Color.black);
        UIKit.Place((RectTransform)blackout.transform, Vector2.zero, Vector2.one);
    }

    void CloseBlackout() { if (blackout != null) Destroy(blackout); }
}
