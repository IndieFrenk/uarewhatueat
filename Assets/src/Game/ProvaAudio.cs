#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Registra quello che esce dal gioco (all'ascoltatore) in un wav, per misurarlo. Solo nell'editor.</summary>
public sealed class ProvaAudio : MonoBehaviour
{
    readonly List<float> dati = new List<float>();
    int canali = 2, hz; bool attivo; string file; float fine;
    public static bool InCorso { get; private set; }

    public static void Registra(string percorso, float secondi)
    {
        var a = FindAnyObjectByType<AudioListener>();
        var r = a.gameObject.AddComponent<ProvaAudio>();
        r.file = percorso; r.hz = AudioSettings.outputSampleRate; r.fine = Time.realtimeSinceStartup + secondi; r.attivo = InCorso = true;
    }

    void OnAudioFilterRead(float[] d, int c) { if (attivo) lock (dati) { canali = c; dati.AddRange(d); } }

    void Update()
    {
        if (!attivo || Time.realtimeSinceStartup < fine) return;
        attivo = false;
        float[] x; lock (dati) x = dati.ToArray();
        using (var w = new BinaryWriter(File.Create(file)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + x.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)canali);
            w.Write(hz); w.Write(hz * canali * 2); w.Write((short)(canali * 2)); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(x.Length * 2);
            foreach (var v in x) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
        }
        InCorso = false;
        Destroy(this);
    }

    public static string Passo = "";

    /// <summary>Giro di misura: ogni luogo registrato in un file, circa un minuto e mezzo.</summary>
    [UnityEditor.MenuItem("Prove Natale/Giro audio")]
    public static void Giro() { if (Application.isPlaying) UIKit.Ensure().StartCoroutine(Fai()); }

    static System.Collections.IEnumerator Fai()
    {
        Directory.CreateDirectory("Temp/giro_audio");
        System.Collections.IEnumerator Rec(string nome, float s) { Passo = nome + ": " + Sorgenti(); File.AppendAllText("Temp/giro_audio/sorgenti.txt", Passo + "\n"); Registra("Temp/giro_audio/" + nome + ".wav", s); while (InCorso) yield return null; }
        File.Delete("Temp/giro_audio/sorgenti.txt");
        MenuPrincipale.Schermata(); yield return new WaitForSecondsRealtime(4);
        yield return Rec("1_menu", 12);
        UIKit.CloseMenu(); MenuPrincipale.Gioca(); yield return null;
        var p = FindAnyObjectByType<Prologo>(); if (p) p.SendMessage("Chiudi");
        UIKit.CloseMenu();
        yield return new WaitForSecondsRealtime(1);
        yield return Rec("2_casa", 8);
        Door.TeleportPlayer(WorldAnchors.ShopSpawn); yield return new WaitForSecondsRealtime(2);
        GameFlow.Io.GiraCartello(); yield return new WaitForSecondsRealtime(5);
        UIKit.Ensure().StartCoroutine(Gesti());
        yield return Rec("3_bottega", 16);
        Door.TeleportPlayer(WorldAnchors.ShopEntrance); yield return new WaitForSecondsRealtime(3);
        UIKit.Ensure().StartCoroutine(Cammina(12));
        yield return Rec("4_strada", 12);
        Prove.Novena(1); yield return new WaitForSecondsRealtime(4);
        var posto = GameObject.Find("Posto panca_1_3"); if (posto) posto.GetComponent<CounterSpot>().Interact();
        yield return Rec("5_messa", 16);
        Prove.ExCinema(6); yield return new WaitForSecondsRealtime(5);
        yield return Rec("6_cinema", 10);
        Passo = "FINITO";
    }

    static System.Collections.IEnumerator Gesti()
    {
        foreach (var id in new[] { "porte/bottega_campanello", "mani/prendi_latta", "mani/posa_latta", "mani/prendi_vetro", "mani/posa_vetro", "bottega/prezzatrice_stampa", "cassa/cassetto_apri", "cassa/moneta", "cassa/banconota", "cassa/incasso", "cassa/cassetto_chiudi" })
        {
            yield return new WaitForSecondsRealtime(1.2f);
            Suono.Fai(id, WorldAnchors.Player.position + WorldAnchors.Player.forward);
        }
    }

    static System.Collections.IEnumerator Cammina(float s)
    {
        var cc = WorldAnchors.Player.GetComponent<CharacterController>();
        for (float t = 0; t < s; t += Time.deltaTime) { if (cc.enabled) cc.Move((cc.transform.forward * 1.5f + Vector3.down * 2) * Time.deltaTime); yield return null; }
    }

    /// <summary>Che cosa sta suonando adesso.</summary>
    public static string Sorgenti()
    {
        string o = "";
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.isPlaying && a.clip) o += $"{a.clip.name}[{(a.outputAudioMixerGroup ? a.outputAudioMixerGroup.name : "FUORI")}] v{a.volume:F2} 3d{a.spatialBlend:F0}; ";
        return o;
    }
}
#endif
