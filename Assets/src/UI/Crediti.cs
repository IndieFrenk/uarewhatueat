using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>Titoli che scorrono, dal testo in Resources/crediti.txt. Si saltano con Esc, Invio o il tasto in basso.</summary>
public class Crediti : MonoBehaviour
{
    public static void Apri(Action fine)
    {
        if (Prologo.Auto) { fine(); return; }
        void Chiudi() { UIKit.CloseMenu(); fine(); }
        var radice = UIKit.Apri(C(0x0b0908, .96f), Chiudi);

        var finestra = Rect(radice, "Finestra", 0, 0, 900, 0, Center);
        finestra.anchorMin = new Vector2(.5f, 0);
        finestra.anchorMax = new Vector2(.5f, 1);
        finestra.offsetMin = new Vector2(-450, 110);
        finestra.offsetMax = new Vector2(450, -30);
        finestra.gameObject.AddComponent<RectMask2D>();

        var testo = UIKit.Label(finestra, Componi(), 26, TextAnchor.UpperCenter);
        testo.font = Serif;
        testo.color = Milk;
        testo.supportRichText = true;
        testo.raycastTarget = false;
        testo.lineSpacing = 1.15f;
        var r = testo.rectTransform;
        r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, 1);
        r.sizeDelta = new Vector2(0, testo.preferredHeight + 90); // aria in fondo: l'ultima riga non finisce sotto il bordo
        radice.gameObject.AddComponent<Crediti>().Prepara(r, finestra);

        var sotto = Rect(radice, "Piede", 0, 0, 260, 54, new Vector2(.5f, 0));
        sotto.anchoredPosition = new Vector2(0, 34);
        UIKit.Fuoco(UIKit.Tasto(sotto, "Chiudi", 0, 0, 260, 54, Chiudi, TextAnchor.MiddleCenter, 26, Milk));
    }

    static string Componi()
    {
        var file = Resources.Load<TextAsset>("crediti");
        var t = new StringBuilder();
        if (file)
            foreach (var riga in file.text.Replace("\r", "").Split('\n'))
                if (!riga.StartsWith("//"))
                    t.Append(riga.StartsWith("# ") ? $"<size=34><color=#e4b879>{riga.Substring(2)}</color></size>" : riga).Append('\n');
        return t.ToString().Replace("{mappa}", Canolo.Credit);
    }

    RectTransform testo, finestra;
    float y, attesa;

    void Prepara(RectTransform t, RectTransform f)
    {
        testo = t; finestra = f;
        attesa = Time.unscaledTime + 1.5f;
    }

    void Update()
    {
        if (!testo) return;
        // rotella e frecce su/giù scorrono a mano
        float mano = -Input.mouseScrollDelta.y * 50;
        if (Input.GetKey(KeyCode.DownArrow)) mano += 300 * Time.unscaledDeltaTime;
        if (Input.GetKey(KeyCode.UpArrow)) mano -= 300 * Time.unscaledDeltaTime;
        if (mano != 0) attesa = Time.unscaledTime + 2;
        else if (Time.unscaledTime > attesa) mano = 45 * Time.unscaledDeltaTime;
        y = Mathf.Clamp(y + mano, 0, Mathf.Max(0, testo.rect.height - finestra.rect.height));
        testo.anchoredPosition = new Vector2(0, y);
    }
}
