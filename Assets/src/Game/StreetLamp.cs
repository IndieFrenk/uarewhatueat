using UnityEngine;

/// <summary>
/// Lampione di Viale Europa: la luce (spot verso il basso) si accende dalla sera, come le finestre (EmissionController); uno dei lampioni sfarfalla, un tocco di inquietudine.
/// </summary>
public class StreetLamp : MonoBehaviour
{
    [SerializeField] Light lamp;
    public bool flicker;
    float baseIntensity;
    float seed;

    // GameBootstrap gira prima (DefaultExecutionOrder), quindi GameState.Current c'è già
    void Start()
    {
        if (lamp == null) lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        seed = Random.value * 100f;
        GameState.Current.PhaseChanged += OnPhaseChanged;
        OnPhaseChanged(GameState.Current.Phase);
    }

    void OnPhaseChanged(GamePhase phase) => lamp.enabled = phase == GamePhase.Evening || phase == GamePhase.Bar || phase == GamePhase.Night;

    void Update()
    {
        if (!flicker || !lamp.enabled) return;
        // quasi sempre accesa; ogni tanto si spegne di colpo e torna con un guizzo
        float n = Mathf.PerlinNoise(Time.time * 3f, seed);
        lamp.intensity = n < .15f ? 0f : baseIntensity * (n < .25f ? .5f : 1f);
    }

    void OnDestroy()
    {
        if (GameState.Current != null) GameState.Current.PhaseChanged -= OnPhaseChanged;
    }
}
