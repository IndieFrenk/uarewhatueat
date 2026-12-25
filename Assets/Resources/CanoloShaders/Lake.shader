Shader "Canolo/Lake"
{
    Properties
    {
        _ReflectionTex("Planar",2D)="black"{}
        _ReflectionWeight("Reflection weight",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
            float _ReflectionWeight;
            struct V {float4 clip:SV_POSITION; float3 world:TEXCOORD0; half fog:TEXCOORD1;};
            V Vert(float3 p:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.clip);
                float t=_Time.y;
                float2 p=i.world.xz;
                float2 drift=sin(p.yx*1.65+p.xy*.51+t*.52);
                float2 waves=float2(sin(dot(p,float2(2.5,4.2))+t+drift.x)+.5*sin(p.x*11-t*1.6+drift.y),
                                    cos(dot(p,float2(4.3,-1.7))+t*.72+drift.y)+.4*sin(p.y*13+t+drift.x));
                float3 n=normalize(float3(waves.x*.036,1,waves.y*.036));
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float depth=max(0,LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams)-i.clip.w);
                float column=depth*saturate(view.y);
                half3 bed=SampleSceneColor(uv);
                Light sun=GetMainLight();
                float2 floorXZ=p-view.xz*depth/max(.15,dot(view,UNITY_MATRIX_V[2].xyz));
                float2 q=floorXZ*6;
                float light=sin(q.x+t*.74+sin(q.y*1.4+t))+sin(q.y-t*.6+cos(q.x*.8));
                float caustic=pow(saturate(1-abs(light)*1.8),3)*saturate(column*8)*exp(-column*2);
                bed*=1+sun.color*saturate(sun.direction.y)*caustic*.85;
                half3 deep=half3(.021,.069,.073)*(.14+sun.color*.6);
                half3 water=lerp(bed,deep,1-exp(-column*3.4));
                float2 reflectedUV=saturate(float2(1-uv.x,uv.y)+waves*float2(.004,.003));
                half3 reflection=SAMPLE_TEXTURE2D(_ReflectionTex,sampler_ReflectionTex,reflectedUV).rgb;
                reflection=lerp(SampleSH(float3(0,1,0)),reflection,_ReflectionWeight);
                float fresnel=.058+.92*pow(1-saturate(dot(view,n)),5);
                float glint=pow(saturate(dot(reflect(-sun.direction,n),view)),220);
                half3 c=lerp(water,reflection,fresnel)+glint*sun.color*.65;
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
    }
}
