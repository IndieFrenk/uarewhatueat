Shader "Canolo/Bosco"
{
    // Vegetazione istanziata (Understory.cs): atlante ritagliato x colore per vertice, vento (alfa del colore), dissolvenza a retino fra i LOD.
    Properties
    {
        [MainTexture] _BaseMap("Atlante",2D)="white"{}
        _Cutoff("Ritaglio",Range(0,1))=.42
        _Transmission("Transmission",Range(0,1))=.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Fade;          // entra fra x e y, esce fra z e w (metri dalla camera)
            half _Cutoff, _Transmission;
        CBUFFER_END
        float _BoscoVento;

        struct A { float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half3 c:TEXCOORD3; float2 fade:TEXCOORD4; half fog:TEXCOORD5; };

        V Comune(A a)
        {
            V o;
            UNITY_SETUP_INSTANCE_ID(a);
            float3 origine=float3(UNITY_MATRIX_M._m03,UNITY_MATRIX_M._m13,UNITY_MATRIX_M._m23);
            float3 w=TransformObjectToWorld(a.p);
            float f=dot(w.xz,float2(.21,.17)), t=_Time.y;
            float raffica=.7+.3*sin(t*.37+f*.3);
            w.xz+=float2(sin(t*1.3+f)+.35*sin(t*3.1+f*2.7+w.y), .6*cos(t*1.1+f*1.3))*(a.c.a*a.c.a*.11*raffica*_BoscoVento);
            o.world=w;
            o.n=TransformObjectToWorldNormal(a.n);
            o.uv=a.uv;
            // tinta diversa per pianta, dalla posizione
            float h=frac(sin(dot(origine.xz,float2(12.9898,78.233)))*43758.5453);
            o.c=pow(abs(a.c.rgb),2.2)*lerp(.8,1.15,h)*lerp(half3(1,1,1),half3(1.12,1.02,.84),frac(h*7.3));
            float d=distance(origine.xz,_WorldSpaceCameraPos.xz);
            o.fade=saturate((d-_Fade.xz)/max(float2(.01,.01),_Fade.yw-_Fade.xz));
            o.clip=TransformWorldToHClip(w);
            o.fog=ComputeFogFactor(o.clip.z);
            return o;
        }

        void Taglia(V i)
        {
            clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff);
            float h=frac(52.9829189*frac(dot(floor(i.clip.xy),float2(.06711056,.00583715))));
            clip(i.fade.x-h-.0001);
            clip(h-i.fade.y);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Comune
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 Frag(V i):SV_Target
            {
                Taglia(i);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*i.c;
                half3 n=normalize(i.n), view=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half nl=dot(n,sun.direction);
                half forward=pow(saturate(dot(-view,sun.direction)),4);
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip));
                half3 lit=sun.color*sun.shadowAttenuation*ao.directAmbientOcclusion;
                half3 c=albedo*(SampleSH(n)*ao.indirectAmbientOcclusion+
                    lit*(saturate((nl+.25)/1.25)+_Transmission*saturate(-nl)*(.3+.7*forward)));
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Depth
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            V Cast(A a)
            {
                V o=Comune(a);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir=normalize(_LightPosition-o.world);
                #else
                    float3 dir=_LightDirection;
                #endif
                o.clip=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,o.n,dir)));
                return o;
            }
            half4 Depth(V i):SV_Target { Taglia(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Comune
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(V i):SV_Target { Taglia(i); return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Comune
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Frag(V i):SV_Target
            {
                Taglia(i);
                half3 n=normalize(i.n);
                #if _GBUFFER_NORMALS_OCT
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
    }
}
