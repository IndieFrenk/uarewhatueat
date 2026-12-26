using System;
using System.Linq;
using UnityEngine;

/// <summary>Cucinare (o fare altro) con Giulia: pochi gesti con le braccia, lei che parla. Niente sconfitta, Spazio tenuto salta.</summary>
public class CucinaInsieme : MonoBehaviour
{
    const float TienSpazio = 1.2f, Battito = 1f, Finestra = .25f;

    static CucinaInsieme corrente;
    public static bool InCorso => corrente != null;

    Giulia.Attivita attivita;
    Action fine;
    VillageFigure lei;
    int passo;
    float t, spazio, punti, daTenere, ultimoGesto;
    bool premuto;

    public static void Avvia(string ricetta, Action fine = null)
    {
        var s = GameState.Current;
        var a = Giulia.Trova(ricetta);
        if (InCorso || s == null || a == null || s.Daughter == null || s.Daughter.Taken) { fine?.Invoke(); return; }
        if (a.Cucina && Giulia.Manca(s, ricetta) is string manca) { UIKit.Toast(manca); fine?.Invoke(); return; }
        corrente = new GameObject(nameof(CucinaInsieme)).AddComponent<CucinaInsieme>();
        corrente.attivita = a;
        corrente.fine = fine;
        var figlia = FindAnyObjectByType<Daughter>();
        corrente.lei = figlia ? figlia.GetComponent<VillageFigure>() : null;
        if (a.Cucina) corrente.Banco();
        corrente.Entra();
    }

    Transform banco;
    GameObject impasto;
    bool miaScena;
    Vector3 primaPos; Quaternion primaRot;
    float finito = -1;
    static Vector3 Piano_ => Tavola.Centro + Vector3.up * .84f;

    // cosa c'è sul tavolo, ricetta per ricetta: gli ingredienti intorno, poi quello che si lavora in mezzo
    static readonly System.Collections.Generic.Dictionary<string, string[]> roba = new System.Collections.Generic.Dictionary<string, string[]>
    {
        { "pane", new[] { "tavola/ing_farina", "tavola/ing_lievito", "cucina/ciotola", "cucina/impasto_palla", "cucina/impasto_lievitato" } },
        { "maccheroni", new[] { "tavola/ing_farina", "tavola/ing_capra", "cucina/ferretto_maccherone", "cucina/ciotola", "cucina/impasto_palla", "cucina/impasto_steso" } },
        { "stocco", new[] { "tavola/ing_olio", "cucina/coltello", "cucina/ciotola", "cucina/stocco_mollo" } },
        { "cicoria", new[] { "tavola/ing_olio", "cucina/coltello", "cucina/ciotola", "tavola/ing_cicoria" } },
        { "nacatole", new[] { "tavola/ing_uova", "tavola/ing_farina", "cucina/schiumarola", "cucina/padella_olio", "cucina/impasto_palla", "cucina/nacatola_cruda" } },
        { "zeppole", new[] { "tavola/ing_farina", "tavola/ing_lievito", "cucina/schiumarola", "cucina/padella_olio", "cucina/impasto_lievitato", "cucina/zeppola_cruda" } },
    };

    void Banco()
    {
        var player = WorldAnchors.Player;
        if (!player || !roba.TryGetValue(attivita.Id, out var cose)) return;
        primaPos = player.position; primaRot = player.rotation;
        miaScena = !Regia.InScena;
        if (miaScena) Regia.Inizia("cucina");
        banco = new GameObject("Banco di cucina").transform;
        NataleModelli.Cosa(banco, Tavola.Centro + Vector3.up * .81f, new Vector3(1.8f, .04f, 1.05f), new Color(.55f, .38f, .24f));
        // tre posti per gli ingredienti (a sinistra, in fondo, a destra); in mezzo si lavora
        Vector3[] posti = { new Vector3(-.12f, 0, .36f), new Vector3(.3f, 0, .08f), new Vector3(-.12f, 0, -.36f), new Vector3(.22f, 0, -.34f) };
        for (int i = 0; i < cose.Length - 2; i++) NataleModelli.Prova(cose[i], banco, Piano_ + posti[i]);
        impasto = NataleModelli.Prova(cose[cose.Length - 2], banco, Piano_ + new Vector3(-.3f, 0, 0));
        var g = Regia.Figura(banco, GameState.Current.Daughter, Tavola.Centro + new Vector3(.45f, 0, .72f), -125);
        foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
        lei = g;
        Regia.Occhi(Tavola.Centro + new Vector3(-1.02f, 1.68f, 0), Piano_ + new Vector3(.08f, .24f, .08f)); // alto: la nuvoletta ci sta tutta
        WorldBuilder.Lamp(banco, Tavola.Centro + new Vector3(-.2f, 2f, -.1f), new Color(1f, .82f, .6f), 1.6f, 3.5f);
    }

