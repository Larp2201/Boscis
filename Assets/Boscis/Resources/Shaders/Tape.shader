// An old camcorder: lines, noise, dark corners and a band of snow that rolls over the picture. No copy of the picture is needed:
// the first pass multiplies what's there (0.5 = leave it), the second adds the white bits. Cheap enough for the Quest.
Shader "Boscis/Tape"
{
    Properties { _Glitch ("Glitch", Float) = 0  _Noise ("Noise", Float) = 0.16  _Seed ("Seed", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Overlay+50" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Glitch, _Noise, _Seed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(v.positionOS.xy, UNITY_NEAR_CLIP_VALUE, 1);
                o.at = v.positionOS.xy;
                return o;
            }
            float Rand(float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend DstColor SrcColor, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float2 cell = floor(i.at * float2(210, 170));
                half n = Rand(cell + _Seed * 7.0) - 0.5;
                half rows = 0.94 + 0.06 * sin(i.at.y * 520.0);
                half band = smoothstep(0.35, 0.0, abs(frac(i.at.y * 0.5 - _Time.y * 0.07) - 0.5)) * 0.10;
                half edge = 1.0 - 0.55 * smoothstep(0.55, 1.5, dot(i.at, i.at));
                half k = 0.5 * rows * edge * (1.0 + n * _Noise * 2.0 + band - _Glitch * 0.12);
                // Washed out: a bit green in the dark, a bit pink in the light bits of the noise.
                return half4(k * 1.02, k * 1.04, k * 0.94, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float y = i.at.y * 0.5 + 0.5;
                // The band of snow at the bottom, and the ones that shoot through when the tape jumps.
                half low = smoothstep(0.055, 0.0, y) * 0.8;
                float at = frac(_Seed * 0.137), wide = 0.02 + 0.05 * Rand(float2(_Seed, 3.0));
                half shot = _Glitch * (smoothstep(wide, 0.0, abs(y - at)) + 0.6 * smoothstep(0.02, 0.0, abs(y - frac(at + 0.37))));
                half streak = step(0.72, Rand(float2(floor(i.at.x * 40.0 + _Seed * 13.0), floor(y * 260.0) + _Seed * 3.0)));
                half dust = step(0.9994, Rand(floor(i.at * float2(150, 120)) + _Seed * 11.0)) * 0.5;
                half v = (low + shot) * streak * 0.55 + dust + 0.012;
                return half4(v, v, v * 1.05, 0);
            }
            ENDHLSL
        }
    }
}
