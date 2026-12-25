Shader "Protein Underground/Burrows Shake"
{
    // Strawberry shake for the Maple Heights fountain. ShakeFountain.cs builds the resting shape; everything that moves, moves here.
    Properties
    {
        _Rain("Rain", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Rain;
            float4 _Straws[3]; // where they stand in the basin
        CBUFFER_END

        // What a piece of the mesh is.
        #define FALL 0
        #define POOL 1
        #define SPILL 2
        #define STRAW 3
        #define CREAM 4
        #define CHERRY 5
        #define LENGTH 1.36 // of the curtain, from the rim down
        #define LANDING 1.7

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
            float4 along : TANGENT;     // down the profile
            float4 at : TEXCOORD0;      // angle, metres along, kind, side
            float4 more : TEXCOORD1;    // weight, length, seed
        };

        struct Varyings
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 rest : TEXCOORD1;
            float3 normal : TEXCOORD2;
            float3 along : TEXCOORD3;
            float4 at : TEXCOORD4;
            float4 more : TEXCOORD5;    // weight, length, seed, thickness (curtain) or how much lands here (basin)
            float fog : TEXCOORD6;
        };

        float hash(float2 p)
        {
            float3 v = frac(p.xyx*float3(.1031,.1030,.0973));
            v += dot(v,v.yzx+33.33);
            return frac((v.x+v.y)*v.z);
        }

        float hash(float3 p)
        {
            p = frac(p*float3(.1031,.1030,.0973));
            p += dot(p,p.yxz+33.33);
            return frac((p.x+p.y)*p.z);
        }

        float noise(float2 p)
        {
            float2 i=floor(p), f=p-i;
            f = f*f*f*(f*(f*6-15)+10);
            return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                        lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
        }

        float noise(float3 p)
        {
            float3 i=floor(p), f=p-i;
            f = f*f*f*(f*(f*6-15)+10);
            float2 o = float2(0,1);
            return lerp(lerp(lerp(hash(i),hash(i+o.yxx),f.x),lerp(hash(i+o.xyx),hash(i+o.yyx),f.x),f.y),
                        lerp(lerp(hash(i+o.xxy),hash(i+o.yxy),f.x),lerp(hash(i+o.xyy),hash(i+1),f.x),f.y),f.z);
        }

        // It is thick, so it falls slower than water would.
        #define FLOW (_Time.y*.6)

        // Seconds since it went over the rim. It speeds up as it falls, which is what stretches the strands.
        float Fallen(float d)
        {
            const float start = .24, pull = .5;
            return d <= 0 ? d/start : (sqrt(start*start+2*pull*d)-start)/pull;
        }

        // How much shake there is at this point of the curtain. Nothing below zero.
        float Strand(float angle, float d)
        {
            float t = Fallen(d);
            float flow = t-FLOW;
            angle += .05*sin(flow*1.3+angle*3)*saturate(d*2);
            float2 ring = float2(cos(angle),sin(angle));
            float body = .5*noise(float3(ring*4.6,flow*.38)) + .34*noise(float3(ring*10.5+9,flow*.5)) + .16*noise(float3(ring*17+5,flow*.6));
            // A whole sheet at the rim, torn into strands halfway, running together again where it lands.
            float torn = smoothstep(.1,.62,d)*(1-.5*smoothstep(1.0,LENGTH,d));
            return body+.22-.63*torn;
        }

        float Thickness(float h, float d)
        {
            float t = saturate(h*1.35);
            return .15*sqrt(t+1e-5)*(.75+.5*t)*lerp(1,.8,smoothstep(.1,.9,d))*(1+.3*smoothstep(1.0,LENGTH,d));
        }

        // The slow folds in the bowl, on their way to the rim.
        float Folds(float2 p)
        {
            float r = length(p)+1e-4;
            float turn = .5*r-_Time.y*.05;
            float2 q = float2(p.x*cos(turn)-p.y*sin(turn),p.x*sin(turn)+p.y*cos(turn));
            return .045*noise(float3(q*2.6,r*1.5-_Time.y*.22)) + .016*noise(float3(q*6,r*3-_Time.y*.4));
        }

        // One slow bubble per cell at a time: it swells up, sits there and pops.
        float Bubble(float2 p, out float skin)
        {
            float2 cell = floor(p*2.9);
            float life = _Time.y*(.16+.12*hash(cell+3))+hash(cell)*9;
            float2 middle = .28+.44*float2(hash(cell+floor(life)),hash(cell-floor(life)));
            float age = frac(life);
            float size = (.05+.11*hash(cell+floor(life)+17))*smoothstep(0,.6,age)*(1-smoothstep(.93,.96,age));
            float d = length(frac(p*2.9)-middle);
            float dome = saturate(1-d*d/(size*size+1e-5));
            skin = dome;
            return sqrt(dome+1e-5)*size*.2;
        }

        float Froth(float2 p, float lands)
        {
            float r = length(p)+1e-4;
            float turn = _Time.y*.035;
            float2 q = float2(p.x*cos(turn)-p.y*sin(turn),p.x*sin(turn)+p.y*cos(turn));
            float lumps = .6*noise(q*3.4+_Time.y*.03)+.4*noise(q*8.5-_Time.y*.05);
            float here = exp(-pow(abs(r-LANDING-.1)*5.2,2))*(.16+.34*lands) + .34*smoothstep(2.12,2.29,r);
            return smoothstep(.54,.84,lumps*.75+here);
        }

        // The height of the basin's surface.
        float Surface(float2 p, float lands)
        {
            float r = length(p)+1e-4, out_ = abs(r-LANDING);
            float h = .03*noise(p*1.5+_Time.y*float2(.11,.07)) + .016*noise(p*3.7-_Time.y*float2(.08,.13));
            // Thick rings that run out from where it lands, and the heap it makes there.
            float push = noise(float3(p*1.2,_Time.y*.3));
            h += .0125*sin(out_*19-_Time.y*2.6+push*4)*exp(-out_*3)*smoothstep(0,.12,out_)*(.4+.6*push);
            h += .055*lands*exp(-out_*out_*70);
            h += .02*smoothstep(2.12,2.29,r); // it clings to the stone
            h += .022*Froth(p,lands);
            for (int i=0;i<3;i++)
            {
                float d = length(p-_Straws[i].xy);
                h += .03*exp(-max(0,d-.06)*24)+.005*sin(d*42-_Time.y*2.4)*exp(-d*8);
            }
            return h;
        }

        // What is too small for the mesh: bubbles, and the dimples rain makes.
        float Specks(float2 p, out float skin)
        {
            float h = Bubble(p,skin);
            if (_Rain > .01)
            {
                float2 cell = p*4.2;
                float cycle = _Time.y*1.7+hash(floor(cell))*7;
                float2 drop = frac(cell)-(.3+.4*float2(hash(floor(cell)+floor(cycle)),hash(floor(cell)-floor(cycle))));
                float phase = frac(cycle);
                h -= _Rain*.011*exp(-dot(drop,drop)*90)*(1-smoothstep(0,.55,phase));
            }
            return h;
        }

        // A spill over the edge of the basin: x metres to the side, d metres along, reaching to l.
        float Spill(float x, float d, float l, float seed)
        {
            x += .025*sin(d*5+seed*7)*saturate(d*2);
            float wide = lerp(.125,.052,smoothstep(.05,.5,d))+.012*sin(d*9+seed*13-_Time.y*.9);
            float run = (1-x*x/(wide*wide))*smoothstep(-.02,.1,d);
            if (d > l) run = -1;
            float e = d-l;
            float end = 1-(x*x+e*e*(e>0?1:.35))/(.078*.078);
            return max(run*.8,end);
        }

        // The normal of the moving surface, in object space. Worked out per point of the mesh: all this noise is too much for every pixel.
        float3 Bump(Attributes v, float here)
        {
            int kind = (int)(v.at.z+.5);
            float2 p = v.position.xz;
            const float e = .02;
            float3 result = v.normal;
            if (kind == POOL)
            {
                float middle = Surface(p,here);
                result = normalize(float3(middle-Surface(p+float2(e,0),here),e,middle-Surface(p+float2(0,e),here)));
            }
            else if (kind == FALL)
            {
                float weight = v.more.x, d = v.at.y;
                float3 n = v.normal, bowl = n, sheet = n;
                if (weight < .999)
                {
                    float folds = Folds(p);
                    bowl = normalize(n-float3(Folds(p+float2(e,0))-folds,0,Folds(p+float2(0,e))-folds)/e);
                }
                if (weight > .001)
                {
                    float radius = max(.05,length(p));
                    float thick = Thickness(here,d);
                    float2 slope = float2(Thickness(Strand(v.at.x+e/radius,d),d)-thick,Thickness(Strand(v.at.x,d+e),d+e)-thick)/e;
                    slope *= min(1,4/(length(slope)+1e-4));
                    float3 ring = normalize(float3(-p.y,0,p.x)+float3(1e-5,0,0));
                    sheet = normalize(n*v.at.w-ring*slope.x-v.along.xyz*slope.y);
                }
                float3 both = lerp(bowl,sheet,weight);
                result = both/max(1e-3,length(both));
            }
            return result;
        }

        Varyings Shape(Attributes v, bool normals)
        {
            Varyings o;
            float3 p = v.position;
            int kind = (int)(v.at.z+.5);
            o.more = float4(v.more.xyz,0);
            if (kind == FALL)
            {
                float d = v.at.y;
                o.more.w = Strand(v.at.x,d);
                float body = Thickness(o.more.w,d)*v.at.w;
                p += v.normal*.09*(noise(float3(cos(v.at.x)*1.7,sin(v.at.x)*1.7,(Fallen(d)-FLOW)*.3))-.5)*smoothstep(.05,.6,d);
                p += v.normal*(v.at.w > 0 ? lerp(Folds(p.xz),body,v.more.x) : body*v.more.x);
            }
            else if (kind == POOL)
            {
                o.more.w = saturate(Strand(v.at.x,LENGTH-.1)*2.4);
                p.y += Surface(p.xz,o.more.w);
            }
            else if (kind == SPILL)
                p += v.normal*.036*sqrt(saturate(Spill(v.at.x,v.at.y,v.more.y,v.more.z))+1e-5);
            o.rest = v.position;
            o.world = TransformObjectToWorld(p);
            // The inside is in the dark, and ambient occlusion only wants the rough shape.
            o.normal = normals && v.at.w > 0 ? Bump(v,o.more.w) : v.normal*(kind == FALL ? v.at.w : 1);
            o.along = v.along.xyz;
            o.at = v.at;
            o.clip = TransformWorldToHClip(o.world);
            o.fog = ComputeFogFactor(o.clip.z);
            return o;
        }

        // Cuts away what isn't there. The curtain is closed: where it ends, the inside and the outside meet.
        void Cut(Varyings i)
        {
            int kind = (int)(i.at.z+.5);
            if (kind == FALL && i.at.y > 0) clip(i.more.w);
            if (kind == SPILL) clip(Spill(i.at.x,i.at.y,i.more.y,i.more.z));
        }

        float3 Smooth(Varyings i)
        {
            int kind = (int)(i.at.z+.5);
            float3 n = i.normal/max(1e-3,length(i.normal));
            if (kind == POOL)
            {
                const float e = .006;
                float2 p = i.rest.xz;
                float skin, other, here = Specks(p,skin);
                if (skin > 0 || _Rain > .01)
                    n += float3(here-Specks(p+float2(e,0),other),0,here-Specks(p+float2(0,e),other))/e;
                n /= max(1e-3,length(n));
            }
            else if (kind == SPILL)
            {
                const float e = .012;
                float3 down = normalize(i.along), aside = cross(n,down);
                float here = sqrt(saturate(Spill(i.at.x,i.at.y,i.more.y,i.more.z))+.004);
                float2 slope = float2(sqrt(saturate(Spill(i.at.x+e,i.at.y,i.more.y,i.more.z))+.004)-here,
                                      sqrt(saturate(Spill(i.at.x,i.at.y+e,i.more.y,i.more.z))+.004)-here)*(.036/e);
                n = normalize(n-aside*slope.x-down*slope.y);
            }
            return n;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            Varyings vert(Attributes v) { return Shape(v,true); }

            static const float3 Pink = float3(.88,.29,.41), Fold = float3(.68,.14,.26), Cream = float3(1,.76,.73);

            float3 Swirl(float a, float b, float lift)
            {
                float3 c = lerp(Fold,Pink,smoothstep(.12,.5,b*.6+lift*.55));
                return lerp(c,Cream,smoothstep(.55,.82,b*.72+a*.28)*.5);
            }

            float3 Swirl(float3 q, float lift)
            {
                float a = noise(q*1.9);
                return Swirl(a,noise(q*4.3+a*2.6),lift);
            }

            // Lying still, so there's no need for the third direction.
            float3 Swirl(float2 q, float lift)
            {
                float a = noise(q*1.9+_Time.y*.04);
                return Swirl(a,noise(q*4.3+a*2.6),lift);
            }

            half4 frag(Varyings i) : SV_Target
            {
                Cut(i);
                int kind = (int)(i.at.z+.5);
                float3 n = TransformObjectToWorldNormal(Smooth(i));
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float3 albedo = Pink;
                float gloss = 1, thin = .15;
                if (kind == FALL)
                {
                    float d = i.at.y, flow = Fallen(d)-FLOW;
                    float h = i.more.w;
                    float turn = .5*length(i.rest.xz)-_Time.y*.05;
                    float2 q = float2(i.rest.x*cos(turn)-i.rest.z*sin(turn),i.rest.x*sin(turn)+i.rest.z*cos(turn));
                    float3 bowl = Pink, sheet = Pink;
                    if (i.more.x < .99) bowl = Swirl(q*1.1,.55);
                    if (i.more.x > .01) sheet = Swirl(float3(cos(i.at.x)*3.6,sin(i.at.x)*3.6,flow*.3),saturate(h*2));
                    albedo = lerp(bowl,sheet,i.more.x);
                    albedo = lerp(albedo,Cream,.35*smoothstep(1.1,1.34,d));
                    thin = i.more.x*(1-saturate(h*2.2))*.85+.15;
                    if (i.at.w < 0) albedo *= .82;
                }
                else if (kind == POOL)
                {
                    float2 p = i.rest.xz;
                    float r = length(p)+1e-4, turn = .55*r-_Time.y*.06;
                    float2 q = float2(p.x*cos(turn)-p.y*sin(turn),p.x*sin(turn)+p.y*cos(turn));
                    albedo = Swirl(q*1.05+_Time.y*.01,.75);
                    float froth = Froth(p,i.more.w), skin;
                    Bubble(p,skin);
                    albedo = lerp(albedo,Cream,.45*smoothstep(0,.4,skin));
                    albedo = lerp(albedo,float3(1,.9,.86),froth*.85);
                    if (r > 1.8) for (int s=0;s<3;s++) albedo = lerp(albedo,Cream,.7*exp(-pow(max(0,length(p-_Straws[s].xy)-.085)*28,2)));
                    gloss = 1-.6*froth;
                }
                else if (kind == SPILL) albedo = lerp(Fold,Pink,.8);
                else if (kind == STRAW)
                {
                    float turn = i.at.y*2.7+i.at.x/6.2831853;
                    float wide = fwidth(i.at.y)*2.7+.004;
                    float stripe = abs(frac(turn)-.5)*2;
                    albedo = lerp(float3(1,.90,.78),float3(.70,.035,.06),smoothstep(.5-wide*2,.5+wide*2,stripe));
                    if (i.at.w < 0) albedo = float3(.16,.02,.03);
                    // Wet up to just above the surface.
                    albedo = lerp(albedo,Pink,.75*(1-smoothstep(.76,.80+.03*sin(i.at.x*3),i.world.y-TransformObjectToWorld(float3(0,0,0)).y)));
                    gloss = .55; thin = 0;
                }
                else if (kind == CREAM) { albedo = lerp(float3(.93,.72,.66),float3(1,.93,.87),i.more.x); gloss = .3; thin = .35; }
                else { albedo = i.at.w < 0 ? float3(.16,.22,.05) : float3(.55,.012,.03); thin = .1; }

                float2 screen = GetNormalizedScreenSpaceUV(i.clip);
                float hidden = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    hidden = SampleAmbientOcclusion(screen);
                #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float lit = sun.shadowAttenuation*sun.distanceAttenuation;
                float facing = dot(n,sun.direction);
                // Light goes a little way in and comes out warmer.
                float3 warm = albedo*lerp(1,float3(1.12,.80,.76),.6);
                float3 direct = albedo*saturate(facing)+warm*saturate((facing+.55)/1.55)*(.22+.4*thin);
                float against = saturate(dot(view,-sun.direction));
                direct += albedo*float3(1,.62,.55)*thin*against*against*.55;
                float3 colour = direct*sun.color*lerp(.12,1,lit)*lerp(.9,1,hidden);
                colour += albedo*max(0,SampleSH(n))*hidden;
                float3 halfway = SafeNormalize(sun.direction+view);
                float nh = saturate(dot(n,halfway));
                colour += sun.color*lit*gloss*(.15*pow(nh,22)+.55*pow(nh,190));
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = screen;
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex,i.world);
                        float3 glow = lamp.color*min(lamp.distanceAttenuation,4);
                        colour += albedo*glow*saturate((dot(n,lamp.direction)+.35)/1.35);
                        colour += glow*gloss*.3*pow(saturate(dot(n,SafeNormalize(lamp.direction+view))),90);
                    LIGHT_LOOP_END
                #endif
                float fresnel = pow(1-saturate(dot(n,view)),4);
                float3 sky = max(0,SampleSH(reflect(-view,n)));
                colour += sky*gloss*(.035+.38*fresnel)*hidden;
                return half4(MixFog(min(colour,4),i.fog),1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            Varyings vert(Attributes v)
            {
                Varyings o = Shape(v,false);
                // The coarse copy stays inside the shake, or it would draw stripes of shadow on it.
                if (v.at.z < .5 && v.at.w > 0) o.world -= TransformObjectToWorldDir(v.normal)*(.045+Thickness(o.more.w,v.at.y)*v.more.x);
                o.clip = TransformWorldToHClip(ApplyShadowBias(o.world,TransformObjectToWorldNormal(v.normal),_LightDirection));
                o.clip = ApplyShadowClamping(o.clip);
                return o;
            }

            half4 frag(Varyings i) : SV_Target { Cut(i); return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            Varyings vert(Attributes v) { return Shape(v,false); }
            half4 frag(Varyings i) : SV_Target { Cut(i); return i.clip.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            Varyings vert(Attributes v) { return Shape(v,false); }
            half4 frag(Varyings i) : SV_Target { Cut(i); return half4(TransformObjectToWorldNormal(i.normal/max(1e-3,length(i.normal))),0); }
            ENDHLSL
        }
    }
}
