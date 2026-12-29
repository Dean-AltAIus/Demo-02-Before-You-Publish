// Millimetre measurements in ModuleLead's head space. The two baked
// eyes sit at different heights on the original weighted sculpture.
float4x4 _BustFrame;
float4 _BustDetail;
float4x4 _FacultyClasp;

void FacultyFinish(float3 world, float3 n, float3 v, float2 atlas, inout float3 source, out float glint, out float bronze)
{
    glint=0; bronze=0;
    float3 p=mul(_BustFrame,float4(world,1)).xyz*1000;
    float x=abs(p.x);
    float y=p.y+.075*p.x;
    float z=p.z-.056*p.x;
    float blur=clamp(fwidth(y)*.42,.44,2.5);
    // Preserve the existing weighted pin. Limit the enamel and brass to its
    // pale resin in the lower spine frame, away from paper and the shirt.
    float3 pin=mul(_FacultyClasp,float4(world,1)).xyz-float3(-.37,2.03,15.95);
    if(abs(pin.x)<3.2 && abs(pin.y)<6.8 && abs(pin.z)<4.8 && _BustDetail.x>.001)
    {
        float resin=smoothstep(.28,.54,min(source.g,source.b));
        float edge=smoothstep(1.85,2.31,abs(pin.x)) + smoothstep(2.82,3.22,abs(pin.y));
        float3 finish=lerp(float3(.013,.054,.083),float3(.57,.309,.079),saturate(edge));
        source=lerp(source,finish*(.76+.53*saturate(dot(n,v))),resin);
    }
    if(_BustDetail.x<.001 || y<84 || y>175 || z<69 || x>78) return;

    // The separate frame stands proud of the face. Restore a tortoiseshell
    // finish where hair and skin colours bled across the original UV seams.
    // UV islands of the nose and forehead are separate from the frame.
    bool bridge=all(abs(atlas-float2(1216,344))<float2(63,44)) ||
                all(abs(atlas-float2(71,333))<float2(21,43)) ||
                all(abs(atlas-float2(681,2020))<float2(18,23));
    float rimLimit=lerp(115.9,110,smoothstep(10,37,x));
    float frame=smoothstep(rimLimit-1.2,rimLimit+.5,z);
    frame*=smoothstep(94,98,y)*(1-smoothstep(135,138,y));
    frame*=smoothstep(8,13,x)+(1-smoothstep(8,13,x))*smoothstep(118,121,y);
    frame*=1-smoothstep(65,71,x);
    if(bridge) frame=0;
    bronze=frame*_BustDetail.x;
    float ripple=sin(p.x*.37+y*.51+2*sin(y*.6));
    source=lerp(source,float3(.075,.03,.012)+float3(.013,.008,.004)*ripple,bronze*.998);

    float area=smoothstep(67,82,z)*(1-smoothstep(114,117,z));
    if(bridge) area=smoothstep(108,119,y);
    area*=smoothstep(0,5,x)*(1-smoothstep(58,70,x))*smoothstep(96,111,y)*(1-smoothstep(158,167,y));
    area*=_BustDetail.x*(1-frame);
    float u=x-34.5;
    float t=y-119.4;
    float3 skin=float3(.84,.51,.356);
    float3 tint=lerp(skin,float3(.51,.209,.127),.34*exp2(-.0023*u*u-.008*(t-7)*(t-7)));
    float browArc=27+.026*u-.007*u*u;
    float along=saturate((u+25)/47);
    float taper=smoothstep(-26,-20,u)*(1-smoothstep(16,27,u));
    float brow=(1-smoothstep(1.1*taper,3.1*taper+blur,abs(t-browArc)))*taper;
    tint=lerp(tint,float3(.107,.053,.036),brow*(.9-.24*along));

    float eyeWidth=saturate(1-u*u/299);
    float opening=eyeWidth*(1-_BustDetail.y);
    float mid=.042*u-2.4*_BustDetail.y;
    float top=mid+7.55*opening, bottom=mid-5.3*opening;
    float inside=smoothstep(bottom-blur,bottom+blur,t)*(1-smoothstep(top-blur,top+blur,t));
    inside*=smoothstep(0,.12,opening);
    float iris=length(float2(u+.7,t-1.35));
    float3 white=lerp(float3(.48,.264,.188),float3(.94,.839,.717),saturate((top-t)*.22));
    float3 hazel=lerp(float3(.03,.011,.006),float3(.36,.142,.048),saturate((4-t)*.112));
    hazel*=.6+.4*smoothstep(0,2,6.5-iris);
    hazel=lerp(float3(.012,.005,.003),hazel,smoothstep(2.4,3.9,iris));
    float3 eye=lerp(hazel,white,smoothstep(6.1-blur,6.1+blur,iris));
    tint=lerp(tint,eye,inside);
    float lid=(1-smoothstep(.4,1.45+blur,abs(t-top)))*smoothstep(-17,-11,u)*(1-smoothstep(14,20,u));
    tint=lerp(tint,float3(.069,.023,.017),lid*.94);
    float2 spot=float2(u+sign(p.x)*2,t-3);
    glint=exp2(-dot(spot,spot)/(1.1+blur*blur*.34))*inside*area;
    source=lerp(source,tint,area);
}
