Shader "SporeSlop/Strata"
{
    Properties { _Chop("Stone grain", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "MarineLayer.hlsl"

            struct Output
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 vein : TEXCOORD2;
            };

            Output Vert(float3 vertex : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Output o;
                o.world = TransformObjectToWorld(vertex);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                // Authored per face. X selects stone, ledge or lichen. Y gives tonal variation.
                o.vein = uv;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 p = i.world;
                float3 ray = p - _WorldSpaceCameraPos;
                float3 n = normalize(i.normal);
                float2 plane = p.xz * .19 + p.y * float2(.07,.12);
                float breakup = Chop(plane * .29).b;
                float grain = Chop(plane * 1.75).b;
                float bed = p.y + dot(p.xz, float2(.155,-.072)) + .29 * breakup + .06 * grain;
                float strata = Chop(float2((p.x+p.z)*.027,bed*.17)).b;
                float vein = smoothstep(.67,.74,strata) * (1 - smoothstep(.04,.55, fwidth(bed)));
                float moss = smoothstep(.54,.82, i.vein.x + .46 * (breakup-.5) + .17*(grain-.5));
                float sun = saturate(dot(n,_MainLightPosition.xyz) * .91 + .09);
                float top = saturate(n.y);
                half3 stone = lerp(half3(.149,.16,.17),half3(.295,.269,.226),
                    saturate(.36 * top + i.vein.x * .58 + (breakup-.45)*.61 + .47 * vein));
                stone = lerp(stone,half3(.129,.162,.09),moss);
                float grit = Chop(plane * 5.2).b;
                float band = Chop(float2((p.x+p.z)*.044,bed*.52 + .07*grain)).b;
                float salt = smoothstep(.49,.74,.57*grit + .43*grain);
                stone *= (.49 + .34 * strata + .26 * grain + .22 * band + .13 * salt) * i.vein.y;
                float dry = smoothstep(-1.22,-.60,p.y + .69*(grain-.5));
                half3 fill = lerp(half3(.239,.347,.462), half3(.36,.499,.605),top);
                half3 col = stone * (fill + sun * _MainLightColor.rgb) * lerp(.38,1.0,dry);
                col += half3(.012,.036,.034) * (1 - smoothstep(-5.3,-1.7,p.y));
                return half4(MarineLayer(col,normalize(ray),length(ray),p.y),1);
            }
            ENDHLSL
        }
    }
}
