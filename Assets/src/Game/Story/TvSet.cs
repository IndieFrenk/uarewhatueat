using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>
/// La TV di casa. Usa: canale 1 (il telegiornale in studio), canale 2 (televideo), spenta. Leggi: il testo su un foglio.
/// Si vede sul vetro dell'apparecchio (Canvas nel mondo), a gioco che continua. Il TG acceso lascia l'indizio tv_dayN.
/// </summary>
public class TvSet : Interactable
{
    // calibrazione sul vetro del modello casa_interno, rispetto alla scatola "TV"
    static readonly Vector2 Vetro = new Vector2(.69f, .71f); // quanta parte di larghezza e altezza
    const float Rialzo = .055f, Sporgenza = .012f;          // frazione dell'altezza in su; metri in fuori

    const float L = 620, A = 400;

    int canale; // 0 spenta, 1 studio, 2 televideo
    int giorno;
    bool leggendo;
    AudioSource voce;
    float volume;

    GameObject schermo, studio, televideo;
    RectTransform testa, bocca, occhioSx, occhioDx;
    Text fascia, ora, testata, corpo;

    readonly List<(string testo, bool muto)> notizie = new List<(string, bool)>();
    readonly List<(int numero, string titolo, string corpo)> pagine = new List<(int, string, string)>();
    int frase, pagina;
    float t;

    public override string Prompt => canale == 0 ? "Accendi la TV"
        : (canale == 1 ? "Canale 2: televideo" : "Spegni la TV") + $"   [{Tasti.Nome(Azione.Leggi)}] Leggi";

    public override bool CanInteract => GameState.Current != null && !UIKit.MenuOpen;
    public override Gesto Gesto => Gesto.TV;

    public override void Interact()
    {
        if (canale == 2) { Spegni(); return; }
        if (canale == 0) Accendi();
        canale++;
        frase = pagina = 0;
        t = 0;
        studio.SetActive(canale == 1);
        televideo.SetActive(canale == 2);
        if (voce) voce.volume = canale == 1 ? volume : volume * .25f; // il televideo lascia l'audio in sottofondo
        Disegna();
    }

    void Accendi()
    {
        var s = GameState.Current;
        giorno = s.Day;
        s.Clues.Add($"tv_day{giorno}");
        Prepara();
        if (!schermo) Costruisci();
        Appoggia();
        schermo.SetActive(true);
        Suono.Fai("casa/tv_accendi", transform.position, 1, 8);
        voce = Suono.Continuo("casa/tv_tg", transform, .6f, 8);
        if (voce) volume = voce.volume;
    }

    void Spegni()
    {
        canale = 0;
        if (voce) Destroy(voce.gameObject);
        if (schermo) schermo.SetActive(false);
        Suono.Fai("casa/tv_spegni", transform.position, 1, 8);
    }

    void OnDestroy()
    {
        if (schermo) Destroy(schermo);
    }

    void Update()
    {
        if (canale == 0) return;
        var player = WorldAnchors.Player;
        var s = GameState.Current;
        // fuori di casa (o il giorno dopo) si spegne: non si paga niente per una TV che nessuno vede
        if (s == null || s.Day != giorno || !player || GameFlow.LuogoDi(player.position) != Luogo.Casa) { Spegni(); return; }
        if (!UIKit.MenuOpen) leggendo = false;
        if (voce) voce.ignoreListenerPause = leggendo; // si sente mentre si legge, si ferma in pausa
        if (!UIKit.MenuOpen && PlayerInteraction.Looking == this && Tasti.Giu(Azione.Leggi)) { Leggi(); return; }

        t += Time.deltaTime;
        if (t >= Durata()) Avanti();
        Disegna();
    }

    // canale 1: le frasi, poi una pausa; canale 2: le pagine in tondo
    float Durata()
    {
        float v = Opzioni.VelocitaTesto;
        if (canale == 2) return Mathf.Max(7, Battute.Lettura(pagine[pagina].corpo, v));
        return frase < notizie.Count ? Battute.Lettura(notizie[frase].testo, v) : 6;
    }

    void Avanti()
    {
        t = 0;
        if (canale == 2) pagina = (pagina + 1) % pagine.Count;
        else frase = (frase + 1) % (notizie.Count + 1);
    }

