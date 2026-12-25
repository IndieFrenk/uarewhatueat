using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Strato basso in aggiunta alla foschia atmosferica. La profondità interrompe il raggio sui muri.
[DefaultExecutionOrder(110)]
public sealed class ValleyMist : MonoBehaviour
{
    const int MaxLamps = 12;          // come MAX_LAMPS in Mist.shader
    const float MarchDistance = 70f;  // oltre resta solo l'alone

    Material mist, halo;
    MeshRenderer screen;
    Camera cam;
    Mesh haloMesh;
    float[] keys = System.Array.Empty<float>();
    Light[] candidates = System.Array.Empty<Light>();
    Color[] haloColors = System.Array.Empty<Color>();
    readonly Vector4[] lampPos = new Vector4[MaxLamps], lampCol = new Vector4[MaxLamps],
        lampDir = new Vector4[MaxLamps], lampCone = new Vector4[MaxLamps];

    void Start()
    {
        cam = Camera.main;
        var shader = Resources.Load<Shader>("CanoloShaders/Mist");
        if (!cam || !shader || !shader.isSupported) { enabled = false; return; }
        cam.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Nebbia radente";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform,false);
        quad.transform.localPosition = Vector3.forward;
        screen = quad.GetComponent<MeshRenderer>();
        screen.shadowCastingMode = ShadowCastingMode.Off;
        screen.receiveShadows = false;
        screen.allowOcclusionWhenDynamic = false;
        screen.sharedMaterial = mist = new Material(shader);
        screen.enabled = false;

        var haloShader = Resources.Load<Shader>("CanoloShaders/LampHalo");
        if (haloShader && haloShader.isSupported) halo = new Material(haloShader);
    }

    // Un quad per lampione in un'unica mesh: aloni anche lontanissimi con un solo draw call.
    void BuildHalos()
    {
        if (!halo) return;
        var all = StreetLamp.All;
        if (haloColors.Length == all.Count * 4) return;
        if (!haloMesh)
        {
            var host = new GameObject("Aloni lampioni");
            host.transform.SetParent(transform, false);
            host.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            host.AddComponent<MeshFilter>().sharedMesh = haloMesh = new Mesh { name = "Aloni" };
            var r = host.AddComponent<MeshRenderer>();
            r.sharedMaterial = halo;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        var verts = new Vector3[all.Count * 4];
        var uv = new Vector2[verts.Length];
        var tris = new int[all.Count * 6];
        var bounds = new Bounds(all.Count > 0 ? all[0].transform.position : Vector3.zero, Vector3.one * 4);
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i].transform.position;
            bounds.Encapsulate(p);
            for (int k = 0; k < 4; k++)
            {
                verts[i * 4 + k] = p;
                uv[i * 4 + k] = new Vector2(k % 2 * 2 - 1, k / 2 * 2 - 1);
            }
            int v = i * 4, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
            tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }
        bounds.Expand(8);
        haloColors = new Color[verts.Length];
        haloMesh.Clear();
        haloMesh.vertices = verts;
        haloMesh.uv = uv;
        haloMesh.colors = haloColors;
        haloMesh.triangles = tris;
        haloMesh.bounds = bounds;
    }

    void LateUpdate()
    {
        if (!cam || !screen) return;
        var cfg = GlobalConfig.Instance;
        var eye = cam.transform.position;
        BuildHalos();
        var all = StreetLamp.All;
        // l'intensità si legge ogni frame: spente, tremolanti e fulminate si riflettono nel volume
        if (haloMesh && haloColors.Length == all.Count * 4)
        {
            for (int i = 0; i < all.Count; i++)
            {
                var l = all[i].Source;
                var c = l && l.enabled ? l.color.linear * (l.intensity / 28f * cfg.lampHalo) : Color.clear;
                for (int k = 0; k < 4; k++) haloColors[i * 4 + k] = c;
            }
            haloMesh.colors = haloColors;
        }
        // Stanze fuori mappa e bottega chiusa. Il volume si dissolve avvicinandosi alla porta.
        float outside = Mathf.InverseLerp(1f,-.5f,eye.z);
        if (eye.x<0 || eye.x>6 || eye.z>12) outside=1;
        float amount = cfg.mistStrength*outside*Mathf.Min(.027f,RenderSettings.fogDensity*.62f);
        screen.enabled = Mathf.Abs(eye.x)<600 && Mathf.Abs(eye.z)<600 && eye.y<14 && cfg.mistStrength>0;
        if (!screen.enabled) return;
        mist.SetFloat("_MistAmount",amount);
        SetLamps(cfg, eye);
    }

    // Le 12 lampade più vicine non alle spalle; il peso va a zero sulla soglia, così entrano ed escono senza scatti.
    void SetLamps(GlobalConfig cfg, Vector3 eye)
    {
        var all = StreetLamp.All;
        if (keys.Length < all.Count) { keys = new float[all.Count]; candidates = new Light[all.Count]; }
        var forward = cam.transform.forward;
        int n = 0;
        foreach (var s in all)
        {
            var l = s.Source;
            if (!l || !l.enabled) continue;
            var rel = l.transform.position - eye;
            float d = rel.magnitude;
            if (d >= MarchDistance || Vector3.Dot(rel, forward) < -l.range) continue;
            keys[n] = d; candidates[n++] = l;
        }
        System.Array.Sort(keys, candidates, 0, n);
        float cut = n > MaxLamps ? keys[MaxLamps] : float.MaxValue;
        int count = Mathf.Min(n, MaxLamps);
        for (int i = 0; i < count; i++)
        {
            var l = candidates[i];
            float weight = Mathf.Clamp01((MarchDistance - keys[i]) / 20f) * Mathf.Clamp01((cut - keys[i]) / 10f);
            Vector3 p = l.transform.position, f = l.transform.forward;
            bool spot = l.type == LightType.Spot;
            float outer = spot ? Mathf.Cos(l.spotAngle * .5f * Mathf.Deg2Rad) : -3f;
            float inner = spot ? Mathf.Cos(l.innerSpotAngle * .5f * Mathf.Deg2Rad) : -2f;
            lampPos[i] = new Vector4(p.x, p.y, p.z, Mathf.Min(l.range, 14f));
            lampCol[i] = l.color.linear * (l.intensity * weight);
            lampDir[i] = spot ? new Vector4(f.x, f.y, f.z, outer) : new Vector4(0, 1, 0, outer);
            lampCone[i] = new Vector4(inner, 0, 0, 0);
        }
        mist.SetInt("_LampCount", count);
        mist.SetVectorArray("_LampPos", lampPos);
        mist.SetVectorArray("_LampCol", lampCol);
        mist.SetVectorArray("_LampDir", lampDir);
        mist.SetVectorArray("_LampCone", lampCone);
        mist.SetFloat("_LampSigma", cfg.lampScatter);
        mist.SetFloat("_LampG", cfg.lampScatterG);
    }

    void OnDestroy()
    {
        if (screen) Destroy(screen.gameObject);
        if (mist) Destroy(mist);
        if (halo) Destroy(halo);
        if (haloMesh) { Destroy(haloMesh); }
    }
}
