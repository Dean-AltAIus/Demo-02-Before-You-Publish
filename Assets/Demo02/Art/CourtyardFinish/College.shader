Shader "Altaius/Demo02/College surfaces" {
 Properties {
 [MainTexture]_BaseMap("Mineral grain",2D)="white"{}
 [MainColor]_BaseColor("Surface colour",Color)=(.746,.687,.595,1)
 _Rows("Bond pitch and depth",Vector)=(.357,.131,.01,0)
 [Enum(Altaius.Demo02.EditorTools.CollegeFinish)] _Finish("Finish",Float)=0
 [Enum(Interior,0,Door,1,Plaque,2,Awning,3,Ironwork,4)]_ExposureZone("Weathering",Float)=0
 _Daylight("Transmitted daylight",Range(0,3))=0
 _Age("Exterior wear",Range(0,1))=.84
 [NoScaleOffset]_WearField("Surface relief and wear",2D)="gray"{}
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
 float _Finish,_ExposureZone,_Age,_Daylight;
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
 TEXTURE2D(_WearField);SAMPLER(sampler_WearField);
 struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float3 tile:TEXCOORD2;float3 ln:TEXCOORD4;half fog:TEXCOORD3;};
 V vert(float3 p:POSITION,float3 n:NORMAL){
 V o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);o.tile=p;o.ln=abs(n);
 o.n=TransformObjectToWorldNormal(n);o.fog=ComputeFogFactor(o.pos.z);return o;}
 float hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float noise(float2 p){float2 a=floor(p);float2 b=frac(p);b=b*b*(3.-2.*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
 #include "ExteriorAge.hlsl"
 half4 frag(V i):SV_Target{

 float3 n=normalize(i.n);float3 v=GetWorldSpaceNormalizeViewDir(i.ws);
 float2 st=i.ln.y>max(i.ln.x,i.ln.z)?i.tile.xz:i.ln.x>i.ln.z?i.tile.zy:i.tile.xy;
 if(_Finish>7.5)st=i.ln.z>.7?i.tile.xy:float2(i.ln.x>i.ln.y?i.tile.y:i.tile.x,i.tile.z);
 float d=max(length(ddx(st)),length(ddy(st)));
 float grain=noise(st*109.);
 float patina=noise(st*6.3);
 float pit=(grain-.5)*(1-smoothstep(.003,.018,d));
 if(_Finish>8.5){
     // The inset panes and the bevels are separate closed glass solids.
     float h=(i.tile.y-2.76)/.134;
     float across=dot(i.tile.xz,float2(-n.z,n.x))/.115;
     float glow=exp2(-2.85*(h*h+across*across));
     float3 bulb=float3(1.,.73,.37)*(.39+2.34*glow);
     float rim=pow(1.-saturate(dot(v,n)),3.);
     float3 glass=bulb*(.93+.105*patina+.058*pit)+float3(.28,.36,.48)*rim;
     return half4(MixFog(glass*_BaseColor.rgb,i.fog),1);
 }
 if(_Daylight>.001){
     // Etched glass transmits more diffuse sky above the lower sash.
     float2 pane=i.tile.zy-float2(-.818,1.852);
     float border=min(.631-abs(pane.x),.573-abs(pane.y));
     float haze=lerp(.60,1.24,smoothstep(-.56,.42,pane.y+.14*pane.x));
     float sun=exp2(-dot(pane-float2(-.19,.14),pane-float2(-.19,.14))*6.1);
     float3 sky=lerp(float3(.62,.48,.30),float3(.86,.94,1.),saturate(.45+pane.y));
     // Vary transmission with incidence and thickness across the etched glass.
     float elevation=smoothstep(-.55,.21,pane.y+.18*pane.x);
     float scatter=noise(pane*4.8+patina*.37);
     float fresnel=pow(1.-saturate(abs(dot(n,v))),3.);
     float3 lit=sky*haze*(1.26+1.08*elevation+.18*scatter);
     lit+=float3(1,.845,.53)*((1.3+1.28*scatter)*sun+.2*patina+.056*pit);
     lit+=float3(.17,.33,.54)*fresnel;
     lit*=lerp(.42,1,smoothstep(.005,.105,border));
     return half4(MixFog(lit*_Daylight*_BaseColor.rgb,i.fog),1);
 }
 float3 base=_BaseColor.rgb;
 float spec=.026,rough=24.;
 float edge=pow(1.-saturate(dot(n,v)),3.);
 float3 sheen=0;
 if(_Finish>7.5){
    // Existing hand-cut blocks already carry true mortar gaps and arrises.
    float sediment=noise(st*float2(4.,31.)+patina*.51);
    float variation=noise(float2(st.x*.83,i.ws.y*1.86)+i.ws.xz*.63);
    float calcite=smoothstep(.63,.85,grain)*smoothstep(.35,.74,sediment);
    float pore=smoothstep(.71,.9,grain)*(1.-smoothstep(.002,.013,d));
    base*=.79+.21*variation+.13*patina+.18*(sediment-.5)+.19*pit;
    base*=lerp(float3(.965,.96,.93),float3(1.05,1.045,1.084),patina);
    base*=1.-.21*pore+.095*calcite;
    base*=.8+.2*smoothstep(.0,.78,i.ws.y);
    spec=.018;rough=12;
 } else if(_Finish<2.5){
    float2 pitch=_Rows.xy;
    float2 f=(st-float2(0,.49))/pitch;
    f.x+=.5-frac(floor(f.y)*.5);
    float seed=hash(floor(f));
    float2 nearEdge=.5-abs(frac(f)-.5);
    float seam=min(nearEdge.x*pitch.x,nearEdge.y*pitch.y);
    float aa=clamp(d*.48,.001,.046);
    float joint=_Rows.z+(grain-.5)*.003+(patina-.5)*.002;
    // Tumbled lip on each course. Fade micro-relief when a joint becomes subpixel.
    float ramp=smoothstep(joint,joint+.014,seam);
    float height=(ramp+.07*grain+.13*patina)*.0035;
    float3 dx=ddx(i.ws),dy=ddy(i.ws);
    float3 across=cross(dy,n),up=cross(n,dx);
    float denom=dot(dx,across);
    float3 relief=(across*ddx(height)+up*ddy(height))*sign(denom)/max(.00000001,abs(denom));
    n=normalize(n-clamp(relief,-.28,.28)*(1.-smoothstep(.009,.04,d)));
    float bare=1.-smoothstep(joint-aa,joint+aa,seam);
    float wear=1.-smoothstep(joint,joint+.016+aa,seam);
    base*=(.79+.34*seed)+.16*(patina-.5)+.28*pit;
    if(_Finish>1.5){base*=1.-.24*frac(f.y);base=lerp(base,base*.22,bare);spec=.075;}
    else {
       float3 grout=_Finish>.5?float3(.385,.29,.219):base*.54;
       float tooth=smoothstep(.56,.86,patina)*(.25+.75*grain);
       base=lerp(base*(1.-.19*wear),grout,bare*.64);
       base*=lerp(float3(.925,.867,.83),float3(1.045,1.052,1.03),noise(st*float2(.95,1.42)));
       base=lerp(base,grout,.135*tooth);
       if(_Finish>.5)base*=float3(.97,.99,1.03)+float3(.02,.108,.11)*(seed-.5);
       base*=1.-.27*saturate(1.-i.ws.y*.98);
    }
 } else if(_Finish<3.5) {
    float3 ray=reflect(-v,n);
    // Shallow ripples in the glass catch the moving sky across the mullions.
    float sky=smoothstep(-.18,.65,ray.y+patina*.032);
    float lightBand=smoothstep(.04,.16,ray.y+.24*ray.x)*(1.-smoothstep(.16,.38,ray.y+.24*ray.x));
    sky+=lightBand*.145;
    sheen=lerp(float3(.012,.021,.03),float3(.21,.37,.58),sky)*(.5+edge);
    base*=.52+.09*patina;spec=.175;rough=74.;
    // Leaded hall windows. Slight pane-to-pane changes in angle vary
    // the reflected sky while the recessed timber remains in shadow.
    if(_Rows.w>.5){
       float2 p=float2(dot(i.ws.xz,float2(n.z,-n.x)),i.ws.y);
       float2 cell=p/float2(.48,.58);
       float tint=hash(floor(cell));
       float2 sides=.5-abs(frac(cell)-.5);
       float2 footprint=max(fwidth(cell),.002);
       float2 inset=smoothstep(.015-footprint*.46,.036+footprint*.46,sides);
       float reflection=saturate(.3+.54*sky+.34*(tint-.5)+.25*noise(p*.83));
       float cloud=noise(float2(ray.x*14.,ray.y*21.)+.15*tint);
       float3 colour=lerp(float3(.021,.014,.014),float3(.104,.185,.274),reflection*reflection);
       colour+=float3(.094,.084,.068)*smoothstep(.56,.91,cloud)*reflection;
       float lead=lerp(.23,1.,inset.x*inset.y);
       sheen=colour*lead;
       base*=.39*lead;
    }
 } else if(_Finish<4.5) {
    base*=.94+.085*patina+.12*pit;
    sheen=base*.14+float3(.044,.057,.068)*edge;spec=.154;rough=58.;
 } else if(_Finish<5.5) {
    float weave=sin(st.x*985.)*sin(st.y*997.);
    base*=1.+.19*pit+.11*(patina-.5)+.105*weave*(1.-smoothstep(.001,.004,d));
    sheen=base*.075*edge;spec=.009;
 } else if(_Finish<6.5) {
    base*=1.+.16*pit+.055*(patina-.5);base*=float3(1,.992,.95);spec=.01;
 } else {
    base*=.87+.18*patina+.13*pit;
    sheen=base*(.18+.36*edge);spec=.57;rough=44.;
 }
 ExteriorAge(i.tile,i.ws,v,st,base,n,sheen,spec,rough);
 float3 light=SampleSH(n)*.93+float3(.076,.068,.054);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
 light+=sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
 float3 glint=sheen+sun.color*pow(saturate(dot(n,normalize(v+sun.direction))),rough)*sun.shadowAttenuation*spec;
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
 glint+=lc*spec*pow(saturate(dot(n,normalize(l.direction+v))),rough);
 LIGHT_LOOP_END
 #endif
 float ao=1.;
 #if defined(_SCREEN_SPACE_OCCLUSION)
 ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
 #endif
 float3 c=base*light+glint;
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
