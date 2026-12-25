using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Strato basso in aggiunta alla foschia atmosferica. La profondità interrompe il raggio sui muri.
[DefaultExecutionOrder(110)]
public sealed class ValleyMist : MonoBehaviour
{
    Material mist;
    MeshRenderer screen;
    Camera cam;
    Light[] lamps;
    readonly Vector4[] closest = new Vector4[2];

    void Start()
    {
        cam = Camera.main;
        var shader = Resources.Load<Shader>("CanoloShaders/Mist");
        if (!cam || !shader || !shader.isSupported) { enabled = false; return; }
        cam.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
        var poles = FindObjectsByType<StreetLamp>(FindObjectsSortMode.None);
        lamps = new Light[poles.Length];
        for (int i=0;i<poles.Length;i++) lamps[i] = poles[i].GetComponent<Light>();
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
    }

    void LateUpdate()
    {
        if (!cam || !screen) return;
        var eye = cam.transform.position;
        // Stanze fuori mappa e bottega chiusa. Il volume si dissolve avvicinandosi alla porta.
        float outside = Mathf.InverseLerp(1f,-.5f,eye.z);
        if (eye.x<0 || eye.x>6 || eye.z>12) outside=1;
        float amount = GlobalConfig.Instance.mistStrength*outside*Mathf.Min(.027f,RenderSettings.fogDensity*.62f);
        screen.enabled = Mathf.Abs(eye.x)<600 && Mathf.Abs(eye.z)<600 && eye.y<14 && amount>0;
        if (!screen.enabled) return;
        float first=float.MaxValue, second=float.MaxValue;
        closest[0]=closest[1]=Vector4.zero;
        foreach (var l in lamps)
        {
            if (!l || !l.enabled) continue;
            var p=l.transform.position;
            float d=(eye-p).sqrMagnitude;
            if (d>=second) continue;
            var entry=new Vector4(p.x,p.y,p.z,l.intensity/28);
            if (d<first)
            {
                second=first; closest[1]=closest[0];
                first=d; closest[0]=entry;
            }
            else { second=d; closest[1]=entry; }
        }
        mist.SetFloat("_MistAmount",amount);
        mist.SetVector("_LampA",closest[0]);
        mist.SetVector("_LampB",closest[1]);
    }

    void OnDestroy()
    {
        if (screen) Destroy(screen.gameObject);
        if (mist) Destroy(mist);
    }
}
