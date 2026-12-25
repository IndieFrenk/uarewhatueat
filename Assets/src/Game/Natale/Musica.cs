using System.Collections;
using UnityEngine;

/// <summary>Zampogna e coro generati da codice, a pezzi per non pesare sul fotogramma.</summary>
public static class Musica
{
    static AudioClip zampogna;

    public static IEnumerator Suona(AudioSource fonte)
    {
        if (!zampogna)
        {
            const int rate = 22050, lunga = rate * 16;
            // ninna nanna originale, note in semitoni da La4
            int[] note = { 0, 4, 7, 5, 4, 2, 4, 0, -3, 0, 2, 4, 5, 4, 2, 0 };
            var dati = new float[lunga];
            for (int i = 0; i < lunga; i++)
            {
                float t = i / (float)rate, n = t % 1f;
                float f = 440 * Mathf.Pow(2, note[(int)t % note.Length] / 12f);
                float canto = 0;
                for (int a = 1; a <= 4; a++) canto += Mathf.Sin(6.2832f * f * a * t) / (a * 1.3f);
                float bordone = Mathf.Sin(6.2832f * 110 * t) + .6f * Mathf.Sin(6.2832f * 165 * t) + .3f * Mathf.Sin(6.2832f * 331 * t);
                float coro = Mathf.Sin(6.2832f * 220 * t + 1.5f * Mathf.Sin(31 * t)) + Mathf.Sin(6.2832f * 277.2f * t + 2 * Mathf.Sin(29 * t));
                dati[i] = .11f * canto * Mathf.Min(1, n * 12) * (1 - .4f * n) + .05f * bordone + .04f * coro * (.6f + .4f * Mathf.Sin(t * .8f));
                if (i % 8000 == 7999) yield return null;
            }
            zampogna = AudioClip.Create("zampogna", lunga, 1, rate, false);
            zampogna.SetData(dati, 0);
        }
        if (!fonte) yield break;
        fonte.clip = zampogna; fonte.loop = true; fonte.Play();
    }

    /// <summary>Colpi sordi: di metallo (alle spalle) o di legno (alla porta).</summary>
    public static AudioClip Botto(float tono, int colpi = 1)
    {
        const int rate = 22050;
        var d = new float[rate / 3 * colpi];
        for (int i = 0; i < d.Length; i++)
        {
            float t = (i % (rate / 3)) / (float)rate;
            d[i] = (Mathf.Sin(tono * t) + .5f * Mathf.Sin(tono * 3.7f * t) + .4f * Mathf.PerlinNoise(t * 900, 0)) * Mathf.Exp(-t * 14) * .5f;
        }
        var clip = AudioClip.Create("botto", d.Length, 1, rate, false);
        clip.SetData(d, 0);
        return clip;
    }
}
