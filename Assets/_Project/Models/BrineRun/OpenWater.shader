Shader "SporeSlop/Open Water"
{
    Properties
    {
        _Chop("Ripple slopes and height", 2D) = "gray" {}
        _Shoals("Distance and shelter", 2D) = "white" {}
        _Coast("World origin, inverse extent, waterline", Vector) = (-48,-64,.0078125,-1.32)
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
            #pragma target 3.5
            #include "MarineLayer.hlsl"
            TEXTURE2D(_Shoals);
            SAMPLER(sampler_Shoals);
            CBUFFER_START(UnityPerMaterial)
                float4 _Coast;
            CBUFFER_END

            struct Output
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            Output Vert(float3 vertex : POSITION)
            {
                Output o;
                float3 p = TransformObjectToWorld(vertex);
                float t = _Time.y;
                float2 a = float2(.49,1.14);
                float2 b = float2(-1.78,.63);
                float2 phase = float2(dot(p.xz,a),dot(p.xz,b)) - t * float2(1.47,1.92);
                float2 amplitude = float2(.094,.047) * (1-smoothstep(32,67,length(p.xz-float2(16,0))));
                p.y += dot(sin(phase),amplitude);
                float2 slope = cos(phase) * amplitude;
                float2 grad = a * slope.x + b * slope.y;
                o.normal = float3(-grad.x,1,-grad.y);
                o.world = p;
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 ray = i.world - _WorldSpaceCameraPos;
                float range = length(ray);
                float3 view = -ray / range;
                float t = _Time.y;
                float2 p = i.world.xz;
                float3 swell = Chop(p * float2(.064,.13) + t * float2(.009,-.015));
                float3 ripple = Chop(p * float2(.239,.33) + t * float2(-.017,-.027));
                float3 foam = Chop(p * .61 + swell.b * .14 - t * float2(.03,.017));
                float2 slope = (swell.rg-.5)*.49 + (ripple.rg-.5)*.31 + (foam.rg-.5)*.12;
                float3 n = normalize(i.normal + float3(slope.x,0,slope.y));
                float2 uv = (p - _Coast.xy) * _Coast.z;
                float edge = max(abs(uv.x-.5),abs(uv.y-.5));
                float2 shore = SAMPLE_TEXTURE2D(_Shoals,sampler_Shoals,uv).rg;
                shore = lerp(shore,float2(1,0),smoothstep(.46,.498,edge));
                float d = shore.x * 10;
                float cast = SAMPLE_TEXTURE2D_LOD(_Shoals,sampler_Shoals,uv + slope * .009,2.4).g;
                float sunlit = 1 - lerp(shore.y, cast, .85) * (1-smoothstep(.43,.495,edge));
                float3 sun = _MainLightPosition.xyz;
                float facing = dot(-view,sun);
                float shallow = 1-smoothstep(.15,7.8,d + (swell.b-.5)*1.8);
                float crest = saturate(.38 + (i.world.y - _Coast.w)*2.1 + (swell.b-.5)*.87);
                half3 sea = lerp(half3(.015,.103,.155),half3(.051,.367,.321),shallow);
                sea *= (.68 + .61 * crest + .34 * (ripple.b-.5)) * lerp(.56,1,sunlit);
                float fresnel = pow(1 - saturate(dot(n,view)), 3.6);
                half3 sky = lerp(half3(.152,.377,.51), Horizon(facing), fresnel);
                float reflection = (.16 + .76*fresnel) * smoothstep(.05,3.8,d);
                sea = lerp(sea,sky,reflection * lerp(.46,1,sunlit));
                float align = saturate(dot(n,normalize(sun+view)));
                float spark = pow(align,690) * 1.97 + pow(align,92) * .27;
                sea += half3(1,.793,.49) * spark * sunlit * (.34 + .66 * saturate(facing));

                // Swash follows the cut of each cliff. Let it break up before the next crest.
                float wash = d + (i.world.y - _Coast.w) * .83 + (swell.b-.5)*.7 + (ripple.b-.5)*.38;
                float surge = .36 + .23 * sin(1.73*t + 5.2*swell.b + dot(p,float2(.4,.25)));
                float streak = abs(wash - surge - .51);
                float lace = smoothstep(.45,.71,foam.b*.66+ripple.b*.34);
                float foamMask = 1-smoothstep(.07,surge+.30,wash);
                foamMask = max(foamMask,(1-smoothstep(.015,.15,streak)) * lace);
                foamMask += (1-smoothstep(.0,2.36,d))*lace*.61;
                half3 white = lerp(half3(.26,.478,.511),half3(.83,.934,.851),sunlit);
                sea = lerp(sea,white,saturate(foamMask)*(.66+.39*foam.b));
                return half4(MarineLayer(sea,-view,range*.77,_Coast.w),1);
            }
            ENDHLSL
        }
    }
}
