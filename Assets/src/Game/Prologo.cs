using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Var = PrologoMusica.Variazione;

/// <summary>
/// Il prologo «Anna»: dieci quadri. Dove si sta in piedi si cammina liberi, piano; dove si è seduti ci si guarda intorno.
/// Quello che Anna impara lo scrive nel suo quaderno, e la pagina si legge mentre la scrive. Il bacio lo dà il giocatore.
/// Non tocca lo stato della partita; alla fine rimette tutto com'era. Si salta tenendo premuto il tasto del salto.
/// Prova: menu "Prologo/Quadro N" (solo editor) o Prologo.Vai(n) in Play.
/// </summary>
public sealed partial class Prologo : MonoBehaviour
{
    static Prologo attivo;
    static bool visto; // una volta per sessione: "Ricomincia" non lo ripropone (si rivede dalla pausa)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Azzera() { visto = false; attivo = null; mancanti.Clear(); }

    /// <summary>A nuova partita, prima del giorno 1.</summary>
    public static void Avvia(Action fine) { if (!visto) Parti(1, fine); }

    /// <summary>Dalla pausa, o per provare un quadro (da lì in avanti).</summary>
    public static void Vai(int quadro = 1)
    {
        if (attivo) return;
        var p = WorldAnchors.Player;
        var mani = p ? p.GetComponent<PlayerInteraction>() : null;
        if (!p || GameFlow.LuogoDi(p.position) != Luogo.Casa || Cose.Seduto || Mezzo.Guidato || NPCManager.Open || Door.Occupata
            || CucinaInsieme.InCorso || PranzoScena.InCorso || NovenaScena.InCorso || PerMano.Tenuta || mani && mani.IsHoldingItem())
            UIKit.Toast("Il prologo si rivede da casa, in piedi, a mani vuote e con la bottega chiusa.", 5);
        else Parti(quadro, null);
    }

    /// <summary>Si può mettere in pausa (non a metà di un bacio).</summary>
    public static bool Pausabile => attivo && attivo.pronto && !attivo.regia;

