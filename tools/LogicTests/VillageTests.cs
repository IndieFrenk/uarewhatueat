using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

static class VillageTests
{
    static void Check(bool cond, string msg)
    {
        if (!cond) throw new Exception($"Test fallito: {msg}");
    }

    // i bambini: a scuola la mattina, a casa la sera, e mai fermi a fare niente
    static void Bambini()
    {
        void Si(bool ok, string cosa) { if (!ok) throw new System.Exception("Village, bambini: " + cosa); }
        Si(Giochi.Cosa(1, GamePhase.Morning, 0, 5) == Giochi.Gioco.Scuola, "la mattina a scuola");
        Si(Giochi.Cosa(1, GamePhase.Evening, 0, 5) == Giochi.Gioco.Casa && Giochi.Cosa(9, GamePhase.Night, 0, 1) == Giochi.Gioco.Casa, "la sera a casa");
        Si(Giochi.Cosa(1, GamePhase.ShopAfternoon, 0, 5) > Giochi.Gioco.Scuola && Giochi.Cosa(9, GamePhase.Morning, 0, 1) > Giochi.Gioco.Scuola, "si gioca");
        foreach (Giochi.Gioco g in System.Enum.GetValues(typeof(Giochi.Gioco)))
            for (int n = 1; n <= 6 && g > Giochi.Gioco.Scuola; n++)
                for (int i = 0; i < n; i++)
                    for (float t = 0; t < 120; t += .5f)
                    {
                        var ora = Giochi.Dove(g, i, n, t);
                        var poi = Giochi.Dove(g, i, n, t + 3);
                        Si(ora.Gesto != Gesture.Nessuno || System.Math.Abs(poi.X - ora.X) + System.Math.Abs(poi.Z - ora.Z) > .2f, $"fermo: {g} {i}/{n} a {t}");
                        Si(ora.X * ora.X + ora.Z * ora.Z < 3.2f * 3.2f, "fuori dalla piazzetta");
                    }
        // i grandi: ogni posto in strada ha qualcosa da fare
        foreach (var p in VillageRoutine.Spots.Values)
            Si(p.Id.StartsWith("casa_") || p.Act != Gesture.Nessuno, "posto senza gesto: " + p.Id);
    }

    public static void Run()
    {
        Bambini();
        Orari();
        Percorsi();
        Precedenze();
    }

    static void Orari()
    {
        var s = new GameState(1, 0);
        Roster.Populate(s);
        var all = s.Villagers.Select(v => v.Id).ToList();
        Check(all.Count == 12, "il Roster ha 12 paesani");
        Check(all.All(id => id == "parroco" || VillageRoutine.Homes.Any(h => h.Who == id)), "ogni paesano ha una casa");

        var seen = new HashSet<string>();
        bool forest = false;
        for (int seed = 0; seed < 20; seed++)
            for (int day = 1; day <= 14; day++)
                for (int weekday = 0; weekday < 7; weekday++)
                    for (int block = 0; block < 8; block++)
                    {
                        var plan = VillageRoutine.Plan(seed, day, weekday, block, all);
                        Check(plan.Select(v => v.Who).Distinct().Count() == plan.Count, "nessuno in due posti");
                        Check(plan.Select(v => v.Spot).Distinct().Count() == plan.Count, "un posto, una persona");
                        Check(plan.Count <= 6, "al massimo 6 figure");
                        Check(plan.Count >= (block == 7 ? 2 : 3), $"paese non vuoto (fascia {block}, giorno {day}: {plan.Count})");
                        Check(plan.All(v => VillageRoutine.Spots.ContainsKey(v.Spot)), "punti esistenti");
                        Check(day >= Roster.ConspAppearDay || plan.All(v => v.Who != "vittorio"), "Vittorio non prima della sua comparsa");
                        Check(plan.SequenceEqual(VillageRoutine.Plan(seed, day, weekday, block, all)), "deterministico");
                        foreach (var v in plan) seen.Add(v.Who);
                        forest |= plan.Any(v => v.Spot == "bosco");
                    }
        Check(seen.Count == 12, "tutti i 12 hanno una routine: mancano " + string.Join(",", all.Except(seen)));
        Check(forest && !VillageRoutine.ForestNight(3, 1), "il bosco solo dai giorni della trama");

        foreach (var taken in all)
        {
            var alive = all.Where(x => x != taken).ToList();
            for (int block = 0; block < 8; block++)
                Check(VillageRoutine.Plan(5, 4, 2, block, alive).All(v => v.Who != taken), "chi è stato preso sparisce");
        }
        // il posto fisso resta vuoto: senza Caterina nessuno si siede sulla sua panchina al mattino
        var senza = all.Where(x => x != "vecchia").ToList();
        Check(VillageRoutine.Plan(5, 4, 2, 0, senza).All(v => v.Spot != "panchina_ovest"), "il vuoto resta");

        Check(VillageRoutine.Block(6.9f) == -1 && VillageRoutine.Block(VillageRoutine.LastHour) == -1 && VillageRoutine.Block(23.99f) == -1, "di notte tutti in casa");
        Check(VillageRoutine.Block(7f) == 0 && VillageRoutine.Block(12.5f) == 3 && VillageRoutine.Block(20f) == 6 && VillageRoutine.Block(22.5f) == 7, "fasce");
        Check(VillageRoutine.Plan(1, 1, 0, -1, all).Count == 0, "nessuno fuori a notte");
    }

