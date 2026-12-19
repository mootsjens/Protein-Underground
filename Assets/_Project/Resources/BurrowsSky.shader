Shader "Protein Underground/Burrows Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float3 _Zenith, _Horizon, _SunDir, _MoonDir;
            float _Day, _Twilight, _Phase, _Brightness, _Cover, _Flash;

            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings vert(float3 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.ray = position;
                return o;
            }

            float hash(float3 p)
            {
                p = frac(p * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise(float2 p)
            {
                float2 i = floor(p), f = smoothstep(0,1,frac(p));
                return lerp(lerp(hash(float3(i,0)),hash(float3(i+float2(1,0),0)),f.x),
                            lerp(hash(float3(i+float2(0,1),0)),hash(float3(i+1,0)),f.x),f.y);
            }

            float spot(float2 p, float2 centre, float radius)
            {
                return 1-smoothstep(radius-.035,radius+.035,length(p-centre));
            }

            float3 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.ray);
                float h = saturate(d.y);
                float3 sky = lerp(_Horizon, _Zenith, pow(h,.56));
                float s = length(d-_SunDir);
                float m = length(d-_MoonDir);
                float sunlight = smoothstep(-.095,.02,_SunDir.y);
                float moonlight = smoothstep(-.06,.08,_MoonDir.y);
                sky += _Twilight * float3(.32,.115,.008) * saturate(1-s*.66);
                sky += sunlight * float3(1,.81,.42) * (.34*exp(-s*6)+.48*exp(-s*22));
                sky = lerp(sky,float3(1.5,1.32,.91),sunlight*(1-smoothstep(.040,.044,s)));

                // A sparse spherical star field, with no pole singularity or wrap seam.
                float3 grid = d*57;
                float seed = hash(floor(grid));
                float radius = .054 + .06*seed;
                float star = 1-smoothstep(.012,radius,length(frac(grid)-.5));
                sky += star * (.55+.26*sin(seed*340+_Phase*720)) * (1-_Day)*smoothstep(.025,.33,h);
                sky += float3(.18,.25,.36) * exp(-m*10) * moonlight;
                if (m < .056)
                {
                    float3 right = normalize(cross(float3(0,1,0),_MoonDir));
                    float2 p = float2(dot(d,right),dot(d,cross(_MoonDir,right)))/.052;
                    float crater = spot(p,float2(-.31,.28),.24)+spot(p,float2(.45,-.27),.17)
                        +spot(p,float2(.18,-.52),.09)+spot(p,float2(-.56,-.24),.1);
                    float3 disc = float3(.9,.977,1.1) - .095*crater - .11*saturate(-p.y);
                    sky = lerp(sky,disc,moonlight*(1-smoothstep(.050,.053,m)));
                }

                // Rounded banks of cloud with a sunlit edge. The drift loops at midnight.
                float2 wind = float2(cos(_Phase),sin(_Phase))*5;
                float2 uv = d.xz/(h+.115)*1.65 + wind;
                float cloud = noise(uv)*.59 + noise(uv*2.15+4)*.28 + noise(uv*4.6)*.13;
                float coverage = smoothstep(.505,.597,cloud+.40*_Cover)*smoothstep(.015,.19,h);
                sky = lerp(sky,lerp(_Horizon,_Zenith,pow(h,.56)),_Cover*_Cover);
                float rim = (1-smoothstep(.53,.74,cloud)) * saturate(.6 + noise(uv + .21) - noise(uv - .21));
                float3 shade = lerp(float3(.14,.19,.34),float3(.79,.85,.925),_Day);
                shade = lerp(shade,float3(.67,.385,.48),_Twilight*.82);
                shade += rim * lerp(float3(.047,.052,.073),float3(.19,.14,.09),_Day);
                shade += _Twilight*float3(.41,.2,.065)*saturate(1-s*.75)*(.67+rim*.46);
                float3 bank = lerp(_Horizon,_Zenith,saturate(.32+.7*h+.64*(cloud-.5)));
                bank += (.045*rim + .24*_Flash) * float3(.82,.9,1);
                shade = lerp(shade,bank,_Cover);
                sky = lerp(sky,shade,coverage*lerp(.6,.94,_Day));
                #ifndef UNITY_COLORSPACE_GAMMA
                    sky = SRGBToLinear(max(sky,0));
                #endif
                return sky*_Brightness;
            }
            ENDHLSL
        }
    }
}
