Shader "Titan/Film/Travertine"
{
 Properties {
  _MainTex("UV0",2D)="white"{}
  _Tint("Mineral",Color)=(1,1,1,1)
  _Finish("Surface",Float)=0
  [HideInInspector]_Cull("Cull",Float)=0
 }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Cull Off
 Pass {
 HLSLPROGRAM
 #pragma target 4.5
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;
 float _Finish;
 CBUFFER_END
 float4 _TitanFire,_FilmFlame; float _AtaTwilight,_AtaSign,_AtaCrack;
 struct V { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct O {float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
 O Vert(V i){
  UNITY_SETUP_INSTANCE_ID(i);
  O o; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.w=TransformObjectToWorld(i.v.xyz);o.p=TransformWorldToHClip(o.w);
  o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;return o;
 }
 half4 Frag(O i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.w);
  n*=dot(v,n)<0?-1:1;
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
  float3 tex=_Tint.rgb*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
  float d=distance(i.w,GetCameraPositionWS());
  float3 c=tex*(.32+.38*SampleSH(n)+.14*n.y+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation*.72);
  if(_Finish<.5){
    float stratum=i.w.y*27+sin(i.w.x*3+i.w.z*6)+.6*sin(i.w.x*11);
    float grain=frac(dot(frac(floor(i.w*50)*.1351),float3(43.1,28.17,33.4)));
    c*=1+.066*sin(stratum)+.12*(grain-.5)*saturate(1-d/26);
  }
  else if(_Finish<2.5){
    float3 r=reflect(-v,n);
    float3 reflection=lerp(float3(.29,.19,.15),float3(.12,.34,.61),smoothstep(-.4,.4,r.y));
    reflection=lerp(reflection,GlossyEnvironmentReflection(r,i.w,.23,1,GetNormalizedScreenSpaceUV(i.p),true),.53);
    reflection+=.43*pow(saturate(dot(r,sun.direction)),55);
    if(_Finish>1.5){
      float glow=smoothstep(.33,.86,max(tex.g,tex.r));
      float window=smoothstep(5.2,5.37,i.w.y);
      c=lerp(tex*(.86+.72*glow*_AtaSign)+.07*reflection,tex*.43+.33*reflection,window);
    }else c=lerp(c,reflection,.46+.43*pow(1-saturate(dot(v,n)),3));
  }
  else if(_Finish<3.5)c+=tex*.27;
  else c=lerp(c,float3(3.4,.72,.035),_AtaCrack);
  if(i.w.y>.17 && i.w.y<.24 && n.y>.8){
    float2 tree=abs(i.w.xz-float2(-3.24,75.19));
    float pit=max(tree.x*.78,tree.y);
    c=lerp(c,lerp(float3(.063,.036,.023),float3(.185,.144,.095),smoothstep(.31,.345,pit)),1-smoothstep(.376,.39,pit));
  }
  c+=float3(.95,.29,.05)*_AtaCrack/(1+dot(i.w-float3(0,0,77),i.w-float3(0,0,77))*.24);
  float3 heat=_TitanFire.xyz-i.w, flame=_FilmFlame.xyz-i.w;
  c+=tex*float3(1,.3,.04)*(_TitanFire.w/(1+dot(heat,heat)) + _FilmFlame.w/(1+dot(flame,flame)));
  return half4(lerp(c,lerp(float3(.34,.37,.52),float3(.19,.13,.33),_AtaTwilight),min(.68,.000038*d*d)),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
