Shader "Titan/Film/Carving"
{
    Properties { _Flash("Heat",Float)=0 _Anger("Frown",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Flash, _Anger;
            CBUFFER_END
            struct Attr {float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Data {float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:TEXCOORD2; float3 local:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO};
            Data Vert(Attr v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Data o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float brow=1-smoothstep(.08,.47,abs(v.p.y-4));
                brow*=smoothstep(1.62,2.1,-v.p.z)*(1-smoothstep(1.62,2,abs(v.p.x)));
                v.p.y+=brow*_Anger*(.162*abs(v.p.x)-.235);
                o.w=TransformObjectToWorld(v.p); o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n); o.c=v.c; o.local=v.p;
                return o;
            }
            float hash31(float3 q)
            {
                q=frac(q*.1031); q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float vein(float3 p)
            {
                float3 d=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash31(d),hash31(d+float3(1,0,0)),f.x),
                    lerp(hash31(d+float3(0,1,0)),hash31(d+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(hash31(d+float3(0,0,1)),hash31(d+float3(1,0,1)),f.x),
                    lerp(hash31(d+float3(0,1,1)),hash31(d+1),f.x),f.y),f.z);
            }
            float4 _TitanFire,_FilmFlame;
            float _AtaTwilight,_AtaCrack;
            half4 Frag(Data i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                LODFadeCrossFade(i.p);
                float3 n=normalize(i.n), viewDir=GetWorldSpaceNormalizeViewDir(i.w);
                float3 q=i.local;
                float coarse=vein(q*1.67),fine=vein(q*12.7),pore=vein(q*65);
                float fault=abs(vein(q*.92+.21*coarse+.032*fine)-.51);
                float faultMask=1-smoothstep(.002,.012+fwidth(fault),fault);
                float groove=1-.085*faultMask-.22*smoothstep(.72,.93,pore);
                float grain=coarse*.52+fine*.33+pore*.29;
                float3 rock=i.c.rgb*(.69+.58*grain)*groove;
                Light key=GetMainLight(TransformWorldToShadowCoord(i.w));
                n*=dot(n,viewDir)<0?-1:1;
                float rim=pow(1-saturate(dot(viewDir,n)),3);
                float fill=saturate(dot(n,normalize(float3(-.72,.44,-.68))));
                float mainLight=saturate(dot(n,key.direction))*key.shadowAttenuation;
                float3 col=rock*(float3(.36,.39,.45)+float3(.71,.58,.44)*fill+.48*key.color*mainLight);
                col+=rim*float3(.33,.19,.09)*(.19+mainLight);
                col+=.087*pow(saturate(dot(reflect(-viewDir,n),key.direction)),12+31*fine);
                if(i.c.a>.9) col+=i.c.rgb*(1.9+.43*sin(_Time.y*6));
                if(i.c.a>.4 && i.c.a<.8) col+=float3(.54,.32,.11)*pow(saturate(dot(reflect(-viewDir,n),normalize(float3(.55,.69,-.47)))),12);
                col=lerp(col,col*float3(.74,.82,1.08)+float3(.09,.39,.53)*rim*(.45+.53*n.y),_AtaTwilight);
                col+=float3(.89,.24,.05)*_AtaCrack*saturate(1-i.w.y*.074)*saturate(.53-.46*n.y);
                float3 flame=_TitanFire.xyz-i.w;
                float3 bolt=_FilmFlame.xyz-i.w;
                float heat=_TitanFire.w/(1+.24*dot(flame,flame))+_FilmFlame.w/(1+.53*dot(bolt,bolt));
                col+=float3(1,.32,.052)*(rock+.043)*min(3,heat);
                col+=float3(.058,.184,.236)*rim*saturate(-n.x+.19);
                col=lerp(col,float3(.153,.138,.26),.17*smoothstep(31,83,distance(i.w,GetCameraPositionWS())));
                return half4(col+float3(1,.27,.03)*_Flash,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
