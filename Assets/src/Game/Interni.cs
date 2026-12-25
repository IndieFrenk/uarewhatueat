using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unico punto che legge Resources/Models/v5/interni/interni.json (formato in testa a design/modelli-3d/strumenti/interni_paese.py).
/// Coordinate di stanza: origine nell'angolo sud-ovest, y = 0 pavimento, x est, z nord. Se manca qualcosa valgono i ripieghi qui sotto.
/// </summary>
public class Interni
{
    const string File = "Models/v5/interni/interni";

    public struct Punto { public Vector3 pos; public float yaw; }

    public float larghezza, profondita, altezza, porta;
    public Punto comparsa;
    public readonly List<Bounds> collisioni = new List<Bounds>();
    public readonly List<(Vector3 pos, float intensita, float raggio)> luci = new List<(Vector3, float, float)>();
    readonly Dictionary<string, Punto> punti = new Dictionary<string, Punto>();
    public bool daJson;

    /// <summary>Punto col nome dato (coordinate di stanza); se il modello non lo dice vale il ripiego.</summary>
    public Punto this[string nome] => punti.TryGetValue(nome, out var p) ? p : Ripiego(nome);

    static Punto P(float x, float y, float z, float yaw = 0) => new Punto { pos = new Vector3(x, y, z), yaw = yaw };

    Punto Ripiego(string nome)
    {
        float cx = larghezza / 2, fondo = profondita;
        var parti = nome.Split('_');
        int n = parti.Length > 1 && int.TryParse(parti[1], out int v) ? v : 1;
        switch (parti[0])
        {
            case "negoziante": return P(cx, 0, fondo - .8f, 180);
            case "banco": return P(cx, .5f, fondo - 1.6f, 180);
            case "cassa": return P(cx + 1.2f, 1, fondo - 1.6f, 180);
            case "cliente": return P(cx - .9f, 0, fondo - 2.6f);
            case "merce": return P(cx - 1.3f + .38f * ((n - 1) % 7), 1, fondo - 1.6f + .3f * ((n - 1) / 7), 180);
            case "altare": return P(cx, 0, fondo - 1.2f, 180);
            case "ambone": return P(cx - 1.6f, 0, fondo - 2.6f, 160);
            case "offerte": return P(1.1f, 1, 2.2f, 90);
            case "candela": return P(larghezza - .5f, 1, fondo - 5f + .22f * n, 270);
            case "confessionale": return P(.6f, 0, fondo / 2, 90);
            case "scomparsi": return P(larghezza - .5f, 1, 3.2f, 270);
            case "predicatore": return P(cx + 1.3f * (n - 1), 0, fondo - 1.2f, 180);
            case "rinfresco": return P(larghezza - .7f, 1, 2.6f, 270);
            case "giradischi": return P(.7f, 1, fondo - 1.5f, 90);
            case "catino": return P(.7f, 1, 4f, 90);
            case "divano": return P(.8f + 1.1f * (n - 1), 0, 1.0f, 0);
            case "pista": return P(cx - 1.4f + 1.4f * ((n - 1) % 3), 0, fondo - 4f + 1.2f * ((n - 1) / 3), 180);
            case "sedia":
            case "panca": // <fila>_<posto>: due posti per lato del corridoio
                int posto = parti.Length > 2 && int.TryParse(parti[2], out int q) ? q : 1;
                return P(posto <= 2 ? cx - 2.4f + .7f * (posto - 1) : cx + 1.7f + .7f * (posto - 3), 0, 4.6f + 1.1f * (n - 1));
            default: return P(cx, 0, fondo / 2);
        }
    }

    /// <summary>Stanza letta dal json, o quella di ripiego con le misure date.</summary>
    public static Interni Leggi(string id, float larghezza, float profondita, float altezza)
    {
        var r = new Interni { larghezza = larghezza, profondita = profondita, altezza = altezza, porta = larghezza / 2 };
        r.comparsa = P(r.porta, 0, 1.1f);
        var testo = Resources.Load<TextAsset>(File);
        if (testo == null) { Debug.Log($"Interni: manca Resources/{File}.json, {id} usa le misure di ripiego."); return r; }
        try
        {
            var stanze = (List<object>)((Dictionary<string, object>)Canolo.Mini.Parse(testo.text))["stanze"];
            var d = (Dictionary<string, object>)stanze.Find(o => (string)((Dictionary<string, object>)o)["chiave"] == id);
            if (d == null) { Debug.Log($"Interni: {id} non è nel json, uso le misure di ripiego."); return r; }
            r.larghezza = N(d, "larghezza", r.larghezza);
            r.profondita = N(d, "profondita", r.profondita);
            r.altezza = N(d, "altezza", r.altezza);
            r.porta = N((Dictionary<string, object>)d["porta"], "x", r.larghezza / 2);
            r.comparsa = Leggi((Dictionary<string, object>)d["spawn"]);
            foreach (Dictionary<string, object> b in (List<object>)d["scatole"])
                r.collisioni.Add(new Bounds(new Vector3(N(b, "cx", 0), N(b, "cy", 0), N(b, "cz", 0)), new Vector3(N(b, "dx", 0), N(b, "dy", 0), N(b, "dz", 0))));
            foreach (Dictionary<string, object> p in (List<object>)d["punti"]) r.punti[(string)p["nome"]] = Leggi(p);
            foreach (Dictionary<string, object> p in (List<object>)d["luci"])
                r.luci.Add((Leggi(p).pos, N(p, "intensita", -1), N(p, "raggio", -1)));
            r.daJson = true;
        }
        catch (System.Exception e) { Debug.LogWarning($"Interni: {id} illeggibile nel json ({e.Message}), uso i ripieghi."); }
        return r;
    }

    static float N(Dictionary<string, object> d, string k, float def) => d.TryGetValue(k, out var v) && v is double n ? (float)n : def;

    static Punto Leggi(Dictionary<string, object> d) => P(N(d, "x", 0), N(d, "y", 0), N(d, "z", 0), N(d, "rot", 0));
}
