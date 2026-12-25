using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>Le scelte del giocatore (PlayerPrefs) e la schermata «Opzioni», la stessa dal menu principale e dalla pausa.</summary>
public static class Opzioni
{
    public static float Sensibilita => PlayerPrefs.GetFloat("sensibilita", 1);
    /// <summary>+1, oppure -1 con l'asse Y invertito.</summary>
    public static float VersoY => PlayerPrefs.GetInt("invertiY", 0) == 1 ? -1 : 1;
    public static float TestoScala => PlayerPrefs.GetFloat("testo", 1);
    public static float VelocitaTesto => PlayerPrefs.GetFloat("nuvolette", 1);
    public static bool ScritteSempre => PlayerPrefs.GetInt("scritte", 0) == 1;
    public static bool MenoLampi => PlayerPrefs.GetInt("menolampi", 0) == 1;

    static float campoScena; // il campo visivo della scena, prima delle scelte del giocatore
    static LiftGammaGain gamma;

    // ---------------------------------------------------------------- applicazione

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Aggancio() => GameBootstrap.Ready += () =>
    {
        campoScena = Camera.main ? Camera.main.fieldOfView : 60;
        ApplicaCampo();
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Avvio()
    {
        if (PlayerPrefs.HasKey("qualita")) QualitySettings.SetQualityLevel(PlayerPrefs.GetInt("qualita"), true);
        ApplicaFotogrammi();
        ApplicaLuce();
        if (PlayerPrefs.HasKey("ris_w"))
            Screen.SetResolution(PlayerPrefs.GetInt("ris_w"), PlayerPrefs.GetInt("ris_h"), Modo(PlayerPrefs.GetInt("finestra") == 1));
    }

    static FullScreenMode Modo(bool finestra) => finestra ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;

    static void ApplicaFotogrammi()
    {
        // il livello di qualità porta la sua sincronia verticale: la scelta del giocatore va messa dopo
        if (PlayerPrefs.HasKey("vsync")) QualitySettings.vSyncCount = PlayerPrefs.GetInt("vsync");
        int fps = PlayerPrefs.GetInt("fps", 0);
        Application.targetFrameRate = fps > 0 ? fps : -1;
    }

    static void ApplicaCampo()
    {
        if (Camera.main && campoScena > 0) Camera.main.fieldOfView = PlayerPrefs.GetFloat("campo", campoScena);
    }

    // Un volume a parte sul gamma: PostFx regola l'esposizione e non va sovrascritto.
    static void ApplicaLuce()
    {
        float luce = PlayerPrefs.GetFloat("luce", 1);
        if (!gamma)
        {
            if (Mathf.Approximately(luce, 1)) return;
            var go = new GameObject("Luminosità");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 200;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            gamma = p.Add<LiftGammaGain>(false);
            v.sharedProfile = p;
        }
        gamma.gamma.Override(new Vector4(1, 1, 1, (luce - 1) * .7f));
    }

    // ---------------------------------------------------------------- schermata

    static readonly string[] Schede = { "Audio", "Schermo", "Comandi", "Gioco" };
    static readonly string[] Canali = { "Volume generale", "Musica", "Effetti", "Ambiente", "Voci", "Interfaccia" };
    static Action indietro;
    static int ris; // scelta a schermo non ancora applicata
    static bool finestra;

    public static void Apri(Action torna)
    {
        indietro = torna;
        ris = Mathf.Max(0, Risoluzioni().IndexOf(new Vector2Int(Screen.width, Screen.height)));
        finestra = Screen.fullScreenMode == FullScreenMode.Windowed;
        Scheda(0);
    }

    static List<Vector2Int> Risoluzioni()
    {
        var l = Screen.resolutions.Select(x => new Vector2Int(x.width, x.height)).ToList();
        l.Add(new Vector2Int(Screen.width, Screen.height));
        return l.Distinct().OrderBy(x => x.x).ThenBy(x => x.y).ToList();
    }

    static void Esci()
    {
        PlayerPrefs.Save();
        UIKit.CloseMenu();
        indietro?.Invoke();
    }

    static void Scheda(int quale)
    {
        var radice = UIKit.Apri(C(0x0b0908, .62f), Esci);
        var foglio = Rect(radice, "Opzioni", 0, 0, 1000, 750, Center);
        Sheet(foglio, Paper);
        Print(foglio, "Opzioni", 43, Ink, 60, 30, 500, 58, TextAnchor.MiddleLeft, Serif, true);
        Selectable primo = null;
        for (int i = 0; i < Schede.Length; i++)
        {
            int k = i;
            var t = UIKit.Tasto(foglio, Schede[i], 60 + i * 224, 100, 208, 46, () => Scheda(k), TextAnchor.MiddleCenter);
            if (i == quale) { Box(foglio, Red, 60 + i * 224, 147, 208, 4); primo = t; }
        }
        Box(foglio, Ink, 60, 156, 880, 2);

        float y = 172;
        void Riga(string nome, Func<string> valore, Action<int> passo, Func<float> frazione = null, Action<float> trascina = null)
        {
            RigaOpzione.Crea(foglio, nome, valore, passo, frazione, trascina, 60, y, 880, 48);
            y += 54;
        }
        void Scelta(string nome, string chiave, int predefinito, string[] voci, Action dopo = null) => Riga(nome,
            () => voci[Mathf.Clamp(PlayerPrefs.GetInt(chiave, predefinito), 0, voci.Length - 1)],
            d => { PlayerPrefs.SetInt(chiave, Gira(PlayerPrefs.GetInt(chiave, predefinito), d, voci.Length)); dopo?.Invoke(); });
        void Cursore(string nome, Func<float> leggi, Action<float> scrivi, float min, float max, float passo)
        {
            void Metti(float v) => scrivi(Mathf.Clamp(Mathf.Round(v / passo) * passo, min, max));
            Riga(nome, () => Mathf.RoundToInt(leggi() * 100) + "%", d => Metti(leggi() + d * passo),
                () => Mathf.InverseLerp(min, max, leggi()), f => Metti(Mathf.Lerp(min, max, f)));
        }

        var siNo = new[] { "No", "Sì" };
        Action azione = null;
        string nomeAzione = null;
        if (quale == 0)
        {
            foreach (Canale c in Enum.GetValues(typeof(Canale)))
                Cursore(Canali[(int)c], () => Suono.Volume(c), v => Suono.Volume(c, v), 0, 1, .05f);
            nomeAzione = "Predefiniti";
            azione = () => { Suono.Predefiniti(); Scheda(0); };
        }
        else if (quale == 1)
        {
            var r = Risoluzioni();
            Riga("Risoluzione", () => $"{r[ris].x} × {r[ris].y}", d => ris = Gira(ris, d, r.Count));
            Riga("Modalità", () => finestra ? "Finestra" : "Schermo intero", _ => finestra = !finestra);
            Scelta("Sincronia verticale", "vsync", Mathf.Min(1, QualitySettings.vSyncCount), siNo, ApplicaFotogrammi);
            var fps = new[] { 0, 30, 60, 120, 144 };
            Riga("Limite di fotogrammi (senza sincronia)", () => PlayerPrefs.GetInt("fps", 0) is int f && f > 0 ? f.ToString() : "Nessuno",
                d => { PlayerPrefs.SetInt("fps", fps[Gira(Mathf.Max(0, Array.IndexOf(fps, PlayerPrefs.GetInt("fps", 0))), d, fps.Length)]); ApplicaFotogrammi(); });
            var livelli = QualitySettings.names;
            Riga("Qualità", () => livelli[QualitySettings.GetQualityLevel()] is var n && n == "PC" ? "Alta" : n == "Mobile" ? "Leggera" : n, d =>
            {
                int q = Gira(QualitySettings.GetQualityLevel(), d, livelli.Length);
                PlayerPrefs.SetInt("qualita", q);
                QualitySettings.SetQualityLevel(q, true);
                ApplicaFotogrammi();
            });
            Cursore("Luminosità", () => PlayerPrefs.GetFloat("luce", 1), v => { PlayerPrefs.SetFloat("luce", v); ApplicaLuce(); }, .5f, 1.5f, .05f);
            nomeAzione = "Applica risoluzione";
            azione = () => CambiaSchermo(r[ris], finestra);
        }
        else if (quale == 2)
        {
            Cursore("Sensibilità del mouse", () => Sensibilita, v => PlayerPrefs.SetFloat("sensibilita", v), .2f, 2.5f, .1f);
            Scelta("Inverti l'asse Y", "invertiY", 0, siNo);
            Print(foglio, "A piedi\nWASD    Cammina          Maiusc   Corri\nSpazio  Salta            C/Ctrl   Accovacciati\nE       Interagisci      J        Quaderno\nT       Da seduti, fa passare il tempo\nEsc     Pausa\n\n"
                + "Con un prodotto in mano\nSX      Posa             DX       Lancia\nR       Ruota            P        Prezzatrice\nX       Butta (se scaduto)\n\n"
                + "Sui mezzi\nW S     Gas e freno      A D      Sterzo\nSpazio  Freno a mano     H        Clacson\nR       Rimetti in strada         E  Scendi",
                19, Ink, 60, y + 4, 880, 660 - y, TextAnchor.UpperLeft, BottegaUI.Type, true);
        }
        else
        {
            Riga("Dimensione del testo", () => TestoScala > 1 ? "Grande" : "Normale", _ =>
            {
                PlayerPrefs.SetFloat("testo", TestoScala > 1 ? 1 : 1.15f);
                UIKit.ApplicaTesto();
            });
            var v = new[] { .7f, 1, 1.5f };
            var nomi = new[] { "Lenta", "Normale", "Veloce" };
            int Indice() => VelocitaTesto < .9f ? 0 : VelocitaTesto > 1.1f ? 2 : 1;
            Riga("Velocità del testo nelle nuvolette", () => nomi[Indice()], d => PlayerPrefs.SetFloat("nuvolette", v[Gira(Indice(), d, 3)]));
            Scelta("Scritte in basso nelle scene", "scritte", 0, new[] { "Quando serve", "Sempre" });
            Cursore("Campo visivo", () => PlayerPrefs.GetFloat("campo", campoScena) / campoScena,
                f => { PlayerPrefs.SetFloat("campo", f * campoScena); ApplicaCampo(); }, .9f, 1.4f, .05f);
            Scelta("Riduci lampi e sfarfallii", "menolampi", 0, siNo);
        }

        UIKit.Tasto(foglio, "Indietro", 60, 678, 260, 50, Esci, TextAnchor.MiddleCenter);
        if (azione != null) UIKit.Tasto(foglio, nomeAzione, 620, 678, 320, 50, azione, TextAnchor.MiddleCenter);
        UIKit.Fuoco(primo);
    }

    static int Gira(int i, int d, int n) => (i + d + n) % n;

    // ---------------------------------------------------------------- conferma dello schermo

    static void CambiaSchermo(Vector2Int r, bool inFinestra)
    {
        var prima = new Vector2Int(Screen.width, Screen.height);
        var modoPrima = Screen.fullScreenMode;
        Screen.SetResolution(r.x, r.y, Modo(inFinestra));

        void Torna() { UIKit.CloseMenu(); Scheda(1); }
        var radice = UIKit.Apri(C(0x0b0908, .75f), Torna); // Esc: si torna com'era
        var conferma = radice.gameObject.AddComponent<ConfermaSchermo>();
        conferma.annulla = () =>
        {
            Screen.SetResolution(prima.x, prima.y, modoPrima);
            ris = Mathf.Max(0, Risoluzioni().IndexOf(prima));
            finestra = modoPrima == FullScreenMode.Windowed;
        };
        var foglio = Rect(radice, "Conferma", 0, 0, 760, 290, Center);
        Sheet(foglio, Paper);
        Print(foglio, "Tenere questo schermo?", 34, Ink, 50, 34, 660, 50, TextAnchor.MiddleCenter, Serif, true);
        conferma.testo = Print(foglio, "", 24, Ink, 50, 98, 660, 70, TextAnchor.MiddleCenter);
        conferma.scaduto = Torna;
        UIKit.Tasto(foglio, "Tieni", 80, 194, 270, 54, () =>
        {
            conferma.tenuto = true;
            PlayerPrefs.SetInt("ris_w", r.x);
            PlayerPrefs.SetInt("ris_h", r.y);
            PlayerPrefs.SetInt("finestra", inFinestra ? 1 : 0);
            Torna();
        }, TextAnchor.MiddleCenter);
        UIKit.Fuoco(UIKit.Tasto(foglio, "Torna com'era", 410, 194, 270, 54, Torna, TextAnchor.MiddleCenter));
    }

    /// <summary>Chiusa senza «Tieni» (tempo scaduto, Esc, scena ricaricata), rimette lo schermo di prima.</summary>
    sealed class ConfermaSchermo : MonoBehaviour
    {
        public Action annulla, scaduto;
        public Text testo;
        public bool tenuto;
        float fine;
        void Start() => fine = Time.unscaledTime + 10;
        void Update()
        {
            int resta = Mathf.CeilToInt(fine - Time.unscaledTime);
            testo.text = $"Se non confermi, si torna com'era tra {Mathf.Max(0, resta)} secondi.";
            if (resta <= 0) scaduto();
        }
        void OnDestroy() { if (!tenuto) annulla(); }
    }
}

/// <summary>Una riga di opzione: nome a sinistra, valore a destra. Frecce sinistra/destra, Invio, clic o trascinamento.</summary>
public sealed class RigaOpzione : Selectable, IPointerClickHandler, IDragHandler, ISubmitHandler
{
    Func<string> valore;
    Action<int> passo;
    Func<float> frazione;
    Action<float> trascina;
    Text testo;
    RectTransform barra, pieno;
    const float Valore = 340; // larghezza della zona di destra

