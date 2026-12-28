Shader "Titan/Battle/Flipbook"
{
 Properties { _MainTex("Atlas",2D)="white"{} }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   struct A{float3 pos:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct B{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
   B Vert(A v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    B o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=TransformObjectToHClip(v.pos);o.uv=v.uv;o.color=v.color;
    return o;
   }
   half4 Frag(B i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    c.rgb*=1.24+2.9*smoothstep(.35,.91,c.r);
    return c*i.color;
   }
   ENDHLSL
  }
 }
}
