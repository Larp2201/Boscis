// Rain: every streak and every ring on the ground finds its own place from the seed in its corner. Visual/Rain.cs
Shader "Boscis/Rain"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D_FLOAT(_BoscisRoof); SAMPLER(sampler_BoscisRoof);
            float4 _BoscisRoofAt, _BoscisRain;
            half _BoscisBlack;
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; half2 how : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 seed = v.positionOS.xyz, eye = GetCameraPositionWS();
                bool ring = v.uv.y > 1.5;
                float span = ring ? 16.0 : 20.0, t = _Time.y;
                float2 at = seed.xz * span;
                float life = 0;
                if (ring) { life = t * 2.3 + seed.y * 7.0; at += frac(floor(life) * float2(0.7548, 0.5698)) * span; life = frac(life); }
                at = at - floor((at - eye.xz) / span + 0.5) * span;                       // always round you
                float roof = SAMPLE_TEXTURE2D_LOD(_BoscisRoof, sampler_BoscisRoof, at * _BoscisRoofAt.x, 0).r;
                float land = max(roof, _BoscisRain.y);
                float3 p;
                o.uv = float3(v.uv.x, ring ? v.uv.y - 2.0 : v.uv.y, ring ? 1.0 : 0.0);
                float show = seed.y < _BoscisRain.x ? 1.0 : 0.0;
                if (ring)
                {
                    float r = 0.015 + life * 0.07;
                    p = float3(at.x, land + 0.012, at.y) + float3(v.uv.x * 2.0 - 1.0, 0, (v.uv.y - 2.0) * 2.0 - 1.0) * r;
                    o.how = half2(1.0 - life, life);
                    show *= step(land, eye.y + 1.0) * step(-150.0, land);
                }
                else
                {
                    float y = frac(seed.y * 13.7 - t * (0.85 + seed.x * 0.25)) * 11.0 + eye.y - 4.0;
                    float3 slant = normalize(float3(0.05, 1, 0.09)), side = normalize(cross(slant, float3(at.x, y, at.y) - eye));
                    p = float3(at.x, y, at.y) + slant * (v.uv.y * 0.55) + side * ((v.uv.x - 0.5) * 0.009);
                    o.how = half2(saturate(distance(p, eye) * 0.8 - 0.3), 0);
                    show *= step(land, y);
                }
                o.positionCS = show > 0.0 ? TransformWorldToHClip(p) : float4(0, 0, -9, 1);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half a;
                if (i.uv.z > 0.5) { float d = length(i.uv.xy * 2.0 - 1.0); a = saturate(1.0 - abs(d - 0.82) * 7.0) * i.how.x * 0.5; }
                else a = (1.0 - abs(i.uv.x * 2.0 - 1.0)) * smoothstep(0.0, 0.5, i.uv.y) * (1.0 - i.uv.y * 0.4) * 0.30 * i.how.x;
                return half4(half3(0.72, 0.80, 0.88) * (1.0 - _BoscisBlack * 0.9), a);
            }
            ENDHLSL
        }
    }
}
