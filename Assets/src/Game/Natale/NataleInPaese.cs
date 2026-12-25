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

    ParticleSystem neve;
    readonly Dictionary<string, GameObject> luminarie = new Dictionary<string, GameObject>();
    int giorno = -1;
    Transform manto;

    /// <summary>Le foto sul mobile (credenza di casa).</summary>
    public static Vector3 FotoGiulia => Regia.Casa + new Vector3(.62f, 1f, .25f);
    public static Vector3 FotoAnna => Regia.Casa + new Vector3(.9f, 1f, .25f);

    void Start()
    {
        Tormenta = 1;
        Nevicata();
        Casa();
        StartCoroutine(Paese());
    }

    void Casa()
    {
        if (!WorldAnchors.HomeSpawn) return;
        Vector3 o = Regia.Casa;
        var p = WorldBuilder.Group("Natale in casa", transform);
        NataleModelli.Metti(NataleModelli.Albero, p, o + new Vector3(6.55f, 0, 2.75f), new Vector3(.45f, 1.5f, .45f), new Color(.1f, .35f, .18f));
        NataleModelli.Metti(NataleModelli.Presepe, p, o + new Vector3(1.55f, 1f, .2f), new Vector3(.45f, .18f, .25f), new Color(.5f, .35f, .2f));
        Foto.Cornice(p, NataleModelli.FotoGiulia, GameState.Current.Daughter, FotoGiulia);
        Foto.Cornice(p, NataleModelli.FotoAnna, Foto.Anna, FotoAnna);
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
        r.sharedMaterial = WorldBuilder.Mat(new Color(.9f, .92f, .96f), true);
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Update()
    {
        var s = GameState.Current;
        var p = WorldAnchors.Player;
        if (s == null || !p) return;
        neve.transform.position = p.position + Vector3.up * 8;
        bool dentro = BottegheScena.DaScena(Botteghe.Chiesa, out var chiesa, out _, out _, out _, out _) && Mathf.Abs(p.position.x - chiesa.x) < 30
            || WorldAnchors.HomeSpawn && Mathf.Abs(p.position.x - WorldAnchors.HomeSpawn.position.x) < 30;
        var e = neve.emission;
        e.rateOverTime = dentro ? 0 : (60 + 25 * Mathf.Min(s.Day, Natale.UltimoGiorno)) * Tormenta;
        if (dentro && neve.particleCount > 0) neve.Clear();

        foreach (var kv in luminarie)
        {
            var v = s.Find(kv.Key);
            bool accesa = v == null || !v.Taken;
            if (kv.Value.activeSelf != accesa) kv.Value.SetActive(accesa);
        }
        if (giorno != s.Day) { giorno = s.Day; StartCoroutine(Posa(Mathf.Clamp01(giorno / (float)Natale.UltimoGiorno))); }
    }

    // ponytail: chiazze di neve posate con raggi dall'alto intorno al negozio (non shader sul Terrain):
    // sui tetti dipende dai collider. Per una copertura vera serve uno shader di neve nei materiali.
    IEnumerator Posa(float quanta)
    {
        yield return null; yield return null;
        if (giorno == Natale.UltimoGiorno) UIKit.Toast("È Natale, la bottega resta chiusa. [N] siediti a tavola.", 12f, true);
        var centro = WorldAnchors.ShopEntrance ? WorldAnchors.ShopEntrance.position : Vector3.zero;
        if (manto) Destroy(manto.gameObject);
        manto = WorldBuilder.Group("Manto di neve", transform);
        var caso = new System.Random(96);
        var vert = new List<Vector3>(); var tri = new List<int>(); var norm = new List<Vector3>();
        const float passo = 1.1f;
        int raggi = 0;
        for (float x = -45; x <= 45; x += passo)
            for (float z = -45; z <= 45; z += passo)
            {
                float soglia = (float)caso.NextDouble(), dx = (float)caso.NextDouble() - .5f, dz = (float)caso.NextDouble() - .5f;
                if (soglia > quanta * .9f) continue;
                if (++raggi % 150 == 0) yield return null;
                if (!Physics.Raycast(new Vector3(centro.x + x + dx, centro.y + 40, centro.z + z + dz), Vector3.down, out var h, 80, ~0, QueryTriggerInteraction.Ignore)
                    || h.normal.y < .7f || h.collider is CapsuleCollider || h.collider is CharacterController) continue;
                float raggio = .25f + .65f * quanta * (1 - soglia);
                var q = Quaternion.FromToRotation(Vector3.up, h.normal);
                int n0 = vert.Count;
                vert.Add(h.point + h.normal * .025f); norm.Add(h.normal);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 6.2832f / 7, r = raggio * (.7f + .5f * (float)caso.NextDouble());
                    vert.Add(h.point + q * new Vector3(Mathf.Cos(a) * r, .012f, Mathf.Sin(a) * r)); norm.Add(h.normal);
                    tri.Add(n0); tri.Add(n0 + 1 + (i + 1) % 7); tri.Add(n0 + 1 + i);
                }
            }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vert); mesh.SetNormals(norm); mesh.SetTriangles(tri, 0);
        var go = new GameObject("Chiazze");
        go.transform.SetParent(manto);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = WorldBuilder.Mat(new Color(.86f, .89f, .94f));
    }
}
