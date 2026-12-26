using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Il cibo da posare nelle scene (Resources/Models/v5/cibo, generato da cibo_kenney.py col Food Kit di Kenney).
/// Metri veri, origine alla base e centrata, senza collider. pos è in coordinate di mondo.
/// Nomi:
///  piatti: piatto_vuoto, piatto_pane, piatto_maccheroni, piatto_sugo, piatto_stocco, piatto_cicoria, piatto_nacatole, piatto_zeppole
///  cucina e tavola: pentola_sugo, pagnotta, fetta_pane, tazza_latte, bicchiere_vino, bottiglia_vino, frutta, arancia
///  banco: salame, formaggio, fetta_prosciutto, fetta_mortadella, fetta_formaggio
///  prodotti (id di Catalog): pane_forno, uova_paese, mortadella, prosciutto, formaggio_malga, castagne, farina, latte, patatine,
///   brodo_dadi, cracker, zucchero, lievito, merendine, biscotti, cacao, sigarette, sigari, carne_paese, ortaggi, erbe, lasagne, tortellini
///  bosco: fungo_buono, fungo_cattivo, cestino_funghi
///  cassette: cassetta_arance, cassetta_cavoli, cassetta_carote, cassa_bottiglie, cartone_chiuso
///  mobili da bottega (senza collider: aggiungere un Box dove si posano): espositore_frutta, espositore_pane, frigo_bibite
/// </summary>
public static class Cibo
{
    static readonly HashSet<string> mancanti = new HashSet<string>();

    public static Transform Metti(string nome, Transform padre, Vector3 pos, float yaw = 0)
    {
        var prefab = Resources.Load<GameObject>("Models/v5/cibo/" + nome);
        if (!prefab)
        {
            if (mancanti.Add(nome)) Debug.LogWarning($"Cibo: manca il modello {nome}.");
            return null;
        }
        var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0), padre);
        go.name = nome;
        foreach (var c in go.GetComponentsInChildren<Collider>()) // anche nella cottura del mondo, fuori dal Play
            if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
        return go.transform;
    }
}
