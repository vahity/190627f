Shader "Titan/Awakening/Meadow"
{
    Properties
    {
        [Toggle(_BLADES)] _Blades("Rooted vegetation",Float)=0
        [Toggle(_FLOWERS)] _Flowers("Blossoms",Float)=0
        [Toggle(_CANOPY)] _Canopy("Canopy",Float)=0
        [Toggle(_GROUND)] _Ground("Ground",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_vertex _BLADES
            #pragma shader_feature_local_vertex _FLOWERS
            #pragma shader_feature_local_vertex _CANOPY
            #pragma shader_feature_local_vertex _GROUND
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _TitanReturnWave;
            struct Input {
                float4 position:POSITION;
                float4 color:COLOR;
                float2 data:TEXCOORD0;
                float2 root:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output { float4 clip:SV_POSITION; half3 color:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            float ground(float2 p)
            {
                return smoothstep(1,14,length(p))*(.44*sin(dot(p,float2(.32,.16)))+.32*cos(dot(p,float2(-.13,.37)))+.19*sin(dot(p,float2(.61,-.18))));
            }
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=TransformObjectToWorld(v.position.xyz);
                float3 col=v.color.rgb;
                float t=_Time.y;
                float2 xz=p.xz;
                #if defined(_BLADES)
                xz=TransformObjectToWorld(float3(v.root.x,0,v.root.y)).xz;
                p.y+=ground(xz);
                #endif
                float facing=dot(xz,float2(.34,-.94));
                float billow=sin(facing*1.39-t*2.02+1.12*sin(xz.x*.82+xz.y*.46+t*.5));
                float broad=.5+.5*billow;
                float pattern=sin(xz.x*.68+xz.y*.39)+cos(xz.y*1.07-.56*xz.x);
                #if defined(_BLADES)
                    float bend=v.data.x*v.data.x;
                    float flutter=.22*sin(dot(xz,float2(3.2,1.8))+v.data.y*3+t*3.1);
                    p.xz+=bend*float2(.038+.029*billow+.03*flutter,-.056-.062*billow-.05*flutter);
                    p.y-=bend*(.023*billow+.016*flutter);
                    #if !defined(_FLOWERS)
                        float silver=saturate((broad-.4)*1.25+.13*pattern+v.data.y*.25);
                        col=lerp(col,half3(.82,.80,.95),silver*v.data.x*.34);
                        col*=lerp(half3(.34,.41,.42),half3(.92,.9,.82),v.data.x);
                        col*=lerp(half3(.76,.94,.86),half3(1,.82,.96),.5+.25*pattern);
                        float clump=smoothstep(-1.6,1.45,pattern+.53*sin(dot(xz,float2(2.4,-1.7))));
                        p.y-=v.data.x*(.085*(1-clump)+.092*(1-smoothstep(.22,1.8,abs(xz.x+.14*xz.y))));
                        p.y-=.24*(1-smoothstep(.65,1.15,length(xz-float2(3.24,4.72))));
                    #endif
                #endif
                #if defined(_GROUND) || defined(_BLADES)
                    float sunstripe=exp2(-abs(xz.x+xz.y*.07)*1.02)*smoothstep(0,7,xz.y);
                    float wave=1-smoothstep(.1,2.4,abs(facing-_TitanReturnWave));
                    col*=.94+.115*pattern+.13*broad;
                    col+=half3(.21,.125,.061)*sunstripe*(.6+broad*.65);
                    col=lerp(col,half3(1.24,1.18,1.5),wave*.6);
                    float2 foot=xz-float2(3.24,4.72);
                    float2 axis=float2(.78,.626);
                    float strip=length(foot-axis*clamp(dot(axis,foot),0,7));
                    col*=1-.56*(1-smoothstep(.38,1.12,strip));
                    col*=1-.64*(1-smoothstep(.46,1.28,length(xz-float2(1.48,7.6))));
                #else
                    float notch=smoothstep(.55,.94,dot(normalize(float2(xz.x,xz.y)),normalize(float2(-.071,1))));
                    p.y-=notch*max(0,p.y+2.7);
                #endif
                #if defined(_CANOPY)
                    p.xz+=v.data.x*.083*float2(sin(t*1.36+p.y*.89),sin(t*1.1+p.x*.72));
                #endif
                float r=length(p.xz);
                float sunward=saturate(dot(normalize(float3(p.x,.02,p.z)),normalize(float3(-.071,0,1))));
                float3 haze=lerp(float3(.68,.53,.84),float3(1.05,.709,.55),pow(sunward,6));
                float mist=1-exp2(-.00064*r*r);
                mist=max(mist,(.9+.08*billow)*smoothstep(15,32,r)*(1-smoothstep(-.6,3,p.y)));
                col=lerp(col,haze,mist*.93);
                col=lerp(col,float3(.86,.64,.78),smoothstep(46,66,r));
                o.color=col;
                o.clip=TransformWorldToHClip(p);
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(i.color,1);
            }
            ENDHLSL
        }
    }
}
