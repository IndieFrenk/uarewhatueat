using System.Collections.Generic;
using UnityEngine;

/// <summary>Il prologo: figure, oggetti di scena e arredo che si accumula. Tavola, posti, foto e Anna sono quelli del pranzo di Natale.</summary>
public sealed partial class Prologo
{
    static Vector3 Casa(float x, float y, float z) => Regia.Casa + new Vector3(x, y, z);
    /// <summary>Un punto del pavimento di casa, per chi cammina.</summary>
    static Vector3 InCasa(float x, float z) => new Vector3(Regia.Casa.x + x, WorldAnchors.HomeSpawn.position.y, Regia.Casa.z + z);
    const float Piano = Tavola.Piano;
    static Vector3 PostoIo => Tavola.Davanti(Tavola.Padre);
    static Vector3 PostoAnna => Tavola.Davanti(Tavola.Anna);
    static Vector3 PostoGiulia => Tavola.Davanti(Tavola.Giulia);

    static readonly HashSet<string> mancanti = new HashSet<string>();
    float segno; // il segno in fronte: arriva con gli anni della cucina di Anna, a tutti e tre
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

    /// <summary>Anna (aspetto di VillageFigure). eta 0 giovane, 1 adulta, 2 stanca: colori spenti e scialle grande.</summary>
    VillageFigure Anna(Vector3 pos, float yaw, int eta = 0)
    {
        var f = Regia.Figura(scena, new Villager { Id = "anna", Name = "Anna", Mark = segno }, pos, yaw);
        if (eta == 2)
        {
            Tinta(f.transform, 0x7d6660, "Cardigan", "Manica", "Avambraccio", "Gonna");
            Tinta(f.transform, 0x8b8478, "Scialle");
        }
        return f;
    }

    VillageFigure Giulia(Vector3 pos, float yaw, int anni)
    {
        var f = Regia.Figura(scena, new Villager { Id = "figlia", Name = "Giulia", Mark = segno }, pos, yaw);
        f.transform.localScale = Vector3.one * (anni <= 4 ? .78f : anni <= 6 ? .9f : 1f);
        return f;
    }

    /// <summary>Giulia appena nata: dorme su un fianco, cuffietta e copertina rimboccata.</summary>
    static void Neonata(Transform culla)
    {
        const int pelle = 0xe5ac85, lana = 0xf4ead8, rosa = 0xd98a8f;
        var testa = Pezzo(culla, pelle, 0, .5f, .2f, .12f, .115f, .125f, PrimitiveType.Sphere);
        testa.localRotation = Quaternion.Euler(0, 20, 0);
        Pezzo(culla, lana, 0, .505f, .222f, .132f, .118f, .115f, PrimitiveType.Sphere); // cuffietta
        for (int i = -1; i <= 1; i += 2)
        {
            Pezzo(culla, 0x6b4030, .024f * i, .554f, .168f, .024f, .004f, .005f); // occhi chiusi
            Pezzo(culla, 0xe39a86, .038f * i, .546f, .152f, .026f, .012f, .022f, PrimitiveType.Sphere);
            Pezzo(culla, pelle, .06f * i, .52f, .085f, .036f, .034f, .04f, PrimitiveType.Sphere); // pugnetti
        }
        Pezzo(culla, 0xd99a78, 0, .56f, .152f, .014f, .012f, .016f, PrimitiveType.Sphere);
        Pezzo(culla, 0xb8604f, 0, .551f, .134f, .02f, .005f, .006f);
        Pezzo(culla, rosa, 0, .46f, -.09f, .25f, .13f, .4f, PrimitiveType.Capsule).localScale = new Vector3(.25f, .07f, .4f);
        Pezzo(culla, rosa, 0, .485f, -.1f, .3f, .05f, .34f); // copertina
        Pezzo(culla, lana, 0, .492f, .055f, .305f, .055f, .05f); // risvolto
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
        if (quadro >= 5) { Disegno(Casa(4.3f, 1.55f, 4.95f), 0); }
        if (quadro >= 6) { Disegno(Casa(4.65f, 1.42f, 4.95f), 1); }
        if (quadro >= 7) { Disegno(Casa(4.98f, 1.66f, 4.95f), 2); Disegno(Casa(3.95f, 1.35f, 4.95f), 3); }
        int segni = quadro >= 9 ? 4 : quadro >= 7 ? 3 : quadro >= 5 ? 1 : 0;
        for (int i = 0; i < segni; i++)
            Oggetto("Models/v5/prologo/segno", Casa(2.99f, .82f + .16f * i, .05f), t => Pezzo(t, 0x2b1a10, 0, 0, 0, .11f, .012f, .012f));
    }
}
