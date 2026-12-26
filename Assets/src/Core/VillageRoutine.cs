using System;
using System.Collections.Generic;

/// <summary>Cosa fa un paesano quando è arrivato: il modello che lo anima decide come.</summary>
public enum Gesture { Nessuno, Parla, Siede, Beve, Fuma, Borsa, Spazza, Prega, Fissa, Serve, Lavora, Scrive, Abbraccia, Gioca, Cucina, Saluta }

/// <summary>Un punto del paese dove qualcuno si ferma. Face = verso in gradi (0 = +Z).</summary>
public sealed class Spot
{
    public string Id, Pair;
    public float X, Z, Face;
    public Gesture Act;
}

public struct Visit
{
    public string Who, Spot;
}

/// <summary>Casa di un paesano: porta sul marciapiede e finestra (centro, base, cima) sulla facciata a z = -0,45.</summary>
public struct Home
{
    public string Who;
    public float DoorX, WindowX, WindowLow, WindowHigh;
    public Home(string who, float door, float window, float low, float high)
    {
        Who = who; DoorX = door; WindowX = window; WindowLow = low; WindowHigh = high;
    }
}

/// <summary>
/// Precedenza tra figure in movimento: nessuna entra nello spazio di un'altra. Si scarta a destra (poi a sinistra), se no si aspetta.
/// </summary>
public static class Precedenza
{
    /// <summary>Distanza minima tra i centri di due figure.</summary>
    public const float Gap = .58f;
    static readonly float[] angles = { 0, 35, 70, 100, -35, -70, -100 }; // gradi, positivo = a destra

    /// <summary>Un passo da (x, z) verso (gx, gz). False = fermo ad aspettare. «free» vale solo per gli scarti.</summary>
    public static bool Step(ref float x, ref float z, float gx, float gz, float step, IReadOnlyList<(float x, float z)> others, Func<float, float, bool> free = null)
    {
        float dx = gx - x, dz = gz - z, length = (float)Math.Sqrt(dx * dx + dz * dz);
        if (length < 1e-4f) return true;
        step = Math.Min(step, length);
        dx /= length; dz /= length;
        foreach (float angle in angles)
        {
            float a = angle * (float)Math.PI / 180, cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            float nx = x + (dx * cos + dz * sin) * step, nz = z + (dz * cos - dx * sin) * step;
            if (!Clear(x, z, nx, nz, others) || angle != 0 && free != null && !free(nx, nz)) continue;
            x = nx; z = nz;
            return true;
        }
        return false;
    }

    // chi è già troppo vicino si può solo allontanare
    static bool Clear(float x, float z, float nx, float nz, IReadOnlyList<(float x, float z)> others)
    {
        for (int i = 0; i < others.Count; i++)
        {
            float ox = others[i].x, oz = others[i].z;
            float now = (nx - ox) * (nx - ox) + (nz - oz) * (nz - oz);
            if (now < Gap * Gap && now < (x - ox) * (x - ox) + (z - oz) * (z - oz)) return false;
        }
        return true;
    }

    /// <summary>Qualcuno occupa il punto.</summary>
    public static bool Taken(float x, float z, IReadOnlyList<(float x, float z)> others)
    {
        for (int i = 0; i < others.Count; i++)
            if ((x - others[i].x) * (x - others[i].x) + (z - others[i].z) * (z - others[i].z) < Gap * Gap) return true;
        return false;
    }
}

/// <summary>Chi, dove e quando nel paese. Logica pura, deterministica per seme e giorno (coordinate di canolo_nuova.json).</summary>
public static class VillageRoutine
{
    /// <summary>Da quest'ora in poi fuori non c'è più nessuno.</summary>
    public const float LastHour = 23.3f;
    const float Walk = -1.65f, Piazza = -10.85f; // marciapiede nord e bordo nord del piazzale
    const float Front = -3.35f; // davanti alla bottega si passa oltre i suoi tavolini (ingombri fino a z = -2,4)

    static readonly float[] starts = { 7f, 8f, 10f, 12.5f, 15.5f, 18f, 20f, 22f };

    /// <summary>Fascia oraria, -1 = tutti in casa.</summary>
    public static int Block(float hour)
    {
        if (hour < starts[0] || hour >= LastHour) return -1;
        int b = starts.Length - 1;
        while (hour < starts[b]) b--;
        return b;
    }

