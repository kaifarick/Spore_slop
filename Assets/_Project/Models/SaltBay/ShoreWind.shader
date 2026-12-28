Shader "SporeSlop/Shore Wind"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.13
        _Metallic("Metallic", Range(0,1)) = 0
        [HideInInspector] _ShoreWind("Cycle and amplitude", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "UniversalMaterialType"="Lit" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

        float4 _ShoreWind;
        struct PlantData
        {
            float4 pivot : TEXCOORD3; // world root and height weight
            float3 restOS : TEXCOORD4;
        };

        // A brief west-to-east gust every eight seconds. Leave large contact
        // bends alone and gradually rejoin the wave as the spring recovers.
        void Sway(inout float4 positionOS, inout float3 normalOS, PlantData plant)
        {
            float cycle = _ShoreWind.x - dot(plant.pivot.xz, float2(.126, .064));
            float phase = frac(cycle * .125) * 8.0;
            if (phase >= 1.8 || plant.pivot.w <= 0.0 || _ShoreWind.y == 0.0) return;

            float3 delta = TransformObjectToWorldDir(positionOS.xyz - plant.restOS, false);
            float free = 1.0 - smoothstep(0.0, .01, dot(delta, delta));
            float wave = sin(phase * 3.49) * sin(phase * 1.745);
            float angle = _ShoreWind.y * wave * free * plant.pivot.w;
            float3 axis = normalize(float3(.35, 0, -.9));
            float3 offset = TransformObjectToWorld(positionOS.xyz) - plant.pivot.xyz;
            // Small-angle rotation (at most five degrees), shared by every pass.
            float3 tangent = cross(axis, offset);
            float3 change = angle * (tangent + .5 * angle * cross(axis, tangent));
            positionOS.xyz += TransformWorldToObjectDir(change, false);
            float3 normal = TransformObjectToWorldNormal(normalOS);
            normalOS = TransformWorldToObjectNormal(normal + angle * cross(axis, normal));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WindForward
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            Varyings WindForward(Attributes input, PlantData plant)
            {
                Sway(input.positionOS, input.normalOS, plant);
                return LitPassVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "GBuffer"
            Tags { "LightMode"="UniversalGBuffer" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex WindGBuffer
            #pragma fragment LitGBufferPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _RENDER_PASS_ENABLED
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitGBufferPass.hlsl"
            Varyings WindGBuffer(Attributes input, PlantData plant)
            {
                Sway(input.positionOS, input.normalOS, plant);
                return LitGBufferPassVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WindShadow
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            Varyings WindShadow(Attributes input, PlantData plant)
            {
                Sway(input.positionOS, input.normalOS, plant);
                return ShadowPassVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WindDepth
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            Varyings WindDepth(Attributes input, PlantData plant)
            {
                float3 unused = float3(0, 1, 0);
                Sway(input.position, unused, plant);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WindDepthNormals
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            Varyings WindDepthNormals(Attributes input, PlantData plant)
            {
                Sway(input.positionOS, input.normal, plant);
                return DepthNormalsVertex(input);
            }
            ENDHLSL
        }
    }
}
