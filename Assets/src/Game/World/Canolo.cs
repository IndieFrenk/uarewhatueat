using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Il mondo fuori dal negozio e' Canolo Nuovo (RC) vero: rilievo EU-DEM come Terrain, edifici, strade, recinti, bosco, serra e laghetto di OpenStreetMap.
/// Dati in Resources/canolo_osm.json (metri locali: x est, z sud) e canolo_quote.json (griglia 81x81 non uniforme, fitta al centro).
/// TRASFORMAZIONE OSM -> Unity: rotazione + traslazione, (E, N) = (x_osm, -z_osm); x_unity = cos*E - sin*N + TX, z_unity = sin*E + cos*N + TZ, y = quota - quota di Viale Europa
/// davanti alla bottega. I tre numeri (rot, TX, TZ) stanno in Resources/canolo_nuova.json, scritti da design/modelli-3d/strumenti/canolo_nuova.py: la sagoma vera della bottega
/// (Alimentari da Anna, Viale Europa 28) coincide con il negozio di WorldBuilder, fronte a z = -0,45 verso -z, in asse con Via Manzoni; il nord e' ruotato di ~-137 gradi.
/// Resources/canolo_nuova.json descrive anche l'area giocabile: Viale Europa (raddrizzata, z = -6), cordoli e marciapiedi, un tratto di Via Manzoni, il piazzale con il
/// chiosco-bar di fronte alla bottega, la fila di case a nord (bottega, casa ocra del protagonista, grigia, schiere), parco giochi, tettoia, cedri e la pineta fitta dietro il chiosco.
/// Il giocatore cammina in tutto il paese: collider in CanoloMuri.cs, bordo esterno (chiave "confine") in Confine.cs.
/// Edifici: modelli v5 (stile v4, Resources/Models/v5/canolo/b<id OSM>.obj + edifici.json con la posa, da canolo_v5.py), posati sul Terrain e combinati per (materiale, cella);
/// dove il modello manca resta l'estrusione della sagoma. Gli edifici sostituiti dai modelli di Resources/Models/v5/nuova (lista "sostituiti") non si disegnano.
/// Tutto combinato in mesh per (materiale, cella 400 m). Collider: Terrain, strade, marciapiedi, prismi sulle impronte, scatole su chiosco e arredi.
/// Dati: (c) OpenStreetMap contributors (ODbL); quote EU-DEM 25 m. Vedi CREDITS.md.
/// </summary>
public static partial class Canolo
{
    public const string Credit = "Mappa: © OpenStreetMap contributors (ODbL). Rilievo: EU-DEM.";

    // trasformazione OSM -> Unity: valori di canolo_nuova.py (si rileggono da canolo_nuova.json; questi servono solo se il file manca)
    static float rotDeg = -137.1203f, TX = 147.93f, TZ = -56.395f, cs = -.7328f, sn = -.6805f;
    const float Half = 2500, Blend = 30, PlateauY = -.15f, Cell = 400, RoadY = -6f;
    const float CellNear = 50, NearDist = 200;      // cella di fusione dei modelli v5: 50 m entro 200 m dall'area giocabile (culling), altrove 400 m
    const int N = 1025, A = 512;                   // heightmap e alphamap del Terrain (5 km di lato)
    // terreno piatto lungo la fila di case, Viale Europa, il piazzale e il chiosco (il negozio sta a y = 0; fuori raccordo dolce di 30 m con il rilievo vero); Play = ingombro dell'area giocabile (niente alberi sparsi).
    // Le stanze di casa e bar (WorldBuilder) stanno fuori dal Terrain (x > 3 km): niente scavi sotto il paese.
    static readonly Rect Plateau = Rect.MinMaxRect(-40, -22, 46, 14), Play = Rect.MinMaxRect(-66, -100, 66, 8);
    static readonly Vector2 Center = new Vector2(3, -5);

    static readonly Color[] Pines = { new Color(.1f, .25f, .12f), new Color(.12f, .28f, .14f), new Color(.08f, .22f, .13f) };
    static readonly Color Dirt = new Color(.5f, .42f, .3f), Water = new Color(.16f, .28f, .36f), Litter = new Color(.2f, .16f, .1f);

    // ---------------- LAYOUT (canolo_nuova.json) ----------------

    static Dictionary<string, object> lay;
    static Vector2 zoneC;
    static float zoneR;
    static readonly HashSet<long> replaced = new HashSet<long>();

    static float F(object o) => (float)(double)o;
    static List<object> L(object o) => (List<object>)o;
    static Dictionary<string, object> Dc(object o) => (Dictionary<string, object>)o;
    static Vector2 V2(object o) { var a = L(o); return new Vector2(F(a[0]), F(a[1])); }
    static float Fd(Dictionary<string, object> d, string k, float def) => d.TryGetValue(k, out var v) ? F(v) : def;

    /// <summary>Il file canolo_nuova.json (cache; vuoto se manca). Imposta anche la trasformazione OSM -> Unity.</summary>
    internal static Dictionary<string, object> Layout()
    {
        if (lay != null) return lay;
        var a = Resources.Load<TextAsset>("canolo_nuova");
        lay = a != null ? Dc(Mini.Parse(a.text)) : new Dictionary<string, object>();
        replaced.Clear();
        zoneR = 0;
        if (lay.TryGetValue("trasformazione", out var tr))
        {
            var t = Dc(tr);
            rotDeg = F(t["rot"]); TX = F(t["tx"]); TZ = F(t["tz"]);
            cs = Mathf.Cos(rotDeg * Mathf.Deg2Rad); sn = Mathf.Sin(rotDeg * Mathf.Deg2Rad);
            var z = Dc(lay["zona"]);
            zoneC = new Vector2(F(z["cx"]), F(z["cz"])); zoneR = F(z["r"]);
            foreach (var id in L(lay["sostituiti"])) replaced.Add((long)(double)id);
        }
        return lay;
    }

    /// <summary>Punto OSM (x est, z sud) -> Unity (x, z).</summary>
    static Vector2 ToU(float x, float z) { float E = x, Nn = -z; return new Vector2(cs * E - sn * Nn + TX, sn * E + cs * Nn + TZ); }

    /// <summary>Unity (x, z) -> punto OSM (x est, z sud).</summary>
    static Vector2 ToOsm(float X, float Z)
    {
        float a = X - TX, b = Z - TZ;
        return new Vector2(cs * a + sn * b, -(-sn * a + cs * b));
    }

    /// <summary>Porta di gioco ("bar" o "casa") e punto d'uscita davanti, in Unity, da canolo_nuova.json. false se il file manca.</summary>
    internal static bool TryDoor(string which, out Vector3 door, out float yaw, out Vector3 exit, out float exitYaw)
    {
        door = exit = default; yaw = exitYaw = 0;
        if (!Layout().TryGetValue(which, out var o) || !Dc(o).TryGetValue("porta", out var po)) return false;
        var p = Dc(po); var u = Dc(p["uscita"]);
        door = new Vector3(F(p["x"]), 0, F(p["z"])); yaw = F(p["yaw"]);
        exit = new Vector3(F(u["x"]), 0, F(u["z"])); exitYaw = F(u["yaw"]);
        return true;
    }

    /// <summary>Quota del terreno a (x, z) Unity. In Play la scena e' gia' cotta e la heightmap non c'e': si legge il Terrain.</summary>
    internal static float GroundAt(float x, float z)
    {
        if (ht != null) return Ground(x, z);
        var t = Terrain.activeTerrain;
        return t ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0;
    }

    class Poly { public long id; public Vector2[] p; public Dictionary<string, object> tag; public Rect bb; }

    // griglia del rilievo (come canolo_geo.py: coordinate_griglia) e quote relative al centro piazza
    static float[] gx;
    static float[,] gh;
    static float hRef;
    // heightmap finale (y in metri) del Terrain: la stessa posa edifici, strade e alberi
    static float[,] ht;
    static float x0, z0, step, yMin, yMax;
    static float[] waterY;
    static bool[,] forest;
    static System.Random rnd;
    static readonly Dictionary<(Material, int, int, bool), MB> meshes = new Dictionary<(Material, int, int, bool), MB>();
    static readonly List<Vector4> boxes = new List<Vector4>();   // ingombri edifici (minx, minz, maxx, maxz): niente alberi
    static readonly List<Vector3> roadPts = new List<Vector3>(); // x, z, raggio: niente alberi sulle strade
    static int nBuild, nTrees, nModels, nNuovi;
    static bool litterOnTerrain;   // lettiera della pineta dipinta nell'alphamap (pack presente): Pineta() non posa la griglia
    static Material asphalt, dirt, litter;   // materiali del suolo (texture del pack MicroVerse-Extras se c'e', altrimenti procedurale/colore), ricreati a ogni costruzione
    static Transform root;
    static Dictionary<long, Pose> poses;                                   // posa dei modelli v5 per id OSM
    static readonly Dictionary<string, Material> sharedMats = new Dictionary<string, Material>(); // un solo Material per MatKey (texture + colore quantizzato): i modelli ne portano uno a testa per ogni tinta
    static readonly Dictionary<(Material, int, int, bool), List<CombineInstance>> placed = new Dictionary<(Material, int, int, bool), List<CombineInstance>>();

    class Pose { public float cx, cz, r, w, d; public int lod; }

    public static void Build()
    {
        var osmA = Resources.Load<TextAsset>("canolo_osm");
        var qA = Resources.Load<TextAsset>("canolo_quote");
        if (osmA == null || qA == null) { Debug.LogError("Canolo: mancano Resources/canolo_osm.json o canolo_quote.json"); return; }
        rnd = new System.Random(1990);
        meshes.Clear(); placed.Clear(); boxes.Clear(); roadPts.Clear(); nBuild = nTrees = nModels = nNuovi = nTris = 0;
        vegParts.Clear(); sharedMats.Clear(); missing.Clear(); asphalt = dirt = litter = null;   // niente cache da una costruzione all'altra (un modello non leggibile non deve restare "assente" per tutta la sessione)
        muri.Clear(); impronte.Clear(); inviluppi.Clear(); nSolidi = trisSolidi = 0;
        lay = null; // si rilegge canolo_nuova.json (e la trasformazione) a ogni costruzione
        Layout();
        LoadGrid(qA.text);
        var osm = (Dictionary<string, object>)Mini.Parse(osmA.text);
        var water = Polys(osm, "acque", true);
        var forests = Polys(osm, "boschi", true);
        var g = WorldBuilder.Group("Canolo");
        root = g;
        solidi = WorldBuilder.Group("Collisioni", g);
        LoadPoses();

        HeightMap(water);
        Terreno(g, forests);
        Ingombri();
        EdificiNuovi();
        foreach (var b in Polys(osm, "edifici", true)) Edificio(b, false);
        foreach (var b in Polys(osm, "serre", true)) Edificio(b, true);
        Strade(Polys(osm, "strade", false));
        SuoloStrade();
        Recinti(Polys(osm, "recinti", false));
        for (int k = 0; k < water.Count; k++) Acqua(water[k], waterY[k]);
        Alberi(osm);
        Nuova(g);
        ChiudiMuri();
        var (nRend, cells) = Flush(g);

        var cam = Camera.main; // il Terrain arriva a 2,5 km
        if (cam != null) cam.farClipPlane = Mathf.Max(cam.farClipPlane, 6000f);
        Debug.Log($"Canolo: {nBuild} edifici ({nModels} modelli v5, {nNuovi} nuovi), {nTrees} alberi, {nTris} triangoli di modelli v5 (vegetazione, case, arredo, pineta), {nRend} mesh combinate (= renderer; {sharedMats.Count} materiali fusi). Celle piu' pesanti: {cells}. Collisioni: {nSolidi} MeshCollider, {trisSolidi} triangoli");
    }

    // ---------------- DATI ----------------

