void ExteriorAge(float3 p,float3 world,float3 v,float2 st,inout float3 base,
                 inout float3 n,inout float3 sheen,inout float spec,inout float gloss)
{
    if(_ExposureZone<.5 || _Age<.001)return;
    float3 cleanSheen=sheen;
    float cleanSpec=spec, cleanGloss=gloss;
    bool door=_ExposureZone<1.5;
    bool plaque=_ExposureZone>=1.5 && _ExposureZone<2.5;
    bool canvas=_ExposureZone>=2.5 && _ExposureZone<3.5;
    float lip=0,handle=0,dust=0;
    if(door)
    {
        // Distances to the two hinged leaves and their raised mouldings.
        float u=dot(float2(abs(p.x)-1.56,p.z-.21),float2(.61145,.79128));
        st=float2(u,p.y);
        float2 rim=abs(float2(u-.402,p.y<1.205?p.y-.7165:p.y-1.9225))-float2(.2645,p.y<1.205?.3905:.6175);
        float frame=max(rim.x,rim.y);
        float outline=min(abs(frame+.019),abs(frame+.064));
        float outer=min(min(abs(.83-u),abs(u-.008)),min(abs(p.y-.015),abs(2.90-p.y)));
        lip=1-smoothstep(.002,.016,min(outer,outline));
        handle=1-smoothstep(.036,.16,length(float2(u-.747,(p.y-1.22)*.46)));
        dust=1-smoothstep(.035,.41,p.y);
    }
    if(plaque)
    {
        st=p.xy;
        float margin=min(1.511-abs(p.x),.239-abs(p.y));
        lip=1-smoothstep(.003,.024,abs(margin-.025));
        handle=1-smoothstep(.02,.079,length(abs(st)-float2(1.409,.155)));
        dust=smoothstep(.10,.245,-st.y);
    }
    if(canvas)st=float2(p.x,-p.y-.78*p.z);
    float aa=max(length(ddx(st)),length(ddy(st)));
    float2 q=st+world.xz*float2(.17,.137);
    float4 a=SAMPLE_TEXTURE2D(_WearField,sampler_WearField,q*float2(.89,.62));
    float4 b=SAMPLE_TEXTURE2D(_WearField,sampler_WearField,q.yx*2.26+float2(.17,.33));
    float fade=saturate(.49+1.73*(a.b-.5)+.65*(b.b-.5));
    float cut=saturate(.18+.85*a.a+.71*b.a+.26*(1-fade));
    n=normalize(n+float3(a.x+b.y-1,a.y+b.x-1,a.x-a.y)*_Age*(canvas?.49:.24));
    float3 dye=base;
    if(_Finish>6.5)
    {
        float oxide=smoothstep(.71,.96,cut)*(1-.7*handle);
        dye=lerp(dye*(.66+.53*fade),float3(.047,.074,.051),oxide*.53);
        sheen*=.65+.63*fade;
        sheen+=base*(.24*smoothstep(-.24,.85,reflect(-v,n).y)+.12*handle);
        spec*=1.2-.54*cut;
    }
    else if(canvas)
    {
        // Fading between the six panels and runoff down the fall line.
        float crossfall=abs(frac(st.x/.65+.5)-.5)*.65;
        float band=1-smoothstep(.003,.010+aa,crossfall);
        float crease=exp2(-crossfall*26.);
        float hem=min(abs(p.z-2.786+.062*abs(sin(4.83322*p.x))),abs(abs(p.x)-1.918));
        float seam=1-smoothstep(.003,.01+aa,hem);
        float rain=noise(float2(st.x*33,st.y*1.5)+a.b*.94);
        float exposed=saturate(.16+.55*fade+.22*saturate(n.y+.22)+.18*rain-.25*crease);
        dye*=.72+.41*fade+.17*rain-.42*crease-.33*band;
        dye+=float3(.052,.049,.03)*exposed*exposed;
        dye+=float3(.18,.152,.072)*seam+float3(.016,.028,.019)*crease;
        dye*=1-.23*smoothstep(.69,.98,cut);
    }
    else
    {
        float grain=noise(float2(st.x*155,st.y*5)+a.b*2);
        float variation=(grain-.5)*(1-smoothstep(.002,.009,aa));
        float usage=lip*.88+handle*.64+dust*.67;
        float rubbed=saturate(usage*(.34+.76*fade));
        float chips=smoothstep(.65,.93,cut+usage*.145)*saturate(lip+.36*handle+.4*dust);
        if(door)
        {
            // Raised mouldings abrade before recessed enamel. Expose the
            // warm undercoat in small broken flecks, not across whole panels.
            float scratch=noise(st*float2(48,360)+float2(5.2,2.3)*a.b);
            float edgeWear=saturate((lip+.56*handle+.47*dust)
                *smoothstep(.42,.79,.56*scratch+.29*b.b+.22*cut+.08*lip));
            edgeWear*=1-smoothstep(.003,.018,aa);
            dye*=float3(.82,.83,.70)*(.94+.14*fade+.18*variation);
            dye+=float3(.017,.021,.024)*(.55+.56*fade+.65*rubbed);
            dye=lerp(dye,float3(.265,.148,.071),saturate(.43*chips+.79*edgeWear));
            dye*=1-dust*(.51-.21*fade);
            sheen*=.65;
        }
        else if(plaque)
        {
            float sky=saturate(.45+.62*reflect(-v,n).y);
            dye*=.875+.235*fade;
            dye+=float3(.008,.007,.005)*fade;
            sheen+=float3(.036,.040,.043)*sky*sky*(.36+.50*fade);
            dye=lerp(dye,float3(.22,.124,.042),chips*.35);
        }
        else dye*=.77+.4*fade;
        sheen+=float3(.031,.028,.019)*rubbed;
        spec*=1.-.45*cut;
        gloss*=.78+.38*fade;
    }
    base=lerp(base,dye,_Age);
    sheen=lerp(cleanSheen,sheen,_Age);
    spec=lerp(cleanSpec,spec,_Age);
    gloss=lerp(cleanGloss,gloss,_Age);
}
