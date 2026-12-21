Shader "Protein Underground/Burrows Rain"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Weather; // precipitation, surface water, wind, daylight
            float _Flash, _Lit;
            float4 _Lamps[6], _Impacts[4];
            int _LampCount;
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 uv : TEXCOORD1;
                float alpha : TEXCOORD2;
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

            Varyings vert(float3 column : POSITION, float3 uv : TEXCOORD0)
            {
                Varyings o;
                float3 p = column;
                o.uv = uv;
                float dist = length(_WorldSpaceCameraPos.xz-p.xz);
                o.alpha = 1-smoothstep(10,16,dist);
                if (uv.z < .5)
                {
                    // Keep the sheen on low, level ground, away from props and roof tops.
                    p.xz += uv.xy-.5;
                    // Decorative roads sit a few centimetres above the walkable collider.
                    p.y = max(.054,p.y+.003);
                    o.alpha *= _Weather.y * (abs(column.y)<.13 ? 1 : 0);
                }
                else
                {
                    float seed = hash(column.xz+uv.z*31.7);
                    float cycle = _Time.y*(1.05+.35*seed)+seed*37;
                    float2 cell = column.xz+float2(floor(cycle),uv.z*19);
                    float height = (1-frac(cycle))*9;
                    p.xz += float2(hash(cell),hash(cell+71))-.5;
                    p.y += height;
                    float gust = _Weather.z*(.15+.05*sin(_Time.y*1.6));
                    p.xz -= gust*float2(1,.35)*min(height,2);
                    float3 fall = float3(-gust,1,-gust*.35);
                    float3 across = normalize(cross(fall,_WorldSpaceCameraPos-p)+float3(.0001,0,0));
                    p += across*(uv.x-.5)*(.012+.0016*dist);
                    p += fall*uv.y*(.13+.21*seed);
                    o.alpha *= smoothstep(.65,2.3,dist)*smoothstep(0,.65,height) * (1-smoothstep(7,9,height));
                    o.alpha *= smoothstep(seed,seed+.09,_Weather.x*1.09);
                }
                o.world = p;
                o.clip = TransformWorldToHClip(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float day = _Weather.w;
                float3 silver = lerp(float3(.24,.36,.59),float3(.7,.84,1),day)+_Flash*.35;
                if (i.uv.z > .5)
                {
                    float edge = saturate(1-abs(i.uv.x*2-1));
                    return half4(silver,i.alpha*edge*(1-i.uv.y)*.47);
                }
                float2 p = i.world.xz;
                float pools = noise(p*.69)*.76 + noise(p*2.4)*.24;
                float wet = smoothstep(.71,.76,pools+_Weather.y*.17);
                float3 view = normalize(_WorldSpaceCameraPos-i.world);
                float glint = pow(1-saturate(view.y),3);
                float shimmer = noise(p*float2(4,13)+_Time.y*.32);
                float3 water = lerp(float3(.018,.031,.058),silver,.07+glint*(.21+.18*shimmer));
                // Reflect the lamp below the surface, then stretch and break up its glow.
                float glow = 0;
                if (_Lit > .5)
                {
                    for (int k=0;k<_LampCount;k++)
                    {
                        float3 lamp = _Lamps[k].xyz-i.world;
                        float2 delta = lamp.xz+view.xz*lamp.y/max(.06,view.y);
                        float2 axis = normalize(lamp.xz+.001);
                        float lateral = dot(delta,float2(-axis.y,axis.x)) + (shimmer-.5)*.84;
                        float longitudinal = dot(delta,axis);
                        float spec = exp2(-lateral*lateral*1.45-longitudinal*longitudinal*.036);
                        glow += spec*(.14+.94*shimmer);
                    }
                }
                float2 cell = p*1.96;
                float speed = 1.3+.9*hash(floor(cell)+52);
                float cycle = _Time.y*speed+hash(floor(cell));
                float phase = frac(cycle);
                float2 tile = floor(cell)+floor(cycle);
                float2 centre = .31+.38*float2(hash(tile),hash(tile+54));
                float r = length(frac(cell)-centre);
                float ring = 1-smoothstep(.012,.05,abs(r-.29*phase));
                water += silver*ring*(1-phase)*_Weather.x*.47;
                for (int stepIndex=0; stepIndex<4; stepIndex++)
                {
                    float4 hit = _Impacts[stepIndex];
                    float age = saturate((_Time.y-hit.z)*1.65);
                    float radius = length(p-hit.xy);
                    float spread = sqrt(age)*(.32+.28*hit.w);
                    float ripple = 1-smoothstep(.01,.045,abs(radius-spread));
                    float foam = (1-smoothstep(.02,.21,radius))*(1-smoothstep(.03,.32,age));
                    water += silver*(ripple+foam)*(1-age)*hit.w;
                }
                float3 sheen = lerp(float3(.008,.018,.027),water,wet);
                sheen += float3(1,.54,.19)*glow;
                return half4(sheen,i.alpha*(.21+.48*wet));
            }
            ENDHLSL
        }
    }
}
