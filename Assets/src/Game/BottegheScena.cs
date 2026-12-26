using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Panificio, macelleria, fioraia, chiesa e setta (ChiesaScena.cs), banco del chiosco e tavolo in trattoria.
/// Costruito a runtime (non entra nel mondo cotto): stanze oltre il Terrain come il bar, porte e insegne in strada.
/// Le regole stanno in Core/Botteghe.cs.
/// </summary>
public sealed partial class BottegheScena : MonoBehaviour
{
    class Stanza
    {
        public string id, nome;
        public Interni dati;
        public Vector3 origine;
        public Transform root, comparsa, uscita, vivi; // vivi: persone e merce, rifatti quando cambiano
        public Light[] luci;
        public GameObject lampione;
        public TextMesh cartello;
        public string firma;

        public Vector3 Qui(string punto) => origine + dati[punto].pos;
        public Quaternion Verso(string punto) => Quaternion.Euler(0, dati[punto].yaw, 0);
        public bool Contiene(Vector3 p) => p.x > origine.x - 1 && p.x < origine.x + dati.larghezza + 1;
    }

    readonly List<Stanza> stanze = new List<Stanza>();
    static readonly Color Calda = new Color(1f, .86f, .62f), Legno = new Color(.4f, .27f, .15f), Pietra = new Color(.55f, .53f, .48f);
    /// <summary>L'id della stanza di bottega in cui si trova il giocatore.</summary>
    public static string Qui { get; private set; }
    float prossimo;
    AudioSource insegnaSonora;

    static GameState S => GameState.Current;
    static float Ora => GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f;
    static int Giorno => GlobalConfig.Instance.currentDayOfWeek;
    static PlayerInteraction Mani => WorldAnchors.Player.GetComponent<PlayerInteraction>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject("Botteghe").AddComponent<BottegheScena>();

    void Start()
    {
        S.Botteghe.Seme = GlobalConfig.Instance.villageSeed;
        S.Botteghe.PrimoGiorno = GlobalConfig.Instance.startDayOfWeek;
        bool paese = GameObject.Find("Area giocabile");
        if (!paese) Debug.LogWarning("Botteghe: manca il paese (Area giocabile), niente porte in strada.");

        // porte in strada: -z locale guarda fuori dalla facciata. Macelleria e fioraia sono le case 47 e 45 di canolo_nuova.json.
        var chiesa = Crea(Botteghe.Chiesa, "La chiesa", 3300, 8, 14, 6, new Color(.8f, .76f, .66f), new Color(.4f, .38f, .34f));
        var forno = Crea(Botteghe.Panificio, "Il forno da Rosa", 3400, 5, 4.5f, 3, new Color(.88f, .79f, .55f), new Color(.45f, .3f, .22f));
        var carne = Crea(Botteghe.Macelleria, "La macelleria", 3500, 5, 4.5f, 3, new Color(.82f, .82f, .8f), new Color(.35f, .2f, .18f));
        var fiori = Crea(Botteghe.Fioraia, "La fioraia", 3600, 5, 4.5f, 3, new Color(.7f, .76f, .62f), new Color(.34f, .3f, .24f));
        ArredaChiesa(chiesa);
        var setta = Crea(Botteghe.Setta, "La sede della setta", 3700, 10, 12, 4, new Color(.82f, .82f, .8f), new Color(.42f, .42f, .42f));
        ArredaSetta(setta);

        if (!paese) return;
        Porta(chiesa, 111.75f, -31.1f, 90);
        Porta(forno, 119.08f, -124.74f, 317.1f);
        var t = Porta(carne, -74.50f, -12.86f, 168.6f);
        Facciata(t, "MACELLERIA  ROCCO", new Color(.45f, .1f, .08f), 1.25f, "carne_paese", "prosciutto");
        t = Porta(fiori, 82.60f, 3.55f, 346.1f);
        Facciata(t, "PIANTE E FIORI  ASSUNTA", new Color(.16f, .3f, .2f), -1.6f, "ortaggi", "erbe");
        // il capannone lungo a nord del viale (casa 105, modello b962648342a): grande, spoglio, insegna fatta a mano
        t = Porta(setta, -7.16f, 31.06f, 357.6f);
        CounterTools.Part(t, "Lenzuolo", new Vector3(5.9f, 3.1f, -.08f), new Vector3(3.2f, .8f, .03f), new Color(.86f, .84f, .78f));
        var scritta = CounterTools.Display(t, new Vector3(5.95f, 3.08f, -.11f), .052f);
        scritta.color = new Color(.45f, .06f, .04f);
        scritta.transform.localRotation = Quaternion.Euler(0, 0, -2.5f); // storta, dipinta a mano
        scritta.text = BottegheTesti.SettaNome.ToUpper();
        BancoChiosco();
        TavoloTrattoria();
        // la sera il ballabile si sente dalla strada
        var fuori = stanze.Find(x => x.id == Botteghe.Setta).uscita;
        insegnaSonora = fuori.gameObject.AddComponent<AudioSource>();
        insegnaSonora.clip = Brano();
        insegnaSonora.loop = true;
        insegnaSonora.playOnAwake = false;
        insegnaSonora.spatialBlend = 1;
        insegnaSonora.rolloffMode = AudioRolloffMode.Linear;
        insegnaSonora.minDistance = 3;
        insegnaSonora.maxDistance = 35;
        insegnaSonora.volume = .35f;
        Suono.Instrada(insegnaSonora, Canale.Musica).ignoreListenerPause = true;
        fuori.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2500; // da fuori arriva senza acuti
    }

