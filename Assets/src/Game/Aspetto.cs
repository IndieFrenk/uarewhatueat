using System.Collections.Generic;

// Aspetto di ogni persona: solo dati, niente UnityEngine (li legge anche tools/Anteprima).
public enum Naso { Dritto, Aquilino, Patata, Insu, Lungo, Largo, Adunco }
public enum Capelli { Corti, Stempiato, Riporto, Pelato, Chignon, Ricci, Permanente, Caschetto, Lunghi, Onde, Raccolto, Frangetta, Trecce, Codini, Rasati, Crocchia }
public enum Barba { Nessuna, Ricrescita, Corta, Baffi, Baffetti, Manubrio }

public sealed class Aspetto
{
    // corpo: 1 = misura base
    public float Statura = 1, Spalle = 1, Pancia, Bacino = 1, Collo, ColloW = .146f;
    // postura e passo (gradi; Falcata = lunghezza del passo, Apertura = punte in fuori)
    public float Curva, Avanti, Petto, Falcata = 1, Apertura = 3, Braccia = 6, Ritmo = .45f;
    public bool ManiDietro;
    // gambe (1 = adulto; i bambini le hanno più corte): da qui l'altezza di bacino e busto
    public float Gambe = 1;
    public float Bacinoy => .065f + .845f * Gambe;
    public float Bustoy => Bacinoy - .02f;
    // testa e viso
    public float Larga = 1, Lunga = 1, Mascella = .19f, Mento, Zigomi, Guance, DoppioMento;
    public Naso Naso; public float NasoG = 1, Orecchie = 1, Sventola;
    public float Soprac = .009f, AngSoprac = 5, Occhi = .052f, OcchioG = 1, Palpebra, BoccaW = .063f, Sorriso;
    public int Labbra = 0x783c36, Rughe, Occhiaie, Rosso;
    public int Pelle = 0xc38b65, Chioma = 0x2a211e;
    public Capelli Capelli; public Barba Barba;
    // vestiti
    public int Cappotto = 0x484441, Sotto = 0xeee0bf, Pantaloni = 0x303743, Scarpe = 0x251d1b;

    const int Grigio = 0x8a8275, Bianco = 0xc9c3b6;

