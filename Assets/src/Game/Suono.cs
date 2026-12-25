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

    // ---------------------------------------------------------------- suoni nel mondo

    const int Voci3D = 24, StessoSuono = 4;
    static readonly List<AudioSource> sorgenti = new List<AudioSource>();
    static readonly List<string> cosaSuona = new List<string>();

    /// <summary>Il canale di un suono, dalla sua cartella.</summary>
    public static Canale CanaleDi(string id)
    {
        switch (id.Substring(0, Mathf.Max(0, id.IndexOf('/'))))
        {
            case "ui": return Canale.Interfaccia;
            case "musica": return Canale.Musica;
            case "voci": return Canale.Voci;
            case "ambiente": case "meteo": case "paese": case "animali": return Canale.Ambiente;
            default: return Canale.Effetti;
        }
    }

    /// <summary>
    /// Un suono breve. dove = punto nel mondo (null: in testa al giocatore, non spaziale); portata = metri oltre cui non si sente.
    /// Varianti a caso, tono ±4%, volume ±1,5 dB, al massimo quattro uguali insieme. A gioco fermo (menu) i suoni nel mondo si fermano.
    /// </summary>
    public static AudioSource Fai(string id, Vector3? dove = null, float volume = 1, float portata = 14, float tono = 1)
    {
        var c = Una(id);
        if (!c) return null;
        AudioSource libera = null; int uguali = 0, posto = -1;
        for (int i = sorgenti.Count - 1; i >= 0; i--)
        {
            if (!sorgenti[i]) { sorgenti.RemoveAt(i); cosaSuona.RemoveAt(i); if (posto > i) posto--; continue; } // scena ricaricata
            if (!sorgenti[i].isPlaying && !UIKit.MenuOpen) { libera = sorgenti[i]; posto = i; }
            else if (cosaSuona[i] == id) uguali++;
        }
        if (uguali >= StessoSuono) return null;
        if (!libera)
        {
            if (sorgenti.Count >= Voci3D) return null;
            libera = new GameObject("Suono").AddComponent<AudioSource>();
            libera.playOnAwake = false; libera.dopplerLevel = 0;
            sorgenti.Add(libera); cosaSuona.Add(id); posto = sorgenti.Count - 1;
        }
        cosaSuona[posto] = id;
        libera.transform.position = dove ?? Vector3.zero;
        libera.spatialBlend = dove == null ? 0 : 1;
        Distanza(libera, portata);
        libera.outputAudioMixerGroup = Gruppo(CanaleDi(id));
        libera.clip = c;
        libera.pitch = tono * Random.Range(.96f, 1.04f);
        libera.volume = volume * Random.Range(.84f, 1f);
        libera.Play();
        return libera;
    }

    /// <summary>Un suono continuo attaccato a qualcosa (padre null: ovunque). Parte da volume 0 se sfumato: lo alza chi lo usa.</summary>
    public static AudioSource Continuo(string id, Transform padre, float volume = 1, float portata = 0)
    {
        var a = new GameObject("Continuo " + id).AddComponent<AudioSource>();
        if (padre) a.transform.SetParent(padre, false);
        a.clip = Una(id);
        a.loop = true; a.playOnAwake = false; a.dopplerLevel = 0; a.volume = volume;
        a.spatialBlend = portata > 0 ? 1 : 0;
        if (portata > 0) Distanza(a, portata);
        a.outputAudioMixerGroup = Gruppo(CanaleDi(id));
        if (a.clip) { a.time = Random.Range(0, a.clip.length * .9f); a.Play(); }
        return a;
    }

    // cala in fretta vicino e dolcemente lontano, e a "portata" è zero davvero
    static void Distanza(AudioSource a, float portata)
    {
        a.rolloffMode = AudioRolloffMode.Custom;
        a.maxDistance = portata;
        a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
            new Keyframe(0, 1, 0, 0), new Keyframe(.08f, 1, 0, -4), new Keyframe(.3f, .42f, -1.1f, -1.1f), new Keyframe(1, 0, -.2f, 0)));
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
