Shader "Titan/Ember"
{
    Properties { _Char("Scorch",Float)=0
        _Tint("Tint",Color)=(1,.25,.03,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Char;
            CBUFFER_END
            struct V { float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 ray:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(V v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                O o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip=TransformObjectToHClip(v.p);
                o.p=v.p;
                o.ray=TransformWorldToObject(GetCameraPositionWS())-v.p;
                return o;
            }
            half4 Frag(O i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t=_Time.y*6;
                if(_Char>.5)
                {
                    float2 xy=i.p.xy;
                    float ragged=.053*sin(xy.x*42+sin(xy.y*61)*1.8)+.036*sin(xy.y*37+xy.x*29);
                    float d=length(xy)+ragged;
                    float cinder=saturate(1-abs(d-.26)*19)*saturate(.31+ragged*5);
                    return half4(half3(.053,.015,.006)+half3(.59,.115,.014)*cinder,.83*(1-smoothstep(.15,.43,d)));
                }
                float3 n=normalize(i.p);
                float k=saturate(dot(n,normalize(i.ray)));
                float turbulence=sin(dot(n,float3(13,17,5))+t+sin(n.y*12-t))+sin(dot(n,float3(-9,7,13))-t);
                float v=saturate(k*k*k+.088*turbulence);
                float heat=smoothstep(.49,.97,v);
                return half4(lerp(_Tint.rgb*2.7,half3(5,3.8,1.37),heat),_Tint.a*saturate(v*v*2.35));
            }
            ENDHLSL
        }
    }
}