    // Nessun posto doppio e nessuno stallo: giornate intere con tutti in movimento insieme, come in VillageDay.
    static void Precedenze()
    {
        var spots = VillageRoutine.Spots.Values.Where(p => !p.Id.StartsWith("casa_")).ToList(); // sulle porte non si sosta
        for (int i = 0; i < spots.Count; i++)
            for (int j = i + 1; j < spots.Count; j++)
                Check(MathF.Sqrt(Sq(spots[i].X - spots[j].X, spots[i].Z - spots[j].Z)) >= .6f, $"posti troppo vicini: {spots[i].Id} e {spots[j].Id}");

        var s = new GameState(1, 0);
        Roster.Populate(s);
        var all = s.Villagers.Select(v => v.Id).ToList();
        int ghosts = 0, journeys = 0;
        for (int seed = 0; seed < 20; seed++)
            foreach (var (day, weekday) in new[] { (1, 0), (4, 3), (7, 6) })
            {
                var who = all.ToDictionary(id => id, id => new Mover());
                for (int block = 0; block < 8; block++)
                {
                    var visits = VillageRoutine.Plan(seed, day, weekday, block, all);
                    foreach (var kv in who)
                    {
                        string spot = visits.FirstOrDefault(v => v.Who == kv.Key).Spot;
                        var m = kv.Value;
                        if (spot == m.Spot) continue;
                        var home = VillageRoutine.Spots["casa_" + (kv.Key == "parroco" ? "parroco" : kv.Key)];
                        if (m.Spot == null) { m.X = home.X; m.Z = home.Z; m.Out = true; }
                        m.Spot = spot;
                        m.Path = VillageRoutine.Path(m.X, m.Z, spot ?? home.Id);
                        m.Index = 0;
                        journeys++;
                    }
                    // 240 s per fascia, passo di un decimo: più del tragitto più lungo
                    for (int tick = 0; tick < 2400; tick++)
                        foreach (var m in who.Values)
                        {
                            if (!m.Out || m.Index >= m.Path.Count) continue;
                            var others = who.Values.Where(o => o != m && o.Out).Select(o => (o.X, o.Z)).ToList();
                            if (m.Ghost > 0) { m.Ghost -= .1f; others.Clear(); }
                            var node = m.Path[m.Index];
                            float d = MathF.Sqrt(Sq(node[0] - m.X, node[1] - m.Z));
                            if (d < .1f) { if (++m.Index >= m.Path.Count && m.Spot == null) m.Out = false; continue; }
                            if (m.Index < m.Path.Count - 1 && d < 1 && Precedenza.Taken(node[0], node[1], others)) { m.Index++; continue; }
                            if (!Precedenza.Step(ref m.X, ref m.Z, node[0], node[1], .08f, others)) { if ((m.Waited += .1f) > 6) { m.Waited = 0; m.Ghost = 1.5f; ghosts++; } }
                            else m.Waited = 0;
                        }
                    Check(who.Values.All(m => !m.Out || m.Index >= m.Path.Count), $"stallo: seme {seed}, giorno {day}, fascia {block}: " + string.Join(",", who.Where(k => k.Value.Out && k.Value.Index < k.Value.Path.Count).Select(k => $"{k.Key}->{k.Value.Spot} ({k.Value.X:F1};{k.Value.Z:F1})")));
                }
            }
        Console.WriteLine($"Precedenze: {journeys} tragitti, {ghosts} sblocchi forzati");
        Check(ghosts * 100 < journeys, "troppi sblocchi forzati");

        // due che si vengono incontro si scansano senza toccarsi
        float ax = 0, az = 0, bx = 4, bz = 0, min = 9;
        for (int i = 0; i < 200; i++)
        {
            Precedenza.Step(ref ax, ref az, 4, 0, .05f, new[] { (bx, bz) });
            Precedenza.Step(ref bx, ref bz, 0, 0, .05f, new[] { (ax, az) });
            min = MathF.Min(min, MathF.Sqrt(Sq(ax - bx, az - bz)));
        }
        Check(min >= Precedenza.Gap - .001f && MathF.Abs(ax - 4) < .1f && MathF.Abs(bx) < .1f, $"incrocio frontale: distanza minima {min}");
    }

