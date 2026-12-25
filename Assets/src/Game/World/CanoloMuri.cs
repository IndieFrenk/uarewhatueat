using System.Collections.Generic;
using UnityEngine;

// Collisioni del paese: prismi verticali (solo pareti) sulle impronte, fusi in un MeshCollider per cella; nastro stradale calpestabile.
// Le stesse regole stanno in design/modelli-3d/strumenti/verifica_percorsi.py: se cambiano qui, cambiano la'.
public static partial class Canolo
{
    const float CellaMuri = 100, RaggioVarco = 2.4f, Sporgenza = 1.5f;
    static readonly Dictionary<(int, int), (List<Vector3> v, List<int> t)> muri = new Dictionary<(int, int), (List<Vector3>, List<int>)>();
    static readonly Dictionary<string, Vector2[]> impronte = new Dictionary<string, Vector2[]>();   // sagome vere dei modelli, nel loro riferimento
    static readonly Dictionary<string, Vector2[]> inviluppi = new Dictionary<string, Vector2[]>();

    // Parete fra due punti, a due facce: da y0 a y1.
    static void Parete(Vector2 a, Vector2 b, float y0, float y1)
    {
        var k = (Mathf.FloorToInt(a.x / CellaMuri), Mathf.FloorToInt(a.y / CellaMuri));
        if (!muri.TryGetValue(k, out var m)) muri[k] = m = (new List<Vector3>(), new List<int>());
        int i = m.v.Count;
        m.v.Add(new Vector3(a.x, y0, a.y)); m.v.Add(new Vector3(b.x, y0, b.y)); m.v.Add(new Vector3(b.x, y1, b.y)); m.v.Add(new Vector3(a.x, y1, a.y));
        m.t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i, i + 2, i + 1, i, i + 3, i + 2 });
    }

    // Prisma sull'impronta (2 punti = un tratto di recinto).
    static void Muro(IReadOnlyList<Vector2> p)
    {
        if (p.Count < 2) return;
        float y0 = float.MaxValue, y1 = float.MinValue;
        foreach (var q in p) { float g = Ground(q.x, q.y); y0 = Mathf.Min(y0, g); y1 = Mathf.Max(y1, g); }
        for (int i = 0; i < (p.Count > 2 ? p.Count : 1); i++) Parete(p[i], p[(i + 1) % p.Count], y0 - 1, y1 + 3);
    }

    static void Tronco(float x, float z, float r) =>
        Muro(new[] { new Vector2(x - r, z), new Vector2(x, z - r), new Vector2(x + r, z), new Vector2(x, z + r) });

    static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

    // Impronta posata. Porte: cio' che sporge davanti a una porta per meno di 1,5 m (pali, gradini, pensiline) non deve chiuderla.
    static Vector2[] Posata(Vector2[] locale, Vector3 pos, Quaternion rot) =>
        System.Array.ConvertAll(locale, q => XZ(pos + rot * new Vector3(q.x, 0, q.y)));

    static void Rientra(Vector2[] p, Vector2 porta, Vector2 fuori)
    {
        float max = float.MinValue;
        foreach (var q in p) max = Mathf.Max(max, Vector2.Dot(q - porta, fuori));
        if (max > Sporgenza) return;
        for (int i = 0; i < p.Length; i++) p[i] -= fuori * Mathf.Max(0, Vector2.Dot(p[i] - porta, fuori));
    }

    static void MuroCasa(Dictionary<string, object> o, Vector3 pos, Quaternion rot)
    {
        if (impronte.TryGetValue((string)o["m"], out var vera)) { Muro(Posata(vera, pos, rot)); return; }
        var p = L(o["p"]);
        var q = new Vector2[p.Count / 2];
        for (int i = 0; i < q.Length; i++) q[i] = new Vector2(F(p[2 * i]), F(p[2 * i + 1]));
        if (o.TryGetValue("i", out var porte))
            foreach (var porta in L(porte))
            {
                var d = L(porta);
                Rientra(q, XZ(pos + rot * new Vector3(F(d[0]), 0, F(d[1]))), XZ(rot * new Vector3(F(d[2]), 0, F(d[3]))));
            }
        Muro(q);
    }

    static bool Contiene(string m, params string[] parole)
    {
        foreach (var s in parole) if (m.Contains(s)) return true;
        return false;
    }

    // Cancelli aperti davanti alle porte chiuse da recinti (chiave "varchi").
    static bool InVarco(float x, float z)
    {
        if (!lay.TryGetValue("varchi", out var v)) return false;
        foreach (var q in L(v)) if ((V2(q) - new Vector2(x, z)).magnitude < RaggioVarco) return true;
        return false;
    }

    // Collider di un arredo senza "blocco": tronco per gli alberi, altrimenti l'inviluppo del modello fino a 2,2 m.
    static void MuroArredo(string m, Vector3 pos, Quaternion rot, float scala)
    {
        if (m.Contains("piazzale_chiesa")) { Platea(m, pos, rot, scala); return; }
        if (Contiene(m, "chiesa_", "panificio", "area_picnic")) { Esatto(m, pos, rot, scala); return; }   // si passa sotto il portico e fra i tavoli
        if (Contiene(m, "cordolo", "prato_bordo", "parco_giochi", "scalinata")) return;   // bassi o calpestabili
        if (Contiene(m, "cedro", "pino", "castagno", "ulivo")) { Tronco(pos.x, pos.z, .3f); return; }
        var h = Inviluppo(m);
        if (h != null) Muro(Posata(System.Array.ConvertAll(h, q => q * scala), pos, rot));
    }

    // Collider con la forma vera del modello: solo per i pochi luoghi con portici e rientranze.
    static void Esatto(string nome, Vector3 pos, Quaternion rot, float scala)
    {
        var parti = Veg(nome);
        if (parti == null) return;
        var mondo = Matrix4x4.TRS(pos, rot, Vector3.one * scala);
        var vs = new List<Vector3>();
        var ts = new List<int>();
        foreach (var p in parti)
        {
            var v = p.mesh.vertices;
            foreach (int i in p.mesh.GetTriangles(p.sub)) { ts.Add(vs.Count); vs.Add((mondo * p.local).MultiplyPoint3x4(v[i])); }
        }
        Solido("Muri " + nome.Substring(nome.LastIndexOf('/') + 1), vs, ts, 2);
    }

    static Vector2[] Inviluppo(string nomi)
    {
        if (inviluppi.TryGetValue(nomi, out var h)) return h;
        VegPart[] parti = null;
        foreach (var n in nomi.Split('|')) if ((parti = Veg(n)) != null) break;
        if (parti == null) return null;
        var pts = new List<Vector2>();
        bool casa = nomi.Contains("casa_");   // il fronte delle case del viale e' z = 0: soglie e sporti non contano
        foreach (var p in parti)
            foreach (var v0 in p.mesh.vertices)
            {
                var v = p.local.MultiplyPoint3x4(v0);
                if (v.y >= -.2f && v.y <= 2.2f) pts.Add(new Vector2(v.x, casa ? Mathf.Max(v.z, 0) : v.z));
            }
        return inviluppi[nomi] = Convesso(pts);
    }

    // Inviluppo convesso (catena monotona).
    static Vector2[] Convesso(List<Vector2> p)
    {
        p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        var h = new List<Vector2>();
        for (int giro = 0; giro < 2; giro++)
        {
            int inizio = h.Count;
            foreach (var q in p)
            {
                while (h.Count >= inizio + 2)
                {
                    Vector2 a = h[h.Count - 2], b = h[h.Count - 1];
                    if ((b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x) > 0) break;
                    h.RemoveAt(h.Count - 1);
                }
                h.Add(q);
            }
            if (h.Count > 0) h.RemoveAt(h.Count - 1);
            p.Reverse();
        }
        return h.ToArray();
    }

    // Il piazzale della chiesa a ovest sta fino a 1,8 m sopra il terreno: il selciato si calpesta, sotto i bordi alti non si passa.
    static void Platea(string nome, Vector3 pos, Quaternion rot, float scala)
    {
        var parti = Veg(nome);
        if (parti == null) return;
        var mondo = Matrix4x4.TRS(pos, rot, Vector3.one * scala);
        var vs = new List<Vector3>();
        var ts = new List<int>();
        var lati = new Dictionary<(Vector3Int, Vector3Int), (Vector3, Vector3, int)>();   // lati usati da un solo triangolo = bordo
        foreach (var p in parti)
        {
            if (!p.mat.name.StartsWith("selciato")) continue;
            var v = p.mesh.vertices;
            var idx = p.mesh.GetTriangles(p.sub);
            for (int i = 0; i < idx.Length; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = (mondo * p.local).MultiplyPoint3x4(v[idx[i + k]]), b = (mondo * p.local).MultiplyPoint3x4(v[idx[i + (k + 1) % 3]]);
                    ts.Add(vs.Count); vs.Add(a);
                    Vector3Int ia = Vector3Int.RoundToInt(a * 20), ib = Vector3Int.RoundToInt(b * 20);
                    var c = lati.ContainsKey((ib, ia)) ? (ib, ia) : (ia, ib);
                    lati[c] = (a, b, lati.TryGetValue(c, out var l) ? l.Item3 + 1 : 1);
                }
        }
        if (vs.Count == 0) return;
        int n = ts.Count;
        for (int i = 0; i < n; i += 3) ts.AddRange(new[] { ts[i], ts[i + 2], ts[i + 1] });   // doppia faccia
        Solido("Platea della chiesa", vs, ts, 0);
        foreach (var (a, b, usi) in lati.Values)
        {
            if (usi > 1) continue;
            int m = Mathf.CeilToInt(Vector3.Distance(a, b) / 2);
            for (int i = 0; i < m; i++)
            {
                Vector3 p0 = Vector3.Lerp(a, b, (float)i / m), p1 = Vector3.Lerp(a, b, (float)(i + 1) / m), c = (p0 + p1) / 2;
                float g = Ground(c.x, c.z);
                if (c.y - g > .35f) Parete(XZ(p0), XZ(p1), g - .5f, c.y - .02f);
            }
        }
    }

    static int trisSolidi, nSolidi;
    static Transform solidi;

    static void Solido(string nome, List<Vector3> v, List<int> t, int layer)
    {
        var mesh = new Mesh { name = nome, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(v);
        mesh.SetTriangles(t, 0);
        var go = new GameObject(nome) { layer = layer, isStatic = true };
        go.transform.SetParent(solidi, false);
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        nSolidi++; trisSolidi += t.Count / 3;
    }

    // Le strade sono nastri sopra il Terrain: stessa geometria come suolo, senza affondarci. Da chiamare subito dopo Strade().
    static void SuoloStrade()
    {
        foreach (var kv in meshes)
            if (kv.Key.Item1 == asphalt || kv.Key.Item1 == dirt) Solido("Suolo strade", kv.Value.v, kv.Value.t, 0);
    }

    // Layer 2 (Ignore Raycast): fermano il giocatore senza coprire porte e cartelli ne' contare come suolo per gli NPC.
    static void ChiudiMuri()
    {
        foreach (var m in muri.Values) Solido("Muri", m.v, m.t, 2);
        muri.Clear();
    }
}