    void Leggi()
    {
        leggendo = true;
        if (voce) voce.ignoreListenerPause = true;
        var testo = canale == 1 ? string.Join("\n\n", StoryTexts.Tg(giorno))
            : string.Join("\n\n", pagine.ConvertAll(p => $"P{p.numero}  {p.titolo}\n{p.corpo.Replace("\n\n", "\n")}"));
        UIKit.Choices(canale == 1 ? "Telegiornale" : "Televideo", testo, new[] { "Chiudi" }, _ => { }, UIKit.Page.Letter, UIKit.CloseMenu);
    }

    // ---------------------------------------------------------------- i testi

    void Prepara()
    {
        var edizione = StoryTexts.Tg(giorno);
        notizie.Clear();
        foreach (var f in Battute.Frasi(string.Join("\n\n", edizione)))
            foreach (var pezzo in Battute.Spezza(f.testo, 40, 2)) // nella fascia ci stanno due righe
                notizie.Add((pezzo.Replace('\n', ' '), f.muto));

        // il televideo riassume: la prima frase detta di ogni capoverso
        pagine.Clear();
        var righe = new List<string>();
        int numero = 101;
        foreach (var testo in edizione)
            foreach (var capoverso in testo.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var detta = Battute.Frasi(capoverso).Find(f => !f.muto && f.testo.Length > 22).testo; // «Buongiorno.» non è un titolo
                if (detta == null) continue;
                var titolo = Battute.Spezza(detta, 38, 100)[0].Split('\n');
                if (righe.Count > 0 && righe.Count + titolo.Length > 9) { pagine.Add((numero++, "ULTIM'ORA", string.Join("\n", righe))); righe.Clear(); }
                righe.AddRange(titolo);
                righe.Add("");
            }
        if (righe.Count > 0) pagine.Add((numero, "ULTIM'ORA", string.Join("\n", righe).TrimEnd()));
        pagine.Add((200, "IL TEMPO", StoryTexts.Meteo(giorno)));
        pagine.Add((300, "NUMERI UTILI", StoryTexts.NumeriUtili));
    }

    // ---------------------------------------------------------------- lo schermo

    void Disegna()
    {
        var cfg = GlobalConfig.Instance;
        string adesso = $"{(int)cfg.currentHour:00}:{(int)cfg.currentMinute:00}";
        if (canale == 2)
        {
            var p = pagine[pagina];
            testata.text = $"P{p.numero}  <color=#ffff00>TELEVIDEO</color>  {Natale.Data(giorno)} dic  <color=#00ffff>{adesso}</color>";
            corpo.text = $"<color=#00ff00>{p.titolo}</color>\n\n{p.corpo}";
            return;
        }
        ora.text = adesso;
        bool notizia = frase < notizie.Count;
        fascia.text = notizia ? notizie[frase].testo : "";
        fascia.color = notizia && notizie[frase].muto ? C(0xffe27a) : Color.white;
        fascia.fontStyle = notizia && notizie[frase].muto ? FontStyle.Italic : FontStyle.Normal;

        // la bocca si muove solo per il tempo di dire la frase, poi aspetta
        float secondi = Time.time;
        bool parla = notizia && !notizie[frase].muto && t < notizie[frase].testo.Length * .055f;
        bocca.sizeDelta = new Vector2(30, parla ? 5 + 15 * Mathf.Abs(Mathf.Sin(secondi * 11) * Mathf.Sin(secondi * 4.3f)) : 5);
        testa.localRotation = Quaternion.Euler(0, 0, parla ? Mathf.Sin(secondi * 1.9f) * 3 : 0);
        var occhio = new Vector2(10, secondi % 3.7f < .12f ? 2 : 9);
        occhioSx.sizeDelta = occhioDx.sizeDelta = occhio;
    }

    // sulla faccia davanti della scatola "TV": quella più larga, dal lato di chi l'accende
    void Appoggia()
    {
        var s = transform.lossyScale;
        bool lungoX = s.x > s.z;
        var fuori = lungoX ? transform.forward : transform.right;
        var player = WorldAnchors.Player;
        if (player && Vector3.Dot(fuori, player.position - transform.position) < 0) fuori = -fuori;
        float largo = lungoX ? s.x : s.z, fondo = lungoX ? s.z : s.x;
        var r = schermo.transform;
        r.SetPositionAndRotation(transform.position + fuori * (fondo / 2 + Sporgenza) + Vector3.up * (s.y * Rialzo), Quaternion.LookRotation(-fuori));
        r.localScale = new Vector3(largo * Vetro.x / L, s.y * Vetro.y / A, .001f);
    }

