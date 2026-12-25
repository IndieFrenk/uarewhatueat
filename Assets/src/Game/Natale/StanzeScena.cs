using UnityEngine;

/// <summary>Le stanze delle botteghe (chiesa, ex cinema) viste dalle scene del Natale.</summary>
public sealed partial class BottegheScena
{
    internal static bool DaScena(string id, out Vector3 origine, out Interni dati, out Transform comparsa, out Transform vivi, out Transform uscita)
    {
        var io = FindAnyObjectByType<BottegheScena>();
        var s = io ? io.stanze.Find(x => x.id == id) : null;
        origine = s?.origine ?? Vector3.zero; dati = s?.dati; comparsa = s?.comparsa; vivi = s?.vivi; uscita = s?.uscita;
        return s != null;
    }

    /// <summary>Rifà subito la gente nelle stanze.</summary>
    internal static void Aggiorna()
    {
        var io = FindAnyObjectByType<BottegheScena>();
        if (io) io.prossimo = 0;
    }

    /// <summary>Una persona che adesso sta in quella stanza, o null.</summary>
    internal static VillageFigure InStanza(string id, string chi)
    {
        if (!DaScena(id, out _, out _, out _, out var vivi, out _)) return null;
        foreach (Transform t in vivi) if (t.gameObject.activeSelf && t.name == "Paesano_" + chi) return t.GetComponent<VillageFigure>();
        return null;
    }
}
