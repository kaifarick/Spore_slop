Shader "SporeSlop/Littoral"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Chop", 2D) = "gray" {}
        [HideInInspector] _BaseColor("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("Depth", Float) = 1
        [HideInInspector] _Surface("Opaque", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "UniversalMaterialType"="Lit" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

        half Field(float2 p)
        {
            return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p).b;
        }

        // Ground keeps its original atlas coordinates. UV2 on the collider still
        // selects footprints. Decoration UVs encode a surface band and tone, or
        // angle and length along a bent branch for the three wood bands.
        void ShoreSurface(float2 uv, float3 p, out SurfaceData s)
        {
            s = (SurfaceData)0;
            s.alpha = 1;
            s.occlusion = 1;
            s.smoothness = .128;
            s.normalTS = half3(0,0,1);
            float band = floor(uv.x);
            bool sand = uv.x < 1 && uv.y > .26;
            bool meadow = uv.x < 1 && uv.y > .12 && !sand;
            float2 plane = p.xz + p.y * float2(.56,.94);
            float large = Field(plane * .066);
            float patches = Field(plane*.23 + .046*large);
            float grains = Field(plane*1.12);
            float silt = Field(plane*4.3);
            float mottling = (.42*large+.29*patches+.19*grains+.1*silt);
            half3 colour;
            if (band == 18)
            {
                // Island shore. X is plant coverage, Y is saturation at the high water mark.
                float grass = smoothstep(.26,.64,frac(uv.x) + 1.32*(mottling-.5));
                float wet = smoothstep(.05,.81,uv.y + .71*(patches-.5)+.19*(silt-.5));
                half3 soil = lerp(half3(.29,.194,.124),half3(.72,.49,.264),smoothstep(.17,.70,mottling));
                half3 turf = lerp(half3(.049,.083,.061),half3(.258,.301,.109),smoothstep(.2,.8,mottling));
                colour = lerp(soil,turf,grass);
                colour = lerp(colour,half3(.079,.121,.098)+.154*grains,wet*.84);
                colour *= .65+.41*grains+.24*silt+.22*smoothstep(.71,.875,silt);
                s.smoothness = .128+.24*wet;
            }
            else if (sand || meadow || band==19)
            {
                float2 pos = p.xz + .54*(patches-.5) + .27*(grains-.5);
                float edge = min(3-abs(pos.y), min(abs(pos.x-16),abs(pos.x-18.6)));
                float wear = smoothstep(.16,.79,mottling);
                float shell = smoothstep(.705,.848,silt);
                float noise = .76+.28*grains+.25*silt+.27*shell;
                colour = lerp(half3(.145,.118,.089),half3(.67,.486,.282),wear);
                if (meadow || band==19)
                {
                    float trail = min(abs(pos.y-12),abs(pos.x-31.2));
                    if (p.x>13 && p.x<21.61 && p.z<9.5) trail = abs(pos.x-17.26);
                    // Fork below the west ledge, one arm to the den, one to the north trail.
                    if (p.x < 18 && p.z > 5.5)
                    {
                        float fork = abs(pos.x - (14.2 + .39 * abs(pos.y - 8.6)));
                        float cross = abs(pos.y - 7.6) + max(0,abs(pos.x - 15.8) - 1.4);
                        float spur = min(fork + max(0,pos.y - 12),cross);
                        trail = min(trail,spur + .18 + max(0,6.65 - pos.y));
                    }
                    float dust = 1-smoothstep(.15,1.58,trail+1.4*(mottling-.5));
                    half3 turf = lerp(half3(.046,.089,.079),half3(.157,.227,.149),wear);
                    turf = lerp(turf,half3(.285,.247,.171),.63*dust);
                    if (band==19)
                    {
                        // Crossings fade from the sand road into the northern
                        // turf. The worn track follows the actual bank profile.
                        float grass = smoothstep(.18,.71,frac(uv.x)+.62*(mottling-.5));
                        float foot = smoothstep(.53,1,uv.y + .22*(patches-.5));
                        float shoulder = smoothstep(.0,.32,uv.y)*grass;
                        float east = smoothstep(26.65,29,p.x)*smoothstep(3,4.4,p.z);
                        float rim = 1-smoothstep(.02,.84,abs(3-pos.y) + 1.15*(mottling-.5));
                        colour = lerp(colour,half3(.265,.193,.126),rim*.69);
                        colour = lerp(colour,turf,max(max(foot,shoulder),east));
                    }
                    else colour = turf;
                }
                else if (p.x>6 && p.x<29)
                {
                    // Continue the worn centre over the lip and darken the two rocky edges.
                    if (p.x > 13 && p.x < 16 && p.z > 1)
                        edge = max(edge,min(1.1 - abs(pos.x - 14.55),pos.y - 2));
                    float rim = 1-smoothstep(.02,.84,edge + 1.15*(mottling-.5));
                    colour=lerp(colour,half3(.265,.193,.126),rim*.69);
                }
                colour*=noise;
                // The first beach fades to a plain ochre at both exits.
                float join = min(abs(p.x-6),abs(p.z-8.5)+max(0,p.x-6));
                colour = lerp(half3(.69,.454,.252),colour,smoothstep(.0,1.61,join));
            }
            else if (band < 7)
            {
                float stratum = p.y+.115*p.x-.068*p.z+.19*patches+.031*grains;
                float vein = Field(float2(.071*(p.x+p.z),stratum*.47));
                float mineral = smoothstep(.67,.766,vein) * (1-smoothstep(.03,.46,fwidth(stratum)));
                colour = lerp(half3(.058,.075,.09),half3(.212,.218,.193),mottling);
                if (band==3) colour*=half3(1.43,1.32,1.12);
                if (band==4) colour*=half3(1.65,1.31,.91);
                if (band==5) colour*=half3(.73,1.04,.63);
                if (band==6) colour=half3(.611,.543,.368);
                colour *= (.63 + .43*vein + .25*grains + .21*mineral+.151*silt);
                colour *= band<1 ? .78 : uv.y;
                float dry = smoothstep(-1.22,-.60,p.y+.5*(grains-.5));
                colour *= lerp(.37,1.0,dry);
            }
            else if (band<10)
            {
                float2 flow = float2(frac(uv.x),uv.y);
                flow.x += .048 * large+.021 * patches;
                float ridges = Field(flow * float2(2.4,.109));
                float fibre = Field(flow * float2(9.3,.57));
                float bleach = .45*ridges+.23*fibre+.32*mottling;
                colour = lerp(half3(.072,.037,.023),half3(.408,.222,.103),smoothstep(.19,.83,bleach));
                colour *= band==8 ? 1.29 : (band==9 ? .71 : 1);
                float moss = smoothstep(.59,.78,mottling+.10*grains) * smoothstep(1.5,4,p.y);
                colour = lerp(colour,half3(.144,.166,.074),moss);
                colour *= .69 + .31*smoothstep(.0,1.43,p.y);
            }
            else
            {
                colour = half3(.258,.144,.063);
                if (band==11) colour=half3(.505,.327,.146);
                if (band==12) colour=half3(.112,.067,.039);
                if (band==13) colour=half3(.047,.102,.056);
                if (band==14) colour=half3(.161,.219,.095);
                colour *= uv.y*(.46+.76*mottling+.28*grains);
                if (band>=15)
                {
                    float tip=1-smoothstep(.04,.68,uv.y);
                    colour = lerp(half3(.013,.083,.061),half3(.134,.56,.399),tip);
                    s.emission=half3(.061,.32,.201)*tip;
                    if(band==17) s.emission=half3(.55,.82,.427);
                    s.smoothness=.36;
                }
            }
            s.albedo = colour;
        }

        // Keep URP's stock GI, shadowing and deferred packing for both passes.
        #define InitializeStandardLitSurfaceData(coords, data) ShoreSurface(coords, input.positionWS, data)
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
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
            ENDHLSL
        }
        Pass
        {
            Name "GBuffer"
            Tags { "LightMode"="UniversalGBuffer" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex LitGBufferPassVertex
            #pragma fragment LitGBufferPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _RENDER_PASS_ENABLED
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitGBufferPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
