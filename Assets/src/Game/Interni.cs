using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unico punto che legge Resources/Models/v5/interni/interni.json (generato con i modelli). Coordinate di stanza:
/// origine nell'angolo sud-ovest, y = 0 pavimento, x est, z nord. Campi accettati:
///   { "chiesa": { "larghezza", "profondita", "altezza", "porta": x | {"x"}, "comparsa": {"x","z","yaw"} | [x,z,yaw],
///       "collisioni": [ {"x","y","z","w","h","d"} (centro e misure) | {"min":[x,y,z],"max":[x,y,z]} | [x0,y0,z0,x1,y1,z1] ],
///       "punti": { "nome": {"x","y","z","yaw"} | [x,y,z,yaw] } | [ {"nome", ...} ],
///       "luci": [ {"x","y","z","intensita","raggio"} ] } }
/// (le stanze possono stare anche sotto "stanze"). Se manca qualcosa valgono i ripieghi qui sotto.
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
            var radice = (Dictionary<string, object>)Canolo.Mini.Parse(testo.text);
            if (radice.TryGetValue("stanze", out var s)) radice = (Dictionary<string, object>)s;
            if (!radice.TryGetValue(id, out var o) && !radice.TryGetValue(id + "_interno", out o))
            {
                Debug.Log($"Interni: {id} non è nel json, uso le misure di ripiego.");
                return r;
            }
            var d = (Dictionary<string, object>)o;
            r.larghezza = N(d, "larghezza", r.larghezza);
            r.profondita = N(d, "profondita", r.profondita);
            r.altezza = N(d, "altezza", r.altezza);
            r.porta = r.larghezza / 2;
            if (d.TryGetValue("porta", out var porta)) r.porta = porta is Dictionary<string, object> pd ? N(pd, "x", r.porta) : (float)(double)porta;
            r.comparsa = P(r.porta, 0, 1.1f);
            if (d.TryGetValue("comparsa", out var c)) r.comparsa = c is List<object> l
                ? P((float)(double)l[0], 0, (float)(double)l[1], l.Count > 2 ? (float)(double)l[2] : 0)
                : Leggi((Dictionary<string, object>)c);
            if (d.TryGetValue("collisioni", out var col))
                foreach (var b in (List<object>)col) r.collisioni.Add(Scatola(b));
            if (d.TryGetValue("punti", out var pt))
            {
                if (pt is List<object> lista)
                    foreach (Dictionary<string, object> p in lista) r.punti[(string)p["nome"]] = Leggi(p);
                else
                    foreach (var kv in (Dictionary<string, object>)pt)
                        r.punti[kv.Key] = kv.Value is List<object> a
                            ? P((float)(double)a[0], (float)(double)a[1], (float)(double)a[2], a.Count > 3 ? (float)(double)a[3] : 0)
                            : Leggi((Dictionary<string, object>)kv.Value);
            }
            if (d.TryGetValue("luci", out var luci))
                foreach (Dictionary<string, object> p in (List<object>)luci)
                    r.luci.Add((Leggi(p).pos, N(p, "intensita", -1), N(p, "raggio", -1)));
            r.daJson = true;
        }
        catch (System.Exception e) { Debug.LogWarning($"Interni: {id} illeggibile nel json ({e.Message}), uso i ripieghi."); }
        return r;
    }

    static float N(Dictionary<string, object> d, string k, float def) => d.TryGetValue(k, out var v) && v is double n ? (float)n : def;

    static Punto Leggi(Dictionary<string, object> d) => P(N(d, "x", 0), N(d, "y", 0), N(d, "z", 0), N(d, "yaw", N(d, "orientamento", 0)));

    static Bounds Scatola(object o)
    {
        var b = new Bounds();
        if (o is Dictionary<string, object> d)
        {
            if (d.TryGetValue("min", out var mn)) b.SetMinMax(V((List<object>)mn, 0), V((List<object>)d["max"], 0));
            else b = new Bounds(new Vector3(N(d, "x", 0), N(d, "y", 0), N(d, "z", 0)), new Vector3(N(d, "w", 0), N(d, "h", 0), N(d, "d", 0)));
        }
        else b.SetMinMax(V((List<object>)o, 0), V((List<object>)o, 3));
        return b;
    }

    static Vector3 V(List<object> l, int i) => new Vector3((float)(double)l[i], (float)(double)l[i + 1], (float)(double)l[i + 2]);
}
