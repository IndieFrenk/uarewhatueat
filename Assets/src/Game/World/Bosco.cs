using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dove crescono le piante attorno al paese. Solo matematica (niente API native di Unity): si prova anche fuori dall'editor.
/// Seme fisso: stessa mappa a ogni avvio. Il disegno e' in Understory.cs, i modelli in design/modelli-3d/strumenti/bosco_v6.py.</summary>
public sealed class Bosco
{
    public struct Pianta { public float x, z, yaw, scala; public int tipo; }

    // indici in Nomi
    public const int Pino = 0, Faggio = 4, Abete = 7, Quercia = 10, Caduto = 13, Ceppo = 15, Secco = 17, Felce = 18, Erba = 21, Rovo = 23, Cespuglio = 25, Sasso = 27, Funghi = 29, Lettiera = 30;
    public static readonly string[] Nomi =
    {
        "pino0", "pino1", "pino2", "pino3", "faggio0", "faggio1", "faggio2", "abete0", "abete1", "abete2", "quercia0", "quercia1", "quercia2",
        "caduto0", "caduto1", "ceppo0", "ceppo1", "secco0",
        "felce0", "felce1", "felce2", "erba0", "erba1", "rovo0", "rovo1", "cespuglio0", "cespuglio1", "sasso0", "sasso1", "funghi0", "lettiera0", "lettiera1"
    };

    /// <summary>Il centro del paese (e la pineta dietro il chiosco) ha gia' i suoi alberi: qui non se ne aggiungono.</summary>
    public static readonly Rect Centro = Rect.MinMaxRect(-66, -101, 64, 16);

    readonly Dictionary<long, List<Vector3>> strade = new Dictionary<long, List<Vector3>>();
    readonly Dictionary<long, List<Vector4>> edifici = new Dictionary<long, List<Vector4>>();
    readonly List<Vector2[]> boschi, prati, acque;
    readonly Vector4[] pineta;
    readonly Func<Vector2, float, bool> sentiero;

    static long Chiave(float x, float z, float passo) => ((long)Mathf.FloorToInt(x / passo) << 32) ^ (uint)Mathf.FloorToInt(z / passo);

    static void Metti<T>(Dictionary<long, List<T>> d, long k, T v)
    {
        if (!d.TryGetValue(k, out var l)) d[k] = l = new List<T>();
        l.Add(v);
    }

    /// <param name="case_">ingombri (xmin, zmin, xmax, zmax)</param>
    /// <param name="vie">punti strada (x, z, raggio), al massimo 4 m l'uno dall'altro</param>
    public Bosco(IEnumerable<Vector4> case_, IEnumerable<Vector3> vie, List<Vector2[]> boschi, List<Vector2[]> prati, List<Vector2[]> acque, Vector4[] pineta, Func<Vector2, float, bool> sentiero)
    {
        this.boschi = boschi; this.prati = prati; this.acque = acque; this.pineta = pineta; this.sentiero = sentiero;
        foreach (var r in vie) Metti(strade, Chiave(r.x, r.y, 16), r);
        foreach (var b in case_)
            for (int i = Mathf.FloorToInt(b.x / 32); i <= Mathf.FloorToInt(b.z / 32); i++)
                for (int j = Mathf.FloorToInt(b.y / 32); j <= Mathf.FloorToInt(b.w / 32); j++)
                    Metti(edifici, ((long)i << 32) ^ (uint)j, b);
    }

