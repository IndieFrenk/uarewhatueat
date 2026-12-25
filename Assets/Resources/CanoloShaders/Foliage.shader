Shader "Canolo/Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo",2D)="white"{}
        [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
        _Transmission("Transmission",Range(0,1))=.34
        _Rim("Fresnel",Range(0,1))=.075
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Transmission, _Rim;
            CBUFFER_END
            struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half fog:TEXCOORD3; };
            V Vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.uv=TRANSFORM_TEX(uv,_BaseMap);
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                half3 n=normalize(i.n), view=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half nl=dot(n,sun.direction);
                half rim=pow(1-saturate(dot(n,view)),3);
                // Diffusione approssimata su un foglio sottile, più visibile in controluce.
                half forward=pow(saturate(dot(-view,sun.direction)),4);
                half transmission=_Transmission*saturate(-nl)*(.28+.72*forward);
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip));
                half3 lit=sun.color*sun.shadowAttenuation*ao.directAmbientOcclusion;
                half3 c=albedo*(SampleSH(n)*ao.indirectAmbientOcclusion+
                    lit*(saturate((nl+.14)/1.14)+transmission*half3(.94,1.15,.62)));
                c+=lit*rim*_Rim*(.15+.85*forward)*sqrt(albedo);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 Cast(float3 p:POSITION,float3 n:NORMAL):SV_POSITION
            {
                float3 w=TransformObjectToWorld(p);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir=normalize(_LightPosition-w);
                #else
                    float3 dir=_LightDirection;
                #endif
                float3 biased=ApplyShadowBias(w,TransformObjectToWorldNormal(n),dir);
                return ApplyShadowClamping(TransformWorldToHClip(biased));
            }
            half4 Depth():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment Depth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 DepthVert(float3 p:POSITION):SV_POSITION {return TransformObjectToHClip(p);}
            half4 Depth():SV_Target {return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex NormalVert
            #pragma fragment NormalFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 clip:SV_POSITION; half3 n:TEXCOORD0; };
            V NormalVert(float3 p:POSITION,float3 n:NORMAL)
            {
                V o;
                o.clip=TransformObjectToHClip(p);
                o.n=TransformObjectToWorldNormal(n);
                return o;
            }
            half4 NormalFrag(V i):SV_Target
            {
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
