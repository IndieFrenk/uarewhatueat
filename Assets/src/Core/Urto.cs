using System;

/// <summary>Le regole d'urto dei mezzi (logica pura): quanto si puo' salire, a che altezze si tocca, come si striscia un muro.</summary>
public static class Urto
{
    /// <summary>Sotto le ruote non si sale piu' di cosi' (cordoli si', muretti no).</summary>
    public const float Gradino = .18f;
    /// <summary>La fascia del mezzo che urta, da terra: comprende 0,25 / 0,6 / 1,2 m.</summary>
    public const float Basso = .2f, Alto = 1.5f;

    public static bool Scalino(float prima, float dopo) => dopo - prima > Gradino;

    static readonly float[] Scarti = { 15, -15, 30, -30, 45, -45, 60, -60, 75, -75 };

    /// <summary>
    /// La strada dritta e' chiusa: si provano direzioni sempre piu' di lato (passo accorciato), raddrizzando un poco il mezzo.
    /// Ritorna la frazione di passo fatta, 0 se si e' contro il muro (urto frontale).
    /// </summary>
    public static float Scivola(float x, float z, float verso, float passo, Func<float, float, float, bool> prova)
    {
        foreach (var scarto in Scarti)
        {
            double a = (verso + scarto) * Math.PI / 180;
            float resto = (float)Math.Cos(scarto * Math.PI / 180);
            float nx = x + (float)Math.Sin(a) * passo * resto, nz = z + (float)Math.Cos(a) * passo * resto;
            if (prova(nx, nz, verso + Math.Sign(scarto) * 1.5f) || prova(nx, nz, verso)) return resto;
        }
        return 0;
    }
}
