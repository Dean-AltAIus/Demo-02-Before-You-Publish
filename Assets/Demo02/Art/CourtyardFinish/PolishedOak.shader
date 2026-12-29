Shader "Altaius/Demo02/Polished oak" {
 Properties {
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
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST,_BaseColor,_Rows;
 float _Moss,_Grounding,_Patina;
 float4 _Volumes,_Tray,_Mat,_Bases;
 CBUFFER_END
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
     cover+=.59*(1.-smoothstep(.068,.132,lamp))+.68*(1.-smoothstep(.044,.115,pot));
     float hands=palm(deskCoord,_PalmL)*_SurfaceContact.x+palm(deskCoord,_PalmR)*_SurfaceContact.y;
     float folio=contact(deskCoord,_FolioContact,.017)*_SurfaceContact.z;
     cover+=_SurfaceContact.w*(.92*hands+.72*folio);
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
 float3 c=base*light+glint*(.78+fine*.6)+.047*pow(1.-saturate(dot(n,v)),3);
 return half4(MixFog(c*ao,i.fog),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
