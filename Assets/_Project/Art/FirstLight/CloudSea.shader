Shader "Titan/CloudSea"
{
    Properties { _Noise("Clouds",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct Input { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 clip:SV_POSITION; float3 w:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=TransformObjectToWorld(v.p.xyz);
                o.clip=TransformWorldToHClip(o.w);
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.w.xz*.011+float2(_Time.y*.0014,i.w.y*.063);
                float n=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,uv).r;
                float f=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,uv*3.1+n*.19).r;
                float m=.73*n+.27*f;
                float3 view=normalize(i.w-GetCameraPositionWS());
                float edge=pow(saturate(view.z),4);
                half3 col=lerp(half3(.145,.199,.39),half3(.82,.753,.72),smoothstep(.32,.68,m));
                col+=half3(.19,.084,.013)*edge;
                float alpha=i.w.y<-30?1:smoothstep(.35,.68,m)*.79;
                return half4(col,alpha*(1-smoothstep(145,232,length(i.w.xz))));
            }
            ENDHLSL
        }
    }
}
