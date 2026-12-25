using System;

/// <summary>
/// Il paese isolato: dove stanno i posti di blocco e il perimetro. Logica pura; quando e cosa si comunica sta in Quarantena.
/// </summary>
public static class Isolamento
{
    public sealed class Posto
    {
        public readonly string Id;
        public readonly float X, Z, FuoriX, FuoriZ; // sulla strada, e verso d'uscita dal paese
        public Posto(string id, float x, float z, float fx, float fz) { Id = id; X = x; Z = z; FuoriX = fx; FuoriZ = fz; }
    }

    // Tutte le uscite carrabili (strade di canolo_nuova.json e canolo_osm.json); controllate da verifica_mezzi.py.
    public static readonly Posto[] Posti =
    {
        new Posto("ovest", -285f, 9.4f, -.972f, -.234f),          // provinciale, verso ponente
        new Posto("viale", -285f, -18.5f, -.999f, -.048f),        // Viale Europa
        new Posto("pertini", -367.9f, -280.2f, -1f, -.021f),
        new Posto("pertini_alto", -291.9f, -430.1f, -.643f, -.766f),
        new Posto("monte", -58.1f, -440f, .027f, -1f),
        new Posto("levante", 285.3f, -144.5f, .977f, -.215f),
        new Posto("est", 455.2f, 92.8f, .533f, .846f),            // provinciale, verso la marina
    };

    /// <summary>Sentieri nel bosco: solo un nastro.</summary>
    public static readonly float[][] Nastri = { new[] { 57.3f, -413.1f } };

    // x, z dei vertici: passa per i posti di blocco, dentro ci stanno tutte le case.
    public static readonly float[] Perimetro =
    {
        -285,9.4f, -285,-18.5f, -310,-60, -482,-155, -482,-232, -367.9f,-280.2f, -320,-350, -291.9f,-430.1f, -230,-460, -130,-465, -58.1f,-440,
        40,-440, 130,-300, 240,-240, 285.3f,-144.5f, 420,-60, 495,40, 455.2f,92.8f, 400,112, 150,101, 142,140, 50,140, 40,91, -165,70, // la gobba a nord e' il bosco dei funghi
    };

    public static bool Dentro(float x, float z)
    {
        bool dentro = false;
        for (int i = 0, j = Perimetro.Length - 2; i < Perimetro.Length; j = i, i += 2)
        {
            float ax = Perimetro[i], az = Perimetro[i + 1], bx = Perimetro[j], bz = Perimetro[j + 1];
            if (az > z != bz > z && x < (bx - ax) * (z - az) / (bz - az) + ax) dentro = !dentro;
        }
        return dentro;
    }
}
