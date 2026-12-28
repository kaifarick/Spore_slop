Shader "SporeSlop/Sea Air"
{
    Properties { _Chop("Cloud field", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "MarineLayer.hlsl"

            struct Output { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Output Vert(float3 positionOS : POSITION)
            {
                Output o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.ray = positionOS;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float y = max(d.y,0);
                float sun = saturate(dot(d, _MainLightPosition.xyz));
                float glow = sun * sun * sun;
                half3 sky = lerp(half3(.061,.208,.346), half3(.61,.63,.604), glow * .72);
                sky = lerp(Horizon(sun), sky, 1 - exp2(-y * 5.3));
                float2 uv = d.xz * float2(.122,.19) / (y + .052);
                float lower = Chop(uv).b;
                float high = Chop(uv * 2.45 + lower * .14).b;
                float veil = smoothstep(.47,.78,.70 * lower + .30 * high);
                half3 cloud = lerp(half3(.81,.844,.853), half3(1.18,.991,.78),glow);
                sky = lerp(sky,cloud,veil * .62 * smoothstep(.01,.13,y));
                sky += half3(1,.73,.345) * (.32 * pow(sun,28) + .34 * pow(sun,360)
                    + 2.4 * smoothstep(.99971,.99983,sun));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