    // Punti di prova: ogni attività e ricetta da sola, ingredienti compresi.
    public static void Prova(string id)
    {
        foreach (var r in Natale.Quaderno) GameState.Current.Clues.Add("dispensa:" + r.Id);
        if (id == "nacatole") GameState.Current.Day = 8;
        if (id == "zeppole") GameState.Current.Day = 9;
        Avvia(id);
    }

    Giulia.Passo Passo => attivita.Passi[passo];

    AudioSource fuoco;
    bool segnale;
    
    // frittura o pentola secondo la ricetta: dura quanto la cucina
    void Fuoco()
    {
        segnale = false;
        if (fuoco || !banco) return;
        var id = attivita.Id == "nacatole" || attivita.Id == "zeppole" || attivita.Id == "stocco" ? "cucina/frittura"
            : attivita.Id == "maccheroni" || attivita.Id == "cicoria" ? "cucina/pentola" : null;
        if (id != null) fuoco = Suono.Continuo(id, banco, .7f, 5);
    }
    
    void Entra()
    {
        t = daTenere = 0;
        Fuoco();
        premuto = false;
        if (Passo.Lei == null) return;
        if (lei) Fumetto.Di(lei, Passo.Lei, 2);
        else UIKit.Toast("Giulia: " + Passo.Lei, Passo.Secondi);
    }

    void Update()
    {
        if (!UIKit.MenuOpen && finito < 0 && Passo.Tipo == Giulia.Tipo.Tieni)
            Suggerimento.Mostra("", Azione.Usa, true, daTenere / (Passo.Secondi * .6f));
        else Suggerimento.Nascondi();
        if (UIKit.MenuOpen) return;
        if (finito >= 0) { if ((finito -= Time.deltaTime) < 0) Esci(); return; }
        if (banco) FPSController.InputBlocked = true;
        spazio = Tasti.Tenuto(Azione.Salta) ? spazio + Time.deltaTime : 0;
        if (spazio >= TienSpazio) { Chiudi(true); return; }

        var p = Passo;
        t += Time.deltaTime;
        bool giu = Tasti.Giu(Azione.Usa);
        if (p.Tipo == Giulia.Tipo.Ritmo && giu)
        {
            float scarto = Mathf.Abs(t / Battito - Mathf.Round(t / Battito));
            if (attivita.Cucina) Suono.Fai("cucina/impasto", banco ? banco.position : (Vector3?)null, 1, 3);
            if (scarto < Finestra) daTenere++;
            Gesto_(Gesto.Posa);
        }
        if (p.Tipo == Giulia.Tipo.Tieni && Tasti.Tenuto(Azione.Usa))
        {
            daTenere += Time.deltaTime;
            if (attivita.Cucina && Time.time - ultimoGesto > .9f) Suono.Fai(p.Cosa.Contains("coltello") ? "cucina/coltello" : "cucina/acqua", banco ? banco.position : (Vector3?)null, 1, 3);
            if (Time.time - ultimoGesto > .9f) ultimoGesto = Time.time;
            var gesto = p.Cosa.Contains("impast") ? Gesto.Impasta : p.Cosa.StartsWith("Scrivi") ? Gesto.Scrivi
                : p.Cosa.Contains("coltello") || p.Cosa.Contains("Cancella") || p.Cosa.Contains("sciarpa") ? Gesto.Accarezza
                : attivita.Cucina ? Gesto.Mescola : Gesto.Tocca;
            Braccia.Tieni(gesto, DoveLavora);
        }
        else Braccia.Lascia();
        if (p.Tipo == Giulia.Tipo.Momento && !segnale && t >= p.Secondi * .33f)
        {
            segnale = true;
            Suono.Fai("cucina/momento"); // qui si apre la finestra buona
        }
        if (p.Tipo == Giulia.Tipo.Momento && giu && !premuto)
        {
            premuto = true;
            // il momento giusto è a due terzi del passo; prima o dopo viene solo meno bene
            daTenere = 1 - Mathf.Clamp01(Mathf.Abs(t - p.Secondi * .66f) / (p.Secondi * .33f));
            Gesto_(Gesto.Lancia);
        }
        if (t < p.Secondi || p.Tipo == Giulia.Tipo.Parla && lei && t < p.Secondi * 3 && Fumetto.Sta(lei)) return; // prima finisce di parlare

        punti += p.Tipo == Giulia.Tipo.Ritmo ? Mathf.Clamp01(daTenere / (p.Secondi / Battito * .7f))
            : p.Tipo == Giulia.Tipo.Tieni ? Mathf.Clamp01(daTenere / (p.Secondi * .6f))
            : p.Tipo == Giulia.Tipo.Momento ? daTenere : 0;
        if (banco && passo == attivita.Passi.Length / 2 && roba.TryGetValue(attivita.Id, out var cose)) // a metà l'impasto cambia
        {
            if (impasto) Destroy(impasto);
            impasto = NataleModelli.Prova(cose[cose.Length - 1], banco, Piano_ + new Vector3(-.3f, 0, 0));
        }
        if (++passo < attivita.Passi.Length) Entra();
        else Chiudi(false);
    }

