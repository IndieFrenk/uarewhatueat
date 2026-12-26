using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Il paese a Natale: neve che scende e si posa, luminarie, manifesto; in casa albero, presepe, foto e il quaderno di Anna.</summary>
public sealed class NataleInPaese : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(NataleInPaese)).AddComponent<NataleInPaese>();

    /// <summary>Moltiplica la nevicata (la passeggiata la alza).</summary>
    public static float Tormenta = 1;

    /// <summary>Il prologo vuole la neve alta anche il primo giorno.</summary>
    public static float? Coperta;
    float posata = -1;
    ParticleSystem neve;
    readonly Dictionary<string, GameObject> luminarie = new Dictionary<string, GameObject>();
    int giorno = -1;
    Transform manto;

    /// <summary>Le foto di famiglia, appese insieme sopra la credenza (centro del quadro; le cornici sono nel modello di casa).</summary>
    public static Vector3 FotoGiulia => Regia.Casa + new Vector3(.62f, 1.55f, .022f);
    public static Vector3 FotoAnna => Regia.Casa + new Vector3(.98f, 1.55f, .022f);

    void Start()
    {
        Tormenta = 1;
        Nevicata();
        Casa();
        StartCoroutine(Paese());
    }

    /// <summary>Albero, presepe, foto e quaderno: il prologo li toglie negli anni in cui non c'erano.</summary>
    internal static Transform Addobbi;

    void Casa()
    {
        if (!WorldAnchors.HomeSpawn) return;
        Vector3 o = Regia.Casa;
        var p = Addobbi = WorldBuilder.Group("Natale in casa", transform);
        NataleModelli.Metti(NataleModelli.Albero, p, o + new Vector3(6.35f, 0, .62f), new Vector3(.45f, 1.5f, .45f), new Color(.1f, .35f, .18f));
        NataleModelli.Metti(NataleModelli.Presepe, p, o + new Vector3(1.98f, .94f, .25f), new Vector3(.45f, .18f, .25f), new Color(.5f, .35f, .2f));
        Foto.Quadro(p, GameState.Current.Daughter, FotoGiulia, 180, .2f);
        Foto.Quadro(p, Foto.Anna, FotoAnna, 180, .2f);
        Foto.Quadro(p, GameState.Current.Protagonist, o + new Vector3(1.34f, 1.55f, .022f), 180, .2f);
        QuadernoCucina.Metti(p, o + new Vector3(2.6f, .9f, 4.55f));
    }

    IEnumerator Paese()
    {
        yield return null; yield return null; // botteghe e paese devono essere montati
        foreach (var h in VillageRoutine.Homes)
        {
            if (!VillageRoutine.Spots.TryGetValue("casa_" + h.Who, out var spot)) continue;
            float y = VillageDay.Ground(spot.X, spot.Z, Canolo.GroundAt(spot.X, spot.Z));
            luminarie[h.Who] = Fila(new Vector3(spot.X, y + 2.7f, spot.Z + .15f), Vector3.right);
        }
        if (BottegheScena.DaScena(Botteghe.Chiesa, out _, out _, out _, out _, out var fuori) && fuori)
        {
            Fila(fuori.position + Vector3.up * 3.6f - fuori.forward, fuori.right);
            var m = fuori.position - fuori.forward * 1.1f + fuori.right * 1.5f + Vector3.up * 1.2f;
            NataleModelli.Metti(NataleModelli.Manifesto, transform, m, new Vector3(.7f, .9f, .03f), BottegaUI.Paper, fuori.eulerAngles.y);
            var t = CounterTools.Display(WorldBuilder.Group("Scritta manifesto", transform), m + fuori.forward * .04f + Vector3.up * .45f, .009f);
            t.transform.rotation = Quaternion.LookRotation(-fuori.forward);
            t.text = "NOVENA DI NATALE\nogni sera in chiesa\n16 - 24 dicembre"; t.color = new Color(.35f, .05f, .05f);
        }
    }

    GameObject Fila(Vector3 centro, Vector3 lungo)
    {
        var g = WorldBuilder.Group("Luminaria", transform);
        g.position = centro;
        if (!NataleModelli.Prova(NataleModelli.Luminaria, g, centro, Quaternion.LookRotation(Vector3.Cross(lungo, Vector3.up)).eulerAngles.y))
            for (int i = -5; i <= 5; i++)
                NataleModelli.Cosa(g, centro + lungo * (i * .22f) - Vector3.up * (.2f - i * i * .008f), Vector3.one * .06f,
                    (i & 1) == 0 ? new Color(1f, .8f, .35f) : new Color(1f, .35f, .25f), true);
        return g.gameObject;
    }

    void Nevicata()
    {
        neve = new GameObject("Neve").AddComponent<ParticleSystem>();
        neve.transform.SetParent(transform);
        var main = neve.main;
        main.startLifetime = 9; main.startSpeed = 0; main.maxParticles = 3000;
        main.startSize = new ParticleSystem.MinMaxCurve(.015f, .045f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = .012f;
        var forma = neve.shape;
        forma.shapeType = ParticleSystemShapeType.Box; forma.scale = new Vector3(24, .5f, 24);
        var rumore = neve.noise; rumore.enabled = true; rumore.strength = .25f; rumore.frequency = .3f;
        var r = neve.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Fiocco(); // tondo e sfumato, non quadratini
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Update()
    {
        var s = GameState.Current;
        var p = WorldAnchors.Player;
        if (s == null || !p) return;
        neve.transform.position = p.position + Vector3.up * 8;
        bool dentro = p.position.x > 3000; // tutte le stanze sono isole oltre il terreno (GameFlow.LuogoDi)
        var e = neve.emission;
        e.rateOverTime = dentro ? 0 : (60 + 25 * Mathf.Min(s.Day, Natale.UltimoGiorno)) * Tormenta;
        if (dentro && neve.particleCount > 0) neve.Clear();

        foreach (var kv in luminarie)
        {
            var v = s.Find(kv.Key);
            bool accesa = v == null || !v.Taken;
            if (kv.Value.activeSelf != accesa) kv.Value.SetActive(accesa);
        }
        float quanta = Coperta ?? Mathf.Clamp01(s.Day / (float)Natale.UltimoGiorno);
        if (giorno != s.Day || quanta != posata) { giorno = s.Day; posata = quanta; StartCoroutine(Posa(quanta)); }
    }

    // ponytail: un solo manto a griglia posato con raggi dall'alto (non shader sul Terrain):
    // sui tetti dipende dai collider. Per una copertura vera serve uno shader di neve nei materiali.
    IEnumerator Posa(float quanta)
    {
        yield return null; yield return null;
        var centro = WorldAnchors.ShopEntrance ? WorldAnchors.ShopEntrance.position : Vector3.zero;
        if (manto) Destroy(manto.gameObject);
        manto = WorldBuilder.Group("Manto di neve", transform);
        foreach (var z in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) // sotto la neve alta l'orto non si vede
            if (z.name == "Zolla") z.enabled = quanta < .5f;
        yield return Telo(quanta, .5f, Mathf.Min(centro.x - 35, -62), Mathf.Max(centro.x + 35, 60), Mathf.Min(centro.z - 35, -80), Mathf.Max(centro.z + 35, 30));
        // il resto del giocabile a maglia larga; i teli si sovrappongono di una decina di metri, dove sfumano
        yield return Telo(quanta, 1, -110, 145, 20, 145);   // i prati a nord e il bosco dei pini
        yield return Telo(quanta, 1, 50, 145, -90, 32);     // chiesa, panificio
        yield return Telo(quanta, 1, -70, 145, -200, -70);  // scuola, Via Manzoni
    }

    static float Soglia(float quanta) => Mathf.Lerp(.74f, .24f, quanta); // il 16 poche chiazze, il 25 quasi tutto bianco
    static float Chiazza(float x, float z) => .65f * Mathf.PerlinNoise(x * .33f + 11, z * .33f + 7) + .35f * Mathf.PerlinNoise(x * 1.25f, z * 1.25f);

    /// <summary>In quel punto, all'aperto, si vede la neve posata (stesso conto del telo).</summary>
    public static bool SullaNeve(float x, float z) =>
        Chiazza(x, z) > Soglia(Coperta ?? Mathf.Clamp01((GameState.Current?.Day ?? 1) / (float)Natale.UltimoGiorno));

    IEnumerator Telo(float quanta, float passo, float x0, float x1, float z0, float z1)
    {
        int nx = (int)((x1 - x0) / passo) + 1, nz = (int)((z1 - z0) / passo) + 1;
        var vert = new Vector3[nx * nz]; var uv = new Vector2[nx * nz]; var buono = new bool[nx * nz];
        float soglia = Soglia(quanta);
        for (int i = 0; i < nx; i++)
        {
            if (i % 8 == 7) yield return null;
            for (int j = 0; j < nz; j++)
            {
                int k = i * nz + j;
                float x = x0 + i * passo, z = z0 + j * passo;
                if (x > -.2f && x < WorldBuilder.ShopW + .2f && z > -.1f && z < WorldBuilder.ShopD + .2f) continue; // la bottega è nel paese: dentro non nevica
                // chiazze larghe più un bordo frastagliato
                float n = Chiazza(x, z);
                float orlo = Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(z - z0, z1 - z)) / 8; // il manto sfuma ai margini, non finisce di netto
                uv[k] = new Vector2(Mathf.Min(.5f + (n - soglia) * 3.5f, orlo), Mathf.PerlinNoise(x * .9f + 40, z * .9f)); // u copertura, v ombre leggere
                float terra = Canolo.GroundAt(x, z); // solo a terra: tetti e soffitti hanno collisori che non coincidono col disegno
                if (!Physics.Raycast(new Vector3(x, terra + 1.9f, z), Vector3.down, out var h, 2.6f, ~0, QueryTriggerInteraction.Ignore)
                    || h.normal.y < .7f || h.collider is CapsuleCollider || h.collider is CharacterController) continue;
                buono[k] = true;
                vert[k] = h.point + Vector3.up * .055f; // sopra il piazzale del bar, che è disegnato 4 cm oltre il suo collisore
            }
        }
        // Ai cordoli la neve della strada sale fino al marciapiede: altrimenti il telo passa sotto lo spigolo e lascia una striscia nera.
        var alto = new float[vert.Length];
        for (int k = 0; k < vert.Length; k++)
        {
            alto[k] = vert[k].y;
            if (!buono[k]) continue;
            foreach (int v in new[] { k - nz - 1, k - nz, k - nz + 1, k - 1, k + 1, k + nz - 1, k + nz, k + nz + 1 })
                if (v >= 0 && v < vert.Length && buono[v] && vert[v].y - vert[k].y > .08f && vert[v].y - vert[k].y < .25f) alto[k] = Mathf.Max(alto[k], vert[v].y);
        }
        for (int k = 0; k < vert.Length; k++) vert[k].y = alto[k];
        var tri = new List<int>();
        void Faccia(int a, int b, int c)
        {
            if (!buono[a] || !buono[b] || !buono[c] || uv[a].x < .3f && uv[b].x < .3f && uv[c].x < .3f) return;
            float ya = vert[a].y, yb = vert[b].y, yc = vert[c].y;
            if (Mathf.Max(ya, Mathf.Max(yb, yc)) - Mathf.Min(ya, Mathf.Min(yb, yc)) > .5f * passo + (passo < 1 ? 0 : .25f)) return; // niente teli tra tetto e strada
            tri.Add(a); tri.Add(b); tri.Add(c);
        }
        for (int i = 0; i < nx - 1; i++)
            for (int j = 0; j < nz - 1; j++)
            {
                int k = i * nz + j;
                Faccia(k, k + 1, k + nz + 1); Faccia(k, k + nz + 1, k + nz);
            }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.vertices = vert; mesh.uv = uv; mesh.triangles = tri.ToArray(); mesh.RecalculateNormals();
        var go = new GameObject("Chiazze");
        go.transform.SetParent(manto);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.sharedMaterial = Bianco();
    }

    internal static Material Fiocco()
    {
        var t = new Texture2D(32, 32) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 32; i++)
            for (int j = 0; j < 32; j++)
                t.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01(1.6f - Vector2.Distance(new Vector2(i, j), new Vector2(15.5f, 15.5f)) / 10f)));
        t.Apply();
        return new Material(Resources.Load<Material>("Neve")) { mainTexture = t };
    }

    static Material bianco;

    /// <summary>Neve trasparente sui bordi: l'alfa sta in una sfumatura, la copertura di ogni punto nella sua u.</summary>
    static Material Bianco()
    {
        if (bianco) return bianco;
        var t = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++)
            for (int j = 0; j < 64; j++)
            {
                float l = Mathf.Lerp(.84f, 1, j / 63f);
                t.SetPixel(i, j, new Color(l * .97f, l * .985f, l, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .62f, i / 63f))));
            }
        t.Apply();
        bianco = new Material(Resources.Load<Material>("Neve")) { mainTexture = t };
        return bianco;
    }
}
