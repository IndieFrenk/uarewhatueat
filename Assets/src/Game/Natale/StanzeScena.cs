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
}
