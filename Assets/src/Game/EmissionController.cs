using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controlla l'emissione delle finestre accese: spente di giorno, accese di sera.
/// </summary>
public class EmissionController : MonoBehaviour
{
    // serializzati: col mondo cotto nella scena arrivano già pronti
    [SerializeField] Material[] materials;
    [SerializeField] Color[] colors;
    bool[] initialKeywords;
    Color[] initialColors;

    public void Initialize(List<(Material, Color)> mats)
    {
        materials = new Material[mats.Count];
        colors = new Color[mats.Count];
        for (int i = 0; i < mats.Count; i++) (materials[i], colors[i]) = mats[i];
    }

    // GameBootstrap gira prima (DefaultExecutionOrder), quindi GameState.Current c'è già
    void Start()
    {
        // URP può rimuovere la keyword quando il mondo viene salvato con emissione nera.
        // Conserva lo stato dei sotto-asset per ripristinarlo all'uscita dal Play.
        initialKeywords = new bool[materials.Length];
        initialColors = new Color[materials.Length];
        for (int i = 0; i < materials.Length; i++)
        {
            if (!materials[i]) continue;
            initialKeywords[i] = materials[i].IsKeywordEnabled("_EMISSION");
            initialColors[i] = materials[i].GetColor("_EmissionColor");
            materials[i].EnableKeyword("_EMISSION");
        }
        GameState.Current.PhaseChanged += OnPhaseChanged;
        // Applica lo stato iniziale
        OnPhaseChanged(GameState.Current.Phase);
    }

    private void OnPhaseChanged(GamePhase phase)
    {
        bool isEvening = phase == GamePhase.Evening || phase == GamePhase.Bar || phase == GamePhase.Night;
        for (int i = 0; i < materials.Length; i++)
            if (materials[i] != null) materials[i].SetColor("_EmissionColor", isEvening ? colors[i] : Color.black);
    }

    private void OnDestroy()
    {
        if (initialColors != null)
            for (int i = 0; i < materials.Length; i++)
            {
                if (!materials[i]) continue;
                materials[i].SetColor("_EmissionColor", initialColors[i]);
                if (!initialKeywords[i]) materials[i].DisableKeyword("_EMISSION");
            }
        if (GameState.Current != null)
        {
            GameState.Current.PhaseChanged -= OnPhaseChanged;
        }
    }
}
