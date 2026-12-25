using UnityEngine;

/// <summary>
/// Il tema di Anna: valzer originale in re, fisarmonica e chitarra battente, generato da codice.
/// Sei variazioni dello stesso tema. Nel gioco si riusa con <see cref="SuonaNinnaNanna"/> e <see cref="SuonaTemaLento"/>.
/// </summary>
public static class PrologoMusica
{
    public enum Variazione { Vivace, Ballabile, NinnaNanna, Festa, Rallentata, DueNote }

    const int Hz = 22050;
    // otto battute in 3/4: coppie (nota MIDI, quarti)
    static readonly int[] Tema = {
        69,1, 74,1, 76,1,   78,2, 76,1,   74,1, 71,1, 73,1,   69,3,
        67,1, 71,1, 74,1,   73,2, 69,1,   71,1, 76,1, 73,1,   74,3 };
    static readonly int[] Basso = { 50, 47, 43, 50, 43, 45, 45, 50 };
    static readonly int[] Terza = {  4,  3,  4,  4,  4,  4,  4,  4 };
    static readonly AudioClip[] clip = new AudioClip[6];

    // se ci sono i file musica/anna_* si usano quelli
    static readonly string[] file = { "vivace", "ballo", "ninnananna", "festa", "lenta", "duenote" };
    
    public static AudioClip Clip(Variazione v)
    {
        int i = (int)v;
        return clip[i] ? clip[i] : clip[i] = Suono.Una("musica/anna_" + file[i]) ?? Sintesi(v);
    }

    /// <summary>La ninna nanna di Anna, in loop. Con 'dove' il suono viene da quel punto; si ferma distruggendo l'oggetto.</summary>
    public static AudioSource SuonaNinnaNanna(Transform dove = null, float volume = .45f) => Suona(Variazione.NinnaNanna, dove, volume);

    /// <summary>Il tema rallentato, con le note mancanti: per la passeggiata finale.</summary>
    public static AudioSource SuonaTemaLento(Transform dove = null, float volume = .4f) => Suona(Variazione.Rallentata, dove, volume);

    static AudioSource Suona(Variazione v, Transform dove, float volume)
    {
        var a = new GameObject("Tema di Anna").AddComponent<AudioSource>();
        if (dove) a.transform.SetParent(dove, false); // sparisce con la scena
        a.clip = Clip(v);
        a.loop = true;
        a.volume = volume;
        Suono.Instrada(a, Canale.Musica).ignoreListenerPause = true;
        a.Play();
        return a;
    }

    static AudioClip Sintesi(Variazione v)
    {
        float bpm = v switch { Variazione.Vivace => 172, Variazione.Ballabile => 132, Variazione.NinnaNanna => 84,
            Variazione.Festa => 152, Variazione.Rallentata => 64, _ => 50 };
        float q = 60f / bpm;
        bool due = v == Variazione.DueNote;
        var d = new float[(int)((due ? 7 : 24 * q + 1) * Hz)];
        if (due)
        {
            Carillon(d, 0, 69, 3f, .3f);
            Carillon(d, 1.8f, 74, 5f, .3f);
        }
        else
        {
            float t = 0;
            for (int n = 0; n < Tema.Length; n += 2)
            {
                int nota = Tema[n]; float dur = Tema[n + 1] * q;
                switch (v)
                {
                    case Variazione.NinnaNanna: Carillon(d, t, nota + 12, dur + .5f, .22f); break;
                    case Variazione.Rallentata: if (n / 2 % 3 != 1 && n / 2 % 7 != 5) Fisarmonica(d, t, nota, dur, .13f); break;
                    case Variazione.Festa: Fisarmonica(d, t, nota, dur, .16f); Fisarmonica(d, t, nota + 12, dur, .07f); break;
                    default: Fisarmonica(d, t, nota, dur, .18f); break;
                }
                t += dur;
            }
            for (int b = 0; b < 8; b++)
            {
                float t0 = b * 3 * q; int r = Basso[b];
                Corda(d, t0, r, v == Variazione.Rallentata ? .1f : .2f);
                if (v == Variazione.NinnaNanna || v == Variazione.Rallentata) continue;
                for (int k = 1; k < 3; k++)
                {
                    float at = t0 + k * q;
                    Corda(d, at, r + 12, .07f); Corda(d, at + .012f, r + 12 + Terza[b], .07f); Corda(d, at + .024f, r + 19, .07f);
                    if (v == Variazione.Festa) Sonagli(d, at);
                }
            }
        }
        var c = AudioClip.Create("Tema di Anna " + v, d.Length, 1, Hz, false);
        c.SetData(d, 0);
        return c;
    }

    static float Freq(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);

    static void Voce(float[] d, float inizio, float durata, System.Func<float, float> onda)
    {
        int a = (int)(inizio * Hz), n = (int)(durata * Hz);
        for (int i = 0; i < n && a + i < d.Length; i++) d[a + i] += onda(i / (float)Hz);
    }

    // due ance appena scordate: il tremolo dell'organetto
    static void Fisarmonica(float[] d, float t0, int nota, float dur, float vol)
    {
        float f = Freq(nota), w = 2 * Mathf.PI;
        Voce(d, t0, dur, t =>
        {
            float s = 0;
            for (int h = 1; h <= 4; h++) s += (Mathf.Sin(w * f * h * t) + Mathf.Sin(w * f * 1.006f * h * t)) / (h * h * .8f + .6f);
            return s * vol * .4f * Mathf.Min(1, t * 30) * Mathf.Min(1, (dur - t) * 18);
        });
    }

    static void Corda(float[] d, float t0, int nota, float vol)
    {
        float f = Freq(nota), w = 2 * Mathf.PI;
        Voce(d, t0, .9f, t => vol * Mathf.Min(1, t * 400) * Mathf.Min(1, (.9f - t) * 10) *
            (Mathf.Sin(w * f * t) * Mathf.Exp(-4 * t) + .5f * Mathf.Sin(w * f * 2 * t) * Mathf.Exp(-6 * t) + .3f * Mathf.Sin(w * f * 3 * t) * Mathf.Exp(-9 * t)));
    }

    static void Carillon(float[] d, float t0, int nota, float dur, float vol)
    {
        float f = Freq(nota), w = 2 * Mathf.PI;
        Voce(d, t0, dur, t => vol * Mathf.Min(1, t * 200) * Mathf.Min(1, (dur - t) * 8) * Mathf.Exp(-1.6f * t) *
            (Mathf.Sin(w * f * t) + .25f * Mathf.Sin(w * f * 3 * t) * Mathf.Exp(-3 * t)));
    }

    static void Sonagli(float[] d, float t0)
    {
        var r = new System.Random((int)(t0 * 1000));
        Voce(d, t0, .12f, t => ((float)r.NextDouble() - .5f) * .1f * Mathf.Exp(-35 * t));
    }
}
