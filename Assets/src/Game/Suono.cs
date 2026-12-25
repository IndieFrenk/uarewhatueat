using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public enum Canale { Principale, Musica, Effetti, Ambiente, Voci, Interfaccia }

/// <summary>
/// Il punto unico dell'audio. I suoni stanno in Resources/Audio/&lt;cartella&gt;/&lt;id&gt;_1..n.wav; il mixer in Resources/Audio/Mixer.
/// I volumi (0..1) sono scelte del giocatore e restano tra una partita e l'altra.
/// AudioListener.volume resta alle scene (dissolvenze): qui non si tocca.
/// </summary>
public static class Suono
{
    static readonly float[] predefiniti = { .8f, .7f, 1, .9f, 1, .8f };
    static AudioMixer mixer;
    static AudioSource interfaccia;
    static readonly Dictionary<string, AudioClip[]> clip = new Dictionary<string, AudioClip[]>();
    static readonly Dictionary<string, int> ultimo = new Dictionary<string, int>();

    static AudioMixer Mixer => mixer ? mixer : mixer = Resources.Load<AudioMixer>("Audio/Mixer");

    public static float Volume(Canale c) => PlayerPrefs.GetFloat("vol_" + c, predefiniti[(int)c]);

    public static void Volume(Canale c, float valore)
    {
        PlayerPrefs.SetFloat("vol_" + c, Mathf.Clamp01(valore));
        Applica(c);
    }

    public static void Predefiniti()
    {
        foreach (Canale c in System.Enum.GetValues(typeof(Canale))) { PlayerPrefs.DeleteKey("vol_" + c); Applica(c); }
    }

    static void Applica(Canale c)
    {
        if (Mixer) Mixer.SetFloat("vol_" + c, Decibel(Volume(c)));
    }

    /// <summary>Cursore 0..1 in decibel: a metà corsa si sente circa la metà, a zero è muto.</summary>
    public static float Decibel(float v) => v <= .001f ? -80 : 33.2f * Mathf.Log10(v);

    public static AudioMixerGroup Gruppo(Canale c)
    {
        if (!Mixer) return null;
        var g = Mixer.FindMatchingGroups(c == Canale.Principale ? "Master" : c.ToString());
        return g.Length > 0 ? g[0] : null;
    }

    /// <summary>Le varianti di un suono ("ui/conferma"). Vuoto se manca: il gioco va avanti in silenzio.</summary>
    public static AudioClip[] Varianti(string id)
    {
        if (clip.TryGetValue(id, out var v)) return v;
        var l = new List<AudioClip>();
        for (int i = 1; Resources.Load<AudioClip>($"Audio/{id}_{i}") is AudioClip a && a; i++) l.Add(a);
        return clip[id] = l.ToArray();
    }

    /// <summary>Una variante a caso, mai due volte di fila la stessa.</summary>
    public static AudioClip Una(string id)
    {
        var v = Varianti(id);
        if (v.Length == 0) return null;
        int prima = ultimo.TryGetValue(id, out int p) ? p : -1, n = Random.Range(0, v.Length);
        if (n == prima) n = (n + 1) % v.Length;
        ultimo[id] = n;
        return v[n];
    }

    /// <summary>Interfaccia: scorri, conferma, indietro, apri, chiudi, errore, cursore.</summary>
    public static void Ui(string id)
    {
        var c = Una("ui/" + id);
        if (!c) return;
        if (!interfaccia)
        {
            interfaccia = new GameObject("Suoni interfaccia").AddComponent<AudioSource>();
            Object.DontDestroyOnLoad(interfaccia.gameObject);
            interfaccia.playOnAwake = false;
            interfaccia.ignoreListenerPause = true;
            interfaccia.outputAudioMixerGroup = Gruppo(Canale.Interfaccia);
        }
        interfaccia.PlayOneShot(c);
    }

    // SetFloat sul mixer non vale prima del primo frame: si applica a gioco avviato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Avvio()
    {
        var go = new GameObject("Volumi") { hideFlags = HideFlags.HideInHierarchy };
        Object.DontDestroyOnLoad(go);
        go.AddComponent<SuonoAvvio>();
    }

    internal static void ApplicaTutti() { foreach (Canale c in System.Enum.GetValues(typeof(Canale))) Applica(c); }
}

public sealed class SuonoAvvio : MonoBehaviour
{
    void Start() => Suono.ApplicaTutti();
}
