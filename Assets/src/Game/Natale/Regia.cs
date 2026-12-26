using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attrezzi comuni alle scene del Natale: nero, didascalie, attese saltabili (Spazio tenuto, dopo la prima visione),
/// giocatore fermo, sguardi e spostamenti senza oscillazioni.
/// </summary>
public static class Regia
{
    public static bool InScena { get; private set; }
    static bool saltabile, salta;
    static float premuto;
    static Image nero;
    static GameObject giuliaDiCasa; // nelle scene la Giulia di casa sparisce: in scena c'è solo la figura della scena
    static Text didascalia, titolo;

    public static void Avvia(IEnumerator scena) => UIKit.Ensure().StartCoroutine(scena);

    /// <summary>Blocca il giocatore. Il nome serve a ricordare che la scena è già stata vista.</summary>
    public static void Inizia(string nome)
    {
        InScena = true; salta = false; premuto = 0;
        saltabile = PlayerPrefs.GetInt("vista_" + nome, 0) == 1;
        PlayerPrefs.SetInt("vista_" + nome, 1);
        Comandi(false);
        var d = Object.FindAnyObjectByType<Daughter>();
        if (d) { giuliaDiCasa = d.gameObject; giuliaDiCasa.SetActive(false); }
        Schermo();
        if (saltabile) UIKit.Toast($"Tieni premuto {Tasti.Nome(Azione.Salta)} per saltare.", 3f);
    }

    public static void Fine()
    {
        InScena = false; salta = false;
        Didascalia("");
        Comandi(true);
        if (giuliaDiCasa) giuliaDiCasa.SetActive(true);
        var p = WorldAnchors.Player;
        if (p) p.GetComponent<FPSController>()?.ResetView();
    }

    static void Comandi(bool attivi)
    {
        FPSController.InputBlocked = !attivi;
        var p = WorldAnchors.Player;
        if (!p) return;
        var fps = p.GetComponent<FPSController>(); if (fps) fps.enabled = attivi;
        var mani = p.GetComponent<PlayerInteraction>(); if (mani) mani.enabled = attivi;
        var cc = p.GetComponent<CharacterController>(); if (cc) cc.enabled = attivi;
    }

    static void Schermo()
    {
        if (nero) return;
        var c = UIKit.Ensure().Canvas.transform;
        nero = UIKit.Panel(c, Color.clear).GetComponent<Image>();
        nero.raycastTarget = false;
        UIKit.Place(nero.rectTransform, Vector2.zero, Vector2.one);
        didascalia = UIKit.Label(c, "", 28, TextAnchor.MiddleCenter);
        UIKit.Place(didascalia.rectTransform, new Vector2(.12f, .06f), new Vector2(.88f, .22f));
        didascalia.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
        titolo = UIKit.Label(c, "", 76, TextAnchor.MiddleCenter);
        UIKit.Place(titolo.rectTransform, new Vector2(0, .35f), new Vector2(1, .65f));
    }

    public static void Didascalia(string testo) { Schermo(); didascalia.text = testo; didascalia.transform.SetAsLastSibling(); }
    public static void Titolo(string testo) { Schermo(); titolo.text = testo; titolo.transform.SetAsLastSibling(); }
    public static void Velo(Color c) { Schermo(); nero.color = c; }

    public static IEnumerator Sfuma(Color a, float secondi)
    {
        Schermo();
        var da = nero.color;
        if (da.a <= 0) da = new Color(a.r, a.g, a.b, 0);
        nero.transform.SetAsLastSibling();
        didascalia.transform.SetAsLastSibling();
        for (float t = 0; t < secondi && !salta; t += Time.deltaTime) { nero.color = Color.Lerp(da, a, t / secondi); yield return null; }
        nero.color = a;
    }

    /// <summary>Attesa che si può saltare; a menu aperto il tempo sta fermo.</summary>
    public static IEnumerator Aspetta(float secondi)
    {
        float t = 0;
        do
        {
            yield return null;
            if (UIKit.MenuOpen) continue;
            t += Time.deltaTime;
            FPSController.InputBlocked = true; // i menu lo riaprono chiudendosi
            premuto = Tasti.Tenuto(Azione.Salta) ? premuto + Time.deltaTime : 0;
            if (saltabile && premuto > 1f) salta = true;
        } while (t < secondi && !salta);
    }

    public static bool Salta => salta;

    public static IEnumerator Dici(VillageFigure chi, string nome, string testo, float secondi = 3.5f)
    {
        if (chi && !salta) chi.Parla(testo, Sala);
        bool nuvoletta = Fumetto.Sta(chi);
        secondi /= Mathf.Min(1, Opzioni.VelocitaTesto); // con il testo lento la battuta resta di più
        // la battuta lunga finisce tutte le sue pagine prima di passare a quella dopo
        for (float t = 0; (t < secondi || nuvoletta && t < secondi * 3 && Fumetto.Sta(chi)) && !salta;)
        {
            Didascalia(Sotto(chi, nome, testo, nuvoletta));
            yield return Aspetta(0);
            if (!UIKit.MenuOpen) t += Time.deltaTime;
        }
        Didascalia("");
    }

    /// <summary>Fin dove arriva la voce nelle scene (metri): tutta la navata.</summary>
    public const float Sala = 20;

