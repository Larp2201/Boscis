// A cover on the big screen (UI/Covers.cs). Flat, but it doesn't look it: the picture sits deep behind its frame and moves when your head does.
Shader "Boscis/Cover"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Picture", 2D) = "black" {}
        _Light ("How bright", Float) = 1
        _Glow ("It's the one", Range(0,1)) = 0
        _Crop ("How much of the picture's width", Float) = 0.42
        _Kind ("0 cover, 1 its reflection, 2 the glow behind it", Float) = 0
        [HideInInspector] _Src ("", Float) = 1
        [HideInInspector] _Dst ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "IgnoreProjector"="True" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Blend [_Src] [_Dst]
        ZWrite [_ZWrite]
        Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Light, _Glow, _Crop, _Kind, _Src, _Dst, _ZWrite;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; float3 eye : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.size = v.size;
                o.eye = TransformWorldToObject(GetCameraPositionWS()) - v.positionOS.xyz;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 half_ = i.size * 0.5, p = (i.uv - 0.5) * i.size;             // metres from the middle
                if (_Kind > 1.5)
                {
                    // Light that leaks out from behind the one in the middle.
                    float2 q = max(abs(p) - half_ * 0.80, 0);
                    half d = saturate(1.0 - length(q) / (0.20 * i.size.x));
                    half beat = 0.9 + 0.1 * sin(_Time.y * 2.1);
                    return half4(half3(1.0, 0.72, 0.30) * (d * d * d * 0.75 * _Glow * beat), 0);
                }
                const float round_ = 0.07;
                float2 c = abs(p) - half_ + round_;
                float out_ = length(max(c, 0)) + min(max(c.x, c.y), 0) - round_;     // under 0: on the cover
                clip(-out_);
                float inner = -out_;                                                  // how far from the edge
                float2 uv = i.uv;
                if (_Kind > 0.5) uv.y = 1.0 - uv.y;
                // Through the frame you look at something that's further away.
                float2 look = clamp(i.eye.xy / max(0.4, i.eye.z), -1.2, 1.2) * float2(-1, 1); // uv runs the other way than x
                float2 deep = (uv - 0.5) * 0.90 + 0.5 - look * float2(0.055, _Kind > 0.5 ? -0.04 : 0.04);
                float2 at = float2(0.5 + (deep.x - 0.5) * _Crop, deep.y);
                half3 pic = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, at).rgb;
                pic = pic * 1.06 + pic * pic * 0.18;
                // Darker in the corners and at the bottom, where its name is.
                pic *= 1.0 - 0.45 * smoothstep(0.32, 0.75, length((uv - 0.5) * float2(1.0, 1.0)));
                pic *= lerp(0.22, 1.0, smoothstep(0.02, 0.34, uv.y));
                // The frame throws a shadow on it, more on the side you don't look from.
                float2 lean = float2(uv.x - 0.5, uv.y - 0.5) * i.size + look * 0.05;
                float2 s = half_ - abs(lean) - 0.035;
                pic *= 0.35 + 0.65 * smoothstep(0.0, 0.10, min(s.x, s.y));
                half frame = 1.0 - smoothstep(0.030, 0.034, inner);
                half3 metal = lerp(half3(0.035, 0.04, 0.06), half3(0.55, 0.60, 0.72), saturate(0.5 + 0.5 * sin((uv.x * 0.7 + uv.y) * 5.0 + look.x * 5.0 - 0.6)) * 0.35);
                metal = lerp(metal, half3(1.0, 0.76, 0.34), _Glow * (0.55 + 0.45 * saturate(uv.y)));
                half3 col = lerp(pic, metal, frame);
                // A streak of light slides over the glass as you move.
                float shine = uv.x + uv.y * 0.55 - look.x * 1.5 - 0.95;
                col += (exp2(-shine * shine * 90.0) * 0.10 + exp2(-(shine + 0.16) * (shine + 0.16) * 900.0) * 0.07) * (1.0 - frame);
                col *= _Light;
                if (_Kind > 0.5)
                {
                    half fade = saturate((i.uv.y - 0.52) / 0.48);
                    return half4(col * (fade * fade * 0.34), 1);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
