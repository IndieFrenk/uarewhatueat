using UnityEngine;
using UnityEngine.Rendering.Universal;

// Una camera URP secondaria, solo per il lago visibile da vicino.
[RequireComponent(typeof(MeshRenderer))]
public sealed class LakeReflection : MonoBehaviour
{
    Camera source, mirror;
    RenderTexture reflection;
    MeshRenderer surface;
    MaterialPropertyBlock block;
    readonly Plane[] planes = new Plane[6];

    void Start()
    {
        source = Camera.main;
        surface = GetComponent<MeshRenderer>();
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (!source) source = Camera.main;
        if (!source) { Release(); return; }
        var bounds = surface.bounds;
        float y = bounds.center.y;
        Vector3 eye = source.transform.position;
        GeometryUtility.CalculateFrustumPlanes(source,planes);
        if (!source.isActiveAndEnabled || !surface.enabled || eye.y < y+.03f ||
            bounds.SqrDistance(eye) > 90*90 || !GeometryUtility.TestPlanesAABB(planes,bounds))
        {
            Release();
            return;
        }

        if (!mirror)
        {
            mirror = new GameObject("Riflesso del laghetto",typeof(Camera)).GetComponent<Camera>();
            mirror.transform.SetParent(transform,false);
            var data = mirror.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorTexture = false;
            data.requiresDepthTexture = false;
            reflection = new RenderTexture(512, 288, 24, RenderTextureFormat.DefaultHDR) {name="Riflesso del laghetto"};
            reflection.Create();
        }
        Specchia(mirror, source, new Vector3(0,y,0), Vector3.up, .035f, Mathf.Min(source.farClipPlane, 220), reflection);
        mirror.cullingMask = source.cullingMask & ~(1<<gameObject.layer | 1<<Braccia.LayerPrimaPersona);
        block.SetTexture("_ReflectionTex",reflection);
        block.SetFloat("_ReflectionWeight",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(60,90,Mathf.Sqrt(bounds.SqrDistance(eye)))));
        surface.SetPropertyBlock(block);
    }

    // Parte comune con lo specchio di casa: camera riflessa rispetto a un piano, con clip obliquo.
    // Il vettore up riflesso cambia anche la destra della camera: lo shader inverte la U.
    internal static void Specchia(Camera mirror, Camera source, Vector3 point, Vector3 normal, float clip, float far, RenderTexture target)
    {
        mirror.CopyFrom(source);
        mirror.depth = source.depth-5;
        mirror.targetTexture = target;
        mirror.useOcclusionCulling = false;
        mirror.allowMSAA = false;
        mirror.farClipPlane = far; // prima della proiezione, che poi è quella usata per scartare
        Vector3 eye = source.transform.position;
        Vector3 reflected = eye - 2*Vector3.Dot(eye-point,normal)*normal;
        mirror.transform.SetPositionAndRotation(reflected, Quaternion.LookRotation(
            Vector3.Reflect(source.transform.forward,normal),Vector3.Reflect(source.transform.up,normal)));
        mirror.ResetWorldToCameraMatrix();
        mirror.aspect = source.aspect;
        mirror.ResetProjectionMatrix();
        var view = mirror.worldToCameraMatrix;
        Vector3 p = view.MultiplyPoint(point + normal*clip);
        Vector3 n = view.MultiplyVector(normal).normalized;
        mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,p)));
    }

    void OnDisable() => Release();

    void Release()
    {
        if (!mirror) return;
        mirror.enabled = false;
        mirror.targetTexture = null;
        Destroy(mirror.gameObject);
        mirror = null;
        reflection.Release();
        Destroy(reflection);
        if (surface) surface.SetPropertyBlock(null);
    }
}
