Shader "Altaius/Demo02/Study planting" {
 Properties {
    _Window("Window direction",Vector)=(-.87,.40,.18,0)
    _Day("Window irradiance",Range(0,3))=1.32
    _Clay("Clay variation",Range(0,1))=.43
    _Wax("Leaf gloss",Range(0,1))=.58
    [HideInInspector]_Cull("Cull",Float)=0
 }
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Window;
 half _Day,_Clay,_Wax;
 CBUFFER_END
 ENDHLSL
 Pass{
 Name "StudyPlantForward"
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 tint:COLOR;float4 local:TEXCOORD3;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,half4 c:COLOR){
    V o;o.ws=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(n);
    o.tint=half4(SRGBToLinear(c.rgb),c.a);o.uv=uv;o.local=float4(p*.45,ComputeFogFactor(o.pos.z));return o;
 }
 float rnd(float2 p){
    float3 a=frac(p.xyx*float3(.1031,.11369,.13787));a+=dot(a,a.yzx+22.4);return frac((a.x+a.y)*a.z);
 }
 float mottling(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
    return lerp(lerp(rnd(a),rnd(a+float2(1,0)),b.x),lerp(rnd(a+float2(0,1)),rnd(a+1),b.x),b.y);
 }
 half4 frag(V i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target {
    float3 p=i.local.xyz;
    half3 n=normalize(i.n)*IS_FRONT_VFACE(face,1.0,-1.0);
    half3 v=GetWorldSpaceNormalizeViewDir(i.ws);
    half3 key=normalize(_Window.xyz);
    half3 h=normalize(v+key);
    half3 paint=i.tint.rgb;
    half3 rad=SampleSH(n)*.61+half3(.19,.155,.125);
    half facing=saturate(dot(n,key)*.73+.27);
    half spec=0;
    half3 amber=half3(1,.866,.627);
    half lift=smoothstep(.11,.31,p.z);
    half gloss=saturate(dot(n,h));
    if(i.tint.a>.85){
        float x=abs(i.uv.x),t=i.uv.y;
        float rib=exp2(-x*x*540)*smoothstep(.02,.2,t)*(1-.58*t);
        float stripe=(t-.105*x-.061*x*x-.04*x*sin(t*13)+.006*sin(53*t+7*x))*28;
        float detail=1-smoothstep(.17,.61,fwidth(stripe));
        float vein=pow(saturate(.5+.5*cos(6.283185*stripe)),7)*detail;
        float silk=mottling(i.uv*float2(38,9));
        paint*=half3(.73,.83,.92)*(1+.115*vein+.19*(silk-.5));
        paint+=half3(.046,.066,.011)*rib;
        paint*=lerp(.9,1.44,smoothstep(.88,1.,x));
        half through=saturate(-dot(n,key))*.48;
        half cavity=saturate(.24+lift*.76+length(p.xy)*2.8);
        rad+=_Day*amber*(1.36*facing+through)*cavity;
        rad+=half3(.55,.71,.17)*through*cavity;
        spec=_Wax*pow(gloss,13)*(.21+.37*silk)*cavity;
        spec+=_Wax*.104*pow(1-saturate(dot(n,v)),3)*lift;
    }else if(i.tint.a<.16){
        float2 uv=float2(p.x+.68*p.y,p.z+.1*p.y);
        float pores=mottling(uv*910);
        float clay=mottling(uv*91+pores*.66);
        float wheel=sin(p.z*1460+2.3*clay);
        paint*=1+_Clay*(.45*(pores-.5)+.36*(clay-.5)+.044*wheel);
        paint+=_Clay*smoothstep(.60,.93,clay*.61+pores*.49)*half3(.14,.11,.077);
        rad+=amber*facing*_Day+half3(.34,.28,.20);
        spec=(.02+.06*pores)*pow(gloss,13);
    }else rad+=amber*facing*.87+half3(.29,.33,.18)*step(.5,i.tint.a);
    half ao=1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
     ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
    #endif
    if(i.tint.a<.16)ao=lerp(ao,1.,.71);
    return half4(MixFog((paint*rad+spec*amber)*ao,i.local.w),1);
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