    /// <summary>
    /// La scritta in basso: quello che dice o pensa il protagonista (chi = null), o chi è fuori campo ma abbastanza vicino da sentirlo.
    /// Chi è inquadrato ha la nuvoletta sopra la testa.
    /// </summary>
    internal static string Sotto(VillageFigure chi, string nome, string testo, bool nuvoletta)
    {
        string scritta = string.IsNullOrEmpty(nome) ? testo : nome + ": «" + testo + "»";
        var cam = Camera.main;
        if (!chi || !cam) return scritta;
        if ((chi.Testa.position - cam.transform.position).sqrMagnitude > Sala * Sala) return ""; // non si sente
        if (!nuvoletta) return scritta; // troppe voci insieme: la nuvoletta non c'è
        if (!Fumetto.Sta(chi)) return ""; // ha finito
        if (Opzioni.ScritteSempre) return scritta;
        var v = cam.WorldToViewportPoint(chi.Testa.position);
        return v.z > 0 && v.x > .05f && v.x < .95f && v.y > .05f && v.y < .95f ? "" : scritta;
    }

    /// <summary>Menu dentro una scena: aspetta la scelta.</summary>
    public static IEnumerator Scegli(string titoloMenu, string testo, string[] opzioni, System.Action<int> fatto, UIKit.Page pagina = UIKit.Page.Dialogue)
    {
        int scelta = -1;
        UIKit.Choices(titoloMenu, testo, opzioni, i => scelta = i, pagina);
        while (scelta < 0) yield return null;
        FPSController.InputBlocked = true;
        fatto?.Invoke(scelta);
    }

    /// <summary>Aspetta un tasto (E o clic).</summary>
    public static IEnumerator Premi(string testo)
    {
        Didascalia(testo + $"  [{Tasti.Nome(Azione.Usa)}]");
        yield return null;
        while (!salta && !Prologo.Auto && !Tasti.Giu(Azione.Usa) && !Input.GetMouseButtonDown(0)) yield return Aspetta(0);
        Didascalia("");
    }

    // ---- giocatore ----

    /// <summary>Mette gli occhi del giocatore in un punto (serve anche da seduti), girati verso il bersaglio.</summary>
    public static void Occhi(Vector3 occhi, Vector3 verso)
    {
        var p = WorldAnchors.Player; var cam = Camera.main;
        if (!p || !cam) return;
        p.position += occhi - cam.transform.position;
        Vector3 d = verso - occhi;
        p.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
        cam.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, 0, 0);
    }

    public static IEnumerator Guarda(Vector3 bersaglio, float secondi)
    {
        var cam = Camera.main;
        if (!cam) yield break;
        Vector3 occhi = cam.transform.position, da = cam.transform.forward * Vector3.Distance(occhi, bersaglio);
        for (float t = 0; t < secondi && !salta; t += Time.deltaTime)
        {
            Occhi(occhi, occhi + Vector3.Slerp(da, bersaglio - occhi, Mathf.SmoothStep(0, 1, t / secondi)));
            yield return null;
        }
        Occhi(occhi, bersaglio);
    }

    public static IEnumerator Cammina(Vector3 a, float secondi, params Transform[] con)
    {
        var cam = Camera.main;
        if (!cam) yield break;
        Vector3 da = cam.transform.position, verso = a - da; verso.y = 0;
        var scarti = new List<Vector3>();
        foreach (var t in con) scarti.Add(t.position - da);
        for (float t = 0; ; t += Time.deltaTime)
        {
            var qui = Vector3.Lerp(da, a, salta ? 1 : t / secondi);
            Occhi(qui, qui + verso);
            for (int i = 0; i < con.Length; i++) { var v = qui + scarti[i]; v.y = con[i].position.y; con[i].SetPositionAndRotation(v, Quaternion.LookRotation(verso)); }
            if (salta || t >= secondi) yield break;
            yield return null;
        }
    }

    /// <summary>Una figura di scena (paesano o Giulia).</summary>
    public static VillageFigure Figura(Transform padre, Villager v, Vector3 pos, float yaw, bool seduto = false, Gesture gesto = Gesture.Nessuno)
    {
        var go = new GameObject("Scena_" + v.Id);
        go.transform.SetParent(padre);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        var f = VillageFigure.Build(go, v, v.Id == "figlia");
        f.Seated = seduto; f.Gesto = gesto;
        return f;
    }

    /// <summary>La mano di Giulia: la sinistra del giocatore la tiene.</summary>
    public static void Mano(VillageFigure giulia, bool tieni = true)
    {
        var m = giulia.transform.Find("Mano");
        if (!m)
        {
            m = new GameObject("Mano").transform;
            m.SetParent(giulia.transform, false);
            m.localPosition = new Vector3(.2f, .68f, .05f);
        }
        Braccia.Reggi(0, tieni ? m : null, Vector3.zero);
    }

    /// <summary>L'angolo sud-ovest della stanza di casa (le coordinate delle scene partono da lì).</summary>
    public static Vector3 Casa
    {
        get { var h = WorldAnchors.HomeSpawn; return h ? h.position - new Vector3(3.5f, h.position.y, 1.2f) : Vector3.zero; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => { InScena = false; salta = false; AudioListener.volume = 1; };
}
