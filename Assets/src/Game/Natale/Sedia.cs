using System.Collections.Generic;
using UnityEngine;

/// <summary>Una sedia di casa: si scosta dal tavolo per sedersi e poi torna al suo posto. Il fronte (+z) guarda il tavolo.</summary>
public sealed class Sedia : MonoBehaviour
{
    public const string Nome = "Sedia di casa mobile"; // così la chiama WorldBuilder
    const float Scostamento = .35f, Secondi = .6f;

    static readonly List<Sedia> tutte = new List<Sedia>();

    /// <summary>Finché c'è ed è accesa, questa sedia sparisce (lo scialle di Anna, l'asse che allunga il tavolo).</summary>
    public GameObject Sostituta;

    Vector3 posto;
    float quanto;
    bool fuori, nascosta;

    /// <summary>Dove arriva quando è scostata.</summary>
    public Vector3 Scostata => posto - transform.forward * Scostamento;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        var casa = GameObject.Find("Mondo/Casa");
        if (casa) foreach (Transform t in casa.transform) if (t.name == Nome) t.gameObject.AddComponent<Sedia>();
    };

    void Awake() { posto = transform.position; tutte.Add(this); }
    void OnDestroy() => tutte.Remove(this);

    /// <summary>La sedia il cui posto a tavola è entro 'entro' metri (in pianta) da pos, o null.</summary>
    public static Sedia Vicina(Vector3 pos, float entro = .5f) => tutte.Find(s => InPianta(s.posto, pos) < entro);

    public void Scosta() => fuori = true;
    public void Rimetti() => fuori = false;

    static float InPianta(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    void Update()
    {
        bool via = Sostituta && Sostituta.activeInHierarchy;
        if (via != nascosta)
        {
            nascosta = via;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !via;
            GetComponent<Collider>().enabled = !via;
        }

        float meta = fuori ? 1 : 0;
        if (quanto == meta) return;
        float poi = Mathf.MoveTowards(quanto, meta, Time.deltaTime / Secondi);
        var nuovo = Vector3.Lerp(posto, Scostata, Mathf.SmoothStep(0, 1, poi));
        // mai addosso al giocatore in piedi: aspetta che si sposti
        var p = WorldAnchors.Player;
        var corpo = p ? p.GetComponent<CharacterController>() : null;
        if (corpo && corpo.enabled && InPianta(nuovo, p.position) < corpo.radius + .22f && InPianta(nuovo, p.position) < InPianta(transform.position, p.position)) return;
        quanto = poi;
        transform.position = nuovo;
    }
}
