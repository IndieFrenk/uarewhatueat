using System;
using UnityEngine;
using UnityEngine.UI;
using static BottegaUI;

/// <summary>Le azioni che il giocatore può mettere su un altro tasto. Nessuno legge Input.GetKey direttamente per queste.</summary>
public enum Azione { Avanti, Indietro, Sinistra, Destra, Corri, Salta, Abbassati, Usa, Posa, Lancia, Ruota, Prezzo, Butta, Quaderno, Tempo, Clacson, Leggi }

public static class Tasti
{
    static readonly (string nome, KeyCode tasto)[] base_ =
    {
        ("Avanti / gas", KeyCode.W), ("Indietro / freno", KeyCode.S), ("Sinistra", KeyCode.A), ("Destra", KeyCode.D),
        ("Corri", KeyCode.LeftShift), ("Salta / freno a mano", KeyCode.Space), ("Accovacciati", KeyCode.C), ("Usa / scendi", KeyCode.E),
        ("Posa il prodotto", KeyCode.Mouse0), ("Lancia il prodotto", KeyCode.Mouse1), ("Ruota / raddrizza", KeyCode.R), ("Prezzatrice", KeyCode.P),
        ("Butta lo scaduto", KeyCode.X), ("Quaderno", KeyCode.J), ("Fai passare il tempo", KeyCode.T), ("Clacson", KeyCode.H),
        ("Leggi (TV)", KeyCode.F),
    };
    static KeyCode[] scelti;

    static KeyCode[] Scelti
    {
        get
        {
            if (scelti != null) return scelti;
            scelti = new KeyCode[base_.Length];
            for (int i = 0; i < scelti.Length; i++) scelti[i] = (KeyCode)PlayerPrefs.GetInt("tasto_" + (Azione)i, (int)base_[i].tasto);
            return scelti;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Azzera() { scelti = null; inAscolto = null; finito = -9; }

    public static KeyCode Di(Azione a) => Scelti[(int)a];
    public static bool Giu(Azione a) => Time.frameCount != UIKit.ChiusoAl && Input.GetKeyDown(Di(a));
    public static bool Tenuto(Azione a) => Input.GetKey(Di(a));
    /// <summary>-1, 0 o 1.</summary>
    public static float Asse(Azione meno, Azione piu) => (Tenuto(piu) ? 1 : 0) - (Tenuto(meno) ? 1 : 0);
    public static bool SiMuove => Asse(Azione.Sinistra, Azione.Destra) != 0 || Asse(Azione.Indietro, Azione.Avanti) != 0;

    /// <summary>Come si scrive a schermo: «E», «Spazio», «Clic sinistro».</summary>
    public static string Nome(Azione a) => Nome(Di(a));

    static string Nome(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.Space: return "Spazio";
            case KeyCode.LeftShift: return "Maiusc";
            case KeyCode.RightShift: return "Maiusc destro";
            case KeyCode.LeftControl: return "Ctrl";
            case KeyCode.RightControl: return "Ctrl destro";
            case KeyCode.LeftAlt: return "Alt";
            case KeyCode.AltGr: case KeyCode.RightAlt: return "Alt Gr";
            case KeyCode.Return: return "Invio";
            case KeyCode.Backspace: return "Cancella";
            case KeyCode.UpArrow: return "Freccia su";
            case KeyCode.DownArrow: return "Freccia giù";
            case KeyCode.LeftArrow: return "Freccia sinistra";
            case KeyCode.RightArrow: return "Freccia destra";
            case KeyCode.Mouse0: return "Clic sin.";
            case KeyCode.Mouse1: return "Clic des.";
            case KeyCode.Mouse2: return "Rotella";
        }
        string n = k.ToString();
        return n.StartsWith("Alpha") ? n.Substring(5) : n.StartsWith("Keypad") ? "Num " + n.Substring(6) : n;
    }

    /// <summary>Se il tasto era già di un'altra azione, le due si scambiano: nessuna resta senza.</summary>
    static void Metti(Azione a, KeyCode k)
    {
        int altra = Array.IndexOf(Scelti, k);
        if (altra >= 0) Scrivi(altra, Di(a));
        Scrivi((int)a, k);
        PlayerPrefs.Save();
    }

    static void Scrivi(int i, KeyCode k) { Scelti[i] = k; PlayerPrefs.SetInt("tasto_" + (Azione)i, (int)k); }

    // ---------------------------------------------------------------- schermata

    static Azione? inAscolto;
    static int finito = -9;
    /// <summary>Si sta aspettando il tasto nuovo: Esc e i numeri non devono comandare il menu.</summary>
    public static bool InAscolto => inAscolto != null || Time.frameCount <= finito + 1;

    public static void Apri(Action torna)
    {
        inAscolto = null;
        var radice = UIKit.Apri(C(0x0b0908, .62f), torna);
        var foglio = Rect(radice, "Tasti", 0, 0, 1000, 750, Center);
        Sheet(foglio, Paper);
        Print(foglio, "I tasti", 43, Ink, 60, 30, 500, 58, TextAnchor.MiddleLeft, Serif, true);
        Print(foglio, "Scegli una voce, poi premi il tasto nuovo. Esc annulla.", 21, Ink, 60, 92, 880, 34, TextAnchor.MiddleLeft, Serif);
        Box(foglio, Ink, 60, 136, 880, 2);
        var valori = new Text[base_.Length];
        Selectable primo = null;
        for (int i = 0; i < base_.Length; i++)
        {
            int k = i;
            float x = 60 + i / 9 * 450, y = 156 + i % 9 * 56;
            var b = UIKit.Tasto(foglio, "", x, y, 430, 50, () =>
            {
                if (InAscolto) return;
                inAscolto = (Azione)k; finito = Time.frameCount;
                valori[k].text = "premi…";
            });
            Print(b.transform, base_[i].nome, 22, Ink, 14, 0, 252, 50, TextAnchor.MiddleLeft, Serif, true);
            valori[i] = Print(b.transform, "", 21, Red, 262, 0, 156, 50, TextAnchor.MiddleRight, BottegaUI.Type, true);
            if (!primo) primo = b;
        }
        void Scrivi() { for (int i = 0; i < valori.Length; i++) valori[i].text = Nome((Azione)i); }
        Scrivi();
        foglio.gameObject.AddComponent<Ascolto>().fatto = Scrivi;
        UIKit.Tasto(foglio, "Indietro", 60, 678, 260, 50, () => { if (!InAscolto) torna(); }, TextAnchor.MiddleCenter);
        UIKit.Tasto(foglio, "Predefiniti", 620, 678, 320, 50, () =>
        {
            if (InAscolto) return;
            for (int i = 0; i < base_.Length; i++) { PlayerPrefs.DeleteKey("tasto_" + (Azione)i); }
            scelti = null;
            Scrivi();
        }, TextAnchor.MiddleCenter);
        UIKit.Fuoco(primo);
    }

    sealed class Ascolto : MonoBehaviour
    {
        public Action fatto;
        static readonly KeyCode[] tutti = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        void Update()
        {
            if (inAscolto == null || Time.frameCount <= finito + 1 || !Input.anyKeyDown) return;
            foreach (var k in tutti)
            {
                if (k >= KeyCode.JoystickButton0 || !Input.GetKeyDown(k)) continue;
                if (k != KeyCode.Escape) Metti(inAscolto.Value, k);
                inAscolto = null; finito = Time.frameCount;
                fatto();
                return;
            }
        }

        void OnDestroy() => inAscolto = null;
    }
}
