using System;
using System.Collections.Generic;

// Dai dati di Aspetto ai pezzi di una figura. Niente UnityEngine: la usa anche tools/Anteprima.
// Giunti: busto, testa, occhio0/1, braccio0/1, gomito0/1, polso0/1, dita0/1, anca0/1, ginocchio0/1, caviglia0/1
// (0 = sinistra). Quelli con la ~ li legge Tessuto, che cuce busto, collo, braccia, gambe e gonne.
public readonly struct Pezzo
{
    public readonly string Giunto, Nome;
    public readonly int Colore, Rastremazione;
    public readonly float X, Y, Z, W, H, D, Rx, Ry, Rz;
    public Pezzo(string giunto, string nome, int colore, float x, float y, float z, float w, float h, float d, int t, float rx, float ry, float rz)
    { Giunto = giunto; Nome = nome; Colore = colore; X = x; Y = y; Z = z; W = w; H = h; D = d; Rastremazione = t; Rx = rx; Ry = ry; Rz = rz; }
}

public static class Sagoma
{
    // lati del prisma: i pezzi piccoli ne hanno meno (triangoli contati)
    public static int Lati(float w, float h, float d)
    {
        float m = Math.Max(w, Math.Max(h, d));
        return m < .035f ? 5 : m < .085f ? 7 : 12;
    }

    public static float SpallaX(Aspetto a) => Math.Min(.226f * a.Spalle, .245f);
    public static float AncaX(Aspetto a) => .103f * (.5f + .5f * a.Bacino);

    static int Scuro(int c, float k)
        => (int)((c >> 16 & 255) * k) << 16 | (int)((c >> 8 & 255) * k) << 8 | (int)((c & 255) * k);
    public static List<Pezzo> Pezzi(string id, bool bambino)
    {
        var a = Aspetto.Per(id, bambino);
        var l = new List<Pezzo>(96);
        void P(string g, string n, int c, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0)
            => l.Add(new Pezzo(g, n, c, x, y, z, w, h, d, t, rx, ry, rz));
        Corpo(a, P);
        Vestiti(id, a, P);
        return l;
    }

    delegate void Metti(string g, string n, int c, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0);

    static void Corpo(Aspetto a, Metti P)
    {
        // mani e scarpe le modella Tessuto: qui restano nome, colore e misura
        for (int i = 0; i < 2; i++)
        {
            P("~mano", "Mano", a.Pelle, 0, 0, 0, .5f + .5f * a.Spalle, 1, 1);
            P("~scarpa", "Scarpa", a.Scarpe, 0, 0, 0, .155f, .13f, .277f);
        }
    }