    internal static void Crea(Transform p, string nome, Func<string> valore, Action<int> passo, Func<float> frazione, Action<float> trascina,
        float x, float y, float w, float h)
    {
        var fondo = Box(p, Color.white, x, y, w, h);
        fondo.raycastTarget = true;
        var r = fondo.gameObject.AddComponent<RigaOpzione>();
        r.valore = valore; r.passo = passo; r.frazione = frazione; r.trascina = trascina;
        UIKit.Stile(r, fondo, Color.clear, C(0x943c2e, .30f));
        Print(r.transform, nome, 23, Ink, 16, 0, w - Valore - 24, h, TextAnchor.MiddleLeft, Serif, true);
        Print(r.transform, "‹", 30, Red, w - Valore, 0, 30, h, TextAnchor.MiddleCenter, BottegaUI.Type, true);
        Print(r.transform, "›", 30, Red, w - 34, 0, 30, h, TextAnchor.MiddleCenter, BottegaUI.Type, true);
        if (frazione != null)
        {
            r.barra = Box(r.transform, C(0x736047, .35f), w - Valore + 38, h / 2 - 5, 170, 10).rectTransform;
            r.pieno = Box(r.barra, Red, 0, 0, 0, 10).rectTransform;
            r.testo = Print(r.transform, "", 23, Ink, w - 122, 0, 84, h, TextAnchor.MiddleRight, BottegaUI.Type, true);
        }
        else r.testo = Print(r.transform, "", 23, Ink, w - Valore + 34, 0, Valore - 72, h, TextAnchor.MiddleCenter, BottegaUI.Type, true);
        r.Aggiorna();
    }

