using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prova in Play dei percorsi a piedi, con Giulia per mano: porta il giocatore davanti a casa e lo fa camminare
/// fino alla meta. In console: tappe raggiunte, dove si incastra e quanto resta indietro Giulia.
/// </summary>
public sealed class ProveCammino : MonoBehaviour
{
    static readonly Vector2 Casa = new Vector2(12.2f, -1.5f);

    public static readonly Dictionary<string, Vector2[]> Percorsi = new Dictionary<string, Vector2[]>
    {
        { "bottega", new[] { Casa, new Vector2(3.03f, -1.5f) } },
        { "scuola", new[] { Casa, new Vector2(11f, -11f), new Vector2(10f, -55f), new Vector2(11f, -97f), new Vector2(13f, -98f), new Vector2(46f, -98f), new Vector2(67.5f, -111f), new Vector2(66.5f, -129.5f), new Vector2(68.5f, -153.5f), new Vector2(67.5f, -159f), new Vector2(48.5f, -160f), GameFlow.PortoneScuola } },
        { "chiesa", null }, // lungo la rete dei paesani fino al sagrato, poi la porta
        { "bar", new[] { Casa, new Vector2(27, -1.65f), new Vector2(27, -13.1f) } },
        { "excinema", new[] { Casa, new Vector2(-7.1f, -1.65f), new Vector2(-7.1f, 29.6f) } },
    };

    Vector2[] via;
    int tappa;
    float fermo, migliore = float.MaxValue, giuliaLontana;

    public static void Vai(string meta)
    {
        var p = WorldAnchors.Player;
        if (!p || !Percorsi.TryGetValue(meta, out var via)) return;
        if (via == null)
        {
            var punti = new List<Vector2> { Casa };
            foreach (var n in VillageRoutine.Path(Casa.x, Casa.y, "sagrato")) punti.Add(new Vector2(n[0], n[1]));
            punti.Add(new Vector2(110.35f, -31.1f));
            via = punti.ToArray();
        }
        UIKit.CloseMenu();
        foreach (var vecchio in FindObjectsByType<ProveCammino>(FindObjectsSortMode.None)) Destroy(vecchio);
        var da = new GameObject("Partenza").transform;
        da.position = new Vector3(via[0].x, Canolo.GroundAt(via[0].x, via[0].y) + .2f, via[0].y);
        Door.Place(da);
        Destroy(da.gameObject);
        PerMano.Prendi();
        var prova = p.gameObject.AddComponent<ProveCammino>();
        prova.via = via;
        prova.tappa = 1;
    }

    /// <summary>Cammina da dove si è, tappa dopo tappa, senza spostare nessuno.</summary>
    public static void Percorri(params Vector2[] via)
    {
        var p = WorldAnchors.Player;
        foreach (var vecchio in FindObjectsByType<ProveCammino>(FindObjectsSortMode.None)) Destroy(vecchio);
        var prova = p.gameObject.AddComponent<ProveCammino>();
        prova.via = via;
    }

    void Update()
    {
        if (UIKit.MenuOpen || Regia.InScena || Door.Occupata) return;
        var verso = new Vector3(via[tappa].x - transform.position.x, 0, via[tappa].y - transform.position.z);
        float dist = verso.magnitude;
        var figlia = FindAnyObjectByType<Daughter>();
        if (figlia) giuliaLontana = Mathf.Max(giuliaLontana, Vector3.Distance(figlia.transform.position, transform.position));
        if (dist < 1)
        {
            Debug.Log($"ProveCammino: tappa {tappa} raggiunta in {transform.position}, Giulia al massimo a {giuliaLontana:F1} m");
            migliore = float.MaxValue; fermo = 0;
            if (++tappa >= via.Length) Destroy(this);
            return;
        }
        if (dist < migliore - .2f) { migliore = dist; fermo = 0; }
        else if ((fermo += Time.deltaTime) > 5)
        {
            Debug.LogWarning($"ProveCammino: fermo in {transform.position} andando a {via[tappa]}");
            Destroy(this);
            return;
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(verso), 180 * Time.deltaTime);
        GetComponent<CharacterController>().Move(verso / dist * 1.5f * Time.deltaTime);
    }

#if UNITY_EDITOR
    const string M = "Prove Natale/Cammina/";
    [UnityEditor.MenuItem(M + "Casa - bottega")] static void A() { if (Application.isPlaying) Vai("bottega"); }
    [UnityEditor.MenuItem(M + "Casa - scuola")] static void B() { if (Application.isPlaying) Vai("scuola"); }
    [UnityEditor.MenuItem(M + "Casa - chiesa")] static void C() { if (Application.isPlaying) Vai("chiesa"); }
    [UnityEditor.MenuItem(M + "Casa - bar")] static void D() { if (Application.isPlaying) Vai("bar"); }
    [UnityEditor.MenuItem(M + "Casa - ex cinema")] static void E() { if (Application.isPlaying) Vai("excinema"); }
#endif
}
