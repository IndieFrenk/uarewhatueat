using UnityEngine;

/// <summary>
/// La musica secondo lo stato del gioco. In bottega tre strati sincronizzati (84 BPM in 3/4, 24 battute):
/// un giro intero, poi 40-90 s di soli ambienti; gli strati entrano ed escono a inizio battuta.
/// La Novena suona dall'altare (NovenaScena), il ballabile dal giradischi: non passano di qui.
/// </summary>
public sealed class MusicaGioco : MonoBehaviour
{
    const double Battuta = 60.0 / 84 * 3;

    class Traccia { public AudioSource a; public float v, meta; public double riparte; }

    static MusicaGioco io;
    static bool nelMenu;
    static float zittaFino;

    readonly System.Random caso = new System.Random();
    Traccia bas, ritmo, tensione, sera, casa, conti, menu, finale;
    NPCManager clienti;
    double inizio, prossimoGiro;
    long battuta = -1;
    float prossimo, daSera;

    public static bool Zitta => Time.unscaledTime < zittaFino;

    /// <summary>Un silenzio scritto: la musica tace per qualche secondo.</summary>
    public static void Silenzio(float secondi) => zittaFino = Time.unscaledTime + secondi;

    /// <summary>Il tema del menu principale e del registro di famiglia.</summary>
    public static bool NelMenu => nelMenu;
    public static void Menu(bool acceso)
    {
        nelMenu = acceso;
        if (acceso) Io();
    }

    /// <summary>La musica del finale: il tema risolto (salvi) o il bordone solo (presi).</summary>
    public static void Finale(bool salvi)
    {
        var m = Io();
        var t = m.finale = m.Nuova(salvi ? "musica/finale_salvi" : "musica/finale_presi", false);
        t.a.ignoreListenerVolume = true; // il titolo arriva nel nero muto
        if (t.a.clip) t.a.Play();
        t.v = 1;
    }

    static MusicaGioco Io() => io ? io : io = new GameObject("Musica del gioco").AddComponent<MusicaGioco>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => Io();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Azzera() { io = null; nelMenu = false; zittaFino = 0; }

    void Awake()
    {
        bas = Nuova("musica/bottega_base", false);
        ritmo = Nuova("musica/bottega_ritmo", false);
        tensione = Nuova("musica/bottega_tensione", false);
        sera = Nuova("musica/sera", false);
        casa = Nuova("musica/notte_casa", true);
        conti = Nuova("musica/conti", true);
        menu = Nuova("musica/menu", true);
    }

    Traccia Nuova(string id, bool loop)
    {
        var a = Suono.Continuo(id, transform, 0);
        a.Stop();
        a.loop = loop;
        a.ignoreListenerPause = true;
        a.bypassReverbZones = true;
        return new Traccia { a = a };
    }

    void Update()
    {
        var s = GameState.Current;
        var p = WorldAnchors.Player;
        bool gioco = s != null && p && !nelMenu && !Regia.InScena && !Zitta && finale == null;
        var qui = p ? p.position : Vector3.zero;
        bool bottega = gioco && qui.x > 0 && qui.x < 6 && qui.z > 0 && qui.z < 11.5f
            && (s.Phase == GamePhase.ShopMorning || s.Phase == GamePhase.ShopAfternoon);

        Bottega(s, bottega);

        daSera = s != null && s.Phase == GamePhase.Evening ? daSera + Time.deltaTime : 0;
        // la zampogna entra dopo le campane, e fra un giro e l'altro lascia lunghe pause
        Giro(sera, gioco && daSera > 10 && qui.x < 3000, 30, 70);
        Ciclo(casa, gioco && s.Phase == GamePhase.Evening && GameFlow.LuogoDi(qui) == Luogo.Casa && s.Day % 2 == 1); // una sera sì e una no
        Ciclo(conti, gioco && s.Phase == GamePhase.Night && UIKit.MenuOpen);
        Ciclo(menu, nelMenu);
        if (finale != null) finale.a.volume = Suono.Fattore(Canale.Musica);
    }

    void Bottega(GameState s, bool dentro)
    {
        double ora = AudioSettings.dspTime;
        if (dentro && ora >= prossimoGiro && bas.a.clip)
        {
            inizio = ora + .2;
            prossimoGiro = inizio + bas.a.clip.length + 40 + 50 * caso.NextDouble();
            Parti(bas); Parti(ritmo); Parti(tensione);
            battuta = -1;
        }

        if (dentro && Time.unscaledTime >= prossimo)
        {
            prossimo = Time.unscaledTime + .5f;
            if (!clienti) clienti = FindAnyObjectByType<NPCManager>();
        }

        // gli strati cambiano a inizio battuta; uscendo dalla bottega si sfuma subito
        long b = (long)System.Math.Floor((ora - inizio) / Battuta);
        if (!dentro) bas.meta = ritmo.meta = tensione.meta = 0;
        else if (b != battuta)
        {
            battuta = b;
            bas.meta = 1;
            ritmo.meta = clienti && clienti.Queue.Count >= 2 ? 1 : 0;
            tensione.meta = Tensione(s);
        }
        Sfuma(bas); Sfuma(ritmo); Sfuma(tensione);
    }

    // il giorno, chi è sparito, il marchio di Giulia
    static float Tensione(GameState s)
    {
        int presi = 0;
        foreach (var v in s.Villagers) if (v.Taken) presi++;
        return Mathf.Clamp01(Quarantena.Livello(s.Day) * .2f + 1.5f * presi / Mathf.Max(1, s.Villagers.Count)
            + (s.Daughter != null && !s.Daughter.HasVisibleMark ? .4f : 0));
    }

    void Parti(Traccia t)
    {
        t.a.Stop();
        if (t.a.clip) t.a.PlayScheduled(inizio);
    }

    static void Sfuma(Traccia t)
    {
        t.v = Mathf.MoveTowards(t.v, t.meta, Mathf.Min(Time.unscaledDeltaTime, .1f) / 3.5f);
        t.a.volume = t.v * Suono.Fattore(Canale.Musica);
    }

    void Ciclo(Traccia t, bool si)
    {
        t.meta = si ? 1 : 0;
        Sfuma(t);
        if (t.v > 0 && !t.a.isPlaying && t.a.clip) t.a.Play();
        else if (t.v == 0 && !si && t.a.isPlaying) t.a.Stop();
    }

    void Giro(Traccia t, bool si, float pausaMin, float pausaMax)
    {
        t.meta = si ? 1 : 0;
        Sfuma(t);
        if (si && AudioSettings.dspTime >= t.riparte && t.a.clip)
        {
            t.riparte = AudioSettings.dspTime + t.a.clip.length + pausaMin + (pausaMax - pausaMin) * caso.NextDouble();
            t.a.Play();
        }
        else if (!si && t.v == 0 && t.a.isPlaying) { t.a.Stop(); t.riparte = 0; }
    }

    void OnDestroy() { if (io == this) io = null; }
}
