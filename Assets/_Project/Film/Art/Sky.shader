Shader "Titan/Film/Sky"
{
    Properties { _Noise("Cloud banks", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct Input { float4 position:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 clip:SV_POSITION; float3 ray:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip = TransformObjectToHClip(v.position.xyz);
                o.ray = v.position.xyz;
                return o;
            }
            float _AtaTwilight;
            float noise(float2 p) { return SAMPLE_TEXTURE2D(_Noise,sampler_Noise,p).r; }
            half4 Frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d=normalize(i.ray);
                float3 sun=normalize(float3(-3.1,6.35,43));
                float a=length(d-sun);
                float h=saturate(d.y);
                half3 col=lerp(half3(.91,.58,.305),half3(.107,.239,.468),smoothstep(.0,.48,h));
                col=lerp(col,half3(.018,.054,.168),smoothstep(.25,.97,h));
                col+=half3(.16,.095,.07)*exp2(-abs(h-.15)*14);
                float2 p=d.xz/(h+.082) * float2(.088,.13);
                p.x += _Time.y*.00097;
                float2 q=d.xy*float2(.45,1.3)+d.zy*.21;
                float wisps=noise(p*.66+float2(0,.14));
                float n=noise(p+.045*wisps);
                float f=noise(p*2.7+float2(.31,.17));
                float density=n*.60+f*.23+wisps*.12+.05*noise(p*10.1);
                float cloud=smoothstep(.463,.565,density)*smoothstep(.043,.165,h);
                float rim=saturate(1.0-(density-.47)*7);
                half3 overcast=lerp(half3(.255,.295,.496),half3(.99,.684,.408),rim);
                col=lerp(col,overcast,cloud*.86);
                col+=half3(.26,.17,.13)*smoothstep(.54,.76,noise(q))*smoothstep(.04,.32,h);
                col=lerp(col,half3(1,.497,.26),.48*exp2(-4.4*a));
                col+=half3(.58,.34,.12)*exp2(-9*a)+half3(.43,.36,.19)*exp2(-26*a);
                col+=half3(2.1,1.9,1.8)*(1-smoothstep(.031,.033,a));
                float3 moon=normalize(float3(-.26,.46,-1));
                float m=length(d-moon);
                float shade=length(d-normalize(moon+float3(-.038,.033,.004)));
                float edge=(1-smoothstep(.102,.104,m))*smoothstep(.099,.101,shade);
                col=lerp(col,half3(1,.94,.88),edge*.66*(1-cloud*.54));
                col+=half3(.10,.09,.15)*exp2(-12*m);
                col=lerp(half3(.26,.343,.575),col,smoothstep(-.13,.026,d.y));
                float3 world=normalize(float3(.51,.43,1));
                float disk=length(d-world)/.183;
                float limb=sqrt(saturate(1-disk*disk));
                float bands=noise(float2(d.x*.38,(d.y-.29*d.x+.008*n)*3.1));
                float3 planet=lerp(float3(.057,.066,.19),float3(.46,.79,.92),
                    saturate((world.x-d.x)*3+.6*limb+.46*bands-.38));
                planet+=float3(.36,.44,.57)*exp2(-limb*6);
                float3 twilight=lerp(float3(.49,.26,.38),float3(.031,.023,.12),smoothstep(0,.72,h));
                twilight+=float3(.14,.22,.33)*exp2(-4*abs(disk-1));
                twilight=lerp(twilight,lerp(float3(.115,.087,.24),float3(.54,.44,.68),rim),cloud*.83);
                twilight+=float3(.59,.43,.29)*exp2(-6*a);
                float rays=noise(float2((d.x-.87*d.y)*1.6,.41+_Time.y*.0003));
                twilight+=float3(.097,.107,.144)*smoothstep(.43,.71,rays)*(1-cloud)*smoothstep(.0,.28,h);
                col=lerp(col,twilight,_AtaTwilight);
                col=lerp(col,planet,(.47+.5*_AtaTwilight)*(1-smoothstep(.99,1,disk))*(1-cloud*.79));
                float streak=noise(float2((d.x+.36*d.y)*1.47,_Time.y*.00018+.7));
                col+=float3(.29,.187,.084)*(1-cloud)*exp2(-2.39*a)*smoothstep(.45,.69,streak)*(1-_AtaTwilight);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
