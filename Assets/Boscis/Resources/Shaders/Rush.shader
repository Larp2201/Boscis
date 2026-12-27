// Motion blur, a cheap one: what was just drawn, smeared the way your head and the ground went since the last frame. No post-processing.
Shader "Boscis/Rush"
{
    SubShader
    {
        Tags { "Queue"="Transparent-490" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            float4x4 _RushTurn;     // from how you look now to how you looked a moment ago (camera space)
            float4 _RushMove;       // how far you've moved, in the old camera space; w = how strong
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
            float2 Uv(float2 clip) { return float2(clip.x, clip.y * _ProjectionParams.x) * 0.5 + 0.5; }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4x4 p = UNITY_MATRIX_P;
                // Things low in the picture are close to you, the rest is further away.
                float3 ray = float3((i.at.x + p._m02) / p._m00, (i.at.y + p._m12) / p._m11, -1);
                float far = ray.y < -0.05 ? clamp(0.9 / -ray.y, 1.5, 14.0) : 14.0;
                float3 was = mul((float3x3)_RushTurn, ray * far) + _RushMove.xyz;
                if (was.z > -0.1) return 0;
                float2 old = float2(was.x * p._m00 + was.z * p._m02, was.y * p._m11 + was.z * p._m12) / -was.z;
                float2 step = (Uv(old) - Uv(i.at)) * _RushMove.w;
                float len = length(step);
                step *= min(1.0, 0.05 / max(len, 1e-5));
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float jit = frac(sin(dot(i.positionCS.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                half3 c = 0;
                for (int k = 0; k < 6; k++) c += SampleSceneColor(saturate(uv + step * ((k + jit) / 5.0 - 0.5)));
                // The middle of the picture stays readable.
                half a = saturate(len * 90.0 - 0.15) * (0.55 + 0.45 * saturate(dot(i.at, i.at) * 1.6));
                return half4(c / 6.0, a);
            }
            ENDHLSL
        }
    }
}
