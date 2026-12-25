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

    public static void Run()
    {
        Orari();
        Percorsi();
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