    // ---------------------------------------------------------------- stanze

    Stanza Crea(string id, string nome, float x, float w, float d, float h, Color muro, Color suolo)
    {
        var s = new Stanza { id = id, nome = nome, origine = new Vector3(x, 0, 0), dati = Interni.Leggi(id, w, d, h) };
        var dati = s.dati;
        var p = s.root = WorldBuilder.Group(nome, transform);
        WorldBuilder.Room(p, x, 0, x + dati.larghezza, dati.profondita, dati.altezza, x + dati.porta, muro, suolo);
        var modello = WorldBuilder.Model(id + "_interno", p, s.origine);
        if (modello == null)
        {
            Debug.Log($"Botteghe: manca il modello {id}_interno, stanza con primitive.");
            if (id != Botteghe.Chiesa && id != Botteghe.Setta) WorldBuilder.Box("Bancone", p, s.Qui("banco"), new Vector3(3, 1, .6f), Legno);
        }
        foreach (var b in dati.collisioni) WorldBuilder.Block("Arredo", p, s.origine + b.center, b.size);

        var luci = dati.luci.Select(l => WorldBuilder.Lamp(p, s.origine + l.pos, Calda, l.intensita, l.raggio)).ToList();
        if (luci.Count == 0)
            for (float z = 2.2f; z < dati.profondita; z += 5)
                luci.Add(WorldBuilder.Lamp(p, s.origine + new Vector3(dati.larghezza / 2, dati.altezza - .4f, z), Calda));
        s.luci = luci.ToArray();

        s.comparsa = Punto("Comparsa", p, s.origine + dati.comparsa.pos, dati.comparsa.yaw);
        s.vivi = WorldBuilder.Group("Vivi", p);
        var porta = WorldBuilder.Group("Porta di uscita", p);
        porta.position = s.origine + new Vector3(dati.porta, 0, -.05f);
        var box = WorldBuilder.Box("Anta", porta, porta.position + Vector3.up * 1.1f, new Vector3(1, 2.2f, .1f), Legno);
        var uscita = box.AddComponent<Door>();
        uscita.label = "Esci";
        s.uscita = Punto("Uscita", transform, s.origine, 0); // messa a posto da Porta()
        uscita.target = s.uscita;
        if (modello != null) WorldBuilder.HideBut(p, modello.transform); // collider sì, primitive no
        stanze.Add(s);
        return s;
    }

    static Transform Punto(string nome, Transform p, Vector3 pos, float yaw)
    {
        var t = new GameObject(nome).transform;
        t.SetParent(p);
        t.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        return t;
    }

    static float Suolo(Vector3 p) => VillageDay.Ground(p.x, p.z, Canolo.GroundAt(p.x, p.z));

    // ---------------------------------------------------------------- strada

