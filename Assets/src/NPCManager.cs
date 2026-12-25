using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Clienti del negozio: ogni tanto entra un paesano non preso, gira tra gli scaffali, prende i prodotti
/// che gli piacciono (secondo le sue abitudini) se il prezzo è accettabile, fa la fila e paga alla cassa.
/// Movimento a waypoint (niente NavMesh). Contiene anche Customer e CashRegister.
/// </summary>
public class NPCManager : MonoBehaviour
{
    public readonly List<Customer> Queue = new List<Customer>();   // [0] = primo alla cassa
    public readonly List<Customer> Active = new List<Customer>();
    readonly HashSet<string> seen = new HashSet<string>();         // chi è già venuto in questa fase
    string seenKey = "";
    readonly List<(float x, float z)> people = new List<(float x, float z)>();
    float nextSpawn;
    bool registerReady;
    int trackedDay;
    internal int complaintsToday;
    int complaintsYesterday;
    void Start() => complaintsToday = MorningSave.Loaded?.complaints ?? 0;
    public void RegisterComplaint() => complaintsToday++;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(NPCManager)).AddComponent<NPCManager>();

    /// <summary>Negozio aperto ai clienti: fase di negozio e apertura attiva.</summary>
    public static bool Open
    {
        get
        {
            var s = GameState.Current;
            return s != null && GlobalConfig.Instance != null && GlobalConfig.Instance.isShopOpen
                && (s.Phase == GamePhase.ShopMorning || s.Phase == GamePhase.ShopAfternoon);
        }
    }

    public static float R() => (float)GameState.Current.Rng.NextDouble();
    public static int RInt(int min, int max) => GameState.Current.Rng.Next(min, max);

    void Update()
    {
        if (!registerReady && WorldAnchors.Register != null)
        {
            registerReady = true;
            gameObject.AddComponent<TillDrawer>();
            var go = WorldAnchors.Register.gameObject;
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>().isTrigger = true;
            go.AddComponent<CashRegister>().mgr = this;
            // dal lato banco l'unico collider che il raggio vede è la cassa: anche lei batte lo scontrino (il trigger davanti è coperto dal cliente stesso)
            var cassa = go.transform.parent != null ? go.transform.parent.Find("Ostacolo3") : null;
            if (cassa != null && cassa.GetComponent<CashRegister>() == null) cassa.gameObject.AddComponent<CashRegister>().mgr = this;
        }

        SwingDoorFor();
        if (!Open) { nextSpawn = 0; return; }
        if (UIKit.MenuOpen) return;
        var cfg = GlobalConfig.Instance;
        int day = GameState.Current.Day;
        if (day != trackedDay) { trackedDay = day; complaintsYesterday = complaintsToday; complaintsToday = 0; }
        if (nextSpawn == 0) nextSpawn = Time.time + 3f;
        if (Time.time < nextSpawn) return;
        float footfall = PriceRules.FootfallFactor(complaintsYesterday, cfg.gossipPerComplaint, cfg.gossipMaxPenalty);
        nextSpawn = Time.time + Mathf.Lerp(cfg.customerSpawnMin, cfg.customerSpawnMax, R()) / Mathf.Max(0.1f, footfall);
        TrySpawn(cfg);
    }

    Transform door;     // anta del modello porta_vetro, col cardine nell'origine
    float doorOpen;

    /// <summary>La porta a vetri si apre verso l'interno finché un cliente è sul vano: nessuno la attraversa chiusa.</summary>
    void SwingDoorFor()
    {
        if (!door)
        {
            var shop = GameObject.Find("Negozio");
            door = shop ? shop.transform.Find("porta_vetro") : null;
            if (!door) return;
        }
        bool passing = Active.Exists(c => c && Mathf.Abs(c.transform.position.z) < 1.7f && Mathf.Abs(c.transform.position.x - WorldAnchors.ShopSpawn.position.x) < .8f);
        float target = passing ? 1 : 0;
        if (doorOpen == target) return;
        doorOpen = Mathf.MoveTowards(doorOpen, target, Time.deltaTime * 6);
        door.localRotation = Quaternion.Euler(0, 90 * doorOpen, 0);
    }

    void TrySpawn(GlobalConfig cfg)
    {
        var s = GameState.Current;
        if (WorldAnchors.ShopEntrance == null || Active.Count >= cfg.maxCustomersInShop) return;
        if (VillageDay.Seen(WorldAnchors.ShopEntrance.position)) return; // il cliente non compare sotto gli occhi
        VillageDay.Others(null, people);
        var door = WorldAnchors.ShopEntrance.position;
        if (Precedenza.Taken(door.x, door.z, people)) return; // sulla porta c'è già qualcuno
        string key = s.Day + "/" + s.Phase;
        if (key != seenKey) { seenKey = key; seen.Clear(); }

        var candidates = s.Villagers.FindAll(v => !v.Taken && !seen.Contains(v.Id) && !VillageDay.Watched(v.Id) && !Active.Exists(c => c.V == v));
        if (candidates.Count == 0) return;
        var villager = candidates[RInt(0, candidates.Count)];
        seen.Add(villager.Id);
        Active.Add(Customer.Create(villager, this));
        VillageSound.ShopBell();
    }
}

