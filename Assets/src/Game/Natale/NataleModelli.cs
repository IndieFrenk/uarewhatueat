using UnityEngine;

/// <summary>
/// Unico punto con i nomi dei modelli del Natale, e i posti a tavola.
/// Se un modello o un posto manca: ripiego semplice e una riga di log.
/// </summary>
public static class NataleModelli
{
    const string Cartella = "Models/v5/natale/";
    public const string FotoAnna = "tavola/foto_anna", Quaderno = "tavola/quaderno_chiuso", SediaScialle = "tavola/sedia_scialle",
        Sedia = "tavola/sedia_spaiata_", Asse = "tavola/asse_lunga", Albero = "albero", Presepe = "presepe_casa", PresepeChiesa = "presepe_chiesa", Luminaria = "luminaria_10",
        Manifesto = "manifesto_novena", Panettone = "tavola/panettone_scatola", PiattoVuoto = "tavola/piatto_vuoto";
    public const string Macello = "macello";


    static readonly string[] ricette = { "pane", "maccheroni", "stocco", "cicoria", "nacatole" };

    /// <summary>Il modello del piatto di una ricetta: tavola/piatto_&lt;id&gt;, l'id si riconosce dal nome (o dal posto in elenco).</summary>
    public static string Piatto(string nome, int i)
    {
        string n = (nome ?? "").ToLowerInvariant();
        return "tavola/piatto_" + (System.Array.Find(ricette, id => n.Contains(id.Substring(0, id.Length - 1))) ?? ricette[i % ricette.Length]);
    }

    // ponytail: natale.json dà i posti rispetto a una tavola sua, diversa da quella inquadrata dalle scene: valgono i posti del codice.
    public static Vector3 Posto(string nome, Vector3 ripiego) => Regia.Casa + ripiego;

    /// <summary>Il modello, se c'è (con origine alla base).</summary>
    public static GameObject Prova(string nome, Transform padre, Vector3 pos, float yaw = 0)
    {
        // il cibo di v5/cibo vince: i piatti, e i nomi senza cartella (funghi, cestino)
        var prefab = (nome.StartsWith("tavola/piatto_") || !nome.Contains("/") ? Resources.Load<GameObject>("Models/v5/cibo/" + System.IO.Path.GetFileName(nome)) : null)
            ?? Resources.Load<GameObject>(Cartella + nome);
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
