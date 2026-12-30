Shader "Altaius/Demo02/Opening binding"
{
    Properties
    {
        [MainColor] _BaseColor("Leather", Color)=(.12,.13,.19,1)
        _Grain("Pebble",Range(0,1))=.79
        _Wax("Edge wax",Range(0,2))=1
        _Grip("Contact",Range(0,1))=.84
        [HideInInspector]_Cull("Cull",Float)=2
        [HideInInspector]_Cutoff("Cutoff",Float)=.5
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Name "Calfskin"
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Grain,_Wax,_Grip,_Cull,_Cutoff;
            CBUFFER_END
            struct varyings {float4 pos:SV_POSITION; float3 leatherMM:TEXCOORD0;float3 normal:TEXCOORD1;float3 world:TEXCOORD2;};
            varyings vert(float3 p:POSITION,float3 n:NORMAL)
            {
                varyings o;
                o.leatherMM=p*1000;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                return o;
            }
            float hash(float2 p)
            {
                float3 cell=frac(p.xyx*float3(.1317,.1729,.1299));
                cell+=dot(cell,cell.yzx+37.64);
                return frac((cell.x+cell.y)*cell.z);
            }
            float rough(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y)-.5;
            }
            float contact(float2 p,float2 a,float2 b,float r)
            {
                float2 q=p-a,e=b-a;
                float d=length(q-e*saturate(dot(q,e)/dot(e,e)))/r;
                return 1-smoothstep(.58,1.42,d);
            }
            half4 frag(varyings i):SV_Target
            {
                float3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.world);
                float2 p=i.leatherMM.xy+i.leatherMM.z*float2(.43,.67);
                float fade=1.-smoothstep(.65,2.6,length(fwidth(p)));
                float grain=rough(p*.25)+fade*(rough(p*.58)*.92+rough(p*.89)*.63);
                float raised=1.-smoothstep(.2,4.,min(133.5-abs(i.leatherMM.x),169.-abs(i.leatherMM.y)));
                float3 lightDir=TransformViewToWorldDir(normalize(float3(.65,.74,.23)),true);
                float facing=saturate(dot(n,v));
                float sheen=pow(1.-facing,2.6)*.55+.056*pow(saturate(dot(n,normalize(v+lightDir))),5.);
                float3 pigment=_BaseColor.rgb;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    pigment*=pigment;
                #endif
                float3 tone=pigment*(1.1+.46*rough(p*.046)+_Grain*.71*grain);
                float2 q=i.leatherMM.xy;
                float hold=max(contact(q,float2(123,-57),float2(-131,4),41),
                               contact(q,float2(-143,-134),float2(9,-133),42));
                // Short shadows at the individual pads, expressed on the cover in mm.
                float lower=max(contact(q,float2(-77,-109),float2(-16,-117),13),
                                contact(q,float2(-71,-131),float2(-6,-137),14));
                lower=max(lower,contact(q,float2(-80,-149),float2(-12,-156),13));
                float upper=max(contact(q,float2(-131,41),float2(-84,19),24),
                                contact(q,float2(-128,-22),float2(-64,-9),26));
                hold=max(hold,1.32*max(upper,lower));
                float bookmark=contact(q,float2(74,168),float2(76,95),18);
                float shadow=1.-_Grip*saturate(.85*hold+.74*bookmark)*smoothstep(0,14,i.leatherMM.z);
                float sun=saturate(dot(lightDir,n)*.65+.35);
                float3 shine=float3(1,.70,.49)*_Wax*(sheen*(.39+.57*grain)+raised*.079)*sun;
                Light key=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 lit=tone*(max(SampleSH(n),0.)+.43+key.color*saturate(dot(n,key.direction))*key.shadowAttenuation);
                lit=(lit+shine)*shadow*GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    lit=sqrt(max(0.,lit));
                #endif
                return half4(lit,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