    Transform Porta(Stanza s, float x, float z, float yaw)
    {
        var t = WorldBuilder.Group("Ingresso " + s.id, transform);
        t.rotation = Quaternion.Euler(0, yaw, 0);
        var fuori = new Vector3(x, 0, z) + t.rotation * new Vector3(0, 0, -1.4f);
        fuori.y = Suolo(fuori) + .05f;
        t.position = new Vector3(x, fuori.y - .05f, z);
        s.uscita.SetPositionAndRotation(fuori, Quaternion.Euler(0, yaw + 180, 0));

        var spot = CounterSpot.Add(t, new Vector3(0, 1.3f, -.22f), new Vector3(1.3f, 2.6f, .25f),
            () => Aperto(s) ? "Entra: " + s.nome.ToLower() : "Chiuso: leggi il cartello",
            () =>
            {
                var luogo = s.id == Botteghe.Chiesa ? Luogo.Chiesa : s.id == Botteghe.Setta ? Luogo.ExCinema : Luogo.Fuori;
                var no = Giornata.Rifiuto(S, luogo, PerMano.Tenuta);
                if (no != null) UIKit.Toast(no);
                else if (Aperto(s)) Door.TeleportPlayer(s.comparsa);
                else { Suono.Fai("porte/chiusa", t.position + Vector3.up, 1, 6); UIKit.Toast(Botteghe.Preso(S, s.id) ? BottegheTesti.Buio : BottegheTesti.Chiuso(s.nome, Botteghe.OrariScritti(S, s.id, Giorno))); }
            });
        spot.ConOggetto = true;

        CounterTools.Part(t, "Cartello", new Vector3(0, 1.75f, -.3f), new Vector3(.62f, .3f, .03f), BottegaUI.Paper);
        s.cartello = CounterTools.Display(t, new Vector3(0, 1.75f, -.33f), .011f);
        var luce = WorldBuilder.Lamp(t, t.TransformPoint(new Vector3(0, 2.4f, -.7f)), Calda, .8f, 4);
        s.lampione = luce.gameObject;
        return t;
    }

    // per la Novena la chiesa resta aperta anche dopo il rosario
    static bool Aperto(Stanza s) => Botteghe.Aperto(S, s.id, Giorno, Ora)
        || s.id == Botteghe.Chiesa && S.Phase == GamePhase.Evening && S.Day < GameState.LastDay;

    // Insegna, tenda e vetrina per le due case diventate bottega.
    void Facciata(Transform t, string nome, Color tinta, float vetrinaX, params string[] mostra)
    {
        CounterTools.Part(t, "Insegna", new Vector3(0, 3.05f, -.08f), new Vector3(2.5f, .44f, .06f), tinta);
        var titolo = CounterTools.Display(t, new Vector3(0, 3.05f, -.12f), .014f);
        titolo.color = BottegaUI.Paper;
        titolo.text = nome;
        var tenda = CounterTools.Part(t, "Tenda", new Vector3(0, 2.68f, -.42f), new Vector3(2.2f, .05f, .75f), tinta);
        tenda.localRotation = Quaternion.Euler(-16, 0, 0);
        CounterTools.Part(t, "Cornice", new Vector3(vetrinaX, 1.45f, -.04f), new Vector3(1.24f, 1.24f, .06f), Legno);
        CounterTools.Part(t, "Vetro", new Vector3(vetrinaX, 1.45f, -.08f), new Vector3(1.1f, 1.1f, .02f), new Color(.16f, .2f, .22f));
        CounterTools.Part(t, "Davanzale", new Vector3(vetrinaX, .84f, -.18f), new Vector3(1.3f, .05f, .24f), Legno);
        for (int i = 0; i < 3; i++)
        {
            var g = ProductLook.Build(Catalog.Get(mostra[i % mostra.Length]), t.TransformPoint(new Vector3(vetrinaX - .38f + .38f * i, .87f, -.18f)));
            foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
            g.transform.rotation = t.rotation;
            g.transform.SetParent(t, true);
        }
    }

    // ---------------------------------------------------------------- aggiornamento

