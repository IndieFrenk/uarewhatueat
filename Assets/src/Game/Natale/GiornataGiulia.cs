using System.Linq;
using UnityEngine;

/// <summary>Mette Giulia e i bambini dove stanno a quest'ora (quando non è per mano) e il barattolo del lievito.
/// In strada i bambini vanno a scuola o giocano (Core/Giochi.cs).</summary>
public class GiornataGiulia : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(GiornataGiulia)).AddComponent<GiornataGiulia>();

    readonly GameObject[] bambini = new GameObject[Giulia.Bambini.Length];
    GameObject corda;
    Daughter figlia;
    int giorno = -1;
    GamePhase fase;
    Giulia.Posto posto = (Giulia.Posto)(-1);
    GameObject cartella;

    void Start()
    {
        var casa = WorldAnchors.HomeSpawn;
        var strada = WorldAnchors.ShopEntrance.position;
        for (int i = 0; i < bambini.Length; i++)
        {
            var b = Giulia.Bambini[i];
            bambini[i] = new GameObject("Bambino " + b.Nome);
            bambini[i].transform.position = Suolo(Piazzetta, 0);
            figure[i] = VillageFigure.Build(bambini[i], new Villager { Id = "bimbo" + i, Name = b.Nome }, true);
            bambini[i].SetActive(false);
        }
        palla = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        palla.name = "Palla";
        Destroy(palla.GetComponent<Collider>());
        rossa = WorldBuilder.Mat(new Color(.7f, .16f, .12f));
        bianca = WorldBuilder.Mat(new Color(.93f, .94f, .96f));
        palla.SetActive(false);
        corda = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // ripiego: una corda abbandonata
        corda.name = "Corda per saltare";
        Destroy(corda.GetComponent<Collider>());
        corda.transform.SetPositionAndRotation(strada + new Vector3(2.4f, .02f, -2.6f), Quaternion.Euler(0, 30, 90));
        corda.transform.localScale = new Vector3(.02f, .5f, .02f);
        corda.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(.72f, .6f, .42f)); // il materiale delle primitive nella build non c'è: viola

        var barattolo = WorldBuilder.Group("Barattolo del lievito", transform);
        barattolo.position = casa.position + casa.forward * 1.2f + Vector3.up;
        CounterSpot.Add(barattolo, Vector3.zero, new Vector3(.2f, .3f, .2f),
            () => Giulia.LievitoDaCurare(GameState.Current) ? "Rinfresca il lievito" : "",
            () => { if (Giulia.CuraLievito(GameState.Current)) { Suono.Fai("casa/barattolo", barattolo.position, 1, 3); Braccia.Fai(Gesto.Posa, barattolo.position); UIKit.Toast("Un po' d'acqua, un po' di farina."); } });
    }

    // ---------------------------------------------------------------- i bambini in strada

    static readonly Vector2 Piazzetta = new Vector2(15f, -11.8f); // sul piazzale, fra la fontana e la bottega
    // lo stesso giro a piedi di Giulia, giù per Via Manzoni
    static readonly Vector2[] perScuola =
    {
        new Vector2(11, -11), new Vector2(10, -55), new Vector2(11, -97), new Vector2(13, -98), new Vector2(46, -98), new Vector2(67.5f, -111),
        new Vector2(66.5f, -129.5f), new Vector2(68.5f, -153.5f), new Vector2(67.5f, -159), new Vector2(48.5f, -160), GameFlow.PortoneScuola
    };

    readonly VillageFigure[] figure = new VillageFigure[Giulia.Bambini.Length];
    readonly int[] tappa = new int[Giulia.Bambini.Length]; // verso scuola; oltre l'ultima: non è più in strada
    GameObject palla;
    Material rossa, bianca;
    float gioco, attesa;
    int mattina;

    static Vector3 Suolo(Vector2 p, float y) => new Vector3(p.x, VillageDay.Ground(p.x, p.y, y == 0 ? Canolo.GroundAt(p.x, p.y) : y), p.y);

    void Bambini(GameState s, Giulia.Posto doveLei)
    {
        if (UIKit.MenuOpen) return;
        if (mattina != s.Day) // ogni mattina si ritrovano in piazzetta
        {
            mattina = s.Day; attesa = 0;
            for (int i = 0; i < bambini.Length; i++) { tappa[i] = 0; bambini[i].transform.position = Suolo(Piazzetta + new Vector2(i * .6f - 1.2f, i % 2), 0); }
        }
        gioco += Time.deltaTime;

        // chi gioca: i bambini rimasti, e Giulia se è in strada e non è per mano
        if (!figlia) figlia = FindAnyObjectByType<Daughter>();
        bool conLei = figlia && s.Daughter != null && !s.Daughter.Taken && doveLei == Giulia.Posto.Strada && !PerMano.Tenuta && !Regia.InScena;
        int rimasti = Giulia.Rimasti(s.Day).Length, n = rimasti + (conLei ? 1 : 0);
        var cosa = Giochi.Cosa(s.Day, s.Phase, gioco, n);

        int posto = 0;
        bool scuolaAperta = false;
        for (int i = 0; i < bambini.Length; i++)
        {
            bool c_e = !VillageDay.Deserto && cosa != Giochi.Gioco.Casa && s.Day <= Giulia.Bambini[i].Ultimo;
            if (cosa == Giochi.Gioco.Scuola)
            {
                // a bottega aperta resta in strada solo chi è già per via
                if (tappa[i] >= perScuola.Length || s.Phase == GamePhase.ShopMorning && tappa[i] == 0) c_e = false;
                scuolaAperta = true;
            }
            if (bambini[i].activeSelf != c_e) bambini[i].SetActive(c_e);
            if (s.Day > Giulia.Bambini[i].Ultimo) continue;
            int mio = posto++;
            if (!c_e) continue;
            if (cosa == Giochi.Gioco.Scuola) VaAScuola(i, mio);
            else Muovi(bambini[i].transform, figure[i], Giochi.Dove(cosa, mio, n, gioco));
        }
        // il primo gruppetto parte quando il papà mette il naso fuori, l'altro qualche secondo dopo
        if (scuolaAperta && (attesa > 0 || ScenaViva.Dentro(Luogo.Fuori))) attesa += Time.deltaTime;

        if (conLei && cosa != Giochi.Gioco.Casa && cosa != Giochi.Gioco.Scuola
            && (WorldAnchors.Player.position - figlia.transform.position).sqrMagnitude > 5) // se il papà le si avvicina si ferma con lui
            Muovi(figlia.transform, figlia.GetComponent<VillageFigure>(), Giochi.Dove(cosa, rimasti, n, gioco));

        float x = 0, y = 0, z = 0;
        bool vola = !VillageDay.Deserto && Giochi.Volo(cosa, n, gioco, out x, out y, out z);
        if (palla.activeSelf != vola) palla.SetActive(vola);
        if (!vola) return;
        palla.transform.position = Suolo(Piazzetta + new Vector2(x, z), 0) + Vector3.up * y;
        palla.transform.localScale = Vector3.one * (cosa == Giochi.Gioco.Neve ? .09f : .2f);
        palla.GetComponent<Renderer>().sharedMaterial = cosa == Giochi.Gioco.Neve ? bianca : rossa;
    }

    static void Muovi(Transform chi, VillageFigure f, Giochi.Posa posa)
    {
        var meta = Piazzetta + new Vector2(posa.X, posa.Z);
        var qui = new Vector2(chi.position.x, chi.position.z);
        var p = Vector2.MoveTowards(qui, meta, posa.Passo * Time.deltaTime);
        var verso = (p - qui).sqrMagnitude > 1e-6f ? Quaternion.LookRotation(new Vector3(p.x - qui.x, 0, p.y - qui.y)) : Quaternion.Euler(0, posa.Faccia, 0);
        chi.SetPositionAndRotation(Suolo(p, chi.position.y), Quaternion.RotateTowards(chi.rotation, verso, 360 * Time.deltaTime));
        f.Gesto = posa.Gesto;
    }

    // a gruppetti: i primi due, poi gli altri
    void VaAScuola(int i, int mio)
    {
        if (tappa[i] == 0 && attesa < (mio < 2 ? 4 : 10)) { Muovi(bambini[i].transform, figure[i], Giochi.Dove(Giochi.Gioco.Chiacchiere, mio % 3, 3, gioco)); return; }
        var t = bambini[i].transform;
        var meta = perScuola[tappa[i]] + new Vector2((mio % 2 == 0 ? -.35f : .35f), mio % 3 == 2 ? .6f : 0);
        var qui = new Vector2(t.position.x, t.position.z);
        var p = Vector2.MoveTowards(qui, meta, 1.25f * Time.deltaTime);
        if ((p - qui).sqrMagnitude > 1e-6f) t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(new Vector3(p.x - qui.x, 0, p.y - qui.y)), 240 * Time.deltaTime);
        t.position = Suolo(p, t.position.y);
        figure[i].Gesto = Gesture.Nessuno;
        if ((p - meta).sqrMagnitude < .01f) tappa[i]++;
        // ormai lontano e non inquadrato: è arrivato
        if (WorldAnchors.Player && (WorldAnchors.Player.position - t.position).sqrMagnitude > 35 * 35 && !VillageDay.Seen(t.position)) tappa[i] = perScuola.Length;
    }

    /// <summary>Cosa fare con lei, quando si è a casa e la bottega è chiusa (si chiede a lei).</summary>
    public static void Scegli(System.Action fine = null, System.Action inizia = null)
    {
        var s = GameState.Current;
        var possibili = Giulia.Tutte.Where(a => !a.Cucina || Giulia.Manca(s, a.Id) == null).ToArray();
        UIKit.Choices("Con Giulia", "«Davvero hai chiuso? Allora cosa facciamo?»", possibili.Select(a => a.Nome).ToArray(), i =>
        {
            UIKit.CloseMenu();
            inizia?.Invoke();
            CucinaInsieme.Avvia(possibili[i].Id, fine);
        }, UIKit.Page.Book, () => { UIKit.CloseMenu(); fine?.Invoke(); });
    }

    void Update()
    {
        var s = GameState.Current;
        if (s == null) return;
        if (cartella) cartella.SetActive(Giornata.AspettaScuola(s));
        var dove = Giornata.DoveGiulia(s);
        Bambini(s, dove);
        // lasciata in giro la sera: quando rientri è già a casa
        bool rientra = figlia && !PerMano.Tenuta && Giornata.Serale(s.Phase) && ScenaViva.Dentro(Luogo.Casa)
            && GameFlow.LuogoDi(figlia.transform.position) != Luogo.Casa;
        if (s.Day == giorno && s.Phase == fase && dove == posto && !rientra) return;
        giorno = s.Day; fase = s.Phase; posto = dove;
        corda.SetActive(s.Day > Giulia.Bambini[1].Ultimo);

        if (!figlia) figlia = FindAnyObjectByType<Daughter>();
        if (!figlia) { giorno = 0; return; } // nel prologo non c'è: si riprova
        if (s.Daughter == null || s.Daughter.Taken) return;
        if (!cartella)
        {
            cartella = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cartella.name = "Cartella";
            Destroy(cartella.GetComponent<Collider>());
            cartella.transform.SetParent(figlia.transform, false);
            cartella.transform.localPosition = new Vector3(0, .72f, -.15f);
            cartella.transform.localScale = new Vector3(.22f, .24f, .09f);
            cartella.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(.16f, .28f, .42f));
        }
        bool qui = posto != Giulia.Posto.Scuola;
        foreach (var r in figlia.GetComponentsInChildren<Renderer>(true)) r.enabled = qui;
        foreach (var c in figlia.GetComponentsInChildren<Collider>(true)) c.enabled = qui;
        if (PerMano.Tenuta) return;
        PerMano.Raddrizza();
        var casa = WorldAnchors.HomeSpawn;
        figlia.transform.position = posto == Giulia.Posto.Bottega ? WorldAnchors.ShopSpawn.position + new Vector3(-1f, 0, .5f)
            : posto == Giulia.Posto.Strada ? Suolo(Piazzetta, 0)
            : casa.position + (s.Phase == GamePhase.Night ? new Vector3(7.2f, 0, 1.05f) : new Vector3(-1.5f, 0, 1.8f)); // di notte ai piedi del lettino, in camera
        if (posto == Giulia.Posto.Strada && Giulia.Traccia(s.Day) is string traccia) UIKit.Toast(traccia, 6f, true);
    }
}
