#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Controllo ripetibile (solo editor, in Play): campiona ogni tratto del paese, ogni posto e i 132 percorsi della bottega
/// con la sagoma vera di una figura e li confronta con i modelli VISIBILI (collider temporanei su ogni mesh).
/// </summary>
static class VerificaPercorsi
{
    const int Layer = 31;
    const float Radius = .28f, Height = 1.75f, Step = .2f, Skin = .1f;
    static readonly List<GameObject> temp = new List<GameObject>();

    /// <summary>Un MeshCollider usa e getta su ogni mesh visibile (figure e giocatore esclusi).</summary>
    internal static void Prepare()
    {
        Cleanup();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r.GetComponentInParent<VillageFigure>() || r.GetComponentInParent<CharacterController>()) continue;
            var f = r.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh || r.isPartOfStaticBatch) continue;
            var go = new GameObject(r.transform.parent ? r.transform.parent.name + "/" + r.name : r.name) { layer = Layer };
            go.transform.SetParent(r.transform, false);
            var mesh = go.AddComponent<MeshCollider>();
            mesh.cookingOptions = MeshColliderCookingOptions.UseFastMidphase; // senza pulizia: certe mesh la fanno fallire con un errore
            mesh.sharedMesh = f.sharedMesh;
            temp.Add(go);
        }
        Physics.SyncTransforms();
    }

    internal static void Cleanup()
    {
        foreach (var g in temp) if (g) Object.DestroyImmediate(g);
        temp.Clear();
    }

    /// <summary>Nomi dei modelli visibili dentro la sagoma in piedi a quota p.y.</summary>
    internal static IEnumerable<string> Hits(Vector3 p) =>
        Physics.OverlapCapsule(p + Vector3.up * (Skin + Radius), p + Vector3.up * (Height - Radius), Radius, 1 << Layer).Select(c => c.name);

    /// <summary>Di quanto i piedi stanno sopra (+) o sotto (-) la superficie visibile.</summary>
    static float Feet(Vector3 p) =>
        Physics.Raycast(p + Vector3.up * .25f, Vector3.down, out var hit, 1.5f, 1 << Layer) ? p.y - hit.point.y : 0;

    // la propria sedia o panca si tocca per forza: ci si siede
    static bool OwnSeat(string name, Vector3 p)
    {
        foreach (var s in VillageRoutine.Spots.Values)
        {
            if (s.Act != Gesture.Siede || new Vector2(p.x - s.X, p.z - s.Z).sqrMagnitude > .5f) continue;
            if (name.StartsWith("Sedia " + s.Id + "/") || s.Id.Contains("panc") && name.ToLowerInvariant().Contains("panc")) return true;
        }
        return false;
    }

    static void Sample(Dictionary<string, (int n, Vector3 at, float worst)> found, string where, Vector3 p)
    {
        void Add(string what, float worst)
        {
            string k = where + " | " + what;
            found.TryGetValue(k, out var v);
            found[k] = (v.n + 1, v.n == 0 ? p : v.at, Mathf.Abs(worst) > Mathf.Abs(v.worst) ? worst : v.worst);
        }
        foreach (var name in Hits(p).Distinct()) if (!OwnSeat(name, p)) Add(name, 0);
        float feet = Feet(p);
        if (Mathf.Abs(feet) > .03f) Add("piedi", feet);
    }

    /// <summary>Tratti del grafo, con la quota ricalcolata come fa VillageDay mentre cammina.</summary>
    static void Village(Dictionary<string, (int, Vector3, float)> found)
    {
        foreach (var (a, from, b, to) in VillageRoutine.Edges())
        {
            var p = new Vector3(from[0], 0, from[1]);
            var end = new Vector3(to[0], 0, to[1]);
            p.y = VillageDay.Ground(p.x, p.z, Canolo.GroundAt(p.x, p.z));
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(new Vector3(p.x, 0, p.z), end) / Step));
            var start = p;
            for (int i = 0; i <= steps; i++)
            {
                var q = Vector3.Lerp(start, end, i / (float)steps);
                q.y = VillageDay.Ground(q.x, q.z, p.y);
                p = q;
                Sample(found, $"tratto {a}-{b}", p);
            }
        }
    }

    static void Shop(Dictionary<string, (int, Vector3, float)> found)
    {
        var points = new List<(string name, Vector3 p)> { ("porta", WorldAnchors.ShopSpawn.position) };
        points.AddRange(WorldAnchors.ShelfSpots.Select(t => (t.name, t.position)));
        points.AddRange(WorldAnchors.QueuePoints.Select(t => (t.name, new Vector3(Mathf.Min(t.position.x, 2.45f), t.position.y, t.position.z))));
        float floor = WorldAnchors.ShopEntrance.position.y;
        int routes = 0;
        foreach (var a in points)
            foreach (var b in points)
            {
                if (a.name == b.name) continue;
                routes++;
                var route = new ShopRoute();
                var p = new Vector3(a.p.x, floor, a.p.z);
                var goal = new Vector3(b.p.x, floor, b.p.z);
                for (int i = 0; i < 200 && (p - goal).sqrMagnitude > .01f; i++)
                {
                    p = Vector3.MoveTowards(p, route.Next(p, goal), Step);
                    Sample(found, $"bottega {a.name}-{b.name}", p);
                }
            }
        Debug.Log($"VerificaPercorsi: {routes} percorsi in bottega");
    }

    static string Report(Dictionary<string, (int n, Vector3 at, float worst)> found)
    {
        var s = new StringBuilder($"{found.Count} intersezioni\n");
        foreach (var kv in found.OrderBy(k => k.Key))
            s.AppendLine($"{kv.Key} | {kv.Value.n} campioni, primo ({kv.Value.at.x:F2}; {kv.Value.at.y:F2}; {kv.Value.at.z:F2}){(kv.Value.worst != 0 ? $", scarto {kv.Value.worst * 100:F0} cm" : "")}");
        return s.ToString();
    }

    /// <summary>Paese (tratti e posti) e bottega: testo con una riga per intersezione.</summary>
    internal static string Run()
    {
        Prepare();
        var found = new Dictionary<string, (int, Vector3, float)>();
        try
        {
            Village(found);
            foreach (var spot in VillageRoutine.Spots.Values)
            {
                var p = new Vector3(spot.X, 0, spot.Z);
                p.y = VillageDay.Ground(p.x, p.z, Canolo.GroundAt(p.x, p.z));
                Sample(found, $"posto {spot.Id}", p);
            }
            Shop(found);
        }
        finally { Cleanup(); }
        return Report(found);
    }

    // ---------------------------------------------------------------- dal vivo

    /// <summary>Registra ogni 0,25 s di gioco distanze tra figure, figure nei modelli (anche pezzo per pezzo, per le pose) e piedi.</summary>
    internal sealed class Recorder : MonoBehaviour
    {
        class Run { public float now, max, total, worst = 9; public Vector3 at; public int seen; }
        readonly Dictionary<string, Run> pairs = new Dictionary<string, Run>(), models = new Dictionary<string, Run>(), poses = new Dictionary<string, Run>();
        readonly Dictionary<VillageFigure, Vector3> last = new Dictionary<VillageFigure, Vector3>();
        const float Every = .25f;
        float next;
        int samples;

        static void Mark(Dictionary<string, Run> d, string key, Vector3 at, float value, HashSet<string> live)
        {
            if (!d.TryGetValue(key, out var r)) d[key] = r = new Run { at = at };
            r.now += Every; r.total += Every; r.seen++;
            r.max = Mathf.Max(r.max, r.now);
            r.worst = Mathf.Min(r.worst, value);
            live.Add(key);
        }

        static string Who(VillageFigure f) => f.name + (f.Seated ? " (seduto)" : "") + (f.Gesto != Gesture.Nessuno ? " " + f.Gesto : "");

        void LateUpdate()
        {
            if (Time.time < next) return;
            next = Time.time + Every;
            samples++;
            var figures = FindObjectsByType<VillageFigure>(FindObjectsSortMode.None);
            var bodies = figures.Select(f => (name: f.name, p: f.transform.position)).ToList();
            if (WorldAnchors.Player) bodies.Add(("Giocatore", WorldAnchors.Player.position));
            var live = new HashSet<string>();
            for (int i = 0; i < bodies.Count; i++)
                for (int j = i + 1; j < bodies.Count; j++)
                {
                    float d = Vector2.Distance(new Vector2(bodies[i].p.x, bodies[i].p.z), new Vector2(bodies[j].p.x, bodies[j].p.z));
                    if (d < 2 * .265f - .05f) // sagome sovrapposte di oltre 5 cm
                        Mark(pairs, string.CompareOrdinal(bodies[i].name, bodies[j].name) < 0 ? bodies[i].name + " / " + bodies[j].name : bodies[j].name + " / " + bodies[i].name, bodies[i].p, d, live);
                }

            foreach (var g in temp) g.SetActive(true);
            Physics.SyncTransforms();
            foreach (var f in figures)
            {
                var p = f.transform.position;
                bool still = last.TryGetValue(f, out var before) && (before - p).sqrMagnitude < 1e-4f;
                last[f] = p;
                if (!still)
                {
                    foreach (var name in Hits(p).Distinct()) if (!OwnSeat(name, p)) Mark(models, f.name + " | " + name, p, 0, live);
                    float feet = p.z < 0 || p.x < 90 ? Feet(p) : 0;
                    if (Mathf.Abs(feet) > .03f) Mark(models, f.name + " | piedi", p, -Mathf.Abs(feet), live);
                    continue;
                }
                // fermi: ogni pezzo del corpo, un po' ristretto (la sezione è un'ellisse) contro i modelli
                foreach (var part in f.GetComponentsInChildren<MeshFilter>())
                {
                    var t = part.transform;
                    var half = t.lossyScale * .33f;
                    foreach (var c in Physics.OverlapBox(t.position, new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z)), t.rotation, 1 << Layer))
                        Mark(poses, Who(f) + " | " + t.name + " in " + c.name, p, 0, live);
                }
            }
            foreach (var g in temp) g.SetActive(false);
            foreach (var d in new[] { pairs, models, poses })
                foreach (var kv in d) if (!live.Contains(kv.Key)) kv.Value.now = 0;
        }

        internal string Result()
        {
            var s = new StringBuilder($"{samples} campioni\n");
            foreach (var (title, d) in new[] { ("FIGURE TRA LORO", pairs), ("IN CAMMINO", models), ("DA FERMI", poses) })
            {
                s.AppendLine($"== {title}: {d.Count} ({d.Count(k => k.Value.max > .3f)} oltre 0,3 s)");
                foreach (var kv in d.OrderByDescending(k => k.Value.max))
                    s.AppendLine($"{kv.Key.Replace("\n", " ")} | max {kv.Value.max:F2}s tot {kv.Value.total:F1}s ({kv.Value.at.x:F2}; {kv.Value.at.y:F2}; {kv.Value.at.z:F2}){(d == pairs ? $" dist min {kv.Value.worst:F2}" : "")}");
            }
            return s.ToString();
        }
    }

    internal static Recorder Record()
    {
        Prepare();
        foreach (var g in temp) g.SetActive(false); // i collider di prova non devono pesare sul gioco
        return new GameObject("Registratore percorsi").AddComponent<Recorder>();
    }

    internal static string StopRecording()
    {
        var r = Object.FindAnyObjectByType<Recorder>();
        if (!r) return "nessuna registrazione";
        var text = r.Result();
        Object.DestroyImmediate(r.gameObject);
        Cleanup();
        return text;
    }

    [MenuItem("Bottega/Registra figure (avvia o ferma, in Play)")]
    static void Toggle()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Registra figure: avviare prima il Play."); return; }
        if (Object.FindAnyObjectByType<Recorder>()) Debug.Log(StopRecording()); else Record();
    }

    [MenuItem("Bottega/Verifica percorsi (in Play)")]
    static void Menu()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Verifica percorsi: avviare prima il Play."); return; }
        Debug.Log(Run());
    }
}
#endif
