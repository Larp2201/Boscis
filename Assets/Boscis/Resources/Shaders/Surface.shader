// Everything solid in Boscis. Soft wrapped light, shading painted into the models' vertex colours, a sky-coloured
// rim so characters stand out, optional shadows, up to 4 extra lights. Made to be cheap on Quest 2.
Shader "Boscis/Surface"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        _Smoothness ("Shine", Range(0,1)) = 0.15
        _Rim ("Rim light", Range(0,1)) = 0.35
        _Water ("Water ripples", Range(0,1)) = 0
        _Emission ("Glow", Range(0,2)) = 0
        _Baked ("Light is painted into the mesh", Range(0,1)) = 0
        [NoScaleOffset] _BumpMap ("Bumps", 2D) = "bump" {}
        _Bump ("How bumpy", Range(0,2)) = 0
        _Gain ("Texture brightness", Float) = 1
        _Tri ("Texture from three sides, times per metre (0 = the mesh has its own uv)", Float) = 0
        _Macro ("The same picture again, much bigger, for wide open ground", Range(0,1)) = 0
        _Sway ("Sways in the wind: metres at the top of a metre", Float) = 0
        _Still ("Lamplight is painted into the mesh (Stills.cs)", Float) = 0
        [HideInInspector] _HoleA0 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleB0 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleA1 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleB1 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleA2 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleB2 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleA3 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleB3 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleA4 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleB4 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleA5 ("", Vector) = (0,0,0,0)
        [HideInInspector] _HoleB5 ("", Vector) = (0,0,0,0)
        [HideInInspector] _Fall ("When it broke (Wrecks.cs)", Float) = 0
        [HideInInspector] _Pull ("", Float) = 9.8
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
            half _Rim;
            half _Water;
            half _Emission;
            half _Baked;
            half _Bump;
            half _Gain;
            float _Tri;
            half _Still;
            half _Macro;
            half _Sway;
            float4 _HoleA0, _HoleB0;
            float4 _HoleA1, _HoleB1;
            float4 _HoleA2, _HoleB2;
            float4 _HoleA3, _HoleB3;
            float4 _HoleA4, _HoleB4;
            float4 _HoleA5, _HoleB5;
            float _Fall, _Pull;
        CBUFFER_END
        // Set for the whole game by Torches.cs: up to four head torches, and one ball of darkness (Umbra).
        float4 _BoscisTorchPos[4];      // where, reach
        float4 _BoscisTorchDir[4];      // which way, cosine of the edge of the beam
        half4 _BoscisTorchColor[4];
        float _BoscisTorches;
        float4 _BoscisGloom;            // where, how big
        half4 _BoscisLamps;             // how bright the painted lamps are: good ones, flickering ones
        half _BoscisBlack;              // 1 = not a single light on (Blackout)
        float4 _BoscisMouth;            // the way out of a cave, and how far along it: past that it's as light as ever (MapLights.cs)
        half4 _BoscisOut;               // that light; w = 1: you're in a cave
        float4 _BoscisPush[3];          // your head and hands: grass gives way (Meadow.cs)
        half _BoscisFlood;              // 1 = the map is under water
        float4 _SonarAt[8], _SonarHow[8]; // the Stalker's ears (Sonar.cs)
        float _SonarOn;
        float _BoscisWoozy;             // 1 = too much beer (Woozy.cs)
        float4 _BoscisSea;              // how far the ship sailed (x, z), how high the waves are, how much wind (PirateView.cs)
        half _BoscisFine;               // 1 = this machine can afford bumps (Pace.cs)

        // Blind: only where a ring of sound goes through, and the rims of round things it just passed.
        half3 Heard(half3 col, float3 p, half3 n, half3 v)
        {
            half ring = 0, after = 0;
            for (int k = 0; k < 8; k++)
            {
                float d = _SonarAt[k].w - distance(p, _SonarAt[k].xyz);
                ring += saturate(1.0 - abs(d) * 9.0) * _SonarHow[k].x;
                half here = d < 0.0 ? 0.0 : saturate(1.0 - d / max(0.1, _SonarHow[k].y));
                after += here * here * _SonarHow[k].x;
            }
            half rim = smoothstep(0.62, 0.9, 1.0 - abs(dot(n, v)));
            half own = saturate(1.5 - 1.6 * distance(p, GetCameraPositionWS())) * rim * 0.5;
            half white = min(ring * 0.5 + min(after, 1.0) * rim * 0.85 + own, 1.0);
            return lerp(col, white.xxx, saturate(_SonarOn));
        }

        half3 TorchLight(float3 p, half3 n)
        {
            half3 sum = 0;
            int count = (int)_BoscisTorches;
            for (int k = 0; k < 4; k++)
            {
                if (k >= count) break;
                float3 d = _BoscisTorchPos[k].xyz - p;
                float dist = max(length(d), 0.001);
                half3 l = d / dist;
                half beam = smoothstep(_BoscisTorchDir[k].w, _BoscisTorchDir[k].w + 0.16, dot(-l, _BoscisTorchDir[k].xyz));
                half far = saturate(1.0 - dist / _BoscisTorchPos[k].w);
                sum += _BoscisTorchColor[k].rgb * (beam * far * far * (saturate(dot(n, l)) * 0.85 + 0.15));
            }
            return sum;
        }

        // Light that dances over everything under water: thin bright lines where two waves meet.
        half Ripples(float3 p, half3 n)
        {
            float2 q = p.xz * 1.15 + p.y * float2(0.31, 0.22);
            float t = _Time.y * 0.55;
            float a = sin(q.x * 2.1 + t * 1.9 + sin(q.y * 1.7 - t) * 1.6), b = sin(q.y * 2.4 - t * 1.6 + sin(q.x * 1.9 + t * 1.2) * 1.5);
            half k = saturate(1.0 - abs(a + b) * 0.85);
            return k * k * k * (0.25 + 0.75 * saturate(n.y));
        }

        half Gloom(float3 p)
        {
            if (_BoscisGloom.w <= 0.0) return 1.0;
            half k = smoothstep(_BoscisGloom.w * 0.35, _BoscisGloom.w, distance(p, _BoscisGloom.xyz));
            return 0.06 + 0.94 * k;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_local_fragment _ _HOLES
            #pragma multi_compile_local_vertex _ _FALL
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half4 lamps : TEXCOORD1;
                #if defined(_FALL)
                    float4 centre : TEXCOORD2;  // of its piece, and how long it waits
                    float4 speed : TEXCOORD3;   // and how long it falls
                    float4 spin : TEXCOORD4;    // axis times angle, and when it's gone (0 = it stays)
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 normalOS : TEXCOORD4;
                half3 lamp : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Spin(float3 p, float3 axis, float s, float c) { return p * c + cross(axis, p) * s + axis * dot(axis, p) * (1.0 - c); }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                #if defined(_FALL)
                    // A piece of a broken building: falls and turns by itself. Wrecks.cs does the same sum for where it ends up.
                    float since = _Time.y - _Fall, t = clamp(since - v.centre.w, 0.0, v.speed.w), turn = length(v.spin.xyz);
                    float3 axis = turn > 1e-4 ? v.spin.xyz / turn : float3(0, 1, 0);
                    turn *= t / v.speed.w;
                    float s = sin(turn), c = cos(turn);
                    float size = v.spin.w > 0.0 ? saturate((v.spin.w - since) * 2.0) : 1.0;
                    v.positionOS.xyz = v.centre.xyz + v.speed.xyz * t - float3(0, 0.5 * _Pull * t * t, 0) + Spin(v.positionOS.xyz - v.centre.xyz, axis, s, c) * size;
                    v.normalOS = Spin(v.normalOS, axis, s, c);
                #endif
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                if (_Sway > 0.0)
                {
                    float3 g = o.positionWS;
                    float high = v.positionOS.y * v.positionOS.y * 26.0;
                    float2 lean = float2(sin(_Time.y * 1.6 + g.x * 0.8 + g.z * 0.5) + 0.5 * sin(_Time.y * 4.1 + g.x * 2.7), cos(_Time.y * 1.3 + g.z * 0.9 + g.x * 0.3)) * _Sway;
                    for (uint k = 0u; k < 3u; k++)
                    {
                        float2 off = g.xz - _BoscisPush[k].xz;
                        float d = length(off) + 1e-3;
                        lean += off / d * saturate(1.0 - d * 2.2) * saturate(1.0 - abs(g.y - _BoscisPush[k].y) * _BoscisPush[k].w) * 0.16;
                    }
                    o.positionWS.xz += lean * high;
                    o.positionWS.y -= dot(lean, lean) * high * 1.5;
                }
                half crest = 0;
                if (_Water > 0.0 && _BoscisSea.z > 0.0)
                {
                    // The open sea: SeaMap.Wave does the same sum for what floats on it.
                    float2 q = o.positionWS.xz + _BoscisSea.xy;
                    float ts = _Time.y;
                    float3 a = float3(q.x * 0.11 + q.y * 0.17 + ts * 0.9, q.x * 0.23 - q.y * 0.13 + ts * 1.3, q.y * 0.41 + ts * 1.9);
                    float3 s = sin(a), c = cos(a) * float3(1.0, 0.6, 0.3);
                    float h = s.x + s.y * 0.6 + s.z * 0.3;
                    o.positionWS.y += h * _BoscisSea.z;
                    o.normalWS = normalize(half3(-(c.x * 0.11 + c.y * 0.23) * _BoscisSea.z, 1, -(c.x * 0.17 - c.y * 0.13 + c.z * 0.41) * _BoscisSea.z));
                    crest = saturate(h - 0.9) * saturate(_BoscisSea.z * 1.6);
                }
                if (_BoscisWoozy > 0.0)
                {
                    // One pint too many: the world breathes, more the further away it is.
                    float3 w = o.positionWS;
                    float away = min(1.0, distance(w, GetCameraPositionWS()) * 0.16), tw = _Time.y;
                    o.positionWS += float3(sin(w.y * 1.1 + w.z * 0.45 + tw * 1.3), sin(w.x * 0.55 + w.z * 0.4 - tw * 1.05) * 0.6, cos(w.x * 0.5 - w.y * 0.9 + tw * 1.15)) * 0.24 * away * _BoscisWoozy;
                }
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = half4(FastSRGBToLinear(v.color.rgb) * (1.0 + crest * 2.2), v.color.a);
                o.normalOS = v.normalOS;
                o.uv = float3(v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw, 0);
                if (_Tri > 0.0)
                {
                    // In metres, however the part is scaled.
                    float4x4 m = GetObjectToWorldMatrix();
                    o.uv = v.positionOS.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)) * _Tri;
                }
                if (_Still > 0.0) o.lamp = v.lamps.rgb * _BoscisLamps.x + v.lamps.w * _BoscisLamps.y * half3(1.0, 0.93, 0.8);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 Lit(Light light, half3 n, half3 v, half3 albedo, half gloss)
            {
                half ndl = dot(n, light.direction);
                half wrap = saturate(ndl * 0.72 + 0.28);          // light creeps a little past the edge: softer, more cartoony
                half3 h = SafeNormalize(light.direction + v);
                half power = exp2(2.0 + _Smoothness * 6.5);
                half spec = pow(saturate(dot(n, h)), power) * gloss * step(0.0, ndl);
                half atten = light.distanceAttenuation * light.shadowAttenuation;
                return (albedo * wrap * wrap * 1.25 + spec) * light.color * atten;
            }

            half2 Bumps(float2 uv) { return (SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).rg * 2.0 - 1.0) * _Bump; }

            /// The texture's colour; bends the normal along with its bumps.
            half3 Skin(Varyings i, inout half3 n)
            {
                if (_Tri > 0.0)
                {
                    half3 o = normalize(i.normalOS), w = o * o;
                    w *= w;
                    w /= w.x + w.y + w.z;
                    // Headsets that have to save look at it from one side only: the one it faces most.
                    if (_BoscisFine <= 0.0 && _Baked <= 0.0)
                    {
                        float3 ddxUv = ddx(i.uv), ddyUv = ddy(i.uv);
                        float2 at = i.uv.xy, dx = ddxUv.xy, dy = ddyUv.xy;
                        if (w.x > w.y && w.x > w.z) { at = i.uv.zy; dx = ddxUv.zy; dy = ddyUv.zy; }
                        else if (w.y > w.z) { at = i.uv.xz; dx = ddxUv.xz; dy = ddyUv.xz; }
                        return SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, at, dx, dy).rgb;
                    }
                    half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.zy).rgb * w.x + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xz).rgb * w.y
                        + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb * w.z;
                    if (_Bump * _BoscisFine > 0.0)
                    {
                        half2 x = Bumps(i.uv.zy) * w.x, y = Bumps(i.uv.xz) * w.y, z = Bumps(i.uv.xy) * w.z;
                        n = normalize(TransformObjectToWorldNormal(o + half3(y.x + z.x, x.y + z.y, x.x + y.y)));
                    }
                    return c;
                }
                if (_Bump * _BoscisFine > 0.0)
                {
                    // Which way the picture runs over the surface, from how it changes between neighbouring pixels.
                    float3 px = ddx(i.positionWS), py = ddy(i.positionWS);
                    float2 ux = ddx(i.uv.xy), uy = ddy(i.uv.xy);
                    float3 a = cross(py, n), b = cross(n, px);
                    float3 t = a * ux.x + b * uy.x, u = a * ux.y + b * uy.y;
                    float k = rsqrt(max(max(dot(t, t), dot(u, u)), 1e-20)) * (dot(px, a) < 0.0 ? -1.0 : 1.0);
                    half2 bump = Bumps(i.uv.xy);
                    n = normalize(n + (t * bump.x + u * bump.y) * k);
                }
                half3 near = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb;
                if (_Macro > 0.0) near *= lerp(1.0, SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv.yx * 0.083 + 0.37, 4.0).rgb * 2.0, _Macro);
                return near;
            }

            #if defined(_HOLES)
            // Bullet holes (Avatar/Holes.cs). A: where it went in, how wide. B: from there to where it came out, and a number that makes every hole different.
            // Both in the mesh's own space; s brings that to metres, however the part is stretched. Below 1 = inside the hole.
            float Hole(float3 p, float3 s, float4 a, float4 b)
            {
                if (a.w <= 0.0) return 9.0;
                float3 d = (p - a.xyz) * s, w = b.xyz * s;
                float len = max(length(w), 1e-4);
                w /= len;
                float t = dot(d, w), k = saturate(t / len);
                float3 q = d - w * t;
                float r = length(q);
                float3 n = q / max(r, 1e-5);
                float torn = sin(dot(n, float3(4.1, 3.3, 3.7)) + b.w) * 0.09 + sin(dot(n, float3(9.7, 11.3, 8.9)) + b.w * 2.3) * 0.06;
                return r / (a.w * lerp(1.0, 1.4, k) * (1.0 + torn * lerp(0.6, 1.5, k)));
            }

            half Holes(float3 ws)
            {
                float4x4 m = GetObjectToWorldMatrix();
                float3 s = float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)), p = TransformWorldToObject(ws);
                float near = min(min(min(Hole(p, s, _HoleA0, _HoleB0), Hole(p, s, _HoleA1, _HoleB1)), min(Hole(p, s, _HoleA2, _HoleB2), Hole(p, s, _HoleA3, _HoleB3))),
                    min(Hole(p, s, _HoleA4, _HoleB4), Hole(p, s, _HoleA5, _HoleB5)));
                clip(near - 1.0);
                half rim = saturate((1.8 - near) / 0.8);
                return rim * rim * (3.0 - 2.0 * rim);
            }
            #endif

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normalWS), even = n;
                half3 skin = Skin(i, n) * _Gain;
                if (_Water > 0.0)
                {
                    float2 p = i.positionWS.xz + _BoscisSea.xy;
                    float t = _Time.y;
                    n.x += (sin(p.x * 2.3 + t * 1.3) + sin(p.y * 3.1 - t * 1.7) * 0.7) * 0.10 * _Water;
                    n.z += (sin(p.y * 2.7 + t * 1.1) + sin((p.x + p.y) * 1.9 + t * 1.5) * 0.7) * 0.10 * _Water;
                    n = normalize(n);
                }
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 paint = skin * _BaseColor.rgb;
                half3 albedo = paint * i.color.rgb;
                #if defined(_HOLES)
                    half wet = Holes(i.positionWS);
                    albedo = lerp(albedo, half3(0.13, 0.004, 0.006), wet * 0.94);
                #endif
                half3 torch = TorchLight(i.positionWS, n);
                half gloom = Gloom(i.positionWS);
                if (_BoscisFlood > 0.0) { albedo = albedo * half3(0.74, 0.97, 1.06) * (1.0 + Ripples(i.positionWS, n) * 1.1); }
                // The mesh knows how light it is, but not about the texture's bumps: lit a little from above.
                if (_Baked > 0.0) albedo *= (1.0 - _BoscisBlack) * saturate(1.0 + dot(n - even, half3(0.25, 0.8, 0.35)) * 0.9);
                UNITY_BRANCH if (_SonarOn > 0.99) return half4(Heard(0, i.positionWS, even, v), 1);
                if (_Baked > 0.0 && _SonarOn > 0.0) return half4(Heard((albedo + paint * torch * 0.75) * gloom, i.positionWS, even, v), 1);
                if (_Baked > 0.0) return half4(MixFog((albedo + paint * torch * 0.75) * gloom, i.fogFactor), 1);
                half gloss = _Smoothness * _Smoothness * 0.7 * min(skin.g, 1.5);
                #if defined(_HOLES)
                    gloss = lerp(gloss, 0.5, wet);
                #endif

                half3 ambient = SampleSH(n);
                half3 col = albedo * ambient;

                #if defined(_MAIN_LIGHT_SHADOWS)
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1));
                #else
                    Light sun = GetMainLight();
                #endif
                col += Lit(sun, n, v, albedo, gloss);

                // Things that never move have their lamps painted in already; only what moves asks the real ones.
                if (_Still > 0.0) col += albedo * i.lamp * saturate(1.0 + dot(n - even, half3(0.25, 0.8, 0.35)) * 0.9);
                #if defined(_ADDITIONAL_LIGHTS)
                else
                {
                    uint count = GetAdditionalLightsCount();
                    for (uint k = 0u; k < count; k++)
                        col += Lit(GetAdditionalLight(k, i.positionWS), n, v, albedo, gloss);
                }
                #endif

                col += albedo * torch;
                if (_BoscisOut.w > 0.0)
                {
                    half past = saturate(dot(i.positionWS, _BoscisMouth.xyz) - _BoscisMouth.w);
                    col += albedo * _BoscisOut.rgb * past * (0.8 + 0.4 * n.y);
                    i.fogFactor = lerp(i.fogFactor, max(i.fogFactor, 0.92), past);
                }
                half edge = 1.0 - saturate(dot(n, v));
                half fres = edge * edge * edge;
                col += SampleSH(half3(0, 1, 0)) * fres * (_Rim * (0.25 + albedo) + _Smoothness * _Smoothness * 0.5);
                col *= gloom;
                col += albedo * _Emission * (1.0 - _BoscisBlack);

                half alpha = saturate(_BaseColor.a + fres * _Smoothness * (1.0 - _BaseColor.a)) * i.color.a;
                col = MixFog(col, i.fogFactor);
                if (_SonarOn > 0.0) col = Heard(col, i.positionWS, even, v);
                return half4(col, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V shadowVert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = c;
                return o;
            }
            half4 shadowFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V depthVert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }
            half4 depthFrag(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
