using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Var = PrologoMusica.Variazione;

/// <summary>
/// Il prologo «Anna»: nove quadri muti, quasi tutti nella cucina di casa, con il gesto ricorrente di apparecchiare.
/// Non tocca lo stato della partita; alla fine rimette tutto com'era. Si salta tenendo premuto Spazio.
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
    public static void Vai(int quadro = 1) => Parti(quadro, null);

    static void Parti(int quadro, Action fine)
    {
        if (attivo || Regia.InScena || !WorldAnchors.Player || !Camera.main) return;
        visto = true;
        attivo = new GameObject(nameof(Prologo)).AddComponent<Prologo>();
        attivo.allaFine = fine;
        attivo.StartCoroutine(attivo.Racconto(Mathf.Clamp(quadro, 1, 9)));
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
#endif

    Action allaFine;
    Transform player;
    Camera cam;
    bool pronto, suggerito;
    float yaw, pitch, baseYaw, basePitch, occhi, ora, saltare;
    Vector3 posa0, camPosa0;
    Quaternion giro0;
    bool pausa0;
    Image nero;
    Text data, tasto, salta;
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
            if (c.enabled) { c.enabled = false; spenti.Add(c); }
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) // la lampada di casa: la luce la decide il quadro
            if (l.enabled && (l.transform.position - Casa(3.5f, 2.3f, 2.5f)).sqrMagnitude < 25) { l.enabled = false; spenti.Add(l); }
        PlayerInteraction.Looking = null;
        Regia.Inizia("prologo"); // comandi fermi, stato "in scena", la Giulia di casa sparisce
        foreach (var f in FindObjectsByType<VillageFigure>(FindObjectsSortMode.None)) // i paesani
            foreach (var r in f.GetComponentsInChildren<Renderer>())
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; nascosti.Add(r); }

        var tela = new GameObject("Tela del prologo").AddComponent<Canvas>();
        tela.transform.SetParent(transform, false);
        tela.renderMode = RenderMode.ScreenSpaceOverlay; tela.sortingOrder = 200;
        var scala = tela.gameObject.AddComponent<CanvasScaler>();
        scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scala.referenceResolution = new Vector2(1600, 900);
        nero = new GameObject("Nero").AddComponent<Image>();
        nero.transform.SetParent(tela.transform, false);
        nero.rectTransform.anchorMin = Vector2.zero; nero.rectTransform.anchorMax = Vector2.one;
        nero.rectTransform.offsetMin = nero.rectTransform.offsetMax = Vector2.zero;
        nero.color = Color.black;
        data = Scritta(tela.transform, 54, new Vector2(.5f, .5f), TextAnchor.MiddleCenter);
        tasto = Scritta(tela.transform, 30, new Vector2(.5f, .24f), TextAnchor.MiddleCenter);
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
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = corpo; t.alignment = allinea; t.color = new Color(.95f, .9f, .8f, .9f);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = ancora;
        t.rectTransform.sizeDelta = new Vector2(520, 90);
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
        if (scena) Destroy(scena.gameObject);
        Braccia.Nascoste = false;
        Braccia.Reggi(0, null, default); Braccia.Reggi(1, null, default);
        foreach (var r in nascosti) if (r) r.forceRenderingOff = false;
        foreach (var b in spenti) if (b) b.enabled = true;
        player.SetPositionAndRotation(posa0, giro0);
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
        saltare = Tasti.Tenuto(Azione.Salta) ? saltare + Time.unscaledDeltaTime : 0;
        salta.text = saltare > 0 ? "salto" + new string('.', 1 + (int)(saltare * 3)) : $"tieni premuto {Tasti.Nome(Azione.Salta)} per saltare";
        salta.color = new Color(1, 1, 1, saltare > 0 ? .8f : .28f);
        if (saltare >= 1.5f) Chiudi();
    }

    void LateUpdate()
    {
        if (!pronto) return;
        TimeManager.Paused = true;
        TimeManager.SetClock(ora); // a negozio aperto GameFlow riaccende l'orologio: qui resta fermo
        // si può guardare un po' intorno; nessuna oscillazione
        yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * 1.6f * Opzioni.Sensibilita, -35, 35);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 1.6f * Opzioni.Sensibilita * Opzioni.VersoY, -22, 22);
        player.rotation = Quaternion.Euler(0, baseYaw + yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(basePitch + pitch, 0, 0);
    }

    /// <summary>Mette il giocatore a (x, z) con gli occhi all'altezza data, rivolto verso il punto.</summary>
    void Inquadra(Vector3 piedi, float altezza, Vector3 verso)
    {
        player.position = new Vector3(piedi.x, piedi.y + altezza - occhi, piedi.z);
        var d = verso - new Vector3(piedi.x, piedi.y + altezza, piedi.z);
        baseYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        basePitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        yaw = pitch = 0;
    }

    // la stessa inquadratura ogni volta che si apparecchia: dal posto del padre, con la tovaglia del pranzo di Natale
    void Tavolata()
    {
        NataleModelli.Cosa(scena, Tavola.Centro + Vector3.up * .81f, new Vector3(1.8f, .04f, 1.05f), new Color(.93f, .9f, .85f));
        Inquadra(Tavola.Padre + Vector3.left * .05f, 1.52f, Casa(4.25f, Piano, 3.2f));
    }

    // ---------------- mattoni del racconto ----------------

    static IEnumerator Attendi(float s) { yield return new WaitForSeconds(s * .62f); } // sotto i 5 minuti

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

    /// <summary>Aspetta E. Il suggerimento compare solo la prima volta.</summary>
    #if UNITY_EDITOR
    public static bool Auto; // prove: i gesti si fanno da soli
