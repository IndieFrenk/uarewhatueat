using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Specchio vero (riflesso planare) su un quad: lo specchio di casa è l'unico modo di vedere la propria fronte.
/// Con E la visuale si porta davanti, si guarda e si esce muovendosi o con E. Per un altro specchio: Mirror.Monta(quad).
/// </summary>
public class Mirror : Interactable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        var go = GameObject.Find("Specchio"); // costruito da WorldBuilder
        if (go != null) Monta(go);
    };

    /// <summary>Trasforma un quad (faccia verso -Z locale) in uno specchio.</summary>
    public static void Monta(GameObject quad)
    {
        if (quad.GetComponent<Collider>() == null) quad.AddComponent<BoxCollider>();
        quad.AddComponent<Mirror>();
    }

    public override string Prompt => "Guardati allo specchio";
    public override bool CanInteract => !dentro && Time.frameCount != uscita && GameState.Current?.Protagonist != null;
    public override Gesto Gesto => Gesto.Specchio;

    MeshRenderer surface;
    Material vetro;
    MaterialPropertyBlock block;
    Camera riflessa;
    RenderTexture riflesso;
    readonly Plane[] planes = new Plane[6];
    bool nebbia;

    bool dentro;
    Transform player;
    Camera occhio;
    Vector3 da, a;
    Quaternion girato, verso;
    float tempo, inclinato, campo, prossimo;
    int mossa, frame, uscita;

    Vector3 Normale => -transform.forward;

    void Awake()
    {
        surface = GetComponent<MeshRenderer>();
        vetro = new Material(Resources.Load<Shader>("CanoloShaders/Specchio"));
        vetro.SetVector("_Misure", new Vector4(transform.lossyScale.x, transform.lossyScale.y));
        surface.sharedMaterial = vetro;
        surface.shadowCastingMode = ShadowCastingMode.Off;
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Prima;
        RenderPipelineManager.endCameraRendering += Dopo;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Prima;
        RenderPipelineManager.endCameraRendering -= Dopo;
        if (dentro) Esci();
        if (riflessa) Destroy(riflessa.gameObject);
        if (riflesso) { riflesso.Release(); Destroy(riflesso); }
        if (surface) surface.SetPropertyBlock(null);
    }

    void OnDestroy() { if (vetro) Destroy(vetro); }

    // nello specchio di casa la nebbia del paese non c'entra
    void Prima(ScriptableRenderContext _, Camera c)
    {
        if (c != riflessa) return;
        nebbia = RenderSettings.fog;
        RenderSettings.fog = false;
    }

    void Dopo(ScriptableRenderContext _, Camera c)
    {
        if (c == riflessa) RenderSettings.fog = nebbia;
    }

    void LateUpdate()
    {
        var source = Camera.main;
        var cfg = GlobalConfig.Instance;
        var bounds = surface.bounds;
        bool vedi = source && bounds.SqrDistance(source.transform.position) < cfg.specchioDistanza * cfg.specchioDistanza
            && Vector3.Dot(source.transform.position - bounds.center, Normale) > 0;
        if (vedi)
        {
            GeometryUtility.CalculateFrustumPlanes(source, planes);
            vedi = GeometryUtility.TestPlanesAABB(planes, bounds);
        }
        if (!vedi)
        {
            if (riflessa) riflessa.enabled = false;
            block.SetFloat("_ReflectionWeight", 0);
            surface.SetPropertyBlock(block);
            return;
        }

        int h = Mathf.Min(cfg.specchioRisoluzione, Screen.height), w = Mathf.RoundToInt(h * source.aspect);
        if (!riflesso || riflesso.width != w || riflesso.height != h)
        {
            if (riflesso) { riflesso.Release(); Destroy(riflesso); }
            riflesso = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "Riflesso dello specchio" };
        }
        if (!riflessa)
        {
            riflessa = new GameObject("Camera dello specchio", typeof(Camera)).GetComponent<Camera>();
            riflessa.transform.SetParent(transform, false);
            var data = riflessa.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.requiresColorTexture = false;
            data.requiresDepthTexture = false; // le ombre restano: senza, il sole entrerebbe in casa
        }
        LakeReflection.Specchia(riflessa, source, bounds.center, Normale, .01f, 30, riflesso);
        // il corpo sì; braccia in prima persona, nuvolette (UI) e il vetro stesso no
        riflessa.cullingMask = (source.cullingMask | 1 << Braccia.LayerCorpo)
            & ~(1 << Braccia.LayerPrimaPersona | 1 << 5);
        riflessa.enabled = true;
        block.SetTexture("_ReflectionTex", riflesso);
        block.SetFloat("_ReflectionWeight", 1);
        surface.SetPropertyBlock(block);
    }

    // ---------------- guardarsi ----------------

    public override void Interact()
    {
        Suono.Fai("casa/specchio");
        player = WorldAnchors.Player;
        occhio = Camera.main;
        if (!player || !occhio) return;
        dentro = true;
        frame = Time.frameCount;
        tempo = 0; mossa = 0; prossimo = 1f;
        da = player.position;
        a = transform.position + Normale * GlobalConfig.Instance.specchioPosa;
        a.y = da.y;
        girato = player.rotation;
        verso = Quaternion.LookRotation(-Vector3.ProjectOnPlane(Normale, Vector3.up));
        inclinato = Mathf.DeltaAngle(0, occhio.transform.localEulerAngles.x);
        campo = occhio.fieldOfView;
        FPSController.InputBlocked = true;
        PlayerInteraction.Looking = null;
        player.GetComponent<CharacterController>().enabled = false;

        float m = GameState.Current.Protagonist.Mark;
        UIKit.Toast(
            (m >= 0.7f ? "Sulla fronte un segno scuro, netto." :
             m >= 0.5f ? "Il segno c'è. Più chiaro di prima." :
             m >= MarkRules.VisibleThreshold ? "Un'ombra sulla fronte. Forse è un segno." :
             "La fronte è pulita.") + $"\n[{Tasti.Nome(Azione.Usa)}] per tornare", 4f);
    }

    void Update()
    {
        if (!dentro) return;
        if (UIKit.MenuOpen || Time.frameCount != frame &&
            (Tasti.Giu(Azione.Usa) || Tasti.SiMuove))
        {
            Esci();
            return;
        }
        tempo += Time.deltaTime;
        float k = Mathf.SmoothStep(0, 1, tempo / .7f);
        player.SetPositionAndRotation(Vector3.Lerp(da, a, k), Quaternion.Slerp(girato, verso, k));
        occhio.transform.localRotation = Quaternion.Euler(Mathf.Lerp(inclinato, 0, k), 0, 0);
        occhio.fieldOfView = Mathf.Lerp(campo, GlobalConfig.Instance.specchioCampo, k);
        if (tempo < .7f) return;

        Braccia.Nascoste = true;
        if (tempo < prossimo) return;
        // prima ci si guarda, poi fronte, viso, grembiule
        Braccia.Fai((mossa++ % 3) switch { 0 => Gesto.Fronte, 1 => Gesto.Viso, _ => Gesto.Grembiule });
        Suono.Fai("casa/specchio_fronte");
        prossimo = tempo + Random.Range(8f, 14f); // rari: nel mezzo si respira e si sbattono le ciglia
    }

    void Esci()
    {
        dentro = false;
        Braccia.Nascoste = false;
        uscita = Time.frameCount; // la stessa E non deve far rientrare
        if (occhio) occhio.fieldOfView = campo;
        if (!player) return;
        player.GetComponent<CharacterController>().enabled = true;
        player.GetComponent<FPSController>()?.ResetView();
        if (!UIKit.MenuOpen) FPSController.InputBlocked = false;
    }
}
