using System;
using System.Collections.Generic;

// Dai dati di Aspetto ai pezzi di una figura. Niente UnityEngine: la usa anche tools/Anteprima.
// Giunti: busto, testa, occhio0/1, braccio0/1, gomito0/1, anca0/1, ginocchio0/1 (0 = sinistra).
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
    static int Misto(int a, int b, float k)
    {
        int C(int s) => (int)((a >> s & 255) * (1 - k) + (b >> s & 255) * k);
        return C(16) << 16 | C(8) << 8 | C(0);
    }

    public static List<Pezzo> Pezzi(string id, bool bambino)
    {
        var a = Aspetto.Per(id, bambino);
        var l = new List<Pezzo>(96);
        void P(string g, string n, int c, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0)
            => l.Add(new Pezzo(g, n, c, x, y, z, w, h, d, t, rx, ry, rz));
        Corpo(a, P);
        Viso(a, P);
        Chioma(a, P);
        Vestiti(id, a, P);
        return l;
    }

    delegate void Metti(string g, string n, int c, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0);

    static void Corpo(Aspetto a, Metti P)
    {
        float s = a.Spalle;
        P("busto", "Cardigan", a.Cappotto, 0, .34f, 0, .432f * s, .43f, .26f, 24);
        P("busto", "Cardigan", a.Cappotto, 0, .07f, 0, .34f * a.Bacino, .24f, .24f, -6);
        if (a.Pancia > 0)
            P("busto", "Cardigan", a.Cappotto, 0, .13f, .03f + .045f * a.Pancia, .3f + .22f * a.Pancia, .26f + .08f * a.Pancia, .2f + .09f * a.Pancia);
        if (a.Petto > 3) P("busto", "Cardigan", a.Cappotto, 0, .37f, .045f, .33f * s, .2f, .19f);
        if (a.Curva > 10) P("busto", "Cardigan", a.Cappotto, 0, .39f, -.07f, .33f, .27f, .2f);
        P("busto", "Collo", a.Pelle, 0, .57f + a.Collo * .5f, 0, a.ColloW, .158f + a.Collo, a.ColloW);
        for (int i = 0; i < 2; i++)
        {
            int lato = i * 2 - 1;
            float grosso = .5f + .5f * s;
            P("braccio" + i, "Manica", a.Cappotto, 0, -.135f, 0, .132f * grosso * s, .34f, .164f * grosso, 20);
            string g = "gomito" + i;
            P(g, "Avambraccio", a.Cappotto, 0, -.105f, 0, .12f * grosso, .25f, .146f * grosso, 20);
            P(g, "Polsino", a.Sotto, 0, -.206f, 0, .117f * grosso, .045f, .13f * grosso);
            P(g, "Mano", a.Pelle, 0, -.284f, .013f, .094f * grosso, .142f, .111f, 22);
            P(g, "Pollice", a.Pelle, -lato * .048f * grosso, -.262f, .04f, .03f, .07f, .034f, 0, -20);
            float k0 = a.Gambe;
            P("anca" + i, "Pantaloni", a.Pantaloni, 0, -.2f * k0, 0, .19f * (.4f + .6f * a.Bacino), .496f * k0, .209f, 20);
            string k = "ginocchio" + i;
            P(k, "Gamba", a.Pantaloni, 0, -.19f * k0, 0, .147f * grosso, .43f * k0, .154f, 24);
            P(k, "Scarpa", a.Scarpe, 0, -.43f * k0, .045f, .155f, .13f, .277f);
        }
    }

    static void Viso(Aspetto a, Metti P)
    {
        int ombra = Scuro(a.Pelle, .8f);
        P("testa", "Viso", a.Pelle, 0, .155f, 0, .25f, .272f, .231f, 14);
        // mascella e mento danno il profilo del volto
        P("testa", "Mascella", a.Pelle, 0, .062f, .012f, a.Mascella, .095f, .19f, 26);
        if (a.Mento > 0) P("testa", "Mento", a.Pelle, 0, .034f, .045f + .022f * a.Mento, .09f + .025f * a.Mento, .05f, .08f + .02f * a.Mento, 30);
        if (a.DoppioMento > 0) P("testa", "Doppio mento", a.Pelle, 0, .005f, .035f, .17f, .065f * a.DoppioMento, .13f);
        for (int i = 0; i < 2; i++)
        {
            int lato = i * 2 - 1;
            if (a.Zigomi > 0) P("testa", "Zigomo", a.Pelle, lato * .092f, .108f, .036f, .046f + .016f * a.Zigomi, .034f, .08f);
            if (a.Guance > 0) P("testa", "Guancia", a.Rosso > 0 ? Misto(a.Pelle, 0xb8453c, .22f) : a.Pelle, lato * .062f, .083f, .056f, .09f + .02f * a.Guance, .08f, .085f + .012f * a.Guance);
            else if (a.Rosso > 0) P("testa", "Rossore", Misto(a.Pelle, 0xb8453c, .3f), lato * .075f, .095f, .112f, .045f, .03f, .01f);

            float ox = lato * a.Occhi, g = a.OcchioG;
            P("occhio" + i, "Sclera", 0xd6c4ae, 0, 0, 0, .037f * g, .018f * g, .013f);
            P("occhio" + i, "Iride", 0x251d1b, 0, 0, .007f, .017f * g, .018f * g, .008f);
            if (a.Palpebra > 0) P("testa", "Palpebra", Scuro(a.Pelle, .9f), ox, .142f + .012f * g - .006f * a.Palpebra, .115f, .046f * g, .009f + .006f * a.Palpebra, .012f);
            P("testa", "Sopracciglio", a.Chioma, ox, .166f, .115f, .052f, a.Soprac, .012f, 0, 0, 0, lato * a.AngSoprac);
            if (a.Occhiaie > 0) P("testa", "Occhiaia", Scuro(a.Pelle, .7f), ox, .122f, .114f, .04f, .007f, .006f);
            if (a.Rughe > 0) P("testa", "Piega", ombra, lato * .046f, .075f, .113f, .006f, .05f, .008f, 0, 0, 0, lato * 22);
            if (a.Rughe > 1)
            {
                P("testa", "Piega", ombra, lato * .092f, .138f, .112f, .026f, .004f, .006f, 0, 0, 0, lato * 20);
                P("testa", "Piega", ombra, lato * .09f, .126f, .112f, .024f, .004f, .006f, 0, 0, 0, -lato * 14);
                P("testa", "Piega", ombra, lato * .045f, .245f, .115f, .06f, .004f, .006f);
            }
            P("testa", "Orecchio", a.Pelle, lato * (.122f + a.Sventola), .125f, -.005f, .034f * a.Orecchie, .069f * a.Orecchie, .05f * a.Orecchie, 14, 0, lato * a.Sventola * 1500);
            if (a.Sorriso > 0) P("testa", "Angolo", a.Labbra, lato * (a.BoccaW * .5f), .061f + .006f * a.Sorriso, .111f, .022f, .008f, .012f, 0, 0, 0, lato * 35 * a.Sorriso);
        }
        float n = a.NasoG;
        switch (a.Naso)
        {
            case Naso.Dritto: P("testa", "Naso", ombra, 0, .115f, .12f, .036f * n, .078f * n, .048f * n, -44); break;
            case Naso.Aquilino:
                P("testa", "Naso", ombra, 0, .166f - .035f * n - .004f, .122f, .032f * n, .07f * n, .045f * n, 0, -22);
                P("testa", "Naso", ombra, 0, .103f, .128f, .036f * n, .035f * n, .045f * n, 0, 30);
                break;
            case Naso.Patata:
                P("testa", "Naso", ombra, 0, .13f, .115f, .025f * n, .05f * n, .032f * n);
                P("testa", "Naso", Misto(ombra, 0xb8553c, a.Rosso > 0 ? .25f : 0), 0, .102f, .128f, .062f * n, .048f * n, .055f * n);
                break;
            case Naso.Insu:
                P("testa", "Naso", ombra, 0, .118f, .116f, .03f * n, .05f * n, .032f * n);
                P("testa", "Naso", ombra, 0, .104f, .128f, .036f * n, .03f * n, .04f * n, 0, -30);
                break;
            case Naso.Lungo: P("testa", "Naso", ombra, 0, .106f, .127f, .03f * n, .098f * n, .058f * n, -50, -8); break;
            case Naso.Largo:
                P("testa", "Naso", ombra, 0, .12f, .116f, .038f * n, .062f * n, .035f * n);
                P("testa", "Naso", ombra, 0, .098f, .12f, .078f * n, .03f * n, .045f * n);
                break;
            case Naso.Adunco:
                P("testa", "Naso", ombra, 0, .122f, .126f, .032f * n, .07f * n, .058f * n, -20, -15);
                P("testa", "Naso", ombra, 0, .09f, .14f, .028f * n, .04f * n, .03f * n, 0, 25);
                break;
        }
        P("testa", "Labbra", a.Labbra, 0, .061f, .109f, a.BoccaW, .01f, .012f);
        int pelo = a.Chioma;
        switch (a.Barba)
        {
            case Barba.Ricrescita:
                int r = Misto(a.Pelle, pelo, .35f);
                P("testa", "Barba", r, 0, .03f, .025f, a.Mascella + .008f, .045f, .2f, 20);
                P("testa", "Barba", r, 0, .083f, .108f, .08f, .014f, .01f);
                break;
            case Barba.Corta:
                P("testa", "Barba", pelo, 0, .028f, .025f, a.Mascella + .018f, .065f, .205f, 20);
                P("testa", "Barba", pelo, 0, .08f, .113f, .085f, .018f, .016f);
                for (int i = -1; i <= 1; i += 2) P("testa", "Basetta", pelo, i * .118f, .09f, .02f, .025f, .1f, .07f);
                break;
            case Barba.Baffi:
                for (int i = -1; i <= 1; i += 2) P("testa", "Baffi", pelo, i * .028f, .076f, .118f, .062f, .024f, .022f, 0, 0, 0, -i * 14);
                break;
            case Barba.Baffetti: P("testa", "Baffi", pelo, 0, .075f, .114f, .062f, .008f, .01f); break;
            case Barba.Manubrio:
                for (int i = -1; i <= 1; i += 2)
                {
                    P("testa", "Baffi", pelo, i * .04f, .075f, .118f, .085f, .03f, .026f, 0, 0, 0, -i * 8);
                    P("testa", "Baffi", pelo, i * .085f, .088f, .108f, .025f, .045f, .022f, 0, 0, 0, -i * 30);
                }
                break;
        }
    }

    // Niente capelli davanti alla fronte tra y .168 e .216: lì c'è il segno.
    static void Chioma(Aspetto a, Metti P)
    {
        int c = a.Chioma;
        void T(string n, float x, float y, float z, float w, float h, float d, int t = 0, float rx = 0, float ry = 0, float rz = 0)
            => P("testa", n, c, x, y, z, w, h, d, t, rx, ry, rz);
        void Lati(float y, float h, float z, float d, float x = .122f)
        { T("Tempia", -x, y, z, .034f, h, d); T("Tempia", x, y, z, .034f, h, d); }
        void Calotta() { T("Capelli", 0, .285f, -.018f, .27f, .085f, .25f, -20); T("Nuca", 0, .18f, -.095f, .265f, .19f, .1f); }
        void Ciuffi(float raggio, float dim, int righe)
        {
            for (int r = 0; r < righe; r++)
            {
                int quanti = r == 0 ? 8 : r == 1 ? 7 : 4;
                for (int i = 0; i < quanti; i++)
                {
                    float ang = r == 2 ? i * 1.5708f + .78f : (i + (r == 0 ? .5f : 0)) * 6.2832f / quanti;
                    float giro = r == 2 ? raggio * .5f : raggio;
                    float x = (float)Math.Sin(ang) * giro, z = (float)Math.Cos(ang) * giro - .02f;
                    float y = r == 0 ? .19f : r == 1 ? .27f : .32f;
                    if (z > .06f && y < .26f) { y = .265f; z = .08f; } // davanti restano sopra la fronte
                    T("Riccio", x, y, z, dim, dim * .9f, dim, 0, (i * 37 + r * 11) % 50 - 25, 0, (i * 53 + r * 29) % 60 - 30);
                }
            }
        }
        switch (a.Capelli)
        {
            case Capelli.Corti: Calotta(); Lati(.2f, .1f, -.02f, .13f); T("Ciuffo", .02f, .268f, .06f, .2f, .06f, .09f, -20, 0, 0, -4); break;
            case Capelli.Stempiato:
                T("Capelli", 0, .28f, -.045f, .262f, .075f, .2f, -20); T("Nuca", 0, .17f, -.095f, .265f, .18f, .1f);
                T("Ciuffo", 0, .288f, .075f, .07f, .035f, .07f); Lati(.19f, .12f, -.02f, .13f);
                break;
            case Capelli.Riporto:
                T("Nuca", 0, .17f, -.095f, .265f, .17f, .1f); Lati(.19f, .13f, -.02f, .14f);
                for (int i = 0; i < 4; i++) T("Riporto", .005f, .288f, .05f - .036f * i, .175f, .012f, .018f, 0, 0, 8, 4);
                break;
            case Capelli.Pelato:
                T("Nuca", 0, .15f, -.098f, .268f, .12f, .095f); Lati(.165f, .09f, -.035f, .12f, .124f);
                break;
            case Capelli.Rasati:
                P("testa", "Capelli", Misto(a.Pelle, c, .65f), 0, .278f, -.012f, .262f, .055f, .245f, -20);
                P("testa", "Nuca", Misto(a.Pelle, c, .65f), 0, .19f, -.085f, .258f, .15f, .09f);
                break;
            case Capelli.Chignon:
                Calotta(); Lati(.19f, .14f, -.025f, .12f); T("Chignon", 0, .2f, -.17f, .15f, .14f, .12f);
                T("Ciuffo", -.055f, .264f, .068f, .14f, .058f, .085f, 0, 0, 0, 8); T("Ciuffo", .055f, .264f, .068f, .14f, .058f, .085f, 0, 0, 0, -8);
                break;
            case Capelli.Raccolto:
                Calotta(); Lati(.2f, .13f, -.025f, .13f); T("Volume", 0, .322f, -.02f, .25f, .11f, .23f, -55); T("Chignon", 0, .29f, -.13f, .14f, .13f, .13f);
                break;
            case Capelli.Crocchia:
                T("Capelli", 0, .277f, -.025f, .255f, .055f, .235f, -45); T("Nuca", 0, .19f, -.095f, .255f, .15f, .095f);
                T("Legatura", 0, .305f, -.035f, .13f, .045f, .13f); T("Crocchia", 0, .34f, -.045f, .175f, .1f, .16f, -20, -12);
                T("Crocchia", .015f, .395f, -.05f, .1f, .045f, .095f, -30, 0, 0, -10);
                T("Ciocca", -.128f, .15f, .045f, .022f, .17f, .025f, -25, 0, 0, -7); T("Ciocca", .132f, .175f, .03f, .02f, .12f, .022f, -25, 0, 0, 10);
                Lati(.215f, .08f, -.03f, .12f);
                break;
            case Capelli.Ricci: Calotta(); Ciuffi(.135f, .098f, 3); break;
            case Capelli.Permanente:
                T("Capelli", 0, .3f, -.025f, .32f, .13f, .29f); T("Nuca", 0, .18f, -.085f, .34f, .22f, .15f);
                Ciuffi(.15f, .09f, 3);
                break;
            case Capelli.Caschetto:
                Calotta(); Lati(.14f, .24f, -.015f, .15f, .132f); T("Nuca", 0, .14f, -.085f, .29f, .23f, .12f);
                T("Ciuffo", -.04f, .268f, .09f, .2f, .048f, .07f, 0, 0, 0, 9);
                break;
            case Capelli.Lunghi:
                Calotta(); Lati(.15f, .24f, -.035f, .13f, .128f); T("Nuca", 0, .09f, -.1f, .24f, .24f, .09f);
                T("Ciuffo", -.07f, .285f, .08f, .08f, .06f, .08f, 0, 0, 0, 30); T("Ciuffo", .05f, .305f, .03f, .09f, .07f, .09f, 0, 0, 0, -25);
                T("Ciuffo", .105f, .24f, .07f, .045f, .11f, .06f, 0, 0, 0, 18);
                break;
            case Capelli.Onde:
                Calotta(); Lati(.205f, .1f, -.02f, .15f); T("Onda", -.055f, .31f, .05f, .14f, .09f, .14f, -45, -10, 0, 24);
                T("Onda", .035f, .328f, .035f, .17f, .095f, .15f, -45, -6, 0, -8); T("Onda", .095f, .29f, .02f, .09f, .085f, .15f, -35, 0, 0, -38); T("Onda", 0, .22f, -.12f, .22f, .13f, .08f);
                break;
            case Capelli.Frangetta:
                Calotta(); Lati(.14f, .24f, -.025f, .14f, .128f); T("Nuca", 0, .11f, -.09f, .27f, .24f, .11f);
                T("Frangetta", 0, .252f, .1f, .235f, .065f, .045f);
                break;
            case Capelli.Trecce:
                Calotta(); Lati(.2f, .12f, -.02f, .13f);
                for (int i = -1; i <= 1; i += 2)
                {
                    for (int k = 0; k < 4; k++) T("Treccia", i * (.14f + .006f * k), .1f - .058f * k, -.055f, .07f - .008f * k, .072f, .07f - .008f * k);
                    P("testa", "Nastro", a.Cappotto, i * .164f, -.115f, -.055f, .062f, .03f, .062f);
                }
                break;
            case Capelli.Codini:
                Calotta(); Lati(.19f, .12f, -.02f, .13f);
                for (int i = -1; i <= 1; i += 2)
                {
                    T("Codino", i * .175f, .235f, -.04f, .095f, .12f, .095f, -30, 0, 0, i * 30);
                    P("testa", "Nastro", a.Cappotto, i * .14f, .268f, -.04f, .045f, .045f, .065f);
                }
                break;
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
        void Gonna(float giu, float largo, int c) => B("Gonna", c, 0, .09f - giu * .5f, (.09f - giu * .5f) * -(float)Math.Sin(a.Curva * .01745f), largo * a.Bacino, giu, .33f, -34, -a.Curva); // la gonna pende dritta anche se la schiena è curva
        // lembi sulle gambe fino a "orlo" sotto il ginocchio: piegano con anche e ginocchia
        void Lunga(string n, int c, float orlo)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = -(i * 2 - 1) * .05f; // i due lembi si sovrappongono: davanti è un telo solo
                P("anca" + i, n, c, x, -.21f, 0, .225f * a.Bacino, .49f, .27f, -4);
                P("ginocchio" + i, n, c, x, .04f - orlo * .5f, 0, .24f * a.Bacino, orlo + .08f, .255f, -8);
            }
        }
        void Falde(int c, float giu = .24f) => B("Falda", c, 0, .02f - giu * .4f, -.005f, .38f * a.Bacino, giu, .29f, -20);
        void Grembiule(int c, float y = .02f, float h = .66f)
        {
            float z = a.Pancia > .7f ? .262f : .118f + .07f * a.Pancia;
            B("Grembiule", c, 0, y, z, .35f * a.Bacino, h, .07f, -30);
            B("Laccio", c, -.085f, .44f, .135f, .022f, .17f, .014f); B("Laccio", c, .085f, .44f, .135f, .022f, .17f, .014f);
        }
        void Occhiali(int c)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * a.Occhi;
                T("Montatura", c, x, .162f, .127f, .062f, .006f, .006f); T("Montatura", c, x, .116f, .127f, .062f, .006f, .006f);
                T("Montatura", c, x - .031f, .139f, .127f, .006f, .05f, .006f); T("Montatura", c, x + .031f, .139f, .127f, .006f, .05f, .006f);
                T("Stanghetta", c, i * .128f, .142f, .055f, .006f, .006f, .14f);
            }
            T("Ponte", c, 0, .148f, .135f, .036f, .007f, .006f);
        }
        void Polso(int gomito, int c) => P("gomito" + gomito, "Orologio", c, 0, -.2f, 0, .132f * (.5f + .5f * s), .022f, .146f * (.5f + .5f * s));
        void Fede() => P("gomito0", "Fede", oro, 0, -.318f, .03f, .1f * (.5f + .5f * s), .012f, .09f);
        void Maniche() { for (int i = 0; i < 2; i++) { P("gomito" + i, "Pelle nuda", a.Pelle, 0, -.155f, 0, .122f * (.5f + .5f * s), .17f, .15f * (.5f + .5f * s), 14); P("gomito" + i, "Risvolto", a.Cappotto, 0, -.07f, 0, .15f, .055f, .17f); } }
        void Stivali() { for (int i = 0; i < 2; i++) P("ginocchio" + i, "Stivale", a.Scarpe, 0, -.36f, .005f, .17f, .17f, .18f, -8); }
        void Coste(int c) { for (int i = -2; i <= 2; i++) B("Costa", c, i * .058f * s, .34f, .132f, .016f, .34f, .014f); }

        switch (id)
        {
            case "protagonista":
                Colletto(lana); Grembiule(grembiule); Coste(Scuro(a.Cappotto, .82f));
                B("Pettorina", grembiule, 0, .36f, .137f, .22f, .19f, .03f);
                B("Tasca", 0xb3a080, 0, -.08f, .172f, .2f, .11f, .014f);
                T("Tempia", 0x8a8275, -.13f, .19f, -.012f, .026f, .09f, .11f); T("Tempia", 0x8a8275, .13f, .19f, -.012f, .026f, .09f, .11f);
                Fede();
                break;
            case "figlia":
                Colletto(lana); Gonna(.4f, .42f, a.Cappotto); Bottoni(0xe8d9a8);
                for (int i = 0; i < 2; i++) { P("ginocchio" + i, "Risvolto calza", 0xa3262c, 0, -.26f, 0, .156f, .03f, .163f); }
                T("Nastro", a.Cappotto, -.1f, .29f, .05f, .055f, .045f, .04f, 0, 0, 0, 25);
                break;
            case "anna":
                Colletto(lana); Gonna(.52f, .5f, a.Cappotto); Fede();
                for (int i = 0; i < 12; i++) B("Fiore", i % 2 == 0 ? 0xf3e3b0 : 0xe89aa0, -.13f + .087f * (i % 4), -.3f + .17f * (i / 4) + .05f * (i % 2), .175f - .012f * (i / 4), .028f, .028f, .012f);
                B("Scialle", 0xd79a3c, 0, .42f, -.015f, .47f, .13f, .31f, -30); B("Scialle", 0xd79a3c, 0, .3f, -.15f, .28f, .3f, .05f, 60);
                T("Orecchino", oro, -.128f, .075f, 0, .018f, .028f, .018f); T("Orecchino", oro, .128f, .075f, 0, .018f, .028f, .018f);
                break;
            case "parroco":
                B("Tonaca", a.Cappotto, 0, -.04f, 0, .37f, .26f, .295f, -8); Lunga("Tonaca", a.Cappotto, .39f);
                B("Colletto", a.Cappotto, 0, .535f, 0, .2f, .07f, .19f); B("Collarino", 0xf4f1e8, 0, .545f, .088f, .06f, .034f, .02f);
                for (int i = 0; i < 9; i++) B("Bottone", 0x55555e, 0, -.35f + .1f * i, i < 4 ? .17f : fronte, .016f, .022f, .012f);
                B("Fascia", 0x101014, 0, .06f, 0, .37f + .1f * a.Pancia, .06f, .31f);
                B("Catena", 0x8a8d90, 0, .4f, fronte, .01f, .17f, .01f); B("Croce", oro, 0, .28f, fronte + .012f, .018f, .085f, .012f); B("Croce", oro, 0, .295f, fronte + .012f, .05f, .018f, .012f);
                Occhiali(0x6b5a3a);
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
                T("Fiore", 0xe8c33a, .13f, .26f, .06f, .05f, .05f, .04f); T("Orecchino", oro, -.128f, .07f, 0, .02f, .035f, .02f);
                break;
            case "oste":
                Colletto(a.Sotto); Coste(Scuro(a.Cappotto, .75f)); Fede(); Maniche();
                Grembiule(grembiule, -.08f, .42f);
                B("Cintura", 0x3a2c1c, 0, .1f, .045f, .47f, .06f, .39f);
                B("Macchia", 0x7a2a30, -.07f, -.06f, .305f, .09f, .11f, .012f); B("Macchia", 0x8a6a2a, .09f, -.17f, .31f, .06f, .05f, .012f);
                break;
            case "vecchia":
                B("Gonna", a.Cappotto, 0, -.04f, -.02f, .39f * a.Bacino, .26f, .3f, -10); Lunga("Gonna", a.Cappotto, .22f); Fede();
                B("Scialle", 0x17151a, 0, .43f, -.01f, .46f, .17f, .32f, -34); B("Scialle", 0x17151a, 0, .28f, -.15f, .28f, .3f, .08f, 60);
                B("Nodo", 0x17151a, 0, .39f, .14f, .055f, .05f, .03f);
                for (int i = 0; i < 6; i++) B("Rosario", 0xb69765, (i < 3 ? -1 : 1) * (.07f - .02f * (i % 3)), .33f - .045f * (i % 3), .155f, .018f, .018f, .018f);
                // fazzoletto annodato sotto il mento, tirato indietro
                T("Fazzoletto", 0x1c191e, 0, .292f, -.04f, .29f, .09f, .23f, -24); T("Fazzoletto", 0x1c191e, 0, .17f, -.1f, .29f, .25f, .1f, -10);
                for (int i = -1; i <= 1; i += 2) T("Fazzoletto", 0x1c191e, i * .132f, .13f, -.025f, .045f, .25f, .14f);
                T("Nodo", 0x1c191e, 0, -.022f, .05f, .07f, .03f, .045f);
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
                Occhiali(0x5a1f1c);
                break;
            case "salvatore":
                Colletto(a.Sotto); Falde(a.Cappotto, .2f); Stivali(); Fede();
                for (int i = -1; i <= 1; i += 2) B("Gilet", 0x6a5236, i * .09f, .3f, .022f, .15f, .42f, .25f, 14);
                B("Camicia", a.Sotto, 0, .36f, .126f, .06f, .26f, .02f, 40); Bottoni(0x2a1d10, .04f);
                // mani grandi, scure di terra e di vigna
                for (int i = 0; i < 2; i++) P("gomito" + i, "Nocche", 0x7a4a34, 0, -.305f, .018f, .114f, .11f, .125f, 16);
                // coppola spinta indietro, la fronte resta scoperta
                T("Coppola", 0x4a4438, 0, .316f, -.04f, .3f, .075f, .29f, -30, -10); T("Visiera", 0x3a352c, 0, .295f, .095f, .2f, .026f, .09f, 0, -14);
                break;
            case "concetta":
                Colletto(a.Sotto); Gonna(.42f, .44f, a.Pantaloni); Fede(); Polso(0, oro);
                for (int i = -1; i <= 1; i += 2) B("Golfino", a.Sotto, i * .055f, .29f, .12f, .03f, .44f, .04f + .09f * a.Pancia);
                Bottoni(oro, .055f);
                for (int i = -4; i <= 4; i++) B("Collana", 0xe9dcc0, i * .026f, .485f + .006f * Math.Abs(i), .128f - .003f * Math.Abs(i), .024f, .024f, .024f);
                T("Orecchino", oro, -.13f, .072f, 0, .03f, .03f, .02f); T("Orecchino", oro, .13f, .072f, 0, .03f, .03f, .02f);
                break;
            case "mimmo":
                Sciarpa(a.Sotto); Falde(a.Cappotto, .2f); Polso(0, 0xc8c8cc); Fede();
                B("Cerniera", 0xb8bcc0, 0, .19f, fronte + .004f, .012f, .32f, .012f);
                B("Tesserino", 0xd8d4c4, -.12f, .36f, .134f, .075f, .055f, .014f);
                // berretto da autista, calzato indietro
                T("Berretto", 0x1f3350, 0, .318f, -.04f, .285f, .065f, .27f, 24, -8); T("Fascia berretto", 0x14181f, 0, .292f, -.035f, .288f, .035f, .262f);
                T("Visiera", 0x0e0e10, 0, .283f, .11f, .19f, .018f, .095f, 0, -12); T("Fregio", oro, 0, .308f, .1f, .045f, .03f, .012f);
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
                for (int i = 0; i < 2; i++) { P("gomito" + i, "Farina", 0xf2ede2, 0, -.315f, .02f, .1f, .08f, .115f, 16); P("gomito" + i, "Farina", 0xf2ede2, .012f, -.15f, .066f, .05f, .05f, .02f); }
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
                for (int i = 0; i < 2; i++) P("gomito" + i, "Guanto", 0xe8dcc4, 0, -.29f, .014f, .098f, .14f, .115f, 22);
                T("Orecchino", 0xfffaf0, -.13f, .075f, 0, .028f, .028f, .028f); T("Orecchino", 0xfffaf0, .13f, .075f, 0, .028f, .028f, .028f);
                break;
            case "agente1":
            case "agente2":
                Colletto(a.Sotto); Falde(a.Cappotto, .2f); Stivali(); Polso(0, ferro); if (id == "agente1") Fede();
                float giu = id == "agente1" ? -.012f : 0;
                T("Berretto", a.Cappotto, 0, .325f + giu, -.035f, .3f, .07f, .28f, 28, -6); T("Fascia berretto", 0xe8e4d8, 0, .295f + giu, -.03f, .285f, .03f, .26f);
                T("Visiera", 0x0e0e10, 0, .284f + giu, .11f, .19f, .018f, .09f, 0, -14); T("Fregio", oro, 0, .318f + giu, .108f, .04f, .035f, .012f);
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
                T("Pompon", 0xd8c23a, 0, .39f, -.08f, .08f, .08f, .08f); T("Berretta", 0x3562a0, 0, .33f, -.06f, .25f, .08f, .2f, -30);
                break;
            case "bimbo3": // maglia troppo grande e occhiali
                Colletto(lana); Coste(lana); Occhiali(0x2a3a5a); break;
            case "bimbo4":
                Colletto(lana); Gonna(.38f, .42f, a.Pantaloni); Bottoni(lana); break;
            default:
                Colletto(lana); Bottoni(0xb69765); break;
        }
    }
}
