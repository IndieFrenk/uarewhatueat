using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Il bosco attorno a Canolo: alberi e sottobosco istanziati (un draw per variante e LOD), dissolvenza a retino, niente oltre la nebbia.
/// Canolo.Build() lo crea con gli ingombri del paese (salvati nella scena cotta); le piante si distribuiscono all'avvio (Bosco.cs).
/// Visibile solo in Play, con culling sulla Camera.main.</summary>
public sealed class Understory : MonoBehaviour
{
    [SerializeField] Vector4[] case_, pineta;
    [SerializeField] Vector3[] vie;

    /// <summary>Si cammina sulla strada o sul marciapiede (x, z, raggio salvati nella scena).</summary>
    internal bool SuVia(float x, float z, float dentro = 0)
    {
        foreach (var r in vie) { float dx = r.x - x, dz = r.y - z, raggio = r.z - dentro; if (dx * dx + dz * dz < raggio * raggio) return true; }
        return false;
    }
    [SerializeField] Vector2[] punti;       // vertici di tutti i poligoni
    [SerializeField] int[] lunghezze, generi; // per poligono: n. vertici e genere (0 bosco, 1 prato, 2 acqua)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        if (!FindAnyObjectByType<Understory>()) Debug.LogWarning("Bosco assente nella scena: rilanciare uarewhatueat/Cuoci il mondo nella scena.");
    };

    /// <summary>Chiamato da Canolo.Build(): salva solo gli ingredienti.</summary>
    public static void Prepara(Transform padre, List<Vector4> edifici, List<Vector3> strade, List<Vector2[]> boschi, List<Vector2[]> prati, List<Vector2[]> acque, Vector4[] pineta)
    {
        var u = WorldBuilder.Group("Bosco", padre).gameObject.AddComponent<Understory>();
        u.case_ = edifici.ToArray(); u.vie = strade.ToArray(); u.pineta = pineta;
        var p = new List<Vector2>(); var n = new List<int>(); var g = new List<int>();
        var gruppi = new[] { boschi, prati, acque };
        for (int k = 0; k < 3; k++)
            foreach (var poly in gruppi[k]) { p.AddRange(poly); n.Add(poly.Length); g.Add(k); }
        u.punti = p.ToArray(); u.lunghezze = n.ToArray(); u.generi = g.ToArray();
    }

    const int Tipi = 32, Alberate = Bosco.Felce;  // i tipi < Felce stanno nelle celle grandi (visibili lontano)
    const float CellaA = 32, CellaS = 10, VicinoS = 46;

    sealed class Lotto   // tutte le istanze visibili di una mesh in questo frame
    {
        public Mesh mesh;
        public Matrix4x4[] m = new Matrix4x4[64];
        public int n, tri;
        public RenderParams rp;
        public void Metti(in Matrix4x4 x) { if (n == m.Length) System.Array.Resize(ref m, n * 2); m[n++] = x; }
    }

    struct Voce { public Matrix4x4 m, imp; public float x, z; public int tipo; }
    sealed class Cella { public Voce[] voci; public Bounds b; }

    readonly Lotto[,] lotti = new Lotto[Tipi, 3];   // [tipo, lod]; lod 2 = sagoma lontana, condivisa dalle varianti di una specie
    readonly List<Lotto> tutti = new List<Lotto>();
    readonly List<Cella> alberi = new List<Cella>();
    readonly Dictionary<long, Cella> sotto = new Dictionary<long, Cella>();
    readonly List<Bosco.Pianta> tmp = new List<Bosco.Pianta>(256);
    readonly List<Voce> tmpVoci = new List<Voce>(256);
    readonly Plane[] piani = new Plane[6];
    Bosco bosco;
    Terrain terreno;
    float vista = -1;
    static Understory attivo;

    void Start()
    {
        terreno = Terrain.activeTerrain;
        var mat = Resources.Load<Material>("Bosco/bosco");
        var dati = Resources.Load<TextAsset>("Bosco/modelli");
        if (!terreno || !mat || !dati || !mat.mainTexture)
        {
            Debug.LogError($"Bosco: mancano terreno ({(bool)terreno}), Resources/Bosco/bosco.mat ({(bool)mat}), modelli.bytes ({(bool)dati}) o atlante.png ({mat && mat.mainTexture})");
            enabled = false; return;
        }
        var meshes = Leggi(dati.bytes);
        for (int t = 0; t < Tipi; t++)
            for (int l = 0; l < 3; l++)
            {
                string nome = l < 2 ? Bosco.Nomi[t] + "_" + l : t < Bosco.Caduto ? Bosco.Nomi[t].TrimEnd('0', '1', '2', '3') + "_imp" : null;
                if (nome == null || !meshes.TryGetValue(nome, out var mesh))
                {
                    if (l == 0) { Debug.LogError("Bosco: in modelli.bytes manca " + nome + " (rigenerare con bosco_v6.py)"); enabled = false; return; }
                    continue;
                }
                var gemello = tutti.Find(x => x.mesh == mesh);
                if (gemello == null)
                {
                    gemello = new Lotto { mesh = mesh, tri = (int)mesh.GetIndexCount(0) / 3 };
                    gemello.rp = new RenderParams(mat)
                    {
                        matProps = new MaterialPropertyBlock(), receiveShadows = true,
                        shadowCastingMode = l == 0 && t < Alberate ? ShadowCastingMode.On : ShadowCastingMode.Off
                    };
                    tutti.Add(gemello);
                }
                lotti[t, l] = gemello;
            }

        var poligoni = new[] { new List<Vector2[]>(), new List<Vector2[]>(), new List<Vector2[]>() };
        for (int k = 0, a = 0; k < lunghezze.Length; a += lunghezze[k], k++)
        {
            var p = new Vector2[lunghezze[k]];
            System.Array.Copy(punti, a, p, 0, p.Length);
            poligoni[generi[k]].Add(p);
        }
        bosco = new Bosco(case_, vie, poligoni[0], poligoni[1], poligoni[2], pineta, Sentiero.Near);
        PiantaAlberi();
        Shader.SetGlobalFloat("_BoscoVento", GlobalConfig.Instance.boscoVento);
        attivo = this;
    }

    static Dictionary<string, Mesh> Leggi(byte[] bytes)
    {
        var d = new Dictionary<string, Mesh>();
        using var r = new BinaryReader(new MemoryStream(bytes));
        if (new string(r.ReadChars(4)) != "BSC1") { Debug.LogError("Bosco: modelli.bytes non riconosciuto"); return d; }
        for (int k = r.ReadInt32(); k > 0; k--)
        {
            var nome = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
            int nv = r.ReadInt32(), ni = r.ReadInt32();
            var p = new Vector3[nv]; var n = new Vector3[nv]; var uv = new Vector2[nv]; var c = new Color32[nv];
            for (int i = 0; i < nv; i++)
            {
                p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
            }
            var idx = new int[ni];
            for (int i = 0; i < ni; i++) idx[i] = r.ReadUInt16();
            var m = new Mesh { name = nome };
            m.vertices = p; m.normals = n; m.uv = uv; m.colors32 = c; m.triangles = idx;
            m.RecalculateBounds();
            d[nome] = m;
        }
        return d;
    }

    float Quota(float x, float z) => terreno.SampleHeight(new Vector3(x, 0, z)) + terreno.transform.position.y;

    static long Chiave(int i, int j) => ((long)i << 32) ^ (uint)j;

    void PiantaAlberi()
    {
        var cfg = GlobalConfig.Instance;
        var celle = new Dictionary<long, List<Voce>>();
        var tronchi = WorldBuilder.Group("Tronchi", transform);
        foreach (var p in bosco.Alberi(cfg.boscoRaggio, cfg.boscoDensitaAlberi))
        {
            float y = Quota(p.x, p.z);
            if (Mathf.Abs(Quota(p.x + 3, p.z) - y) > 2.4f || Mathf.Abs(Quota(p.x, p.z + 3) - y) > 2.4f) continue;   // troppo ripido
            var pos = new Vector3(p.x, y - .12f, p.z);
            var rot = Quaternion.Euler(0, p.yaw, 0);
            var v = new Voce { x = p.x, z = p.z, tipo = p.tipo, m = Matrix4x4.TRS(pos, rot, Vector3.one * p.scala) };
            if (lotti[p.tipo, 2] != null)   // la sagoma e' quella della variante 0: si riscala all'altezza di questa
                v.imp = Matrix4x4.TRS(pos, rot, Vector3.one * (p.scala * lotti[p.tipo, 0].mesh.bounds.max.y / lotti[p.tipo, 2].mesh.bounds.max.y));
            var k = Chiave(Mathf.FloorToInt(p.x / CellaA), Mathf.FloorToInt(p.z / CellaA));
            if (!celle.TryGetValue(k, out var l)) celle[k] = l = new List<Voce>();
            l.Add(v);

            // si cammina in tutto il paese e nel bosco attorno: collider su ogni tronco in piedi
            if (p.tipo >= Bosco.Caduto && p.tipo != Bosco.Secco) continue;
            var c = new GameObject("Tronco").AddComponent<CapsuleCollider>();
            c.transform.SetParent(tronchi, false);
            c.transform.position = pos;
            c.radius = .26f * p.scala; c.height = 4; c.center = Vector3.up * 1.8f;
        }
        foreach (var l in celle.Values) alberi.Add(NuovaCella(l, 9, 22));
    }

    static Cella NuovaCella(List<Voce> voci, float largo, float alto)
    {
        var c = new Cella { voci = voci.ToArray() };
        if (c.voci.Length == 0) return c;
        var p = (Vector3)c.voci[0].m.GetColumn(3);
        c.b = new Bounds(p, Vector3.zero);
        foreach (var v in c.voci) c.b.Encapsulate((Vector3)v.m.GetColumn(3));
        c.b.Encapsulate(c.b.max + Vector3.up * alto);
        c.b.Expand(largo);
        return c;
    }

    Cella CresciSotto(int i, int j)
    {
        bosco.Sottobosco(i, j, GlobalConfig.Instance.boscoDensitaSottobosco, tmp);
        tmpVoci.Clear();
        foreach (var p in tmp)
        {
            var pos = new Vector3(p.x, Quota(p.x, p.z) - .02f, p.z);
            var rot = Quaternion.Euler(0, p.yaw, 0);
            if (p.tipo >= Bosco.Lettiera || p.tipo == Bosco.Sasso || p.tipo == Bosco.Sasso + 1)   // adagiati sul pendio
                rot = Quaternion.FromToRotation(Vector3.up, terreno.terrainData.GetInterpolatedNormal(
                    (p.x - terreno.transform.position.x) / terreno.terrainData.size.x, (p.z - terreno.transform.position.z) / terreno.terrainData.size.z)) * rot;
            tmpVoci.Add(new Voce { x = p.x, z = p.z, tipo = p.tipo, m = Matrix4x4.TRS(pos, rot, Vector3.one * p.scala) });
        }
        return NuovaCella(tmpVoci, 2.5f, 2);
    }

    // Distanze (m) di un LOD: entra fra x e y, esce fra z e w. Le fasce di due LOD vicini coincidono: il retino nello shader e' complementare.
    Vector4 Fascia(int tipo, int lod)
    {
        var cfg = GlobalConfig.Instance;
        var sempre = new Vector2(-2, -1);
        if (tipo < Alberate)
        {
            float a = Mathf.Min(cfg.boscoLod0, vista - 20), b = Mathf.Min(cfg.boscoLod1, vista);
            if (lod == 0) return new Vector4(sempre.x, sempre.y, a - 4, a + 4);
            if (lod == 1) return new Vector4(a - 4, a + 4, b - 10, b);
            return new Vector4(b - 10, b, vista - 25, vista);
        }
        float fine = tipo >= Bosco.Funghi ? 26 : tipo == Bosco.Erba || tipo == Bosco.Erba + 1 ? 36 : 44;
        if (lotti[tipo, 1] == null) return new Vector4(sempre.x, sempre.y, fine - 8, fine);
        if (lod == 0) return new Vector4(sempre.x, sempre.y, 16, 22);
        return new Vector4(16, 22, fine - 8, fine);
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || bosco == null) return;
        var cfg = GlobalConfig.Instance;

        // il limite visivo segue la nebbia
        float v = cfg.boscoVistaMax;
        if (RenderSettings.fog && RenderSettings.fogDensity > 0) v = Mathf.Clamp(2.4f / RenderSettings.fogDensity, 80, v);
        if (Mathf.Abs(v - vista) > 4)
        {
            vista = v;
            for (int t = 0; t < Tipi; t++)
                for (int l = 0; l < 3; l++)
                    if (lotti[t, l] != null) lotti[t, l].rp.matProps.SetVector("_Fade", fasce[t * 3 + l] = Fascia(t, l));
        }

        var eye = cam.transform.position;
        GeometryUtility.CalculateFrustumPlanes(cam, piani);
        foreach (var l in tutti) l.n = 0;
        foreach (var c in alberi) Raccogli(c, eye, vista);

        int ci = Mathf.FloorToInt(eye.x / CellaS), cj = Mathf.FloorToInt(eye.z / CellaS), raggio = Mathf.CeilToInt(VicinoS / CellaS);
        int nuove = sotto.Count == 0 ? int.MaxValue : 4;   // poche celle nuove per frame: niente scatti camminando
        for (int i = ci - raggio; i <= ci + raggio; i++)
            for (int j = cj - raggio; j <= cj + raggio; j++)
            {
                float dx = (i + .5f) * CellaS - eye.x, dz = (j + .5f) * CellaS - eye.z;
                if (dx * dx + dz * dz > VicinoS * VicinoS) continue;
                if (!sotto.TryGetValue(Chiave(i, j), out var c))
                {
                    if (nuove-- <= 0) continue;
                    sotto[Chiave(i, j)] = c = CresciSotto(i, j);
                }
                Raccogli(c, eye, VicinoS);
            }

        var limiti = new Bounds(eye, Vector3.one * (vista * 2 + 80));
        foreach (var l in tutti)
        {
            l.rp.worldBounds = limiti;
            for (int s = 0; s < l.n; s += 1023) Graphics.RenderMeshInstanced(l.rp, l.mesh, 0, l.m, Mathf.Min(1023, l.n - s), s);
        }
    }

    readonly Vector4[] fasce = new Vector4[Tipi * 3];

    void Raccogli(Cella c, Vector3 eye, float limite)
    {
        if (c.voci.Length == 0 || c.b.SqrDistance(eye) > limite * limite || !GeometryUtility.TestPlanesAABB(piani, c.b)) return;
        foreach (var v in c.voci)
        {
            float dx = v.x - eye.x, dz = v.z - eye.z, d = Mathf.Sqrt(dx * dx + dz * dz);
            for (int l = 0; l < 3; l++)
            {
                var lotto = lotti[v.tipo, l];
                if (lotto == null) continue;
                var f = fasce[v.tipo * 3 + l];
                if (d >= f.x && d <= f.w) lotto.Metti(l == 2 ? v.imp : v.m);
            }
        }
    }

    /// <summary>Istanze e triangoli di vegetazione inviati nell'ultimo frame, per LOD, e draw call.</summary>
    public static string Statistiche()
    {
        if (!attivo) return "Bosco non attivo";
        var ist = new int[3]; var tri = new long[3];
        var visti = new HashSet<Lotto>();
        int draw = 0;
        for (int t = 0; t < Tipi; t++)
            for (int l = 0; l < 3; l++)
            {
                var x = attivo.lotti[t, l];
                if (x == null || !visti.Add(x)) continue;
                ist[l] += x.n; tri[l] += (long)x.n * x.tri; draw += (x.n + 1022) / 1023;
            }
        int piante = 0;
        foreach (var c in attivo.alberi) piante += c.voci.Length;
        return $"Bosco: {piante} alberi in {attivo.alberi.Count} celle, {attivo.sotto.Count} celle di sottobosco, vista {attivo.vista:0} m, {draw} draw. " +
               $"LOD0 {ist[0]} ist. {tri[0] / 1000}k tri, LOD1 {ist[1]} ist. {tri[1] / 1000}k, sagome {ist[2]} ist. {tri[2] / 1000}k. Totale {(tri[0] + tri[1] + tri[2]) / 1000}k tri.";
    }

    void OnDestroy()
    {
        foreach (var l in tutti) Destroy(l.mesh);
        if (attivo == this) attivo = null;
    }
}