    static readonly Dictionary<string, Aspetto> tabella = new Dictionary<string, Aspetto>
    {
        ["protagonista"] = new Aspetto { Curva = 5, Avanti = 3, Spalle = 1.02f, Mascella = .2f, Mento = .3f, Barba = Barba.Ricrescita, Occhiaie = 1,
            Soprac = .01f, AngSoprac = 7, Pelle = 0xbf8a68, Chioma = 0x2f251f, Cappotto = 0x56615c, Pantaloni = 0x3a3833 },
        // Giulia: capelli e occhi di Anna, naso e sopracciglia del padre
        ["figlia"] = new Aspetto { Gambe = .86f, Statura = .72f, Capelli = Capelli.Frangetta, Chioma = 0x5e3620, Larga = 1.04f, Lunga = .95f, Mascella = .17f, Mento = .1f,
            Naso = Naso.Dritto, NasoG = .7f, Soprac = .009f, AngSoprac = 3, OcchioG = 1.2f, Occhi = .054f, BoccaW = .05f, Rosso = 1, Pelle = 0xdda078,
            Cappotto = 0xa3262c, Pantaloni = 0xe4dccb, Falcata = .9f, Ritmo = .9f },
        ["anna"] = new Aspetto { Statura = .95f, Spalle = .9f, Bacino = 1.06f, Capelli = Capelli.Chignon, Chioma = 0x5e3620, Larga = .97f, Mascella = .16f, Mento = .2f,
            Zigomi = .5f, Naso = Naso.Insu, NasoG = .85f, OcchioG = 1.18f, Soprac = .007f, AngSoprac = -3, BoccaW = .058f, Sorriso = .6f, Labbra = 0x9a3f3c,
            Pelle = 0xd29a74, Petto = 2, Falcata = .9f, Cappotto = 0x9a5a4a, Pantaloni = 0x6d4a40 },
        ["parroco"] = new Aspetto { Statura = .98f, Spalle = .96f, Pancia = .45f, Capelli = Capelli.Pelato, Chioma = Grigio, Larga = 1.06f, Mascella = .2f, Guance = .7f,
            Naso = Naso.Patata, Orecchie = 1.2f, Soprac = .011f, AngSoprac = -7, Palpebra = .5f, Rughe = 1, Rosso = 1, Pelle = 0xcd9272,
            Avanti = 7, Curva = 4, Falcata = .8f, Ritmo = .3f, Cappotto = 0x1e1e24, Pantaloni = 0x1e1e24 },
        ["barista"] = new Aspetto { Statura = .93f, Spalle = .9f, ColloW = .125f, Collo = .015f, Capelli = Capelli.Riporto, Barba = Barba.Baffetti, Larga = .91f, Lunga = 1.04f,
            Mascella = .16f, Mento = .2f, Naso = Naso.Lungo, NasoG = 1.1f, Orecchie = 1.25f, Sventola = .022f, AngSoprac = -9, Soprac = .008f, BoccaW = .07f,
            Pelle = 0xc99470, Falcata = .85f, Apertura = 8, Ritmo = .8f, Braccia = 5, Cappotto = 0xd8d2c2, Sotto = 0x1f1c1e, Pantaloni = 0x26242a },
        ["macellaio"] = new Aspetto { Statura = .99f, Spalle = 1.08f, Bacino = 1.05f, Pancia = .25f, Collo = -.028f, ColloW = .205f, Capelli = Capelli.Rasati, Barba = Barba.Ricrescita,
            Larga = 1.13f, Lunga = .96f, Mascella = .248f, Mento = .6f, Naso = Naso.Largo, NasoG = 1.1f, Orecchie = .85f, Soprac = .019f, AngSoprac = 11,
            Occhi = .056f, OcchioG = .85f, Rughe = 1, BoccaW = .075f, Pelle = 0xb87a57, Chioma = 0x231b17, Braccia = 9, Apertura = 10, Falcata = 1.05f,
            Petto = 5, Cappotto = 0x6e3b34, Pantaloni = 0x3b3a38 },
        ["fioraia"] = new Aspetto { Statura = .9f, Spalle = .94f, Bacino = 1.24f, Pancia = .4f, Capelli = Capelli.Ricci, Chioma = 0x6a3320, Larga = 1.07f, Lunga = .95f,
            Mascella = .19f, Guance = 1, Naso = Naso.Insu, OcchioG = 1.1f, Soprac = .007f, AngSoprac = -4, BoccaW = .066f, Sorriso = .5f, Labbra = 0x9a3f3c,
            Rosso = 1, Pelle = 0xd59a76, Braccia = 9, Falcata = .82f, Ritmo = .75f, Cappotto = 0x72507a, Sotto = 0x3f6b4a, Pantaloni = 0x4a3a4c },
        ["oste"] = new Aspetto { Statura = .96f, Spalle = 1.05f, Bacino = 1.1f, Pancia = 1, ColloW = .2f, Collo = -.02f, Capelli = Capelli.Pelato, Barba = Barba.Manubrio,
            Chioma = 0x2c201b, Larga = 1.15f, Lunga = .97f, Mascella = .235f, Guance = .8f, DoppioMento = 1, Naso = Naso.Patata, NasoG = 1.25f, Soprac = .013f,
            OcchioG = .85f, Rosso = 1, Pelle = 0xc7855f, Curva = -5, Petto = 4, Braccia = 10, Apertura = 14, Falcata = .85f, Ritmo = .28f,
            Cappotto = 0x7c2f33, Pantaloni = 0x3f3328 },
        ["vecchia"] = new Aspetto { Statura = .84f, Spalle = .88f, Bacino = 1.08f, Capelli = Capelli.Chignon, Chioma = Bianco, Larga = .97f, Lunga = .96f, Mascella = .16f,
            Mento = .2f, Zigomi = .7f, Naso = Naso.Adunco, Orecchie = 1.15f, OcchioG = .82f, Palpebra = .7f, BoccaW = .045f, Soprac = .006f, AngSoprac = -8,
            Rughe = 2, Pelle = 0xae7f66, Labbra = 0x70443c, Curva = 23, Avanti = 9, Falcata = .6f, Apertura = 9, Ritmo = .22f, Braccia = 4,
            Cappotto = 0x2b272a, Pantaloni = 0x2b272a },
        ["vittorio"] = new Aspetto { Statura = .985f, Spalle = 1.04f, ColloW = .13f, Collo = .02f, Capelli = Capelli.Lunghi, Barba = Barba.Corta, Chioma = 0x35291f,
            Larga = .9f, Lunga = 1.06f, Mascella = .175f, Zigomi = 1, Naso = Naso.Aquilino, Soprac = .016f, AngSoprac = 9, Occhiaie = 1, OcchioG = .9f,
            Pelle = 0xbd8c6c, Avanti = 11, Curva = 7, Falcata = 1.18f, Ritmo = 1.1f, Cappotto = 0x4f5733, Sotto = 0x2a2c26, Pantaloni = 0x3a3d2c, Scarpe = 0x1b1613 },
        ["lucia"] = new Aspetto { Statura = .96f, Spalle = .86f, Bacino = .96f, ColloW = .115f, Collo = .03f, Capelli = Capelli.Caschetto, Chioma = 0x3b241b, Larga = .93f,
            Lunga = 1.04f, Mascella = .15f, Mento = .3f, Zigomi = .4f, Naso = Naso.Dritto, NasoG = .85f, Soprac = .007f, AngSoprac = 2, BoccaW = .052f,
            Pelle = 0xe0ad88, Petto = 4, Curva = -3, Falcata = .95f, Apertura = 1, Braccia = 4, Cappotto = 0x2f5a70, Pantaloni = 0x39404c },
        ["salvatore"] = new Aspetto { Statura = .91f, Spalle = .98f, Pancia = .15f, Capelli = Capelli.Corti, Barba = Barba.Baffi, Chioma = Grigio, Larga = 1.02f, Lunga = .98f,
            Mascella = .215f, Mento = .4f, Naso = Naso.Aquilino, NasoG = 1.3f, Orecchie = 1.35f, Sventola = .01f, Soprac = .015f, AngSoprac = -2, Palpebra = .6f,
            OcchioG = .85f, Rughe = 2, Pelle = 0x9e6a4a, Curva = 13, Avanti = 6, ManiDietro = true, Falcata = .75f, Apertura = 12, Ritmo = .2f,
            Cappotto = 0x4e3d2c, Sotto = 0xcfc5ad, Pantaloni = 0x4a4035, Scarpe = 0x2e2017 },
        ["concetta"] = new Aspetto { Statura = .89f, Spalle = .96f, Bacino = 1.18f, Pancia = .55f, Collo = -.015f, Capelli = Capelli.Permanente, Chioma = 0x8a5a2c,
            Larga = 1.09f, Lunga = .93f, Mascella = .21f, Guance = .8f, DoppioMento = .6f, Naso = Naso.Patata, NasoG = .8f, Soprac = .006f, AngSoprac = -10,
            BoccaW = .082f, Labbra = 0xa8323e, Rughe = 1, Pelle = 0xcc9878, Braccia = 10, Falcata = .8f, Apertura = 6, Ritmo = .6f,
            Cappotto = 0xc06a5e, Sotto = 0x2e5550, Pantaloni = 0x35403d },
        ["mimmo"] = new Aspetto { Statura = .99f, Spalle = 1.03f, Pancia = .35f, Capelli = Capelli.Corti, Barba = Barba.Ricrescita, Chioma = 0x1f1a18, Larga = 1.03f, Lunga = 1.02f,
            Mascella = .22f, Mento = .5f, Naso = Naso.Dritto, NasoG = 1.3f, Soprac = .012f, AngSoprac = 0, Palpebra = .4f, Pelle = 0xb98662, Falcata = 1.08f,
            Apertura = 7, Cappotto = 0x2c4a66, Sotto = 0x8a2f2c, Pantaloni = 0x2b2f38 },
        ["rosa"] = new Aspetto { Statura = .94f, Spalle = .93f, Bacino = 1.12f, Pancia = .2f, Capelli = Capelli.Crocchia, Chioma = 0x48271d, Larga = .98f, Lunga = 1.03f,
            Mascella = .18f, Mento = .55f, Zigomi = .6f, Naso = Naso.Lungo, AngSoprac = 6, Soprac = .008f, BoccaW = .06f, Labbra = 0x8c3a38, Rughe = 1,
            Pelle = 0xb9805c, Avanti = 6, Falcata = .95f, Cappotto = 0x9a5236, Sotto = 0xd9c7a0, Pantaloni = 0x51342a },
        // i due forestieri: lui troppo curato, lei elegante col sorriso fisso
        ["predicatore0"] = new Aspetto { Statura = .98f, Spalle = 1.06f, Bacino = .92f, Capelli = Capelli.Onde, Chioma = 0x9a7038, Larga = .98f, Lunga = 1.02f, Mascella = .2f,
            Mento = .4f, Zigomi = .6f, Naso = Naso.Dritto, NasoG = .9f, OcchioG = 1.12f, Soprac = .009f, AngSoprac = -1, BoccaW = .072f, Sorriso = .8f,
            Pelle = 0xd8a47e, Petto = 7, Curva = -4, Apertura = 4, Falcata = 1.05f, Ritmo = .15f, Cappotto = 0xe8ddc2, Sotto = 0xf6f3ea, Pantaloni = 0xe0d3b4, Scarpe = 0x8a6a45 },
        ["predicatore1"] = new Aspetto { Statura = .955f, Spalle = .9f, ColloW = .115f, Collo = .035f, Capelli = Capelli.Raccolto, Chioma = 0xd8cfb4, Larga = .94f, Lunga = 1.04f,
            Mascella = .155f, Zigomi = 1, Naso = Naso.Dritto, NasoG = .8f, Soprac = .005f, AngSoprac = -6, OcchioG = 1.1f, BoccaW = .08f, Sorriso = 1,
            Labbra = 0xa63a44, Pelle = 0xe6bc9c, Petto = 6, Curva = -4, Falcata = .85f, Apertura = 0, Ritmo = .12f, Braccia = 3,
            Cappotto = 0xf1e9d8, Sotto = 0xb9a98a, Pantaloni = 0xd9ceb8, Scarpe = 0xb7a487 },
        ["agente1"] = new Aspetto { Statura = .965f, Spalle = .94f, Pancia = .75f, Capelli = Capelli.Stempiato, Barba = Barba.Baffi, Chioma = Grigio, Larga = 1.06f, Mascella = .22f,
            Guance = .5f, Naso = Naso.Largo, Soprac = .012f, Rughe = 1, Occhiaie = 1, Pelle = 0xbd8562, Curva = 10, Avanti = 5, Falcata = .85f, Apertura = 9, Braccia = 9,
            Cappotto = 0x25334f, Pantaloni = 0x1c2436, Sotto = 0xd8d4c4 },
        ["agente2"] = new Aspetto { Statura = .97f, Spalle = 1.08f, Petto = 6, Curva = -4, ManiDietro = true, ColloW = .13f, Collo = .02f, Capelli = Capelli.Rasati, Chioma = 0x3a281c, Larga = .94f, Lunga = 1.03f,
            Mascella = .17f, Naso = Naso.Insu, Orecchie = 1.3f, Sventola = .018f, OcchioG = 1.15f, AngSoprac = -5, Pelle = 0xd9a684, Falcata = 1.1f, Ritmo = .8f,
            Cappotto = 0x25334f, Pantaloni = 0x1c2436, Sotto = 0xd8d4c4 },
        // bambini: testa grande, ognuno diverso (ordine di Giulia.Bambini)
        ["bimbo0"] = new Aspetto { Gambe = .85f, Statura = .74f, Capelli = Capelli.Rasati, Larga = 1.1f, Lunga = .94f, Orecchie = 1.3f, Sventola = .024f, Guance = .7f, Naso = Naso.Patata,
            NasoG = .65f, OcchioG = 1.2f, BoccaW = .066f, Pelle = 0xc58862, Pancia = .3f, Cappotto = 0x2f6b45, Pantaloni = 0x4a4438, Falcata = .9f, Apertura = 10 },
        ["bimbo1"] = new Aspetto { Gambe = .84f, Statura = .66f, Capelli = Capelli.Codini, Chioma = 0x1f1714, Larga = 1.0f, Lunga = .98f, Naso = Naso.Insu, NasoG = .6f, OcchioG = 1.25f,
            Soprac = .006f, AngSoprac = -6, BoccaW = .045f, Rosso = 1, Pelle = 0xb67a58, Spalle = .9f, Cappotto = 0xe0a62e, Pantaloni = 0x6a3050, Ritmo = 1.2f },
        ["bimbo2"] = new Aspetto { Gambe = .8f, Statura = .62f, Capelli = Capelli.Ricci, Chioma = 0x2a1c14, Larga = 1.12f, Lunga = .93f, Guance = 1, Naso = Naso.Patata, NasoG = .55f,
            OcchioG = 1.3f, AngSoprac = -8, BoccaW = .042f, Rosso = 1, Pelle = 0xd39a76, Bacino = 1.12f, Cappotto = 0x3562a0, Pantaloni = 0x39342e, Falcata = .8f, Apertura = 12 },
        ["bimbo3"] = new Aspetto { Gambe = .85f, Statura = .76f, Capelli = Capelli.Corti, Chioma = 0x6a4a26, Larga = 1.07f, Lunga = 1.0f, Spalle = .88f, ColloW = .11f, Collo = -.005f,
            Naso = Naso.Lungo, NasoG = .7f, Soprac = .01f, AngSoprac = 8, OcchioG = 1.22f, Pelle = 0xe0b08a, Curva = 5, Cappotto = 0x8a3a2a, Pantaloni = 0x2b3346, Falcata = 1.1f },
        ["bimbo4"] = new Aspetto { Gambe = .86f, Statura = .73f, Capelli = Capelli.Trecce, Chioma = 0x8a5a28, Larga = .97f, Lunga = 1.0f, Mento = .2f, Naso = Naso.Dritto, NasoG = .65f,
            OcchioG = 1.15f, AngSoprac = 1, BoccaW = .058f, Sorriso = .5f, Pelle = 0xdca884, Cappotto = 0x4c7a78, Pantaloni = 0x8a2f38, Ritmo = .7f },
    };

    public static Aspetto Per(string id, bool bambino = false)
        => tabella.TryGetValue(id, out var a) ? a : tabella[bambino ? "bimbo3" : "mimmo"];

    public static IEnumerable<string> Tutti => tabella.Keys;
}
