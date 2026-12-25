using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unico punto con i nomi dei modelli del Natale e con la lettura di natale.json (posti a tavola, in coordinate della stanza di casa).
/// Se un modello o un posto manca: ripiego semplice e una riga di log.
/// </summary>
public static class NataleModelli
{
    const string Cartella = "Models/v5/natale/";
    public const string FotoGiulia = "foto_giulia", FotoAnna = "foto_anna", Quaderno = "quaderno_cucina", SediaScialle = "sedia_scialle",
        Sedia = "sedia_spaiata_", Asse = "asse_tovaglia", Albero = "albero", Presepe = "presepe", Luminaria = "luminaria",
        Manifesto = "manifesto", Panettone = "panettone", Impronta = "impronta", PiattoVuoto = "tavola/piatto_vuoto";
    public const string Macello = "macello";


    static readonly string[] ricette = { "pane", "maccheroni", "stocco", "cicoria", "nacatole" };

    /// <summary>Il modello del piatto di una ricetta: tavola/piatto_&lt;id&gt;, l'id si riconosce dal nome (o dal posto in elenco).</summary>
    public static string Piatto(string nome, int i)
    {
        string n = (nome ?? "").ToLowerInvariant();
        return "tavola/piatto_" + (System.Array.Find(ricette, id => n.Contains(id.Substring(0, id.Length - 1))) ?? ricette[i % ricette.Length]);
    }

    /// <summary>Il posto col nome dato ("padre", "giulia", "anna", "foto_anna", "piatto_1", "sedia_extra_1"...), o il ripiego.</summary>
    public static Vector3 Posto(string nome, Vector3 ripiego)
    {
        var testo = Resources.Load<TextAsset>(Cartella + "natale");
        if (testo)
        {
            try { if (Cerca(Canolo.Mini.Parse(testo.text), nome) is Dictionary<string, object> d) return Regia.Casa + new Vector3(N(d, "x"), N(d, "y"), N(d, "z")); }
            catch (System.Exception e) { Debug.LogWarning("Natale: natale.json illeggibile: " + e.Message); }
        }
        return Regia.Casa + ripiego;
    }

    static float N(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) && v is double n ? (float)n : 0;

    // accetta sia {"nome":"anna","x":..} in un elenco, sia "anna":{"x":..}
    static object Cerca(object o, string nome)
    {
        if (o is Dictionary<string, object> d)
        {
            if (d.TryGetValue("nome", out var n) && n as string == nome && d.ContainsKey("x")) return d;
            if (d.TryGetValue(nome, out var diretto) && diretto is Dictionary<string, object>) return diretto;
            foreach (var v in d.Values) if (Cerca(v, nome) is object r) return r;
        }
        else if (o is List<object> l)
            foreach (var v in l) if (Cerca(v, nome) is object r) return r;
        return null;
    }

    /// <summary>Il modello, se c'è (con origine alla base).</summary>
    public static GameObject Prova(string nome, Transform padre, Vector3 pos, float yaw = 0)
    {
        var prefab = Resources.Load<GameObject>(Cartella + nome);
        if (!prefab) return null;
        var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0), padre);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
        return go;
    }

    public static GameObject Metti(string nome, Transform padre, Vector3 pos, Vector3 ripiego, Color colore, float yaw = 0)
    {
        var go = Prova(nome, padre, pos, yaw);
        if (go) return go;
        Debug.Log($"Natale: manca il modello {nome}, uso un ripiego.");
        go = Cosa(padre, pos + Vector3.up * ripiego.y * .5f, ripiego, colore);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return go;
    }

    /// <summary>Primitiva senza collider.</summary>
    public static GameObject Cosa(Transform padre, Vector3 centro, Vector3 size, Color c, bool luce = false, PrimitiveType tipo = PrimitiveType.Cube)
    {
        var go = WorldBuilder.Box("Cosa", padre, centro, size, c, luce, tipo);
        var col = go.GetComponent<Collider>(); if (col) Object.Destroy(col);
        return go;
    }
}
