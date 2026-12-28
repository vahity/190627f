Shader "Titan/Film/Grit"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attr {float3 p:POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Data {float4 p:SV_POSITION; float2 q:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
            Data vert(Attr v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Data o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=TransformObjectToHClip(v.p); o.q=v.uv*2-1; o.col=v.col; return o;
            }
            half4 frag(Data i):SV_Target
            {
                float2 p=i.q;
                float r=dot(p,p)+.08*sin(p.x*11+sin(7*p.y))*sin(13*p.y);
                return half4(i.col.rgb*lerp(half3(.7,.57,.72),half3(1.4,1.12,.96),saturate(.58+p.y*.46)), i.col.a*(1-smoothstep(.04,1,r)));
            }
            ENDHLSL
        }
    }
}
