// Follow the skinned face using the same head transform as Faculty.hlsl.
// Measurements below are millimetres, in the original unscaled head space.
// All colour work here is in linear light.
float3 CastLinear(float3 c)
{
#if defined(UNITY_COLORSPACE_GAMMA)
    return c*c;
#else
    return c;
#endif
}

float3 CastToProject(float3 c)
{
#if defined(UNITY_COLORSPACE_GAMMA)
    return sqrt(max(0.0,c));
#else
    return c;
#endif
}

// The collar is not rigidly attached to the head. Locate the colour spill
// on the garment islands themselves so the repairs follow shoulder motion.
void CastTailoring(float2 uv, float lead, float colleague, inout float3 source)
{
    float3 c = CastLinear(source);
    if (lead > .5)
    {
        // Small pale flecks inside the wine lapel and sleeve, excluding
        // neighbouring neck, hair and hand islands.
        bool stain = all(abs(uv-float2(1301,952)) < float2(13,17)) ||
                     all(abs(uv-float2(1041,977)) < float2(13,14)) ||
                     all(abs(uv-float2(1051,1025)) < float2(8,10)) ||
                     all(abs(uv-float2(1793,68)) < float2(12,7));
        if (stain)
            c = lerp(c,float3(.094,.009,.034),smoothstep(.021,.077,c.g));
    }
    else if (colleague > .5)
    {
        // Keep the poplin and lanyard, but return the pale shirt overspray
        // outside the collar to the surrounding camel tweed.
        bool roll = all(abs(uv-float2(1134,1664)) < float2(30,36)) ||
                    all(abs(uv-float2(1273,277)) < float2(13,19)) ||
                    all(abs(uv-float2(920,20)) < float2(24,13));
        if (roll)
        {
            float bleed = smoothstep(.10,.29,c.b)*(1.0-smoothstep(.60,.89,c.b));
            c = lerp(c,float3(.27,.17,.095),.86*bleed);
        }
        // Preserve the blue of the strap but soften its electric highlights.
        float strap = smoothstep(.12,.43,c.b-c.r)*(1.0-smoothstep(.04,.16,c.g));
        c *= lerp(1.0,float3(1.0,.86,.52),strap);
    }
    source = CastToProject(c);
}

