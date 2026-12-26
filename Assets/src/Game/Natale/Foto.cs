using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Fotografie anni 90: la figura ripresa su una texture e sbiadita.</summary>
public static class Foto
{
    /// <summary>Anna non è un paesano: serve solo per la sua fotografia.</summary>
    public static readonly Villager Anna = new Villager { Id = "anna", Name = "Anna", Mark = 1 };

    static IEnumerator Scatta(Villager v, Renderer quad)
    {
        var studio = new Vector3(-2000, -500, -2000 - 20 * Random.Range(0, 100)); // più scatti insieme non si sovrappongono
        var root = new GameObject("Studio").transform;
        var figura = Regia.Figura(root, v, studio, 0);
        yield return null;
        var cam = new GameObject("Obiettivo").AddComponent<Camera>();
        cam.transform.SetParent(root);
        Vector3 testa = figura.Testa.position + Vector3.up * .08f;
        cam.transform.position = testa + new Vector3(.88f, .08f, .95f); // di tre quarti: si vedono i capelli raccolti
        cam.transform.LookAt(testa + Vector3.up * .03f);
        cam.fieldOfView = 30; cam.nearClipPlane = .1f; cam.farClipPlane = 4;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.45f, .55f, .6f);
        cam.enabled = false;
        var luce = new GameObject("Flash").AddComponent<Light>();
        luce.transform.SetParent(root);
        luce.transform.position = testa + new Vector3(.5f, .4f, .8f);
        luce.range = 4; luce.intensity = 1.6f;
        var rt = RenderTexture.GetTemporary(192, 256, 24);
        var richiesta = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, richiesta)) RenderPipeline.SubmitRenderRequest(cam, richiesta);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        var prima = RenderTexture.active;
        RenderTexture.active = rt;
        var foto = new Texture2D(192, 256);
        foto.ReadPixels(new Rect(0, 0, 192, 256), 0, 0);
        RenderTexture.active = prima;
        RenderTexture.ReleaseTemporary(rt);
        var px = foto.GetPixels32();
        var fondo = px[243 * 192 + 12];                  // l'angolo in alto: solo sfondo
        var muro = new Color32(0xd9, 0xc9, 0xa3, 255);   // l'intonaco di casa (interni_v5.py)
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % 192, y = i / 192;
            bool dietro = Mathf.Abs(px[i].r - fondo.r) + Mathf.Abs(px[i].g - fondo.g) + Mathf.Abs(px[i].b - fondo.b) < 12;
            float g = (px[i].r * .3f + px[i].g * .59f + px[i].b * .11f) / 255f;
            var c = Color.Lerp(px[i], new Color(g * 1.08f, g * .98f, g * .82f), .45f);
            c = Color.Lerp(c, new Color(.82f, .76f, .64f), .18f); // sbiadita
            if (x < 10 || x > 181 || y < 30 || y > 245) c = new Color(.93f, .9f, .82f); // bordo bianco
            else if (dietro) c = muro;
            c.a = 1; px[i] = c;
        }
        foto.SetPixels32(px); foto.Apply();
        Object.Destroy(root.gameObject);
        if (!quad) yield break;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(shader ? shader : quad.sharedMaterial.shader);
        m.mainTexture = foto;
        quad.sharedMaterial = m;
    }

    /// <summary>Un quad (faccia verso -Z locale) con la foto in arrivo.</summary>
    public static void Quadro(Transform padre, Villager v, Vector3 pos, float yaw, float largo = .15f)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(q.GetComponent<Collider>());
        q.name = "Foto " + v.Id;
        q.transform.SetParent(padre);
        q.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        q.transform.localScale = new Vector3(largo, largo * 4 / 3, 1);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = WorldBuilder.Mat(new Color(.8f, .75f, .65f));
        Regia.Avvia(Scatta(v, r));
    }

    /// <summary>Una foto in cornice, appoggiata con la base in pos e rivolta a nord (yaw 180) o dove dice yaw.</summary>
    public static void Cornice(Transform padre, string modello, Villager v, Vector3 pos, float yaw = 180)
    {
        var verso = Quaternion.Euler(0, yaw, 0) * Vector3.back;
        NataleModelli.Metti(modello, padre, pos, new Vector3(.19f, .25f, .02f), new Color(.3f, .2f, .1f), yaw + 180); // il modello guarda verso +Z, il piedino resta dietro
        Quadro(padre, v, pos + Vector3.up * .125f + verso * .02f, yaw);
    }
}