    void Costruisci()
    {
        schermo = new GameObject("Schermo TV", typeof(RectTransform));
        schermo.layer = 5;
        var canvas = schermo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        schermo.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
        schermo.AddComponent<RectMask2D>();
        ((RectTransform)schermo.transform).sizeDelta = new Vector2(L, A);

        studio = Foglio("Studio", C(0x1f3f73));
        var p = studio.transform;
        for (int i = 0; i < 5; i++) Box(p, C(0x2c558f), 30 + i * 36, 20, 16, 260); // la parete a listelli
        Box(p, C(0x14213d), 400, 40, 190, 130);
        Print(p, "TG", 84, C(0xe8c547), 400, 40, 190, 130, TextAnchor.MiddleCenter, Serif, true);

        // il conduttore: nessuno in particolare
        Color giacca = C(0x6b4a2f), pelle = C(0xd9a982), capelli = C(0x3b3029), scuro = C(0x2a1b16);
        Tondo_(p, giacca, 145, 195, 260, 120);
        Box(p, giacca, 145, 250, 260, 100);
        Box(p, C(0xece7da), 252, 200, 46, 100);
        Box(p, C(0x7a1f24), 268, 208, 14, 92);
        Box(p, pelle, 254, 170, 42, 45);

        testa = Rect(p, "Testa", 205, 50, 140, 150);
        testa.pivot = new Vector2(.5f, 0);
        testa.anchoredPosition = new Vector2(275, -200);
        Tondo_(testa, capelli, 14, 0, 112, 100);
        Tondo_(testa, pelle, 14, 60, 20, 30);
        Tondo_(testa, pelle, 106, 60, 20, 30);
        Tondo_(testa, pelle, 22, 15, 96, 128);
        Box(testa, capelli, 42, 55, 20, 4);
        Box(testa, capelli, 78, 55, 20, 4);
        occhioSx = Tondo_(testa, scuro, 47, 66, 10, 9);
        occhioDx = Tondo_(testa, scuro, 83, 66, 10, 9);
        Box(testa, C(0xb98763), 66, 72, 8, 26);
        bocca = Tondo_(testa, C(0x5a1f1c), 55, 111, 30, 5);

        Box(p, C(0x8a6136), 40, 262, 540, 16); // la scrivania di legno finto
        Box(p, C(0x6e4a27), 60, 278, 500, 122);

        Box(p, C(0x0d1a4a, .94f), 0, 304, L, 96);
        Box(p, C(0xc0272d), 0, 300, L, 5);
        fascia = Print(p, "", 32, Color.white, 14, 308, L - 28, 88, TextAnchor.MiddleCenter, Serif, true);
        fascia.resizeTextForBestFit = true;
        fascia.resizeTextMinSize = 20;
        fascia.resizeTextMaxSize = 32;
        Box(p, C(0x0d1a4a), L - 130, 0, 130, 40);
        ora = Print(p, "", 30, Color.white, L - 130, 0, 130, 40, TextAnchor.MiddleCenter, BottegaUI.Type, true);

        televideo = Foglio("Televideo", Color.black);
        var v = televideo.transform;
        testata = Print(v, "", 25, Color.white, 10, 8, L - 16, 34, TextAnchor.MiddleLeft, BottegaUI.Type, true);
        Box(v, C(0x0000ff), 0, 46, L, 4);
        corpo = Print(v, "", 25, Color.white, 10, 60, L - 16, A - 66, TextAnchor.UpperLeft, BottegaUI.Type, true);
    }

    GameObject Foglio(string nome, Color colore)
    {
        var foglio = Box(schermo.transform, colore, 0, 0, L, A);
        foglio.name = nome;
        return foglio.gameObject;
    }

    static RectTransform Tondo_(Transform p, Color colore, float x, float y, float w, float h)
    {
        var i = Box(p, colore, x, y, w, h);
        i.sprite = Tondo();
        var r = i.rectTransform;
        r.pivot = new Vector2(.5f, .5f); // la bocca e gli occhi si aprono dal centro
        r.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2));
        return r;
    }
}
