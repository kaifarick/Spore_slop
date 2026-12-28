Shader "SporeSlop/Reed Lanterns"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        // XZ impulse, petal opening and glow, supplied once per bed.
        float4 _Cups[32];
        struct Reed
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 tint : COLOR;
            float4 stem : TEXCOORD0; // cup index, bend weight, emission, wind phase
            float3 spread : TEXCOORD1;
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half4 tint : COLOR;
            half3 normalWS : TEXCOORD1;
            half fog : TEXCOORD2;
        };

        Varyings OpenCup(Reed v)
        {
            Varyings o;
            float4 cup = _Cups[(uint)v.stem.x];
            float3 p = v.positionOS + v.spread * cup.z;
            float phase = v.stem.w + _Time.y * 1.8;
            float wind = .048 * sin(phase) + .022 * sin(phase * 2.37);
            p.xz += v.stem.y * (cup.xy + float2(wind, wind * .53));
            p.y -= .32 * v.stem.y * dot(cup.xy, cup.xy);
            o.positionWS = TransformObjectToWorld(p);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            o.tint = half4(v.tint.rgb, v.stem.z * cup.w);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Reeds"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OpenCup
            #pragma fragment Colour
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 Colour(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 normal = normalize(i.normalWS);
                half wrap = .24h + .76h * abs(dot(normal, sun.direction));
                half3 diffuse = SampleSH(normal) + sun.color * (.54h * wrap * sun.shadowAttenuation);
                half3 colour = i.tint.rgb * diffuse + i.tint.a * half3(.28h, 1.54h, 1.08h);
                return half4(MixFog(colour, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ReedShadow
            #pragma fragment Shadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            float4 ReedShadow(Reed v) : SV_POSITION
            {
                Varyings o = OpenCup(v);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 dir = normalize(_LightPosition - o.positionWS);
                #else
                    float3 dir = _LightDirection;
                #endif
                float3 n = dot(o.normalWS, dir) < 0 ? -o.normalWS : o.normalWS;
                return TransformWorldToHClip(ApplyShadowBias(o.positionWS, n, dir));
            }
            half4 Shadow() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OpenCup
            #pragma fragment Depth
            half4 Depth(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
