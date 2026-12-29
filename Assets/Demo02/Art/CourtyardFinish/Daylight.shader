Shader "Altaius/Demo02/College daylight"
{
 Properties {
  _Zenith ("High sky", Color) = (.055,.32,.74,1)
  _Blue ("Afternoon blue",Color)=(.19,.59,.98,1)
  _Horizon ("Horizon haze",Color)=(.82,.91,1,1)
  _Sun ("Sun direction", Vector) = (-.498,.588,.639,0)
  _CloudScale ("Cirrus scale",Float)=3
 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Zenith,_Blue,_Horizon,_Sun;
 float _CloudScale;
 struct vp {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 vp vert(float4 pos:POSITION){vp o;o.pos=TransformObjectToHClip(pos.xyz);o.dir=pos.xyz;return o;}
 float hash(float2 p){float3 p3=frac(float3(p.xyx)*float3(.1031,.103,.0973));p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
 float noise(float2 p){float2 a=floor(p);float2 b=frac(p);b=b*b*(3.-2.*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
 half4 frag(vp i):SV_Target{
 float3 d=normalize(i.dir);float h=saturate(d.y);
 float3 sky=lerp(_Horizon.rgb,_Blue.rgb,1.-exp(-h*6.9));
 sky=lerp(sky,_Zenith.rgb,smoothstep(.22,1.,h)*.84);
 float f=saturate(dot(d,normalize(_Sun.xyz)));
 sky+=float3(1,.82,.51)*(.32*pow(f,9)+.32*pow(f,90)+1.3*pow(f,1300));
 float2 p=d.xz/(h+.065)*_CloudScale*float2(1,1.7);
 float v=noise(p)*.52+noise(p*2.03)*.26+noise(p*4.05)*.14+noise(p*8.13)*.08;
 sky=lerp(sky,float3(1,.97,.93),smoothstep(.57,.88,v)*.28*smoothstep(0,.23,h));
 return half4(sky,1);}
 ENDHLSL
 }
 }
}
