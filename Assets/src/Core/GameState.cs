using System;
using System.Collections.Generic;

public enum GamePhase { Morning, ShopMorning, Lunch, ShopAfternoon, Evening, Bar, Night, Ending }

/// <summary>
/// Stato della partita, logica pura. Unico punto di verità condiviso dai sistemi.
/// Creato da GameBootstrap (Unity) o dai test.
/// </summary>
public class GameState
{
    public static GameState Current;

    public const int LastDay = Natale.UltimoGiorno;
    public ParametriMese Par = new ParametriMese();
    public int Seed;
    /// <summary>Passo della missione Don Mario + Vittorio: vedi Discorsi.AlleanzaPronta e seguenti.</summary>
    public int Alleanza;
    public int Day = 1;
    public GamePhase Phase = GamePhase.Morning;
    public Economy Money;
    public Random Rng;

    public Villager Protagonist;
    public Villager Daughter;
    public List<Villager> Villagers = new List<Villager>(); // paesani, esclusi protagonista e figlia

    /// <summary>Prodotti in vendita stasera nel negozio (id → pezzi). Aggiornato dal negozio.</summary>
    public Dictionary<string, int> Stock = new Dictionary<string, int>();
    /// <summary>Ordini al camion, consegnati la mattina dopo (id → pezzi).</summary>
    public Dictionary<string, int> PendingOrder = new Dictionary<string, int>();

    /// <summary>Listino della bottega, deciso con la prezzatrice (id → lire).</summary>
    public Dictionary<string, int> Prices = new Dictionary<string, int>();
    public Cassa Cassa = new Cassa();
    public Botteghe Botteghe = new Botteghe();
    public int PriceFor(Product p) => Prices.TryGetValue(p.Id, out int lire) ? lire : p.BasePrice;

    public HashSet<string> Clues = new HashSet<string>();   // indizi raccolti ("tv_day2", "consp_truck", ...)
    public int SymbolFragments;                              // pezzi della scritta (servono per decifrare)
    public const int FragmentsToDecode = 5;
    public bool MetConspiracist;
    public bool PrologoVisto;                                // lo mette il prologo «Anna»
    public int IndustrialSoldTotal, NaturalSoldTotal;
    public int NightsDaughterAlone;                          // sere al bar lasciandola sola

    public event Action<GamePhase> PhaseChanged;
    public event Action<Villager> VillagerTaken;
    public event Action<string> Message;                     // notifica a schermo
    /// <summary>Il giocatore ha finito l'attività della fase (es. esce dal bar). GameFlow passa alla fase dopo.</summary>
    public event Action AdvanceRequested;
    /// <summary>Inizio notte, prima di MarkRules.ApplyDay: chi deve aggiungere cosa si è mangiato oggi lo fa qui.</summary>
    public event Action DayEnding;

    public GameState(int seed, int startingSavings)
    {
        Seed = seed;
        Rng = new Random(seed);
        Money = new Economy(startingSavings);
    }

    public void SetPhase(GamePhase p) { Phase = p; PhaseChanged?.Invoke(p); }
    public void RaiseTaken(Villager v) => VillagerTaken?.Invoke(v);
    public void Say(string msg) => Message?.Invoke(msg);
    public void RequestAdvance() => AdvanceRequested?.Invoke();
    public void RaiseDayEnding() => DayEnding?.Invoke();

    // Due portate per la cena preparata in casa, un pasto confezionato per l'alternativa rapida.
    public void FamilyDinner(FoodKind food)
    {
        int portions = food == FoodKind.Natural ? 2 : 1;
        for(int i=0;i<portions;i++)
        {
            Daughter.EatenToday.Add(food);
            Protagonist.EatenToday.Add(food);
        }
    }

    public Villager Find(string id) => Villagers.Find(v => v.Id == id);
    public IEnumerable<Villager> Everyone()
    {
        yield return Protagonist;
        yield return Daughter;
        foreach (var v in Villagers) yield return v;
    }
}
