Shader "Titan/Battle/Peripheral"
{
 Properties { _Pulse("Pulse",Float)=0 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20"}
  ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   float _Pulse;
   struct A{float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct B{float4 pos:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO};
   B Vert(A v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    B o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=float4(v.p.xy*2,0,1);return o;
   }
   half4 Frag(B i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=GetNormalizedScreenSpaceUV(i.pos);
    float2 q=uv-.5;
    float w=smoothstep(.33,.51,abs(q.x))*abs(_Pulse);
    float flicker=sin(130*q.y+20*q.x+_Time.y*26);
    half3 c=SampleSceneColor(saturate(uv+float2(.009*_Pulse*w,.002*flicker*w)));
    return half4(c+half3(.24,.15,.046)*saturate(flicker),.44*w);
   }
   ENDHLSL
  }
 }
}
