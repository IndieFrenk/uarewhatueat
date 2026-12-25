using System.Collections.Generic;
using UnityEngine;

/// <summary>Materiale per i TextMesh che rispetta la profondità: le scritte non traspaiono da persone e muri.</summary>
public static class Testo
{
    static readonly Dictionary<Font, Material> made = new Dictionary<Font, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        made.Clear();
        GameBootstrap.Ready += () =>
        {
            foreach (var t in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Apply(t);
        };
    }

    internal static void Apply(TextMesh t)
    {
        var r = t.GetComponent<MeshRenderer>();
        if (!Application.isPlaying) { r.sharedMaterial = t.font.material; return; } // in cottura resta quello del font: si cambia all'avvio
        if (!made.TryGetValue(t.font, out var m) || !m)
        {
            var shader = Resources.Load<Shader>("CanoloShaders/Testo");
            // copia del materiale del font: la texture dinamica resta la stessa
            made[t.font] = m = shader ? new Material(t.font.material) { shader = shader } : t.font.material;
        }
        r.sharedMaterial = m;
    }
}