    // Vestiti del Natale 1996 e l'oggetto che racconta ognuno.
    static void Vestiti(string id, Aspetto a, Metti P)
    {
        float s = a.Spalle, fronte = .135f + (a.Pancia > 0 ? .115f * a.Pancia : 0);
        const int oro = 0xc9a44c, ferro = 0x2c2c30, lana = 0xeee0bf, grembiule = 0xcdbb99;
        void B(string n, int c, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0)
            => P("busto", n, c, x, y, z, w, h, d, t, rx, ry, rz);
        void T(string n, int c, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0)
            => P("testa", n, c, x, y, z, w, h, d, t, rx, ry, rz);
        void Colletto(int c) => B("Colletto", c, 0, .525f, 0, .26f, .07f, .23f, -28);
        void Bottoni(int c, float x = 0) { for (int i = 0; i < 4; i++) B("Bottone", c, x, .13f + .1f * i, fronte, .024f, .024f, .014f); }
        void Sciarpa(int c)
        {
            B("Sciarpa", c, 0, .535f + a.Collo * .5f, .005f, a.ColloW + .1f, .075f, a.ColloW + .11f);
            B("Sciarpa", c, .065f, .37f, .138f, .082f, .29f, .03f, 0, 0, 0, 5);
        }
        // gonne, falde e tonache: cima (Y), lunghezza, larghezza e profondità dell'orlo
        void Telo(string n, int c, float cima, float lungo, float largo, float fondo) => P("~gonna", n, c, 0, cima, 0, largo, lungo, fondo);
        void Gonna(float giu, float largo, int c) => Telo("Gonna", c, .09f, giu, largo * a.Bacino, .33f);
        // fino a "orlo" sotto il ginocchio
        void Lunga(string n, int c, float orlo) => Telo(n, c, .09f, .07f + .415f * a.Gambe + orlo, .41f * a.Bacino, .32f);
        void Falde(int c, float giu = .24f) => Telo("Falda", c, .08f, .06f + giu * .9f, .39f * a.Bacino, .29f);
        void Grembiule(int c, float y = .02f, float h = .66f)
        {
            float z = a.Pancia > .7f ? .262f : .118f + .07f * a.Pancia;
            B("Grembiule", c, 0, y, z, .35f * a.Bacino, h, .07f, -30);
            B("Laccio", c, -.085f, .44f, .135f, .022f, .17f, .014f); B("Laccio", c, .085f, .44f, .135f, .022f, .17f, .014f);
        }
        void Polso(int lato, int c) => P("polso" + lato, "Orologio", c, 0, .022f, 0, .102f * (.5f + .5f * s), .022f, .118f * (.5f + .5f * s));
        void Fede() => P("dita0", "Fede", oro, 0, -.016f, -.0105f, .026f, .008f, .025f);
        void Maniche() => P("~maniche", "Pelle nuda", a.Pelle, 0, 0, 0, .1f, .1f, .1f);
        void Stivali() => P("~stivali", "Stivale", a.Scarpe, 0, 0, 0, .1f, .1f, .1f);
        void Coste(int c) { for (int i = -2; i <= 2; i++) B("Costa", c, i * .058f * s, .34f, .132f, .016f, .34f, .014f); }

        switch (id)
        {
            case "protagonista":
                Colletto(lana); Grembiule(grembiule); Coste(Scuro(a.Cappotto, .82f));
                B("Pettorina", grembiule, 0, .36f, .137f, .22f, .19f, .03f);
                B("Tasca", 0xb3a080, 0, -.08f, .172f, .2f, .11f, .014f);
                Fede();
                break;
            case "figlia":
                Colletto(lana); Gonna(.4f, .42f, a.Cappotto); Bottoni(0xe8d9a8);
                for (int i = 0; i < 2; i++) { P("ginocchio" + i, "Risvolto calza", 0xa3262c, 0, -.26f, 0, .156f, .03f, .163f); }

                break;
            case "anna":
                Colletto(lana); Gonna(.52f, .5f, a.Cappotto); Fede();
                // fiori sparsi sulla stoffa, mai in fila e mai uno sull'altro
                float[] fx = { -.135f, .03f, .15f, -.055f, .095f, -.16f, -.01f, .13f, -.095f, .06f, -.1f, .08f };
                float[] fy = { -.36f, -.31f, -.38f, -.22f, -.185f, -.13f, -.07f, -.055f, .04f, .115f, .27f, .33f };
                for (int i = 0; i < 12; i++)
                {
                    int petali = i % 3 == 1 ? 0xe89aa0 : 0xf3e3b0;
                    float g = .034f + .006f * (i % 3 == 0 ? 1 : 0);
                    B("Fiore", petali, fx[i], fy[i], .17f, g, g, .012f, 0, 0, 0, 23 * i);
                    B("Cuore", i % 3 == 1 ? 0xf3e3b0 : 0xb5563f, fx[i], fy[i], .175f, g * .34f, g * .34f, .012f);
                    if (i < 8) B("Fiore", i % 2 == 0 ? 0xf3e3b0 : 0xe89aa0, fx[i] * .8f - .02f, fy[i] + .03f, -.17f, g, g, .012f, 0, 0, 0, 40 * i);
                }
                B("Scialle", 0xd79a3c, 0, .42f, -.015f, .47f, .13f, .31f, -30); B("Scialle", 0xd79a3c, 0, .3f, -.15f, .28f, .3f, .05f, 60);

                break;
            case "parroco":
                Lunga("Tonaca", a.Cappotto, .39f);
                B("Colletto", a.Cappotto, 0, .535f, 0, .2f, .07f, .19f); B("Collarino", 0xf4f1e8, 0, .545f, .088f, .06f, .034f, .02f);
                for (int i = 0; i < 9; i++) B("Bottone", 0x55555e, 0, -.35f + .1f * i, i < 4 ? .17f : fronte, .016f, .022f, .012f);
                B("Fascia", 0x101014, 0, .06f, 0, .37f + .1f * a.Pancia, .06f, .31f);
                B("Catena", 0x8a8d90, 0, .4f, fronte, .01f, .17f, .01f); B("Croce", oro, 0, .28f, fronte + .012f, .018f, .085f, .012f); B("Croce", oro, 0, .295f, fronte + .012f, .05f, .018f, .012f);
                break;
            case "barista":
                Colletto(0xf1ede0); Polso(0, ferro);
                for (int i = -1; i <= 1; i += 2) B("Gilet", a.Sotto, i * .105f * s, .29f, .02f, .17f * s, .47f, .25f, 14);
                Bottoni(oro, .045f);
                B("Papillon", 0x7a1f26, -.028f, .505f, .12f, .05f, .036f, .025f, -30, 0, 0, 90); B("Papillon", 0x7a1f26, .028f, .505f, .12f, .05f, .036f, .025f, 30, 0, 0, 90);
                B("Strofinaccio", 0xe9e2cc, -.17f, .535f, 0, .11f, .035f, .28f); B("Strofinaccio", 0xe9e2cc, -.17f, .38f, .145f, .1f, .28f, .025f);
                B("Riga", 0xa8403a, -.17f, .28f, .16f, .102f, .022f, .012f);
                Grembiule(0x2e2a2c, -.16f, .34f);
                break;
            case "macellaio":
                Colletto(a.Cappotto); Maniche(); Stivali(); Polso(0, ferro); Fede();
                Grembiule(0xe6e0d0);
                for (int i = -2; i <= 2; i++) B("Riga", 0x9a3b36, i * .062f, .05f, .166f, .016f, .5f, .012f);
                B("Pettorina", 0xe6e0d0, 0, .37f, .15f, .25f, .2f, .03f);
                B("Macchia", 0x8a2a24, .08f, .13f, .178f, .07f, .09f, .012f); B("Macchia", 0x8a2a24, -.05f, -.12f, .178f, .045f, .05f, .012f);
                B("Canovaccio", 0xd9d2bd, -.21f, -.03f, .1f, .09f, .27f, .05f, 24);
                break;
            case "fioraia":
                Sciarpa(a.Sotto); Gonna(.44f, .46f, a.Pantaloni); Bottoni(lana); Fede();
                for (int i = 0; i < 2; i++) { B("Guanto", 0xd9b23a, .12f + .06f * i, .09f, .2f - .02f * i, .05f, .12f, .03f, -20, 0, 0, -12 - 18 * i); }
                B("Tasca", Scuro(a.Cappotto, .75f), .15f, .01f, .19f, .14f, .11f, .03f);

                break;
            case "oste":
                Colletto(a.Sotto); Coste(Scuro(a.Cappotto, .75f)); Fede(); Maniche();
                Grembiule(grembiule, -.08f, .42f);
                B("Cintura", 0x3a2c1c, 0, .1f, .045f, .47f, .06f, .39f);
                B("Macchia", 0x7a2a30, -.07f, -.06f, .305f, .09f, .11f, .012f); B("Macchia", 0x8a6a2a, .09f, -.17f, .31f, .06f, .05f, .012f);
                break;
            case "vecchia":
                Lunga("Gonna", a.Cappotto, .22f); Fede();
                B("Scialle", 0x17151a, 0, .43f, -.01f, .46f, .17f, .32f, -34); B("Scialle", 0x17151a, 0, .28f, -.15f, .28f, .3f, .08f, 60);
                B("Nodo", 0x17151a, 0, .39f, .14f, .055f, .05f, .03f);
                for (int i = 0; i < 6; i++) B("Rosario", 0xb69765, (i < 3 ? -1 : 1) * (.07f - .02f * (i % 3)), .33f - .045f * (i % 3), .155f, .018f, .018f, .018f);
                break;
            case "vittorio":
                Falde(a.Cappotto, .26f); Stivali(); Polso(0, 0x14140f);
                B("Colletto", Scuro(a.Cappotto, .8f), 0, .535f, -.02f, .32f, .1f, .24f, -18);
                for (int i = -1; i <= 1; i += 2)
                {
                    B("Spallina", Scuro(a.Cappotto, .75f), i * .15f, .535f, 0, .13f, .035f, .11f);
                    B("Tasca", Scuro(a.Cappotto, .8f), i * .105f, .35f, .128f, .12f, .1f, .03f);
                    B("Tasca", Scuro(a.Cappotto, .8f), i * .11f, .06f, .128f, .13f, .13f, .03f);
                    B("Cuffia", 0x141414, i * .112f, .52f, .12f, .095f, .095f, .06f); B("Imbottitura", 0x6a6a6e, i * .112f, .52f, .155f, .055f, .055f, .02f);
                    B("Archetto", ferro, i * .11f, .575f, .02f, .025f, .025f, .2f);
                }
                B("Archetto", ferro, 0, .575f, -.085f, .22f, .028f, .028f);
                B("Toppa", 0x8a7a4a, .17f * s, .42f, .12f, .05f, .05f, .012f);
                break;
            case "lucia":
                Falde(a.Cappotto, .34f); Polso(0, oro); Bottoni(0x1c2a33, .04f);
                B("Foulard", 0xb23a3a, 0, .535f + a.Collo * .5f, .005f, .19f, .055f, .19f);
                B("Foulard", 0xb23a3a, .02f, .46f, .125f, .1f, .12f, .03f, -80); B("Nodo", 0x8a2a2c, 0, .515f, .11f, .05f, .045f, .04f);
                B("Registro", 0x6a2a24, -.19f, .08f, .06f, .04f, .22f, .16f);
                break;
            case "salvatore":
                Colletto(a.Sotto); Falde(a.Cappotto, .2f); Stivali(); Fede();
                for (int i = -1; i <= 1; i += 2) B("Gilet", 0x6a5236, i * .09f, .3f, .022f, .15f, .42f, .25f, 14);
                B("Camicia", a.Sotto, 0, .36f, .126f, .06f, .26f, .02f, 40); Bottoni(0x2a1d10, .04f);
                P("~guanto", "Nocche", 0x86543b, 0, 0, 0, 1, 1, 1); // mani scure di terra e di vigna
                break;
            case "concetta":
                Colletto(a.Sotto); Gonna(.42f, .44f, a.Pantaloni); Fede(); Polso(0, oro);
                for (int i = -1; i <= 1; i += 2) B("Golfino", a.Sotto, i * .055f, .29f, .12f, .03f, .44f, .04f + .09f * a.Pancia);
                Bottoni(oro, .055f);
                for (int i = -4; i <= 4; i++) B("Collana", 0xe9dcc0, i * .026f, .485f + .006f * Math.Abs(i), .128f - .003f * Math.Abs(i), .024f, .024f, .024f);

                break;
            case "mimmo":
                Sciarpa(a.Sotto); Falde(a.Cappotto, .2f); Polso(0, 0xc8c8cc); Fede();
                B("Cerniera", 0xb8bcc0, 0, .19f, fronte + .004f, .012f, .32f, .012f);
                B("Tesserino", 0xd8d4c4, -.12f, .36f, .134f, .075f, .055f, .014f);
                break;
            case "rosa":
                Colletto(a.Sotto); Gonna(.46f, .45f, a.Pantaloni); Maniche(); Fede();
                Grembiule(a.Sotto, -.02f, .5f);
                for (int i = 0; i < 5; i++) B("Fiore", 0x7a4a6a, -.1f + .05f * i, -.14f + .09f * (i % 3), .162f, .026f, .026f, .012f);
                // metro da sarta al collo e farina sulle mani
                B("Metro", 0xe8c33a, 0, .545f, -.02f, .2f, .022f, .18f);
                for (int i = -1; i <= 1; i += 2)
                {
                    B("Metro", 0xe8c33a, i * .075f, .36f, .15f, .024f, .36f, .012f);
                    for (int k = 0; k < 4; k++) B("Tacca", ferro, i * .075f, .22f + .08f * k, .158f, .024f, .006f, .006f);
                }
                for (int i = 0; i < 2; i++) { P("polso" + i, "Farina", 0xf2ede2, 0, -.075f, .012f, .056f, .045f, .09f, 12); P("gomito" + i, "Farina", 0xf2ede2, .012f, -.15f, .066f, .05f, .05f, .02f); }
                B("Farina", 0xf2ede2, .07f, .02f, .166f, .06f, .045f, .01f);
                break;
            case "predicatore0":
                Colletto(a.Sotto); Falde(a.Cappotto, .3f); Polso(0, oro);
                B("Camicia", a.Sotto, 0, .39f, .13f, .12f, .24f, .03f, 50);
                B("Cravatta", 0x8fa8c8, 0, .36f, .153f, .042f, .25f, .014f, -30); B("Nodo", 0x8fa8c8, 0, .495f, .14f, .05f, .035f, .025f);
                for (int i = -1; i <= 1; i += 2) B("Risvolto", 0xf4ecd6, i * .085f, .4f, .137f, .06f, .24f, .02f, 30, 0, 0, -i * 16);
                B("Fazzoletto", 0xffffff, .13f, .39f, .134f, .06f, .025f, .016f);
                break;
            case "predicatore1":
                Gonna(.5f, .42f, a.Pantaloni); Falde(a.Cappotto, .34f);
                B("Collo pelliccia", 0xfaf6ec, 0, .525f, -.01f, .3f, .09f, .26f);
                for (int i = -4; i <= 4; i++) B("Collana", 0xfffaf0, i * .022f, .45f + .007f * Math.Abs(i), .147f, .022f, .022f, .022f);
                B("Spilla", oro, .11f, .4f, .137f, .045f, .045f, .016f);
                P("~guanto", "Guanto", 0xe8dcc4, 0, 0, 0, 1, 1, 1);

                break;
            case "agente1":
            case "agente2":
                Colletto(a.Sotto); Falde(a.Cappotto, .2f); Stivali(); Polso(0, ferro); if (id == "agente1") Fede();
                B("Cinturone", 0xe8e4d8, 0, .08f, .005f, .37f * a.Bacino + .11f * a.Pancia, .055f, .27f + .13f * a.Pancia);
                B("Tracolla", 0xe8e4d8, .02f, .31f, fronte, .035f, .46f, .014f, 0, 0, 0, -36); B("Cravatta", 0x14181f, 0, .43f, .132f, .04f, .15f, .014f);
                break;
            case "bimbo0": // maglione a righe e ginocchia sbucciate
                Colletto(lana); for (int i = 0; i < 3; i++) B("Riga", lana, 0, .2f + .11f * i, .004f, .435f * s, .035f, .275f, 6);
                Sciarpa(0xb23a3a); break;
            case "bimbo1":
                Colletto(lana); Gonna(.36f, .44f, a.Cappotto); Bottoni(0x6a3050); Sciarpa(0x6a3050); break;
            case "bimbo2": // il più piccolo, imbottito
                Colletto(lana); Falde(a.Cappotto, .26f); Sciarpa(0xd8c23a);
                break;
            case "bimbo3": // maglia troppo grande e occhiali
                Colletto(lana); Coste(lana); break;
            case "bimbo4":
                Colletto(lana); Gonna(.38f, .42f, a.Pantaloni); Bottoni(lana); break;
            default:
                Colletto(lana); Bottoni(0xb69765); break;
        }
    }
}
