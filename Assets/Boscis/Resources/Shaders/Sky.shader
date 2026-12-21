// The sky: colour gradient, sun or moon, drifting clouds, stars at night.
Shader "Boscis/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.2,0.5,0.9,1)
        _Horizon ("Horizon", Color) = (0.8,0.9,1,1)
        _Bottom ("Below", Color) = (0.4,0.45,0.4,1)
        _SunColor ("Sun", Color) = (1,0.95,0.8,1)
        _SunDir ("Sun direction", Vector) = (0,1,0,0)
        _SunSize ("Sun size", Float) = 0.9985
        _Clouds ("Clouds", Range(0,1)) = 0.5
        _Stars ("Stars", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Horizon, _Bottom, _SunColor;
                float4 _SunDir;
                float _SunSize;
                half _Clouds, _Stars;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.55));
                c = lerp(c, _Bottom.rgb, saturate(-d.y * 6.0));

                float s = dot(d, normalize(_SunDir.xyz));
                c += _SunColor.rgb * (pow(saturate(s), 24.0) * 0.22);
                c = lerp(c, _SunColor.rgb * 1.15, smoothstep(_SunSize, _SunSize + 0.0009, s));

                if (_Stars > 0.0 && d.y > 0.0)
                {
                    float2 g = d.xz / (d.y + 0.35) * 42.0;
                    float2 cell = floor(g);
                    float h = hash(cell);
                    float2 off = float2(hash(cell + 7.1), hash(cell + 3.7)) * 0.6 + 0.2;
                    float r = length(frac(g) - off);
                    float tw = 0.7 + 0.3 * sin(_Time.y * (1.0 + h * 3.0) + h * 40.0);
                    c += step(0.82, h) * smoothstep(0.11, 0.0, r) * tw * _Stars * saturate(d.y * 5.0);
                }
                if (_Clouds > 0.0 && d.y > 0.01)
                {
                    float2 p = d.xz / (d.y + 0.12) * 1.1 + _Time.y * 0.006;
                    float n = noise(p) * 0.55 + noise(p * 2.1 + 5.0) * 0.28 + noise(p * 4.3 + 9.0) * 0.17;
                    float a = smoothstep(0.52, 0.72, n) * _Clouds * saturate(d.y * 5.0);
                    float lit = smoothstep(0.5, 0.95, n);
                    half3 cloud = lerp(half3(1, 1, 1) * (0.35 + _Horizon.rgb * 0.75), _Horizon.rgb * 0.82, lit * 0.6);
                    c = lerp(c, cloud, a);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