    static float Sq(float x, float z) => x * x + z * z;

    class Mover
    {
        public string Spot;
        public List<float[]> Path;
        public int Index;
        public bool Out;
        public float X, Z, Waited, Ghost;
    }

    // Ogni punto è raggiungibile e nessun tratto attraversa case, auto o arredi di canolo_nuova.json.
    static void Percorsi()
    {
        foreach (var home in VillageRoutine.Homes.Select(h => "casa_" + h.Who).Append("casa_parroco"))
        {
            var from = VillageRoutine.Spots[home];
            foreach (var spot in VillageRoutine.Spots.Values)
            {
                var path = VillageRoutine.Path(from.X, from.Z, spot.Id);
                Check(path.Count > 0 && Math.Abs(path[^1][0] - spot.X) < .01f && Math.Abs(path[^1][1] - spot.Z) < .01f, $"percorso {home} -> {spot.Id}");
            }
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Assets/Resources/canolo_nuova.json"))) dir = dir.Parent;
        Check(dir != null, "canolo_nuova.json non trovato");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir.FullName, "Assets/Resources/canolo_nuova.json")));

        var boxes = new List<(string name, float x, float z, float yaw, float cx, float cz, float hw, float hd)>();
        foreach (var it in doc.RootElement.GetProperty("arredo").EnumerateArray())
        {
            string m = it.GetProperty("m").GetString();
            float x = it.GetProperty("x").GetSingle(), z = it.GetProperty("z").GetSingle();
            float yaw = it.TryGetProperty("yaw", out var y) ? y.GetSingle() : 0;
            if (it.TryGetProperty("blocco", out var b))
            {
                var a = b.EnumerateArray().Select(v => v.GetSingle()).ToArray();
                boxes.Add((m, x, z, yaw, a.Length > 3 ? a[3] : 0, a.Length > 4 ? a[4] : a[1] / 2, a[0] / 2, a[1] / 2));
                continue;
            }
            // impronte come in Canolo (auto, panchine, lampioni) e ingombri senza collider
            (float w, float d) = m.Contains("auto_panda") ? (1.48f, 3.48f) : m.Contains("auto_uno") ? (1.5f, 3.72f)
                : m.Contains("panchina") ? (1.78f, .54f) : m.Contains("lampione") ? (.32f, .32f) : m.Contains("cassonetto") ? (1.3f, .8f)
                : m.Contains("muretto") || m.Contains("steccato_croce") || m.Contains("siepe") || m.Contains("transenna") ? (1.9f, .3f) : (0, 0);
            if (w > 0) boxes.Add((m, x, z, yaw, 0, 0, w / 2, d / 2));
        }
        Check(boxes.Count > 30, "ingombri letti");

        const float body = .22f;
        var errors = new List<string>();
        foreach (var (a, from, b, to) in VillageRoutine.Edges())
        {
            float length = MathF.Sqrt((to[0] - from[0]) * (to[0] - from[0]) + (to[1] - from[1]) * (to[1] - from[1]));
            int steps = Math.Max(1, (int)(length / .1f));
            foreach (var box in boxes)
            {
                // sulla panchina ci si siede: il suo tratto finisce dentro l'ingombro
                if (box.name.Contains("panchina") && (a.StartsWith("panchina") || b.StartsWith("panchina"))) continue;
                float r = box.yaw * MathF.PI / 180, cos = MathF.Cos(r), sin = MathF.Sin(r);
                for (int i = 0; i <= steps; i++)
                {
                    float dx = from[0] + (to[0] - from[0]) * i / steps - box.x, dz = from[1] + (to[1] - from[1]) * i / steps - box.z;
                    float lx = dx * cos - dz * sin - box.cx, lz = dx * sin + dz * cos - box.cz; // inversa della rotazione di Unity
                    if (MathF.Abs(lx) >= box.hw + body || MathF.Abs(lz) >= box.hd + body) continue;
                    errors.Add($"{a}-{b} dentro {box.name} ({box.x}; {box.z})");
                    break;
                }
            }
        }
        Check(errors.Count == 0, "percorsi contro ingombri:\n" + string.Join("\n", errors));
    }
}
