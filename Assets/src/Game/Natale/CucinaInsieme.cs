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
        corrente.Entra();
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

    void Entra()
    {
        t = daTenere = 0;
        premuto = false;
        if (Passo.Lei == null) return;
        if (lei) Fumetto.Di(lei, Passo.Lei, 2);
        else UIKit.Toast("Giulia: " + Passo.Lei, Passo.Secondi);
    }

    void Update()
    {
        if (UIKit.MenuOpen) return;
        spazio = Input.GetKey(KeyCode.Space) ? spazio + Time.deltaTime : 0;
        if (spazio >= TienSpazio) { Chiudi(true); return; }

        var p = Passo;
        t += Time.deltaTime;
        bool giu = Input.GetKeyDown(KeyCode.E);
        if (p.Tipo == Giulia.Tipo.Ritmo && giu)
        {
            float scarto = Mathf.Abs(t / Battito - Mathf.Round(t / Battito));
            if (scarto < Finestra) daTenere++;
            Gesto_(Gesto.Posa);
        }
        if (p.Tipo == Giulia.Tipo.Tieni && Input.GetKey(KeyCode.E))
        {
            daTenere += Time.deltaTime;
            if (Time.time - ultimoGesto > .9f) Gesto_(Gesto.Prendi);
        }
        if (p.Tipo == Giulia.Tipo.Momento && giu && !premuto)
        {
            premuto = true;
            // il momento giusto è a due terzi del passo; prima o dopo viene solo meno bene
            daTenere = 1 - Mathf.Clamp01(Mathf.Abs(t - p.Secondi * .66f) / (p.Secondi * .33f));
            Gesto_(Gesto.Lancia);
        }
        if (t < p.Secondi) return;

        punti += p.Tipo == Giulia.Tipo.Ritmo ? Mathf.Clamp01(daTenere / (p.Secondi / Battito * .7f))
            : p.Tipo == Giulia.Tipo.Tieni ? Mathf.Clamp01(daTenere / (p.Secondi * .6f))
            : p.Tipo == Giulia.Tipo.Momento ? daTenere : 0;
        if (++passo < attivita.Passi.Length) Entra();
        else Chiudi(false);
    }

    void Gesto_(Gesto g)
    {
        ultimoGesto = Time.time;
        var cam = Camera.main;
        if (cam) Braccia.Fai(g, cam.transform.position + cam.transform.forward * .5f - cam.transform.up * .3f);
    }

    void Chiudi(bool saltata)
    {
        int giocati = attivita.Passi.Count(x => x.Tipo != Giulia.Tipo.Parla);
        string commento = Giulia.Concludi(GameState.Current, attivita.Id, giocati == 0 ? 1 : punti / giocati, saltata);
        if (lei) Fumetto.Di(lei, commento, 2);
        else UIKit.Toast("Giulia: " + commento, 5f);
        corrente = null;
        Destroy(gameObject);
        fine?.Invoke();
    }

    void OnGUI()
    {
        if (corrente != this || UIKit.MenuOpen) return;
        var p = Passo;
        float w = 460, x = (Screen.width - w) / 2, y = Screen.height - 150;
        string tasto = p.Tipo == Giulia.Tipo.Ritmo ? "Premi E a tempo" : p.Tipo == Giulia.Tipo.Tieni ? "Tieni premuto E"
            : p.Tipo == Giulia.Tipo.Momento ? "Premi E al segno" : "";
        GUI.Box(new Rect(x, y, w, 96), attivita.Nome);
        GUI.Label(new Rect(x + 16, y + 24, w - 32, 22), p.Cosa);
        GUI.Label(new Rect(x + 16, y + 44, w - 32, 22), tasto);
        GUI.Box(new Rect(x + 16, y + 68, w - 32, 10), GUIContent.none);
        float riempi = p.Tipo == Giulia.Tipo.Ritmo ? 1 - Mathf.Repeat(t / Battito, 1) : t / p.Secondi;
        GUI.DrawTexture(new Rect(x + 16, y + 68, (w - 32) * Mathf.Clamp01(riempi), 10), Texture2D.whiteTexture);
        if (p.Tipo == Giulia.Tipo.Momento) GUI.DrawTexture(new Rect(x + 16 + (w - 32) * .66f, y + 64, 3, 18), Texture2D.whiteTexture);
        GUI.Label(new Rect(x + 16, y + 98, w, 22), "Tieni Spazio per saltare");
    }
}
