Shader "SporeSlop/Brook"
{
    Properties
    {
        _Chop("Ripple slopes and height",2D) = "gray" {}
        _Stream("Left and right travel, split, wakes",Vector) = (0,0,.38,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "MarineLayer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _Stream;
            float4 _Rings[8];

            struct Output
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 course : TEXCOORD1;
            };

            Output Vert(float3 vertex : POSITION, float2 uv : TEXCOORD0, float2 bank : TEXCOORD1)
            {
                Output o;
                float3 p = TransformObjectToWorld(vertex);
                p.y += .011*sin(8*p.z+2*p.x-4*_Time.y)*saturate(bank.x*4);
                o.positionCS = TransformWorldToHClip(p);
                o.course = float4(uv, bank);
                o.world = p;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float3 p = i.world;
                float3 ray = p - _WorldSpaceCameraPos;
                float3 v = normalize(-ray);
                float t = _Time.y;
                float m = i.course.z;
                float arm = i.course.w;
                float depth = smoothstep(0,.82,m)*(1-smoothstep(20.3,22.94,p.z));
                // Cross-fade two moving samples. Interpolating their clocks instead
                // would stretch the streaks at the fork as the run gets longer.
                float2 a = float2(i.course.x, p.z-(_Stream.x+_Stream.y)*.5);
                float2 b = float2(i.course.y, p.z-(arm<0?_Stream.x:_Stream.y));
                float3 chop = Chop(p.xz*.39 + float2(.031,-.088)*t);
                float2 drift = (chop.rg-.5)*.043;
                float3 r = lerp(Chop(a*float2(.85,.18)+drift),Chop(b*float2(.85,.18)+drift),abs(arm));
                float3 n = normalize(float3((r.r-.5)*.48,1,(chop.g-.5)*.32));
                float tint = .68+.26*chop.b+.36*r.b;
                half3 col = lerp(half3(.19,.514,.384),half3(.022,.243,.246),depth)*tint;
                float rim = pow(1-saturate(dot(v,n)),3);
                float3 sun = _MainLightPosition.xyz;
                float light = GetMainLight(TransformWorldToShadowCoord(p)).shadowAttenuation;
                col = lerp(col,Horizon(dot(-v,sun)),.12+.55*rim);
                col += pow(saturate(dot(n,normalize(sun+v))),355)*half3(1,.79,.51)*light;
                // The livelier arm carries more broken lines of foam. Show the
                // choice at the fork, before a prop has passed the spit.
                float channel = saturate(.5 + .90 * _Stream.z * arm);
                float moving = 1-smoothstep(20.3,22.65,p.z);
                float active = moving * smoothstep(.12,.72,m);
                float froth = smoothstep(.66,.84,r.b+.13*(chop.g-.5))
                    * lerp(.13, .32+.79*channel, moving);
                // The first bend is upstream of the bar. Carry a broken seam
                // of foam towards the same opening as IslandBrook.Current.
                float turn = clamp(2.7*_Stream.z,-1,1);
                float approach = smoothstep(11.5,13.8,p.z)*(1-smoothstep(14.4,16.75,p.z));
                float lane = lerp(a.x,b.x,abs(arm)) - .58*turn*approach;
                float2 ribbon = float2(lane*.96, b.y*.22);
                float threads = Chop(ribbon + .15*(chop.rg-.5)).b;
                float stripe = smoothstep(.51,.68,threads+.18*(r.b-.5));
                float seam = 1-smoothstep(.10,.51,abs(lane+.27*(chop.r-.5)));
                float lead = seam*approach*abs(turn)*saturate(1+turn*arm);
                froth += active*(stripe*abs(arm)*channel*channel*.68
                    + lead*smoothstep(.34,.62,r.b+.21*(chop.g-.5))*.90);
                froth += (1-smoothstep(.02,.23,m+.17*(chop.b-.5)))*smoothstep(.24,.62,r.b);
                [loop] for (int j=0; j<(int)_Stream.w; j++)
                {
                    float2 d = p.xz-_Rings[j].xy;
                    d.y = min(d.y,d.y*.65);
                    float dist = length(d)-_Rings[j].z;
                    float band = abs(frac(dist*2.7-t*1.35+.24*(chop.b-.5))-.5);
                    froth += (1-smoothstep(.012,.13,band))*(1-smoothstep(.0,.73,abs(dist)))*.78;
                }
                col = lerp(col,half3(.77,.954,.868),saturate(froth))*(.61+.39*light);
                float alpha = saturate(.28+.35*depth+.29*rim+.59*froth)*smoothstep(-.05,.08,m);
                return half4(MarineLayer(col,-v,length(ray),p.y),alpha);
            }
            ENDHLSL
        }
    }
}
