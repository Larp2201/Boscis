// Eyes that don't work: grain that never stops, dark blots and black edges (Visual/Sonar.cs). The first pass takes away, the second adds.
Shader "Boscis/Snow"
{
    Properties { _Amount ("Amount", Range(0, 1)) = 0  _Dark ("Dark", Range(0, 1)) = 0  _Seed ("Seed", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Overlay+40" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Amount, _Dark, _Seed;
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
            Blend DstColor Zero, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                half n = Rand(floor(i.at * float2(230, 210)) + _Seed * 7.0);
                float2 q = i.at + float2(sin(i.at.y * 3.0 + _Time.y * 0.7), cos(i.at.x * 2.6 - _Time.y * 0.6)) * 0.22;
                half blot = smoothstep(0.45, 0.95, sin(q.x * 4.1 + _Time.y * 0.5) * sin(q.y * 3.7 - _Time.y * 0.4));
                half edge = smoothstep(0.12, 1.15, dot(i.at, i.at));
                half k = lerp(1.0, (0.35 + 0.65 * n) * (1.0 - 0.75 * blot) * (1.0 - 0.94 * edge), _Amount);
                return half4((k * (1.0 - _Dark)).xxx, 1);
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
                half n = Rand(floor(i.at * float2(230, 210)) + _Seed * 13.0 + 5.0);
                half v = (step(0.86, n) * 0.15 + n * 0.035) * _Amount * (1.0 - _Dark);
                return half4(v, v, v, 0);
            }
            ENDHLSL
        }
    }
}
