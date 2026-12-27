// White water behind a boat: patches of foam that break up as they get older (the trail's alpha). Things/Boat.cs
Shader "Boscis/Wake"
{
    Properties { _Fizz ("How fine", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Fizz;
            CBUFFER_END
            half _BoscisBlack;
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float3 at : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.at);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float blot(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.at.xz * _Fizz;
                float n = blot(p * 1.7 + _Time.y * 0.15) * 0.6 + blot(p * 4.9 - _Time.y * 0.2) * 0.4;
                float mid = 1.0 - abs(i.uv.y * 2.0 - 1.0);                    // 0 at the edges
                float a = smoothstep(1.0 - i.color.a, 1.35 - i.color.a, n + 0.22 * (1.0 - mid)) * smoothstep(0.0, 0.18, mid);
                half3 c = half3(0.88, 0.95, 0.98) * (1.0 - _BoscisBlack);
                return half4(MixFog(c, i.fog), saturate(a) * 0.85);
            }
            ENDHLSL
        }
    }
}
