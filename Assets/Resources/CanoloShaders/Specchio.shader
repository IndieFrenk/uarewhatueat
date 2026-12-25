// Specchio di casa: riflesso planare (camera in Mirror.cs) con il bordo ossidato.
Shader "Canolo/Specchio"
{
    Properties
    {
        _ReflectionTex("Riflesso",2D)="black"{}
        _ReflectionWeight("Peso del riflesso",Float)=0
        _Misure("Misure in metri",Vector)=(.8,1.2,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
            float _ReflectionWeight;
            float4 _Misure;
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }
            float Grana(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                #define H(o) frac(sin(dot(i + o, float2(127.1, 311.7))) * 43758.5453)
                return lerp(lerp(H(float2(0,0)), H(float2(1,0)), f.x), lerp(H(float2(0,1)), H(float2(1,1)), f.x), f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.clip);
                // la camera riflessa è una camera normale: l'immagine va rovesciata in orizzontale
                half3 c = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, float2(1 - uv.x, uv.y)).rgb * half3(.92, .95, .93);
                c = lerp(half3(.07, .085, .095), c, _ReflectionWeight);
                float2 m = i.uv * _Misure.xy;
                float2 d = min(m, _Misure.xy - m);
                float n = Grana(m * 38) * .65 + Grana(m * 130) * .35;
                float ossido = saturate(1 - (min(d.x, d.y) - (n - .45) * .09) / .06);
                float macchie = smoothstep(.72, .86, n) * saturate(1 - min(d.x, d.y) / .16);
                c = lerp(c, half3(.035, .03, .02), saturate(ossido * .85 + macchie * .5));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