    // il punto su cui si lavora: l'impasto sul banco, altrimenti davanti a sé
    Vector3 DoveLavora()
    {
        if (banco) return Piano_ + new Vector3(-.3f, .08f, 0);
        var cam = Camera.main;
        return cam ? cam.transform.position + cam.transform.forward * .5f - cam.transform.up * .3f : Vector3.zero;
    }

    void Gesto_(Gesto g)
    {
        ultimoGesto = Time.time;
        var cam = Camera.main;
        if (cam) Braccia.Fai(g, cam.transform.position + cam.transform.forward * .5f - cam.transform.up * .3f);
    }

    void OnDestroy() { Braccia.Lascia(); Suggerimento.Nascondi(); if (foglio) Destroy(foglio.gameObject); }

    void Chiudi(bool saltata)
    {
        Braccia.Lascia();
        int giocati = attivita.Passi.Count(x => x.Tipo != Giulia.Tipo.Parla);
        string commento = Giulia.Concludi(GameState.Current, attivita.Id, giocati == 0 ? 1 : punti / giocati, saltata);
        if (fuoco) Destroy(fuoco.gameObject);
        if (attivita.Cucina && !saltata) Suono.Fai("cucina/pronto", banco ? banco.position : (Vector3?)null, 1, 3);
        if (lei) Fumetto.Di(lei, commento, 2);
        else UIKit.Toast("Giulia: " + commento, 5f);
        if (!banco) { Esci(); return; }
        if (impasto) Destroy(impasto);
        NataleModelli.Prova("tavola/piatto_" + attivita.Id, banco, Piano_ + new Vector3(-.3f, 0, 0)); // il piatto finito
        finito = saltata ? .5f : 3.5f;
    }

    void Esci()
    {
        if (banco)
        {
            Destroy(banco.gameObject);
            var player = WorldAnchors.Player;
            if (player) player.SetPositionAndRotation(primaPos, primaRot);
            if (miaScena) Regia.Fine();
        }
        corrente = null;
        Destroy(gameObject);
        fine?.Invoke();
    }

    // la ricetta: un foglietto in basso, con gli stessi caratteri del resto
    RectTransform foglio, barra, segno;
    UnityEngine.UI.Text cosa, tasto;
    const float Largo = 560;

    void LateUpdate()
    {
        bool vedi = corrente == this && !UIKit.MenuOpen && finito < 0;
        if (foglio) foglio.gameObject.SetActive(vedi);
        if (!vedi) return;
        if (!foglio)
        {
            foglio = BottegaUI.Rect(UIKit.Ensure().Canvas.transform, "Ricetta", 0, -40, Largo, 142, new Vector2(.5f, 0));
            BottegaUI.Sheet(foglio, BottegaUI.Paper);
            BottegaUI.Print(foglio, attivita.Nome, 19, BottegaUI.Red, 26, 14, Largo - 52, 26, TextAnchor.MiddleLeft, BottegaUI.Type, true);
            cosa = BottegaUI.Print(foglio, "", 25, BottegaUI.Ink, 26, 40, Largo - 52, 34, TextAnchor.MiddleLeft, BottegaUI.Serif, true);
            BottegaUI.Box(foglio, BottegaUI.C(0x736047, .35f), 26, 84, Largo - 52, 10);
            barra = BottegaUI.Box(foglio, BottegaUI.Red, 26, 84, 0, 10).rectTransform;
            segno = BottegaUI.Box(foglio, BottegaUI.Ink, 26 + (Largo - 52) * .66f, 79, 3, 20).rectTransform;
            tasto = BottegaUI.Print(foglio, "", 18, BottegaUI.Ink, 26, 102, Largo - 52, 26, TextAnchor.MiddleLeft, BottegaUI.Type, true);
        }
        var p = Passo;
        cosa.text = p.Cosa;
        string usa = Tasti.Nome(Azione.Usa), salta = Tasti.Nome(Azione.Salta) + " a lungo: salta";
        tasto.text = p.Tipo == Giulia.Tipo.Ritmo ? $"[{usa}] a tempo   ·   {salta}" : p.Tipo == Giulia.Tipo.Momento ? $"[{usa}] sul segno   ·   {salta}" : salta;
        float riempi = p.Tipo == Giulia.Tipo.Ritmo ? 1 - Mathf.Repeat(t / Battito, 1) : t / p.Secondi;
        barra.sizeDelta = new Vector2((Largo - 52) * Mathf.Clamp01(riempi), 10);
        segno.gameObject.SetActive(p.Tipo == Giulia.Tipo.Momento);
    }
}
