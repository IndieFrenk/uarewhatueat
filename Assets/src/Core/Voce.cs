using System;

/// <summary>Voce a versetti: timbro per personaggio, sillabe e tempi del testo, sintesi delle vocali. Logica pura.</summary>
public static class Voce
{
    public const int Frequenza = 22050;
    public const int Vocali = 5;

    public struct Timbro
    {
        public float Altezza;   // Hz della fondamentale
        public float Gola;      // moltiplica le formanti (bambina > 1, omone < 1)
        public float Sillaba;   // secondi tra una sillaba e l'altra
        public float Verso;     // durata di un versetto (0.06 - 0.11 s)
        public float Ruggine;   // 0 = pulita, 1 = roca
        public float Cantilena; // quanto sale e scende l'altezza da una sillaba all'altra
    }

    static Timbro T(float altezza, float gola, float sillaba, float verso, float ruggine = 0, float cantilena = .04f) =>
        new Timbro { Altezza = altezza, Gola = gola, Sillaba = sillaba, Verso = verso, Ruggine = ruggine, Cantilena = cantilena };

    public static Timbro Di(string id)
    {
        switch (id)
        {
            case "parroco": return T(105, .9f, .2f, .11f, .15f, .13f);
            case "barista": return T(140, 1f, .12f, .075f);
            case "macellaio": return T(92, .84f, .14f, .09f, .2f);
            case "fioraia": return T(215, 1.12f, .15f, .085f);
            case "oste": return T(115, .92f, .13f, .085f, .1f, .08f);
            case "vecchia": return T(195, 1.04f, .22f, .1f, .7f);
            case "vittorio": return T(128, .98f, .105f, .06f, .35f, .02f);
            case "lucia": return T(235, 1.14f, .135f, .075f, .15f);
            case "salvatore": return T(98, .9f, .21f, .1f, .65f);
            case "concetta": return T(185, 1.08f, .115f, .07f, .45f, .09f);
            case "mimmo": return T(122, .95f, .17f, .105f, .3f, .15f);
            case "rosa": return T(205, 1.1f, .125f, .075f);
            case "figlia": return T(340, 1.35f, .12f, .07f, 0, .08f);
            default: return T(160, 1f, .14f, .08f);
        }
    }

    static bool Vocale(char c) => "aeiouàèéìòù".IndexOf(char.ToLowerInvariant(c)) >= 0;

    /// <summary>
    /// Quando esce ogni lettera (secondi dall'inizio) e dove comincia un versetto (una volta per gruppo di vocali).
    /// La punteggiatura fa una pausa. Restituisce la durata totale.
    /// </summary>
    public static float Tempi(string testo, float sillaba, float[] quando, bool[] verso)
    {
        float t = 0, lettera = sillaba / 2.3f; // in italiano circa 2,3 lettere per sillaba
        for (int i = 0; i < testo.Length; i++)
        {
            char c = testo[i];
            quando[i] = t;
            verso[i] = Vocale(c) && (i == 0 || !Vocale(testo[i - 1]));
            t += lettera;
            if (i + 1 < testo.Length && (testo[i + 1] == ' ' || testo[i + 1] == '\n'))
                t += c == '.' || c == '!' || c == '?' ? .32f : c == ',' || c == ';' || c == ':' ? .18f : 0;
        }
        return t;
    }

    static readonly float[,] formanti = { { 800, 1200 }, { 500, 1900 }, { 320, 2300 }, { 550, 900 }, { 350, 800 } }; // a e i o u

    /// <summary>Un versetto: armoniche filtrate da due formanti, attacco e rilascio morbidi (niente click).</summary>
    public static float[] Sintetizza(Timbro timbro, int vocale)
    {
        var dati = new float[(int)(Frequenza * timbro.Verso)];
        var caso = new Random(vocale * 31 + (int)timbro.Altezza);
        for (int h = 1; h * timbro.Altezza < 3800; h++)
        {
            float f = h * timbro.Altezza, peso = 0;
            for (int k = 0; k < 2; k++)
            {
                float d = (f - formanti[vocale, k] * timbro.Gola) / (90 + 60 * k);
                peso += (k == 0 ? 1 : .6f) / (1 + d * d);
            }
            peso = (peso + .04f) / (float)Math.Sqrt(h);
            double passo = 2 * Math.PI * f / Frequenza;
            for (int i = 0; i < dati.Length; i++) dati[i] += peso * (float)Math.Sin(passo * i);
        }
        float picco = 0;
        double mezzo = Math.PI * timbro.Altezza / Frequenza; // sub-armonica: la raucedine
        float soffio = 0;
        for (int i = 0; i < dati.Length; i++)
        {
            soffio += .35f * ((float)(caso.NextDouble() * 2 - 1) - soffio);
            dati[i] *= 1 + timbro.Ruggine * (.55f * (float)Math.Sin(mezzo * i) + .5f * soffio);
            picco = Math.Max(picco, Math.Abs(dati[i]));
        }
        int attacco = Frequenza * 14 / 1000, coda = Frequenza * 24 / 1000, n = dati.Length;
        for (int i = 0; i < n; i++)
        {
            float a = Math.Min(1f, i / (float)attacco), r = Math.Min(1f, (n - 1 - i) / (float)coda);
            dati[i] *= .7f / picco * (a * a * (3 - 2 * a)) * (r * r * (3 - 2 * r));
        }
        return dati;
    }
}