    public static readonly Home[] Homes =
    {
        new Home("macellaio", -37.8f + 3.15f, -37.77f, 1.0f, 2.3f), // civico 38
        new Home("salvatore", -32.15f, -29.03f, 1.0f, 2.3f),
        new Home("rosa", -15.13f, -14.9f, 3.22f, 5.22f),
        new Home("mimmo", -11.67f, -9.0f, 3.7f, 5.0f),
        new Home("barista", -4.27f, -2.1f, 3.4f, 4.75f),
        new Home("fioraia", 18.15f, 15.03f, 1.0f, 2.3f),
        new Home("lucia", 20.65f, 23.77f, 1.0f, 2.3f),
        new Home("concetta", 30.15f, 27.03f, 1.0f, 2.3f),
        new Home("vecchia", 33.13f, 35.8f, 3.7f, 5.0f),
        new Home("vittorio", 41.67f, 41.9f, 3.22f, 5.22f),
        new Home("oste", -20.65f, -23.77f, 1.0f, 2.3f), // sopra la trattoria
    };

    // ---------------------------------------------------------------- punti

    public static readonly Dictionary<string, Spot> Spots = new Dictionary<string, Spot>();
    static readonly List<float[]> nodes = new List<float[]>();
    static readonly List<List<int>> links = new List<List<int>>();
    static readonly Dictionary<string, int> named = new Dictionary<string, int>();

    static int Node(string id, float x, float z)
    {
        nodes.Add(new[] { x, z });
        links.Add(new List<int>());
        named[id] = nodes.Count - 1;
        return nodes.Count - 1;
    }

    static void Link(string a, string b)
    {
        links[named[a]].Add(named[b]);
        links[named[b]].Add(named[a]);
    }

    static void Add(string id, string from, float x, float z, float face, Gesture act, string pair = null)
    {
        Spots[id] = new Spot { Id = id, X = x, Z = z, Face = face, Act = act, Pair = pair };
        Node(id, x, z);
        Link(from, id);
    }

    static VillageRoutine()
    {
        // tronco: marciapiede nord, un nodo per porta e per attraversamento, concatenati da ovest a est
        var north = new List<KeyValuePair<string, float>>();
        void North(string id, float x) => north.Add(new KeyValuePair<string, float>(id, x));
        foreach (var h in Homes) North("n_" + h.Who, h.DoorX);
        foreach (float x in new[] { -25.9f, -24.6f, -22.65f, -21.35f, -2.9f, -1.6f, 1f, 4.6f, 6.9f, 17f, 20f, 46f, 61.35f }) North(string.Format(System.Globalization.CultureInfo.InvariantCulture, "n_{0}", x), x);
        north.Sort((a, b) => a.Value.CompareTo(b.Value));
        for (int i = 0; i < north.Count; i++)
        {
            Node(north[i].Key, north[i].Value, north[i].Value > -2 && north[i].Value < 7 ? Front : Walk);
            if (i > 0) Link(north[i - 1].Key, north[i].Key);
        }
        foreach (var h in Homes) Add("casa_" + h.Who, "n_" + h.Who, h.DoorX, -.75f, 0, Gesture.Nessuno);

        // vetrina della bottega, fiori davanti a casa, trattoria al civico 34
        Add("vetrina", "n_4.6", 4.6f, -2.75f, 0, Gesture.Borsa);
        Add("fiori", "n_fioraia", 17.1f, -1.2f, 0, Gesture.Spazza);
        Add("tratt_a1", "n_-25.9", -25.9f, -1f, 90, Gesture.Siede, "tratt_a2");
        Add("tratt_a2", "n_-24.6", -24.6f, -1f, 270, Gesture.Siede, "tratt_a1");
        Add("tratt_b1", "n_-22.65", -22.65f, -1f, 90, Gesture.Siede, "tratt_b2");
        Add("tratt_b2", "n_-21.35", -21.35f, -1f, 270, Gesture.Siede, "tratt_b1");
        Add("tratt_oste", "n_oste", -20.65f, -.9f, 200, Gesture.Serve);
        Add("tratt_spazza", "n_-22.65", -23.4f, -2.4f, 180, Gesture.Spazza); // fuori dalla linea di chi passa

        // panchina di ponente, orto in Via Manzoni
        Node("s_-2.9", -2.9f, -9.1f); Link("n_-2.9", "s_-2.9");
        Add("panchina_ovest", "s_-2.9", -2.9f, -9.85f, 0, Gesture.Siede);
        Node("s_1", 1f, -9.2f); Link("n_1", "s_1");
        Add("orto", "s_1", 1.6f, -22f, 90, Gesture.Spazza); // è bordo strada: si spala la neve

        // piazzale: attraversamenti a 17 e 46, chiosco, panchina, legnaia e margine del bosco
        Node("p_17", 17f, Piazza); Link("n_17", "p_17");
        Node("s_20", 20f, -9.1f); Link("n_20", "s_20");
        Add("panchina_piazza", "s_20", 20f, -10.15f, 0, Gesture.Siede);
        Node("p_24", 24f, Piazza); Link("p_17", "p_24");
        Node("p_26", 26.3f, Piazza); Link("p_24", "p_26");
        Node("p_37", 37f, Piazza); Link("p_26", "p_37");
        Node("p_41", 41f, -10.2f); Link("p_37", "p_41"); // scansa la Uno
        Node("p_45", 45.5f, Piazza); Link("p_41", "p_45");
        Node("p_46", 46f, Piazza); Link("p_45", "p_46"); Link("n_46", "p_46");
        Add("banco", "p_26", 26.3f, -14.4f, 0, Gesture.Serve);
        // ai tavolini si arriva di fianco, senza tagliare lo spigolo del piano
        Node("t_a", 23.35f, -12.1f); Link("p_24", "t_a");
        Node("t_b", 24.65f, -12.1f); Link("p_24", "t_b");
        Add("tavolo_a", "t_a", 23.35f, -12.9f, 90, Gesture.Siede, "tavolo_b");
        Add("tavolo_b", "t_b", 24.65f, -12.9f, 270, Gesture.Siede, "tavolo_a");
        Add("legna", "p_45", 45.5f, -15.2f, 180, Gesture.Lavora);
        Add("bosco", "p_37", 37f, -15.7f, 180, Gesture.Fissa);

        // strada della chiesa: varco a 61, Sentiero della Neve, sagrato
        float[] path = { 61.35f, -8.5f, 61.35f, -11.65f, 64f, -11.7f, 77f, -11.7f, 81f, -19f, 96f, -32f, 103f, -37f, 108f, -33f };
        string last = "n_61.35";
        for (int i = 0; i < path.Length; i += 2)
        {
            Node("c" + i / 2, path[i], path[i + 1]);
            Link(last, "c" + i / 2);
            last = "c" + i / 2;
        }
        Add("casa_parroco", last, 110.4f, -31.1f, 270, Gesture.Nessuno); // la canonica è dietro il portone
        Add("sagrato", last, 109.3f, -32f, 225, Gesture.Prega);
        Add("sagrato_panca", last, 108.3f, -29.2f, 180, Gesture.Siede, "sagrato_panca2");
        Add("sagrato_panca2", last, 107.3f, -29.2f, 180, Gesture.Siede, "sagrato_panca");
        Add("messa_1", last, 107.6f, -31.4f, 90, Gesture.Prega);
        Add("messa_2", last, 106.8f, -33.4f, 70, Gesture.Parla, "messa_3");
        Add("messa_3", last, 107.9f, -34.6f, 340, Gesture.Parla, "messa_2");
    }

