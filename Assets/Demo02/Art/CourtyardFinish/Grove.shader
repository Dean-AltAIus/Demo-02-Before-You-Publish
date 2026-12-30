Shader "Altaius/Demo02/College grove"
{
    Properties
    {
        [MainColor] _BaseColor ("Plant colour", Color) = (0.326,0.435,0.165,1)
        [ToggleUI] _Bark ("Bark", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Bark;
        CBUFFER_END

        // Global only. An unset value leaves the authored planting still.
        // x is continuous unscaled time in seconds, y is the motion setting.
        float4 _CollegeAir;
        float4 _ArcadeSun;

        struct GroveVertex
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float3 blade : TEXCOORD2;
        };

        struct GroveSurface
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float4 localAndFog : TEXCOORD2;
            float3 blade : TEXCOORD3;
        };

        // Use the same rest coordinates and phase in camera and light passes.
        // The courtyard ground is world Y = 0. Offsets are in metres, after
        // root scale, so separate meshes in a crown follow the same breeze.
        void GrovePose(GroveVertex v, out float3 p, out float3 n)
        {
            p = TransformObjectToWorld(v.positionOS);
            n = TransformObjectToWorldNormal(v.normalOS);
            float amount = saturate(_CollegeAir.y);
            UNITY_BRANCH
            if (_Bark > 0.5 || amount <= 0.0) return;

            float t = _CollegeAir.x;
            float freeStem = amount * smoothstep(0.06, 0.82, p.y);
            float crown = smoothstep(0.55, 4.8, p.y);
            const float2 wind = float2(0.8944272, 0.4472136);
            const float2 side = float2(-wind.y, wind.x);
            float along = dot(wind, p.xz);
            float across = dot(side, p.xz);

            // Wide fronts travel downwind. A slower cross current changes
            // their reach and speed without wrapping a short animation.
            float eddy = sin(0.337*t + 0.63*across - 0.21*p.y);
            float front = sin(0.739*t - 0.38*along + 0.24*p.y + 1.19*eddy);
            float gust = 0.69 + 0.31*front;
            float sway = sin(1.457*t - 0.77*along + 0.39*p.y + 0.78*eddy);
            float curl = sin(2.193*t - 1.27*along + 0.83*across + 0.55*p.y + front);
            float reach = freeStem * lerp(0.008, 0.041, crown);
            float bend = reach * (0.31*front + gust*(0.67*sway + 0.21*curl));
            float lateral = reach * (0.19*eddy + 0.17*gust*curl);

            // TEXCOORD2.y runs from petiole to tip. Only blade vertices
            // receive this second response, shared across the folded rails.
            float tip = saturate(v.blade.y) * step(0.00001, v.blade.z);
            // Whole crowns without blade rails only use the shared bend.
            float flex = 0;
            UNITY_BRANCH if (tip > 0)
            {
                float flutter = sin(6.037*t - 3.54*along + 2.02*across
                                  + 1.58*p.y + 5.7*v.blade.z + 1.71*curl);
                flex = freeStem * tip * tip * gust * (0.72*flutter + 0.28*curl);
            }
            p.xz += wind * (bend + 0.006*flex) + side * lateral;
            p.y += 0.15*bend + 0.011*flex;
            float3 axis = float3(side.x, 0.0, side.y);
            n = SafeNormalize(n + cross(axis,n) * (0.69*bend + 0.115*flex));
        }

        GroveSurface GroveVert(GroveVertex v)
        {
            GroveSurface o;
            o.blade = v.blade;
            float3 normal;
            GrovePose(v, o.positionWS, normal);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = normal;
            o.localAndFog = float4(v.positionOS, ComputeFogFactor(o.positionCS.z));
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "GroveForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroveVert
            #pragma fragment GroveFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Four lattice corners at once. All pattern coordinates remain attached
            // in world space, independent of camera and screen size.
            float GroveNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t*t*(3.0-2.0*t);
                float4 h = frac(dot(cell, float2(0.1031,0.11369)) +
                                float4(0.0,0.1031,0.11369,0.21679));
                h *= h + 33.33;
                h = frac(h*(h+h));
                float2 rows = lerp(h.xz, h.yw, t.x);
                return lerp(rows.x, rows.y, t.y);
            }

            // Fade unresolved detail to its mean before it can sparkle in motion.
            float FilteredGroveNoise(float2 p)
            {
                float2 span = fwidth(p);
                return lerp(GroveNoise(p), 0.5, smoothstep(0.34, 1.08, max(span.x,span.y)));
            }

            half3 Timber(float3 p, inout float3 n)
            {
                // The main leader turns along Y. Use both cross axes so the grain
                // wraps around the trunk without a cylindrical seam at the forks.
                float2 section = float2(0.8*p.x + 0.6*p.z, 0.8*p.z - 0.6*p.x);
                float drift = GroveNoise(float2(section.x*4.1, p.y*1.7+section.y));
                float2 warp = section + (drift-0.5)*float2(0.058,-0.034);
                float plateMask = FilteredGroveNoise(warp*7.1 + p.y*float2(1.4, -2.6));
                float fold = FilteredGroveNoise(warp*18.0 + p.y*float2(-1.9, 2.0) + plateMask*0.49);
                float fiber = FilteredGroveNoise(warp*63.0 + p.y*float2(2.9, 4.3) + fold*0.77);
                float crack = 1.0 - smoothstep(0.11,0.36,fold+0.23*(fiber-0.5));
                float flake = smoothstep(0.56,0.71,plateMask+0.13*(fold-0.5));
                float height = 0.007*fold + 0.0018*fiber - 0.004*crack + 0.002*flake;

                // Surface gradient from the same filtered relief used for colour.
                float3 dx = ddx(p), dy = ddy(p);
                float3 a = cross(dy,n), b = cross(n,dx);
                float det = dot(dx,a);
                float3 slope = (ddx(height)*a + ddy(height)*b) * sign(det) / max(abs(det),1e-8);
                n = normalize(n - slope * rsqrt(1.0 + 8.0*dot(slope,slope)));

                // Carry a little shared heartwood through the two timber materials.
                half3 bark = lerp(_BaseColor.rgb, half3(0.155,0.086,0.046), 0.26);
                bark *= lerp(half3(0.89,0.83,0.81), half3(1.26,1.36,1.52), flake);
                bark *= 1.01 + 0.37*(fold-0.5) + 0.25*(fiber-0.5) - 0.27*crack;
                return bark * lerp(0.55,1.0,smoothstep(0.02,0.47,p.y));
            }

            half4 GroveFrag(GroveSurface i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face,1.0,-1.0);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light sun = GetMainLight(shadowCoord);
                half ao = 1.0;
                half directAO = 1.0;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor occ = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    ao = occ.indirectAmbientOcclusion;
                    directAO = occ.directAmbientOcclusion;
                #endif
                half3 sunlight = sun.color * (sun.distanceAttenuation * sun.shadowAttenuation * directAO);
                half3 albedo;
                half3 diffuse;
                half3 filteredSun = 0;
                half sheen;
                float3 skyNormal;
                UNITY_BRANCH
                if (_Bark > 0.5)
                {
                    albedo = Timber(i.localAndFog.xyz,n);
                    skyNormal = n;
                    diffuse = saturate(0.93*dot(n,sun.direction)+0.07);
                    sheen = 0.012;
                }
                else
                {
                    // Broad clusters share a cool shaded heart. Smaller pools of
                    // warm light line up along the incoming light across leaf tiers.
                    float3 p = i.positionWS;
                    float mass = GroveNoise(p.xz*1.65 + p.y*float2(1.18,-0.83));
                    float2 pool = p.xz - p.y*sun.direction.xz / max(0.35,sun.direction.y);
                    float dapple = FilteredGroveNoise(pool*6.5 + mass*0.51);
                    half openness = smoothstep(0.17,0.85,0.56*mass+0.44*dapple);
                    albedo = _BaseColor.rgb * lerp(half3(0.70,0.80,0.93),half3(1.12,1.05,0.92),openness);
                    half thinness = 0.86;
                    // Modelled leaves use coordinates measured along their three vertex rails.
                    if(i.blade.z>0.0)
                    {
                        float2 uv=i.blade.xy;
                        float w=abs(uv.x);
                        float px=clamp(fwidth(uv.x),.005,.8);
                        float rib=1.-smoothstep(.012,.045+px*.47,w);
                        float branch=abs(frac((uv.y-.143*w-.036*w*w)*6.0)-.5);
                        float span=fwidth(uv.y)*6.;
                        float veins=(1.-smoothstep(.018,.081+span*.43,branch))*(1.-smoothstep(.12,.52,span));
                        float rim=smoothstep(.74,.98,w);
                        // Thicker veins transmit less light than the margins.
                        thinness = (0.82 + 0.18*uv.y + 0.14*rim) * (1.0 - 0.28*rib - 0.15*veins);
                        albedo*=.73+.28*uv.y+.18*i.blade.z+.105*rim;
                        albedo=lerp(albedo,albedo*half3(1.76,1.45,1.16),saturate(.77*rib+.44*veins)*(1.-.6*rim));
                        albedo*=lerp(half3(.77,.93,.72),half3(1.065,1.075,.97),i.blade.z);
                    }
                    skyNormal = normalize(n + float3(0,0.38,0));
                    half facing = dot(n,sun.direction);
                    half through = saturate(-facing);
                    half backlit = saturate(-dot(view,sun.direction));
                    half scatter = through * thinness * (0.47 + 0.56*backlit*backlit);
                    half3 transmission = scatter * half3(1.46,1.13,0.59);
                    diffuse = saturate(0.78*facing+0.22) + transmission;
                    diffuse *= 0.74 + 0.26*openness;
                    ao *= 0.83 + 0.17*openness;
                    // Keep a little diffuse, warm light behind the first
                    // occluding tier. Deep clusters retain their cool shadow.
                    filteredSun = sun.color * sun.distanceAttenuation * directAO
                                * (1.0 - sun.shadowAttenuation) * transmission
                                * lerp(0.035,0.19,openness*openness);
                    sheen = 0.012 * saturate(facing);
                }

                half3 ambient = SampleSH(skyNormal)*0.84 + half3(0.054,0.052,0.048);
                float3 h = SafeNormalize(view+sun.direction);
                half gloss = sheen * pow(saturate(dot(n,h)),16.0);
                half3 colour = albedo*((ambient+filteredSun)*ao + sunlight*diffuse) + sunlight*gloss;
                // Broad sky fill on upward branches and transmitted light
                // at the edges of the overlapping leaves at the garden gate.
                half exposure=smoothstep(1.2,4.2,i.positionWS.y);
                half grazing=1.-saturate(dot(n,view));
                half crown=saturate(.46+.54*n.y);
                half openSky = saturate(sun.shadowAttenuation*directAO);
                half edgeLight = grazing*grazing;
                half scatterLight=exposure*(.13+.45*crown+.58*edgeLight)*(.48+.99*openSky);
                // Cool reflected sky under the lower canopy and warm thin leaves
                // against the sun. Preserve the actual wind-deformed shadow.
                colour*=lerp(half3(.76,.83,.97),half3(1.12,1.04,.95),openSky);
                colour+=exposure*edgeLight*openSky*half3(.145,.087,.024);
                colour+=albedo*scatterLight*half3(.72,.52,.24);
                colour+=scatterLight*half3(.043,.029,.010)*grazing;
                // Low sun through the upper crown. Use each folded leaf's
                // deformed normal and the live light map to break up the glint.
                UNITY_BRANCH if(_ArcadeSun.w>.5)
                {
                    float alignment=saturate(dot(-view,_ArcadeSun.xyz));
                    // Individual sunward blades transmit light. Keep depth in the overlaps.
                    float nearSun=exp2((alignment-1.)*115.);
                    float pin=exp2((alignment-1.)*565.);
                    float bladeGlow=(.18+.82*abs(dot(n,_ArcadeSun.xyz)))*(.33+.67*openSky);
                    float thin=1.-saturate(_Bark);
                    colour*=lerp(half3(.76,.84,.89),half3(1.,.96,.88),openSky);
                    colour*=lerp(1.,.74+.26*openSky,thin);
                    float through=thin*bladeGlow*(.26+.74*exposure);
                    colour+=nearSun*through*half3(1.51,.92,.14);
                    colour+=pin*through*(.14+.86*openSky)*half3(4.45,2.26,.51);
                    colour+=pin*half3(.064,.044,.013);
                }
                return half4(MixFog(colour,i.localAndFog.w),1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroveShadowVert
            #pragma fragment GroveShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            float4 GroveShadowVert(GroveVertex v) : SV_POSITION
            {
                float3 p, n;
                GrovePose(v, p, n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir = normalize(_LightPosition-p);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                // Keep the caster bias on the lit side of folded, two-sided blades.
                n = dot(n,lightDir) < 0 ? -n : n;
                float4 clipPos = TransformWorldToHClip(ApplyShadowBias(p,n,lightDir));
                #if UNITY_REVERSED_Z
                    clipPos.z = min(clipPos.z,clipPos.w*UNITY_NEAR_CLIP_VALUE);
                #else
                    clipPos.z = max(clipPos.z,clipPos.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                return clipPos;
            }
            half4 GroveShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroveDepthVert
            #pragma fragment GroveDepthFrag
            float4 GroveDepthVert(GroveVertex v) : SV_POSITION
            {
                float3 p, n;
                GrovePose(v, p, n);
                return TransformWorldToHClip(p);
            }
            float GroveDepthFrag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroveNormalsVert
            #pragma fragment GroveNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct NormalData { float4 clip : SV_POSITION; half3 normalWS : TEXCOORD0; };
            NormalData GroveNormalsVert(GroveVertex v)
            {
                NormalData o;
                float3 p, n;
                GrovePose(v,p,n);
                o.clip=TransformWorldToHClip(p);
                o.normalWS=n;
                return o;
            }
            half4 GroveNormalsFrag(NormalData i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face,1.0,-1.0);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    return half4(PackFloat2To888(saturate(oct*0.5+0.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
    }
}
