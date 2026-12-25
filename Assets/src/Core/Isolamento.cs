using System;

/// <summary>
/// Il paese isolato: quando scatta, cosa dice il comunicato, dove stanno i posti di blocco e il perimetro. Logica pura.
/// UNICO punto che parla con la quarantena: quando in Core c'e' Quarantena, qui sotto si scrive
/// Attiva = Quarantena.Attiva; Livello = Quarantena.Livello; Comunicato = Quarantena.Comunicato.
/// </summary>
public static class Isolamento
{
    // ponytail: ripiego provvisorio (dal giorno 6) finche' non c'e' Quarantena.
    public static Func<int, bool> Attiva = giorno => giorno >= 6;
    public static Func<int, int> Livello = giorno => giorno < 6 ? 0 : giorno == 6 ? 1 : 2;
    public static Func<int, string> Comunicato = giorno => Livello(giorno) <= 1
        ? "Per motivi sanitari nessuno può lasciare il territorio comunale. Il transito è consentito ai soli rifornimenti autorizzati."
        : "Il divieto di transito è prorogato. Restate in casa dopo il buio. Chi ha notizie di persone assenti si rivolga agli agenti.";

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
        40,-440, 130,-300, 240,-240, 285.3f,-144.5f, 420,-60, 495,40, 455.2f,92.8f, 400,112, 125,100, -165,70,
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
