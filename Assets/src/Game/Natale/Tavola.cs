using UnityEngine;

/// <summary>La tavola di Natale: per due, col posto di Anna apparecchiato, la sua foto e lo scialle sulla sedia.</summary>
public static class Tavola
{
    public const float Piano = .84f;
    public static Vector3 Centro => Regia.Casa + new Vector3(4.5f, 0, 3.2f);
    public static Vector3 Padre => NataleModelli.Posto("padre", new Vector3(3.3f, 0, 3.2f));
    public static Vector3 Giulia => NataleModelli.Posto("giulia", new Vector3(4.5f, 0, 3.95f));
    public static Vector3 Anna => NataleModelli.Posto("anna", new Vector3(4.5f, 0, 2.45f));
    /// <summary>Il piatto di chi siede in quel posto, verso il centro.</summary>
    public static Vector3 Davanti(Vector3 posto) { var p = Vector3.Lerp(posto, Centro, .55f); p.y = Piano; return p; }

    public static void Apparecchia(Transform root)
    {
        NataleModelli.Cosa(root, Centro + Vector3.up * .81f, new Vector3(1.8f, .04f, 1.05f), new Color(.93f, .9f, .85f));
        foreach (var posto in new[] { Padre, Giulia, Anna }) Coperto(root, Davanti(posto));
        var scialle = NataleModelli.Metti(NataleModelli.SediaScialle, root, Anna, new Vector3(.42f, .95f, .06f), new Color(.5f, .25f, .3f));
        var vuota = Sedia.Vicina(Anna);
        if (vuota) vuota.Sostituta = scialle; // al posto di Anna c'è la sua, non due sedie una nell'altra
        Foto.Cornice(root, NataleModelli.FotoAnna, Foto.Anna, NataleModelli.Posto("foto_anna", new Vector3(4.74f, Piano, 2.76f)), 110); // girata verso di te
    }

    public static void Coperto(Transform root, Vector3 dove)
    {
        if (!NataleModelli.Prova(NataleModelli.PiattoVuoto, root, dove))
            NataleModelli.Cosa(root, dove + Vector3.up * .008f, new Vector3(.24f, .008f, .24f), Color.white, false, PrimitiveType.Cylinder);
    }

    static readonly Vector2[] piatti = { new Vector2(4.17f, 3.47f), new Vector2(4.17f, 2.93f), new Vector2(4.86f, 3.47f), new Vector2(4.9f, 3.03f), new Vector2(5.15f, 3.27f) };
    /// <summary>La ricetta numero i (0..4) al centro della tavola, ai lati del vaso di fiori (4,5; 3,2) e tra un coperto e l'altro.</summary>
    public static Vector3 Ricetta(Transform root, int i, PiattoTavola p, Portata tipo)
    {
        var dove = NataleModelli.Posto("piatto_" + (i + 1), new Vector3(piatti[i % 5].x, Piano, piatti[i % 5].y));
        if (!p.Presente) return dove;
        string modello = NataleModelli.Piatto(p.Nome, i);
        // il pranzo comprato: vaschette, buste e scatole al posto dei piatti di Anna
        if (tipo == Portata.Confezionata) modello = "tavola/" + new[] { "lasagne_vaschetta", "tortellini_busta", "panettone_scatola", "merendine", "cioccolatini" }[i % 5];
        if (NataleModelli.Prova(modello, root, dove)) return dove;
        Coperto(root, dove);
        if (tipo == Portata.Confezionata)
            NataleModelli.Cosa(root, dove + Vector3.up * .045f, new Vector3(.15f, .06f, .11f), Color.HSVToRGB(i * .23f % 1, .8f, .9f), true);
        else
            NataleModelli.Cosa(root, dove + Vector3.up * .035f, new Vector3(.14f, .05f, .14f), Color.HSVToRGB(.03f + i % 5 * .025f, .65f, .55f), false, PrimitiveType.Sphere);
        return dove;
    }
}
