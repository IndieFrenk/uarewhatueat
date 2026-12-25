Shader "Canolo/LampHalo"
{
    SubShader
    {
        // dopo la nebbia radente (Transparent+70), che altrimenti lo attenuerebbe due volte
        Tags { "Queue"="Transparent+80" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float3 p:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Out { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 color:TEXCOORD1; };
            Out Vert(In v)
            {
                Out o;
                float3 centre=TransformWorldToView(TransformObjectToWorld(v.p));
                float dist=length(centre);
                // un po' verso la camera, così la testa del lampione non lo taglia; da lontano tiene una misura minima
                float3 pos=centre*(max(.1,dist-.7)/max(dist,.001));
                float radius=max(.8,dist*.014)*(max(.1,dist-.7)/max(dist,.001));
                pos.xy+=v.uv*radius;
                o.clip=TransformWViewToHClip(pos);
                o.uv=v.uv;
                // la foschia lo smorza meno della geometria; spento addosso alla camera
                float fog=unity_FogParams.x*dist*.4;
                o.color=v.color.rgb*exp(-fog*fog)*saturate((dist-1)*.3);
                return o;
            }
            half4 Frag(Out i):SV_Target
            {
                float r2=dot(i.uv,i.uv);
                float glow=max(0,exp(-5*r2)-exp(-5))*.6+max(0,exp(-40*r2)-exp(-40));
                return half4(i.color*glow,0);
            }
            ENDHLSL
        }
    }
}
