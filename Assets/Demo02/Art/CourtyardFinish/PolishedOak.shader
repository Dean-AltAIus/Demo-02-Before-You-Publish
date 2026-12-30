Shader "Altaius/Demo02/Polished oak" {
 Properties {
 _Sash("Window centre and desk illumination",Vector)=(0,0,0,0)
 _ShadePoint("Lamp position and warmth",Vector)=(0,0,0,0)
 [MainTexture]_BaseMap("Mineral grain",2D)="white"{}
 [MainColor]_BaseColor("Wood stain",Color)=(.746,.687,.595,1)
 _Rows("Local grain direction",Vector)=(0,1,0,0)
 _Moss("Pore contrast",Range(0,1))=.66
 _Grounding("Static desk occlusion",Range(0,1))=0
 _Volumes("Books centre and extents",Vector)=(0,0,0,0)
 _Tray("Tray centre and extents",Vector)=(0,0,0,0)
 _Mat("Leather centre and extents",Vector)=(0,0,0,0)
 _Bases("Lamp and pot centres",Vector)=(0,0,0,0)
 [NoScaleOffset]_AgeMap("Patina and pore field",2D)="gray"{}
 _Patina("Weathered finish",Range(0,1))=0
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
 float _Moss,_Grounding,_Patina;
 float4 _Volumes,_Tray,_Mat,_Bases,_Sash,_ShadePoint;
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
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _FORWARD_PLUS
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 TEXTURE2D(_AgeMap);SAMPLER(sampler_AgeMap);
 struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float3 tile:TEXCOORD2;half fog:TEXCOORD3;};
 V vert(float3 p:POSITION,float3 n:NORMAL){
 V o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);o.tile=p;
 o.n=TransformObjectToWorldNormal(n);o.fog=ComputeFogFactor(o.pos.z);return o;}
 float hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float noise(float2 p){float2 a=floor(p);float2 b=frac(p);b=b*b*(3.-2.*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
 float contact(float2 p,float4 shape,float blur){
    float2 outside=max(abs(p-shape.xy)-shape.zw,0);
    return exp2(-dot(outside,outside)/(blur*blur));
 }
 float4 _PalmL,_PalmR,_FolioContact,_SurfaceContact;
 float palm(float2 p,float4 segment){
     float2 axis=segment.zw-segment.xy;
     float t=saturate(dot(p-segment.xy,axis)/max(dot(axis,axis),.00001));
     float2 d=p-segment.xy-axis*t;
     return exp2(-dot(d,d)/.0026)*(.52+.48*t);
 }
 half4 frag(V i):SV_Target{

 float3 n=normalize(i.n);float3 v=GetWorldSpaceNormalizeViewDir(i.ws);
 float2 p=float2(dot(i.tile,_Rows.xyz),dot(i.tile,float3(1,.4,.72)));
 float f=noise(p*float2(14.,2.23));
 float x=p.x+.019*f+.011*sin(14.*p.x+4.*p.y)+.003*sin(p.x*21.+p.y*9.);
 float grain=noise(float2(x*155,p.y*4.));
 float fine=noise(float2(x*610,p.y*22.));
 float knot=noise(float2(x*6.,p.y*2.7));
 float figure=sin(x*220.+10.*knot+.9*f);
 float visibility=1.-smoothstep(.00045,.003,fwidth(x));
 float shade=(.94+.24*(grain-.5)+.31*(fine-.5)*visibility+.082*figure+.21*(knot-.5)+.20*(f-.5));
 float pore=noise(float2(x*414.,p.y*31.));
 shade+=_Moss*.29*(pore-.5)*(1.-smoothstep(.001,.005,fwidth(x)));
 float3 base=_BaseColor.rgb*max(.35,shade);
 // The growth lines bend around a knot and branch into fine medullary rays.
 float poreGlaze=1.;
 if(_Sash.w>0){
     float2 q=i.tile.xy;
     float2 curl=(q-float2(.13,-.32))*float2(8.6,20.);
     float knotField=exp2(-dot(curl,curl));
     float slow=noise(q*float2(4.3,7.7));
     float curve=q.y+.024*slow+.018*knotField+.003*sin(q.x*19.+q.y*35.);
     float2 fibre=float2(q.x,curve);
     float darkRing=sin(438.*curve+3.5*slow+f);
     float grainField=noise(fibre*float2(7.7,142.));
     float ray=noise(fibre*float2(48.,355.));
     float smallPore=smoothstep(.69,.93,ray);
     float figureTone=.84+.22*grainField+.115*(slow-.5)+.063*darkRing*grainField-.24*knotField-.18*smallPore;
     base=lerp(base,_BaseColor.rgb*figureTone,.69);
     poreGlaze=.51+.64*ray+.24*grainField-.22*smallPore;
 }
 float lift=0;
 if(_Patina>.001){
     float2 woodUV=p*float2(2.94,.725);
     float4 growth=SAMPLE_TEXTURE2D(_AgeMap,sampler_AgeMap,woodUV);
     float4 openPore=SAMPLE_TEXTURE2D(_AgeMap,sampler_AgeMap,woodUV.yx*float2(4.71,3.42));
     float body=(growth.b-.5)*.65+(openPore.b-.5)*.54;
     float dark=smoothstep(.48,.94,growth.a+.49*openPore.a);
     float rub=saturate(.65*body+.27*growth.a+.47*openPore.a);
     base*=1+_Patina*(body-dark*.31);
     base+=float3(.074,.053,.034)*rub*_Patina;
     n=normalize(n+_Patina*.34*float3(growth.x-.5,openPore.y-.5,openPore.x-.5));
     lift=_Patina*(1-dark)*(.065+.089*rub);
 }
 float3 light=SampleSH(n)*.93+float3(.076,.068,.054);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
 light+=sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
 float3 glint=lift*float3(1,.815,.59)*pow(saturate(dot(n,normalize(v+float3(-.57,.55,.49)))),19.);
 #if defined(_ADDITIONAL_LIGHTS)
 InputData inputData=(InputData)0;
 inputData.positionWS=i.ws;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
 // Forward+ stores directional fill separately from the tiled light list.
 #if USE_FORWARD_PLUS
 [loop] for(uint j=0;j<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);++j)
 {
     Light fill=GetAdditionalLight(j,i.ws);
     light+=fill.color*fill.distanceAttenuation*saturate(dot(n,fill.direction));
 }
 #endif
 uint count=GetAdditionalLightsCount();
 LIGHT_LOOP_BEGIN(count)
 Light l=GetAdditionalLight(lightIndex,i.ws,half4(1,1,1,1));
 float3 lc=l.color*l.distanceAttenuation;
 light+=lc*saturate(dot(n,l.direction));
 glint+=lc*.062*pow(saturate(dot(n,normalize(l.direction+v))),18.);
 LIGHT_LOOP_END
 #endif
 float ao=1.;
 #if defined(_SCREEN_SPACE_OCCLUSION)
 ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
 #endif
 if(_Grounding>.001 && n.y>.8){
     float2 deskCoord=i.tile.xy;
     float lamp=length(deskCoord-_Bases.xy);
     float pot=length(deskCoord-_Bases.zw);
     float cover=.46*contact(deskCoord,_Volumes,.036)+.49*contact(deskCoord,_Tray,.022)+.26*contact(deskCoord,_Mat,.013);
     cover+=.59*(1.-smoothstep(.068,.132,lamp))+(_Sash.w>0 ? .39*(1.-smoothstep(.036,.047,pot)) : .68*(1.-smoothstep(.044,.115,pot)));
     float hands=palm(deskCoord,_PalmL)*_SurfaceContact.x+palm(deskCoord,_PalmR)*_SurfaceContact.y;
     float folio=contact(deskCoord,_FolioContact,.017)*_SurfaceContact.z;
     cover+=_SurfaceContact.w*(.92*hands+.72*folio);
     if(_Sash.w>0){
     // Office only. The sash and shade use their saved world positions.
     float3 pane=normalize(_Sash.xyz-i.ws);
     float3 specDir=normalize(v+pane);
     float2 drift=float2(dot(specDir,float3(.966,0,-.259)),dot(specDir,float3(-.259,0,-.966)));
     float2 rough=drift*float2(5.4,8.9);
     float sheen=exp2(-dot(rough,rough));
     float2 sunPatch=deskCoord-float2(-.32,-.13);
     float2 wash=float2(sunPatch.x+.46*sunPatch.y,sunPatch.y-.25*sunPatch.x);
     float windowLight=exp2(-dot(wash*float2(2.25,4.03),wash*float2(2.25,4.03)));
     float2 travel=float2(.088,-.041);
     float shadeFromBooks=contact(deskCoord-travel,_Volumes,.054);
     float shadeFromTray=contact(deskCoord-.42*travel,_Tray,.027);
     float2 cast=deskCoord-_Bases.zw-travel*.57;
     ao=lerp(ao,1.,.7*(1.-smoothstep(.045,.108,pot)));
     cover+=.30*shadeFromBooks+.34*shadeFromTray+.16*exp2(-dot(cast,cast)*289);
     ao*=1.-_Grounding*min(.89,cover);
     float2 pool=(deskCoord-_Bases.xy-float2(.116,-.058))*float2(3.11,3.87);
     float spill=exp2(-dot(pool,pool)*2.5);
     float stipple=lerp(1.,.76+.46*fine,visibility);
     light*=float3(.71,.65,.61);
     light+=float3(1.6,.82,.236)*spill*_ShadePoint.w;
     light+=float3(.82,.59,.32)*windowLight*_Sash.w;
     glint+=float3(.197,.136,.069)*sheen*stipple*poreGlaze*_Sash.w;
     float3 lampDir=normalize(_ShadePoint.xyz-i.ws);
     float reflection=pow(saturate(dot(n,normalize(v+lampDir))),49);
     glint+=float3(.24,.136,.036)*reflection*_ShadePoint.w;

     }else{
     ao*=1.-_Grounding*min(.83,cover);
     // Diffuse spill under the banker's shade. Evaluate in the editable
     // lamp footprint so that it follows the contact shadow at the base.
     float2 radius=(deskCoord-_Bases.xy-float2(.063,-.023))*float2(2.95,3.76);
     float spill=exp2(-2.7*dot(radius,radius));
     light+=float3(1.15,.73,.27)*spill;
     float3 pane=normalize(float3(-10.635,1.852,-.619)-i.ws);
     float band=pow(saturate(dot(n,normalize(v+pane))),9.);
     float along=saturate(.44-.65*deskCoord.x);
     float oblique=smoothstep(-.76,-.36,deskCoord.y+.52*deskCoord.x);
     light*=.89+.06*along;
     light+=float3(.62,.49,.32)*along*oblique;
     glint+=float3(.31,.247,.167)*band*along;
     }
 }
 if(_Sash.w>0){
     float bevel=4.*saturate(n.y)*(1.-saturate(n.y));
     float fresnel=pow(1.-saturate(dot(n,v)),3);
     glint+=float3(.35,.241,.124)*bevel*(.19+fresnel)*poreGlaze*saturate(.67-.7*i.tile.x);
 }
 float3 c=base*light+glint*(.78+fine*.6)+.047*pow(1.-saturate(dot(n,v)),3);
 return half4(MixFog(c*ao,i.fog),1);}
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
