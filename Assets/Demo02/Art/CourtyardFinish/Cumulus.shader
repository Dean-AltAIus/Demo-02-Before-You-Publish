Shader "Altaius/Demo02/Cumulus"
{
 Properties {
 [HideInInspector]_Cull("Cull",Float)=2
 _LightTint ("Silver lining",Color)=(1,.99,.95,1)
 _ShadeTint ("Cloud shade",Color)=(.66,.79,.965,1)
 // June.mat stores these Color values in sRGB. Unity supplies them in linear space.
 _Horizon ("June horizon", Color) = (.82,.91,1,1)
 _Blue ("June afternoon blue", Color) = (.365,.598,.8,1)
 _Zenith ("June high sky", Color) = (.097,.295,.572,1)
 _Sun ("June sky sun direction", Vector) = (-.42824778,.7668623,-.478044,0)
 _CloudScale ("June cirrus scale", Float) = 3
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+400" }
 // The opaque auxiliary passes use URP's own vertex and fragment paths.
 // Keep their material layout identical to the forward pass for SRP batching.
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _LightTint,_ShadeTint;
 float4 _Horizon,_Blue,_Zenith,_Sun;
 float _CloudScale;
 CBUFFER_END
 ENDHLSL
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct vo{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 ws:TEXCOORD1;};
 vo vert(float3 pos:POSITION,float3 normal:NORMAL){vo v;v.ws=TransformObjectToWorld(pos);v.p=TransformWorldToHClip(v.ws);v.n=TransformObjectToWorldNormal(normal);return v;}
 // Keep the skybox's world-space ray and full precision for the cirrus hash.
 float JuneHash(float2 p)
 {
     float3 p3 = frac(float3(p.xyx) * float3(.1031,.103,.0973));
     p3 += dot(p3,p3.yzx + 33.33);
     return frac((p3.x + p3.y) * p3.z);
 }
 float JuneNoise(float2 p)
 {
     float2 a = floor(p);
     float2 b = frac(p);
     b = b*b*(3.-2.*b);
     return lerp(lerp(JuneHash(a),JuneHash(a+float2(1,0)),b.x),
                 lerp(JuneHash(a+float2(0,1)),JuneHash(a+1),b.x),b.y);
 }
 float3 JuneSky(float3 d, float facing)
 {
     float h = saturate(d.y);
     float3 sky = lerp(_Horizon.rgb,_Blue.rgb,1.-exp(-h*6.9));
     sky = lerp(sky,_Zenith.rgb,smoothstep(.22,1.,h)*.84);
     float3 solar = normalize(_Sun.xyz);
     float side = saturate(dot(d.xz,solar.xz)*.65+.55);
     float air = exp2(-h*4.4);
     sky += lerp(float3(.055,.085,.12),float3(.25,.192,.115),side)*air;
     float f = saturate(dot(d,solar));
     sky += float3(1,.82,.51)*(.32*pow(f,9)+.32*pow(f,90)+1.3*pow(f,1300));

     // Only thin paths transmit distant cirrus. Fade its contribution to zero
     // before skipping the four octaves entirely in the body of each billow.
     UNITY_BRANCH
     if (facing < .44 && h > 0.)
     {
         float2 p = d.xz/(h+.065)*_CloudScale*float2(1,1.7);
         float v = JuneNoise(p)*.52 + JuneNoise(p*2.03)*.26
                 + JuneNoise(p*4.05)*.14 + JuneNoise(p*8.13)*.08;
         float veil = smoothstep(.49,.83,v)*.39*smoothstep(0,.23,h);
         sky = lerp(sky,float3(1,.97,.93),veil*(1.-smoothstep(.12,.44,facing)));
     }
     return sky;
 }
 half4 frag(vo i):SV_Target
 {
     float3 n = normalize(i.n);
     float3 ray = normalize(i.ws - _WorldSpaceCameraPos.xyz);
     float facing = saturate(dot(n,-ray));
     float3 sun = GetMainLight().direction;

     // Broad, wrapped light through the rounded tops, with diffuse fill below.
     float billow = sin(i.ws.x*1.3+i.ws.y*.91)*sin(i.ws.z*1.63-i.ws.y*.67);
     float scatter = smoothstep(-1.15,1.,dot(n,sun)+.11*n.y+.075*billow);
     float3 cloud = lerp(_ShadeTint.rgb,_LightTint.rgb,.42+.58*scatter);
     cloud += _LightTint.rgb*(.045+.19*scatter*scatter);

     // Approximate the length of the chord through a lobe. A tangent ray
     // returns June exactly, with zero slope and no additive outline.
     float density = .89*smoothstep(.055,.79,facing);
     return half4(lerp(JuneSky(ray,facing),cloud,density),1);
 }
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
