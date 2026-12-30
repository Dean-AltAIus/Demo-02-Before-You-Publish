Shader "Altaius/Demo02/Campus portrait"
{
 Properties{
 [MainTexture] _BaseMap("Tailored albedo",2D)="white"{}
 [MainColor] _BaseColor("Fabric and skin tint", Color)=(1,1,1,1)
 _Wrap("Diffuse wrap",Range(0,1))=.24
 _Edge("Rim strength",Range(0,1))=.15
 _Detail("Cloth detail",Range(-3,0))=-1.45
 [Enum(Generic,0,AcademicLearner,1,ModuleLead,2,Colleague,3)] _PortraitAtlas("Portrait atlas",Float)=0
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 // The opaque auxiliary passes use URP's own vertex and fragment paths.
 // Keep their material layout identical to the forward pass for SRP batching.
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor,_BaseMap_ST;
 float _Wrap,_Edge,_Detail,_PortraitAtlas;
 CBUFFER_END
 ENDHLSL
 Pass{
 Name "Campus portrait"
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _FORWARD_PLUS
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 struct vp{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
 vp vert(float3 pos:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
 vp o;o.world=TransformObjectToWorld(pos);o.pos=TransformWorldToHClip(o.world);o.uv=TRANSFORM_TEX(uv,_BaseMap);o.n=TransformObjectToWorldNormal(n);o.fog=ComputeFogFactor(o.pos.z);return o;}
 // Atlas coordinates use the top-left origin of the 2048 source paintings.
 // Integrate a small, soft window reflection over the pixel footprint.
 float PortraitReflection(float2 p, float2 center, float width, float footprint)
 {
     float2 d = p - center;
     float variance = width * width + 0.20 * footprint * footprint;
     return exp2(-dot(d,d) / variance) * (width * width / variance);
 }

 // Two crossing yarns and a diagonal twill. Filter each direction separately
 // so that sleeve foreshortening does not turn the weave into moving stripes.
 float PortraitWeave(float2 p)
 {
     float3 turns = float3(p.x / 9.0, p.y / 8.0, (p.x + p.y) / 15.0);
     float3 resolved = 1.0 - smoothstep(0.16, 0.45, fwidth(turns));
     float3 yarn = cos(6.2831853 * turns) * resolved;
     return dot(yarn, float3(0.40, 0.28, 0.32));
 }

 #include "Faculty.hlsl"
 #include "CastFinish.hlsl"
 half4 frag(vp i):SV_Target
 {
     float3 n = normalize(i.n);
     float3 v = GetWorldSpaceNormalizeViewDir(i.world);
     float facing = saturate(dot(n,v));
     float2 p = float2(i.uv.x, 1.0-i.uv.y) * 2048.0;
     float footprint = max(length(ddx(p)), length(ddy(p)));
     float bias = lerp(max(-0.8, _Detail * 0.44),_Detail,smoothstep(1.0,4.0,footprint));
     // Permit the full close-up detail bias, but filter tiny atlas islands
     // at the distant courtyard shot rather than sampling isolated texels.
     bias=lerp(bias,max(bias,-.24),smoothstep(5.,12.,footprint));
     float3 source = SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,i.uv,bias).rgb;

     float learner = 1.0 - step(0.5, abs(_PortraitAtlas - 1.0));
     float lead = 1.0 - step(0.5, abs(_PortraitAtlas - 2.0));
     float colleague = 1.0 - step(0.5, abs(_PortraitAtlas - 3.0));
     float catchlight=0,frameMetal=0;
     // Only uniform per-renderer branches enclose functions using fwidth.
     if(lead + colleague > .5) CastTailoring(p,lead,colleague,source);
     if(lead > .5) FacultyFinish(i.world,n,v,p,source,catchlight,frameMetal);
     else if(learner + colleague > .5) CastFace(i.world,learner,source,catchlight);
     // Classify before tint in approximate display space. The amber jacket
     // shares the face hue, but occupies a distinct value range.
     #if defined(UNITY_COLORSPACE_GAMMA)
         float3 dye = source;
     #else
         float3 dye = sqrt(saturate(source));
     #endif
     float warm = dye.r - dye.b;
     float skin = smoothstep(0.675,0.895,dye.r) * smoothstep(0.125,0.25,warm);
     float green = smoothstep(0.036,0.105,dye.g-dye.r) * learner;
     float wine = smoothstep(0.035,0.093,dye.b-dye.g) *
                  smoothstep(0.065,0.18,dye.r-dye.g) * lead;
     float camel = smoothstep(0.083,0.18,warm) * smoothstep(0.32,0.46,dye.r) *
                   (1.0-smoothstep(0.68,0.80,dye.r)) * colleague;
     float cloth = green + wine + camel;
     float chestnut = smoothstep(0.06,0.13,warm) * (1.0-smoothstep(0.30,0.44,dye.r)) *
                      (learner + colleague);
     float silver = smoothstep(0.40,0.62,dye.g) * (1.0-smoothstep(0.085,0.17,abs(warm))) * lead;

     // The iris islands are individually rotated in each atlas. Keep the
     // reflected light within those islands, independent of the mesh pose.
     float4 centers = float4(795.0,453.0,1247.0,1388.5);
     centers = lerp(centers, float4(735.0,1060.0,1207.5,1737.0), lead);
     centers = lerp(centers, float4(813.0,1042.0,718.5,1613.0), colleague);
     float radius = 1.55 + 1.60 * learner;
     float eye = PortraitReflection(p,centers.xy,radius,footprint)
               + PortraitReflection(p,centers.zw,radius,footprint);
     // Never add a second reflected spot when head-bound detail is active.
     eye *= (learner + lead + colleague) * (1.0-saturate(_BustDetail.x)) * (1.0 - smoothstep(6.0,13.0,footprint));

     #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
         Light key = GetMainLight(ComputeScreenPos(TransformWorldToHClip(i.world)));
     #else
         Light key = GetMainLight(TransformWorldToShadowCoord(i.world));
     #endif
     float wrap = _Wrap + skin * 0.18;
     float nl = saturate((dot(n,key.direction)+wrap)/(1.0+wrap));
     float visibility = key.distanceAttenuation * key.shadowAttenuation;
     float3 lighting = max(SampleSH(n),0.0) * 0.90 + float3(0.086,0.070,0.065);
     lighting += key.color * nl * (0.08 * key.distanceAttenuation + 0.92 * visibility);
 #if defined(_ADDITIONAL_LIGHTS)
 InputData inputData=(InputData)0;
 inputData.positionWS=i.world; inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
 // Forward+ stores directional fill separately from the tiled light list.
 #if USE_FORWARD_PLUS
 [loop] for(uint j=0;j<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);++j)
 {
     Light fill=GetAdditionalLight(j,i.world);
     lighting+=fill.color*fill.distanceAttenuation*saturate((dot(n,fill.direction)+.26)/1.26)*.72;
 }
 #endif
 uint count=GetAdditionalLightsCount();
 LIGHT_LOOP_BEGIN(count)
 Light l=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
 lighting+=l.color*l.distanceAttenuation*saturate((dot(n,l.direction)+.26)/1.26)*.72;
 LIGHT_LOOP_END
 #endif
     float yarn = PortraitWeave(p);
     float3 albedo = source * _BaseColor.rgb;
     // Warm the knit and soften the saturated plum dye. Preserve baked
     // seams, cuffs, stitches, brows and hair streaks from the original maps.
     albedo += green * float3(0.020,0.027,0.003) + wine * float3(0.008,0.009,0.003);
     albedo *= 1.0 + yarn * (green * 0.12 + wine * 0.22 + camel * 0.11);
     float up = saturate(0.5 + 0.5*n.y);
     float3 bounce = lerp(float3(0.075,0.045,0.034),float3(0.055,0.073,0.105),up);
     // A warm diffuse shoulder rolls into shadow on cheeks and fingers.
     float3 irradiance = lighting + bounce;
     irradiance += skin * (1.0 - nl) * float3(0.075,0.028,0.018);
     irradiance /= 1.0 + (0.16 * skin) * max(irradiance - 0.68, 0.0);
     // Window bounce wraps around hair and cheek contours. Keep the knit in shadow legible.
     float softKey=saturate(dot(n,normalize(float3(-.68,.42,.56))));
     float hair=saturate(silver+chestnut);
     irradiance+=softKey*float3(.19,.145,.096)*(skin+.34*cloth+.63*hair);
     irradiance*=.91+.14*up;
     // The lead sits next to the western sash. Its broad, oblique light
     // describes a cheek, knuckles and sleeve without bleaching upward normals.
     if(lead>.5)
     {
         float3 windowDir=normalize(float3(-.91,.42,.02));
         float window=saturate(.26+.74*dot(n,windowDir));
         float nearDesk=1-smoothstep(.91,1.16,i.world.y);
         float edge=saturate(dot(n,normalize(float3(.18,.73,.71))));
         irradiance*=lerp(1.,(.58+.24*edge)*float3(1,.96,.94),skin);
         irradiance*=1.-.36*skin*nearDesk*(1.-edge);
         irradiance*=.87+.12*window;
         irradiance+=window*float3(1.02,.81,.63)*(.56+.54*hair+.18*cloth);
         float contour=pow(1.-facing,2.)*window;
         irradiance+=float3(.67,.55,.36)*contour*(hair+.8*cloth+.25*skin);
         albedo+=float3(.009,.013,.021)*(1.-smoothstep(.015,.068,max(albedo.r,albedo.b)));
     }
     float3 lit = albedo * irradiance;
     lit+=lead*skin*float3(.023,.012,.006)*softKey;
     // Roll off sunlit hands and cheeks together, keeping the colour ratios
     // across the knuckles and the existing shadow contrast in the office.
     float peak = max(lit.r,max(lit.g,lit.b));
     float shoulder = max(0.0,peak-.70);
     lit *= 1.0-skin*saturate(learner+lead+colleague)*shoulder*shoulder /
                  (max(.70,peak)*(.36+shoulder));
     lit+=float3(.98,.85,.64)*pow(1.-facing,2.0)*(.044*hair+.026*cloth)*softKey;
     lit+=hair*float3(.018,.013,.008)*up*up;

     // Soft, light-dependent cloth nap replaces the old constant silhouette
     // rim. Suppress reflections at grazing angles.
     float viewFade = smoothstep(0.055,0.43,facing);
     float nap = (1.0 - facing) * viewFade * cloth * _Edge;
     lit += sqrt(max(albedo,0.0)) * nap * (0.18 + 0.55 * nl * visibility);
     float ndh = saturate(dot(n, SafeNormalize(v + key.direction)));
     float h2 = ndh * ndh;
     float h4 = h2 * h2;
     float h8 = h4 * h4;
     float h16 = h8 * h8;
     float h32 = h16 * h16;
     float3 sheen = float3(1.0,0.85,0.71) * (0.036 * chestnut + 0.062 * silver);
     float3 direct = key.color * visibility * nl;
     lit += viewFade * direct * (sheen * (h8 + h32) + skin * h16 * 0.023);
     // Skylight remains visible on the crown and in eyes in the shaded office.
     float sky = saturate(reflect(-v,n).y * 0.65 + 0.35);
     lit += viewFade * (sheen * sky * sky * 0.48 +
            eye * float3(1.0,0.945,0.86) * (0.19 + 0.17 * saturate(direct)));
     lit+=catchlight*float3(1.05,.95,.86)*lerp(viewFade,1.0,lead);
     lit+=frameMetal*float3(.28,.169,.085)*pow(saturate(dot(n,normalize(v+float3(-.6,.8,.3)))),12.);
     return half4(MixFog(lit,i.fog),1);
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
