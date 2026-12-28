Shader "Titan/Film/Dawn"
{
    Properties { _Noise("Clouds",2D)="white"{} _Strata("Loam and flagstone",2D)="gray"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma target 3.5
            // URP 17.7 DistanceFog needs VertexPositionInputs before lighting includes.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Strata); SAMPLER(sampler_Strata);
            float4 _TitanFire,_FilmFlame,_FilmWind;
            struct GardenVertex {float4 p:POSITION; float3 n:NORMAL; float3 uv:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct O {float4 clip:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float3 uv:TEXCOORD2; half3 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
            O Vert(GardenVertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                O o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w=TransformObjectToWorld(v.p.xyz);
                float k=v.uv.z;
                if(k>.5 && k<2.5)
                {
                    float wind=sin(dot(w.xz,float2(.8,1.3))+2*_Time.y)+.3*sin(1.7*w.x-3*_Time.y);
                    float fade=k<1.5?smoothstep(7,19,length(GetCameraPositionWS()-w)):0;
                    wind+=.8*sin(w.z*.36+w.x*.24+_FilmWind.w*1.9);
                    w.xz+=float2(.055,.014)*wind*v.uv.y;
                    w.y+=(k<1.5?.046:.012)*v.uv.y*sin(w.x*2.7+w.z*1.6);
                    w.y-=fade*v.uv.y*.39;
                }
                o.clip=TransformWorldToHClip(w);
                o.w=w;
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.col.rgb;
                o.uv=v.uv;
                return o;
            }
            float _AtaTwilight,_AtaCrack;
            half4 Frag(O i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p=i.w;
                float2 uv=i.uv.xy;
                float k=i.uv.z;
                float3 N=normalize(i.n);
                float3 V=GetWorldSpaceNormalizeViewDir(p);
                half3 baseCol=i.c;
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                float a=saturate(sun.shadowAttenuation);
                float3 L=sun.direction;
                float ndl=saturate(dot(L,N));
                float d=distance(GetCameraPositionWS(),p);
                float2 coord=p.xz+float2(.39,.73)*p.y;
                float pattern=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,coord*.098).r;
                if(k>1.5 && k<2.5)
                {
                    float ridge=abs(uv.x*2-1);
                    clip(.90-.65*uv.y-ridge+.22*sin(uv.y*53+ridge*4)+.32*(pattern-.5));
                }
                if(k>.5 && k<2.5)
                {
                    ndl=.18+.4*abs(dot(N,L))+.21*uv.y;
                    baseCol*=lerp(half3(.66,.68,.57),half3(1.11,1.08,.83),pattern)*(.76+.33*uv.y);
                }
                if(k>2.5 && k<3.5)
                {
                    float2 tile=frac(uv*float2(48,18));
                    float medallion=abs(abs(tile.x-.5)+abs(tile.y-.5)-.39);
                    float rim=1-smoothstep(.02,.04+fwidth(medallion),medallion);
                    baseCol=lerp(baseCol,half3(.91,.53,.127),.56*rim*(1-smoothstep(75,158,d)));
                    baseCol+=half3(.24,.18,.1)*pow(saturate(dot(normalize(V+L),N)),30);
                }
                if(k>3.5)
                {
                    float fine=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,coord*.83).r;
                    baseCol*=.50+.70*pattern+.36*fine;
                    if(k<4.5) baseCol*=.82+.24*smoothstep(.32,.68,frac(p.y*.82+.64*pattern));
                }
                if(k>4.5 && p.z>0 && p.z<72.5 && p.y>-.36)
                {
                    float lane=abs(p.x-1.6*sin(.095*p.z));
                    float2 tile=float2(lane/.64,p.z/.79);
                    tile.y+=.5*floor(tile.x);
                    float2 cell=abs(frac(tile)-.5);
                    float stone=1-smoothstep(.454,.486+fwidth(tile.y),max(cell.x,cell.y));
                    float inlay=1-smoothstep(.027,.047+fwidth(lane),abs(lane-1.48));
                    float3 marble=lerp(float3(.29,.199,.17),float3(.65,.53,.39),pattern)*(.76+.31*frac(sin(dot(floor(tile),float2(7.23,31.12)))*453.2));
                    baseCol=lerp(baseCol,lerp(marble,float3(.69,.41,.13),inlay),stone*(1-smoothstep(1.48,1.99,lane))*smoothstep(0,4,p.z));
                }
                float3 facets=SAMPLE_TEXTURE2D(_Strata,sampler_Strata,coord*.31).rgb;
                float macro=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,p.xz*.027+.19).r;
                if(k>4.5)
                {
                    float strip=abs(p.x-1.6*sin(.095*p.z));
                    float path=(1-smoothstep(1.48,2.58,strip+.44*(macro-.5)))*smoothstep(0,4,p.z);
                    float earth=lerp(facets.x,facets.y,path);
                    baseCol*=lerp(float3(.64,.74,.58),float3(1.21,1.08,.88),macro)*(.59+.77*earth);
                    baseCol+=float3(.091,.059,.03)*facets.b*(1-path);
                    ndl=saturate(ndl+.21*(earth-.5));
                }
                if(k>3.5 && k<4.5){
                    float grooves=SAMPLE_TEXTURE2D(_Strata,sampler_Strata,float2((p.x+p.z)*2,p.y*.073)).r;
                    baseCol*=.61+.82*grooves;
                }
                half3 irradiance=half3(.29,.335,.54)*(.76+.26*N.y)+sun.color*(.08+ndl)*a;
                half3 col=baseCol*irradiance;
                if(k>.5 && k<2.5)
                    col+=baseCol*half3(.9,.55,.13)*pow(saturate(dot(-V,L)),4)*uv.y*a;
                float3 torch=_FilmFlame.xyz-p;
                col+=half3(.98,.33,.06)*_FilmFlame.w*(baseCol+.09)/(1+dot(torch,torch));
                col+=baseCol*half3(.081,.154,.242)*saturate(-N.x);
                if(k>.5 && k<2.5)col+=baseCol*half3(1.15,.85,.32)*pow(saturate(dot(L,-V)),6)*a*uv.y;
                float3 fire=_TitanFire.xyz-p;
                col+=baseCol*half3(1,.33,.06)*_TitanFire.w/(1+dot(fire,fire)*.59);
                float haze=1-exp2(-.000081*d*d*(1+.34*saturate((8-p.y)*.125)));
                float low=1-smoothstep(-29,-4,p.y);
                half3 fog=lerp(half3(.207,.275,.51),half3(.866,.529,.273),pow(saturate(dot(-V,L)),6));
                fog=lerp(fog,half3(.246,.161,.39),_AtaTwilight);
                float beams=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,float2((p.x-.92*p.y)*.038,.38)).r;
                col+=_AtaTwilight*(half3(.135,.16,.28)*smoothstep(.48,.73,beams)*a+baseCol*half3(-.072,-.04,.046));
                float shaft=pow(saturate(dot(-V,L)),4)*smoothstep(.41,.69,beams);
                col=lerp(col,fog,min(.88,haze*.7));
                col+=half3(.19,.132,.075)*shaft*saturate(d*.032);
                col=lerp(col,half3(.41,.466,.695),low*.81);
                return half4(col,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
