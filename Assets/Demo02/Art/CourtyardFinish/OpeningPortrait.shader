Shader "Altaius/Demo02/Opening portrait"
{
 Properties{
 [MainTexture] _BaseMap("Tailored albedo",2D)="white"{}
 [MainColor] _BaseColor("Fabric and skin tint", Color)=(1,1,1,1)
 _Wrap("Diffuse wrap",Range(0,1))=.24
 _Edge("Rim strength",Range(0,1))=.15
 _Detail("Cloth detail",Range(-3,0))=-1.45
 [Enum(Generic,0,AcademicLearner,1,ModuleLead,2,Colleague,3)] _PortraitAtlas("Portrait atlas",Float)=1
 _Freckles("Cheek pigment",Range(0,1.5))=1.0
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
 float _Wrap,_Edge,_Detail,_PortraitAtlas,_Freckles,_Cull,_Cutoff;
 CBUFFER_END
 ENDHLSL
 Pass{
 Name "Opening portrait"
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
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 struct vp{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;half3 vertexLight:TEXCOORD4;float4 folio:TEXCOORD5;float3 seam:TEXCOORD6;};
 vp vert(float3 pos:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 folio:TEXCOORD3,float3 seam:TEXCOORD2){
 vp o;o.folio=folio;o.seam=seam;o.world=TransformObjectToWorld(pos);o.pos=TransformWorldToHClip(o.world);o.uv=TRANSFORM_TEX(uv,_BaseMap);o.n=TransformObjectToWorldNormal(n);o.fog=ComputeFogFactor(o.pos.z);o.vertexLight=VertexLighting(o.world,o.n);return o;}
 // All facial distances are millimetres in the existing animated head frame.
 #include "Assets/Demo02/Art/CourtyardFinish/Faculty.hlsl"
 #include "Assets/Demo02/Art/CourtyardFinish/CastFinish.hlsl"

 float3 FleckSeed(float2 cell)
 {
     float3 q=frac(cell.xyx*float3(.1031,.1030,.0973));
     q+=dot(q,q.yxz+33.33);
     return frac((q.xxy+q.yzz)*q.zyx);
 }

 // Integrate a soft pigment spot over a pixel. Jitter is bounded so its
 // significant area stays in the cell, even on the projecting nose.
 float Pigment(float2 q, float footprint)
 {
     float3 seed=FleckSeed(floor(q));
     float2 d=frac(q)-.5-.58*(seed.xy-.5);
     float radius=lerp(.062,.156,seed.z);
     float variance=radius*radius+.19*footprint*footprint;
     return exp2(-dot(d,d)/variance)*(radius*radius/variance)
          *smoothstep(.28,.75,seed.z)*(1.-smoothstep(.28,.65,footprint));
 }

 // Folio bind frame in millimetres. UV islands select dye only.
 float ArmDistance(float3 p,float3 a,float3 b)
 {
     float3 d=b-a;
     return length((p-a)-d*saturate(dot(p-a,d)/dot(d,d)));
 }

 // x is yarn colour and crease occlusion, y is relief in mm.
 float2 Purl(float2 p,float2 width,float cuff)
 {
     const float tau=6.283185307;
     float2 q=p/float2(26.,42.);
     float2 w=width/float2(26.,42.);
     float2 vis=1.-smoothstep(.10,.43,w);
     float wave=sin(tau*q.y)*vis.y;
     float across=frac(q.x+.5)-.5;
     float2 d=across+float2(-.205,.205)*wave;
     float aa=.25*w.x+.21*w.y;
     float2 rope=1.-smoothstep(.018,.158+aa,abs(d));
     float over=smoothstep(-.26,.26,cos(tau*q.y));
     float2 relief=rope*float2(.38+.62*over,1.-.62*over);
     float cable=(max(relief.x,relief.y)-.245)*vis.y;
     float rib=.24-smoothstep(.33,.415,abs(across));
     // Filter the small V of each stitch separately from the cable.
     float wale=q.x*6.+.16*wave;
     float wWale=6.*w.x+1.01*w.y;
     float row=q.y*9.+.64*abs(frac(wale)-.5);
     float stitch=cos(tau*row)*(1.-smoothstep(.22,.57,w.y*9.+.43*wWale));
     float thread=cos(tau*wale)*(1.-smoothstep(.18,.52,wWale));
     float ribbing=cos(tau*q.x*3.)*(1.-smoothstep(.16,.48,w.x*3.));
     float bend=lerp(cable+.30*rib,.42*ribbing,cuff);
     float fuzz=.17*stitch+.14*thread;
     return float2(1.+vis.x*(1.15*bend+fuzz),vis.x*(2.22*bend+.86*fuzz));
 }

 // Lay out the sleeve before posing. The same column of stitches
 // follows the garment from the shoulder through the elbow into the rib.
 float2 Pullover(float3 p,float3 px,float3 py,float3 seam,float3 sx,float3 sy)
 {
     float sleeve=smoothstep(164.,218.,seam.x);
     float2 result=0.;
     if(sleeve<1.)
     {
         float2x2 chest=float2x2(.9865,.1637,-.1637,.9865);
         result=(1.-sleeve)*Purl(mul(chest,p.xy),abs(mul(chest,px.xy))+abs(mul(chest,py.xy)),0.);
     }
     if(sleeve>0.)
     {
         float2 ring=seam.yz;
         float r2=max(dot(ring,ring),1.);
         float2 tangent=float2(-ring.y,ring.x)*(49.656342/r2);
         float2 width=abs(float2(dot(sx.yz,tangent),sx.x))+abs(float2(dot(sy.yz,tangent),sy.x));
         float theta=atan2(ring.y,ring.x+(r2<=1.?1.01:0.));
         result+=sleeve*Purl(float2(theta*49.656342,seam.x),width,smoothstep(562.,584.,seam.x));
     }
     return result;
 }

 float3 YarnNormal(float3 n,float3 dx,float3 dy,float2 dh)
 {
     float3 a=cross(dy,n),b=cross(n,dx);
     float det=dot(dx,a);
     float3 grad=(dh.x*a+dh.y*b)*sign(det)/max(abs(det),.00001);
     return normalize(n-grad*rsqrt(1.+2.1*dot(grad,grad)));
 }

 // The four proximal joints follow the authored pose. Use soft envelopes
 // so the pigment falls off naturally onto curled fingers and palms.
 float3 Grip(float3 p,float side,float facing)
 {
     float4 kx=side>0.?float4(-128,-140,-139,-122):float4(-70,-62,-65,-84);
     float4 ky=side>0.?float4(43,19,-3,-28):float4(-106,-129,-148,-166);
     float4 dx=p.x-kx,dy=p.y-ky;
     float4 joints=exp2(-.0045*dx*dx-.011*dy*dy);
     float4 rise=exp2(-.008*dx*dx-.023*(dy-4.)*(dy-4.));
     float4 hollow=exp2(-.004*dx*dx-.014*(dy+7.)*(dy+7.));
     float warmth=saturate(dot(joints,float4(1.,1.,.9,.78)));
     float roll=dot(.115*rise-.112*hollow,float4(1.,1.,.94,.86));
     float wrist=side>0.?length(p-float3(-38,2,100)):length(p-float3(-179,-110,13));
     float contact=1.-smoothstep(21.,57.,wrist);
     float underside=1.-smoothstep(14.,64.,p.z);
     // The signed hand channel also carries the opposing surface solid angle.
     float cavity=saturate(abs(side)-1.);
     float occlusion=.24*contact+.19*underside+.12*(1.-facing)+.61*cavity;
     return max(.25,1.+roll-occlusion)*float3(1.,.93,.91)*(1.-float3(.025,.20,.19)*warmth);
 }

 // Contours in unscaled head space follow the side part down around
 // the temples. Nested bands pick out bundles and finer individual hairs.
 float LockFibres(float3 h)
 {
     float3 delta=(h-float3(-21.,108.,56.))*float3(.91,1.,.51);
     float arc=length(delta)+1.79*sin(.042*h.x+.035*h.z)+.8*sin(.082*h.y);
     float bend=sin(.054*h.x-.027*h.z+.036*h.y);
     float2 cycle=float2(arc/6.15+.31*bend,arc/2.94+.13*sin(arc*.39)+.47*bend);
     float2 resolved=1.-smoothstep(.15,.48,fwidth(cycle));
     float2 fibre=cos(6.2831853*cycle)*resolved;
     return dot(fibre,float2(.63,.37));
 }
 half4 frag(vp i):SV_Target
 {
     float3 n=normalize(i.n);
     float3 v=GetWorldSpaceNormalizeViewDir(i.world);
     float3 nv=TransformWorldToViewDir(n,true);
     float facing=saturate(abs(dot(n,v)));
     float variation=saturate(fwidth(facing)*1.74);
     float2 p=float2(i.uv.x,1.-i.uv.y)*2048.;
     float2 dx=ddx(p),dy=ddy(p);
     float footprint=max(length(dx),length(dy));
     float bias=lerp(max(-.8,_Detail*.44),_Detail,smoothstep(1.,4.,footprint));
     bias=lerp(bias,max(bias,-.24),smoothstep(5.,12.,footprint));
     float3 source=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,i.uv,bias).rgb;
     float3 raw=CastLinear(source);
     float learner=1.-step(.5,abs(_PortraitAtlas-1.));
     float bustWeight=learner*saturate(_BustDetail.x);
     float3 head=mul(_BustFrame,float4(i.world,1.)).xyz*1000.;
     float x=abs(head.x),y=head.y+.075*head.x,z=head.z-.07*head.x;
     float front=z+.0036*x*x;
     float2 cheekCoord=float2(head.x,y)+float2(.08,-.24)*(z-92.);
     float2 cheekPixel=fwidth(cheekCoord);
     float mm=max(cheekPixel.x,cheekPixel.y);
     float aa=clamp(mm*.44,.35,2.6);
     float fibres=LockFibres(head);
     float glint=0.;
     if(learner>.5) CastFace(i.world,1.,source,glint);
     float3 c=CastLinear(source);
     float3 dye=sqrt(saturate(raw));
     float wool=learner*smoothstep(.027,.083,dye.g-dye.r)*(1.-smoothstep(.34,.56,dye.g));
     float poplin=learner*smoothstep(.63,.87,min(dye.g,dye.b));
     float hair=learner*smoothstep(.043,.116,dye.r-dye.b)*(1.-smoothstep(.32,.56,dye.r));

     // The spectacles stand clear of the sockets. Keep fringe, brows,
     // exposed skin and the eyes themselves out of the amber resin.
     float frame=bustWeight*smoothstep(107.7,110.7,front)*smoothstep(84.,93.,y)
                *(1.-smoothstep(137.,145.,y))*(1.-smoothstep(64.,74.,x));
     frame*=1.-smoothstep(.12,.38,raw.r);
     frame*=smoothstep(5.,12.,x)+(1.-smoothstep(5.,12.,x))*smoothstep(108.,114.,y);
     hair*=1.-frame;
     float face=bustWeight*smoothstep(50.,81.,z)*(1.-smoothstep(59.,76.,x))
               *smoothstep(14.,36.,y)*(1.-smoothstep(163.,192.,y))*(1.-frame);
     float skin=learner*smoothstep(.35,.71,c.r)*smoothstep(.074,.23,c.r-c.b);
     float u=x-36.4,t=y-116.1;
     float blink=saturate(_BustDetail.y);
     float curve=saturate(1.-u*u/(18.3*18.3));
     float opening=curve*(1.-blink);
     float mid=.061*u-2.5*blink;
     float upper=mid+9.4*opening,lower=mid-7.2*opening;
     float aperture=smoothstep(lower-aa,lower+aa,t)*(1.-smoothstep(upper-aa,upper+aa,t))
                   *smoothstep(0.,.14,opening)*face*(1.-smoothstep(107.1,109.4,front));
     skin*=1.-aperture;
     poplin*=1.-face;
     hair*=1.-face*smoothstep(89.,103.,y)*(1.-smoothstep(134.,148.,y));

     float3 book=i.folio.xyz*1000.;
     float3 bx=ddx(book),by=ddy(book);
     float3 wx=ddx(i.world)*1000.,wy=ddy(i.world)*1000.;
     float hand=learner*smoothstep(.08,.82,abs(i.folio.w));
     float2 skinPos=lerp(cheekCoord,book.xy+book.z*float2(.29,-.38),hand);
     float skinPixel=max(length(ddx(skinPos)),length(ddy(skinPos)));
     float3 albedo=c*lerp(1.,.91+.18*fibres,hair);
     float2 yarn=float2(1.,0.);
     float3 sx=ddx(i.seam),sy=ddy(i.seam);
     if(wool>.001)
     {
         yarn=Pullover(book,bx,by,i.seam,sx,sy);
         float dyeValue=clamp(.91+.09*raw.g/.046,.944,1.067);
         float3 moss=float3(.019,.032,.014)*dyeValue;
         albedo=lerp(albedo,moss*clamp(yarn.x,.38,1.99),wool);
     }
     // Derivatives outside divergent branches. Convert physical height
     // to the world scale of the posed geometry at this pixel.
     float2 dh=float2(ddx(yarn.y),ddy(yarn.y));
     float scale=sqrt((dot(wx,wx)+dot(wy,wy))/max(.0001,dot(bx,bx)+dot(by,by)));
     if(wool>.001)
     {
         n=YarnNormal(n,wx,wy,dh*scale*wool);
         nv=TransformWorldToViewDir(n,true);
     }
     albedo*=lerp(float3(1.,1.,1.),float3(.98,.87,.735),poplin);

     // Warm the skin in the shade, respecting the original mapped blush.
     albedo*=lerp(float3(1.,1.,1.),float3(1.02,.81,.695),skin);
     if(skin>.001)
     {
         float grain=Pigment(skinPos/3.75,skinPixel/3.75)
                    +.52*Pigment(skinPos.yx/6.4+12.2,skinPixel/6.4);
         albedo*=1.-float3(.166,.248,.257)*grain*skin*(1.-.68*hand);
         if(hand>.001) albedo*=lerp(float3(1.,1.,1.),Grip(book,i.folio.w,facing),hand*skin);
     }
     if(face>.001)
     {
         float cheek=exp2(-.0018*(x-40.)*(x-40.)-.0035*(y-82.)*(y-82.));
         float bridge=exp2(-.0045*x*x-.004*(y-93.)*(y-93.));
         float blush=saturate(cheek+.69*bridge)*skin*face;
         albedo*=1.+float3(.014,-.174,-.12)*blush;
         float zone=smoothstep(60.,77.,y)*(1.-smoothstep(96.,107.,y))
                   *(1.-smoothstep(52.,64.,x));
         float freckles=Pigment(cheekCoord/5.6,mm/5.6)
                       +.62*Pigment(cheekCoord.yx/3.79+16.9,mm/3.79);
         albedo*=1.-float3(.62,.77,.79)*freckles*zone*blush*_Freckles;
         // Keep the original mouth pigment. The seam rises toward the
         // corners and separates a shaded upper lip from a rounded lower lip.
         float lipWidth=1.-smoothstep(19.,28.,x);
         float pigment=smoothstep(.394,.574,raw.r-raw.g);
         float lip=face*lipWidth*smoothstep(29.,39.,y)
                  *(1.-smoothstep(52.,61.,y))*pigment;
         float seamY=43.7+.0067*x*x+.92*exp2(-.032*x*x);
         float offset=y-seamY;
         float crease=(1.-smoothstep(.27,1.06+.74*aa,abs(offset)))*lip;
         float topLip=smoothstep(-.48,.69,offset);
         float bloom=exp2(-.094*(offset+3.5)*(offset+3.5)-.0031*head.x*head.x);
         albedo*=1.-lerp(float3(.16,.39,.24),float3(.34,.60,.49),topLip)*lip;
         albedo*=1.-float3(.71,.81,.75)*crease;
         albedo+=float3(.097,.048,.037)*bloom*lip;
         float iris=length(float2(u+.58,t-.94));
         float honey=aperture*smoothstep(3.6,5.,iris)*(1.-smoothstep(6.7,8.5,iris));
         albedo+=float3(.079,.033,.007)*honey*saturate(.51-.088*t);
     }
     float shell=sin(.92*head.x+.46*y+1.4*sin(.71*y));
     float amber=smoothstep(.35,.98,shell)*(1.-smoothstep(1.4,3.6,mm));
     albedo=lerp(albedo,float3(.019,.006,.003)+float3(.137,.046,.007)*amber,frame);
     albedo*=CastLinear(_BaseColor.rgb);

     #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
         Light key=GetMainLight(ComputeScreenPos(TransformWorldToHClip(i.world)));
     #else
         Light key=GetMainLight(TransformWorldToShadowCoord(i.world));
     #endif
     float2 screenUV=GetNormalizedScreenSpaceUV(i.pos);
     AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(screenUV);
     float wrap=_Wrap+.15*skin;
     float nl=saturate((dot(n,key.direction)+wrap)/(1.+wrap));
     float visibility=key.distanceAttenuation*key.shadowAttenuation;
     float3 direct=key.color*nl*(.065*key.distanceAttenuation+.935*visibility);
 #if defined(_ADDITIONAL_LIGHTS)
     InputData inputData=(InputData)0;
     inputData.positionWS=i.world;
     inputData.normalizedScreenSpaceUV=screenUV;
 #if USE_FORWARD_PLUS
     [loop] for(uint j=0;j<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);++j)
     {
         Light fill=GetAdditionalLight(j,i.world,half4(1,1,1,1));
         direct+=fill.color*fill.distanceAttenuation*fill.shadowAttenuation*saturate((dot(n,fill.direction)+.26)/1.26)*.72;
     }
 #endif
     uint count=GetAdditionalLightsCount();
     LIGHT_LOOP_BEGIN(count)
         Light l=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
         direct+=l.color*l.distanceAttenuation*l.shadowAttenuation*saturate((dot(n,l.direction)+.26)/1.26)*.72;
     LIGHT_LOOP_END
 #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
     direct+=i.vertexLight*.72;
 #endif
     float up=saturate(.5+.5*n.y);
     float3 bounce=lerp(float3(.20,.109,.063),float3(.091,.115,.149),up);
     float3 sky=max(SampleSH(n),0.)*.81+bounce;
     float modelling=saturate(.41+.57*dot(nv,normalize(float3(-.53,.72,.45))));
     sky*=lerp(1.,.60+.68*modelling,skin);
     float soft=saturate(.37+.63*dot(nv,normalize(float3(-.71,.44,.61))));
     sky+=float3(.29,.179,.116)*soft*(skin+.3*wool+.48*hair+.42*poplin);
     sky+=float3(.084,.029,.013)*skin*(1.-nl);
     float3 irradiance=sky*ao.indirectAmbientOcclusion+direct*ao.directAmbientOcclusion;
     irradiance*=.85+.21*up;
     irradiance/=1.+.24*skin*max(irradiance-.64,0.);
     float3 lit=albedo*irradiance;
     float peak=max(lit.r,max(lit.g,lit.b));
     float shoulder=max(0.,peak-.71);
     lit*=1.-skin*shoulder*shoulder/(max(.71,peak)*(.34+shoulder));

     // Sun beyond the right shoulder. Use the view basis for orientation
     // only. All responses below depend on the actual skinned normals.
     float sun=saturate(.35+.65*dot(nv,normalize(float3(.78,.63,-.09))));
     float grazing=1.-facing;
     float rim=grazing*grazing;
     float halo=rim*rim;
     float lightAccess=lerp(.33,1.,ao.indirectAmbientOcclusion)*(.65+.35*key.shadowAttenuation);
     // Keep the warm skin and frame response. Give hair and cloth a
     // separate, concentrated tangent lobe with a fine luminous crest.
     float material=saturate(.77*poplin+.55*skin+.25*frame)*(1.-hand*.81);
     float edge=_Edge*6.66667*lightAccess;
     lit+=edge*material*float3(1.,.392,.088)*rim*(.044+sun*.79);
     lit+=edge*material*float3(1.,.695,.31)*halo*(.28+sun*2.68);
     float fine=halo*halo;
     float falloff=halo*grazing;
     float crest=fine*rim;
     float strandEdge=edge*(hair*(.78+.21*fibres)+.39*wool)*(1.-.84*variation);
     // A broad soft reflection, with a small hot core on backlit curls.
     float hot=saturate(dot(nv,normalize(float3(.7,.68,.14))));
     lit+=float3(1.,.42,.092)*hot*hot*(.031*hair*(1.+.51*fibres)+.037*wool+.02*skin);
     lit+=float3(1.,.56,.12)*rim*sun*(.078*hair+.052*wool);
     lit+=strandEdge*float3(1.,.313,.061)*falloff*(.08+.64*sun);
     lit+=strandEdge*float3(1.,.666,.254)*crest*(.31+2.24*sun);
     float3 rv=reflect(-TransformWorldToViewDir(v,true),nv);
     float skyReflection=saturate(rv.y*.74+.32);
     float sparkle=pow(saturate(dot(rv,normalize(float3(.69,.67,-.28)))),22.);
     lit+=float3(1.,.59,.24)*frame*(.052*skyReflection+.91*sparkle);
     lit+=float3(1.,.418,.172)*hair*(.002*up+.007*skyReflection*skyReflection+.016*sparkle)*(1.+.72*fibres);
     lit+=albedo*wool*float3(.096,.139,.109)*(.42+grazing)*up;
     lit+=glint*float3(1.14,1.01,.83)*smoothstep(.04,.36,facing);
     return half4(MixFog(CastToProject(max(lit,0.)),i.fog),1.);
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
