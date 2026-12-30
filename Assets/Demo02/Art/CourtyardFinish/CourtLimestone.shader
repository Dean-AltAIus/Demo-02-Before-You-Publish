Shader "Altaius/Demo02/Court limestone" {
 Properties {
 [MainTexture]_BaseMap("Mineral grain",2D)="white"{}
 [MainColor]_BaseColor("Bath stone",Color)=(.746,.687,.595,1)
 _Rows("Cut pattern",Vector)=(0,.5,0,.5)
 _Moss("Moss in joints",Range(0,1))=.66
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
 float _Moss;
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
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 tile:TEXCOORD2;half fog:TEXCOORD3;};
 V vert(float3 p:POSITION,float3 n:NORMAL){
 V o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);o.tile=p.xy;
 o.n=TransformObjectToWorldNormal(n);o.fog=ComputeFogFactor(o.pos.z);return o;}
 float hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float noise(float2 p){float2 a=floor(p);float2 b=frac(p);b=b*b*(3.-2.*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
 // The aperture of a narrow groove through one pixel. Integrate both
 // boundaries so that a subpixel joint loses contrast as it recedes.
 float JointCoverage(float distanceToCut, float radius, float pixel){
     float nearSide=(radius-distanceToCut)/pixel;
     return saturate(.5+nearSide)-saturate(.5+nearSide-2.*radius/pixel);
 }

 half4 frag(V i):SV_Target{
     // Preserve the material's four courses and the two outside half flags.
     int row=clamp((int)floor((i.tile.y+1.)*2),0,3);
     float cut=_Rows[row];
     bool outside=abs(i.tile.x)>cut;
     float2 centre=float2(outside ? sign(i.tile.x)*(.5+.5*cut) : 0.,row*.5-.75);
     float2 extent=float2(outside ? .5-.5*cut : cut,.25);
     float2 local=i.tile-centre;
     float2 side=extent-abs(local);
     float2 pixel=max(fwidth(i.tile),.00025);
     float footprint=max(pixel.x,pixel.y);

     // Local +Y points towards world -Z. Quantize the flag centre, never
     // the moving fragment, and exclude the random offsets from mip choice.
     float2 w=i.ws.xz;
     float2 id=round((w-local*float2(1,-1))*8.)*.125;
     float seed=hash(id+float2(5.27,2.31));
     float hue=frac(seed*17.73+.27);
     float2 uv=w*.83+float2(seed,hue)*6.;
     float2 strata=float2(w.x*.81+w.y*.58,w.y*.81-w.x*.58)*float2(2.75,4.6);
     float3 rock=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,uv,ddx(w)*.83,ddy(w)*.83).rgb;
     float3 grit=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,strata+float2(hue,seed)*9.,ddx(strata),ddy(strata)).rgb;
     float3 luma=float3(.3,.56,.14);
     float body=dot(rock,luma)-.65;
     float sand=dot(grit,luma)-.65;

     // Continuous weathering across blocks. Keep the fine mineral breakup
     // on the surface at close range and attenuate it before undersampling.
     float damp=noise(w*1.73+float2(34.2,11.5));
     float nick=(noise(w*22.4)-.5)*(1.-smoothstep(.019,.061,footprint));
     float grain=(noise(w*103.7)-.5)*(1.-smoothstep(.005,.016,footprint));
     float flake=grain+.52*nick+.60*sand;
     float pale=smoothstep(.28,.54,flake);
     float pit=smoothstep(.30,.55,-flake);

     // A worn arris widens only at the corners and occasional broken
     // spots. Weight its normal towards the closest side of this flag.
     float roll=.026+.029*seed+.015*nick;
     float blend=saturate(.5+.5*(side.y-side.x)/roll);
     float recess=roll*blend*(1.-blend);
     float gap=.0044+.004*nick+.003*grain+.003*(damp-.5)
              +.005*smoothstep(.24,.49,nick-grain*.42);
     float distanceToCut=lerp(side.y,side.x,blend);
     float span=lerp(pixel.y,pixel.x,blend);
     float joint=JointCoverage(distanceToCut,gap+recess,span);
     float d=distanceToCut-recess-gap;
     float shoulder=(1.-smoothstep(-.002,.012+.010*hue,d))*
                    saturate(.024/span)*(1.-joint);
     float2 outward=sign(local)*float2(blend,blend-1.);
     float2 slope=outward*shoulder*(.22+.14*seed)+
                  float2(nick+.5*grain,grain-.52*nick)*.133;
     // The physical lips are only millimetres high. Fade their steep normals
     // at distance when a single pixel covers an entire joint.
     float3 averaged=lerp(i.n,float3(0,1,0),.78*smoothstep(.003,.014,footprint));
     float3 n=normalize(averaged+float3(slope.x,0,slope.y));

     // Honey and grey beds of stone, with broken shell fragments and
     // shallow pits. Keep colour temperature independent of stone value.
     float3 bed=lerp(float3(.967,.992,1.083),float3(1.096,1.017,.925),hue);
     float relief=.985+.76*body+.79*sand+.12*nick+.22*grain+.119*pale-.149*pit;
     float3 base=_BaseColor.rgb*bed*(.808+.382*seed)*clamp(relief,.55,1.4);
     base*=1.035-.082*damp+.042*shoulder;
     float3 mortar=_BaseColor.rgb*float3(.58,.561,.54)*(.99+.30*nick+.38*grain);
     base=lerp(base,mortar,joint);
     float growth=smoothstep(.58,.82,damp+.28*nick+.18*grain);
     float moss=_Moss*growth*max(joint,(1.-smoothstep(.0,.017+.014*growth,d))*saturate(.025/span));
     base=lerp(base,float3(.154,.169,.071)*(.98+.38*nick+.62*grain),moss);

     Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
     float3 sky=SampleSH(n)*.78+float3(.055,.052,.055);
     float3 lighting=sky+sun.color*saturate(dot(n,sun.direction))*(.04+.96*sun.shadowAttenuation);
     float3 view=GetWorldSpaceNormalizeViewDir(i.ws);
     float polish=saturate(.19+.36*hue+.42*damp+.45*flake);
     float s=pow(saturate(dot(normalize(view+sun.direction),n)),13.+29.*polish)
             *(.021+.052*polish)*sun.shadowAttenuation*(1.-joint)*(1.-moss);
     float ao=1;
     #if defined(_SCREEN_SPACE_OCCLUSION)
     ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
     #endif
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
