using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prova in Play: fa camminare il CharacterController del giocatore lungo le vie (Resources/passeggiata.json, scritto da
/// verifica_percorsi.py) e riporta in console dove si blocca. Menu uarewhatueat/Passeggiata di prova, o Passeggiata.Avvia().
/// </summary>
public sealed class Passeggiata : MonoBehaviour
{
    [Serializable] class Tratto { public string nome; public Vector2[] punti; }
    [Serializable] class Giro { public Tratto[] tratti; }

    const float Velocita = 2.4f;   // la corsa del giocatore

#if UNITY_EDITOR
    [UnityEditor.MenuItem("uarewhatueat/Passeggiata di prova (in Play)")]
#endif
    public static void Avvia()
    {
        if (!Application.isPlaying || !WorldAnchors.Player) { Debug.LogError("Passeggiata: serve il Play."); return; }
        new GameObject("Passeggiata").AddComponent<Passeggiata>();
    }

    IEnumerator Start()
    {
        var testo = Resources.Load<TextAsset>("passeggiata");
        if (!testo) { Debug.LogError("Passeggiata: manca Resources/passeggiata.json"); yield break; }
        var player = WorldAnchors.Player;
        var cc = player.GetComponent<CharacterController>();
        var comandi = player.GetComponent<FPSController>();
        if (comandi) comandi.enabled = false;
        var partenza = player.position;
        var blocchi = new List<string>();

        void Sposta(Vector2 p)
        {
            cc.enabled = false;
            player.position = new Vector3(p.x, Canolo.GroundAt(p.x, p.y) + .4f, p.y);
            Physics.SyncTransforms();
            // su selciati rialzati si parte da sopra
            if (Physics.Raycast(player.position + Vector3.up * 3, Vector3.down, out var h, 6, ~(1 << 2)) && h.point.y > player.position.y - .4f)
                player.position = h.point + Vector3.up * .1f;
            cc.enabled = true;
        }

        foreach (var tratto in JsonUtility.FromJson<Giro>(testo.text).tratti)
        {
            Sposta(tratto.punti[0]);
            yield return null;
            for (int i = 1; i < tratto.punti.Length; i++)
            {
                var meta = tratto.punti[i];
                float migliore = float.MaxValue, fermo = 0;
                while (true)
                {
                    var d = new Vector3(meta.x - player.position.x, 0, meta.y - player.position.z);
                    float resta = d.magnitude;
                    if (resta < .5f) break;
                    if (resta < migliore - .2f) { migliore = resta; fermo = 0; }
                    fermo += Time.deltaTime;
                    var verso = d / resta;
                    if (fermo > 1.5f) verso = Quaternion.Euler(0, fermo > 3 ? -75 : 75, 0) * verso;   // prova ad aggirare
                    if (fermo > 4.5f)
                    {
                        blocchi.Add($"{tratto.nome}: fermo a ({player.position.x:F1}, {player.position.y:F1}, {player.position.z:F1}) verso ({meta.x:F1}, {meta.y:F1})");
                        Debug.LogWarning("Passeggiata, " + blocchi[blocchi.Count - 1]);
                        Sposta(meta);
                        break;
                    }
                    cc.SimpleMove(verso * Velocita);
                    yield return null;
                }
            }
            Debug.Log("Passeggiata: fatto " + tratto.nome);
        }

        cc.enabled = false; player.position = partenza; cc.enabled = true;
        if (comandi) comandi.enabled = true;
        Debug.Log($"Passeggiata finita: {blocchi.Count} blocchi.\n" + string.Join("\n", blocchi));
        Destroy(gameObject);
    }
}