/// <summary>Un cliente. Salutabile con E.</summary>
public class Customer : Interactable
{
    public Villager V;
    public bool Paid;
    public int Due
    {
        get { int sum=0; foreach(var item in basket) sum+=item.assignedPrice; return sum; }
    }
    NPCManager mgr;
    readonly List<ShopItem> basket = new List<ShopItem>();
    bool leaving;
    bool refusedForPrice;
    readonly HashSet<string> refused = new HashSet<string>(); // ciò che ha trovato caro non lo riprova
    float groundY;
    readonly ShopRoute route = new ShopRoute();
    readonly List<(float x, float z)> people = new List<(float x, float z)>();
    Vector3? spot;      // punto davanti allo scaffale prenotato
    float waited, ghost;

    public override string Prompt => TillDrawer.ChangeFor(this) ?? $"Saluta {V.Name}";

    static readonly (string role, string[] lines)[] Quips =
    {
        ("parroc", new[] { "Il Signore provvede. Lei ci metta il resto.", "Dio vede tutto, anche lo scontrino." }),
        ("macell", new[] { "Oggi la carne la compro io, per cambiare.", "Mi sento forte come un toro." }),
        ("bar", new[] { "Stasera passo da me, il caffè lo faccio meglio io.", "Il bancone non si pulisce da solo." }),
        ("oste", new[] { "Il vino non lo prendo qui, non si offenda.", "Stasera chiudo tardi, come sempre." }),
        ("piant", new[] { "Le mie piante stanno meglio dei miei clienti.", "Qui dentro manca un po' di verde." }),
    };
    static readonly string[] Complaints =
    {
        "Ma siamo matti? Con queste lire una volta ci facevo la spesa della settimana!",
        "Prezzi da Milano, qui! Me ne vado dal Bepi.",
        "Roba da ladri. Lo dico a tutto il paese!",
        "Con questi prezzi mi tocca polenta anche a Natale.",
    };
    static readonly string[] Generic = { "Buona giornata.", "Strana aria, oggi.", "Si sente il freddo, eh?" };

    string Quip()
    {
        if (V.HasVisibleMark && NPCManager.R() < 0.25f) return "Mi guardi strano... ho qualcosa in faccia?";
        string role = (V.Role ?? "").ToLowerInvariant();
        foreach (var q in Quips)
            if (role.Contains(q.role)) return q.lines[NPCManager.RInt(0, q.lines.Length)];
        return Generic[NPCManager.RInt(0, Generic.Length)];
    }

    internal void Say(string text) => UIKit.Toast($"{V.Name}: \"{text}\"", 3f);

    public override void Interact()
    {
        if (TillDrawer.HandChange(this)) return;
        string s = $"{V.Name}, {V.Role}.";
        if (V.HasVisibleMark) s += " Ha un segno sulla fronte.";
        UIKit.Toast($"{s}\n\"{Quip()}\"", 4f);
    }

    public static Customer Create(Villager v, NPCManager mgr)
    {
        var entrance = WorldAnchors.ShopEntrance;
        var root = new GameObject("Cliente " + v.Name);
        root.transform.position = entrance.position;
        var c = root.AddComponent<Customer>();
        c.V = v; c.mgr = mgr; c.groundY = entrance.position.y;

        VillageFigure.Build(root,v);
        root.GetComponent<CapsuleCollider>().isTrigger = false; // il giocatore non ci passa attraverso
        c.StartCoroutine(c.Run());
        return c;
    }

    void OnDestroy() { if (mgr != null) { mgr.Queue.Remove(this); mgr.Active.Remove(this); } }

    void Update()
    {
        // negozio chiuso mentre è dentro: rimette a posto la spesa ed esce
        if (!leaving && !NPCManager.Open)
        {
            StopAllCoroutines();
            ReturnBasket();
            StartCoroutine(Leave());
        }
    }

    // --- movimento ---

