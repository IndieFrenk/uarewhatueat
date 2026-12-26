using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>
/// Il menu all'avvio: l'insegna appesa, lo scontrino delle voci e, dietro, la bottega vera sotto la neve,
/// ripresa da una camera sua (il giocatore non si muove da dov'è). Vive finché la partita non comincia.
/// </summary>
public class MenuPrincipale : MonoBehaviour
{
    // ripresa: da calibrare in Unity se l'inquadratura non piace
    static readonly Vector3 Occhio = new Vector3(10.5f, 2.3f, -8.5f), Guarda = new Vector3(1.2f, 2.1f, 0);
    const float Campo = 52, Deriva = .35f;

    static MenuPrincipale io;
    static Action continua, nuova;
    /// <summary>La scena si ricarica per cominciare subito la partita nuova, senza ripassare dal menu.</summary>
    internal static bool Diretto;

    Camera ripresa;
    GameObject neve;
    Vector3 occhio;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Azzera() { Diretto = false; io = null; }

    public static void Apri(Action alContinua, Action allaNuova)
    {
        continua = alContinua;
        nuova = allaNuova;
        if (!io) io = new GameObject(nameof(MenuPrincipale)).AddComponent<MenuPrincipale>();
        if (PlayerPrefs.GetInt("avviso_visto", 0) == 0) Avviso();
        else Schermata();
    }

    /// <summary>Come premere «Continua» o «Nuova partita» senza conferma: per le prove automatiche.</summary>
    public static void Gioca()
    {
        if (!io) return;
        var a = MorningSave.Loaded != null ? continua : nuova;
        Chiudi();
        a?.Invoke();
    }

    static void Chiudi()
    {
        MusicaGioco.Menu(false);
        UIKit.CloseMenu();
        if (io) Destroy(io.gameObject);
        io = null;
    }

