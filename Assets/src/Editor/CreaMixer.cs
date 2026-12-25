#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crea Resources/Audio/Mixer. Unity non ha un'API pubblica per farlo: si passa dalle classi interne dell'editor.
/// Ogni canale (volume del giocatore, esposto) sta dentro un bus «Regia» (volume degli snapshot):
/// sullo stesso gruppo il volume esposto annullerebbe gli snapshot.
/// </summary>
static class CreaMixer
{
    const string Percorso = "Assets/Resources/Audio/Mixer.mixer";
    const BindingFlags Tutto = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string[] Canali = { "Musica", "Effetti", "Ambiente", "Voci", "Interfaccia" };
    // dB per snapshot, nell'ordine dei canali
    static readonly (string nome, float[] db)[] Stati =
    {
        ("Normale", new[] { 0f, 0, 0, 0, 0 }),
        ("Dialogo", new[] { -6f, -1.5f, -3, 0, 0 }),
        ("Menu", new[] { -5f, -8, -9, -6, 0 }),
        ("Silenzio", new[] { -40f, -6, -14, 0, 0 }),
    };

    static object Chiama(object chi, string metodo, params object[] arg)
    {
        foreach (var m in chi.GetType().GetMethods(Tutto))
        {
            if (m.Name != metodo) continue;
            var p = m.GetParameters();
            if (p.Length != arg.Length) continue;
            bool va = true;
            for (int i = 0; i < p.Length; i++) if (arg[i] != null && !p[i].ParameterType.IsInstanceOfType(arg[i])) va = false;
            if (va) return m.Invoke(chi, arg);
        }
        throw new MissingMethodException(chi.GetType().Name, metodo);
    }
    static object Leggi(object chi, string nome) => chi.GetType().GetProperty(nome, Tutto).GetValue(chi);

    [MenuItem("uarewhatueat/Crea il mixer audio")]
    public static void Crea()
    {
        var ed = typeof(AssetDatabase).Assembly;
        Type tipo(string n) => ed.GetType("UnityEditor.Audio." + n) ?? throw new TypeLoadException(n);
        AssetDatabase.DeleteAsset(Percorso); // è generato da qui, si rifà uguale
        var mixer = tipo("AudioMixerController").GetMethod("CreateMixerControllerAtPath", Tutto).Invoke(null, new object[] { Percorso });
        var master = Leggi(mixer, "masterGroup");

        var regia = new object[Canali.Length]; var gruppo = new object[Canali.Length];
        for (int i = 0; i < Canali.Length; i++)
        {
            regia[i] = Chiama(mixer, "CreateNewGroup", "Regia " + (i + 1), false);
            Chiama(mixer, "AddChildToParent", regia[i], master);
            gruppo[i] = Chiama(mixer, "CreateNewGroup", Canali[i], false);
            Chiama(mixer, "AddChildToParent", gruppo[i], regia[i]);
        }

        // limitatore di sicurezza: lavora solo sui picchi quando molti suoni si sommano
        var limite = Activator.CreateInstance(tipo("AudioMixerEffectController"), "Compressor");
        Chiama(limite, "PreallocateGUIDs");
        AssetDatabase.AddObjectToAsset((UnityEngine.Object)limite, Percorso);
        Chiama(master, "InsertEffect", limite, 1);

        // volumi del giocatore
        var via = tipo("AudioGroupParameterPath");
        void Esponi(object g) => Chiama(mixer, "AddExposedParameter", Activator.CreateInstance(via, Tutto, null, new[] { g, Chiama(g, "GetGUIDForVolume") }, null));
        Esponi(master);
        foreach (var g in gruppo) Esponi(g);
        var prop = mixer.GetType().GetProperty("exposedParameters", Tutto);
        var esposti = (Array)prop.GetValue(mixer);
        for (int i = 0; i < esposti.Length; i++)
        {
            var e = esposti.GetValue(i);
            var guid = e.GetType().GetField("guid", Tutto).GetValue(e);
            string nome = guid.Equals(Chiama(master, "GetGUIDForVolume")) ? "Principale" : null;
            for (int k = 0; k < gruppo.Length; k++) if (guid.Equals(Chiama(gruppo[k], "GetGUIDForVolume"))) nome = Canali[k];
            e.GetType().GetField("name", Tutto).SetValue(e, "vol_" + nome);
            esposti.SetValue(e, i);
        }
        prop.SetValue(mixer, esposti);

        // snapshot
        var istantanee = (IList)Leggi(mixer, "snapshots");
        ((UnityEngine.Object)istantanee[0]).name = Stati[0].nome;
        for (int s = 1; s < Stati.Length; s++) Chiama(mixer, "CloneNewSnapshotFromTarget", false);
        istantanee = (IList)Leggi(mixer, "snapshots");
        for (int s = 0; s < Stati.Length; s++)
        {
            ((UnityEngine.Object)istantanee[s]).name = Stati[s].nome;
            for (int i = 0; i < regia.Length; i++) Chiama(regia[i], "SetValueForVolume", mixer, istantanee[s], Stati[s].db[i]);
        }
        foreach (var ist in istantanee)
            foreach (var (nome, valore) in new[] { ("Threshold", -8f), ("Attack", 5f), ("Release", 120f), ("Make up gain", 0f) })
                Chiama(limite, "SetValueForParameter", mixer, ist, nome, valore);
        mixer.GetType().GetProperty("TargetSnapshot", Tutto).SetValue(mixer, istantanee[0]);
        mixer.GetType().GetProperty("startSnapshot", Tutto)?.SetValue(mixer, istantanee[0]);
        EditorUtility.SetDirty((UnityEngine.Object)mixer);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(Percorso);
        Debug.Log($"Mixer creato: {Canali.Length} canali, {istantanee.Count} snapshot, {esposti.Length} volumi esposti.");
    }
}

/// <summary>Import dei suoni: mono e in memoria i gesti, in streaming musica e letti lunghi.</summary>
sealed class ImportaAudio : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
        var a = (AudioImporter)assetImporter;
        var s = a.defaultSampleSettings;
        bool musica = assetPath.Contains("/musica/");
        bool lungo = musica || assetPath.Contains("/ambiente/") || assetPath.Contains("/meteo/") || assetPath.Contains("cella");
        // la bottega ha tre strati a tempo: in memoria compressa partono insieme, in streaming no
        s.loadType = lungo ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = lungo ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = musica ? .7f : .5f;
        s.preloadAudioData = true;
        a.defaultSampleSettings = s;
        a.loadInBackground = lungo;
    }
}
#endif
