// The way into a map (UI/Portal.cs): 0 = the hole in the air with the place behind it, 1 = the tunnel you fall through, all round your head,
// and the hole at its end through which you see where you've come out.
Shader "Boscis/Portal"
{
    Properties
    {
        _MainTex ("Where it goes", 2D) = "black" {}
        _Glow ("Its colour", Color) = (0.3, 0.7, 1, 1)
        _Kind ("0 gate, 1 tunnel", Float) = 0
        _Open ("How far it's open", Range(0,1)) = 1
        _Speed ("How far you've come", Float) = 0
        _Alpha ("How solid", Range(0,1)) = 1
        [HideInInspector] _ZTest ("", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [_ZTest]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Glow;
                float _Kind, _Open, _Speed, _Alpha, _ZTest;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 eye : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.at = v.positionOS.xyz;
                o.eye = TransformWorldToObject(GetCameraPositionWS());
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1137)); p += dot(p, p.yx + 19.19); return frac((p.x + p.y) * p.x * 7.13); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y;
                if (_Kind < 0.5)
                {
                    // A slit that tears open into a round hole. Its edge burns, and the place behind it turns in it.
                    float2 p = i.at.xy;                                   // -1 to 1
                    float wide = max(0.02, saturate(_Open * 1.6 - 0.35)), tall = saturate(_Open * 2.2);
                    float2 q = p / float2(wide, max(0.02, tall)) * 1.28;
                    float r = length(q), a = atan2(q.y, q.x);
                    float ragged = (Noise(float2(a * 2.2 + 9.0, t * 2.4)) - 0.5) * 0.16 + (Noise(float2(a * 7.0 + 3.0, t * 5.0)) - 0.5) * 0.08;
                    ragged *= smoothstep(3.14, 2.7, abs(a)) ;
                    float d = r + ragged - 1.0;
                    float inside = smoothstep(0.02, -0.02, d);
                    float turn = (1.0 - saturate(r)) * 2.6 * sin(t * 0.7) + pow(saturate(r), 6.0) * 3.0 - t * 0.25 * pow(saturate(r), 3.0);
                    float s = sin(turn), c = cos(turn);
                    float2 back = p - i.eye.xy / max(0.4, abs(i.eye.z)) * 0.55;    // seen through a window: it lies behind it
                    back = float2(back.x * c - back.y * s, back.x * s + back.y * c);
                    half3 pic = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, back * float2(0.30, 0.42) + 0.5, 0).rgb;
                    float rays = Noise(float2(a * 3.0 + turn * 2.0, r * 3.0 - t * 3.0));
                    half3 light = pic * (1.15 - 0.6 * r * r) * inside + _Glow.rgb * rays * rays * r * r * 1.6 * inside;
                    float rim = exp2(-abs(d) * 26.0), halo = exp2(-max(0.0, d) * 7.0) * step(0.0, d);
                    float spark = step(0.86, Noise(float2(a * 16.0, r * 12.0 - t * 9.0))) * exp2(-abs(d - 0.08) * 12.0);
                    float edge = saturate(1.0 - max(abs(p.x), abs(p.y))) * 6.0;  // never the square it's drawn on
                    light += (_Glow.rgb * (rim * 2.4 + halo * 0.45) + half3(1, 1, 1) * (rim * rim * 0.9 + spark * 1.2)) * saturate(edge);
                    return half4(light, inside) * _Alpha;
                }
                // The tunnel: which way you look from the middle of your head. +Z is where you're going.
                float3 n = normalize(i.at - i.eye);
                float off = acos(clamp(n.z, -1.0, 1.0));                       // 0 = straight ahead
                float a = atan2(n.y, n.x);
                float deep = 1.0 / max(0.05, tan(min(off, 1.55)));
                float bend = sin(deep * 0.7 - t * 1.1) * 0.35;
                float2 uv = float2(a / 6.2832 * 2.0 + deep * 0.10 + bend * 0.2, deep * 0.28 + _Speed);
                half3 pic = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 2).rgb;
                float seam = smoothstep(3.1416, 2.9, abs(a));                    // where the picture meets itself
                float lines = Noise(float2(a * 9.0, deep * 1.3 + _Speed * 5.0));
                lines = lines * lines * lines * lines;
                half3 light = pic * (0.35 + 0.5 * seam) + _Glow.rgb * (lines * 2.2 + 0.05) + half3(1, 1, 1) * lines * lines * 1.5;
                light *= smoothstep(9.0, 1.0, deep) * 0.9 + 0.1;
                light += _Glow.rgb * exp2(-off * 9.0) * 1.4;                     // the light at the end of it
                // The end of the tunnel opens and you see the new place through it.
                float hole = _Open * 3.6;
                float ragged = (Noise(float2(a * 2.5 + 5.0, t * 2.0)) - 0.5) * 0.22 * seam;
                float d = off + ragged - hole + 0.12;
                float solid = _Open <= 0.001 ? 1.0 : smoothstep(-0.02, 0.02, d);
                float rim = _Open <= 0.001 ? 0.0 : exp2(-abs(d) * 15.0) * saturate((3.0 - off) * 2.0);
                return half4(light * solid + (_Glow.rgb * 1.6 + 0.5) * rim, solid) * _Alpha;
            }
            ENDHLSL
        }
    }
}
