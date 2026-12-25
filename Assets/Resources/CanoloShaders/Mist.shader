Shader "Canolo/Mist"
{
    Properties
    {
        _MistAmount("Density",Float)=0
        _LampA("First lamp",Vector)=(0,0,0,0)
        _LampB("Second lamp",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+70" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma editor_sync_compilation
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _MistAmount;
            float4 _LampA, _LampB;
            float4 Vert(float3 p:POSITION):SV_POSITION
            {
                float3 centre=TransformObjectToWorld(float3(0,0,0));
                if (distance(centre,_WorldSpaceCameraPos)>1.1) return float4(2,2,2,1);
                return float4(p.xy*2,0.5,1);
            }
            float hash(float2 p)
            {
                float3 p3=frac(p.xyx*.1031);
                p3+=dot(p3,p3.yzx+33.33);
                return frac((p3.x+p3.y)*p3.z);
            }
            float noise(float2 p)
            {
                float2 f=frac(p), a=floor(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
            }
            float Shaft(float3 p,float4 lamp)
            {
                float3 v=lamp.xyz-p;
                float r2=dot(v.xz,v.xz);
                float cone=saturate(1-r2/(.4+v.y*v.y*.95));
                return lamp.w*cone*cone*saturate(v.y)*saturate(1-v.y*.098)/(1+.17*dot(v,v));
            }
            half4 Frag(float4 clip:SV_POSITION):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(clip);
                float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 delta=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP)-_WorldSpaceCameraPos;
                float dist=length(delta);
                float3 ray=delta/max(.001,dist);
                float stepLen=min(48,dist)/12;
                float jitter=frac(52.982*frac(dot(clip.xy,float2(.06711056,.00583715))));
                Light sun=GetMainLight();
                float phase=.12+.48*pow(saturate(dot(ray,sun.direction)),5);
                float3 tint=unity_FogColor.rgb*.57+float3(.024,.038,.059);
                float3 light=0;
                float keep=1;
                [unroll] for(int j=0;j<12;j++)
                {
                    float d=(j+jitter)*stepLen;
                    float3 p=_WorldSpaceCameraPos+ray*d;
                    float floorY=max(.25,_WorldSpaceCameraPos.y-1.7);
                    float altitude=exp2(-.39*max(0,p.y-floorY));
                    float cloud=noise(p.xz*.107+_Time.y*float2(.024,-.009)+p.y*.081);
                    float amount=saturate(_MistAmount*stepLen*altitude*(.18+cloud*cloud*2)*saturate((d-1)*.38));
                    float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    float lamps=Shaft(p,_LampA)+Shaft(p,_LampB);
                    light+=keep*amount*(tint+phase*sun.color*shadow+float3(4.2,2.52,1.13)*lamps);
                    keep*=1-amount;
                }
                // Il banco alto si proietta solo sul cielo, dietro le sagome.
                if(raw==UNITY_RAW_FAR_CLIP_VALUE && ray.y>0)
                {
                    float2 q=ray.xz/(ray.y+.09)*1.45+_Time.y*float2(.008,-.003);
                    float cover=noise(q)*.55+noise(q*2.7+.3)*.29+noise(q*7.9)*.16;
                    float mask=smoothstep(.22,.74,cover)*smoothstep(0,.15,ray.y);
                    float rim=pow(saturate(dot(ray,sun.direction)),12);
                    float3 skyTint=unity_FogColor.rgb*(.28+.34*(1-cover))+sun.color*(.02+.14*rim);
                    light+=keep*mask*skyTint;
                    keep*=1-mask;
                }
                return half4(light,1-keep);
            }
            ENDHLSL
        }
    }
}