    static void Parti(int quadro, Action fine)
    {
        if (attivo || Regia.InScena || !WorldAnchors.Player || !Camera.main) return;
        visto = true;
        attivo = new GameObject(nameof(Prologo)).AddComponent<Prologo>();
        attivo.allaFine = fine;
        attivo.StartCoroutine(attivo.Racconto(Mathf.Clamp(quadro, 1, 10)));
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Prologo/Quadro 1")] static void P1() => Vai(1);
    [UnityEditor.MenuItem("Prologo/Quadro 2")] static void P2() => Vai(2);
    [UnityEditor.MenuItem("Prologo/Quadro 3")] static void P3() => Vai(3);
    [UnityEditor.MenuItem("Prologo/Quadro 4")] static void P4() => Vai(4);
    [UnityEditor.MenuItem("Prologo/Quadro 5")] static void P5() => Vai(5);
    [UnityEditor.MenuItem("Prologo/Quadro 6")] static void P6() => Vai(6);
    [UnityEditor.MenuItem("Prologo/Quadro 7")] static void P7() => Vai(7);
    [UnityEditor.MenuItem("Prologo/Quadro 8")] static void P8() => Vai(8);
    [UnityEditor.MenuItem("Prologo/Quadro 9")] static void P9() => Vai(9);
    [UnityEditor.MenuItem("Prologo/Quadro 10")] static void P10() => Vai(10);
#endif

    Action allaFine;
    Transform player;
    Camera cam;
    bool pronto, libero, regia; // libero = cammina il giocatore; regia = la camera la muove il codice
    float yaw, pitch, baseYaw, basePitch, occhi, ora, oraScena, saltare;
    Vector3 posa0, camPosa0;
    Quaternion giro0;
    bool pausa0;
    Image nero;
    Text data, salta;
    RectTransform pagina;
    AudioSource musica, effetti;
    Material caldo;
    Light lampada, finestra;
    ColorAdjustments colori;
    VolumeProfile profilo;
    AudioClip tin;
    readonly List<Behaviour> spenti = new List<Behaviour>();
    readonly List<Renderer> nascosti = new List<Renderer>();

    // ---------------- apertura e chiusura ----------------

    void Prepara()
    {
        player = WorldAnchors.Player; cam = Camera.main;
        posa0 = player.position; giro0 = player.rotation; camPosa0 = cam.transform.localPosition;
        occhi = cam.transform.position.y - player.position.y;
        ora = GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f;
        pausa0 = TimeManager.Paused;
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.enabled && !c.GetComponentInParent<Fumetto>() && c != UIKit.Ensure().Canvas) { c.enabled = false; spenti.Add(c); }
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) // la lampada di casa: la luce la decide il quadro
            if (l.enabled && (l.transform.position - Casa(3.5f, 2.3f, 2.5f)).sqrMagnitude < 25) { l.enabled = false; spenti.Add(l); }
        PlayerInteraction.Looking = null;
        UIKit.Toast("", 0);
        VillageDay.Deserto = true; // i paesani del 1996 non c'entrano
        Regia.Inizia("prologo"); // comandi fermi, stato "in scena", la Giulia di casa sparisce
        UIKit.Toast("", 0); Regia.Didascalia(""); // il salto lo dice già la scritta in basso a destra
        foreach (var f in FindObjectsByType<VillageFigure>(FindObjectsSortMode.None)) // i paesani
            foreach (var r in f.GetComponentsInChildren<Renderer>())
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; nascosti.Add(r); }

        var tela = new GameObject("Tela del prologo").AddComponent<Canvas>();
        tela.transform.SetParent(transform, false);
        tela.renderMode = RenderMode.ScreenSpaceOverlay; tela.sortingOrder = 90; // sotto ai menu: la pausa si deve vedere
        var scala = tela.gameObject.AddComponent<CanvasScaler>();
        scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scala.referenceResolution = new Vector2(1600, 900);
        nero = new GameObject("Nero").AddComponent<Image>();
        nero.transform.SetParent(tela.transform, false);
        nero.rectTransform.anchorMin = Vector2.zero; nero.rectTransform.anchorMax = Vector2.one;
        nero.rectTransform.offsetMin = nero.rectTransform.offsetMax = Vector2.zero;
        nero.color = Color.black;
        data = Scritta(tela.transform, 54, new Vector2(.5f, .5f), TextAnchor.MiddleCenter);
        salta = Scritta(tela.transform, 18, new Vector2(.8f, .05f), TextAnchor.MiddleRight);

        musica = gameObject.AddComponent<AudioSource>(); musica.volume = .5f; Suono.Instrada(musica, Canale.Musica).ignoreListenerPause = true;
        effetti = gameObject.AddComponent<AudioSource>(); effetti.volume = .4f; Suono.Instrada(effetti, Canale.Effetti).ignoreListenerPause = true;
        var d = new float[4410];
        for (int i = 0; i < d.Length; i++) { float t = i / 22050f; d[i] = .4f * Mathf.Exp(-28 * t) * (Mathf.Sin(t * 13200) + .5f * Mathf.Sin(t * 20500)); }
        tin = AudioClip.Create("tin", d.Length, 1, 22050, false); tin.SetData(d, 0);
        caldo = new Material(WorldBuilder.Mat(new Color(1, .42f, .08f), true));
        caldo.SetColor("_EmissionColor", new Color(.55f, .2f, .02f));

        profilo = ScriptableObject.CreateInstance<VolumeProfile>();
        colori = profilo.Add<ColorAdjustments>(true);
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true; volume.priority = 100; volume.sharedProfile = profilo;
        pronto = true;
    }

    static Text Scritta(Transform p, int corpo, Vector2 ancora, TextAnchor allinea)
    {
        var t = new GameObject("Testo").AddComponent<Text>();
        t.transform.SetParent(p, false);
        t.font = BottegaUI.Serif;
        BottegaUI.Shadowed(t);
        t.fontSize = corpo; t.alignment = allinea; t.color = new Color(.95f, .9f, .8f, .9f);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = ancora;
        t.rectTransform.sizeDelta = new Vector2(allinea == TextAnchor.MiddleCenter ? 1300 : 520, 90);
        t.raycastTarget = false;
        return t;
    }

    void Chiudi()
    {
        StopAllCoroutines();
        Ripristina();
        var poi = allaFine;
        attivo = null;
        Destroy(gameObject);
        poi?.Invoke();
    }

    void Ripristina()
    {
        if (!pronto) return;
        pronto = false;
        Suggerimento.Nascondi();
        ManiGiu();
        NataleInPaese.Coperta = null;
        Addobbi(true);
        if (scena) Destroy(scena.gameObject);
        Braccia.Nascoste = false;
        Braccia.Reggi(0, null, default); Braccia.Reggi(1, null, default);
        foreach (var r in nascosti) if (r) r.forceRenderingOff = false;
        foreach (var b in spenti) if (b) b.enabled = true;
        VillageDay.Deserto = false;
        Comandi(false); // col controller acceso lo spostamento può non valere
        player.SetPositionAndRotation(posa0, giro0);
        Physics.SyncTransforms();
        cam.transform.localPosition = camPosa0;
        cam.transform.localRotation = Quaternion.identity;
        Regia.Fine();
        if (profilo) Destroy(profilo);
        if (caldo) Destroy(caldo);
        TimeManager.SetClock(ora);
        TimeManager.Paused = pausa0;
    }

    void OnDestroy() { if (attivo == this) attivo = null; }

    // ---------------- sguardo, salto ----------------

    void Update()
    {
        if (!pronto) return;
        saltare = Tasti.Tenuto(Azione.Salta) && !UIKit.MenuOpen ? saltare + Time.unscaledDeltaTime : 0;
        salta.text = saltare > 0 ? "salto" + new string('.', 1 + (int)(saltare * 3)) : $"tieni premuto {Tasti.Nome(Azione.Salta)} per saltare";
        salta.color = new Color(1, 1, 1, saltare > 0 ? .8f : .28f);
        if (saltare >= 1.5f) Chiudi();
    }

    void LateUpdate()
    {
        if (!pronto) return;
        TimeManager.Paused = true;
        TimeManager.SetClock(oraScena); // ogni quadro ha la sua luce
        if (libero || UIKit.MenuOpen) return;
        FPSController.InputBlocked = true; // la pausa, chiudendosi, lo riapre
        if (regia) return;
        // seduti ci si guarda intorno
        yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * 1.6f * Opzioni.Sensibilita, -75, 75);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 1.6f * Opzioni.Sensibilita * Opzioni.VersoY, -40, 40);
        player.rotation = Quaternion.Euler(0, baseYaw + yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(Mathf.Clamp(basePitch + pitch, -70, 70), 0, 0);
    }

    /// <summary>Fermo a (x, z) con gli occhi all'altezza data, rivolto verso il punto.</summary>
    void Inquadra(Vector3 piedi, float altezza, Vector3 verso)
    {
        Comandi(false);
        cam.transform.localPosition = camPosa0;
        player.position = new Vector3(piedi.x, piedi.y + altezza - occhi, piedi.z);
        var d = verso - new Vector3(piedi.x, piedi.y + altezza, piedi.z);
        baseYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        basePitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        yaw = pitch = 0;
    }

    /// <summary>In piedi, e si va dove si vuole (piano: FPSController rallenta in scena).</summary>
    void Libero(Vector3 piedi, Vector3 verso)
    {
        Comandi(false);
        cam.transform.localPosition = camPosa0;
        player.SetPositionAndRotation(piedi, Quaternion.LookRotation(Vector3.ProjectOnPlane(verso - piedi, Vector3.up)));
        Physics.SyncTransforms();
        Comandi(true);
        player.GetComponent<FPSController>().ResetView();
    }

    void Comandi(bool cammina)
    {
        libero = cammina;
        FPSController.InputBlocked = !cammina;
        player.GetComponent<FPSController>().enabled = cammina;
        player.GetComponent<CharacterController>().enabled = cammina;
    }

    void Tavolata()
    {
        NataleModelli.Cosa(scena, Tavola.Centro + Vector3.up * .81f, new Vector3(1.8f, .04f, 1.05f), new Color(.93f, .9f, .85f));
        Inquadra(Tavola.Padre + Vector3.left * .05f, 1.25f, Casa(4.4f, 1.05f, 3.2f));
    }

    // ---------------- mattoni del racconto ----------------

#if UNITY_EDITOR
    public static bool Auto; // prove: i gesti si fanno da soli
#else
    public static bool Auto => false;
