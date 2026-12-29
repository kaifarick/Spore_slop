Shader "SporeSlop/Nest Preview"
{
    Properties { [MainColor] _Tint("Tint",Color)=(.3,1,.65,.6) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; half light : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.light = .48h + .52h * saturate(dot(TransformObjectToWorldNormal(normal), half3(.33,.86,.39)));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(_Tint.rgb * i.light, _Tint.a); }
            ENDHLSL
        }
    }
}