    // rumore a valori 0..1 (Mathf.PerlinNoise e' nativo)
    static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) / 4294967295f; } }
    public static float Rumore(float x, float y)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
        float u = x - i, v = y - j;
        u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        return Mathf.Lerp(Mathf.Lerp(Hash(i, j), Hash(i + 1, j), u), Mathf.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }

    static bool Dentro(List<Vector2[]> poligoni, float x, float z)
    {
        foreach (var p in poligoni)
        {
            bool dentro = false;
            for (int a = 0, b = p.Length - 1; a < p.Length; b = a++)
                if ((p[a].y > z) != (p[b].y > z) && x < (p[b].x - p[a].x) * (z - p[a].y) / (p[b].y - p[a].y) + p[a].x) dentro = !dentro;
            if (dentro) return true;
        }
        return false;
    }

    /// <summary>Distanza (m, al massimo 32) dall'edificio piu' vicino.</summary>
    float DistanzaCase(float x, float z)
    {
        float best = 32 * 32;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                if (edifici.TryGetValue(Chiave(x + i * 32, z + j * 32, 32), out var l))
                    foreach (var b in l)
                    {
                        float dx = Mathf.Max(Mathf.Max(b.x - x, x - b.z), 0), dz = Mathf.Max(Mathf.Max(b.y - z, z - b.w), 0);
                        best = Mathf.Min(best, dx * dx + dz * dz);
                    }
        return Mathf.Sqrt(best);
    }

    /// <summary>Vero se (x,z) sta a meno di m metri oltre il ciglio di una strada.</summary>
    public bool SuStrada(float x, float z, float m)
    {
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                if (strade.TryGetValue(Chiave(x + i * 16, z + j * 16, 16), out var l))
                    foreach (var r in l)
                    {
                        float dx = r.x - x, dz = r.y - z, q = r.z + m;
                        if (dx * dx + dz * dz < q * q) return true;
                    }
        return false;
    }

    bool InPineta(float x, float z)
    {
        foreach (var r in pineta) if (x > r.x && x < r.z && z > r.y && z < r.w) return true;
        return false;
    }

    /// <summary>Quanto e' bosco: 0 = paese, campo, prato, acqua; 1 = bosco pieno; in mezzo margini e radure.</summary>
    public float Foresta(float x, float z)
    {
        if (Dentro(acque, x, z) || Dentro(prati, x, z)) return 0;
        if (Dentro(boschi, x, z)) return 1;   // i boschi della mappa OSM
        // attorno al paese: oltre orti e cortili (margine irregolare), tranne i campi (rumore largo)
        float margine = 5 + 20 * Rumore(x * .035f + 11, z * .035f) * Rumore(x * .11f, z * .11f + 5) + 6 * Rumore(x * .02f, z * .02f + 9);
        float oltre = DistanzaCase(x, z) - margine;
        if (oltre <= 0) return 0;
        float campo = Rumore(x * .011f + 3, z * .011f + 17) * .75f + Rumore(x * .04f, z * .04f) * .25f;
        if (campo > .66f) return 0;
        float f = Mathf.Clamp01(.3f + oltre / 10);
        if (Rumore(x * .055f + 41, z * .055f + 7) > .76f) f *= .15f;   // radure
        return f * Mathf.Clamp01((.66f - campo) * 14);
    }

    static float R(System.Random r) => (float)r.NextDouble();

    /// <summary>Alberi (e tronchi, ceppi) entro "raggio" dal centro: tiro a caso con distanza minima variabile (Poisson).</summary>
    public List<Pianta> Alberi(float raggio, float densita)
    {
        var lista = new List<Pianta>(16000);
        var griglia = new Dictionary<long, List<Vector2>>();
        var r = new System.Random(1990);
        int tiri = (int)(Mathf.PI * raggio * raggio / 6 * densita);
        for (int n = 0; n < tiri; n++)
        {
            float x = 3 + (R(r) * 2 - 1) * raggio, z = -5 + (R(r) * 2 - 1) * raggio;
            if ((x - 3) * (x - 3) + (z + 5) * (z + 5) > raggio * raggio || Centro.Contains(new Vector2(x, z))) continue;
            float f = Foresta(x, z);
            bool isolato = f <= 0 && R(r) < .012f && DistanzaCase(x, z) > 9 && !Dentro(acque, x, z);   // qualche quercia nei campi
            if (!isolato && R(r) >= f) continue;
            if (SuStrada(x, z, 1.5f) || sentiero(new Vector2(x, z), 3f)) continue;
            float dist = Mathf.Lerp(2.8f, 6.8f, Rumore(x * .03f + 5, z * .03f + 31));
            if (!Libero(griglia, x, z, dist)) continue;
            Metti(griglia, Chiave(x, z, 8), new Vector2(x, z));

            float u = R(r);
            int tipo;
            // popolamenti: pinete, faggete, abetine, querceti, con qualche intruso
            float s = Rumore(x * .012f + 71, z * .012f + 13) + (R(r) - .5f) * .25f;
            int specie = isolato ? Quercia : s < .34f ? Abete : s < .52f ? Pino : s < .7f ? Faggio : Quercia;
            bool giovane = f < .7f || R(r) < .12f;
            if (specie == Pino) tipo = Pino + (giovane ? 3 : r.Next(3));
            else tipo = specie + (giovane ? 2 : r.Next(2));
            if (!isolato && u < .018f) tipo = Caduto + r.Next(2);
            else if (!isolato && u < .034f) tipo = Ceppo + r.Next(2);
            else if (!isolato && u < .046f) tipo = Secco;
            lista.Add(new Pianta { x = x, z = z, tipo = tipo, yaw = R(r) * 360, scala = .78f + R(r) * .45f });
        }
        return lista;
    }

    static bool Libero(Dictionary<long, List<Vector2>> g, float x, float z, float d)
    {
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                if (g.TryGetValue(Chiave(x + i * 8, z + j * 8, 8), out var l))
                    foreach (var p in l)
                        if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < d * d) return false;
        return true;
    }

    /// <summary>Il sottobosco di una cella di 10 m (angolo in cx*10, cz*10): macchie di felci, erba, rovi, cespugli, sassi, funghi, lettiera.</summary>
    public void Sottobosco(int cx, int cz, float densita, List<Pianta> lista)
    {
        lista.Clear();
        var r = new System.Random(unchecked(cx * 73856093 ^ cz * 19349663));
        float passo = .92f / Mathf.Sqrt(Mathf.Max(.1f, densita));
        for (float a = 0; a < 10; a += passo)
            for (float b = 0; b < 10; b += passo)
            {
                float x = cx * 10 + a + (R(r) - .5f) * passo, z = cz * 10 + b + (R(r) - .5f) * passo;
                float u = R(r), v = R(r), yaw = R(r) * 360, scala = .72f + R(r) * .6f;
                bool pin = InPineta(x, z);
                if (!pin && Centro.Contains(new Vector2(x, z))) continue;
                // nella pineta i fabbricati e le strade sono gia' fuori dal rettangolo, salvo margini
                float f = pin ? .85f : Foresta(x, z);
                if (f <= 0 || v > .3f + f) continue;
                if (SuStrada(x, z, -1.4f) || DistanzaCase(x, z) < 1.5f || sentiero(new Vector2(x, z), 1.9f)) continue;
                float felci = Rumore(x * .13f + 23, z * .13f + 2);
                bool margine = f < .75f;
                int tipo;
                if (felci > .47f && u < .72f) tipo = Felce + (u < .38f ? 0 : u < .57f ? 1 : 2);
                else if (u < .4f) tipo = Erba + (Rumore(x * .08f, z * .08f + 40) > .6f ? 1 : 0);
                else if (u < .48f) tipo = Felce + 2;
                else if (u < (margine ? .6f : .53f)) tipo = Rovo + r.Next(2);
                else if (u < (margine ? .66f : .57f)) tipo = Cespuglio + r.Next(2);
                else if (u < .69f) tipo = Sasso + (v < .15f ? 1 : 0);
                else if (u < .697f) tipo = Funghi;
                else if (u < .93f) tipo = Lettiera + r.Next(2);
                else tipo = Erba;
                if (tipo >= Sasso && tipo <= Sasso + 1) scala *= .75f;
                lista.Add(new Pianta { x = x, z = z, tipo = tipo, yaw = yaw, scala = scala });
            }
    }
}