    void Update()
    {
        if (!WorldAnchors.Player) return;
        Moneta();
        bool richiamo = Giornata.Serale(S.Phase) && S.Day >= Fede.GiornoApertura && WorldAnchors.Player.position.x < 3000;
        if (insegnaSonora && insegnaSonora.isPlaying != richiamo) { if (richiamo) insegnaSonora.Play(); else insegnaSonora.Stop(); }
        if (Time.unscaledTime < prossimo) return;
        prossimo = Time.unscaledTime + .5f;
        float ora = Ora;
        Qui = null;
        foreach (var s in stanze)
        {
            bool preso = s.id != Botteghe.Chiesa && Botteghe.Preso(S, s.id); // la setta non ha negoziante: mai
            foreach (var l in s.luci) l.enabled = !preso;
            if (s.cartello)
            {
                bool aperto = Aperto(s);
                s.cartello.text = aperto ? "APERTO" : "CHIUSO";
                s.cartello.color = aperto ? new Color(.1f, .35f, .15f) : new Color(.55f, .1f, .08f);
                s.lampione.SetActive(aperto);
            }
            if (s.Contiene(WorldAnchors.Player.position)) Qui = s.id;
            if (s.id == Botteghe.Chiesa) Organo(s, s.Contiene(WorldAnchors.Player.position) && Botteghe.Messa(S, Giorno, ora) && !Botteghe.Preso(S, Botteghe.Chiesa));
            if (s.id == Botteghe.Setta) Musica(s.Contiene(WorldAnchors.Player.position) && Botteghe.Festa(S, Giorno, ora));
            if (s.Contiene(WorldAnchors.Player.position)) Riempi(s, ora);
            else if (s.firma != null) { Svuota(s.vivi); s.firma = null; }
        }
    }

    static void Svuota(Transform t)
    {
        foreach (Transform c in t) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
    }

    void Riempi(Stanza s, float ora)
    {
        bool novena = s.id == Botteghe.Chiesa && NovenaScena.InCorso; // in chiesa c'è già la gente della Novena
        var gente = S.Botteghe.Turni(S, ora).Where(t => !novena && t.Luogo == s.id && Libero(t.Who)).ToList();
        var banco = Botteghe.Banco(s.id);
        var rimasti = banco.Select(m => S.Botteghe.Rimasti(S, s.id, m.Id, ora)).ToArray();
        bool aperto = Aperto(s);
        string firma = S.Day + "|" + aperto + "|" + string.Join(",", gente.Select(t => t.Who)) + "|" + string.Join(",", rimasti)
            + "|" + (s.id == Botteghe.Chiesa ? FirmaChiesa(ora) : s.id == Botteghe.Setta ? FirmaSetta(ora) : "");
        if (firma == s.firma) return;
        s.firma = firma;
        Svuota(s.vivi);

        int clienti = 0, fedeli = 0;
        bool festa = s.id == Botteghe.Setta && Botteghe.Festa(S, Giorno, ora);
        foreach (var turno in gente)
        {
            var v = S.Find(turno.Who);
            if (turno.Ruolo == Ruolo.Negoziante)
            {
                string punto = s.id != Botteghe.Chiesa ? "negoziante" : Botteghe.Messa(S, Giorno, ora) ? "ambone" : "altare";
                Persona(s, v, s.Qui(punto), s.Verso(punto), s.id == Botteghe.Chiesa ? Gesture.Prega : Gesture.Serve, false, () => Parla(s, v));
            }
            else if (turno.Ruolo == Ruolo.Cliente)
                Persona(s, v, s.Qui("cliente") + Vector3.right * .7f * clienti++, s.Verso("cliente"), Gesture.Borsa, false,
                    () => UIKit.Toast(v.Name + ": " + BottegheTesti.Cliente(Story.Act(S.Day))));
            else if (festa) Invitato(s, v, fedeli++);
            else
            {
                string punto = $"{(s.id == Botteghe.Setta ? "sedia" : "panca")}_{1 + fedeli / 4}_{1 + fedeli % 4}";
                fedeli++;
                Persona(s, v, s.Qui(punto), s.Verso(punto), s.id == Botteghe.Setta ? Gesture.Parla : Gesture.Prega, true,
                    () => UIKit.Toast(v.Name + (s.id == Botteghe.Setta ? " non stacca gli occhi dal predicatore." : " prega a bassa voce.")));
            }
        }

        int posto = 1;
        for (int i = 0; i < banco.Length; i++)
        {
            var p = Catalog.Get(banco[i].Id);
            for (int k = 0; k < Mathf.Min(rimasti[i], 4); k++)
                Pezzo(s, p, s.Qui("merce_" + posto++), rimasti[i]);
        }
        if (s.id == Botteghe.Chiesa) VivaChiesa(s, ora);
        else if (s.id == Botteghe.Setta) VivaSetta(s, ora);
        else if (aperto && !gente.Any(t => t.Ruolo == Ruolo.Negoziante)) UIKit.Toast(BottegheTesti.Assente);
    }