void CastFace(float3 world, float learner, inout float3 source, out float glint)
{
    glint = 0;
    float3 p = mul(_BustFrame,float4(world,1)).xyz * 1000.0;
    float x = abs(p.x);
    float y = p.y + .075*p.x;
    float z = p.z - .07*p.x;
    // Compute derivatives before any spatial rejection or blink condition.
    float2 pixel = fwidth(float2(p.x,y));
    float aa = clamp(max(pixel.x,pixel.y)*.44,.35,2.6);
    if (_BustDetail.x < .001) return;
    if (learner < .5 && y < 18 && y > -82 && z > 32)
    {
        // The shirt collar sits in front of the neck. Suppress blue spill
        // only on the recessed side of this seam, clear of the turned tips.
        float3 neck = CastLinear(source);
        float limit = 95-.011*x*x;
        float edge = (1-smoothstep(limit-5,limit+2,z))*(1-smoothstep(45,60,x));
        float blue = smoothstep(.012,.105,neck.b-neck.r);
        float shade = saturate(.26+neck.g);
        float3 tone = lerp(float3(.49,.20,.104),float3(.997,.458,.255),shade);
        source = CastToProject(lerp(neck,tone,blue*edge));
        return;
    }
    if (y < 89 || z < 52) return;

    float3 c = CastLinear(source);
    // Pale atlas streaks on the raised locks. Retain the softer, lower
    // hairline near the forehead and luminous edges of the original sculpt.
    if (y > 195)
    {
        float crown = smoothstep(202,214,y)*smoothstep(.074,.34,c.r);
        c = lerp(c,float3(.045,.014,.005)+.042*c,crown*_BustDetail.x);
        source = CastToProject(c);
        return;
    }
    if (x > 68 || y > 168) return;

    float u = x - lerp(32.2,36.4,learner);
    float t = y - lerp(127.6,116.1,learner);
    float area = smoothstep(4,10,x)*(1.0-smoothstep(lerp(60,56,learner),lerp(68,64,learner),x));
    area *= smoothstep(-23,-14,t)*(1.0-smoothstep(lerp(24,35,learner),lerp(32,44,learner),t));
    area *= smoothstep(lerp(62,72,learner),lerp(80,87,learner),z)*_BustDetail.x;
    if (learner > .5)
    {
        // Compensate for the curvature of the face. The glasses stand
        // forward of the brow ridge. Keep the sweep of the fringe on +X.
        area *= 1.0-smoothstep(107.1,109.4,z+.0036*x*x);
        area *= 1.0-smoothstep(136,144,y)*smoothstep(32,46,p.x+.55*(y-145));
    }
    if (area < .001) return;

    // Reject baked dark pupils and brows over the full eyelid excursion.
    // Preserve natural variations in the nearby cheeks and temples.
    float3 baseSkin = lerp(float3(.976,.453,.255),float3(.989,.544,.357),learner);
    float3 skin = lerp(baseSkin,c,.4*smoothstep(.68,.95,c.r));
    float socket = exp2(-.0021*u*u-.0058*(t-6)*(t-6));
    skin *= 1.0-float3(.17,.29,.33)*socket;

    float browHeight = lerp(17.8,28.2,learner);
    float arch = browHeight + .070*u - .0066*u*u;
    float browEdge = abs(t-arch);
    float taper = smoothstep(-24,-19,u)*(1.0-smoothstep(12,26,u));
    float halfBrow = lerp(3.6,2.65,learner)*taper;
    float brow = (1.0-smoothstep(halfBrow*.45,halfBrow+aa,browEdge))*taper;
    skin = lerp(skin,lerp(float3(.036,.011,.006),float3(.080,.025,.010),learner),brow*.98);

    float blink = saturate(_BustDetail.y);
    float span = lerp(15.7,18.3,learner);
    float curve = saturate(1.0-(u*u)/(span*span));
    float mid = .061*u-lerp(1.6,2.5,learner)*blink;
    float open = curve*(1.0-blink);
    float upper = mid + open*lerp(6.2,9.4,learner);
    float lower = mid - open*lerp(4.7,7.2,learner);
    float aperture = smoothstep(lower-aa,lower+aa,t)*(1.0-smoothstep(upper-aa,upper+aa,t));
    aperture *= smoothstep(0,.14,open);

    // Dark limbus, lower iris bounce and a recessed pupil. Both reflections
    // lean toward the same side of the window and vanish with the lids.
    float radius = lerp(5.9,8.6,learner);
    float2 iris = float2(u+.58,t-.94);
    float distanceToCenter = length(iris);
    float3 brown = lerp(float3(.051,.016,.008),float3(.255,.091,.022),saturate(.45-iris.y/radius));
    brown *= 1.0-.71*smoothstep(radius*.66,radius,distanceToCenter);
    brown = lerp(float3(.009,.004,.003),brown,smoothstep(.48*radius-aa,.54*radius+aa,distanceToCenter));
    float3 sclera = lerp(float3(.62,.39,.29),float3(.89,.808,.695),curve);
    float3 eye = lerp(brown,sclera,smoothstep(radius-aa,radius+aa,distanceToCenter));
    eye *= .62+.38*smoothstep(0,5,upper-t);
    float lidSpan = smoothstep(-span-1,-span+4,u)*(1.0-smoothstep(span-2,span+2,u));
    float lash = 1.0-smoothstep(.32,1.30+aa,abs(t-upper));
    float crease = 1.0-smoothstep(.25,1.15+aa,abs(t-upper-3.6));
    skin *= 1.0-lidSpan*.20*crease*(1.0-blink);
    float3 detail = lerp(skin,eye,aperture);
    detail = lerp(detail,float3(.049,.015,.010),.96*lash*lidSpan);
    float2 spot = iris + float2(sign(p.x)*.31,-.30)*radius;
    float size = lerp(1.02,1.58,learner);
    float variance = size + .46*aa*aa;
    glint = exp2(-dot(spot,spot)/variance)*(size/variance)*area*aperture;
    source = CastToProject(lerp(c,detail,area));
}
