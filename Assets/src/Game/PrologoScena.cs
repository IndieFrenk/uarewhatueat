using System.Collections.Generic;
using UnityEngine;

/// <summary>Il prologo: figure, oggetti di scena e arredo che si accumula. Tavola, posti, foto e Anna sono quelli del pranzo di Natale.</summary>
public sealed partial class Prologo
{
    static Vector3 Casa(float x, float y, float z) => Regia.Casa + new Vector3(x, y, z);
    const float Piano = Tavola.Piano;
    static Vector3 PostoIo => Tavola.Davanti(Tavola.Padre);
    static Vector3 PostoAnna => Tavola.Davanti(Tavola.Anna);
    static Vector3 PostoGiulia => Tavola.Davanti(Tavola.Giulia);

    static readonly HashSet<string> mancanti = new HashSet<string>();
    Transform scena; // tutto ciò che il quadro crea: si distrugge al cambio

    /// <summary>Modello da Resources, altrimenti il ripiego (con un avviso, una volta sola).</summary>
    Transform Oggetto(string modello, Vector3 pos, System.Action<Transform> ripiego, float yaw = 0)
    {
        var t = new GameObject(modello.Substring(modello.LastIndexOf('/') + 1)).transform;
        t.SetParent(scena, false);
        t.position = pos;
        var prefab = Resources.Load<GameObject>(modello);
        if (prefab)
        {
            var g = Instantiate(prefab, t, false);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
        }
        else
        {
            if (mancanti.Add(modello)) Debug.Log("Prologo: manca " + modello + ", uso il ripiego.");
            ripiego(t);
        }
        t.rotation = Quaternion.Euler(0, yaw, 0);
        return t;
    }

    static Transform Pezzo(Transform p, int rgb, float x, float y, float z, float w, float h, float d, PrimitiveType tipo = PrimitiveType.Cube, bool acceso = false)
    {
        var g = GameObject.CreatePrimitive(tipo);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(x, y, z);
        g.transform.localScale = new Vector3(w, tipo == PrimitiveType.Cylinder ? h * .5f : h, d);
        g.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(BottegaUI.C(rgb), acceso);
        return g.transform;
    }

    // ---------------- persone ----------------

    static void Tinta(Transform radice, int rgb, params string[] nomi)
    {
        var m = WorldBuilder.Mat(BottegaUI.C(rgb));
        foreach (var r in radice.GetComponentsInChildren<MeshRenderer>(true))
            if (System.Array.IndexOf(nomi, r.name) >= 0) r.sharedMaterial = m;
    }

    static Transform Cerca(Transform t, string nome)
    {
        if (t.name == nome) return t;
        foreach (Transform figlio in t)
        {
            var trovato = Cerca(figlio, nome);
            if (trovato) return trovato;
        }
        return null;
    }

    /// <summary>Anna (aspetto di VillageFigure). eta 0 giovane, 1 adulta, 2 stanca: colori spenti e scialle grande.</summary>
    VillageFigure Anna(Vector3 pos, float yaw, int eta = 0)
    {
        var f = Regia.Figura(scena, Foto.Anna, pos, yaw);
        if (eta == 2)
        {
            Tinta(f.transform, 0x7d6660, "Cardigan", "Manica", "Avambraccio", "Gonna");
            Tinta(f.transform, 0x8b8478, "Scialle");
            var s = Cerca(f.transform, "Scialle");
            if (s) s.localScale = new Vector3(.56f, .27f, .34f);
        }
        return f;
    }

    VillageFigure Giulia(Vector3 pos, float yaw, int anni)
    {
        var f = Regia.Figura(scena, GameState.Current.Daughter, pos, yaw);
        f.transform.localScale = Vector3.one * (anni <= 4 ? .78f : anni <= 6 ? .9f : 1f);
        return f;
    }

    // ---------------- tavola ----------------

    /// <summary>Il coperto della tavola di Natale, con quello che c'è dentro; cibo 0 = vuoto.</summary>
    Transform Piatto(Vector3 pos, int cibo = 0, float quanto = 1)
    {
        var t = new GameObject("Coperto").transform;
        t.SetParent(scena, false);
        Tavola.Coperto(t, pos);
        if (cibo != 0) Pezzo(t, cibo, 0, 0, 0, .13f * quanto, .045f, .13f, PrimitiveType.Sphere).position = pos + Vector3.up * .035f;
        return t;
    }

    Transform Quaderno(Vector3 pos) => Oggetto("Models/v5/prologo/quaderno", pos, t =>
    {
        Pezzo(t, 0xff7a1e, 0, .012f, 0, .21f, .024f, .27f).GetComponent<Renderer>().sharedMaterial = caldo;
        Pezzo(t, 0xf4e8c8, -.047f, .026f, 0, .088f, .004f, .24f);
        Pezzo(t, 0xf4e8c8, .047f, .026f, 0, .088f, .004f, .24f);
        for (int i = 0; i < 7; i++) Pezzo(t, 0x4a3a2a, i < 4 ? -.047f : .047f, .029f, .08f - (i % 4) * .045f, .065f, .002f, .006f);
        var l = WorldBuilder.Lamp(t, pos + Vector3.up * .25f, new Color(1, .6f, .25f), .5f, 1.1f);
        l.name = "Calore del quaderno";
    });

    void Ritratto(Villager chi, Vector3 pos, float yaw = 180) => Foto.Cornice(scena, "Models/v5/prologo/foto", chi, pos, yaw);

    Transform Disegno(Vector3 pos, int i) => Oggetto("Models/v5/prologo/disegno", pos, t =>
    {
        Pezzo(t, 0xf5f0e2, 0, 0, 0, .26f, .2f, .006f);
        Pezzo(t, 0xf2b52a, .07f, .05f, -.005f, .05f, .05f, .003f, PrimitiveType.Sphere);
        Pezzo(t, i % 2 == 0 ? 0xc0392b : 0x2f6fb0, -.04f, -.02f, -.005f, .08f, .07f, .003f);
        Pezzo(t, 0x4f8a3a, 0, -.075f, -.005f, .22f, .018f, .003f);
        for (int k = 0; k < 3; k++) Pezzo(t, 0x3a2a22, .02f + k * .035f, -.045f + (k % 2) * .012f, -.005f, .008f, .05f, .003f);
    });

    /// <summary>Gli oggetti che il tempo lascia in cucina: foto, disegni, segni dell'altezza sullo stipite.</summary>
    void Arredo(int quadro)
    {
        if (quadro >= 3) Ritratto(Foto.Anna, Casa(.75f, 1.0f, .25f));
        if (quadro >= 5) { Ritratto(GameState.Current.Daughter, Casa(1.05f, 1.0f, .25f)); Disegno(Casa(4.3f, 1.55f, 4.95f), 0); }
        if (quadro >= 6) { Disegno(Casa(4.65f, 1.42f, 4.95f), 1); Ritratto(GameState.Current.Protagonist, Casa(1.35f, 1.0f, .25f)); }
        if (quadro >= 7) { Disegno(Casa(4.98f, 1.66f, 4.95f), 2); Disegno(Casa(3.95f, 1.35f, 4.95f), 3); }
        int segni = quadro >= 9 ? 4 : quadro >= 7 ? 3 : quadro >= 5 ? 1 : 0;
        for (int i = 0; i < segni; i++)
            Oggetto("Models/v5/prologo/segno", Casa(2.99f, .82f + .16f * i, .05f), t => Pezzo(t, 0x2b1a10, 0, 0, 0, .11f, .012f, .012f));
    }
}
