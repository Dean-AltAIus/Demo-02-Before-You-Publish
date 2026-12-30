Shader "Altaius/Demo02/Worn flags" {
 Properties {
 [MainTexture]_BaseMap("Base map",2D)="white"{}
 [NoScaleOffset]_Strata("Limestone (linear RG normal, B mineral, A wear)",2D)="gray"{}
 [MainColor]_BaseColor("Bath stone",Color)=(.746,.687,.595,1)
 _Rows("Cut pattern",Vector)=(0,.5,0,.5)
 _Moss("Moss in joints",Range(0,1))=.88
 [ToggleUI] _Bed("Recessed bedding",Float)=0
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 // The opaque auxiliary passes use URP's own vertex and fragment paths.
 // Keep their material layout identical to the forward pass for SRP batching.
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST,_BaseColor,_Rows;
 float _Moss,_Bed;
 CBUFFER_END
 ENDHLSL
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_fog
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_Strata);SAMPLER(sampler_Strata);
 struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 tile:TEXCOORD2;half fog:TEXCOORD3;float4 aux:TEXCOORD4;float4 cut:TEXCOORD5;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 aux:COLOR){
 V o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);o.tile=uv;o.aux=aux;
 // Each cut has its own bedding plane. Derive the orientation and sample
 // position once per vertex from the two constant stone attributes.
 float3 pick=frac(aux.r*float3(7.37,3.13,12.51)+aux.g*float3(4.63,9.71,1.87));
 float tilt=(pick.x-.5)*1.46;
 sincos(tilt,o.cut.y,o.cut.x);
 o.cut.zw=pick.yz;
 o.n=TransformObjectToWorldNormal(n);o.fog=ComputeFogFactor(o.pos.z);return o;}
 float hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float noise(float2 p){float2 a=floor(p);float2 b=frac(p);b=b*b*(3.-2.*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
 float4 _CollegeShoes, _CollegeSoleEnds, _CollegeLift;
 float ground(float2 w,float2 heel,float2 toe,float2 weight){
     float2 axis=toe-heel;
     float t=clamp(dot(w-heel,axis)/max(dot(axis,axis),.0001),-.2,1.47);
     float2 delta=w-heel-axis*t;
     float r=dot(delta,delta);
     return lerp(weight.x,weight.y,saturate(t))*(.38*exp2(-r*348.)+.27*exp2(-r*44.));
 }
 half4 frag(V i):SV_Target{
     float2 w=i.ws.xz;
     float2 pixel=max(fwidth(w),.00025);
     float footprint=max(pixel.x,pixel.y);
     float seed=i.aux.r,hue=i.aux.g;
     float rim=saturate(i.aux.b);
     float joint=saturate(_Bed+rim*.36);
     // Each stone samples a different part of the quarry bed. A continuous
     // world-space projection keeps mineral scale stable through the bevel.
     // Compute derivatives before adding per-stone offsets at cut boundaries.
     float2 axis=i.cut.xy;
     float2 crossAxis=float2(-axis.y,axis.x);
     float scale=(.84+.32*i.cut.w)/1.85;
     float2 uv=scale*float2(dot(w,axis),dot(w,crossAxis))+i.cut.zw;
     float2 dx=ddx(w);
     float2 dy=ddy(w);
     float2 du=scale*float2(dot(dx,axis),dot(dx,crossAxis));
     float2 dv=scale*float2(dot(dy,axis),dot(dy,crossAxis));
     float4 rock=SAMPLE_TEXTURE2D_GRAD(_Strata,sampler_Strata,uv,du,dv);

     // A small secondary aggregate cuts across the bedding. It is filtered
     // on its own footprint, independent of camera distance and orientation.
     float2 across=float2(.6,.8);
     float2 along=float2(-.8,.6);
     float2 fineUV=float2(dot(w,across),dot(w,along))*2.03+i.cut.wz;
     float2 fineDx=float2(dot(dx,across),dot(dx,along))*2.03;
     float2 fineDy=float2(dot(dy,across),dot(dy,along))*2.03;
     float4 aggregate=SAMPLE_TEXTURE2D_GRAD(_Strata,sampler_Strata,fineUV,fineDx,fineDy);
     float mineral=rock.b-.4962;
     float wear=rock.a-.4992;
     float fines=aggregate.b-.4962;
     float recess=aggregate.a-.4992;
     float grain=clamp(.48*fines-.71*recess-.52*wear,-.50,.50);
     float pale=max(grain,0.);
     float pit=max(-grain,0.);

     // Moisture and moss continue across the original recessed bedding.
     float damp=noise(w*1.73+float2(34.2,11.5));
     float dampSoil=noise(w*float2(4.7,6.8));
     float2 rotated=float2(.8*w.x+.6*w.y,.8*w.y-.6*w.x);
     float nick=(noise(rotated*22.4)-.5)/(1.+1350.*footprint*footprint);

     // Transform the packed tangent normals back through both rotations.
     // Project onto the authored bevel instead of flattening its silhouette.
     float2 reliefXY=axis*(rock.r*2.-1.)+crossAxis*(rock.g*2.-1.);
     reliefXY+=.26*(across*(aggregate.r*2.-1.)+along*(aggregate.g*2.-1.));
     float3 delta=float3(reliefXY.x,0.,reliefXY.y);
     float influence=saturate(.94-.54*smoothstep(.004,.026,footprint));
     float3 surface=normalize(lerp(float3(0,1,0),i.n,influence));
     float3 n=normalize(surface+(delta-surface*dot(surface,delta))*(1.-.48*joint));
     float3 bed=lerp(float3(.813,.953,1.18),float3(1.027,1.004,.982),hue);
     float relief=.49*mineral-.93*wear+.165*fines-.19*recess+.072*nick;
     #if defined(UNITY_COLORSPACE_GAMMA)
         relief*=.53;
     #endif
     float3 base=_BaseColor.rgb*bed*(.668+.49*seed)*.832*clamp(1.+relief,.40,1.48);
     base*=1.035-.082*damp;
     base*=.973+.145*(dampSoil-.5);
     base*=1.+float3(-.045,-.012,.065)*mineral-float3(.035,.063,.096)*wear;

     // Broken bright lips follow the inset of the chip across each bevel.
     float2 toEdge=min(i.tile,1.-i.tile)*float2(1.52,1.);
     float edge=min(toEdge.x,toEdge.y);
     float abrasion=saturate(.47+.89*nick+.62*grain+.64*wear-.29*mineral+.52*(dampSoil-.5));
     float face=edge-.004-.042*abrasion*abrasion;
     float feather=max(.002,fwidth(face)*.68);
     float chip=(1.-smoothstep(-feather,feather,face))*(.34+.66*abrasion);
     float lipWidth=max(.0075,feather);
     float lip=(1.-smoothstep(0.,lipWidth,abs(face-.0035)))*(.0075/lipWidth);
     base*=1.+.13*rim+((.12+.23*abrasion)*lip-.39*chip)*(1.-_Bed);
     float crack=0;
     float2 tilePixel=fwidth(i.tile);
     if(seed>.866 && _Bed<.5){
        float2 q=i.tile;
        if(hue>.5)q.x=1.-q.x;
        q.y-=q.x*(.43+.48*hue)+.15+.19*(dampSoil-.5)+.068*nick+.024*grain;
        float width=max(.0014,.63*(tilePixel.y+tilePixel.x));
        crack=(1.-smoothstep(.0,width,abs(q.y)))*min(1.,.003/width)*(1.-smoothstep(.3,.9,q.x));
     }
     base*=1.-.52*crack;
     float3 mortar=float3(.251,.193,.13)*(1.08+.35*nick+.72*grain+.74*pale-.22*pit);
     base=lerp(base,mortar,joint*.88);
     float growth=smoothstep(.5,.84,damp+.42*nick+.38*dampSoil-.17+.16*grain);
     float moss=_Moss*growth*max(_Bed,rim*smoothstep(.21,.52,dampSoil+nick));
     base=lerp(base,float3(.134,.164,.037)*(.88+.46*nick+.72*grain+.25*pale),moss);
     float occlusion=lerp(max(i.aux.a,.72),1.,_Bed);
     base*=lerp(1.,occlusion,influence);
     Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
     float3 sky=SampleSH(n)*.78+float3(.055,.052,.055);
     float exposure=saturate(sun.shadowAttenuation);
     sky*=lerp(float3(.76,.82,.96),float3(1.02,1.01,1.),exposure);
     float3 lighting=sky+sun.color*float3(1.17,1.105,1.025)*saturate(dot(n,sun.direction))*(.04+.96*exposure);
     lighting+=(_Bed*.58+rim)*float3(.35,.292,.21);
     float3 view=GetWorldSpaceNormalizeViewDir(i.ws);
     float polish=saturate(.19+.36*hue+.42*damp+.28*grain-.53*wear+.17*mineral);
     float s=pow(saturate(dot(normalize(view+sun.direction),n)),13.+29.*polish)
             *(.021+.052*polish)*sun.shadowAttenuation*(1.-joint)*(1.-moss);
     float ao=1;
     #if defined(_SCREEN_SPACE_OCCLUSION)
     ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
     #endif
     float2 offset=w-.5*(_CollegeShoes.xy+_CollegeShoes.zw);
     UNITY_BRANCH if(dot(offset,offset)<1.44){
         float l=ground(w,_CollegeShoes.xy,_CollegeSoleEnds.xy,_CollegeLift.xy);
         float r=ground(w,_CollegeShoes.zw,_CollegeSoleEnds.zw,_CollegeLift.zw);
         ao*=(1-l)*(1-r);
     }
     return half4(MixFog((base*lighting+s)*ao,i.fog),1);
 }
 ENDHLSL
 }
 Pass
 {
     Name "ShadowCaster"
     Tags { "LightMode"="ShadowCaster" }
     ZWrite On Cull [_Cull] ZTest LEqual ColorMask 0
     HLSLPROGRAM
     #pragma target 3.5
     #pragma vertex ShadowPassVertex
     #pragma fragment ShadowPassFragment
     #pragma multi_compile_instancing
     #pragma multi_compile _ LOD_FADE_CROSSFADE
     #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
     #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
     ENDHLSL
 }
 Pass
 {
     Name "DepthOnly"
     Tags { "LightMode"="DepthOnly" }
     ZWrite On Cull [_Cull] ColorMask R
     HLSLPROGRAM
     #pragma target 3.5
     #pragma vertex DepthOnlyVertex
     #pragma fragment DepthOnlyFragment
     #pragma multi_compile_instancing
     #pragma multi_compile _ LOD_FADE_CROSSFADE

     #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
     ENDHLSL
 }
 Pass
 {
     Name "DepthNormals"
     Tags { "LightMode"="DepthNormals" }
     ZWrite On Cull [_Cull]
     HLSLPROGRAM
     #pragma target 3.5
     #pragma vertex DepthNormalsVertex
     #pragma fragment DepthNormalsFragment
     #pragma multi_compile_instancing
     #pragma multi_compile _ LOD_FADE_CROSSFADE
     #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
     #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
     #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
     ENDHLSL
 }
 }
}
