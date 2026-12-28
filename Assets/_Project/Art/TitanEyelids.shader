// Assign to one dedicated XR camera child quad in front of both eyes.
// Mesh UV0 must span [0,1]x[0,1]. Disable its renderer at full openness.
Shader "Titan/Awakening/Eyelids"
{
    Properties
    {
        _Open("Openness", Range(0,1)) = 0
        _Softness("Lid softness", Range(0.005,0.2)) = 0.095
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay+80" "RenderType"="Transparent" }
        Pass
        {
            Name "Eyelids"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Open;
                float _Softness;
            CBUFFER_END
            struct VIn
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct VOut
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            VOut Vert(VIn input)
            {
                VOut output = (VOut)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = float4(input.uv*2.0-1.0, 0.5, 1.0);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(VOut input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.uv * 2.0 - 1.0;
                // Both eyes share a soft curved opening. Black fully covers the first frame.
                float d = abs(p.y+.052*p.x*(1-abs(p.y))) + .18*p.x*p.x;
                float w = max(_Softness, 0.005);
                float edge = lerp(-w, 1.18 + w, saturate(_Open));
                return half4(0, 0, 0, smoothstep(edge-w, edge+w, d));
            }
            ENDHLSL
        }
    }
}
