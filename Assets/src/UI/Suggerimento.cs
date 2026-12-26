using UnityEngine;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>
/// «Tieni premuto [E] verbo», col cerchio che si riempie attorno al tasto. Sta sopra le scene (anche sopra il prologo).
/// Si chiama Mostra a ogni fotogramma (o quando cambia qualcosa) e Nascondi alla fine.
/// </summary>
public static class Suggerimento
{
    static GameObject tela;
    static RectTransform riga;
    static Text prima, tasto, dopo;
    static Image giro, pieno;

    /// <summary>avanzamento da 0 a 1 (conta solo se tenuto). dalBasso: altezza sullo schermo di riferimento 1600×900.</summary>
    public static void Mostra(string verbo, Azione azione, bool tenuto = false, float avanzamento = 0, float dalBasso = 200)
    {
        if (!tela) Crea();
        tela.SetActive(true);
        riga.anchoredPosition = new Vector2(0, dalBasso);
        prima.text = tenuto ? "Tieni premuto" : "";
        tasto.text = Tasti.Nome(azione);
        dopo.text = verbo;
        giro.enabled = pieno.enabled = tenuto;
        pieno.fillAmount = Mathf.Clamp01(avanzamento);
    }

    public static void Nascondi()
    {
        if (tela) tela.SetActive(false);
    }

    static void Crea()
    {
        tela = new GameObject("Suggerimento", typeof(RectTransform));
        var canvas = tela.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 210;
        var scala = tela.AddComponent<CanvasScaler>();
        scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scala.referenceResolution = new Vector2(1600, 900);
        scala.matchWidthOrHeight = .5f;

        riga = Rect(tela.transform, "Riga", 0, 0, 720, 64, new Vector2(.5f, 0));
        prima = Shadowed(Print(riga, "", 26, Milk, 0, 9, 316, 46, TextAnchor.MiddleRight, Serif, true));
        giro = Cerchio(C(0x161310, .7f));
        pieno = Cerchio(Gold);
        pieno.type = Image.Type.Filled;
        pieno.fillMethod = Image.FillMethod.Radial360;
        pieno.fillOrigin = (int)Image.Origin360.Top;
        tasto = Key(riga, "", 343, 15);
        dopo = Shadowed(Print(riga, "", 26, Milk, 404, 9, 316, 46, TextAnchor.MiddleLeft, Serif, true));
        dopo.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    static Image Cerchio(Color colore)
    {
        var c = Box(riga, colore, 328, 0, 64, 64);
        c.sprite = Tondo(true);
        return c;
    }
}
