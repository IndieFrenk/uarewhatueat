Shader "Canolo/Mist"
{
    Properties
    {
        _MistAmount("Density",Float)=0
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
            #define MAX_LAMPS 12
            #define LAMP_STEPS 10
            int _LampCount;
            float4 _LampPos[MAX_LAMPS]; // xyz, portata
            float4 _LampCol[MAX_LAMPS]; // colore lineare * intensità * dissolvenza
            float4 _LampDir[MAX_LAMPS]; // verso, coseno esterno del cono
            float4 _LampCone[MAX_LAMPS]; // x = coseno interno
            float _LampSigma, _LampG;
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
            // Luce diffusa dai lampioni verso l'occhio: integrale lungo il tratto di raggio dentro la sfera di portata,
            // con campioni equiangolari (si addensano vicino alla lampada, quindi ne bastano pochi).
            float3 LampScattering(float3 eye, float3 ray, float dist, float jitter)
            {
                float3 sum=0;
                for(int i=0;i<_LampCount;i++)
                {
                    float3 L=_LampPos[i].xyz;
                    float range=_LampPos[i].w;
                    float3 rel=L-eye;
                    float tc=dot(rel,ray);
                    float d2=max(0,dot(rel,rel)-tc*tc);
                    if(d2>=range*range) continue;
                    float h=sqrt(range*range-d2);
                    float t0=max(0,tc-h), t1=min(dist,tc+h);
                    // i coni puntano in basso: sopra la testa del lampione non c'è luce
                    if(_LampDir[i].y<-.9 && abs(ray.y)>1e-4)
                    {
                        float plane=(L.y-eye.y)/ray.y;
                        if(ray.y>0) t1=min(t1,plane); else t0=max(t0,plane);
                    }
                    else if(_LampDir[i].y<-.9 && eye.y>L.y) continue;
                    if(t1<=t0) continue;
                    float D=sqrt(d2+.09);
                    float a=atan((t0-tc)/D), b=atan((t1-tc)/D);
                    float acc=0;
                    [unroll] for(int s=0;s<LAMP_STEPS;s++)
                    {
                        float offset=D*tan(lerp(a,b,(s+jitter)/LAMP_STEPS));
                        float t=tc+offset;
                        float3 p=eye+ray*t;
                        // l'aria dentro la bottega non è nebbiosa
                        if(p.x>0 && p.x<6 && p.z>0 && p.z<12 && p.y<4) continue;
                        float3 v=p-L;
                        float r=length(v);
                        float3 dir=v/max(r,.001);
                        float cone=smoothstep(_LampDir[i].w,_LampCone[i].x,dot(dir,_LampDir[i].xyz));
                        float window=saturate(1-pow(r/range,4));
                        float g=_LampG;
                        float hg=(1-g*g)/pow(abs(1+g*g+2*g*dot(dir,ray)),1.5);
                        float smoke=.55+.9*noise(p.xz*.45+p.y*.3+_Time.y*float2(.09,-.05));
                        // 1/r2 diviso per la densità di probabilità del campione, assorbimento su tutto il percorso
                        acc+=(D*D+offset*offset)/max(r*r,.09)*cone*window*window*hg*smoke*saturate(t*.16)*exp(-_LampSigma*2*(t+r));
                    }
                    sum+=_LampCol[i].rgb*acc*(b-a)/(D*LAMP_STEPS);
                }
                return sum*_LampSigma;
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
                // solo il colore della foschia: un fondo costante faceva un velo acceso anche a notte fonda
                float3 tint=unity_FogColor.rgb*.75;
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
                    light+=keep*amount*(tint+phase*sun.color*shadow);
                    keep*=1-amount;
                }
                // Lo skybox non riceve la nebbia: all'orizzonte va fuso col colore in cui sfumano case e alberi lontani.
                // Anche il terreno al limite di visuale: li' e' gia' tutto foschia, e il bordo tagliato lasciava una riga chiara.
                bool sky=raw==UNITY_RAW_FAR_CLIP_VALUE || dist>_ProjectionParams.z*.9;
                if(sky)
                {
                    float haze=1-smoothstep(0,.24,ray.y);
                    light+=keep*haze*unity_FogColor.rgb;
                    keep*=1-haze;
                }
                // Il banco alto si proietta solo sul cielo, dietro le sagome.
                if(sky && ray.y>0)
                {
                    float2 q=ray.xz/(ray.y+.09)*1.45+_Time.y*float2(.008,-.003);
                    float cover=noise(q)*.55+noise(q*2.7+.3)*.29+noise(q*7.9)*.16;
                    float mask=smoothstep(.22,.74,cover)*smoothstep(0,.15,ray.y);
                    float rim=pow(saturate(dot(ray,sun.direction)),12);
                    float3 skyTint=unity_FogColor.rgb*(.28+.34*(1-cover))+sun.color*(.02+.14*rim);
                    light+=keep*mask*skyTint;
                    keep*=1-mask;
                }
                light+=LampScattering(_WorldSpaceCameraPos,ray,dist,jitter);
                return half4(light,1-keep);
            }
            ENDHLSL
        }
    }
}