    // niente doppioni: non chi è in strada, in bottega o al bar
    bool Libero(string id)
    {
        if (VillageDay.IsOut(id)) return false;
        var clienti = FindAnyObjectByType<NPCManager>();
        var v = S.Find(id);
        return !BarScene.Has(v) && !(clienti && clienti.Active.Any(c => c && c.V == v));
    }

    static GameObject Persona(Stanza s, Villager v, Vector3 pos, Quaternion rot, Gesture gesto, bool seduto, System.Action parla)
    {
        var go = new GameObject("Paesano_" + v.Id);
        go.transform.SetParent(s.vivi);
        go.transform.SetPositionAndRotation(pos, rot);
        var figura = VillageFigure.Build(go, v);
        figura.Gesto = gesto;
        figura.Seated = seduto;
        var spot = go.AddComponent<CounterSpot>(); // il collider è quello della figura
        spot.Label = () => "Parla con " + v.Name;
        spot.Use = parla;
        return go;
    }

    // ---------------------------------------------------------------- merce

    static int Prezzo(Product p) => Botteghe.Prezzo(p, GlobalConfig.Instance.botteghePrezzoRicarico, GlobalConfig.Instance.botteghePrezzoMinimo);

    void Pezzo(Stanza s, Product p, Vector3 pos, int rimasti)
    {
        var g = ProductLook.Build(p, pos);
        g.transform.SetParent(s.vivi, true);
        var spot = g.AddComponent<CounterSpot>();
        spot.Label = () => Aperto(s) ? $"Compra {p.Name}  ·  L. {HUD.Lire(Prezzo(p))}  ({rimasti} rimasti)" : null;
        spot.Use = () =>
        {
            if (!S.Botteghe.Compra(S, s.id, p.Id, Ora, Prezzo(p))) { UIKit.Toast("Non hai abbastanza lire."); return; }
            var item = ShopItem.Spawn(p, pos);
            g.SetActive(false);
            Mani.GrabItem(item);
            prossimo = 0;
        };
    }

    void Parla(Stanza s, Villager v)
    {
        if (s.id == Botteghe.Chiesa) { ParlaParroco(); return; }
        if (!Parlata.Ingrediente(v.Id, v.Name, () => Banco(s, v))) Banco(s, v);
    }

