using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Il sabato a funghi e il rifugio: tutto costruito all'avvio sul terreno, lo stato sta in Core/Gita.cs.</summary>
public sealed class FineSettimana : MonoBehaviour
{
    // nel bosco a nord del paese, oltre le ultime case e dentro il confine
    public static readonly Vector2 Funghi = new Vector2(73, 92), Radura = new Vector2(107, 106), Rifugio = new Vector2(119, 124);
    const float Yaw = 214; // la porta del casotto guarda la radura
    const float Fermi = Yaw - 78; // di profilo, tutti allo stesso modo: dallo spiraglio si vede il sorriso, non lo sguardo
    const string Frase = "Buongiorno. Come sta la bambina?";

    Transform gita, casotto, cestino, lasciato;
    readonly List<VillageFigure> fronti = new List<VillageFigure>();
    readonly List<GameObject> presi = new List<GameObject>();
    int buoni;
    bool staPerSparire;
    float prossimo;
    Daughter figlia;

    static FineSettimana io;
    static GameState S => GameState.Current;
    static VillageFigure Lei => io.figlia.GetComponent<VillageFigure>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(FineSettimana)).AddComponent<FineSettimana>();

    public static Vector3 Suolo(Vector2 p)
    {
        var t = Terrain.activeTerrain;
        float y = t ? t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y : 0;
        if (Physics.Raycast(new Vector3(p.x, y + 1.5f, p.y), Vector3.down, out var h, 4, ~0, // da poco sopra il suolo: dall'alto prende le chiome
            QueryTriggerInteraction.Ignore)) y = h.point.y;
        return new Vector3(p.x, y, p.y);
    }

    void Start()
    {
        io = this;
        gita = new GameObject("Gita").transform;
        gita.SetParent(transform);

        var porta = WorldAnchors.HomeSpawn.position + new Vector3(-2.2f, 0, .4f);
        if (Physics.Raycast(porta + Vector3.up, Vector3.down, out var h, 4)) porta = h.point;
        cestino = Posa("cestino_funghi", transform, porta, .3f, new Color(.55f, .38f, .2f));
        CounterSpot.Add(cestino, Vector3.up * .2f, new Vector3(.5f, .45f, .5f),
            () => Gita.Proponibile(S) ? "Prendi il cestino: a funghi con Giulia" : null, Accetta);

        for (int i = 0; i < Gita.Buoni + Gita.Cattivi; i++) Ceppo(i);

        // le tracce: impronte piccole, un nastro rosso, il suo cestino
        for (int i = 1; i < 24; i++)
        {
            var p = Suolo(Vector2.Lerp(Funghi, Radura, i / 24f) + Vector2.one * (i % 2 == 0 ? .12f : -.12f));
            NataleModelli.Cosa(gita, p + Vector3.up * .012f, new Vector3(.09f, .012f, .17f), new Color(.2f, .17f, .15f))
                .transform.rotation = Quaternion.Euler(0, -48, 0);
        }
        NataleModelli.Cosa(gita, Suolo(Vector2.Lerp(Funghi, Radura, .4f)) + Vector3.up * .8f, new Vector3(.04f, .3f, .012f), new Color(.75f, .08f, .1f));
        NataleModelli.Cosa(gita, Suolo(Vector2.Lerp(Funghi, Radura, .4f)) + Vector3.up * .45f, new Vector3(.05f, .9f, .05f), new Color(.3f, .22f, .14f));
        lasciato = Posa("cestino_funghi", gita, Suolo(Vector2.Lerp(Funghi, Radura, .7f)), .3f, new Color(.55f, .38f, .2f));

        Casotto();
    }

    static Transform Posa(string nome, Transform padre, Vector3 p, float lato, Color ripiego, float yaw = 0) =>
        NataleModelli.Metti(nome, padre, p, Vector3.one * lato, ripiego, yaw).transform;

    void Ceppo(int i)
    {
        bool buono = i % 3 != 2;
        float a = i * 1.9f;
        var p = Suolo(Funghi + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (1.5f + i * .9f));
        var ceppo = Posa("ceppo", gita, p, .3f, new Color(.3f, .2f, .12f), i * 70);
        var fungo = Posa(buono ? "fungo_buono" : "fungo_cattivo", ceppo, p + Vector3.up * .29f, .09f,
            buono ? new Color(.85f, .54f, .12f) : new Color(.89f, .82f, .24f)).gameObject;
        CounterSpot.Add(ceppo, Vector3.up * .34f, new Vector3(.5f, .4f, .5f),
            () => !fungo.activeSelf ? null : buono ? "Cappelli arancio, gambo scuro: raccogli" : "Gialli, verdi sotto: guarda meglio",
            () =>
            {
                if (!buono) { UIKit.Toast("Questi no. Zolfo sopra, verde sotto: li lascio dove stanno.", 5f); Dice("Quelli sono brutti. Mamma diceva: lasciali fare.", 4); return; }
                fungo.SetActive(false);
                presi.Add(fungo);
                buoni++;
                Braccia.Fai(Gesto.Tocca);
                if (Gita.Raccogli(S, buoni) && Vicina(15)) staPerSparire = true;
                Dice(buoni == 1 ? "Questo è buono! Ha il gambo di velluto." : "Stasera li facciamo con la pasta, vero?", 4);
            });
    }

    void Casotto()
    {
        var p = Suolo(Rifugio);
        casotto = Posa("ricovero", transform, p, 1.6f, new Color(.45f, .44f, .4f), Yaw);
        var muri = new GameObject("Muri").transform;
        muri.SetParent(transform);
        muri.SetPositionAndRotation(p, Quaternion.Euler(0, Yaw, 0));
        Muro(muri, new Vector3(0, .85f, -1.4f), new Vector3(4, 1.7f, .35f));
        Muro(muri, new Vector3(0, .85f, 1.4f), new Vector3(4, 1.7f, .35f));
        Muro(muri, new Vector3(-2, .85f, 0), new Vector3(.35f, 1.7f, 2.8f));
        Muro(muri, new Vector3(2, .85f, 0), new Vector3(.35f, 1.7f, 2.8f));

        var luce = new GameObject("Luce").AddComponent<Light>();
        luce.transform.SetParent(muri, false);
        luce.transform.localPosition = new Vector3(0, 1.4f, 0);
        luce.color = new Color(1f, .93f, .7f); luce.range = 7; luce.intensity = 1.6f; // ferma: non trema mai
        var ronzio = Suono.Instrada(luce.gameObject.AddComponent<AudioSource>(), Canale.Ambiente);
        ronzio.clip = Suono.Variante("bottega/neon_ronzio", 0);
        ronzio.loop = true; ronzio.spatialBlend = 1; ronzio.rolloffMode = AudioRolloffMode.Linear; ronzio.maxDistance = 25;
        if (ronzio.clip) ronzio.Play();

        for (int i = 0; i < 3; i++)
        {
            var v = new Villager { Id = "fronte_" + i, Name = "" };
            fronti.Add(Regia.Figura(muri, v, muri.TransformPoint(new Vector3(.98f + i * .37f, .02f, -.92f - .2f * (i % 2))), Fermi, false, Gesture.Fissa));
        }

        CounterSpot.Add(muri, new Vector3(1.35f, 1.2f, 1.62f), new Vector3(.4f, 1f, .15f),
            () => Gita.Persa(S) && !Gita.VistoRifugio(S) ? "Guarda dallo spiraglio" : null, () => StartCoroutine(Spiraglio()));
    }

    static void Muro(Transform t, Vector3 centro, Vector3 misura)
    {
        var c = new GameObject("Muro").AddComponent<BoxCollider>();
        c.transform.SetParent(t, false);
        c.transform.localPosition = centro;
        c.size = misura;
    }

    IEnumerator Spiraglio()
    {
        if (!Gita.VediRifugio(S)) yield break;
        UIKit.Toast("Tre persone in piedi. La testa piegata allo stesso modo. Provano a sorridere, una alla volta.", 6f);
        yield return new WaitForSeconds(3);
        foreach (var f in fronti) // la voce viene da dentro: la nuvoletta resterebbe sotto il tetto
        {
            Fumetto.Versi(f, "«" + Frase + "»", false);
            yield return ScenaViva.Di(null, "", "«" + Frase + "»", 3);
        }
        yield return new WaitForSeconds(1.2f); // un silenzio di troppo
        foreach (var f in fronti) f.transform.rotation = Quaternion.Euler(0, Yaw, 0); // tutti insieme
        var dove = (Vector3?)casotto.position;
        Suono.Fai("eventi/preso_ronzio", dove);
        Suono.Fai("scene/macello_cella", dove);
        yield return new WaitForSeconds(.7f);
        FPSController.Paura = Time.time + 8;
        Suono.Fai("meteo/vento_notte", WorldAnchors.Player.position);
        Suono.Fai("persone/affanno");
        UIKit.Toast("Corri. Il fiato ti brucia in gola.", 4f);
    }

    void Accetta()
    {
        Gita.Accetta(S);
        Braccia.Fai(Gesto.Tocca);
        UIKit.Toast("Il bosco è a nord-est, oltre le case. A piedi o coi mezzi. Dalle la mano.", 7f);
    }

    bool Vicina(float m) => figlia && (figlia.transform.position - WorldAnchors.Player.position).sqrMagnitude < m * m;

    void Dice(string testo, float secondi)
    {
        if (Vicina(12)) StartCoroutine(ScenaViva.Di(Lei, "Giulia", testo, secondi));
    }

    void Update()
    {
        if (S == null || !WorldAnchors.Player) return;
        if (!figlia) figlia = FindAnyObjectByType<Daughter>();
        var player = WorldAnchors.Player;

        bool fuori = S.Day == Giornata.Sabato && Gita.Accettata(S);
        cestino.gameObject.SetActive(S.Day == Giornata.Sabato && !Gita.Accettata(S));
        gita.gameObject.SetActive(fuori);
        lasciato.gameObject.SetActive(S.Clues.Contains("gita:persa"));
        foreach (var f in fronti) f.gameObject.SetActive(fuori);
        if (!figlia) return;

        if (Gita.Proponibile(S) && ScenaViva.Dentro(Luogo.Casa) && S.Clues.Add("gita:chiesta"))
            Dice("Papà, andiamo a funghi? Mamma ci andava pure con la neve. Il cestino è vicino alla porta.", 6);

        if (staPerSparire && Camera.main)
        {
            var cam = Camera.main.transform;
            if (Vector3.Dot(cam.forward, (figlia.transform.position - cam.position).normalized) < .35f) // mai sotto i tuoi occhi
            {
                staPerSparire = false;
                Gita.Perdi(S);
                PerMano.Lascia();
                figlia.transform.position = Suolo(Radura);
                UIKit.Toast($"«Giulia?» Non risponde. Ci sono le sue impronte.  [{Tasti.Nome(Azione.Usa)}] chiamala", 7f);
            }
        }

        if (Gita.Persa(S))
        {
            var lei = Suolo(Radura);
            float d = Vector3.Distance(player.position, lei);
            float dallInizio = Vector2.Distance(new Vector2(player.position.x, player.position.z), Radura);
            if (Gita.TornaDaSola(S, dallInizio))
            {
                bool giorno = S.Phase == GamePhase.Lunch;
                Gita.Trova(S);
                if (giorno) figlia.transform.position = player.position - player.forward * 1.2f - Vector3.up * .9f;
                if (giorno) PerMano.Prendi();
                UIKit.Toast("Giulia ti raggiunge di corsa, il fiatone e le guance rosse. «Ti ho visto andare via.»", 7f);
            }
            else if (d < 4)
            {
                Gita.Trova(S);
                StartCoroutine(Ritrovata());
            }
            else
            {
                figlia.transform.position = lei;
                if (Tasti.Giu(Azione.Usa) && Time.time >= prossimo && !UIKit.MenuOpen)
                {
                    prossimo = Time.time + 4;
                    Lei.Parla("Sono qui!", 90);
                    UIKit.Toast(d > 25 ? "«Giulia!» Una voce piccola, lontana, risponde da monte." : "«Giulia!» La voce è vicina.", 4f);
                }
            }
        }
        else if (Gita.VistoRifugio(S) && Time.time >= prossimo)
        {
            prossimo = Time.time + .5f;
            foreach (var f in FindObjectsByType<VillageFigure>(FindObjectsSortMode.None))
            {
                var nome = f.Persona?.Name;
                if (nome != "Vittorio" && nome != "Don Mario") continue;
                if ((f.transform.position - player.position).sqrMagnitude > 9 || !S.Clues.Add("detto:rifugio:" + nome)) continue;
                StartCoroutine(ScenaViva.Di(f, nome, nome == "Vittorio"
                    ? "Un casotto con la luce, sopra il paese? La notte non dormo: l'ho vista. Ti credo."
                    : "Il sorriso lo provavano... Chi ce l'ha non ha bisogno di impararlo. Ti credo. Tienila vicina.", 7));
            }
        }
    }

    IEnumerator Ritrovata()
    {
        yield return ScenaViva.Di(Lei, "Giulia", "Guarda, papà. Tutte bacche rosse, sulla neve. Sembra già Natale.", 6);
        PerMano.Prendi();
    }

    /// <summary>Solo per le prove: rimette la gita da capo e porta il giocatore sul posto.</summary>
    public static void Prova(bool rifugio)
    {
        if (!io || S == null) return;
        UIKit.CloseMenu();
        S.Clues.RemoveWhere(c => c.StartsWith("gita:") || c.StartsWith("detto:rifugio") || c == Gita.RigaRifugio || c == Gita.Raccolto(Giornata.Sabato));
        io.buoni = 0;
        io.staPerSparire = false;
        foreach (var f in io.presi) f.SetActive(true);
        foreach (var f in io.fronti) f.transform.rotation = Quaternion.Euler(0, Fermi, 0);
        S.Day = Giornata.Sabato;
        S.SetPhase(GamePhase.Lunch);
        GlobalConfig.Instance.isShopOpen = false;
        TimeManager.SetClock(14);
        Gita.Accetta(S);
        if (rifugio) Gita.Perdi(S);
        var dove = Suolo(rifugio ? Rifugio + new Vector2(5, -1.4f) : Funghi + new Vector2(0, -3)) + Vector3.up * 1.2f;
        var cc = WorldAnchors.Player.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        WorldAnchors.Player.position = dove;
        if (cc) cc.enabled = true;
        if (!rifugio) { if (io.figlia) io.figlia.transform.position = Suolo(Funghi + new Vector2(1, -3)); PerMano.Prendi(); }
    }
}
