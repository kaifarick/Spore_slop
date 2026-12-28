Shader "SporeSlop/Sand Trace"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 data : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 mark : TEXCOORD0;
                half opacity : TEXCOORD1;
                float2 shore : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.shore = v.positionOS.xz;
                // Particle billboards use regular 2D UVs. On sand Z identifies
                // the paw (-1/+1), groove (2) or cap (3). W is the expiry time.
                o.mark = v.data.xyz;
                o.opacity = v.data.z == 0 ? v.color.a : smoothstep(0, 2.8, v.data.w - _Time.y);
                return o;
            }

            float Pad(float2 p, float2 centre, float2 radius)
            {
                return length((p - centre) / radius) - 1;
            }

            float Grain(float2 p)
            {
                return frac(52.982 * frac(dot(floor(p), float2(.06711, .00584)))) - .5;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.mark.xy;
                if (i.mark.z == 0)
                {
                    p = 2 * p - 1;
                    float r = length(p) + .085 * sin(7 * p.x) * cos(5 * p.y);
                    float fleck = step(.448, Grain(p * 13)) * smoothstep(.48, .82, r);
                    float light = smoothstep(-.4, .18, p.y + .16 * sin(5 * p.x) + .11 * Grain(p * 7));
                    half3 dust = lerp(half3(.69, .31, .092), half3(1, .86, .56), light);
                    half opacity = 1 - smoothstep(.18, .86, r);
                    return half4(lerp(dust, half3(.49, .19, .054), fleck),
                        i.opacity * max(opacity, fleck * (1 - smoothstep(.87, .97, r))));
                }

                float grain = Grain(i.shore * 80);
                float d;
                if (i.mark.z > 1.5)
                {
                    float width = .64 + .09 * Grain(i.shore * 9) + .06 * Grain(i.shore * 22);
                    float extent = i.mark.z > 2.5 ? length(float2(p.x, (p.y + 1) * .5)) : abs(p.x);
                    d = (extent - width) * 3.2;
                }
                else
                {
                    p.x *= i.mark.z;
                    d = Pad(p, float2(.0, -.32), float2(.63, .45));
                    d = min(d, Pad(p, float2(-.55, .28), float2(.21, .235)));
                    d = min(d, Pad(p, float2(-.04, .52), float2(.24, .285)));
                    d = min(d, Pad(p, float2(.5, .34), float2(.21, .25)));
                }

                float aa = min(.4, .55 * fwidth(d)) + .07;
                d += grain * .12;
                float inner = 1 - smoothstep(-aa, aa, d);
                float edge = 1 - smoothstep(.13 - aa, .49 + aa, d);
                half3 col = lerp(half3(1, .81, .47), half3(.16, .052, .017), inner);
                half opacity = edge * (.44 + .16 * inner + .15 * grain);
                if (i.mark.z > 1.5)
                    opacity *= 1 - .5 * inner - .1 * saturate(-d);
                else
                    opacity *= 1 - .24 * saturate(-d * 2);
                return half4(col, i.opacity * opacity);
            }
            ENDHLSL
        }
    }
}
