Shader "Altaius/Demo02/Cumulus"
{
 Properties {
 [HideInInspector]_Cull("Cull",Float)=2
 _LightTint ("Silver lining",Color)=(1,.99,.95,1)
 _ShadeTint ("Cloud shade",Color)=(.66,.79,.965,1)
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+400" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _LightTint,_ShadeTint;
 CBUFFER_END
 struct vo{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 ws:TEXCOORD1;};
 vo vert(float3 pos:POSITION,float3 normal:NORMAL){vo v;v.ws=TransformObjectToWorld(pos);v.p=TransformWorldToHClip(v.ws);v.n=TransformObjectToWorldNormal(normal);return v;}
 half4 frag(vo i):SV_Target{
 float3 n=normalize(i.n);float3 d=normalize(_WorldSpaceCameraPos.xyz-i.ws);
 float rim=1.-saturate(dot(n,d));
 float billow=sin(i.ws.x*1.3+i.ws.y*.91)*sin(i.ws.z*1.63-i.ws.y*.67);
 float l=saturate(.59+.32*dot(n,normalize(float3(-.48,.87,.38)))+.05*rim*rim+.043*billow);
 float3 col=lerp(_ShadeTint.rgb,_LightTint.rgb,smoothstep(.07,.94,l));
 float h=saturate(-d.y);
 float3 sky=lerp(float3(.72,.82,1),float3(.058,.313,.89),smoothstep(0,.38,h));
 return half4(lerp(col,sky,.35+.46*rim*rim),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
