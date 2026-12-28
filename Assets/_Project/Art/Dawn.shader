Shader "Titan/Dawn"
{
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
            struct Input { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 clip : SV_POSITION; float3 ray : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip = TransformObjectToHClip(v.position.xyz);
                o.ray = v.position.xyz;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.ray);
                float angle = length(d - normalize(float3(-.44,.32,1)));
                half3 sky = lerp(half3(.81,.63,.89),half3(.23,.36,.78),smoothstep(.0,.54,d.y));
                sky = lerp(sky,half3(.075,.105,.36),smoothstep(.36,1,d.y));
                sky = lerp(sky,half3(1,.58,.35), .68 * exp2(-4 * angle));
                sky += half3(1,.73,.45) * (.7 * exp2(-12 * angle) + 1 - smoothstep(.042,.044,angle));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
