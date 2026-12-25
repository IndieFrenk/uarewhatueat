using System.Collections.Generic;
using UnityEngine;

// La cottura genera una coppia di mappe lineari per texture, condivisa da tutte le tinte.
static class SurfaceDetail
{
    const int N = 128;

    internal static void Apply(Transform root)
    {
        var variants = new Dictionary<Material, Material>();
        var maps = new Dictionary<Texture, (Texture2D normal, Texture2D mask)>();
        var leaves = Resources.Load<Shader>("CanoloShaders/Foliage");
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                var src = slots[i];
                if (!src || src.shader.name != "Universal Render Pipeline/Lit" || !src.mainTexture) continue;
                if (!variants.TryGetValue(src, out var mat))
                {
                    var tex = src.mainTexture;
                    var kind = tex.name;
                    mat = src;
                    if ((kind == "aghi" || kind == "erba") && leaves)
                    {
                        mat = new Material(leaves) { name = src.name, mainTexture = tex, color = src.color };
                        mat.mainTextureScale = src.mainTextureScale;
                        mat.mainTextureOffset = src.mainTextureOffset;
                    }
                    else if (!src.IsKeywordEnabled("_EMISSION") && Profile(kind, out float rough, out float strength))
                    {
                        mat = new Material(src) { name = src.name };
                        if (!maps.TryGetValue(tex, out var pair))
                            maps[tex] = pair = Bake(tex, rough, strength, kind);
                        if (!mat.GetTexture("_BumpMap"))
                        {
                            mat.SetTexture("_BumpMap", pair.normal);
                            mat.SetFloat("_BumpScale", 1);
                        }
                        mat.EnableKeyword("_NORMALMAP");
                        mat.SetTexture("_MetallicGlossMap", pair.mask);
                        mat.SetTexture("_OcclusionMap", pair.mask);
                        mat.SetFloat("_OcclusionStrength", .62f);
                        mat.SetFloat("_Smoothness", 1);
                        mat.SetFloat("_SmoothnessTextureChannel", 0);
                        mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.EnableKeyword("_OCCLUSIONMAP");
                        mat.SetFloat("_SpecularHighlights", 1);
                        mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    }
                    variants[src] = mat;
                }
                if (mat != src) { slots[i] = mat; changed = true; }
            }
            if (changed) renderer.sharedMaterials = slots;
        }
    }

    static bool Profile(string kind, out float rough, out float strength)
    {
        (rough, strength) = kind switch
        {
            "intonaco" or "intonaco_edif" or "intonaco_calce" or "muffa" => (.83f, .52f),
            "cemento" or "selciato" or "mattone" or "pietra" or "pietra_conci" or "selciato_cubetti" => (.78f, .85f),
            "pietra_liscia" => (.6f, .3f),
            "legno" or "legno_castagno" or "legno_chiaro" or "legno_trave" => (.68f, .55f),
            "legno_verniciato" => (.55f, .35f),
            "corteccia" or "terra" or "Soil 01_BaseColor" => (.92f, .97f),
            "tegole" => (.72f, .61f),
            "metallo" or "metallo_grana" => (.52f, .24f),
            "piastrelle" => (.43f, .32f),
            "Asphalt 01_BaseColor" => (.76f, .58f),
            _ => (0f,0f)
        };
        return strength > 0;
    }

    // Rumore periodico a più scale. Continua anche sulle cuciture del tiling.
    static float Noise(int x, int y, int period)
    {
        float u = x * period / (float)N, v = y * period / (float)N;
        int i = (int)u, j = (int)v;
        float H(int a, int b)
        {
            uint k = unchecked((uint)((a%period)*7919 + (b%period)*5021 + period));
            k = unchecked((k ^ (k>>13)) * 2246822519u);
            return ((k ^ (k>>16)) & 65535) / 65535f;
        }
        float t = Mathf.SmoothStep(0,1,u-i);
        return Mathf.Lerp(Mathf.Lerp(H(i,j),H(i+1,j),t), Mathf.Lerp(H(i,j+1),H(i+1,j+1),t), Mathf.SmoothStep(0,1,v-j));
    }

    static (Texture2D,Texture2D) Bake(Texture source, float rough, float strength, string kind)
    {
        // Gli OBJ importati non richiedono texture Read/Write in memoria.
        var tmp = RenderTexture.GetTemporary(N,N,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var old = RenderTexture.active;
        var normal = new Texture2D(N,N,TextureFormat.RGBA32,true,true) { name = kind+"_normal" };
        try
        {
            Graphics.Blit(source,tmp);
            RenderTexture.active = tmp;
            normal.ReadPixels(new Rect(0,0,N,N),0,0,false);
        }
        finally { RenderTexture.active = old; RenderTexture.ReleaseTemporary(tmp); }
        var pixels = normal.GetPixels();
        var mask = new Texture2D(N,N,TextureFormat.RGBA32,true,true) { name = kind+"_metal_AO_smooth" };
        var h = new float[N*N];
        for (int y=0;y<N;y++)
            for (int x=0;x<N;x++)
            {
                int i=y*N+x;
                float coarse = Noise(x,y,6);
                float fine = Noise(x,y,64);
                float grain = kind=="legno" ? Noise(4*x,y,8) : Noise(x,y,32);
                h[i] = Mathf.Sqrt(pixels[i].grayscale)*.6f + .19f*grain + .12f*fine + .09f*coarse;
                pixels[i] = new Color(kind=="metallo" ? .42f : 0,1,0,
                    1-Mathf.Clamp(rough + .24f*(coarse-.5f) + .11f*(fine-.5f),.2f,.99f));
            }
        var normals = new Color[N*N];
        float Height(int x,int y) => h[((y+N)%N)*N+(x+N)%N];
        for (int y=0;y<N;y++)
            for (int x=0;x<N;x++)
            {
                int i=y*N+x;
                float dx = Height(x-1,y)-Height(x+1,y), dy = Height(x,y-1)-Height(x,y+1);
                var n = new Vector3(dx*strength,dy*strength,1).normalized;
                normals[i] = new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
                float neighbours = .25f*(Height(x-3,y)+Height(x+3,y)+Height(x,y-3)+Height(x,y+3));
                pixels[i].g = Mathf.Clamp(1-2.2f*(neighbours-h[i]),.48f,1);
            }
        normal.SetPixels(normals); normal.Apply();
        mask.SetPixels(pixels); mask.Apply();
        return (normal,mask);
    }
}
