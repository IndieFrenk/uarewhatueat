using UnityEngine;

/// <summary>I vetri di casa seguono il cielo: chiari di giorno, neri di notte. Casa sta lontano dal paese, dalla finestra non si vedrebbe niente.</summary>
public sealed class FinestreCasa : MonoBehaviour
{
    Material vetro;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        var casa = GameObject.Find("Mondo/Casa/casa_interno");
        if (casa) casa.AddComponent<FinestreCasa>();
    };

    void Start()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            int i = System.Array.FindIndex(r.sharedMaterials, m => m && m.name.StartsWith("vetro_26343b"));
            if (i < 0) continue;
            vetro = r.materials[i];
            vetro.EnableKeyword("_EMISSION");
            return;
        }
        enabled = false;
    }

    void Update()
    {
        var c = GlobalConfig.Instance;
        vetro.SetColor("_EmissionColor", new Color(.5f, .57f, .64f) * Giorno(c.currentHour + c.currentMinute / 60f));
    }

    /// <summary>Dicembre in Calabria: albeggia dalle 6 e mezza, alle 17 e un quarto è buio.</summary>
    static float Giorno(float ora) => Mathf.SmoothStep(0, 1, ora - 6.5f) * Mathf.SmoothStep(0, 1, 17.25f - ora);
}
