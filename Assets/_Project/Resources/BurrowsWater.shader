Shader "Protein Underground/Burrows Water"
{
    SubShader
    {
        // Before the rain and other glass. It writes depth so the wet sheen on the pond bed stays below the surface.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _Look;        // daylight, rain, wind
            float4 _Ripples[16]; // x, z, start time, strength

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1; // x: 0 in the middle, 1 at the waterline
                float fog : TEXCOORD2;
            };

            float hash(float2 p)
            {
                float3 v = frac(p.xyx*float3(.1031,.1030,.0973));
                v += dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }

            float noise(float2 p)
            {
                float2 i=floor(p), f=smoothstep(0,1,frac(p));
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }

            float swell(float2 p)
            {
                float t = _Time.y*(.5+.6*_Look.z);
                return noise(p*1.7+float2(t,t*.6))*.6 + noise(p*4.1-float2(t*.8,t*1.3))*.28 + noise(p*9+t*1.9)*.12;
            }

            Varyings vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = uv;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float day = _Look.x;
                float e = .05, here = swell(p);
                float2 slope = float2(swell(p+float2(e,0))-here, swell(p+float2(0,e))-here)/e*(.07+.09*_Look.z);
                float crest = 0;
                for (int k=0;k<16;k++)
                {
                    float4 hit = _Ripples[k];
                    float age = _Time.y-hit.z;
                    if (age < 0 || age > 2.6) continue;
                    float2 away = p-hit.xy;
                    float d = length(away)+.0001;
                    float front = d-age*1.05;
                    float ring = sin(front*17)*exp(-abs(front)*6.5)*exp(-age*1.7)*hit.w;
                    slope += away/d*ring*.5;
                    // White water right where the foot went in.
                    crest += hit.w*saturate(1-d/(.16+.5*age))*exp(-age*4.5)*step(.45,noise(p*13+hit.z));
                    crest += .35*max(0,ring);
                }
                // Rain drops: one small ring per cell at a time.
                float2 cell = p*2.6;
                float cycle = _Time.y*1.4+hash(floor(cell))*7;
                float2 drop = frac(cell)-(.3+.4*float2(hash(floor(cell)+floor(cycle)),hash(floor(cell)-floor(cycle))));
                float dr = length(drop), phase = frac(cycle);
                crest += _Look.y*(1-smoothstep(.015,.06,abs(dr-.3*phase)))*(1-phase)*.5;

                float3 normal = normalize(float3(-slope.x,1,-slope.y));
                float3 view = normalize(_WorldSpaceCameraPos-i.world);
                float fresnel = .04+.96*pow(1-saturate(dot(normal,view)),4);
                float depth = smoothstep(1,.62,i.uv.x);
                float light = lerp(.16,1,day);
                float3 water = lerp(float3(.30,.47,.38),float3(.055,.23,.25),depth)*light;
                float3 mirrored = reflect(-view,normal);
                float3 sky = lerp(lerp(float3(.05,.08,.16),float3(.74,.87,.93),day),
                                  lerp(float3(.02,.035,.09),float3(.32,.6,.84),day),saturate(mirrored.y*1.3));
                sky = lerp(sky,sky*.72,_Look.y);
                float3 colour = lerp(water,sky,saturate(fresnel*.85));
                Light sun = GetMainLight();
                float3 halfway = normalize(sun.direction+view);
                colour += sun.color*pow(saturate(dot(normal,halfway)),260)*.8*(1-_Look.y);
                float foam = smoothstep(.93,.995,i.uv.x+.05*(noise(p*5+_Time.y*.35)-.5))*.38;
                float white = saturate(crest+foam);
                colour = lerp(colour,float3(.86,.95,.95)*light,white*.75);
                float alpha = saturate(lerp(.42,.84,depth)+fresnel*.4+white*.4);
                return half4(MixFog(colour,i.fog),alpha);
            }
            ENDHLSL
        }
    }
}
