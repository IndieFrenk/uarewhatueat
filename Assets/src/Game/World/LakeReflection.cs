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
        mirror.CopyFrom(source);
        mirror.depth = source.depth-5;
        mirror.targetTexture = reflection;
        mirror.cullingMask = source.cullingMask & ~(1<<gameObject.layer);
        mirror.useOcclusionCulling = false;
        mirror.allowMSAA = false;
        mirror.farClipPlane = Mathf.Min(source.farClipPlane, 220);
        Vector3 up = Vector3.up;
        Vector3 reflected = new Vector3(eye.x,2*y-eye.y,eye.z);
        // Il vettore up invertito cambia anche la destra della camera. Lo shader inverte la U.
        mirror.transform.SetPositionAndRotation(reflected, Quaternion.LookRotation(
            Vector3.Reflect(source.transform.forward,up),Vector3.Reflect(source.transform.up,up)));
        mirror.ResetWorldToCameraMatrix();
        mirror.aspect = source.aspect;
        mirror.ResetProjectionMatrix();
        var view = mirror.worldToCameraMatrix;
        Vector3 point = view.MultiplyPoint(new Vector3(0,y+.035f,0));
        Vector3 n = view.MultiplyVector(up).normalized;
        mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,point)));
        block.SetTexture("_ReflectionTex",reflection);
        block.SetFloat("_ReflectionWeight",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(60,90,Mathf.Sqrt(bounds.SqrDistance(eye)))));
        surface.SetPropertyBlock(block);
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