    /// <summary>Percorso sui punti del paese, estremi compresi, come coppie (x, z). Si parte dal nodo più vicino.</summary>
    public static List<float[]> Path(float fromX, float fromZ, string spot)
    {
        int start = 0, goal = named[spot];
        float best = float.MaxValue;
        for (int i = 0; i < nodes.Count; i++)
        {
            float d = Sq(nodes[i][0] - fromX, nodes[i][1] - fromZ);
            if (d < best) { best = d; start = i; }
        }
        // Dijkstra dalla meta: il grafo ha poche decine di nodi
        var cost = new float[nodes.Count];
        var next = new int[nodes.Count];
        var done = new bool[nodes.Count];
        for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
        cost[goal] = 0;
        next[goal] = -1;
        while (!done[start])
        {
            int u = -1;
            for (int i = 0; i < cost.Length; i++)
                if (!done[i] && cost[i] < float.MaxValue && (u < 0 || cost[i] < cost[u])) u = i;
            if (u < 0) return new List<float[]>(); // irraggiungibile: i test lo vietano
            done[u] = true;
            foreach (int v in links[u])
            {
                float c = cost[u] + (float)Math.Sqrt(Sq(nodes[u][0] - nodes[v][0], nodes[u][1] - nodes[v][1]));
                if (c < cost[v]) { cost[v] = c; next[v] = u; }
            }
        }
        var route = new List<float[]>();
        for (int i = start; i >= 0; i = next[i]) route.Add(nodes[i]);
        return route;
    }

    static float Sq(float x, float z) => x * x + z * z;

    /// <summary>Tutti i tratti del grafo (per la verifica contro gli ingombri).</summary>
    public static IEnumerable<(string a, float[] from, string b, float[] to)> Edges()
    {
        var names = new string[nodes.Count];
        foreach (var kv in named) names[kv.Value] = kv.Key;
        for (int i = 0; i < nodes.Count; i++)
            foreach (int j in links[i])
                if (j > i) yield return (names[i], nodes[i], names[j], nodes[j]);
    }