    static void LoadGrid(string json)
    {
        var d = (Dictionary<string, object>)Mini.Parse(json);
        int n = (int)(double)d["n"];
        var q = (Dictionary<string, object>)d["quote"];
        gx = new float[n];
        gh = new float[n, n];
        for (int i = 0; i < n; i++)
        {
            float t = -1f + 2f * i / (n - 1);
            gx[i] = 5000f * (.12f * t + .88f * t * Mathf.Abs(t));
            for (int j = 0; j < n; j++) gh[j, i] = (float)(double)q[i + "," + j]; // chiave "i,j": i su x, j su z
        }
        var r0 = ToOsm(3, RoadY);
        hRef = Quote(r0.x, r0.y) - PlateauY;   // Viale Europa davanti alla bottega sta a PlateauY: il marciapiede (+0,15) combacia con il pavimento del negozio (y = 0)
    }

    static int Idx(float v)
    {
        int i = System.Array.BinarySearch(gx, v);
        return Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, gx.Length - 2);
    }

    // Quota assoluta nel punto OSM (x est, z sud): interpolazione sulla griglia non uniforme, due triangoli per cella.
    static float Quote(float x, float z)
    {
        int i = Idx(x), j = Idx(z);
        float u = Mathf.Clamp01((x - gx[i]) / (gx[i + 1] - gx[i])), v = Mathf.Clamp01((z - gx[j]) / (gx[j + 1] - gx[j]));
        float h00 = gh[j, i], h10 = gh[j, i + 1], h01 = gh[j + 1, i], h11 = gh[j + 1, i + 1];
        return u >= v ? h00 + (h10 - h00) * u + (h11 - h10) * v : h00 + (h11 - h01) * u + (h01 - h00) * v;
    }

    static List<Poly> Polys(Dictionary<string, object> d, string key, bool closed)
    {
        var r = new List<Poly>();
        foreach (Dictionary<string, object> o in (List<object>)d[key])
        {
            var pts = (List<object>)o["pts"];
            int n = pts.Count;
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) { var a = (List<object>)pts[i]; p[i] = ToU((float)(double)a[0], (float)(double)a[1]); }
            if (closed && n > 1 && p[0] == p[n - 1]) System.Array.Resize(ref p, n - 1);
            var bb = Rect.MinMaxRect(p[0].x, p[0].y, p[0].x, p[0].y);
            foreach (var q in p) bb = Rect.MinMaxRect(Mathf.Min(bb.xMin, q.x), Mathf.Min(bb.yMin, q.y), Mathf.Max(bb.xMax, q.x), Mathf.Max(bb.yMax, q.y));
            r.Add(new Poly { id = (long)(double)o["id"], p = p, tag = (Dictionary<string, object>)o["tag"], bb = bb });
        }
        return r;
    }

    static void LoadPoses()
    {
        poses = null;
        var a = Resources.Load<TextAsset>("Models/v5/canolo/edifici");
        if (a == null) return;
        poses = new Dictionary<long, Pose>();
        var d = (Dictionary<string, object>)Mini.Parse(a.text);
        foreach (Dictionary<string, object> o in (List<object>)d["edifici"])
        {
            float F(string k) => (float)(double)o[k];
            poses[(long)(double)o["id"]] = new Pose { cx = F("cx"), cz = F("cz"), r = F("r"), w = F("w"), d = F("d"), lod = (int)F("lod") };
        }
    }

    // ---------------- TERRENO ----------------

    static float Dist(Rect r, float x, float z)
    {
        float dx = Mathf.Max(Mathf.Max(r.xMin - x, x - r.xMax), 0), dz = Mathf.Max(Mathf.Max(r.yMin - z, z - r.yMax), 0);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Vero se (x,z) sta entro m metri dall'area giocabile (ingombro Play).
    static bool InPlay(float x, float z, float m) => Dist(Play, x, z) < m;

    // Quota (m) del terreno: rilievo vero, piatto attorno alla bottega con raccordo dolce, piu' la scarpata verso la pineta (foto 06).
    static float Base(float X, float Z)
    {
        var o = ToOsm(X, Z);
        float h = Quote(o.x, o.y) - hRef;
        h = Mathf.Lerp(PlateauY, h, Mathf.SmoothStep(0, 1, Dist(Plateau, X, Z) / Blend));
        return h + Scarpata(X, Z);
    }

    // Scarpata di +1,2 m dietro il piazzale: sale subito dietro la scalinata (x < 14,9: comprende la colonna di vertici a x 14,65, altrimenti il pianerottolo resta sospeso; a partire da z = -15,5) e dietro chiosco, fontana e tettoie (da z = -20,5). Si raccorda in x
    // sul lato di Via Manzoni (7..10) e a est (44..52), e a sud oltre z = -110.
    static float Scarpata(float X, float Z)
    {
        float start = Mathf.Lerp(-15.5f, -20.5f, Mathf.SmoothStep(0, 1, (X - 14.9f) / 1.5f));
        float up = Mathf.SmoothStep(0, 1, (start - Z) / 2.6f);
        float wx = Mathf.SmoothStep(0, 1, (X - 7f) / 3f) * (1 - Mathf.SmoothStep(0, 1, (X - 44f) / 8f));
        float wz = 1 - Mathf.SmoothStep(0, 1, (-110f - Z) / 20f);
        return 1.2f * up * wx * wz;
    }

    static void HeightMap(List<Poly> water)
    {
        x0 = -Half; z0 = -Half; step = 2 * Half / (N - 1);
        waterY = new float[water.Count];
        for (int k = 0; k < water.Count; k++)
        {
            float m = float.MaxValue; // il pelo dell'acqua sta alla quota più bassa della riva
            foreach (var p in water[k].p) m = Mathf.Min(m, Base(p.x, p.y));
            waterY[k] = m - .2f;
        }
        ht = new float[N, N];
        yMin = float.MaxValue; yMax = float.MinValue;
        for (int zi = 0; zi < N; zi++)
            for (int xi = 0; xi < N; xi++)
            {
                float X = x0 + xi * step, Z = z0 + zi * step, h = Base(X, Z);
                for (int k = 0; k < water.Count; k++)
                    if (water[k].bb.Contains(new Vector2(X, Z)) && Inside(water[k].p, X, Z)) h = Mathf.Min(h, waterY[k] - 1.2f); // il laghetto è scavato
                ht[zi, xi] = h;
                yMin = Mathf.Min(yMin, h); yMax = Mathf.Max(yMax, h);
            }
    }

    // Quota del Terrain così come è disegnato (bilineare sulla heightmap).
    static float Ground(float X, float Z)
    {
        float fx = Mathf.Clamp((X - x0) / step, 0, N - 1.001f), fz = Mathf.Clamp((Z - z0) / step, 0, N - 1.001f);
        int i = (int)fx, j = (int)fz;
        float u = fx - i, v = fz - j;
        return Mathf.Lerp(Mathf.Lerp(ht[j, i], ht[j, i + 1], u), Mathf.Lerp(ht[j + 1, i], ht[j + 1, i + 1], u), v);
    }

    static bool Inside(Vector2[] p, float x, float z)
    {
        bool in_ = false;
        for (int a = 0, b = p.Length - 1; a < p.Length; b = a++)
            if ((p[a].y > z) != (p[b].y > z) && x < (p[b].x - p[a].x) * (z - p[a].y) / (p[b].y - p[a].y) + p[a].x) in_ = !in_;
        return in_;
    }

    // Maschera dei boschi sulla griglia del Terrain (riempimento a righe, pari-dispari).
    static void ForestMask(List<Poly> forests)
    {
        int M = N - 1;
        forest = new bool[M, M];
        var xs = new List<float>();
        foreach (var f in forests)
        {
            var p = f.p;
            int r0 = Mathf.Max(0, Mathf.FloorToInt((f.bb.yMin - z0) / step)), r1 = Mathf.Min(M - 1, Mathf.CeilToInt((f.bb.yMax - z0) / step));
            for (int r = r0; r <= r1; r++)
            {
                float z = z0 + (r + .5f) * step;
                xs.Clear();
                for (int a = 0, b = p.Length - 1; a < p.Length; b = a++)
                    if ((p[a].y > z) != (p[b].y > z)) xs.Add(p[a].x + (z - p[a].y) / (p[b].y - p[a].y) * (p[b].x - p[a].x));
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    int c0 = Mathf.Max(0, Mathf.CeilToInt((xs[k] - x0) / step - .5f)), c1 = Mathf.Min(M - 1, Mathf.FloorToInt((xs[k + 1] - x0) / step - .5f));
                    for (int c = c0; c <= c1; c++) forest[r, c] = true;
                }
            }
        }
    }

    static bool InForest(float X, float Z)
    {
        int c = Mathf.FloorToInt((X - x0) / step), r = Mathf.FloorToInt((Z - z0) / step);
        return c >= 0 && r >= 0 && c < N - 1 && r < N - 1 && forest[r, c];
    }

    static Texture2D Noise(Color a, Color b)
    {
        var t = new Texture2D(16, 16) { wrapMode = TextureWrapMode.Repeat };
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) { var c = Color.Lerp(a, b, (float)rnd.NextDouble()); c.a = 0; t.SetPixel(i, j, c); } // alfa = smoothness del Terrain URP: 0 = opaco
        t.Apply();
        return t;
    }

    // TerrainLayer del pack MicroVerse-Extras (in .gitignore): solo nell'editor e solo se esiste; altrimenti null.
    static TerrainLayer Pack(string name)
    {
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/MicroVerse-Extras/Terrain Textures/Layers/" + name + ".terrainlayer");
#else
        return null;
#endif
    }

    static bool PackHas(string name) { var l = Pack(name); return l != null && l.diffuseTexture != null; }

    // Strato del Terrain: le texture del pack (copia, con la dimensione di tile scelta qui) oppure la texture di ripiego.
    static TerrainLayer Layer(string pack, Texture2D fallback, float tile)
    {
        var p = Pack(pack);
        if (p == null || p.diffuseTexture == null) return new TerrainLayer { diffuseTexture = fallback, tileSize = new Vector2(tile, tile) };
        return new TerrainLayer { diffuseTexture = p.diffuseTexture, normalMapTexture = p.normalMapTexture, maskMapTexture = p.maskMapTexture, tileSize = new Vector2(tile, tile) };
    }

    // Materiale del suolo con texture planare (le mesh combinate hanno uv = x, z in metri; la scala del materiale e' 1/tile). Texture del pack se c'e', altrimenti 'proc' (puo' essere null:
    // allora resta il colore piatto 'flat'). 'tint' e' il colore moltiplicato alla texture del pack (media chiara).
    static Material GroundMat(string pack, Color flat, Color tint, float tile, Texture2D proc)
    {
        var l = Pack(pack);
        bool fromPack = l != null && l.diffuseTexture != null;
        Texture2D tex = fromPack ? l.diffuseTexture : proc;
        if (tex == null) return WorldBuilder.Mat(flat);
        var m = new Material(WorldBuilder.Mat(flat));
        m.name = "suolo_" + pack;
        m.color = fromPack ? tint : flat * 1.12f;   // la texture procedurale ha media ~0,9
        m.SetTexture("_BaseMap", tex);
        m.mainTextureScale = new Vector2(1f / tile, 1f / tile);
        if (fromPack && l.normalMapTexture != null) { m.SetTexture("_BumpMap", l.normalMapTexture); m.EnableKeyword("_NORMALMAP"); }
        return m;
    }

    // Asfalto grigio scuro e consumato con crepe e rattoppi (Asphalt 01 del pack, o texture procedurale). Tinta 0,46 e tile di 4 m (era 0,62 e 8 m: la grana da vicino sembrava ghiaia grossa e chiara).
    static Material Asphalt() => asphalt != null ? asphalt : asphalt = GroundMat("Asphalt 01", VillageDressing.Asphalt, new Color(.46f, .46f, .45f), 4, AsphaltTex());

    // Terra battuta (Soil 01) per track, path e footway.
    static Material DirtMat() => dirt != null ? dirt : dirt = GroundMat("Soil 01", Dirt, new Color(.7f, .66f, .6f), 4, null);

    // Lettiera d'aghi della pineta (Wood Chips 02).
    static Material LitterMat() => litter != null ? litter : litter = GroundMat("Wood Chips 02", Litter, new Color(.5f, .45f, .4f), 3, null);

    // Texture d'asfalto 256 px / 8 m: grana, due rattoppi (piu' scuri, con bordo), crepe a passeggiata casuale. Generata con un generatore a parte (non tocca 'rnd').
    static Texture2D AsphaltTex()
    {
        const int S = 256;
        var r = new System.Random(77);
        var px = new float[S * S];
        for (int i = 0; i < px.Length; i++) px[i] = .9f + (float)r.NextDouble() * .1f;
        void Patch(int x, int y, int w, int h, float v)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    px[(j % S) * S + i % S] = (i == x || j == y || i == x + w - 1 || j == y + h - 1) ? .55f : v * (.95f + (float)r.NextDouble() * .05f);
        }
        Patch(30, 40, 70, 40, .72f);
        Patch(150, 160, 50, 70, .78f);
        for (int c = 0; c < 6; c++)
        {
            float x = (float)r.NextDouble() * S, y = (float)r.NextDouble() * S, a = (float)r.NextDouble() * Mathf.PI * 2;
            for (int k = 0; k < 90; k++)
            {
                a += ((float)r.NextDouble() - .5f) * .7f;
                x += Mathf.Cos(a); y += Mathf.Sin(a);
                px[(((int)y % S + S) % S) * S + ((int)x % S + S) % S] = .45f;
            }
        }
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var cols = new Color[px.Length];
        for (int i = 0; i < px.Length; i++) cols[i] = new Color(px[i], px[i], px[i], 0);
        t.SetPixels(cols);
        t.Apply();
        return t;
    }

    // Terrain 5x5 km da ht. Tre strati: prato, roccia (pendii ripidi), sottobosco (dentro i poligoni bosco).
    static void Terreno(Transform p, List<Poly> forests)
    {
        ForestMask(forests);
        float range = yMax - yMin + 1;
        var td = new TerrainData { heightmapResolution = N, alphamapResolution = A };
        td.size = new Vector3(2 * Half, range, 2 * Half);
        var hm = new float[N, N];
        for (int zi = 0; zi < N; zi++) for (int xi = 0; xi < N; xi++) hm[zi, xi] = (ht[zi, xi] - yMin) / range;
        td.SetHeights(0, 0, hm);
        // prato verde montano (Grass 03), roccia/ghiaia sui pendii (Gravel 02), sottobosco di aghi (Wood Chips 02): dal pack MicroVerse-Extras se c'e' (solo editor, il pack non e' nel repo), altrimenti le texture a rumore
        td.terrainLayers = new[]
        {
            Layer("Grass 03", Noise(new Color(.25f, .38f, .17f), new Color(.33f, .45f, .2f)), 8),
            Layer("Gravel 02", Noise(new Color(.38f, .35f, .3f), new Color(.5f, .46f, .4f)), 10),
            Layer("Wood Chips 02", Noise(new Color(.12f, .22f, .1f), new Color(.18f, .3f, .14f)), 6),
        };
        // lettiera della pineta (R1 N8): con il pack MicroVerse (solo editor) si dipinge lo strato "Wood Chips 02" nell'alphamap sotto i rettangoli "pineta" (margine di 2,5 m e sfumatura di 8 m;
        // l'alphamap ha un texel ogni ~10 m, quindi il bordo e' morbido); senza pack resta la griglia a +12 cm di Pineta()
        litterOnTerrain = PackHas("Wood Chips 02") && lay.ContainsKey("pineta");
        var litRects = new List<Rect>();
        if (litterOnTerrain)
            foreach (var r in L(lay["pineta"])) { var a = L(r); litRects.Add(Rect.MinMaxRect(F(a[0]) + 2.5f, F(a[1]) + 2.5f, F(a[2]) - 2.5f, F(a[3]) - 2.5f)); }
        float texel = 2 * Half / A;
        var am = new float[A, A, 3];
        for (int zi = 0; zi < A; zi++)
            for (int xi = 0; xi < A; xi++)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt((xi + .5f) * (N - 1) / A), 1, N - 2), j = Mathf.Clamp(Mathf.RoundToInt((zi + .5f) * (N - 1) / A), 1, N - 2);
                float sx = (ht[j, i + 1] - ht[j, i - 1]) / (2 * step), sz = (ht[j + 1, i] - ht[j - 1, i]) / (2 * step);
                float rock = Mathf.SmoothStep(0, 1, (Mathf.Sqrt(sx * sx + sz * sz) - .45f) / .5f);
                float f = forest[zi * 2 + 1, xi * 2 + 1] ? 1 - rock : 0;
                float lit = 0;
                foreach (var r in litRects) lit = Mathf.Max(lit, 1 - Mathf.SmoothStep(0, 1, Dist(r, x0 + (xi + .5f) * texel, z0 + (zi + .5f) * texel) / 8f));
                am[zi, xi, 0] = (1 - rock - f) * (1 - lit);
                am[zi, xi, 1] = rock * (1 - lit);
                am[zi, xi, 2] = 1 - am[zi, xi, 0] - am[zi, xi, 1];
            }
        td.SetAlphamaps(0, 0, am);
        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Rilievo";
        go.transform.SetParent(p);
        go.transform.position = new Vector3(x0, yMin, z0);
        // il TerrainCollider resta: e' il suolo del paese; il bordo esterno e' in Confine
        var t = go.GetComponent<Terrain>();
        t.heightmapPixelError = 1;
        t.shadowCastingMode = ShadowCastingMode.Off;
        var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (sh != null) t.materialTemplate = new Material(sh);
    }

    // ---------------- MESH COMBINATE ----------------

    // Triangoli a vertici non condivisi (normali piatte). Il verso di ogni faccia segue "want": il giro dei vertici non conta.
    class MB
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 want)
        {
            var nm = Vector3.Cross(b - a, c - a); // in Unity il davanti è il giro orario: la normale è (b-a)x(c-a)
            if (nm.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(nm, want) < 0) { var s = b; b = c; c = s; nm = -nm; }
            nm.Normalize();
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(nm); n.Add(nm); n.Add(nm);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want) { Tri(a, b, c, want); Tri(a, c, d, want); }
    }

    static MB M(Material m, float x, float z, bool shadow)
    {
        var k = (m, Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell), shadow);
        if (!meshes.TryGetValue(k, out var b)) meshes[k] = b = new MB();
        return b;
    }

    static MB M(Color c, float x, float z, bool emit = false, bool shadow = true) => M(WorldBuilder.Mat(c, emit), x, z, shadow);

    // Crea i renderer delle mesh combinate. Ritorna quanti sono (uno per materiale, cella e ombra) e le 3 celle piu' pesanti (triangoli / renderer): serve a vedere dove si concentra il carico.
    // Il conteggio va preso qui: placed e meshes si svuotano a fine funzione.
    static (int, string) Flush(Transform g)
    {
        int n = 0;
        var cellLoad = new Dictionary<(int, int), Vector2Int>();   // (tri, renderer) per cella
        var lod = new Dictionary<(int, int), (List<Renderer>, List<Renderer>)>();
        foreach (var kv in placed)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(kv.Value.ToArray(), true, true);
            mesh.RecalculateBounds();
            var go = new GameObject("Edifici");
            go.transform.SetParent(g, false);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = kv.Key.Item1;
            r.shadowCastingMode = kv.Key.Item4 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var ck = (kv.Key.Item2, kv.Key.Item3);
            cellLoad.TryGetValue(ck, out var load);
            cellLoad[ck] = new Vector2Int(load.x + (int)(mesh.GetIndexCount(0) / 3), load.y + 1);
            if (kv.Key.Item2 > 150000)
            {
                bool leggero = kv.Key.Item2 > (LodPieno + LodLeggero) / 2;
                var cella = (kv.Key.Item2 - (leggero ? LodLeggero : LodPieno), kv.Key.Item3);
                if (!lod.TryGetValue(cella, out var due)) lod[cella] = due = (new List<Renderer>(), new List<Renderer>());
                (leggero ? due.Item2 : due.Item1).Add(r);
            }
            n++;
        }
        foreach (var kv in lod)
        {
            var gruppo = new GameObject("Case " + kv.Key).AddComponent<LODGroup>();
            var b = kv.Value.Item1[0].bounds;
            foreach (var r in kv.Value.Item1) b.Encapsulate(r.bounds);
            gruppo.transform.SetParent(g, false);
            gruppo.transform.position = b.center;
            foreach (var r in kv.Value.Item1) r.transform.SetParent(gruppo.transform, true);
            foreach (var r in kv.Value.Item2) r.transform.SetParent(gruppo.transform, true);
            gruppo.SetLODs(new[] { new LOD(.5f, kv.Value.Item1.ToArray()), new LOD(.01f, kv.Value.Item2.ToArray()) });
            gruppo.RecalculateBounds();
            // altezza relativa sullo schermo alla distanza voluta (campo visivo di 60 gradi)
            float Soglia(float metri) => Mathf.Clamp(gruppo.size * QualitySettings.lodBias / (2 * metri * Mathf.Tan(30 * Mathf.Deg2Rad)), .001f, .98f);
            gruppo.SetLODs(new[] { new LOD(Soglia(LodVicino), kv.Value.Item1.ToArray()), new LOD(Mathf.Min(Soglia(LodVia), Soglia(LodVicino) * .9f), kv.Value.Item2.ToArray()) });
        }
        placed.Clear();
        foreach (var kv in meshes)
        {
            var b = kv.Value;
            var mesh = new Mesh { indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(b.v);
            mesh.SetNormals(b.n);
            var uv = new Vector2[b.v.Count];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(b.v[i].x, b.v[i].z);   // mappatura planare in metri (suoli con texture)
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(b.t, 0);
            if (kv.Key.Item1.IsKeywordEnabled("_NORMALMAP")) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var go = new GameObject("Mesh");
            go.transform.SetParent(g, false);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = kv.Key.Item1;
            if (r.sharedMaterial.shader.name == "Canolo/Lake")
            {
                go.name = "Laghetto";
                go.layer = LayerMask.NameToLayer("Water");
                go.AddComponent<LakeReflection>();
            }
            r.shadowCastingMode = kv.Key.Item4 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            n++;
        }
        meshes.Clear();
        var top = new List<KeyValuePair<(int, int), Vector2Int>>(cellLoad);
        top.Sort((a, b) => b.Value.x.CompareTo(a.Value.x));
        string heavy = "";
        for (int i = 0; i < Mathf.Min(3, top.Count); i++) heavy += $"{(i > 0 ? "; " : "")}({top[i].Key.Item1},{top[i].Key.Item2}) {top[i].Value.x / 1000}k tri/{top[i].Value.y} rend";
        return (n, heavy);
    }

    static float Hash(long a, int b)
    {
        unchecked
        {
            uint x = (uint)(a ^ (a >> 32)) * 2654435761u + (uint)b * 40503u + 12345u;
            x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; x *= 3266489917u; x ^= x >> 16;
            return (x & 0xFFFFFF) / (float)0x1000000;
        }
    }

    static float SignedArea(Vector2[] p)
    {
        float s = 0;
        for (int a = 0, b = p.Length - 1; a < p.Length; b = a++) s += p[b].x * p[a].y - p[a].x * p[b].y;
        return s / 2;
    }

    // Rettangolo minimo orientato: centro, asse lungo u, lati w (lungo u) >= d.
    static void Obb(Vector2[] p, out Vector2 c, out Vector2 u, out float w, out float d)
    {
        float best = float.MaxValue;
        c = p[0]; u = Vector2.right; w = d = 1;
        Vector2 bv = Vector2.up;
        for (int k = 0; k < p.Length; k++)
        {
            var e = p[(k + 1) % p.Length] - p[k];
            float len = e.magnitude;
            if (len < 1e-4f) continue;
            var uu = e / len; var vv = new Vector2(-uu.y, uu.x);
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            foreach (var q in p)
            {
                float a = Vector2.Dot(q, uu), b = Vector2.Dot(q, vv);
                u0 = Mathf.Min(u0, a); u1 = Mathf.Max(u1, a); v0 = Mathf.Min(v0, b); v1 = Mathf.Max(v1, b);
            }
            if ((u1 - u0) * (v1 - v0) < best)
            {
                best = (u1 - u0) * (v1 - v0);
                c = uu * (u0 + u1) / 2 + vv * (v0 + v1) / 2; u = uu; bv = vv; w = u1 - u0; d = v1 - v0;
            }
        }
        if (d > w) { var s = u; u = bv; bv = s; var t = w; w = d; d = t; }
    }

    // ---------------- EDIFICI ----------------

    // Sagoma estrusa (6-9 m in base all'area, deterministica per id), tetto a padiglione sul rettangolo minimo, finestre (alcune accese).
    static void Edificio(Poly b, bool serra)
    {
        var p = b.p;
        int n = p.Length;
        float sa = SignedArea(p), area = Mathf.Abs(sa);
        if (replaced.Contains(b.id)) return;   // non si disegna: niente ingombro fantasma (EdificiNuovi aggiunge il suo)
        boxes.Add(new Vector4(b.bb.xMin - 3, b.bb.yMin - 3, b.bb.xMax + 3, b.bb.yMax + 3));
        if (n < 3 || area < 6) return;
        nBuild++;
        Muro(p);
        if (TryModel(b, serra)) return;

        float h = serra ? 2.8f : area < 25 ? 3.2f : Mathf.Clamp(6f + 3f * Mathf.SmoothStep(0, 1, (area - 40f) / 160f) + Hash(b.id, 1) - .5f, 6f, 9f); // capanne basse
        float yb = float.MaxValue, cx = 0, cz = 0;
        for (int i = 0; i < n; i++)
        {
            var q = p[(i + 1) % n];
            yb = Mathf.Min(yb, Mathf.Min(Ground(p[i].x, p[i].y), Ground((p[i].x + q.x) / 2, (p[i].y + q.y) / 2)));
            cx += p[i].x / n; cz += p[i].y / n;
        }
        yb = Mathf.Min(yb, Ground(cx, cz));
        var wallC = serra ? new Color(.7f, .8f, .72f) : VillageDressing.Walls[(int)(Hash(b.id, 2) * VillageDressing.Walls.Length)];
        var roofC = serra ? new Color(.78f, .85f, .8f) : VillageDressing.Roofs[(int)(Hash(b.id, 3) * VillageDressing.Roofs.Length)];
        var mw = M(wallC, cx, cz);
        var glassD = M(VillageDressing.Dark, cx, cz, false, false);
        var glassL = M(VillageDressing.Lit, cx, cz, true, false);
        var frame = M(VillageDressing.Frame, cx, cz, false, false);
        int fl = Mathf.Max(1, Mathf.RoundToInt(h / 3f));

        for (int i = 0; i < n; i++)
        {
            Vector2 a = p[i], c = p[(i + 1) % n], e = c - a;
            float L = e.magnitude;
            if (L < .05f) continue;
            var dir = e / L;
            var o2 = sa > 0 ? new Vector2(dir.y, -dir.x) : new Vector2(-dir.y, dir.x); // verso l'esterno
            var o = new Vector3(o2.x, 0, o2.y);
            mw.Quad(new Vector3(a.x, yb - .6f, a.y), new Vector3(c.x, yb - .6f, c.y), new Vector3(c.x, yb + h, c.y), new Vector3(a.x, yb + h, a.y), o);
            if (serra || area < 25) continue;
            int nw = Mathf.FloorToInt(L / 3.2f);
            var right = new Vector3(dir.x, 0, dir.y);
            for (int k = 0; k < nw; k++)
            {
                var w = a + dir * (L * (k + .5f) / nw);
                for (int f = 0; f < fl; f++)
                {
                    float y = yb + 1.6f + 3f * f;
                    if (y + .7f > yb + h - .3f || Ground(w.x, w.y) > y - .7f) continue; // sotto il tetto o interrata
                    var cw = new Vector3(w.x, y, w.y);
                    Win(frame, cw + o * .02f, right * .55f, .75f, o);
                    Win(Hash(b.id, i * 256 + k * 4 + f) < .2f ? glassL : glassD, cw + o * .035f, right * .45f, .65f, o);
                }
            }
        }

        // tetto a padiglione: il colmo corre lungo l'asse lungo del rettangolo minimo; ogni lato sale verso il punto più vicino del colmo
        Obb(p, out var oc, out var u, out float W, out float D);
        float rise = serra ? 1f : Mathf.Clamp(D * .28f, .8f, 3.2f), lh = Mathf.Max(0, (W - D) / 2), top = yb + h + rise;
        var mr = M(roofC, cx, cz);
        for (int i = 0; i < n; i++)
        {
            Vector2 a = p[i], c = p[(i + 1) % n];
            var ra = oc + u * Mathf.Clamp(Vector2.Dot(a - oc, u), -lh, lh);
            var rc = oc + u * Mathf.Clamp(Vector2.Dot(c - oc, u), -lh, lh);
            var A3 = new Vector3(a.x, yb + h, a.y); var C3 = new Vector3(c.x, yb + h, c.y);
            var RA = new Vector3(ra.x, top, ra.y); var RC = new Vector3(rc.x, top, rc.y);
            mr.Quad(A3, C3, RC, RA, Vector3.up);
        }
    }

    // Modello v5 di questo edificio, se c'e'. Pivot = centro della sagoma a quota 0; yaw Unity = -(r + rot) (vedi canolo_v5.py); la quota e' la media di angoli e centro
    // sul Terrain, come fa lo script con le quote EU-DEM (la fondazione del modello e' piu' profonda del necessario). Il collider e' il prisma della sagoma (Edificio).
    static bool TryModel(Poly b, bool serra)
    {
        if (poses == null || !poses.TryGetValue(b.id, out var o)) return false;
        var prefab = Resources.Load<GameObject>("Models/v5/canolo/" + (serra ? "serra_" : "b") + b.id);
        if (prefab == null) return false;
        float rad = o.r * Mathf.Deg2Rad, c = Mathf.Cos(rad), s = Mathf.Sin(rad);
        Vector2 P(float a, float bb) => ToU(o.cx + a * c + bb * s, o.cz + (-a * s + bb * c));   // punto della sagoma (a lungo il fronte, bb in profondita') in Unity
        var pc = P(0, 0);
        float px = pc.x, pz = pc.y, y = Ground(px, pz);
        for (int k = 0; k < 4; k++)
        {
            var q = P((k & 1) == 0 ? -o.w / 2 : o.w / 2, (k & 2) == 0 ? -o.d / 2 : o.d / 2);
            y += Ground(q.x, q.y);
        }
        var pos = new Vector3(px, y / 5, pz);
        var rot = Quaternion.Euler(0, -(o.r + rotDeg), 0);   // yaw = -r nel frame OSM, piu' la rotazione OSM -> Unity
        nModels++;
        var mfs = prefab.GetComponentsInChildren<MeshFilter>();
        bool readable = true;
        foreach (var mf in mfs) if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) readable = false;
        if (!readable) // mesh non leggibili (importer non applicato): istanza normale
        {
            var inst = Object.Instantiate(prefab, root, false);
            inst.transform.SetPositionAndRotation(pos, rot);
            foreach (var col in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            return true;
        }
        var world = Matrix4x4.TRS(pos, rot, Vector3.one) * prefab.transform.worldToLocalMatrix;
        foreach (var mf in mfs)
        {
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
            bool shadow = o.lod < 2;
            for (int si = 0; si < mf.sharedMesh.subMeshCount && mats.Length > 0; si++)
            {
                var m = Shared(mats[Mathf.Min(si, mats.Length - 1)]);
                var wp = world * mf.transform.localToWorldMatrix;
                var (cx0, cz0) = CellOf(wp.MultiplyPoint3x4(mf.sharedMesh.bounds.center));   // cella del centro del pezzo, non del pivot (le case hanno il pivot sul filo della strada)
                var k = (m, cx0, cz0, shadow);
                if (!placed.TryGetValue(k, out var list)) placed[k] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = si, transform = wp });
            }
        }
        return true;
    }

    // ---------------- VEGETAZIONE v5 ----------------
    // Alberi, cespugli, sassi, muretti e staccionate: modelli di Resources/Models/v5/vegetazione (design/modelli-3d/strumenti/vegetazione_v5.py), fusi per
    // (materiale, cella) come gli edifici. Niente collider. Se un modello manca (o non e' leggibile) Put() torna false e il chiamante usa le primitive.
    class VegPart { public Mesh mesh; public int sub; public Material mat; public Matrix4x4 local; }
    static readonly Dictionary<string, VegPart[]> vegParts = new Dictionary<string, VegPart[]>();
    static int nTris;   // triangoli dei modelli di vegetazione posati (log)

    static VegPart[] Veg(string name)
    {
        if (vegParts.TryGetValue(name, out var parts)) return parts;
        if (missing.Contains(name)) return null;
        var list = new List<VegPart>();
        var prefab = Resources.Load<GameObject>("Models/v5/" + (name.Contains("/") ? name : "vegetazione/" + name)); // "nuova/casa_ocra" = Models/v5/nuova/casa_ocra
        if (prefab != null)
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || mr == null || mr.sharedMaterials.Length == 0)
                {
                    Debug.LogWarning("Canolo: modello non posabile (mesh non leggibile? reimporta la cartella Resources/Models/v5): " + name);
                    list.Clear();
                    break;
                }
                var mats = mr.sharedMaterials;
                for (int si = 0; si < mf.sharedMesh.subMeshCount; si++)
                {
                    list.Add(new VegPart { mesh = mf.sharedMesh, sub = si, mat = Shared(mats[Mathf.Min(si, mats.Length - 1)]), local = prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix });
                }
            }
        if (list.Count == 0) { missing.Add(name); return null; }   // niente null nel dizionario: solo l'elenco dei mancanti di questa costruzione
        return vegParts[name] = list.ToArray();
    }

    // Case nuove: celle di 40 m con due livelli (indici da 200000 il modello pieno, da 300000 il _l1). Flush le mette sotto un LODGroup.
    const int LodPieno = 200000, LodLeggero = 300000;
    const float CellLod = 40, LodVicino = 75, LodVia = 450;   // metri: fin dove il modello pieno, fin dove la casa
    static (int, int)? lodCell;
    static (int, int) LodCell(int livello, Vector3 p) => (livello + Mathf.FloorToInt(p.x / CellLod), Mathf.FloorToInt(p.z / CellLod));

    static bool Put(string name, Vector3 pos, Quaternion rot, Vector3 scale, bool shadow = false)
    {
        var parts = Veg(name);
        if (parts == null) return false;
        var world = Matrix4x4.TRS(pos, rot, scale);
        foreach (var p in parts)
        {
            var wp = world * p.local;
            var (cx, cz) = CellOf(wp.MultiplyPoint3x4(p.mesh.bounds.center));   // cella del centro del pezzo, non del pivot
            if (lodCell != null) (cx, cz) = lodCell.Value;
            var k = (p.mat, cx, cz, shadow);
            if (!placed.TryGetValue(k, out var list)) placed[k] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = p.mesh, subMeshIndex = p.sub, transform = wp });
            nTris += (int)(p.mesh.GetIndexCount(p.sub) / 3);
        }
        return true;
    }

    // Prova i modelli "a|b|c" nell'ordine e posa il primo che esiste (i modelli nuovi possono mancare: nessun errore). Niente ombre per i cordoli (bassi e fitti).
    static bool PutAny(string names, Vector3 pos, Quaternion rot, Vector3 scale, bool shadow)
    {
        foreach (var n in names.Split('|')) if (Put(n, pos, rot, scale, shadow && !n.Contains("cordolo"))) return true;
        return false;
    }

    // Cella di fusione dei modelli (edifici, vegetazione, arredo): 50 m vicino all'area giocabile (frustum culling), 400 m lontano; gli indici lontani partono da 100000 per non
    // mischiarsi con quelli vicini.
    static (int, int) CellOf(Vector3 p) => CellOf(p.x, p.z);

    // Materiale condiviso: i modelli portano un materiale per tinta (354 solo in v5/nuova): si fondono per texture + colore quantizzato (MatKey), cosi' i 5 verdi degli aghi
    // o i 10 "metallo" scuri diventano uno o due e i renderer per cella scendono di 3-4 volte. I materiali ad emissione (finestre, lampade: nome "_e") sono copie a runtime, registrate
    // in EmissionController: accese solo dalla sera (non si tocca mai l'asset importato).
    static Material Shared(Material m0)
    {
        string key = MatKey(m0);
        if (!sharedMats.TryGetValue(key, out var m))
        {
            m = m0;
            if (Emits(m0))
            {
                m = new Material(m0) { name = m0.name };
                // L'importer OBJ può conservare il nome _e ma perdere la keyword URP.
                var glow = m0.IsKeywordEnabled("_EMISSION") ? m0.GetColor("_EmissionColor") : m0.color.linear;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                // Riserva i valori HDR più alti alle lampade, senza bruciare le finestre.
                WorldBuilder.RegisterEmissive(m, glow * (m0.name == "vetro_fff1c4_e" ? 4.5f : 1.65f));
            }
            sharedMats[key] = m;
        }
        return m;
    }

    const float MatSteps = 12f;   // livelli per canale del colore nella chiave: 13^3 tinte al massimo per texture

    static bool Emits(Material m) => m.IsKeywordEnabled("_EMISSION") || m.name.EndsWith("_e", System.StringComparison.Ordinal);

    static string MatKey(Material m)
    {
        var t = m.mainTexture; var c = m.color;
        return (t ? t.name : "-") + "_" + Mathf.RoundToInt(c.r * MatSteps) + "." + Mathf.RoundToInt(c.g * MatSteps) + "." + Mathf.RoundToInt(c.b * MatSteps) + (Emits(m) ? "_e" : "");
    }

    static (int, int) CellOf(float x, float z) =>Dist(Play, x, z) < NearDist ? (Mathf.FloorToInt(x / CellNear), Mathf.FloorToInt(z / CellNear)) : (100000 + Mathf.FloorToInt(x / Cell), 100000 + Mathf.FloorToInt(z / Cell));

    // Modelli assenti o non leggibili in questa costruzione (un solo avviso, una sola Resources.Load). Si svuota a inizio Build().
    static readonly HashSet<string> missing = new HashSet<string>();

    // Quadro (centro cw, semilarghezza dx, semialtezza) con la faccia verso o.
    static void Win(MB m, Vector3 cw, Vector3 dx, float hh, Vector3 o)
    {
        var up = Vector3.up * hh;
        m.Quad(cw - dx - up, cw + dx - up, cw + dx + up, cw - dx + up, o);
    }

    // ---------------- STRADE E RECINTI ----------------

    static List<Vector2> Resample(Vector2[] pts, float s)
    {
        var r = new List<Vector2>();
        for (int k = 0; k + 1 < pts.Length; k++)
        {
            int m = Mathf.Max(1, Mathf.RoundToInt((pts[k + 1] - pts[k]).magnitude / s));
            for (int q = 0; q < m; q++) r.Add(Vector2.Lerp(pts[k], pts[k + 1], (float)q / m));
        }
        r.Add(pts[pts.Length - 1]);
        return r;
    }

    // Normale (a sinistra) della spezzata nel campione k.
    static Vector2 Side(List<Vector2> s, int k)
    {
        var d = s[Mathf.Min(k + 1, s.Count - 1)] - s[Mathf.Max(k - 1, 0)];
        return d.sqrMagnitude < 1e-8f ? Vector2.up : new Vector2(-d.y, d.x).normalized;
    }

    static float RoadWidth(string hw)
    {
        switch (hw)
        {
            case "tertiary": return 6f;
            case "residential": return 4.6f;
            case "unclassified": return 4.8f;
            case "service": return 3.2f;
            case "track": return 3f;
            case "footway": return 1.6f;
            default: return 1.4f;
        }
    }

    // Strada da disegnare: spezzata in Unity, tipo OSM (colore) e larghezza.
    class Road { public Vector2[] p; public string hw; public float w; }

    // Vero se il segmento (a, b) di una strada OSM e' disegnato da canolo_nuova.json (stessa regola di canolo_nuova.py: punto medio entro il raggio della zona).
    static bool InZone(Vector2 a, Vector2 b) => zoneR > 0 && ((a + b) / 2 - zoneC).magnitude < zoneR;

    // Nastri che seguono il terreno; i più larghi sotto (leggero rialzo crescente per non sovrapporsi). Dentro la zona di canolo_nuova.json le strade vengono da quel file
    // (Viale Europa raddrizzata, larghezze vere: 6,6 m Viale Europa, 5,6 Via Manzoni), fuori da canolo_osm.json.
    static void Strade(List<Poly> osmRoads)
    {
        var roads = new List<Road>();
        foreach (var r in osmRoads)
        {
            var run = new List<Vector2>();
            for (int k = 0; k + 1 < r.p.Length; k++)
            {
                if (InZone(r.p[k], r.p[k + 1])) { if (run.Count > 1) roads.Add(new Road { p = run.ToArray(), hw = Tag(r, "highway"), w = RoadWidth(Tag(r, "highway")) }); run.Clear(); continue; }
                if (run.Count == 0) run.Add(r.p[k]);
                run.Add(r.p[k + 1]);
            }
            if (run.Count > 1) roads.Add(new Road { p = run.ToArray(), hw = Tag(r, "highway"), w = RoadWidth(Tag(r, "highway")) });
        }
        if (lay.TryGetValue("strade", out var ns))
            foreach (Dictionary<string, object> o in L(ns))
            {
                var pts = L(o["pts"]);
                var p = new Vector2[pts.Count];
                for (int i = 0; i < p.Length; i++) p[i] = V2(pts[i]);
                string hw = (string)o["hw"];
                float w = Fd(o, "w", 0);
                roads.Add(new Road { p = p, hw = hw, w = w > 0 ? w : RoadWidth(hw) });
            }
        roads.Sort((a, b) => b.w.CompareTo(a.w));
        for (int rank = 0; rank < roads.Count; rank++)
        {
            string hw = roads[rank].hw;
            float w = roads[rank].w, off = .05f + .003f * Mathf.Min(rank, 20);
            var s = Resample(roads[rank].p, 4f);
            var lft = new Vector3[s.Count]; var rgt = new Vector3[s.Count];
            for (int k = 0; k < s.Count; k++)
            {
                var nl = Side(s, k) * w / 2;
                Vector2 pl = s[k] + nl, pr = s[k] - nl;
                lft[k] = new Vector3(pl.x, Ground(pl.x, pl.y) + off, pl.y);
                rgt[k] = new Vector3(pr.x, Ground(pr.x, pr.y) + off, pr.y);
                roadPts.Add(new Vector3(s[k].x, s[k].y, w / 2 + 2));
            }
            var mat = hw == "track" || hw == "path" || hw == "footway" ? DirtMat() : Asphalt();
            for (int k = 0; k + 1 < s.Count; k++)
            {
                Nastro(M(mat, s[k].x, s[k].y, false), lft[k], rgt[k], rgt[k + 1], lft[k + 1], off);
                if (Mathf.Abs(s[k].x) < 60 && Mathf.Abs(s[k].y + 6) < .1f && Mathf.Abs(w - 6.6f) < .01f)
                    BordoViale(lft[k], lft[k + 1], rgt[k], rgt[k + 1]);
            }
            // Raccordi: disco agli estremi (incroci) e nelle curve secche, dove i due nastri lasciano un dente d'erba. Non nella zona di Viale Europa, che resta com'e'.
            for (int k = 0; k < s.Count; k++)
            {
                bool estremo = k == 0 || k == s.Count - 1;
                if (!estremo && Vector2.Angle(s[k] - s[k - 1], s[k + 1] - s[k]) < 25f) continue;
                if (s[k].x > -62 && s[k].x < 58 && s[k].y > -100 && s[k].y < 14) continue;
                Vector3 V(float r, float a) { float x = s[k].x + Mathf.Cos(a) * r, z = s[k].y + Mathf.Sin(a) * r; return new Vector3(x, Sopra(x, z) + off - .002f, z); }
                var mb = M(mat, s[k].x, s[k].y, false);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6;
                    mb.Quad(V(0, a), V(w / 2, a), V(w / 2, b), V(0, b), Vector3.up);
                }
            }
        }
    }

    // Un tratto di nastro (sinistra a, destra b; poi destra c, sinistra d) diviso in riquadri di ~1,5 m, mai sotto il Terrain: con un solo quadrilatero di 4 m il terreno lo bucava.
    // Sul piano di Viale Europa (terreno costante) il risultato e' identico a prima.
    static void Nastro(MB m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float off)
    {
        int lungo = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, d) / 1.5f)), largo = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.5f));
        Vector3 P(int i, int j)
        {
            var v = Vector3.Lerp(Vector3.Lerp(a, d, (float)i / lungo), Vector3.Lerp(b, c, (float)i / lungo), (float)j / largo);
            v.y = Mathf.Max(v.y, Sopra(v.x, v.z) + off);
            return v;
        }
        for (int i = 0; i < lungo; i++)
            for (int j = 0; j < largo; j++)
                m.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), Vector3.up);
    }

    // Come Ground, ma prende la piu' alta fra le due triangolazioni possibili della cella (quella del Terrain non e' bilineare).
    static float Sopra(float X, float Z)
    {
        float fx = Mathf.Clamp((X - x0) / step, 0, N - 1.001f), fz = Mathf.Clamp((Z - z0) / step, 0, N - 1.001f);
        int i = (int)fx, j = (int)fz;
        float u = fx - i, v = fz - j, h00 = ht[j, i], h10 = ht[j, i + 1], h01 = ht[j + 1, i], h11 = ht[j + 1, i + 1];
        float t1 = u > v ? h00 + (h10 - h00) * u + (h11 - h10) * v : h00 + (h11 - h01) * u + (h01 - h00) * v;
        float t2 = u + v < 1 ? h00 + (h10 - h00) * u + (h01 - h00) * v : h11 + (h01 - h11) * (1 - u) + (h10 - h11) * (1 - v);
        return Mathf.Max(t1, t2);
    }

    // Dettagli sul piano effettivo del nastro stradale, fusi per materiale. Nessun oggetto per foglia.
    static void BordoViale(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        if (a.z < c.z) { (a, c) = (c, a); (b, d) = (d, b); }
        float length = Vector3.Distance(a, b);
        if (length < .6f) return;
        int seed = Mathf.RoundToInt((a.x + 100) * 100);
        Vector3 P(float x, float z, float h) =>
            Vector3.Lerp(Vector3.Lerp(a, b, x / length), Vector3.Lerp(c, d, x / length), z / 6.6f) + Vector3.up * h;
        MB Batch(Color color) => M(color, a.x, a.z, shadow: false);
        var dark = Batch(new Color(.085f, .08f, .065f));
        var rust = Batch(new Color(.29f, .225f, .17f));
        var ochre = Batch(new Color(.46f, .32f, .15f));
        void Strip(MB m, float x, float z, float w, float depth, float h) =>
            m.Quad(P(x,z,h), P(x+w,z,h), P(x+w,z+depth,h), P(x,z+depth,h), Vector3.up);

        if (Hash(seed, 1) < .26f)
        {
            float x = length * .5f - .26f;
            Strip(dark, x, .09f, .52f, .35f, .006f);
            for (int i = 0; i <= 10; i++) Strip(rust, x + .049f*i, .09f, .03f, .35f, .01f);
            Strip(rust, x, .09f, .52f, .026f, .011f);
            Strip(rust, x, .414f, .52f, .026f, .011f);
        }
        // Crepe discontinue e foglie ripiegate in piccoli accumuli contro il marciapiede.
        if (Hash(seed, 2) < .4f)
        {
            Vector3 last = P(.12f, .5f, .005f);
            for (int i = 1; i <= 8; i++)
            {
                var next = P(length * i / 9, .42f + Hash(seed, 20+i)*.37f, .005f);
                var width = Vector3.forward * (.009f + Hash(seed, 40+i)*.018f);
                dark.Quad(last, next, next+width, last+width, Vector3.up);
                last = next;
            }
        }
        float cluster = Hash(seed, 3) * length;
        for (int i = 0; i < 8 + 22 * Hash(seed, 4); i++)
        {
            int j = 100 + i * 4;
            var p = P(Mathf.Repeat(cluster + Hash(seed,j) - .5f, length),
                .085f + Mathf.Pow(Hash(seed,j+1), 3) * .55f, .014f);
            var axis = Quaternion.Euler(0, 360 * Hash(seed,j+2), 0) * Vector3.right * (.03f + .045f * Hash(seed,j+3));
            var side = Vector3.Cross(axis, Vector3.up) * .45f;
            var tip = p + axis + Vector3.up * .016f;
            var leaf = i % 3 == 0 ? ochre : rust;
            leaf.Tri(p-axis, p-side, tip, Vector3.up);
            leaf.Tri(p-axis, tip, p+side, Vector3.up);
        }
    }

    static string Tag(Poly p, string k) => p.tag.TryGetValue(k, out var v) && v is string s ? s : "";

    // Recinti: modelli v5 (muretto / staccionata); senza modelli, muretti bassi di primitive (1 m, spessore 24 cm) che seguono il terreno.
    static void Recinti(List<Poly> fences)
    {
        foreach (var f in fences)
        {
            // modelli v5: muretto a secco (modulo 2 m) o staccionata (modulo 3 m) a seconda del recinto; ogni modulo e' disteso sulla pendenza del terreno
            string mod = Hash(f.id, 0) < .5f ? "muretto" : "staccionata_v5";
            float len = mod == "muretto" ? 2f : 3f;
            var s = Resample(f.p, len);
            for (int k = 0; k + 1 < s.Count; k++)
            {
                var mezzo = (s[k] + s[k + 1]) * .5f;
                if (InPlay(s[k].x, s[k].y, 3) || Sentiero.Near(mezzo, 3.8f) || InVarco(mezzo.x, mezzo.y)
                    || roadPts.Exists(r => (new Vector2(r.x, r.y) - mezzo).magnitude < r.z - .5f)) continue;   // niente recinti di traverso sulla strada
                Muro(new[] { s[k], s[k + 1] });
                var a3 = new Vector3(s[k].x, Ground(s[k].x, s[k].y), s[k].y);
                var b3 = new Vector3(s[k + 1].x, Ground(s[k + 1].x, s[k + 1].y), s[k + 1].y);
                var d3 = b3 - a3;
                if (d3.sqrMagnitude > 1e-4f && Put(mod, (a3 + b3) / 2, Quaternion.FromToRotation(Vector3.right, d3), new Vector3(d3.magnitude / len, 1, 1))) continue;
                var m = M(VillageDressing.Stone, s[k].x, s[k].y, false, false);
                Vector2 na = Side(s, k) * .12f, nb = Side(s, k + 1) * .12f;
                Vector3 Pt(Vector2 q, Vector2 n, float dy) => new Vector3(q.x + n.x, Ground(q.x, q.y) + dy, q.y + n.y);
                Vector3 la = Pt(s[k], na, 1f), ra = Pt(s[k], -na, 1f), lb = Pt(s[k + 1], nb, 1f), rb = Pt(s[k + 1], -nb, 1f);
                Vector3 la0 = Pt(s[k], na, -.2f), ra0 = Pt(s[k], -na, -.2f), lb0 = Pt(s[k + 1], nb, -.2f), rb0 = Pt(s[k + 1], -nb, -.2f);
                m.Quad(la, lb, rb, ra, Vector3.up);
                m.Quad(la0, lb0, lb, la, new Vector3(na.x, 0, na.y));
                m.Quad(ra0, rb0, rb, ra, new Vector3(-na.x, 0, -na.y));
            }
        }
    }

    // Acqua: poligono piatto (triangolazione a orecchie, il laghetto è concavo).
    static void Acqua(Poly w, float y)
    {
        var p = w.p;
        Muro(p);   // nel laghetto non si entra
        var idx = new List<int>();
        for (int i = 0; i < p.Length; i++) idx.Add(i);
        float sa = SignedArea(p);
        var shader = Resources.Load<Shader>("CanoloShaders/Lake");
        var mat = shader && shader.isSupported ? new Material(shader) {name="Acqua del laghetto"} : WorldBuilder.Mat(Water);
        var m = M(mat, p[0].x, p[0].y, false);
        Vector3 V(int i) => new Vector3(p[i].x, y, p[i].y);
        for (int guard = 0; idx.Count > 3 && guard < 1000; guard++)
        {
            bool cut = false;
            for (int k = 0; k < idx.Count && !cut; k++)
            {
                int a = idx[(k + idx.Count - 1) % idx.Count], b = idx[k], c = idx[(k + 1) % idx.Count];
                float cr = (p[b].x - p[a].x) * (p[c].y - p[b].y) - (p[b].y - p[a].y) * (p[c].x - p[b].x);
                if (sa > 0 ? cr <= 0 : cr >= 0) continue; // angolo concavo
                bool ok = true;
                foreach (int j in idx) if (j != a && j != b && j != c && InTri(p[j], p[a], p[b], p[c])) { ok = false; break; }
                if (!ok) continue;
                m.Tri(V(a), V(b), V(c), Vector3.up);
                idx.RemoveAt(k);
                cut = true;
            }
            if (!cut) break;
        }
        if (idx.Count == 3) m.Tri(V(idx[0]), V(idx[1]), V(idx[2]), Vector3.up);
    }

    static bool InTri(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sg(q, a, b), d2 = Sg(q, b, c), d3 = Sg(q, c, a);
        return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
    }

    static float Sg(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

    // ---------------- AREA GIOCABILE (canolo_nuova.json) ----------------
    // Costruisce quello che il giocatore vede e tocca davanti alla bottega: piazzale, marciapiedi (collider), barriere invisibili sul bordo dell'area, case, arredo, chiosco, pineta.
    // I modelli sono di Resources/Models/v5/nuova (posa di Put(): niente collider, mesh fuse per (materiale, cella)); se un modello manca non si posa (silenzioso).

    static void Nuova(Transform g)
    {
        if (!lay.ContainsKey("area")) return;
        var p = WorldBuilder.Group("Area giocabile", g);
        Piazzale();
        Marciapiedi(p);
        Margine(p);
        Arredo(p);
        Luoghi(p);
        MargineManzoni();
        Pineta();
    }

    // Fascia incolta fra la strada e il piazzale. Lascia libero il passaggio presso la scalinata.
    static void MargineManzoni()
    {
        for (int i = 0; i < 32; i++)
        {
            float x = 6.65f + Hash(i, 61) * 2.45f;
            float z = -9.83f - Hash(i, 62) * 5.2f;
            var pos = new Vector3(x, Ground(x, z), z);
            var rot = Quaternion.Euler(0, 360 * Hash(i, 63), 0);
            float scale = .12f + .38f * Hash(i, 64);
            Put(i % 4 == 0 ? "cespuglio" : i % 2 == 0 ? "sasso_a" : "sasso_b", pos, rot, Vector3.one * scale, true);
        }
        for (int i = 0; i < 160; i++)
        {
            float x = 6.2f + Hash(i, 71) * 3.58f;
            float z = -9.35f - Hash(i, 72) * 6;
            var pos = new Vector3(x, Ground(x, z) - .015f, z);
            var grass = M(i % 3 == 0 ? new Color(.41f,.35f,.2f) : new Color(.23f,.25f,.13f), x, z, shadow:false);
            for (int j = 0; j < 7; j++)
            {
                var dir = Quaternion.Euler(0, j * 137 + i, 0) * Vector3.right;
                var foot = pos + dir * .055f;
                var side = Vector3.Cross(dir, Vector3.up) * .014f;
                var top = foot + dir * .09f + Vector3.up * (.09f + Hash(i, 80+j) * .27f);
                grass.Tri(foot-side, foot+side, top, dir);
                grass.Tri(foot-side, foot+side, top, -dir);
            }
        }
    }

    // Griglia di quadrati (lato ~cell) che segue il terreno, a dy sopra: piazzale d'asfalto, lettiera della pineta.
    static void Grid(Material c, float xa, float xb, float za, float zb, float dy, float cell = 4f)
    {
        int nx = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(xb - xa) / cell)), nz = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(zb - za) / cell));
        Vector3 P(int i, int j) { float x = Mathf.Lerp(xa, xb, (float)i / nx), z = Mathf.Lerp(za, zb, (float)j / nz); return new Vector3(x, Ground(x, z) + dy, z); }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                M(c, Mathf.Lerp(xa, xb, (i + .5f) / nx), Mathf.Lerp(za, zb, (j + .5f) / nz), false).Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.up);
    }

    // Piazzale d'asfalto tra il bordo sud di Viale Europa e il chiosco (rettangolo "piazzale": 4 angoli, dal bordo strada al fondo). Il layout lo fa partire 0,5 m sotto il nastro di Viale Europa
    // e la griglia sta 1 cm piu' in basso del nastro (+0,05): niente fessura da cui affiora il prato e niente z-fighting nella fascia sovrapposta (R2 N1).
    static void Piazzale()
    {
        var q = L(lay["piazzale"]);
        Vector2 a = V2(q[0]), c = V2(q[2]);
        Grid(Asphalt(), a.x, c.x, a.y, c.y, .04f);
    }

    // Strisce dei marciapiedi ("marciapiedi": linea del cordolo a e linea interna b, 1,5 m) come MeshCollider a quota cordolo (+0,15): i moduli visibili sono i modelli "cordolo_marciapiede".
    static void Marciapiedi(Transform p)
    {
        var vs = new List<Vector3>();
        var ts = new List<int>();
        foreach (Dictionary<string, object> m in L(lay["marciapiedi"]))
        {
            Vector2 a0 = V2(L(m["a"])[0]), a1 = V2(L(m["a"])[1]), b0 = V2(L(m["b"])[0]), b1 = V2(L(m["b"])[1]);
            int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0).magnitude / 2f)), i0 = vs.Count;
            for (int i = 0; i <= n; i++)
            {
                Vector2 qa = Vector2.Lerp(a0, a1, (float)i / n), qb = Vector2.Lerp(b0, b1, (float)i / n);
                vs.Add(new Vector3(qa.x, Ground(qa.x, qa.y) + .15f, qa.y));
                vs.Add(new Vector3(qb.x, Ground(qb.x, qb.y) + .15f, qb.y));
            }
            for (int i = 0; i < n; i++)
            {
                int k = i0 + 2 * i;
                ts.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2, k, k + 3, k + 1, k, k + 2, k + 3 }); // doppia faccia: il collider vale da sopra comunque
            }
        }
        var mesh = new Mesh { name = "Marciapiedi" };
        mesh.SetVertices(vs);
        mesh.SetTriangles(ts, 0);
        var go = new GameObject("Marciapiedi");
        go.transform.SetParent(p, false);
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    // Bordo esterno largo ("confine" = [xmin, zmin, xmax, zmax]): avviso, barriera e rete di sicurezza.
    static void Margine(Transform p)
    {
        if (!lay.TryGetValue("confine", out var o)) return;
        var a = L(o);
        var c = WorldBuilder.Group("Confine", p).gameObject.AddComponent<Confine>();
        c.area = Rect.MinMaxRect(F(a[0]), F(a[1]), F(a[2]), F(a[3]));
        c.Costruisci();
    }

    // Modelli di "arredo" (case, chiosco, lampioni, cordoli, muretti, auto, parco giochi, cedri, luoghi...): posa (x, z, yaw), quota = terreno (zg: dove campionarlo) + dy, "scala" = scala uniforme,
    // "fp" = [larghezza, profondita', dx, dz] impronta locale: la quota e' il punto piu' basso dell'impronta (chiesa, panificio: niente vuoto a valle),
    // "t" = il modulo si inclina lungo la pendenza (cordoli, muretti), "blocco" = [larghezza, profondita', altezza, dx, dz] scatola collider in coordinate locali (dz di default profondita'/2),
    // "luce" = lampione con luce calda. "m" puo' essere "a|b": si posa il primo modello che esiste.
    static void Arredo(Transform p)
    {
        var lamps = WorldBuilder.Group("Lampioni", p);
        int nLamps = 0;
        var poles = new List<Vector3>();   // attacco dei cavi aerei: sul fusto dei lampioni, a 6,6 m
        foreach (Dictionary<string, object> it in L(lay["arredo"]))
        {
            string m = (string)it["m"];
            float x = F(it["x"]), z = F(it["z"]), y = Ground(x, Fd(it, "zg", z));
            var rot = Quaternion.Euler(0, F(it["yaw"]), 0);
            if (it.TryGetValue("fp", out var fo))
            {
                var f = L(fo);
                float w = F(f[0]) / 2, d = F(f[1]) / 2, ox = F(f[2]), oz = F(f[3]);
                y = float.MaxValue;
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1), (0, 0) })
                {
                    var q = new Vector3(x, 0, z) + rot * new Vector3(ox + sx * w, 0, oz + sz * d);
                    y = Mathf.Min(y, Ground(q.x, q.z));
                }
            }
            if (it.TryGetValue("fpm", out var fm))   // "fpm" = impronta come "fp", ma quota MEDIA del terreno (griglia 7x7): piazzali pavimentati con la gonna sotto la superficie (piazzale_chiesa)
            {
                var f = L(fm);
                float w = F(f[0]) / 2, d = F(f[1]) / 2, ox = F(f[2]), oz = F(f[3]), sum = 0;
                for (int i = 0; i < 7; i++)
                    for (int j = 0; j < 7; j++)
                    {
                        var q = new Vector3(x, 0, z) + rot * new Vector3(ox + (i / 3f - 1) * w, 0, oz + (j / 3f - 1) * d);
                        sum += Ground(q.x, q.z);
                    }
                y = sum / 49f;
            }
            y += Fd(it, "dy", 0);
            if (Contiene(m, "muretto", "steccato", "siepe", "recinzione") && InVarco(x, z)) continue;
            if (it.ContainsKey("t"))
            {
                var dir = rot * Vector3.right;
                float slope = (Ground(x + dir.x, z + dir.z) - Ground(x - dir.x, z - dir.z)) / 2;
                rot *= Quaternion.Euler(0, 0, Mathf.Atan(slope) * Mathf.Rad2Deg);
            }
            var pos = new Vector3(x, y, z);
            float scale = Fd(it, "scala", 1f);
            bool visible = PutAny(m, pos, rot, Vector3.one * scale, true);
            if (visible && m.StartsWith("nuova/casa_")) CaseViale(m, pos, rot);
            if (it.TryGetValue("blocco", out var bo))
            {
                var b = L(bo);
                float sx = F(b[0]), sz = F(b[1]), sh = F(b[2]), ox = b.Count > 3 ? F(b[3]) : 0, oz = b.Count > 4 ? F(b[4]) : sz / 2;
                var go = new GameObject("Ingombro " + m);
                go.transform.SetParent(p, false);
                go.transform.SetPositionAndRotation(pos + rot * new Vector3(ox, sh / 2, oz), rot);
                go.AddComponent<BoxCollider>().size = new Vector3(sx, sh, sz);
                if (m == "nuova/fontana_tettoia")
                    go.AddComponent<PuntoPaese>().tipo = PuntoPaese.Tipo.Fontana;
            }
            else if (visible)
            {
                // Pivot al centro a terra, diversamente dagli edifici. Ignora specchietti e braccio del lampione.
                Vector3 size = !InPlay(x, z, 2) ? Vector3.zero : m switch
                {
                    "nuova/auto_panda" => new Vector3(1.48f, 1.45f, 3.48f),
                    "nuova/auto_uno" => new Vector3(1.5f, 1.4f, 3.72f),
                    "nuova/panchina" => new Vector3(1.78f, .85f, .54f),
                    "nuova/lampione_verde" => new Vector3(.18f, 7f, .18f),
                    _ => Vector3.zero
                };
                if (size != Vector3.zero)
                {
                    var box = new GameObject("Ingombro " + m).AddComponent<BoxCollider>();
                    box.transform.SetParent(p, false);
                    box.transform.SetPositionAndRotation(pos, rot);
                    box.size = size * scale;
                    box.center = Vector3.up * (box.size.y / 2);
                }
                else MuroArredo(m, pos, rot, scale);
            }
            if (it.ContainsKey("luce")) // lampione verde: il braccio corto va verso -z locale, lampada a (0; 7,2; -0,75)
            {
                PlaceLamp(lamps, pos + rot * new Vector3(0, 7.2f, -0.75f), nLamps++ == 1);   // il secondo (x -26) sfarfalla
                if (!it.ContainsKey("case")) poles.Add(pos + rot * new Vector3(0, 6.6f, 0));   // i cavi aerei restano solo quelli di Viale Europa
            }
        }
        Cavi(poles);
    }

    // Cavi aerei lungo Viale Europa (foto 02/05): due fili da palo a palo (anche oltre i pali estremi, verso la finestra e il prolungamento) e un cavo di discesa da ogni palo alla facciata
    // della casa dietro. Tubi a 4 lati di 2 cm di raggio su parabola (catenaria approssimata), un solo materiale nero opaco, fusi per cella dentro M() come il resto dell'arredo.
    static void Cavi(List<Vector3> poles)
    {
        if (poles.Count < 2) return;
        poles.Sort((a, b) => a.x.CompareTo(b.x));
        float span = (poles[poles.Count - 1].x - poles[0].x) / (poles.Count - 1), zf = zoneC.y - .05f;   // zoneC.y = piano delle facciate della fila nord
        var chain = new List<Vector3>(poles);
        chain.Insert(0, poles[0] + Vector3.left * span);
        chain.Add(poles[poles.Count - 1] + Vector3.right * span);   // campata finale verso un palo fuori scena: i fili non finiscono nel vuoto a due passi dal giocatore
        for (int i = 0; i + 1 < chain.Count; i++)
        {
            var a = chain[i]; var b = chain[i + 1];
            Cavo(a, b, .55f);                                                    // filo alto
            Cavo(a + new Vector3(0, -.32f, .14f), b + new Vector3(0, -.32f, .14f), .5f);   // filo basso, un po' verso la casa
        }
        foreach (var q in poles) Cavo(q + Vector3.down * .15f, new Vector3(q.x + 2.2f, q.y - 1.3f, zf), .15f, segs: 6);   // discesa alla facciata
    }

    // Un cavo da a a b: tubo a 4 lati lungo una parabola con freccia 'sag' (m) a meta' campata. Niente ombre, normali piatte come il resto di M().
    static void Cavo(Vector3 a, Vector3 b, float sag, float r = .02f, int segs = 10)
    {
        var mb = M(new Color(.07f, .07f, .07f), (a.x + b.x) / 2, (a.z + b.z) / 2, false, false);
        Vector3 P(int i) { float t = (float)i / segs; return Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); }
        var ring = new Vector3[4];
        for (int i = 0; i < segs; i++)
        {
            Vector3 p0 = P(i), p1 = P(i + 1), d = (p1 - p0).normalized;
            Vector3 n1 = Vector3.Cross(d, Vector3.up);
            n1 = n1.sqrMagnitude < 1e-6f ? Vector3.right : n1.normalized;
            Vector3 n2 = Vector3.Cross(n1, d);
            ring[0] = n1; ring[1] = n2; ring[2] = -n1; ring[3] = -n2;
            for (int k = 0; k < 4; k++)
            {
                Vector3 u = ring[k], w = ring[(k + 1) % 4];
                mb.Quad(p0 + u * r, p1 + u * r, p1 + w * r, p0 + w * r, u + w);
            }
        }
    }

    // Spot verso il basso (sodio anni 90): la point light a 7 m dava ~0,05 a terra. Si accende dalla sera (componente StreetLamp).
    static void PlaceLamp(Transform parent, Vector3 pos, bool flicker)
    {
        var l = WorldBuilder.Lamp(parent, pos, new Color(1f, .82f, .55f), GlobalConfig.Instance.streetLampIntensity, 15f);
        l.type = LightType.Spot;
        l.spotAngle = 110f; l.innerSpotAngle = 60f;
        l.transform.rotation = Quaternion.Euler(90, 0, 0);
        l.gameObject.AddComponent<StreetLamp>().flicker = flicker;
    }

    // Pineta fitta dietro il chiosco: tronchi ogni ~2,9 m con jitter (posizioni in "alberi": x, z, variante, scala, yaw, bordo), chiome che si toccano; il pavimento e' una lettiera d'aghi
    // (Wood Chips 02 se c'e'), con 2,5 m di erba lungo il bordo. Entro 30 m dal bordo dell'area giocabile pini laricio a LOD0 con ombra (interni 0..2 oppure di bordo "bordo_0/1" con la chioma
    // bassa e fitta, foto 06), oltre il modello a basso LOD. Se i modelli di bordo mancano si ripiega su pino_laricio_2.
    static void Pineta()
    {
        if (!litterOnTerrain)   // ripiego senza pack: griglia fitta (1,5 m) a +12 cm, cosi' sulla scarpata curva il Terrain (triangoli da 4,9 m) non affiora (R1 N8)
            foreach (var r in L(lay["pineta"]))
            {
                var a = L(r);
                Grid(LitterMat(), F(a[0]) + 2.5f, F(a[2]) - 2.5f, F(a[1]) + 2.5f, F(a[3]) - 2.5f, .12f, 1.5f);
            }
        var area = L(lay["area"]);
        foreach (var t in L(lay["alberi"]))
        {
            var a = L(t);
            float x = F(a[0]), z = F(a[1]), d = float.MaxValue;
            if (!Bosco.Centro.Contains(new Vector2(x, z))) continue;   // fuori dal centro il bosco lo fa Understory.cs
            for (int i = 0; i < area.Count; i++)
            {
                Vector2 p0 = V2(area[i]), p1 = V2(area[(i + 1) % area.Count]), e = p1 - p0, w = new Vector2(x, z) - p0;
                d = Mathf.Min(d, (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude)).magnitude);
            }
            int v = (int)F(a[2]);
            // R1 N1: i pini interni stanno dietro il muro dei pini di bordo (si vedono poco): LOD0 solo a meno di 12 m; quelli di bordo fino a 30 m. Ombre solo entro 20 m.
            bool edge = a.Count > 5 && F(a[5]) > 0, near = d < (edge ? 30f : 12f), shadow = d < 20f;
            var pos = new Vector3(x, Ground(x, z), z);
            var rot = Quaternion.Euler(0, F(a[4]), 0);
            var scl = Vector3.one * F(a[3]);
            bool ok;
            if (!near) ok = edge && Put("nuova/pino_laricio_bordo_lod", pos, rot, scl) || Put("nuova/pino_laricio_lod", pos, rot, scl);
            else if (edge) ok = Put("nuova/pino_laricio_bordo_" + (v % 2), pos, rot, scl, shadow) || Put("nuova/pino_laricio_2", pos, rot, scl, shadow);
            else ok = Put("nuova/pino_laricio_" + v, pos, rot, scl, shadow);
            if (ok) { nTrees++; Tronco(x, z, .22f * F(a[3])); }
        }
    }

    // ---------------- INGOMBRI ED EDIFICI NUOVI ----------------

    // Rettangoli senza alberi sparsi (chiesa, panificio): "ingombri" di canolo_nuova.json = [xmin, zmin, xmax, zmax].
    static void Ingombri()
    {
        if (!lay.TryGetValue("ingombri", out var r)) return;
        foreach (var q in L(r)) { var a = L(q); boxes.Add(new Vector4(F(a[0]), F(a[1]), F(a[2]), F(a[3]))); }
    }

    // Edifici veri di Canolo (Resources/Models/v5/nuova/edifici/edifici.json, da canolo_nuova_edifici.py): posa "unity" {x, z, yaw} (pivot = centro della sagoma). La quota e' la media del
    // terreno su centro e vertici della sagoma, ma al massimo 0,9 m sopra il punto piu' basso (le mura scendono solo di 1 m: niente vuoto a valle). Oltre 60 m dall'area giocabile si posa il
    // LOD1 (_l1) senza ombra. Gli edifici OSM corrispondenti ("osm") non si disegnano piu' (ne' il vecchio v5/canolo ne' l'estrusione); gli id in "sostituiti" restano ai modelli a mano.
    // Se il file o un modello mancano resta il vecchio edificio.
    static void EdificiNuovi()
    {
        var a = Resources.Load<TextAsset>("Models/v5/nuova/edifici/edifici");
        if (a == null) return;
        var done = new HashSet<long>();   // le file lunghe sono divise in pezzi (b<id>a, b<id>b...) con lo stesso "osm"
        foreach (Dictionary<string, object> o in L(Dc(Mini.Parse(a.text))["edifici"]))
        {
            long osm = (long)(double)o["osm"];
            var u = Dc(o["unity"]);
            float ux = F(u["x"]), uz = F(u["z"]), cx = F(o["cx"]), cz = F(o["cz"]);
            var pts = L(o["pts"]);
            string id = (string)o["id"];
            var rot = Quaternion.Euler(0, F(u["yaw"]), 0);
            // sagoma nel riferimento del modello: serve qui e alle case che lo riusano
            var sagoma = new Vector2[pts.Count];
            for (int i = 0; i < sagoma.Length; i++)
            {
                var v = V2(pts[i]);
                sagoma[i] = XZ(Quaternion.Inverse(rot) * new Vector3(cs * (v.x - cx) - sn * (v.y - cz), 0, sn * (v.x - cx) + cs * (v.y - cz)));
            }
            impronte[id] = sagoma;
            if (replaced.Contains(osm) && !done.Contains(osm)) continue;
            float sum = Ground(ux, uz), min = sum;
            Vector2 lo = new Vector2(ux, uz), hi = lo;
            foreach (var q in pts)   // vertice nel frame del LEGGIMI (x est, z nord) -> Unity: stessa rotazione di ToU, relativa al centro
            {
                var v = V2(q);
                float dx = v.x - cx, dz = v.y - cz, px = ux + cs * dx - sn * dz, pz = uz + sn * dx + cs * dz, g = Ground(px, pz);
                sum += g; min = Mathf.Min(min, g);
                lo = Vector2.Min(lo, new Vector2(px, pz)); hi = Vector2.Max(hi, new Vector2(px, pz));
            }
            float y = Mathf.Min(sum / (pts.Count + 1), min + .9f);
            bool far = Dist(Play, ux, uz) > 60f && o.ContainsKey("lod1");
            bool abitata = o.TryGetValue("ingressi", out var porte) && L(porte).Count > 0;
            var pos = new Vector3(ux, y, uz);
            if (!Put("nuova/edifici/" + (far && !abitata ? (string)o["lod1"] : id), pos, rot, Vector3.one, !far)) continue;
            Muro(Posata(sagoma, pos, rot));
            if (abitata)
                foreach (var porta in L(porte))
                {
                    var q = L(porta);
                    var origin = pos + rot * new Vector3(F(q[0]), 0, F(q[1]));
                    var normal = rot * new Vector3(F(q[2]), 0, F(q[3]));
                    Ingresso(origin, normal, 1, false);
                }
            replaced.Add(osm); done.Add(osm);
            boxes.Add(new Vector4(lo.x - 3, lo.y - 3, hi.x + 3, hi.y + 3));
            nNuovi++;
        }
        CaseNuove();
    }

    // Case che infittiscono il paese (chiave "case" di canolo_nuova.json, da case_nuove.py): {m modello in nuova/edifici, x, z, yaw, p 4 angoli dell'impronta, i porte, far}.
    // Stessa quota di EdificiNuovi; Modello pieno con ombra e arredo d'ingresso da vicino, "_l1" da lontano (LODGroup per cella).
    static void CaseNuove()
    {
        if (!lay.TryGetValue("case", out var elenco)) return;
        foreach (Dictionary<string, object> o in L(elenco))
        {
            float x = F(o["x"]), z = F(o["z"]);
            float sum = Ground(x, z), min = sum;
            var p = L(o["p"]);
            Vector2 lo = new Vector2(x, z), hi = lo;
            for (int i = 0; i + 1 < p.Count; i += 2)
            {
                var q = new Vector2(F(p[i]), F(p[i + 1]));
                float g = Ground(q.x, q.y);
                sum += g; min = Mathf.Min(min, g);
                lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q);
            }
            var pos = new Vector3(x, Mathf.Min(sum / (p.Count / 2 + 1), min + .9f), z);
            var rot = Quaternion.Euler(0, F(o["yaw"]), 0);
            string modello = "nuova/edifici/" + (string)o["m"];
            lodCell = LodCell(LodLeggero, pos);
            Put(modello + "_l1", pos, rot, Vector3.one);
            lodCell = LodCell(LodPieno, pos);   // anche l'arredo d'ingresso, qui sotto
            if (!Put(modello, pos, rot, Vector3.one, true)) { lodCell = null; continue; }
            MuroCasa(o, pos, rot);
            if (o.TryGetValue("i", out var porte))
                foreach (var porta in L(porte))
                {
                    var q = L(porta);
                    Ingresso(pos + rot * new Vector3(F(q[0]), 0, F(q[1])), rot * new Vector3(F(q[2]), 0, F(q[3])), 1, false);
                }
            lodCell = null;
            boxes.Add(new Vector4(lo.x - 3, lo.y - 3, hi.x + 3, hi.y + 3));
            nNuovi++;
        }
    }

    // ---------------- ALBERI ----------------

    static bool Blocked(float x, float z)
    {
        if (InPlay(x, z, 8)) return true;
        foreach (var b in boxes) if (x > b.x && x < b.z && z > b.y && z < b.w) return true;
        foreach (var r in roadPts) { float dx = r.x - x, dz = r.y - z; if (dx * dx + dz * dz < r.z * r.z) return true; }
        return false;
    }

    // Il bosco vicino (fino a boscoRaggio) e' istanziato da Understory.cs, con sottobosco e LOD; qui restano solo i coni lontani dei boschi OSM, fino a 1,1 km.
    static void Alberi(Dictionary<string, object> osm)
    {
        const float st = 20f, rmax = 1100f;
        float rmin = GlobalConfig.Instance.boscoRaggio;
        for (float dx = -rmax; dx <= rmax; dx += st)
            for (float dz = -rmax; dz <= rmax; dz += st)
            {
                float r2 = dx * dx + dz * dz;
                if (r2 < rmin * rmin || r2 > rmax * rmax) continue;
                float X = Center.x + dx + ((float)rnd.NextDouble() - .5f) * st * .9f, Z = Center.y + dz + ((float)rnd.NextDouble() - .5f) * st * .9f;
                if (!InForest(X, Z) || Blocked(X, Z)) continue;
                float y = Ground(X, Z);
                if (Mathf.Abs(Ground(X + 3, Z) - y) > 2.4f || Mathf.Abs(Ground(X, Z + 3) - y) > 2.4f) continue; // troppo ripido
                nTrees++;
                float s = 1f + (float)rnd.NextDouble() * .7f;
                var rot = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                if (!Put("abete_lod1", new Vector3(X, y, Z), rot, Vector3.one * s))
                    Cone(M(Pines[rnd.Next(3)], X, Z, false, false), X, y, Z, 1.8f * s, 6f * s, 5, false);
            }

        // del grande "ingombro" a est della chiesa non si tiene conto (lascerebbe un vuoto spelato): i fabbricati veri hanno gia' il loro
        var edifici = new List<Vector4>(boxes);
        if (lay.TryGetValue("ingombri", out var ing))
            foreach (var q in L(ing))
            {
                var a = L(q);
                if ((F(a[2]) - F(a[0])) * (F(a[3]) - F(a[1])) > 3000) edifici.Remove(new Vector4(F(a[0]), F(a[1]), F(a[2]), F(a[3])));
            }
        List<Vector2[]> Poligoni(string key) => Polys(osm, key, true).ConvertAll(q => q.p);
        var pineta = lay.TryGetValue("pineta", out var pin) ? L(pin).ConvertAll(q => { var a = L(q); return new Vector4(F(a[0]), F(a[1]), F(a[2]), F(a[3])); }) : new List<Vector4>();
        Understory.Prepara(root, edifici, roadPts, Poligoni("boschi"), Poligoni("prati"), Poligoni("acque"), pineta.ToArray());
    }

    static void Prism(MB m, float x, float y, float z, float r, float h, int sides)
    {
        for (int k = 0; k < sides; k++)
        {
            float a0 = k * 2 * Mathf.PI / sides, a1 = (k + 1) * 2 * Mathf.PI / sides;
            Vector3 b0 = new Vector3(x + Mathf.Cos(a0) * r, y, z + Mathf.Sin(a0) * r), b1 = new Vector3(x + Mathf.Cos(a1) * r, y, z + Mathf.Sin(a1) * r);
            m.Quad(b0, b1, b1 + Vector3.up * h, b0 + Vector3.up * h, new Vector3(Mathf.Cos((a0 + a1) / 2), 0, Mathf.Sin((a0 + a1) / 2)));
        }
    }

    // Cono con la base in y e l'apice a y+h (h negativo = capovolto).
    static void Cone(MB m, float x, float y, float z, float r, float h, int sides, bool cap)
    {
        var apex = new Vector3(x, y + h, z);
        float sg = Mathf.Sign(h);
        for (int k = 0; k < sides; k++)
        {
            float a0 = k * 2 * Mathf.PI / sides, a1 = (k + 1) * 2 * Mathf.PI / sides;
            Vector3 b0 = new Vector3(x + Mathf.Cos(a0) * r, y, z + Mathf.Sin(a0) * r), b1 = new Vector3(x + Mathf.Cos(a1) * r, y, z + Mathf.Sin(a1) * r);
            var o = new Vector3(Mathf.Cos((a0 + a1) / 2), 0, Mathf.Sin((a0 + a1) / 2));
            m.Tri(b0, b1, apex, o * Mathf.Abs(h) + Vector3.up * r * sg);
            if (cap) m.Tri(b0, b1, new Vector3(x, y, z), Vector3.down * sg);
        }
    }

    // ---------------- JSON MINIMO ----------------

    // JsonUtility non legge dizionari né array di array: oggetti -> Dictionary, array -> List, numeri -> double.
    internal static class Mini
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i);
                    var k = (string)Val(s, ref i);
                    Ws(s, ref i); i++; // ':'
                    d[k] = Val(s, ref i);
                    Ws(s, ref i);
                    if (s[i++] == '}') return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i));
                    Ws(s, ref i);
                    if (s[i++] == ']') return l;
                }
            }
            if (c == '"')
            {
                int j = ++i;
                while (s[i] != '"') { if (s[i] == '\\') i++; i++; }
                return s.Substring(j, i++ - j);
            }
            int a = i;
            while (i < s.Length && ",]} \t\r\n".IndexOf(s[i]) < 0) i++;
            string t = s.Substring(a, i - a);
            if (t == "true") return true;
            if (t == "false") return false;
            if (t == "null") return null;
            return double.Parse(t, CultureInfo.InvariantCulture);
        }
    }
}
