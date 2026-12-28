Shader "Titan/Film/Fescue"
{
 SubShader
 {
  Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_Trampled); SAMPLER(sampler_Trampled);
  float4 _FilmWind,_FilmFlame,_TitanFire;
  struct Plant {float4 p:POSITION;float3 n:NORMAL;float4 data:TEXCOORD0;half4 tint:COLOR;};
  struct Vary {float4 clip:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;half4 c:COLOR;};
  Vary PlantVertex(Plant i)
  {
    Vary o;
    float3 w=i.p.xyz;
    float2 root=i.data.xy;
    float f=i.data.z;
    float2 delta=root-_FilmWind.xz;
    float distance2=dot(delta,delta);
    float gust=sin(dot(root,float2(.92,.44))+_FilmWind.w*2)+.32*sin(root.x*3.5+_FilmWind.w*4);
    float cut=SAMPLE_TEXTURE2D_LOD(_Trampled,sampler_Trampled,root/176+.5,0).r;
    float level=1-smoothstep(18+i.data.w*9,34+i.data.w*16,distance(GetCameraPositionWS(),w));
    w.y-=.91*max(1-level,cut);
    w.xz+=f*f*(float2(.073,.021)*gust+.46*delta*saturate(1-distance2)*saturate(1-abs(_FilmWind.y-w.y)));
    o.clip=TransformWorldToHClip(w);
    o.w=w;o.n=i.n;o.c=i.tint;return o;
  }
  half4 Depth(Vary i):SV_Target{return 0;}
  ENDHLSL
  Pass {
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex PlantVertex
   #pragma fragment PlantColor
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 PlantColor(Vary i):SV_Target
   {
    Light key=GetMainLight(TransformWorldToShadowCoord(i.w));
    float nd=.31+.44*abs(dot(key.direction,normalize(i.n)));
    float forward=pow(saturate(dot(-GetWorldSpaceNormalizeViewDir(i.w),key.direction)),5);
    float3 c=i.c.rgb*(float3(.27,.34,.45)+key.color*key.shadowAttenuation*(nd+forward*float3(1,.74,.19)));
    float3 r=_FilmFlame.xyz-i.w,b=_TitanFire.xyz-i.w;
    c+=i.c.rgb*float3(1,.41,.13)*(_FilmFlame.w/(1+dot(r,r))+_TitanFire.w/(1+dot(b,b)));
    return half4(c,1);
   }
   ENDHLSL
  }
  Pass {
   Tags {"LightMode"="ShadowCaster"} ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex PlantVertex
   #pragma fragment Depth
   ENDHLSL
  }
  Pass {
   Tags {"LightMode"="DepthOnly"} ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex PlantVertex
   #pragma fragment Depth
   ENDHLSL
  }
 }
}
