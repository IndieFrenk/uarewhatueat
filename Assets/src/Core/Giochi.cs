using System;

/// <summary>Cosa fanno i bambini in strada, ora per ora e gioco per gioco (logica pura). Nessuno resta fermo a fare niente.</summary>
public static class Giochi
{
    public enum Gioco { Casa, Scuola, Rincorsa, Palla, Neve, Nascondino, Chiacchiere }

    /// <summary>Dove deve stare un bambino (scarto dal centro del gioco), dove guarda, a che passo ci va e cosa fa da fermo.</summary>
    public struct Posa
    {
        public float X, Z, Faccia, Passo;
        public Gesture Gesto;
    }

    static readonly Gioco[] giro = { Gioco.Rincorsa, Gioco.Palla, Gioco.Neve, Gioco.Nascondino };

    /// <summary>La mattina di scuola si va a scuola, il pomeriggio (e le mattine di vacanza) si gioca, poi si sta a casa.</summary>
    public static Gioco Cosa(int giorno, GamePhase fase, float secondi, int quanti)
    {
        bool mattina = fase == GamePhase.Morning || fase == GamePhase.ShopMorning;
        if (mattina && giorno <= Giulia.UltimoGiornoScuola) return Gioco.Scuola;
        if (!mattina && fase != GamePhase.ShopAfternoon) return Gioco.Casa;
        int turno = (int)(secondi / 35);
        // ogni tanto si fermano a parlare fra loro
        var g = turno % 4 == 3 ? Gioco.Chiacchiere : giro[(giorno + turno) % giro.Length];
        if (quanti < 2 && g == Gioco.Chiacchiere) return Gioco.Neve;
        if (quanti < 2 && (g == Gioco.Rincorsa || g == Gioco.Nascondino)) return Gioco.Palla;
        return g;
    }

    static float Sin(float a) => (float)Math.Sin(a);
    static float Cos(float a) => (float)Math.Cos(a);
    static float Verso(float x, float z) => (float)(Math.Atan2(x, z) * 180 / Math.PI);

    static Posa In(float x, float z, float guardaX, float guardaZ, float passo, Gesture gesto) =>
        new Posa { X = x, Z = z, Faccia = Verso(guardaX - x, guardaZ - z), Passo = passo, Gesto = gesto };

    /// <summary>Il bambino i di n al secondo t del gioco.</summary>
    public static Posa Dove(Gioco g, int i, int n, float t)
    {
        float a = i * 2 * (float)Math.PI / n;
        switch (g)
        {
            case Gioco.Rincorsa:
            {
                float giroA = a + t * .65f + .35f * Sin(t * 1.9f + i * 2.1f), r = 2.1f + .35f * Sin(t * .8f + i);
                float x = r * Sin(giroA), z = r * Cos(giroA);
                return In(x, z, x + z, z - x, 2.4f, Gesture.Parla);
            }
            case Gioco.Palla:
            {
                float lato = .35f * Sin(t * 1.3f + i * 2);
                return In(1.7f * Sin(a) + lato * Cos(a), 1.7f * Cos(a) - lato * Sin(a), 0, 0, 1.4f, Gesture.Parla);
            }
            case Gioco.Neve: // si china a fare la palla, tira, si sposta
            {
                float fase = (t + i * 1.3f) % 4, b = a + .3f * Sin((int)((t + i * 1.3f) / 4) * 2.4f + i);
                return In(2 * Sin(b), 2 * Cos(b), 0, 0, 1.6f, fase < 2 ? Gesture.Lavora : Gesture.Parla);
            }
            case Gioco.Nascondino: // uno conta, gli altri si acquattano, poi li va a cercare
            {
                float c = t % 20;
                int cerca = (int)(t / 20) % n;
                if (i == cerca)
                {
                    if (c < 8) return In(-2.2f, 1.6f, -4, 3, 1.4f, Gesture.Parla);
                    int preda = (cerca + 1 + (int)((c - 8) / 3) % Math.Max(1, n - 1)) % n;
                    float px = 2.2f * Sin(preda * 2 * (float)Math.PI / n), pz = 2.2f * Cos(preda * 2 * (float)Math.PI / n);
                    return In(px * .65f, pz * .65f, px, pz, 1.3f, Gesture.Parla);
                }
                float sbircia = c < 8 ? 0 : .25f * Sin(t * 2 + i);
                return In(2.2f * Sin(a) + sbircia, 2.2f * Cos(a), 0, 0, 2.2f, Gesture.Lavora);
            }
            default: // Chiacchiere (e attesa prima di scuola): in cerchio stretto, rivolti al centro
                return In(.8f * Sin(a), .8f * Cos(a), 0, 0, 1.2f, Gesture.Parla);
        }
    }

    /// <summary>La palla (o la palla di neve) in aria: false se in questo gioco non ce n'e'.</summary>
    public static bool Volo(Gioco g, int n, float t, out float x, out float y, out float z)
    {
        x = y = z = 0;
        if (g != Gioco.Palla && g != Gioco.Neve || n < 1) return false;
        float turno = g == Gioco.Palla ? t / 1.1f : t / 1.3f;
        int k = (int)turno % n;
        float u = turno % 1;
        if (g == Gioco.Neve) { if (u > .5f) return false; u *= 2; }
        var da = Dove(g, k, n, t);
        var fino = Dove(g, (k + 1) % n, n, t);
        float fx = n > 1 ? fino.X : -da.X, fz = n > 1 ? fino.Z : -da.Z;
        x = da.X + (fx - da.X) * u; z = da.Z + (fz - da.Z) * u;
        y = (g == Gioco.Palla ? .25f : .8f) + Sin(u * (float)Math.PI) * (g == Gioco.Palla ? 1 : .5f);
        return true;
    }
}