    internal static void Ricarica()
    {
        UIKit.Apri(Color.black, null);
        Caricamento.Copri(SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex));
    }

    public static void Torna() { Diretto = false; Ricarica(); }

    public static void Esci()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------------- schermate

    static void Avviso()
    {
        void Avanti() { PlayerPrefs.SetInt("avviso_visto", 1); PlayerPrefs.Save(); Schermata(); }
        var radice = UIKit.Apri(C(0x0b0908, .97f), Avanti);
        var f = Rect(radice, "Avviso contenuti", 0, 0, 760, 420, Center);
        Print(f, "Prima di entrare", 40, Gold, 0, 0, 760, 60, TextAnchor.MiddleCenter, Serif, true);
        Print(f, "In questa storia una donna è morta da poco, suo marito ogni tanto beve e in paese c'è gente che una mattina non si trova più.\n\nSangue non se ne vede. Se non è serata, la bottega apre anche domani.",
            26, Milk, 40, 90, 680, 210, TextAnchor.MiddleCenter, Serif);
        UIKit.Fuoco(UIKit.Tasto(f, "Avanti", 250, 330, 260, 56, Avanti, TextAnchor.MiddleCenter, 28, Milk));
    }

    public static void Schermata()
    {
        MusicaGioco.Menu(true);
        var radice = UIKit.Apri(Color.clear, null);
        var s = GameState.Current;

        // l'insegna, appesa a due catene
        Color verde = C(0x172b29), oro = C(0xe4b879);
        Box(radice, C(0x1a1612), 130, 0, 5, 36);
        Box(radice, C(0x1a1612), 615, 0, 5, 36);
        var insegna = Rect(radice, "Insegna", 60, 34, 630, 196);
        Box(insegna, verde, 0, 0, 630, 196);
        Box(insegna, oro, 10, 10, 610, 3); Box(insegna, oro, 10, 183, 610, 3);
        Box(insegna, oro, 10, 10, 3, 176); Box(insegna, oro, 617, 10, 3, 176);
        Shadowed(Print(insegna, "YOU ARE WHAT\nYOU EAT", 56, Milk, 15, 20, 600, 130, TextAnchor.MiddleCenter, Serif, true));
        Print(insegna, "SERRANIVERA   ·   NATALE 1996", 19, oro, 15, 150, 600, 28, TextAnchor.MiddleCenter, BottegaUI.Type, true);

        // lo scontrino con le voci
        var salvata = MorningSave.Loaded;
        float alto = 56 + (salvata != null ? 80 : 0) + 4 * 56 + 46;
        var foglio = Rect(radice, "Scontrino", 115, 248, 520, alto);
        Sheet(foglio, Paper);
        Print(foglio, "ALIMENTARI DA ANNA", 21, Red, 30, 16, 460, 30, TextAnchor.MiddleCenter, BottegaUI.Type, true);
        float y = 54;
        Button primo = null;
        void Voce(string testo, Action azione)
        {
            var b = UIKit.Tasto(foglio, testo, 30, y, 460, 52, azione, TextAnchor.MiddleLeft, 27);
            if (!primo) primo = b;
            y += 56;
        }
        if (salvata != null)
        {
            var b = UIKit.Tasto(foglio, "Continua", 30, y, 460, 76, () => { var a = continua; Chiudi(); a(); }, TextAnchor.UpperLeft, 29);
            Print(b.transform, $"giorno {s.Day}  ·  {HUD.Date(s)}  ·  L. {HUD.Lire(s.Money.Savings)}", 17, Ink, 14, 44, 432, 26, TextAnchor.MiddleLeft, BottegaUI.Type);
            primo = b;
            y += 80;
        }
        Voce("Nuova partita", () =>
        {
            if (MorningSave.Loaded != null) nuova(); // chiede conferma sopra al menu
            else { var a = nuova; Chiudi(); a(); }
        });
        Voce("Opzioni", () => Opzioni.Apri(Schermata));
        Voce("Crediti", () => Crediti.Apri(Schermata));
        Voce("Esci", Esci);
        Print(foglio, "- - -  grazie e arrivederci  - - -", 16, Ink, 30, y + 8, 460, 26, TextAnchor.MiddleCenter, BottegaUI.Type);

        if (salvata == null && MorningSave.ReadError)
            Shadowed(Print(radice, MorningSave.Vecchio ? "La partita salvata era di una versione vecchia: si ricomincia dal 16 dicembre."
                : "Salvataggio illeggibile: si ricomincia dal 16 dicembre.", 20, Milk, 115, 248 + alto + 14, 560, 52, TextAnchor.UpperLeft, Serif));

        var versione = Rect(radice, "Versione", -24, -18, 200, 30, BR);
        Shadowed(Print(versione, "v " + Application.version, 18, Milk, 0, 0, 200, 30, TextAnchor.MiddleRight, BottegaUI.Type, true));
        UIKit.Fuoco(primo);
    }

    // ---------------------------------------------------------------- la ripresa

    IEnumerator Start()
    {
        NataleInPaese.Coperta = .7f;
        var principale = Camera.main;
        if (!principale) yield break;
        ripresa = new GameObject("Ripresa del menu").AddComponent<Camera>();
        ripresa.transform.SetParent(transform, false);
        ripresa.CopyFrom(principale);
        ripresa.depth = principale.depth + 10;
        ripresa.cullingMask = principale.cullingMask & ~(1 << Braccia.LayerPrimaPersona);
        ripresa.fieldOfView = Campo;
        ripresa.farClipPlane = 600;
        ripresa.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        yield return null; // paese e neve devono essere montati
        yield return null;
        float suolo = Canolo.GroundAt(Guarda.x, Guarda.z);
        Vector3 verso = Guarda + Vector3.up * suolo;
        occhio = Occhio + Vector3.up * Canolo.GroundAt(Occhio.x, Occhio.z);
        if (Physics.Linecast(verso + (occhio - verso).normalized * 1.5f, occhio, out var muro, ~0, QueryTriggerInteraction.Ignore))
            occhio = muro.point + (verso - occhio).normalized * .4f; // qualcosa in mezzo: ci si mette davanti
        ripresa.transform.position = occhio;
        ripresa.transform.LookAt(verso);

        // la neve del gioco segue il giocatore, che è in casa: davanti alla camera ne va una copia
        var paese = FindAnyObjectByType<NataleInPaese>();
        var fiocchi = paese ? paese.transform.Find("Neve") : null;
        if (!fiocchi) yield break;
        neve = Instantiate(fiocchi.gameObject, transform);
        neve.transform.position = occhio + Vector3.ProjectOnPlane(verso - occhio, Vector3.up).normalized * 8 + Vector3.up * 5;
        var p = neve.GetComponent<ParticleSystem>();
        var main = p.main;
        main.useUnscaledTime = true; // il menu ha il tempo fermo
        var e = p.emission;
        e.rateOverTime = 150;
        p.Simulate(9, true, true);
        p.Play();
    }

    void Update()
    {
        if (!ripresa || occhio == default) return;
        float t = Time.unscaledTime * .11f;
        ripresa.transform.position = occhio + ripresa.transform.right * (Mathf.Sin(t) * Deriva * .02f)
            + new Vector3(Mathf.Sin(t) * Deriva, Mathf.Sin(t * .7f) * Deriva * .2f, 0);
    }

    // chiuso da fuori (le prove): via anche la camera
    void LateUpdate() { if (!UIKit.MenuOpen || Regia.InScena) { io = null; Destroy(gameObject); } }

    void OnDestroy() => NataleInPaese.Coperta = null;
}

/// <summary>Schermata di caricamento: copre il mondo mentre si monta e sparisce a scena pronta.</summary>
public sealed class Caricamento : MonoBehaviour
{
    AsyncOperation attesa;
    int fotogrammi;
    static Caricamento io;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Avvio() => Copri(null);

    public static void Copri(AsyncOperation op)
    {
        if (!io)
        {
            var go = new GameObject(nameof(Caricamento));
            DontDestroyOnLoad(go);
            io = go.AddComponent<Caricamento>();
            var tela = go.AddComponent<Canvas>();
            tela.renderMode = RenderMode.ScreenSpaceOverlay;
            tela.sortingOrder = 500;
            var scala = go.AddComponent<CanvasScaler>();
            scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scala.referenceResolution = new Vector2(1600, 900);
            scala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            UIKit.Place((RectTransform)UIKit.Panel(go.transform, C(0x0b0908)).transform, Vector2.zero, Vector2.one);
            var t = Rect(go.transform, "Scritta", 0, 0, 900, 120, Center);
            Print(t, "Si alza la serranda…", 34, Milk, 0, 0, 900, 120, TextAnchor.MiddleCenter, Serif);
        }
        io.attesa = op;
        io.fotogrammi = 0;
    }

    // ponytail: tre fotogrammi a scena pronta bastano (mondo e menu nascono negli Start del primo)
    void Update()
    {
        if (attesa != null && !attesa.isDone) return;
        if (++fotogrammi >= 3) { io = null; Destroy(gameObject); }
    }
}
