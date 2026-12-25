// Testo 3D nascosto da ciò che gli sta davanti (GUI/Text Shader disegna sempre sopra tutto).
Shader "Canolo/Testo"
{
    Properties { _MainTex("Font", 2D) = "white" {} _Color("Colore", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; half4 _Color; CBUFFER_END
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; float fog:TEXCOORD1; };
            V vert(A i) { V o; o.p=TransformObjectToHClip(i.p.xyz); o.uv=i.uv; o.c=i.c*_Color; o.fog=ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i):SV_Target { half4 c=i.c; c.a*=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a; c.rgb=MixFog(c.rgb,i.fog); return c; }
            ENDHLSL
        }
    }
}