    void Step(Vector3 p)
    {
        var target = route.Next(transform.position,new Vector3(p.x,groundY,p.z));
        var from = transform.position;
        if ((target - from).sqrMagnitude < 1e-4f) return;
        VillageDay.Others(transform, people);
        if (ghost > 0)
        {
            ghost -= Time.deltaTime;
            people.Clear();
            if (WorldAnchors.Player != null) people.Add((WorldAnchors.Player.position.x, WorldAnchors.Player.position.z)); // mai attraverso il giocatore
        }
        float x = from.x, z = from.z;
        if (!Precedenza.Step(ref x, ref z, target.x, target.z, GlobalConfig.Instance.customerSpeed * Time.deltaTime, people, ShopRoute.Free))
        {
            float before = waited;
            waited += Time.deltaTime;
            if (before < 1 && waited >= 1) route.Avoid(people.ToArray()); // prova a girare dall'altra parte
            if (waited > 6) { waited = 0; ghost = 1.5f; }                 // ultima risorsa: mai in stallo
            return;
        }
        waited = 0;
        var next = new Vector3(x, groundY + Doorstep(z), z);
        if (next != from) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(x - from.x, 0, z - from.z)), 10f * Time.deltaTime);
        transform.position = next;
    }

    // i gradini visibili davanti alla porta (bottega_esterno, senza collider): quote misurate sul modello
    static float Doorstep(float z) => z < -2.4f || z > 1 ? 0 : z < -.65f ? .04f : z < -.35f ? .1f : z < 0 ? .08f : .02f;

    bool Near(Vector3 p, float dist) => new Vector2(p.x - transform.position.x, p.z - transform.position.z).magnitude < dist;

    IEnumerator Walk(Vector3 p, float limit = float.PositiveInfinity)
    {
        for (float end = Time.time + limit; !Near(p, 0.2f) && Time.time < end;) { Step(p); yield return null; }
    }

    /// <summary>Uno scaffale che nessun altro ha prenotato (e in cui non si sta addosso a nessuno).</summary>
    Vector3? FreeSpot(Transform[] spots)
    {
        int first = NPCManager.RInt(0, spots.Length);
        for (int i = 0; i < spots.Length; i++)
        {
            var p = spots[(first + i) % spots.Length].position;
            if (!mgr.Active.Exists(c => c != this && c.spot is Vector3 other && Vector3.Distance(other, p) < .65f)) return p;
        }
        return null;
    }

    Vector3 QueuePos(int i)
    {
        var q = WorldAnchors.QueuePoints;
        if (q != null && q.Length > 0)
        {
            var p = q[Mathf.Min(i, q.Length - 1)].position;
            p.x = Mathf.Min(p.x, 2.45f); // il terzo in fila non chiude la corsia accanto
            return p;
        }
        var r = WorldAnchors.Register;
        return r != null ? r.position - r.forward * (1f + i * 0.8f) : transform.position;
    }

    /// <summary>È il primo in fila e sta davanti alla cassa.</summary>
    public bool AtFront => mgr.Queue.Count > 0 && mgr.Queue[0] == this && Near(QueuePos(0), 1f);

    // --- comportamento ---

    IEnumerator Run()
    {
        var cfg = GlobalConfig.Instance;
        var spots = WorldAnchors.ShelfSpots;
        if (WorldAnchors.ShopSpawn != null) yield return Walk(WorldAnchors.ShopSpawn.position); // prima dal varco della porta, non attraverso il muro
        if (spots != null && spots.Length > 0)
        {
            int visits = Mathf.Min(spots.Length, NPCManager.RInt(1, 4));
            for (int i = 0; i < visits; i++)
            {
                spot = FreeSpot(spots);
                if (spot == null) continue;
                yield return Walk(spot.Value, 20f); // se non ci arriva lascia perdere quello scaffale
                if (!Near(spot.Value, .6f)) continue;
                yield return new WaitForSeconds(1f + NPCManager.R() * 1.5f);
                TryBuy(cfg);
            }
        }

        if (basket.Count == 0 && refusedForPrice)
        {
            mgr.RegisterComplaint();
            Say(Complaints[NPCManager.RInt(0, Complaints.Length)]);
            yield return Leave();
            yield break;
        }
        if (basket.Count == 0) { Say("Oggi non c'è niente che mi serva."); yield return Leave(); yield break; }
        if (mgr.Queue.Count >= cfg.maxQueueSize) { Say("Troppa gente, torno dopo."); ReturnBasket(); yield return Leave(); yield break; }

        spot = null;
        mgr.Queue.Add(this);
        float patience = cfg.maxWaitTimeInQueue * 60f / Mathf.Max(1f, cfg.timeScale); // minuti di gioco -> secondi reali
        float t0 = Time.time;
        while (!Paid)
        {
            Step(QueuePos(mgr.Queue.IndexOf(this)));
            // chi è dietro aspetta finché alla cassa si conta; il primo ha il tempo di farsi servire
            if (TillDrawer.Busy && !AtFront) t0 += Time.deltaTime;
            if (Time.time - t0 > patience + (AtFront ? cfg.attesaAllaCassa : 0f))
            {
                Say("Non ho tempo da perdere!");
                ReturnBasket();
                yield return Leave();
                yield break;
            }
            yield return null;
        }
        yield return Leave();
    }

    IEnumerator Leave()
    {
        leaving = true;
        spot = null;
        mgr.Queue.Remove(this);
        if (WorldAnchors.ShopSpawn != null) yield return Walk(WorldAnchors.ShopSpawn.position);
        yield return Walk(WorldAnchors.ShopEntrance.position);
        // in vista: prosegue sul marciapiede invece di svanire (al massimo mezzo minuto)
        float side = WorldAnchors.Player != null && WorldAnchors.Player.position.x > transform.position.x ? -1f : 1f;
        if (VillageDay.Seen(transform.position)) // prima oltre i tavolini davanti alla bottega
            yield return Walk(new Vector3(transform.position.x, groundY, -3.35f), 10f);
        for (float end = Time.time + 30f; Time.time < end && VillageDay.Seen(transform.position);)
        {
            Step(transform.position + Vector3.right * side);
            yield return null;
        }
        Destroy(gameObject);
    }

    /// <summary>Sceglie un prodotto in vendita (pesato sulle abitudini) e lo prende se il prezzo è giusto.</summary>
    void TryBuy(GlobalConfig cfg)
    {
        var pool = ShopItem.All.FindAll(i => ShopStock.OnSale(i) && !refused.Contains(i.productId));
        var near = pool.FindAll(i => Near(i.transform.position, 4f));
        if (near.Count > 0) pool = near; // ponytail: se gli scaffali sono lontani dai punti ripiega su tutto il negozio
        if (pool.Count == 0) return;

        float total = 0;
        foreach (var i in pool) total += Weight(i, cfg);
        if (total <= 0) return;
        float r = NPCManager.R() * total;
        ShopItem pick = pool[pool.Count - 1];
        foreach (var i in pool) { r -= Weight(i, cfg); if (r <= 0) { pick = i; break; } }

        float habits = 0;
        foreach (var h in V.Habits.Values) habits += h;
        V.Habits.TryGetValue(pick.Product.Kind, out float habit);
        if (NPCManager.R() >= Scorte.Domanda(pick.assignedPrice, pick.Product, pick.Freschezza,
                habits > 0 ? habit / habits : 0, cfg.priceFreeMargin, cfg.priceZeroAt))
        {
            refused.Add(pick.productId);
            refusedForPrice = true; // se esce senza niente si lamenta (vedi Run)
            return;
        }
        pick.gameObject.SetActive(false); // nel carrello: sparisce dallo scaffale e dallo stock
        basket.Add(pick);
        ShopStock.Refresh();
    }

    float Weight(ShopItem i, GlobalConfig cfg) =>
        (V.Habits.TryGetValue(i.Product.Kind, out float w) ? Mathf.Max(0f, w) : 0.1f)
        * PriceRules.DiscountWeight(i.assignedPrice, i.Product.BasePrice, cfg.discountWeightBonus);

    void ReturnBasket()
    {
        foreach (var i in basket)
            if (i != null)
            {
                i.gameObject.SetActive(true);
                // il listino può essere cambiato mentre il pezzo era nel carrello
                if (i.Freschezza == Freschezza.Buono) i.SetPrice(GameState.Current.PriceFor(i.Product));
            }
        basket.Clear();
        ShopStock.Refresh();
    }

    /// <summary>Alla cassa: incassa, la spesa finisce nella dieta del cliente.</summary>
    public void Pay()
    {
        var s = GameState.Current;
        if(Paid) return;
        int tot = 0;
        foreach (var i in basket)
        {
            tot += i.assignedPrice;
            var kind = i.Product.Kind;
            V.EatenToday.Add(kind);
            if (kind == FoodKind.Natural) s.NaturalSoldTotal++; else s.IndustrialSoldTotal++; // alcol e fumo = industriale
            Destroy(i.gameObject);
        }
        basket.Clear();
        tot = Cassa.Arrotonda(tot);
        s.Money.Earn(tot);
        Paid = true;
        ShopStock.Refresh();
        UIKit.Toast($"{V.Name} paga {HUD.Lire(tot)} lire.\n«{Quip()}»", 4f);
    }
}

/// <summary>La cassa: il primo in fila paga.</summary>
public class CashRegister : Interactable
{
    public NPCManager mgr;
    TillDrawer Till => mgr.GetComponent<TillDrawer>();
    public override string Prompt => Till.Prompt;
    public override void Interact() => Till.Use();
}