    void Aggiorna()
    {
        testo.text = valore();
        if (pieno) pieno.sizeDelta = new Vector2(170 * frazione(), 10);
    }

    void Cambia(Action azione)
    {
        string prima = valore();
        azione();
        Aggiorna();
        if (valore() != prima) Suono.Ui("cursore");
    }

    public override void OnMove(AxisEventData e)
    {
        if (e.moveDir == MoveDirection.Left) Cambia(() => passo(-1));
        else if (e.moveDir == MoveDirection.Right) Cambia(() => passo(1));
        else base.OnMove(e);
    }

    public void OnSubmit(BaseEventData e) { if (trascina == null) Cambia(() => passo(1)); }

    public void OnPointerClick(PointerEventData e)
    {
        var area = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var qui)) return;
        float x = qui.x - area.rect.xMin - (area.rect.width - Valore);
        if (trascina != null)
        {
            if (x >= 0 && x < 34) Cambia(() => passo(-1));
            else if (x > Valore - 38) Cambia(() => passo(1));
            else if (x >= 34) Trascina(e);
        }
        else Cambia(() => passo(x >= 0 && x < Valore / 2 ? -1 : 1));
    }

    public void OnDrag(PointerEventData e) { if (trascina != null) Trascina(e); }

    void Trascina(PointerEventData e)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(barra, e.position, e.pressEventCamera, out var qui))
            Cambia(() => trascina(Mathf.Clamp01((qui.x - barra.rect.xMin) / barra.rect.width)));
    }
}