    // ---------------------------------------------------------------- orari

    // "punto:chi|chi". Un solo nome = posto fisso: se è stato preso resta vuoto.
    static readonly string[][] plan =
    {
        new[] { "banco:barista", "sagrato:parroco", "panchina_ovest:vecchia", "fiori:fioraia" },
        new[] { "banco:barista", "sagrato:parroco", "tavolo_a:salvatore", "tavolo_b:mimmo", "vetrina:macellaio|lucia|rosa", "orto:rosa|concetta" },
        new[] { "banco:barista", "tavolo_a:concetta|mimmo", "panchina_ovest:vecchia", "legna:salvatore|macellaio", "vetrina:lucia|fioraia|mimmo", "sagrato:parroco" },
        new[] { "tratt_oste:oste", "tratt_a1:macellaio", "tratt_a2:salvatore", "tratt_b1:lucia|mimmo", "banco:barista", "panchina_ovest:vecchia" },
        new[] { "banco:barista", "tavolo_a:salvatore", "tavolo_b:mimmo", "orto:rosa|fioraia", "panchina_piazza:concetta|vittorio|lucia", "sagrato:parroco" },
        new[] { "sagrato:parroco", "sagrato_panca:vecchia", "sagrato_panca2:rosa", "fiori:fioraia", "banco:barista", "tavolo_a:salvatore" },
        new[] { "tratt_oste:oste", "tratt_a1:mimmo", "tratt_a2:salvatore", "sagrato:parroco", "panchina_piazza:concetta|vittorio|lucia" },
        new[] { "tratt_spazza:oste", "panchina_ovest:concetta|mimmo", "sagrato:parroco" },
    };

    // domenica mattina: messa sul sagrato
    static readonly string[] mass = { "sagrato:parroco", "sagrato_panca:vecchia", "sagrato_panca2:rosa", "messa_1:fioraia", "messa_2:macellaio", "messa_3:lucia|salvatore" };

    /// <summary>Notte in cui qualcuno si ferma a fissare il bosco: raro, e solo quando la storia si è mossa.</summary>
    public static bool ForestNight(int seed, int day) => day >= 3 && Hash(seed, day, 7, "bosco") % 3 == 0;

    /// <summary>Chi sta dove in questa fascia. «available» = vivi e non impegnati altrove. weekday: 0 = lunedì.</summary>
    public static List<Visit> Plan(int seed, int day, int weekday, int block, ICollection<string> available)
    {
        var visits = new List<Visit>();
        if (block < 0) return visits;
        var used = new HashSet<string>();
        bool Free(string who) => !used.Contains(who) && available.Contains(who) && (who != "vittorio" || day >= Roster.ConspAppearDay);
        void Seat(string spot, string who)
        {
            used.Add(who);
            visits.Add(new Visit { Who = who, Spot = spot });
        }
        if (block == 7 && ForestNight(seed, day))
        {
            var watchers = new[] { "vittorio", "concetta", "mimmo" };
            int first = (int)(Hash(seed, day, 7, "chi") % 3);
            for (int i = 0; i < 3; i++)
                if (Free(watchers[(first + i) % 3])) { Seat("bosco", watchers[(first + i) % 3]); break; }
        }
        foreach (var row in block == 1 && weekday == 6 ? mass : plan[block])
        {
            var parts = row.Split(':');
            var who = parts[1].Split('|');
            int first = (int)(Hash(seed, day, block, parts[0]) % (uint)who.Length);
            for (int i = 0; i < who.Length; i++)
                if (Free(who[(first + i) % who.Length])) { Seat(parts[0], who[(first + i) % who.Length]); break; }
        }
        return visits;
    }

    // string.GetHashCode cambia a ogni avvio: hash fisso
    static uint Hash(int seed, int day, int block, string text)
    {
        uint h = 2166136261u ^ (uint)(seed * 31 + day * 977 + block * 7919);
        foreach (char c in text) h = (h ^ c) * 16777619u;
        return h ^ (h >> 15);
    }

    /// <summary>La trattoria è aperta a pranzo e a cena.</summary>
    public static bool TrattoriaOpen(float hour) => (hour >= 12.5f && hour < 15.5f) || (hour >= 20f && hour < LastHour);

    /// <summary>Chi oggi mangia alla trattoria (oste per primo).</summary>
    public static List<string> TrattoriaGuests(int seed, int day, int weekday, ICollection<string> available)
    {
        var guests = new List<string>();
        foreach (int block in new[] { 3, 6 })
            foreach (var v in Plan(seed, day, weekday, block, available))
                if (v.Spot.StartsWith("tratt") && !guests.Contains(v.Who)) guests.Add(v.Who);
        return guests;
    }
}