    void Banco(Stanza s, Villager v)
    {
        var opzioni = new List<string>();
        var fornire = new List<Product>();
        // macellaio e fioraia mandano anche in bottega, poco e più caro del camion
        if (s.id != Botteghe.Panificio)
            foreach (var m in Botteghe.Banco(s.id))
            {
                int n = Mathf.Min(GlobalConfig.Instance.botteghePezziFornitura, S.Botteghe.Rimasti(S, s.id, m.Id, Ora));
                var p = Catalog.Get(m.Id);
                if (n == 0 || !Aperto(s)) continue;
                fornire.Add(p);
                opzioni.Add($"Manda in bottega {n} × {p.Name}  (L. {HUD.Lire(n * Prezzo(p))})");
            }
        opzioni.Add("Saluta");
        UIKit.Choices(v.Name, BottegheTesti.Saluto(v.Id, Story.Act(S.Day)), opzioni.ToArray(), i =>
        {
            if (i < fornire.Count) Fornisci(s, fornire[i]);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    void Fornisci(Stanza s, Product p)
    {
        int n = Mathf.Min(GlobalConfig.Instance.botteghePezziFornitura, S.Botteghe.Rimasti(S, s.id, p.Id, Ora));
        var posti = new List<Vector3>();
        Physics.SyncTransforms();
        int slot = 0;
        while (posti.Count < n && WorldAnchors.StoreroomDrop && TruckOrders.FreeSlot(WorldAnchors.StoreroomDrop.position, ref slot, out var pos)) posti.Add(pos);
        if (posti.Count == 0) { UIKit.Toast("In magazzino non c'è posto."); return; }
        if (!S.Botteghe.Compra(S, s.id, p.Id, Ora, Prezzo(p), posti.Count)) { UIKit.Toast("Non hai abbastanza lire."); return; }
        foreach (var pos in posti) ShopItem.Spawn(p, pos).SetPrice(S.PriceFor(p));
        UIKit.Toast($"{posti.Count} × {p.Name} in magazzino.");
        prossimo = 0;
    }

    // ---------------------------------------------------------------- chiosco e trattoria

    void BancoChiosco()
    {
        var spot = VillageRoutine.Spots["banco"];
        var t = WorldBuilder.Group("Banco del chiosco", transform);
        var pos = new Vector3(spot.X, 0, spot.Z + .65f);
        pos.y = Suolo(pos);
        t.position = pos;
        var barista = S.Find("barista");
        CounterSpot.Add(t, new Vector3(0, 1.1f, 0), new Vector3(1.2f, .5f, .35f),
            () => !barista.Taken && Ora >= 8 && Ora < 20 && VillageDay.IsOut("barista") ? "Chiedi al banco" : null,
            () =>
            {
                var c = GlobalConfig.Instance;
                UIKit.Choices("Il chiosco", "Tonino asciuga un bicchiere.", new[] {
                    $"Un caffè  (L. {HUD.Lire(c.caffePrezzo)})", $"Una bibita  (L. {HUD.Lire(c.bibitaPrezzo)})", "Niente" }, i =>
                {
                    if (i == 2) return;
                    int costo = i == 0 ? c.caffePrezzo : c.bibitaPrezzo;
                    if (!S.Money.CanAfford(costo)) { UIKit.Toast(StoryTexts.NoMoney); return; }
                    if (i == 1 && !S.Botteghe.Segna(S.Day, "bibita")) { UIKit.Toast("Una per oggi basta."); return; }
                    S.Money.Spend(costo);
                    if (i == 1) S.Protagonist.EatenToday.Add(FoodKind.Industrial);
                    UIKit.Toast(i == 0 ? StoryTexts.Coffee : "Aranciata in lattina, fredda da far male ai denti.");
                }, UIKit.Page.Dialogue, UIKit.CloseMenu);
            });
    }

    void TavoloTrattoria()
    {
        var t = WorldBuilder.Group("Tavolo del bottegaio", transform);
        var pos = new Vector3(-18.6f, 0, -1.05f);
        pos.y = Suolo(pos);
        t.position = pos;
        CounterTools.Part(t, "Piano", new Vector3(0, .72f, 0), new Vector3(.7f, .045f, .6f), new Color(.62f, .55f, .45f));
        CounterTools.Part(t, "Gamba", new Vector3(0, .36f, 0), new Vector3(.07f, .7f, .07f), Legno);
        CounterTools.Part(t, "Seduta", new Vector3(-.6f, .43f, 0), new Vector3(.42f, .05f, .42f), Legno);
        CounterTools.Part(t, "Schienale", new Vector3(-.8f, .72f, 0), new Vector3(.045f, .55f, .42f), Legno);
        Cibo.Metti("piatto_sugo", t, t.TransformPoint(new Vector3(0, .743f, 0)));
        Cibo.Metti("bicchiere_vino", t, t.TransformPoint(new Vector3(.22f, .743f, .18f)));
        var oste = S.Find("oste");
        CounterSpot.Add(t, new Vector3(0, .6f, 0), new Vector3(.75f, .5f, .65f),
            () => !oste.Taken && VillageRoutine.TrattoriaOpen(Ora) ? "Siediti e ordina" : null, Ordina);
    }

    void Ordina()
    {
        int costo = GlobalConfig.Instance.piattoPrezzo;
        string piatto = Trattoria.Piatto(S.Day);
        UIKit.Choices("La Falce", $"Peppe: «Oggi {piatto.ToLower()}. Siediti.»",
            new[] { $"Mangia  (L. {HUD.Lire(costo)})", $"Un piatto incartato per Giulia  (L. {HUD.Lire(costo)})", "Alzati" }, i =>
            {
                if (i == 2) return;
                if (!S.Money.CanAfford(costo)) { UIKit.Toast(StoryTexts.NoMoney); return; }
                if (!S.Botteghe.Segna(S.Day, i == 0 ? "piatto" : "piatto_giulia")) { UIKit.Toast("Per oggi basta così."); return; }
                S.Money.Spend(costo);
                (i == 0 ? S.Protagonist : S.Daughter).EatenToday.Add(FoodKind.Natural);
                UIKit.Toast(i == 0 ? piatto + ". Caldo, pesante, di casa." : "Peppe avvolge il piatto in un canovaccio. Giulia lo mangia stasera.");
            }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }
}