#endif

    static IEnumerator Attendi(float s) { yield return new WaitForSeconds(s); }

    IEnumerator Sfuma(float a, float durata)
    {
        float da = nero.color.a;
        for (float t = 0; t < durata; t += Time.deltaTime)
        {
            nero.color = new Color(0, 0, 0, Mathf.Lerp(da, a, t / durata));
            yield return null;
        }
        nero.color = new Color(0, 0, 0, a);
    }

    /// <summary>Sul nero, quando siamo; poi si apre.</summary>
    IEnumerator Anno(string quando)
    {
        data.text = quando;
        yield return Attendi(1.8f);
        data.text = "";
        yield return Sfuma(0, 1.4f);
    }

    /// <summary>Aspetta il tasto. Il suggerimento compare solo se guardi la cosa giusta, e abbastanza da vicino (vicino = 0: da dove sei).</summary>
    IEnumerator Premi(string verbo, Func<Vector3> dove = null, float vicino = 0)
    {
        float t = 0;
        while (true)
        {
            yield return null;
            if (UIKit.MenuOpen) { Suggerimento.Nascondi(); continue; }
            t += Time.deltaTime;
            if (Auto && t > 1.5f) break;
            if (!Mira(dove, vicino)) { Suggerimento.Nascondi(); continue; }
            Suggerimento.Mostra(verbo, Azione.Usa, false, 0);
            if (Tasti.Giu(Azione.Usa)) break;
        }
        Suggerimento.Nascondi();
    }

    bool Mira(Func<Vector3> dove, float vicino)
    {
        if (dove == null) return true;
        var d = dove() - cam.transform.position;
        return Vector3.Angle(cam.transform.forward, d) < 30 && (vicino <= 0 || new Vector2(d.x, d.z).magnitude < vicino);
    }

    /// <summary>Un gesto che dura: va avanti finché il tasto è tenuto, si ferma se lo lasci. Ogni passo riceve l'avanzamento 0-1.</summary>
    IEnumerator Tieni(string verbo, float secondi, Gesto gesto, Func<Vector3> dove, Action<float> passo, float vicino = 0)
    {
        for (float k = 0; k < 1;)
        {
            yield return null;
            bool puo = !UIKit.MenuOpen && (Auto || Mira(dove, vicino));
            if (puo) Suggerimento.Mostra(verbo, Azione.Usa, true, k); else Suggerimento.Nascondi();
            if (!puo || !Auto && !Tasti.Tenuto(Azione.Usa)) { ManiGiu(); continue; }
            Mani(gesto, dove);
            k = Mathf.Min(1, k + Time.deltaTime / secondi);
            passo(k);
        }
        ManiGiu();
        Suggerimento.Nascondi();
    }

    static void Mani(Gesto g, Func<Vector3> dove) => Braccia.Tieni(g, dove);
    static void ManiGiu() => Braccia.Lascia();
    void Mano(Gesto g, Vector3 dove) => Braccia.Fai(g, dove);

    /// <summary>Una frase nella nuvoletta, e il tempo di leggerla.</summary>
    static IEnumerator Dice(VillageFigure chi, string testo)
    {
        chi.Parla(testo, 14);
        float max = 2.2f + testo.Length * .07f;
        for (float t = 0; t < max && (t < 1.2f || Fumetto.Sta(chi)); t += Time.deltaTime)
        {
            Regia.Didascalia(Regia.Sotto(chi, chi.Persona.Name, testo, Fumetto.Sta(chi))); // se le dai le spalle si legge in basso
            yield return null;
        }
        Regia.Didascalia("");
    }

    // ---- il quaderno: Anna scrive, e si legge quello che scrive ----

    IEnumerator Scrive(VillageFigure anna, string testo, float resta = 3.5f)
    {
        anna.Gesto = Gesture.Scrive;
        var tela = nero.transform.parent;
        bool aDestra = cam.WorldToViewportPoint(anna.Testa.position) is var v && !(v.z > 0 && v.x > .5f && v.x < 1.1f); // mai davanti a lei
        pagina = BottegaUI.Rect(tela, "Pagina del quaderno", aDestra ? -70 : 70, 0, 450, 540, new Vector2(aDestra ? 1 : 0, .5f));
        BottegaUI.Sheet(pagina, BottegaUI.Paper, false);
        BottegaUI.Box(pagina, BottegaUI.C(0xc8561c), 0, 0, 12, 540); // il dorso arancione, come il quaderno sul tavolo
        for (int i = 0; i < 11; i++) BottegaUI.Box(pagina, BottegaUI.C(0x6f8fae, .3f), 34, 104 + i * 38, 384, 1);
        BottegaUI.Print(pagina, "Quaderno di Anna", 21, BottegaUI.Red, 36, 26, 380, 34, TextAnchor.MiddleLeft, BottegaUI.Type, true);
        var t = BottegaUI.Print(pagina, "", 25, BottegaUI.C(0x27324a), 38, 74, 380, 440, TextAnchor.UpperLeft, BottegaUI.Serif);
        t.fontStyle = FontStyle.Italic; t.lineSpacing = 1.3f;
        Suono.Ui("quaderno");
        for (float n = 0; n < testo.Length; n += Time.deltaTime * 26 * Mathf.Max(.7f, Opzioni.VelocitaTesto))
        {
            t.text = testo.Substring(0, (int)n) + "<color=#00000000>" + testo.Substring((int)n) + "</color>";
            yield return null;
        }
        t.text = testo;
        anna.Gesto = Gesture.Nessuno;
        yield return Attendi(resta);
        ViaPagina();
    }

    static void Addobbi(bool ci) { if (NataleInPaese.Addobbi) NataleInPaese.Addobbi.gameObject.SetActive(ci); }

    void ViaPagina() { if (pagina) Destroy(pagina.gameObject); pagina = null; }

    // ---- musica ----

    void Suona(Var v, float volume = .5f)
    {
        musica.Stop();
        musica.clip = PrologoMusica.Clip(v);
        musica.loop = v != Var.DueNote;
        musica.volume = volume;
        musica.Play();
    }

    IEnumerator Zittisci(float durata)
    {
        float da = musica.volume;
        for (float t = 0; t < durata; t += Time.deltaTime) { musica.volume = da * (1 - t / durata); yield return null; }
        musica.Stop();
    }

    // ---- il bacio: lo dai tu, e ti chini tu ----

    IEnumerator Bacia(VillageFigure chi, string verbo, float vicino = 1.9f)
    {
        chi.Sguardo = cam.transform;
        yield return Premi(verbo, () => chi.Testa.position + Vector3.up * .12f, libero ? vicino : 0);
        bool camminava = libero;
        Comandi(false);
        regia = true;
        var t = cam.transform;
        Vector3 da = t.position; Quaternion giro = t.rotation;
        // si gira verso di te, se è in piedi
        if (!chi.Seated)
        {
            var verso = Vector3.ProjectOnPlane(da - chi.transform.position, Vector3.up);
            var a = Quaternion.LookRotation(verso);
            for (float k = 0; k < 1; k += Time.deltaTime / .6f) { chi.transform.rotation = Quaternion.Slerp(chi.transform.rotation, a, k * .3f); yield return null; }
        }
        chi.Umore = Umore.Sorride;
        Vector3 Fronte() => chi.Testa.TransformPoint(0, .2f, .12f);
        var fuori = Vector3.ProjectOnPlane(da - Fronte(), Vector3.up).normalized; // da che parte arrivi: mai attraverso la testa
        float distanza = Mathf.Max(.2f, cam.nearClipPlane + .1f);
        for (float k = 0; k < 1; k += Time.deltaTime / 2.6f)
        {
            float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k < .5f ? k / .38f : (1 - k) / .38f));
            var f = Fronte();
            t.position = Vector3.Lerp(da, f + fuori * distanza + Vector3.up * .02f, u);
            t.rotation = Quaternion.Slerp(giro, Quaternion.LookRotation(f - t.position + Vector3.down * .02f), u);
            nero.color = new Color(.05f, .02f, 0, Mathf.Clamp01(u * 5 - 4) * .85f); // chiudi gli occhi
            yield return null;
        }
        nero.color = Color.clear;
        t.SetPositionAndRotation(da, giro);
        regia = false;
        if (camminava) Comandi(true);
    }

    // ---- chi si muove ----

    /// <summary>Va a piedi per quei punti, a passo d'uomo, girandosi piano.</summary>
    static IEnumerator Vai(VillageFigure f, float passo, params Vector3[] via)
    {
        f.Seated = false;
        var t = f.transform;
        foreach (var a in via)
            while ((a - t.position).sqrMagnitude > .0004f)
            {
                var d = a - t.position; d.y = 0;
                if (d.sqrMagnitude > .0001f) t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(d), 300 * Time.deltaTime);
                t.position = Vector3.MoveTowards(t.position, a, passo * Time.deltaTime);
                yield return null;
            }
    }

    static IEnumerator Volta(Transform t, Vector3 verso)
    {
        var a = Quaternion.LookRotation(Vector3.ProjectOnPlane(verso - t.position, Vector3.up));
        while (Quaternion.Angle(t.rotation, a) > 1) { t.rotation = Quaternion.RotateTowards(t.rotation, a, 200 * Time.deltaTime); yield return null; }
    }

    static IEnumerator Muovi(Transform t, Vector3 a, float durata)
    {
        var da = t.position;
        for (float k = 0; k < 1; k += Time.deltaTime / durata) { t.position = Vector3.Lerp(da, a, Mathf.SmoothStep(0, 1, k)); yield return null; }
        t.position = a;
    }

    // stagione e umore: colore delle luci e saturazione; il quaderno ha luce sua e resta caldo
    void Luce(int lampadaRgb, float forza, int finestraRgb, float forzaFinestra, float saturazione)
    {
        lampada = WorldBuilder.Lamp(scena, Casa(4f, 2.3f, 2.6f), BottegaUI.C(lampadaRgb), forza, 8);
        finestra = WorldBuilder.Lamp(scena, Casa(6.5f, 1.7f, 4.2f), BottegaUI.C(finestraRgb), forzaFinestra, 6);
        colori.saturation.Override(saturazione);
    }

    // ---------------- racconto ----------------

    IEnumerator Racconto(int primo)
    {
        while (UIKit.MenuOpen) yield return null;
        Prepara();
        var quadri = new Func<IEnumerator>[] { Serranda, PrimaCena, Ballo, Culla, Farina, PranzoFelice, Scomparse, Malattia, TerzoPiatto, Surgelati };
        for (int i = primo - 1; i < quadri.Length; i++)
        {
            if (scena) Destroy(scena.gameObject);
            scena = new GameObject("Quadro " + (i + 1)).transform;
            scena.SetParent(transform, false);
            ViaPagina();
            NataleInPaese.Coperta = null;
            oraScena = i == 0 ? 10 : i == 1 || i == 2 || i == 6 || i > 7 ? 19 : 11;
            segno = i >= 4 ? 1 : 0;
            Addobbi(i == 5);
            colori.postExposure.Override(0);
            Braccia.Nascoste = false;
            Braccia.Reggi(1, null, default);
            yield return quadri[i]();
            yield return Sfuma(1, 1.2f);
        }
        Chiudi();
    }

    // 1. L'apertura. La serranda la alza Anna, il cartello lo gira lei.
    IEnumerator Serranda()
    {
        colori.saturation.Override(18);
        colori.postExposure.Override(.9f);
        float x = WorldBuilder.DoorX, suolo = Canolo.GroundAt(x, -1.2f) + .15f;
        NataleInPaese.Coperta = 0; // è primavera
        WorldBuilder.Lamp(scena, new Vector3(x - 1.2f, suolo + 3, -4.2f), new Color(1, .9f, .72f), 3, 9); // il sole di mattina arriva sotto il portico
        var stecche = new Transform[15];
        for (int i = 0; i < stecche.Length; i++)
            stecche[i] = Pezzo(scena, i % 2 == 0 ? 0x5f7d6a : 0x56715f, x, suolo + .08f + .158f * i, -.34f, 1.3f, .15f, .035f);
        var cartello = new GameObject("Cartello").transform;
        cartello.SetParent(scena, false);
        cartello.position = new Vector3(x + .22f, 1.5f, -.27f); // davanti a quello vero
        Pezzo(cartello, 0xede3c7, 0, 0, 0, .36f, .2f, .012f);
        var scritta = CounterTools.Display(cartello, new Vector3(0, 0, -.012f), .0075f);
        scritta.text = "CHIUSO"; scritta.color = new Color(.55f, .1f, .08f);

        var anna = Anna(new Vector3(x + .1f, suolo, -.95f), 180);
        Libero(new Vector3(x - .9f, suolo + .05f, -3.1f), new Vector3(x, suolo, -.3f));
        Suona(Var.Vivace);
        anna.Sguardo = cam.transform; anna.Umore = Umore.Sorride;
        yield return Anno("Serranivera, 1984");
        yield return Attendi(1);
        yield return Dice(anna, "Sei pronto? Tiro su.");
        anna.Sguardo = stecche[0];
        yield return Volta(anna.transform, new Vector3(x, suolo, 0));
        anna.Gesto = Gesture.Lavora;
        Suono.Fai("porte/serranda", stecche[4].position, 1, 15);
        for (float k = 0, sentito = 0; k < 1; k += Time.deltaTime / 3.2f)
        {
            for (int i = 0; i < stecche.Length; i++) // si arrotola: quello che supera l'architrave sparisce nel cassone
            {
                float y = .08f + .158f * i + 2.3f * Mathf.SmoothStep(0, 1, k);
                stecche[i].position = new Vector3(x, suolo + y, -.34f);
                stecche[i].gameObject.SetActive(y < 2.36f);
            }
            if (k - sentito > .33f) { sentito = k; Suono.Fai("porte/serranda", stecche[4].position, .8f, 15); }
            yield return null;
        }
        foreach (var s in stecche) s.gameObject.SetActive(false);
        anna.Gesto = Gesture.Nessuno;
        yield return Attendi(.5f);
        anna.Sguardo = cartello;
        anna.Gesto = Gesture.Serve;
        yield return Attendi(.6f);
        Suono.Fai("porte/cartello_giro", cartello.position, 1, 6);
        for (float a = 0; a < 180; a += Time.deltaTime * 420)
        {
            if (a > 90 && scritta.text != "APERTO") { scritta.text = "APERTO"; scritta.color = new Color(.1f, .35f, .15f); }
            cartello.rotation = Quaternion.Euler(0, a > 90 ? a - 180 : a, 0);
            yield return null;
        }
        cartello.rotation = Quaternion.identity;
        anna.Gesto = Gesture.Nessuno;
        anna.Sguardo = cam.transform;
        yield return Volta(anna.transform, player.position);
        yield return Dice(anna, "Aperto. Adesso qualcuno deve entrare.");
        yield return Bacia(anna, "Dalle un bacio");
        yield return Attendi(1);
    }

    // 2. La prima cena, bruciata. Nasce il quaderno.
    IEnumerator PrimaCena()
    {
        Luce(0xffc27a, 2.4f, 0xffa860, 1.6f, 22);
        var fuoco = Casa(2.1f, .92f, 4.55f);
        var pentola = Oggetto("Models/v5/prologo/pentola_bruciata", fuoco, t => Pezzo(t, 0x22201e, 0, .06f, 0, .3f, .12f, .3f, PrimitiveType.Cylinder));
        var fumo = Particelle(pentola, new Color(.2f, .2f, .2f, .45f), .09f, 16, 2, .3f);
        var anna = Anna(Casa(2.1f, 0, 3.95f), 0);
        anna.Gesto = Gesture.Cucina;
        anna.Sguardo = pentola;
        Suona(Var.Vivace, .35f);
        Libero(InCasa(3.4f, 1.1f), fuoco);
        yield return Anno("La sera stessa");
        yield return Attendi(1.5f);
        yield return Dice(anna, "Vieni a vedere. Anzi no, non venire.");
        yield return Premi("Guarda nella pentola", () => fuoco, 2);
        Mano(Gesto.Tocca, fuoco + Vector3.up * .15f);
        anna.Gesto = Gesture.Nessuno;
        anna.Umore = Umore.Ride;
        anna.Sguardo = cam.transform;
        yield return Volta(anna.transform, player.position);
        yield return Dice(anna, "Era sugo. Ti giuro che era sugo.");
        fumo.Stop();
        // va a tavola, prende il quaderno nuovo e se lo segna
        var quaderno = Quaderno(Casa(4.35f, Piano, 2.85f));
        anna.Sguardo = quaderno;
        yield return Vai(anna, 1.2f, Casa(3.05f, 0, 3.6f), Casa(3.05f, 0, 2.1f), Casa(4.35f, 0, 2.1f));
        yield return Volta(anna.transform, Casa(4.35f, 0, 3.2f));
        yield return Dice(anna, "Me lo scrivo, sennò domani lo rifaccio uguale.");
        yield return Scrive(anna, "SUGO DI POMODORO\n\nFuoco basso.\nBASSO.\n\n(la prima volta l'ho bruciato,\nlui l'ha mangiato lo stesso)");
        anna.Umore = Umore.Sorride;
        yield return Bacia(anna, "Dalle un bacio");
        yield return Attendi(1);
    }

    // 3. Il ballo tra gli scaffali.
    IEnumerator Ballo()
    {
        colori.saturation.Override(28);
        var centro = new Vector3(WorldBuilder.DoorX, 0, 2.3f);
        WorldBuilder.Lamp(scena, centro + Vector3.up * 2.4f, new Color(1, .68f, .35f), 2.2f, 7);
        Inquadra(centro + Vector3.back * .48f, 1.62f, centro + new Vector3(0, 1.45f, .48f));
        var anna = Anna(centro + Vector3.forward * .48f, 180);
        anna.Sguardo = cam.transform; anna.Umore = Umore.Sorride;
        Suona(Var.Ballabile);
        yield return Anno("Il primo mese in attivo");
        yield return Attendi(.8f);
        yield return Dice(anna, "Abbiamo finito il pane alle undici. Alle undici!");
        yield return Premi("Prendile la mano", () => anna.Testa.position);
        var mano = anna.ManoDestra;
        Mano(Gesto.Prendi, mano.position);
        yield return Attendi(.3f);
        Braccia.Reggi(1, mano, new Vector3(0, -.02f, -.03f));
        anna.Gesto = Gesture.Serve;
        for (float k = 0; k < 1;)
        {
            yield return null;
            if (UIKit.MenuOpen) { Suggerimento.Nascondi(); continue; }
            Suggerimento.Mostra("Balla", Azione.Usa, true, k);
            if (!Auto && !Tasti.Tenuto(Azione.Usa)) continue;
            k += Time.deltaTime / 9;
            float angolo = 360 * Mathf.SmoothStep(0, 1, k), dondolo = .05f * Mathf.Sin(k * 40);
            var giro = Quaternion.Euler(0, angolo, 0);
            var d = giro * new Vector3(dondolo, 0, .48f);
            anna.transform.SetPositionAndRotation(centro + d, Quaternion.Euler(0, angolo + 180, 4 * Mathf.Sin(k * 40)));
            player.position = new Vector3(centro.x - d.x, player.position.y, centro.z - d.z);
            baseYaw = angolo;
        }
        Suggerimento.Nascondi();
        Braccia.Reggi(1, null, default);
        anna.Gesto = Gesture.Nessuno;
        anna.Umore = Umore.Ride;
        yield return Bacia(anna, "Dalle un bacio");
        yield return Attendi(.8f);
    }

    // 4. Nasce Giulia.
    IEnumerator Culla()
    {
        Luce(0xffc890, 1.8f, 0xffd9a0, 1.4f, 15);
        Arredo(4);
        var culla = Oggetto("Models/v5/prologo/culla", InCasa(3.25f, 2.0f) + Vector3.down * (InCasa(0, 0).y - Regia.Casa.y), t => Pezzo(t, 0x8d5f33, 0, .4f, 0, .5f, .3f, .8f));
        Neonata(culla);
        Inquadra(Casa(3.25f, 0, 1.1f), 1.3f, culla.position + Vector3.up * .5f);
        var anna = Anna(Casa(2.55f, 0, 2.3f), 110);
        anna.Sguardo = culla; anna.Umore = Umore.Stanco;
        Suona(Var.NinnaNanna);
        yield return Anno("1988");
        yield return Attendi(1);
        yield return Dice(anna, "Piano. Se smetti se ne accorge.");
        float ultimo = 0;
        Vector3 Sponda() => culla.TransformPoint(.2f, .62f, -.33f);
        yield return Tieni("Culla Giulia", 6, Gesto.Tocca, Sponda, k =>
        {
            culla.rotation = Quaternion.Euler(0, 0, 6 * Mathf.Sin(k * Mathf.PI * 8));
            if (Time.time - ultimo > 1.4f) { ultimo = Time.time; Suono.Fai("prologo/culla", culla.position, 1, 4); }
        });
        culla.rotation = Quaternion.identity;
        anna.Umore = Umore.Sorride;
        yield return Dice(anna, "Dorme.");
        yield return Scrive(anna, "GIULIA\n\nTre chili e due.\n\nSe piange: cullare, cantare.\nSe piange ancora: portarla\nin cucina quando faccio il pane.\nL'odore la calma.");
        yield return Bacia(anna, "Dalle un bacio");
        yield return Attendi(.8f);
    }

    // 5. Il pane, in tre.
    IEnumerator Farina()
    {
        Luce(0xffc27a, 2.3f, 0xfff0c0, 1.9f, 22);
        Arredo(5);
        var anna = Anna(Tavola.Anna + Vector3.back * .1f, 0, 1);
        var giulia = Giulia(Tavola.Giulia + new Vector3(0, .42f, .05f), 180, 4);
        Tavolata();
        var asse = Oggetto("Models/v5/prologo/spianatoia", Casa(4.25f, Piano, 3.2f), t => Pezzo(t, 0xc9a06a, 0, .012f, 0, .7f, .024f, .5f), 90);
        var pasta = Pezzo(scena, 0xe9d29a, 0, 0, 0, .24f, .12f, .24f, PrimitiveType.Sphere);
        var sopra = Casa(4.05f, Piano + .09f, 3.2f);
        pasta.position = sopra;
        var sbuffo = Particelle(pasta, new Color(1, .98f, .94f, .5f), .03f, 0, .8f, .25f);
        anna.Sguardo = giulia.Testa; giulia.Sguardo = pasta;
        giulia.Gesto = Gesture.Lavora;
        giulia.Umore = anna.Umore = Umore.Sorride;
        Suona(Var.NinnaNanna, .4f);
        yield return Anno("1992");
        yield return Attendi(1);
        yield return Dice(giulia, "Mamma, è cruda? Posso?");
        yield return Dice(anna, "Un pezzetto. E tu impasta, che si asciuga.");
        anna.Sguardo = pasta;
        float ultimo = 0;
        yield return Tieni("Impasta", 6, Gesto.Impasta, () => sopra + Vector3.up * .06f, k =>
        {
            float a = k * Mathf.PI * 9;
            pasta.localScale = new Vector3(.24f + .05f * Mathf.Sin(a), .12f - .03f * Mathf.Abs(Mathf.Sin(a)), .24f - .04f * Mathf.Sin(a));
            if (Time.time - ultimo > .7f) { ultimo = Time.time; sbuffo.Emit(10); }
        });
        giulia.Gesto = Gesture.Nessuno;
        giulia.Umore = Umore.Preoccupato;
        giulia.Sguardo = anna.Testa; anna.Sguardo = giulia.Testa;
        yield return Dice(giulia, "Mamma, hai la fronte sporca.");
        yield return Dice(anna, "Non è sporco, non viene via. Ce l'hai pure tu, sai? E papà.");
        giulia.Umore = Umore.Ride;
        yield return Dice(giulia, "Allora siamo una squadra!");
        Quaderno(Casa(4.75f, Piano, 2.85f));
        yield return Scrive(anna, "PANE\n\nLa farina di Rosa, il suo lievito,\nacqua, sale. Tempo: tanto.\n\nImpasta lui, che ha le mani grandi.\nMetà pasta la mangia Giulia.\n\n(Il segno in fronte: chiesto al\ndottore. Dice che non è niente.)");
        yield return Bacia(giulia, "Dai un bacio a Giulia");
        yield return Attendi(.8f);
    }

    // 6. Un Natale felice: a tavola, poi fuori nella neve.
    IEnumerator PranzoFelice()
    {
        Luce(0xffb660, 2.6f, 0xcfe0ff, 1.2f, 30);
        Arredo(6);
        var anna = Anna(Tavola.Anna, 0, 1);
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .13f, 180, 6);
        anna.Seated = giulia.Seated = true;
        anna.Sguardo = giulia.Testa; giulia.Sguardo = anna.Testa;
        anna.Umore = giulia.Umore = Umore.Sorride;
        Tavolata();
        var ricette = Natale.Piatti(GameState.Current); // legge i nomi, non tocca lo stato
        for (int i = 0; i < ricette.Count; i++)
        {
            var piatto = ricette[i]; piatto.Presente = true;
            Tavola.Ricetta(scena, i, piatto, Portata.Vera);
        }
        Suona(Var.Festa);
        yield return Anno("Natale 1994");
        yield return Attendi(1.5f);
        yield return Dice(giulia, "Li hai fatti tutti e cinque?");
        yield return Dice(anna, "Tutti e cinque. E adesso li scrivo per bene.");
        yield return Scrive(anna, "IL PRANZO DI NATALE\n\n1. Pane\n2. Maccheroni al ferretto\n3. Stocco alla mammolese\n4. Cicoria e fagioli\n5. Nacatole\n\nSempre questi, sempre tutti e tre.", 4.5f);
        yield return Dice(giulia, "Fuori nevica! Usciamo?");
        yield return Sfuma(1, 1);
        yield return Camminata(anna, giulia);
    }

    static Vector3 Lungo(Vector3[] p, float m)
    {
        int i = 0;
        float l = Vector3.Distance(p[0], p[1]);
        while (m > l && i < p.Length - 2) { m -= l; i++; l = Vector3.Distance(p[i], p[i + 1]); }
        return Vector3.LerpUnclamped(p[i], p[i + 1], m / Mathf.Max(l, .01f));
    }

    /// <summary>A quanti metri del percorso sei, guardando il punto più vicino.</summary>
    static float Metri(Vector3[] p, Vector3 qui)
    {
        float meglio = float.MaxValue, metri = 0, fatti = 0;
        for (int i = 1; i < p.Length; i++)
        {
            Vector3 a = p[i - 1], d = p[i] - a; a.y = d.y = 0; var q = qui; q.y = 0;
            float l = d.magnitude, k = Mathf.Clamp01(Vector3.Dot(q - a, d) / (l * l)), lontano = (a + d * k - q).sqrMagnitude;
            if (lontano < meglio) { meglio = lontano; metri = fatti + k * l; }
            fatti += l;
        }
        return metri;
    }

    // Cammini tu, dove vuoi. Anna tiene il tuo passo e si ferma se ti fermi; Giulia corre avanti, gioca, torna.
    IEnumerator Camminata(VillageFigure anna, VillageFigure giulia)
    {
        var p = PasseggiataScena.Percorso;
        const float fine = 34;
        colori.saturation.Override(10);
        colori.postExposure.Override(.7f);
        lampada.enabled = finestra.enabled = false;
        anna.Seated = giulia.Seated = false;
        var cielo = new GameObject("Neve").transform;
        cielo.SetParent(scena, false);
        Particelle(cielo, new Color(1, 1, 1, .9f), .045f, 500, 7, -.9f, 14);
        NataleInPaese.Coperta = .85f; // la stessa neve a terra del paese
        oraScena = 14.5f;
        Vector3 Terra(Vector3 q) { q.y = VillageDay.Ground(q.x, q.z, Canolo.GroundAt(q.x, q.z)); return q; }
        Vector3 Avanti(float m) => Vector3.ProjectOnPlane(Lungo(p, m + 1) - Lungo(p, m), Vector3.up).normalized;
        Vector3 Accanto(float m, float lato) => Terra(Lungo(p, m) + Vector3.Cross(Vector3.up, Avanti(m)) * lato);
        // passo morbido verso una meta che si sposta
        void Segui(VillageFigure f, Vector3 meta, float massimo)
        {
            var t = f.transform;
            var d = Vector3.ProjectOnPlane(meta - t.position, Vector3.up);
            float v = Mathf.Min(massimo, d.magnitude * 1.6f);
            if (d.magnitude < .25f) return;
            t.position = Terra(t.position + d.normalized * v * Time.deltaTime);
            t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(d), 260 * Time.deltaTime);
        }
        anna.transform.position = Accanto(2.2f, .7f); anna.transform.rotation = Quaternion.LookRotation(Avanti(2.2f));
        giulia.transform.position = Accanto(3.6f, -.5f); giulia.transform.rotation = Quaternion.LookRotation(Avanti(3.6f));
        Libero(Terra(p[0]) + Vector3.up * .05f, Lungo(p, 3));
        yield return Sfuma(0, 1.5f);

        float corsa = 4, sosta = 0, chiamato = 0, tempo = 0;
        bool visto = false, tornata = false, ricorda = false;
        while (true)
        {
            yield return null;
            if (UIKit.MenuOpen) continue;
            tempo += Time.deltaTime;
            float s = Metri(p, player.position);
            if (Auto) player.position = Terra(Lungo(p, Mathf.Min(fine, s + 1.4f * Time.deltaTime + .02f))) + Vector3.up * .05f;
            if (s >= fine - 1) break;
            cielo.position = player.position + Vector3.up * 5 + player.forward * 3;
            bool fuoriStrada = (Lungo(p, s) - player.position).sqrMagnitude > 36;

            // Anna al fianco; guarda la strada, Giulia, ogni tanto te
            Segui(anna, Accanto(s + .7f, .85f), 2);
            float giro = tempo % 11;
            anna.Sguardo = giro < 5 ? giulia.Testa : giro < 7 ? cam.transform : null;
            if (fuoriStrada && tempo - chiamato > 12) { chiamato = tempo; anna.Parla("Di qua, per la discesa."); }

            // Giulia: una corsa, una sosta a giocare con la neve, un'altra corsa
            bool lontana = visto && !tornata; // corre via per davvero, poi torna
            float meta = lontana ? s + 13 : s + corsa;
            var dove = Accanto(meta, -.6f);
            bool arrivata = (dove - giulia.transform.position).sqrMagnitude < .3f;
            if (sosta > 0)
            {
                sosta -= Time.deltaTime;
                giulia.Gesto = Gesture.Gioca;
                if (sosta <= 0) { giulia.Gesto = Gesture.Nessuno; corsa = UnityEngine.Random.Range(2.5f, 5.5f); if (lontana) tornata = true; }
            }
            else if (arrivata) { sosta = lontana ? 2.5f : UnityEngine.Random.Range(1.5f, 3); giulia.Sguardo = null; }
            else Segui(giulia, dove, lontana || tornata && s > fine * .6f ? 3.2f : 2.6f);

            if (!ricorda && s > 7) { ricorda = true; anna.Parla("Lo vedi? La casa del postino. La luce è accesa da ottobre."); }
            if (!visto && s > fine * .45f) { visto = true; giulia.Parla("Guardate fin dove arrivo!", 20); }
            if (tornata && corsa > 0 && s > fine * .72f && giulia.Sguardo == null) { giulia.Sguardo = cam.transform; giulia.Parla("Non mi avete preso!"); }
        }
        giulia.Gesto = Gesture.Nessuno;
        // Anna si ferma: il primo segno, e lo copre con un sorriso
        anna.Umore = Umore.Stanco;
        anna.Sguardo = giulia.Testa;
        yield return Dice(anna, "Aspetta. Un attimo solo, mi è mancato il fiato.");
        yield return Dice(anna, "Niente, è il freddo.");
        yield return Bacia(anna, "Dalle un bacio", 3);
        yield return Attendi(1);
    }

    // 7. Le scomparse: Anna ha tenuto il conto. E tossisce.
    IEnumerator Scomparse()
    {
        Luce(0xffb878, 1.7f, 0x51627f, .7f, -8);
        Arredo(6);
        var quaderno = Quaderno(Casa(4.5f, Piano, 2.85f));
        var anna = Anna(Tavola.Anna, 0, 1);
        anna.Seated = true; anna.Umore = Umore.Preoccupato; anna.Sguardo = quaderno;
        anna.Gesto = Gesture.Scrive;
        Suona(Var.DueNote, .35f);
        Libero(InCasa(3.1f, 1.2f), Tavola.Anna + Vector3.up);
        yield return Anno("Marzo 1995");
        yield return Attendi(1.5f);
        anna.Sguardo = cam.transform;
        yield return Dice(anna, "Giulia dorme? Vieni, guarda una cosa.");
        yield return Premi("Guarda il quaderno", () => quaderno.position, 2.2f);
        anna.Sguardo = quaderno;
        yield return Scrive(anna, "CHI NON C'È PIÙ\n\nIl postino, a ottobre.\nI Sergi, marito e moglie, a gennaio.\nLa maestra, giovedì.\n\nPorte aperte, piatti in tavola,\ni cappotti ancora appesi.\n\nNessuno di loro aveva il segno.", 6);
        yield return Pensa("Saranno partiti. Da qui partono tutti.");
        anna.Sguardo = cam.transform;
        yield return Dice(anna, "A gennaio, senza cappotto?");
        yield return Dice(anna, "Noi il segno ce l'abbiamo. Non so che vuol dire, ma non voglio che ci va via.");
        yield return Dice(anna, "Da domani in questa casa cucino solo io. Roba di qua, come sempre.");
        anna.Sguardo = quaderno; anna.Umore = Umore.Stanco;
        yield return Attendi(.6f);
        for (int i = 0; i < 3; i++) // tossisce, piegata in avanti
        {
            Suono.Fai("persone/tosse", anna.Testa.position, 1, 6);
            for (float k = 0; k < 1; k += Time.deltaTime / .35f) { anna.transform.rotation = Quaternion.Euler(9 * Mathf.Sin(k * Mathf.PI), 0, 0); yield return null; }
        }
        anna.transform.rotation = Quaternion.identity;
        anna.Sguardo = cam.transform;
        yield return Dice(anna, "Non fare quella faccia. È solo tosse.");
        yield return Bacia(anna, "Dalle un bacio", 2.2f);
        yield return Attendi(1);
    }

    /// <summary>Quello che dice o pensa lui: in basso.</summary>
    static IEnumerator Pensa(string testo)
    {
        Regia.Didascalia(testo);
        yield return Attendi(1.6f + testo.Length * .06f);
        Regia.Didascalia("");
    }

    // 8. La malattia: lei siede e detta, tu cucini. Poi ti dà il quaderno.
    IEnumerator Malattia()
    {
        Luce(0xc9b8a4, 2.1f, 0x9aaabf, 1.4f, -28);
        Arredo(7);
        var fuoco = Casa(2.1f, .92f, 4.55f);
        var pentola = new GameObject("Pentola").transform;
        pentola.SetParent(scena, false); pentola.position = fuoco;
        Cibo.Metti("pentola_sugo", pentola, fuoco);
        var mestolo = Pezzo(pentola, 0xb98a52, .06f, .27f, 0, .025f, .3f, .025f);
        Oggetto("Models/v5/prologo/flaconi_acqua", Casa(4.9f, Piano, 2.95f), t => Pezzo(t, 0xc86a3a, 0, .05f, 0, .05f, .1f, .05f, PrimitiveType.Cylinder));
        var quaderno = Quaderno(Casa(4.4f, Piano, 2.85f));
        var anna = Anna(Tavola.Anna, 0, 2);
        anna.Seated = true; anna.Umore = Umore.Stanco; anna.Sguardo = quaderno;
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .13f, 180, 7);
        giulia.Seated = true; giulia.Umore = Umore.Preoccupato; giulia.Sguardo = anna.Testa;
        Suona(Var.Rallentata, .45f);
        Libero(InCasa(2.7f, 3.0f), fuoco);
        yield return Anno("Autunno 1995");
        yield return Attendi(1.5f);
        yield return Dice(anna, "Leggo io, tu cucina. L'olio prima, poi l'aglio.");
        yield return Tieni("Mescola", 4, Gesto.Mescola, () => fuoco + Vector3.up * .3f, k => Gira(mestolo, k), 2);
        yield return Dice(anna, "Adesso il fuoco basso.");
        yield return Dice(anna, "Basso, ho detto.");
        yield return Tieni("Mescola", 5, Gesto.Mescola, () => fuoco + Vector3.up * .3f, k => Gira(mestolo, k), 2);
        yield return Dice(giulia, "Ma la mamma il segno ce l'ha. Perché sta male lo stesso?");
        yield return Pensa("Questa è un'altra cosa, Giulia. Questa è una malattia.");
        yield return Dice(giulia, "Il sugo ha lo stesso odore di quando lo fa lei.");
        anna.Umore = Umore.Sorride;
        anna.Sguardo = quaderno;
        yield return Scrive(anna, "PER VOI DUE\n\nIl resto è nelle pagine prima.\n\nLa farina da Rosa, la carne da\nRocco, l'olio da Salvatore.\nCose di qua, cose vere.\n\nNon fatevi andare via il segno.\nFuoco basso. E mangiate insieme.", 5);
        anna.Sguardo = cam.transform;
        yield return Dice(anna, "Vieni qua. Questo lo tieni tu.");
        yield return Premi("Prendi il quaderno", () => quaderno.position, 2.2f);
        Mano(Gesto.Prendi, quaderno.position);
        yield return Attendi(.3f);
        quaderno.gameObject.SetActive(false);
        yield return Bacia(anna, "Dalle un bacio", 2.2f);
        StartCoroutine(Zittisci(3));
        yield return Attendi(1.5f);
    }

    static void Gira(Transform mestolo, float k)
    {
        float a = k * Mathf.PI * 7;
        mestolo.localPosition = new Vector3(Mathf.Cos(a) * .07f, .27f, Mathf.Sin(a) * .07f);
        mestolo.localRotation = Quaternion.Euler(12 * Mathf.Sin(a), 0, -12 * Mathf.Cos(a));
    }

    // 9. Il terzo piatto: lo apparecchia l'abitudine, lo togli tu. Silenzio.
    IEnumerator TerzoPiatto()
    {
        musica.Stop();
        Luce(0xc4c0bc, 1.1f, 0x8c99ad, 1f, -40);
        Arredo(7);
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .13f, 180, 8);
        giulia.Seated = true; giulia.Umore = Umore.Triste;
        Tavolata();
        yield return Anno("Un anno dopo");
        yield return Attendi(1);
        Transform terzo = null;
        foreach (var posto in new[] { PostoIo, PostoGiulia, PostoAnna })
        {
            yield return Premi("Apparecchia");
            Mano(Gesto.Posa, posto);
            yield return Attendi(.3f);
            terzo = Piatto(posto);
            giulia.Sguardo = terzo;
            effetti.PlayOneShot(tin);
        }
        yield return Attendi(2.5f);
        giulia.Sguardo = cam.transform;
        yield return Attendi(1.5f);
        yield return Dice(giulia, "Papà. Siamo due.");
        var suo = PostoAnna;
        yield return Premi("Togli il piatto", () => suo);
        Mano(Gesto.Prendi, suo);
        yield return Attendi(.4f);
        effetti.PlayOneShot(tin, .5f);
        terzo.gameObject.SetActive(false);
        giulia.Sguardo = null;
        yield return Attendi(4);
    }

    // 10. La cena di adesso. Il bacio in fronte passa a lei. Allo specchio il segno c'è ancora. La data.
    IEnumerator Surgelati()
    {
        Luce(0xb8bcc4, 2f, 0x7f8ea8, 1.4f, -45);
        Arredo(9);
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .13f, 180, 8);
        giulia.Seated = true; giulia.Umore = Umore.Stanco;
        Tavolata();
        Piatto(PostoGiulia);
        Ritratto(Foto.Anna, PostoAnna, 270); // il terzo posto
        var merendina = Oggetto("Models/v5/prologo/merendina", PostoGiulia + Vector3.up * .03f, t =>
        {
            Pezzo(t, 0xd8321f, 0, .02f, 0, .13f, .035f, .07f);
            Pezzo(t, 0xf2d24a, 0, .039f, 0, .06f, .004f, .05f);
        });
        giulia.Sguardo = merendina;
        yield return Anno("Dicembre 1996");
        Suono.Fai("prologo/surgelati");
        yield return Attendi(1);
        yield return Premi("Metti in tavola la vaschetta");
        Mano(Gesto.Posa, PostoIo);
        yield return Attendi(.25f);
        NataleModelli.Prova("tavola/lasagne_vaschetta", scena, PostoIo, 90);
        effetti.PlayOneShot(tin, .4f);
        yield return Attendi(1);
        yield return Premi("Versati da bere");
        var bicchiere = PostoIo + new Vector3(.02f, 0, -.24f);
        Mano(Gesto.Posa, bicchiere);
        yield return Attendi(.25f);
        Cibo.Metti("bottiglia_vino", scena, bicchiere);
        Cibo.Metti("bicchiere_vino", scena, bicchiere + new Vector3(.12f, 0, .02f));
        yield return Dice(giulia, "La mamma il quaderno l'ha lasciato a te. Lo apri mai?");
        yield return Attendi(2);
        Suona(Var.DueNote);
        yield return Bacia(giulia, "Dai un bacio a Giulia");
        yield return Attendi(1);
        yield return Sfuma(1, 1.2f);

        // in bagno, tutti e due: il segno c'è ancora
        var specchio = GameObject.Find("Specchio");
        if (specchio)
        {
            var s = specchio.transform.position;
            Braccia.Nascoste = true;
            WorldBuilder.Lamp(scena, s + new Vector3(0, .75f, -.35f), new Color(1, .93f, .82f), 1.8f, 2.5f); // la lampadina sopra lo specchio: le fronti si devono leggere
            Inquadra(new Vector3(s.x + .14f, 0, s.z - GlobalConfig.Instance.specchioPosa), 1.62f, new Vector3(s.x, 1.5f, s.z));
            giulia.Seated = false;
            giulia.transform.SetPositionAndRotation(new Vector3(s.x - .2f, 0, s.z - .62f), Quaternion.identity);
            giulia.Sguardo = specchio.transform;
            yield return Sfuma(0, 1.4f);
            yield return Attendi(1.2f);
            yield return Dice(giulia, "Il mio è più chiaro di ieri.");
            yield return Attendi(2.5f);
            yield return Sfuma(1, 1.5f);
        }
        data.text = "16 dicembre 1996";
        yield return Attendi(3);
        data.text = "";
    }

    /// <summary>Fumo, farina, neve: particelle minime senza asset.</summary>
    ParticleSystem Particelle(Transform p, Color c, float misura, float alSecondo, float vita, float salita, float largo = .15f)
    {
        var g = new GameObject("Particelle");
        g.transform.SetParent(p, false);
        var s = g.AddComponent<ParticleSystem>();
        var main = s.main;
        main.startColor = c; main.startSize = misura; main.startLifetime = vita; main.startSpeed = 0;
        main.maxParticles = 4000; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = s.emission; e.rateOverTime = alSecondo;
        var forma = s.shape; forma.shapeType = ParticleSystemShapeType.Box; forma.scale = new Vector3(largo, .05f, largo);
        var v = s.velocityOverLifetime;
        v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(-.05f, .05f); v.y = new ParticleSystem.MinMaxCurve(salita * .7f, salita); v.z = new ParticleSystem.MinMaxCurve(-.05f, .05f);
        g.GetComponent<ParticleSystemRenderer>().sharedMaterial = salita < 0 ? NataleInPaese.Fiocco() : new Material(Resources.Load<Material>("Particelle")) { color = c }; // in Resources: lo shader resta nella build
        return s;
    }
}