#else
    public static bool Auto => false;
#endif

    IEnumerator Premi(Func<bool> mirato = null)
    {
        float inizio = Time.time;
        yield return null;
        while (!(Auto && Time.time - inizio > 3 || Tasti.Giu(Azione.Usa) && (mirato == null || mirato() || Time.time - inizio > 20)))
        {
            if (!suggerito && Time.time - inizio > 1.5f) tasto.text = $"[{Tasti.Nome(Azione.Usa)}]";
            yield return null;
        }
        if (tasto.text.Length > 0) { suggerito = true; tasto.text = ""; }
    }

    /// <summary>Un gesto continuo: E tenuto premuto, o il mouse trascinato. Ogni passo riceve l'avanzamento 0-1.</summary>
    IEnumerator Trascina(float secondi, Action<float> passo)
    {
        float k = 0, fermo = 0;
        while (k < 1)
        {
            float mosso = Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y"));
            float spinta = Auto || Tasti.Tenuto(Azione.Usa) ? 1 : Mathf.Clamp01(mosso * 2);
            fermo = spinta > 0 ? 0 : fermo + Time.deltaTime;
            if (!suggerito && fermo > 2) tasto.text = $"[{Tasti.Nome(Azione.Usa)}]";
            else if (spinta > 0) tasto.text = "";
            k = Mathf.Min(1, k + spinta * Time.deltaTime / secondi);
            passo(k);
            yield return null;
        }
    }

    void Mano(Gesto g, Vector3 dove) => Braccia.Fai(g, dove);

    IEnumerator Posa(Vector3 dove, Action cosa)
    {
        yield return Premi();
        Mano(Gesto.Posa, dove);
        yield return Attendi(.25f);
        cosa();
        effetti.PlayOneShot(tin);
    }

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

    /// <summary>Anna si avvicina e bacia in fronte: la camera si abbassa appena, buio dolce di mezzo secondo.</summary>
    IEnumerator Bacio(VillageFigure anna, Transform chi = null)
    {
        var t = anna.transform;
        var da = t.position; var giro = t.rotation;
        bool sedeva = anna.Seated;
        anna.Seated = false;
        var meta = chi ? chi.position : new Vector3(player.position.x, da.y, player.position.z);
        meta.y = da.y;
        // il giro intorno al tavolo: mai attraverso
        var via = new List<Vector3> { da };
        bool aTavola = (da - Tavola.Centro).sqrMagnitude < 4;
        if (aTavola && !chi) // da te arriva di fianco, dalla testa del tavolo
        {
            via.Add(new Vector3(meta.x, da.y, da.z));
            via.Add(meta + Vector3.forward * (da.z < meta.z ? -.45f : .45f));
        }
        else if (aTavola && (da.z - Tavola.Centro.z) * (meta.z - Tavola.Centro.z) < 0) // dall'altra parte: dal fondo
        {
            float fondo = Tavola.Centro.x + 1.3f;
            via.Add(new Vector3(fondo, da.y, da.z));
            via.Add(new Vector3(fondo, da.y, meta.z));
            via.Add(meta + Vector3.right * .45f);
        }
        else via.Add(meta - (meta - da).normalized * .42f);
        var avanti = Vector3.ProjectOnPlane(meta - via[via.Count - 1], Vector3.up).normalized;
        var verso = Quaternion.LookRotation(avanti);
        yield return Giro(t, via, 1.6f);
        t.rotation = verso;
        var camY = cam.transform.localPosition;
        for (float k = 0; k < 1; k += Time.deltaTime / 1.4f)
        {
            float u = Mathf.Sin(k * Mathf.PI);
            t.rotation = verso * Quaternion.Euler((chi ? 26 : 12) * u, 0, 0);
            if (!chi)
            {
                cam.transform.localPosition = camY + Vector3.down * (.07f * u);
                nero.color = new Color(.05f, .02f, 0, Mathf.Clamp01(u * 1.8f - .8f));
            }
            yield return null;
        }
        if (!chi) { cam.transform.localPosition = camY; nero.color = Color.clear; }
        via.Reverse();
        yield return Giro(t, via, 1.6f);
        t.SetPositionAndRotation(da, giro);
        anna.Seated = sedeva;
    }
    static IEnumerator Giro(Transform t, List<Vector3> via, float secondi)
    {
        var punti = via.ToArray();
        float lungo = 0;
        for (int i = 1; i < punti.Length; i++) lungo += Vector3.Distance(punti[i - 1], punti[i]);
        for (float k = 0; k < 1; k += Time.deltaTime / secondi)
        {
            float m = lungo * Mathf.SmoothStep(0, 1, k);
            var p = Lungo(punti, m);
            var d = Lungo(punti, m + .05f) - p; d.y = 0;
            t.SetPositionAndRotation(p, d.sqrMagnitude > 0 ? Quaternion.LookRotation(d) : t.rotation);
            yield return null;
        }
        t.position = punti[punti.Length - 1];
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
        var quadri = new Func<IEnumerator>[] { Serranda, PrimaCena, Ballo, Culla, Farina, PranzoFelice, Malattia, TerzoPiatto, Surgelati };
        for (int i = primo - 1; i < quadri.Length; i++)
        {
            if (scena) Destroy(scena.gameObject);
            scena = new GameObject("Quadro " + (i + 1)).transform;
            scena.SetParent(transform, false);
            Braccia.Nascoste = false;
            Braccia.Reggi(1, null, default);
            yield return quadri[i]();
            yield return Sfuma(1, 1.2f);
        }
        Chiudi();
    }

    // 1. La bottega vuota: si alza la serranda insieme.
    IEnumerator Serranda()
    {
        colori.saturation.Override(22);
        float x = WorldAnchors.ShopEntrance.position.x;
        float suolo = Canolo.GroundAt(x, -1.2f) + .15f;
        var serranda = Oggetto("Models/v5/prologo/serranda", new Vector3(x, suolo, -.2f), t =>
        {
            for (int i = 0; i < 15; i++) Pezzo(t, i % 2 == 0 ? 0x5f7d6a : 0x56715f, 0, .08f + .16f * i, 0, 1.5f, .155f, .05f);
        });
        Inquadra(new Vector3(x - .3f, suolo, -1.15f), 1.65f, new Vector3(x, suolo + 1.25f, -.2f));
        var anna = Anna(new Vector3(x + .42f, suolo, -.7f), -10);
        Suona(Var.Vivace);
        yield return Sfuma(0, 2);
        yield return Attendi(2);
        anna.Gesto = Gesture.Lavora;
        var giu = serranda.position;
        float ultimo = 0;
        yield return Trascina(4, k =>
        {
            serranda.position = giu + Vector3.up * (2.1f * k);
            if (Time.time - ultimo > .5f) { ultimo = Time.time; Suono.Fai("porte/serranda", serranda.position, 1, 15); Mano(Gesto.Porta, serranda.position + new Vector3(-.3f, .1f, 0)); }
        });
        anna.Gesto = Gesture.Nessuno;
        yield return Attendi(2);
        yield return Bacio(anna);
        yield return Attendi(2);
        yield return Muovi(serranda, giu, 1.4f); // cala la serranda, e siamo in cucina
    }

    // 2. La prima cena, bruciata. Due piatti, la prima pagina del quaderno.
    IEnumerator PrimaCena()
    {
        Luce(0xffc27a, 2.4f, 0xffa860, 1.6f, 22);
        Tavolata();
        var anna = Anna(Casa(5.2f, 0, 2.2f), 300);
        Suona(Var.Vivace, .35f);
        yield return Sfuma(0, 1.5f);
        yield return Posa(PostoIo, () => Piatto(PostoIo));
        yield return Posa(PostoAnna, () => Piatto(PostoAnna));
        var pentola = new GameObject("Padella").transform;
        pentola.SetParent(scena, false);
        pentola.position = Casa(4.9f, 1.05f, 2.55f);
        Pezzo(pentola, 0x22201e, 0, 0, 0, .32f, .09f, .32f, PrimitiveType.Cylinder);
        Pezzo(pentola, 0x0d0a08, 0, .05f, 0, .24f, .05f, .24f, PrimitiveType.Sphere);
        var fumo = Particelle(pentola, new Color(.2f, .2f, .2f, .45f), .09f, 14, 2, .28f);
        anna.Gesto = Gesture.Serve;
        yield return Muovi(pentola, Casa(4.55f, Piano + .05f, 3.2f), 2.5f);
        yield return Attendi(2);
        for (float t = 0; t < 2.4f; t += Time.deltaTime) // ride: le spalle le tremano
        {
            anna.transform.rotation = Quaternion.Euler(3 + 3 * Mathf.Sin(t * 17), 300, 0);
            yield return null;
        }
        anna.transform.rotation = Quaternion.Euler(0, 300, 0);
        fumo.Stop();
        var quaderno = Quaderno(Casa(4.95f, Piano, 2.85f));
        anna.Gesto = Gesture.Lavora; // scrive la prima pagina
        yield return Attendi(3.5f);
        anna.Gesto = Gesture.Nessuno;
        yield return Muovi(quaderno, Casa(4.3f, Piano, 3.0f), 1.5f);
        yield return Attendi(2.5f);
        yield return Bacio(anna);
    }

    // 3. Il ballo tra gli scaffali.
    IEnumerator Ballo()
    {
        colori.saturation.Override(28);
        float x = WorldAnchors.ShopEntrance.position.x;
        var centro = new Vector3(x, 0, 2.3f);
        WorldBuilder.Lamp(scena, centro + Vector3.up * 2.4f, new Color(1, .68f, .35f), 2.2f, 7);
        Inquadra(centro + Vector3.back * .42f, 1.62f, centro + new Vector3(0, 1.48f, .42f));
        var anna = Anna(centro + Vector3.forward * .42f, 180);
        Suona(Var.Ballabile);
        yield return Sfuma(0, 2);
        yield return Attendi(2);
        yield return Premi(); // la mano
        var mano = Cerca(anna.transform, "Mano");
        Mano(Gesto.Prendi, mano ? mano.position : anna.transform.position + Vector3.up);
        if (mano) Braccia.Reggi(1, mano, new Vector3(0, -.02f, -.03f));
        anna.Gesto = Gesture.Serve;
        yield return Trascina(14, k =>
        {
            float angolo = 540 * Mathf.SmoothStep(0, 1, k); // un giro e mezzo, piano
            var d = Quaternion.Euler(0, angolo, 0) * Vector3.forward * .42f;
            anna.transform.SetPositionAndRotation(centro + d, Quaternion.Euler(0, angolo + 180, 0));
            player.position = new Vector3(centro.x - d.x, player.position.y, centro.z - d.z);
            baseYaw = angolo;
        });
        Braccia.Reggi(1, null, default);
        anna.Gesto = Gesture.Nessuno;
        yield return Attendi(2);
        yield return Bacio(anna);
        yield return Attendi(1);
    }

    // 4. Nasce Giulia: la culla accanto al tavolo.
    IEnumerator Culla()
    {
        Luce(0xffc890, 1.8f, 0xffd9a0, 1.4f, 15);
        Arredo(4);
        var culla = Oggetto("Models/v5/prologo/culla", Casa(3.25f, 0, 2.55f), t =>
        {
            Pezzo(t, 0x8d5f33, 0, .42f, 0, .46f, .08f, .8f);
            for (int i = -1; i <= 1; i += 2)
            {
                Pezzo(t, 0x8d5f33, .23f * i, .55f, 0, .03f, .24f, .8f);
                Pezzo(t, 0x8d5f33, 0, .55f, .4f * i, .46f, .24f, .03f);
                Pezzo(t, 0x6b4526, 0, .2f, .3f * i, .5f, .06f, .06f);
                Pezzo(t, 0x6b4526, .15f * i, .3f, 0, .05f, .2f, .05f);
            }
            Pezzo(t, 0xf2e6d8, 0, .52f, -.05f, .28f, .16f, .48f, PrimitiveType.Sphere); // il fagotto
            Pezzo(t, 0xe5ac85, 0, .56f, .2f, .14f, .13f, .14f, PrimitiveType.Sphere);
        });
        Inquadra(Casa(3.25f, 0, 1.6f), 1.45f, Casa(3.25f, .55f, 2.55f));
        var anna = Anna(Casa(2.55f, 0, 2.6f), 90);
        Suona(Var.NinnaNanna);
        yield return Sfuma(0, 2);
        yield return Attendi(3);
        float ultimo = 0;
        yield return Trascina(10, k =>
        {
            culla.rotation = Quaternion.Euler(0, 0, 7 * Mathf.Sin(k * Mathf.PI * 10));
            if (Time.time - ultimo > 1.4f) { ultimo = Time.time; Suono.Fai("prologo/culla", culla.position, 1, 4); Mano(Gesto.Tocca, culla.position + new Vector3(.2f, .65f, -.2f)); }
        });
        culla.rotation = Quaternion.identity;
        yield return Attendi(1.5f);
        yield return Bacio(anna, culla);
        yield return Bacio(anna);
        yield return Anta(); // chiudi l'anta, e passano gli anni
    }

    // l'anta della credenza copre la vista
    IEnumerator Anta()
    {
        var perno = new GameObject("Anta").transform;
        perno.SetParent(scena, false);
        perno.SetPositionAndRotation(cam.transform.TransformPoint(.6f, 0, .45f), cam.transform.rotation);
        Pezzo(perno, 0x6b4526, -.6f, 0, 0, 1.25f, .9f, .025f);
        Pezzo(perno, 0xb08d3c, -1.08f, 0, -.03f, .03f, .09f, .03f);
        var chiusa = perno.rotation;
        var aperta = chiusa * Quaternion.Euler(0, -105, 0);
        perno.rotation = aperta;
        yield return Premi();
        Mano(Gesto.Porta, cam.transform.TransformPoint(.25f, -.15f, .45f));
        for (float k = 0; k < 1; k += Time.deltaTime / 1.1f) { perno.rotation = Quaternion.Slerp(aperta, chiusa, k * k); yield return null; }
        perno.rotation = chiusa;
    }

    // 5. Tre paia di mani nella farina. Tre piatti.
    IEnumerator Farina()
    {
        Luce(0xffc27a, 2.3f, 0xfff0c0, 1.9f, 22);
        Arredo(5);
        var anna = Anna(Tavola.Anna + Vector3.forward * .05f, 0, 1);
        var giulia = Giulia(Tavola.Giulia, 180, 4);
        Suona(Var.NinnaNanna, .4f);
        // prima lo stipite, col primo segno dell'altezza
        Inquadra(Casa(2.6f, 0, 1.3f), 1.3f, Casa(2.99f, .85f, .05f));
        yield return Sfuma(0, 1.5f);
        yield return Attendi(2.5f);
        yield return Sfuma(1, .6f);
        Tavolata();
        yield return Sfuma(0, .8f);
        var farina = Pezzo(scena, 0xf4f0e6, 0, 0, 0, .7f, .006f, .45f, PrimitiveType.Cylinder);
        farina.position = Casa(4.45f, Piano + .003f, 3.2f);
        var pasta = Pezzo(scena, 0xe9d29a, 0, 0, 0, .24f, .12f, .24f, PrimitiveType.Sphere);
        pasta.position = Casa(4.45f, Piano + .05f, 3.2f);
        anna.Gesto = giulia.Gesto = Gesture.Lavora;
        var sbuffo = Particelle(pasta, new Color(1, .98f, .94f, .5f), .03f, 0, .8f, .25f);
        for (int i = 0; i < 6; i++)
        {
            yield return Premi();
            Mano(Gesto.Tocca, pasta.position);
            yield return Attendi(.2f);
            pasta.localScale = new Vector3(.24f + .025f * i, .12f - .011f * i, .24f + (i % 2) * .05f);
            sbuffo.Emit(12);
        }
        anna.Gesto = giulia.Gesto = Gesture.Nessuno;
        yield return Attendi(1);
        yield return Sfuma(1, .6f);
        pasta.gameObject.SetActive(false);
        farina.gameObject.SetActive(false);
        anna.Seated = giulia.Seated = true;
        giulia.transform.position = Tavola.Giulia + Vector3.up * .1f;
        yield return Sfuma(0, .8f);
        yield return Posa(PostoIo, () => Piatto(PostoIo, 0xd9a441));
        yield return Posa(PostoAnna, () => Piatto(PostoAnna, 0xd9a441));
        yield return Posa(PostoGiulia, () => Piatto(PostoGiulia, 0xd9a441));
        yield return Attendi(2.5f);
        yield return Bacio(anna, giulia.transform);
        yield return Bacio(anna);
    }

    // 6. Natale: le cinque ricette, poi la passeggiata nella neve.
    IEnumerator PranzoFelice()
    {
        Luce(0xffb660, 2.6f, 0xcfe0ff, 1.2f, 30);
        Arredo(6);
        var anna = Anna(Tavola.Anna, 0, 1);
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .05f, 180, 6);
        anna.Seated = giulia.Seated = true;
        Tavolata();
        Piatto(PostoIo); Piatto(PostoAnna); Piatto(PostoGiulia);
        for (int i = -1; i <= 1; i += 2) // le candele
        {
            var c = Pezzo(scena, 0xf4ead0, 0, 0, 0, .025f, .16f, .025f, PrimitiveType.Cylinder);
            c.position = Casa(5.05f, Piano + .08f, 3.2f + .25f * i);
            var f = Pezzo(scena, 0xffa830, 0, 0, 0, .022f, .045f, .022f, PrimitiveType.Sphere, true);
            f.position = c.position + Vector3.up * .11f;
        }
        Suona(Var.Festa);
        yield return Sfuma(0, 1.5f);
        var ricette = Natale.Piatti(GameState.Current); // legge i nomi, non tocca lo stato
        for (int i = 0; i < ricette.Count; i++)
        {
            var piatto = ricette[i]; piatto.Presente = true;
            var dove = NataleModelli.Posto("piatto_" + (i + 1), new Vector3(3.9f + .3f * i, Piano, 3.2f));
            yield return Posa(dove, () => Tavola.Ricetta(scena, i, piatto, Portata.Vera));
        }
        yield return Attendi(3);
        yield return Bacio(anna, giulia.transform);
        yield return Sfuma(1, 1.2f);
        yield return Camminata(anna, giulia);
    }

    static Vector3 Lungo(Vector3[] p, float m)
    {
        int i = 0;
        float l = Vector3.Distance(p[0], p[1]);
        while (m > l && i < p.Length - 2) { m -= l; i++; l = Vector3.Distance(p[i], p[i + 1]); }
        return Vector3.LerpUnclamped(p[i], p[i + 1], m / Mathf.Max(l, .01f));
    }

    // la stessa strada della passeggiata finale
    IEnumerator Camminata(VillageFigure anna, VillageFigure giulia)
    {
        var p = PasseggiataScena.Percorso;
        float fine = 0;
        for (int i = 1; i < p.Length; i++) fine += Vector3.Distance(p[i - 1], p[i]);
        fine = Mathf.Min(fine, 42); // meno di 30 secondi: il quadro non deve pesare
        colori.saturation.Override(10);
        lampada.enabled = finestra.enabled = false;
        anna.Seated = giulia.Seated = false;
        var cielo = new GameObject("Neve").transform;
        cielo.SetParent(scena, false);
        Particelle(cielo, new Color(1, 1, 1, .9f), .045f, 500, 7, -.9f, 14);
        NataleInPaese.Coperta = .85f; // la stessa neve a terra del paese
        StartCoroutine(Sfuma(0, 2)); // il pranzo si è chiuso al nero
        float s = 0, tempo = 0;
        bool acceso = false;
        while (s < fine)
        {
            bool va = Auto || Tasti.Tenuto(Azione.Avanti) || Tasti.Tenuto(Azione.Usa);
            if (va) s += 1.5f * Time.deltaTime;
            tempo += Time.deltaTime;
            tasto.text = !va && s < 3 && tempo > 3 ? $"[{Tasti.Nome(Azione.Avanti)}]" : "";
            var q = Lungo(p, s);
            var avanti = Vector3.ProjectOnPlane(Lungo(p, s + 2) - q, Vector3.up).normalized;
            var lato = Vector3.Cross(Vector3.up, avanti);
            player.position = new Vector3(q.x, q.y + 1.62f - occhi, q.z);
            baseYaw = Mathf.MoveTowardsAngle(baseYaw, Mathf.Atan2(avanti.x, avanti.z) * Mathf.Rad2Deg, (acceso ? 40 : 999) * Time.deltaTime);
            basePitch = 6;
            acceso = true;
            cielo.position = q + Vector3.up * 5 + avanti * 3;
            anna.transform.SetPositionAndRotation(Lungo(p, s + 1.3f) + lato * .75f, Quaternion.LookRotation(avanti));
            // Giulia corre avanti, sparisce un attimo nella neve, e torna ridendo
            float k = s / fine;
            float vantaggio = k < .35f ? 2.2f : k < .55f ? Mathf.Lerp(2.2f, 16, (k - .35f) / .2f)
                : k < .65f ? 16 : k < .75f ? Mathf.Lerp(16, 1.8f, (k - .65f) / .1f) : 1.8f;
            bool torna = k >= .65f && k < .75f;
            giulia.transform.SetPositionAndRotation(Lungo(p, s + vantaggio) - lato * .4f, Quaternion.LookRotation(torna ? -avanti : avanti));
            bool sparita = k > .5f && k < .65f;
            foreach (var r in giulia.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = sparita;
            if (torna) giulia.transform.position += Vector3.up * (.06f * Mathf.Abs(Mathf.Sin(tempo * 9)));
            yield return null;
        }
        tasto.text = "";
        yield return Attendi(1.5f);
        yield return Bacio(anna);
        NataleInPaese.Coperta = null;
    }

    // 7. La malattia: Anna siede, si cucina seguendo il suo dito sul quaderno. Poi lo dà a te.
    IEnumerator Malattia()
    {
        Luce(0xc9b8a4, 1.3f, 0x9aaabf, 1.1f, -28);
        Arredo(7);
        var anna = Anna(Tavola.Anna + Vector3.down * .04f, 0, 2);
        anna.Seated = true;
        anna.transform.rotation = Quaternion.Euler(8, 0, 0);
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .1f, 180, 6);
        giulia.Seated = true;
        Tavolata();
        var quaderno = Quaderno(Casa(4.6f, Piano, 2.85f));
        var pentola = Pezzo(scena, 0x3a3734, 0, 0, 0, .3f, .16f, .3f, PrimitiveType.Cylinder);
        pentola.position = Casa(4.35f, Piano + .08f, 3.25f);
        var sugo = Pezzo(scena, 0x8e2c1c, 0, 0, 0, .26f, .01f, .26f, PrimitiveType.Cylinder);
        sugo.position = pentola.position + Vector3.up * .085f;
        var mestolo = Pezzo(scena, 0xb98a52, 0, 0, 0, .025f, .3f, .025f);
        var dito = Pezzo(scena, 0xc38b65, 0, 0, 0, .022f, .022f, .09f);
        dito.rotation = Quaternion.Euler(20, 0, 0);
        Vector3 Cerchio(float a, Vector3 c, float r) => c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
        var sulFoglio = quaderno.position + Vector3.up * .05f;
        var nellaPentola = sugo.position + Vector3.up * .1f;
        mestolo.position = Cerchio(0, nellaPentola, .07f);
        dito.position = sulFoglio;
        Suona(Var.Rallentata, .45f);
        yield return Sfuma(0, 2.5f);
        yield return Attendi(3);
        float ultimo = 0;
        yield return Trascina(12, k =>
        {
            float a = k * Mathf.PI * 8;
            dito.position = Cerchio(a + .6f, sulFoglio, .045f);
            mestolo.SetPositionAndRotation(Cerchio(a, nellaPentola, .07f), Quaternion.Euler(0, 0, 14 * Mathf.Cos(a)));
            if (Time.time - ultimo > 1.2f) { ultimo = Time.time; Mano(Gesto.Tocca, mestolo.position + Vector3.up * .1f); }
        });
        dito.gameObject.SetActive(false);
        yield return Attendi(1.5f);
        yield return Sfuma(1, .8f);
        pentola.gameObject.SetActive(false); sugo.gameObject.SetActive(false); mestolo.gameObject.SetActive(false);
        quaderno.position = Casa(4.75f, Piano, 3.05f);
        Piatto(PostoIo, 0xa8452c); Piatto(PostoGiulia, 0xa8452c);
        Piatto(PostoAnna, 0xa8452c, .5f); // lasciato a metà
        yield return Sfuma(0, 1);
        yield return Attendi(5);
        yield return Muovi(quaderno, Casa(3.95f, Piano + .02f, 2.95f), 3.5f); // ti dà il quaderno
        yield return Premi();
        Mano(Gesto.Prendi, quaderno.position);
        yield return Attendi(.3f);
        quaderno.gameObject.SetActive(false);
        yield return Bacio(anna, giulia.transform);
        yield return Bacio(anna);
        StartCoroutine(Zittisci(3));
        yield return Attendi(2);
    }

    // 8. Il terzo piatto: lo apparecchia l'abitudine, lo togli tu. Silenzio.
    IEnumerator TerzoPiatto()
    {
        musica.Stop();
        Luce(0xc4c0bc, 1.1f, 0x8c99ad, 1f, -40);
        Arredo(7);
        Quaderno(Casa(4.95f, Piano, 3.55f));
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .1f, 180, 8);
        giulia.Seated = true;
        Tavolata();
        yield return Sfuma(0, 3);
        yield return Attendi(1.5f);
        Transform terzo = null;
        foreach (var posto in new[] { PostoIo, PostoGiulia, PostoAnna }) // le mani lo fanno da sole
        {
            Mano(Gesto.Posa, posto);
            yield return Attendi(.3f);
            terzo = Piatto(posto);
            effetti.PlayOneShot(tin);
            yield return Attendi(1);
        }
        var suo = PostoAnna;
        yield return Premi(() => Vector3.Angle(cam.transform.forward, suo - cam.transform.position) < 12);
        Mano(Gesto.Prendi, suo);
        yield return Attendi(.4f);
        effetti.PlayOneShot(tin, .5f);
        terzo.gameObject.SetActive(false);
        yield return Attendi(9);
    }

    // 9. Surgelati, il primo bicchiere, la merendina. Lo specchio. La data.
    IEnumerator Surgelati()
    {
        Suono.Fai("prologo/surgelati");
        Luce(0xb8bcc4, 1f, 0x7f8ea8, .9f, -50);
        Arredo(9);
        Quaderno(Casa(4.95f, Piano, 3.55f));
        var giulia = Giulia(Tavola.Giulia + Vector3.up * .1f, 180, 8);
        giulia.Seated = true;
        Tavolata();
        Piatto(PostoIo); Piatto(PostoGiulia);
        Ritratto(Foto.Anna, PostoAnna, 270); // il terzo posto
        yield return Sfuma(0, 2);
        yield return Posa(PostoIo, () => Oggetto("Models/v5/prologo/lasagne_surgelate", PostoIo + Vector3.up * .03f, t =>
        {
            Pezzo(t, 0x2f5f9e, 0, .03f, 0, .17f, .06f, .24f);
            Pezzo(t, 0xc86a3a, 0, .062f, 0, .11f, .004f, .17f);
        }));
        var bicchiere = PostoIo + new Vector3(.02f, 0, -.24f);
        yield return Posa(bicchiere, () => Oggetto("Models/v5/prologo/bottiglia", bicchiere, t =>
        {
            Pezzo(t, 0x2c4a2a, 0, .13f, 0, .085f, .26f, .085f, PrimitiveType.Cylinder);
            Pezzo(t, 0x2c4a2a, 0, .31f, 0, .03f, .1f, .03f, PrimitiveType.Cylinder);
            Pezzo(t, 0xcfe0e4, .1f, .05f, 0, .06f, .1f, .06f, PrimitiveType.Cylinder);
            Pezzo(t, 0x6e1420, .1f, .04f, 0, .062f, .07f, .062f, PrimitiveType.Cylinder);
        }));
        yield return Posa(PostoGiulia, () => Oggetto("Models/v5/prologo/merendina", PostoGiulia + Vector3.up * .03f, t =>
        {
            Pezzo(t, 0xd8321f, 0, .02f, 0, .13f, .035f, .07f);
            Pezzo(t, 0xf2d24a, 0, .039f, 0, .06f, .004f, .05f);
        }));
        yield return Attendi(5);
        yield return Sfuma(1, 1.2f);

        // allo specchio: il simbolo, su entrambi
        var specchio = GameObject.Find("Specchio");
        var s = specchio ? specchio.transform.position : Casa(5.8f, 1.5f, 4.94f);
        Braccia.Nascoste = true;
        Inquadra(new Vector3(s.x + .12f, 0, s.z - GlobalConfig.Instance.specchioPosa), 1.62f, new Vector3(s.x, 1.45f, s.z));
        giulia.Seated = false;
        giulia.transform.SetPositionAndRotation(new Vector3(s.x - .22f, 0, s.z - .6f), Quaternion.identity);
        giulia.Gesto = Gesture.Fissa;
        Suona(Var.DueNote);
        yield return Sfuma(0, 1.5f);
        yield return Attendi(7);
        yield return Sfuma(1, 1.5f);
        data.text = "16 dicembre 1996";
        yield return Attendi(4);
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
