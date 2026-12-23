// The glass of the old computer's monitor: scan lines, glowing dots, dark corners, and a picture that opens out of a line when it's
// switched on. The lines fade away before they'd start to flicker in the distance.
Shader "Boscis/Crt"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _On ("Switched on", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _On;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetCameraPositionWS() - p;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv - 0.5;
                // First a bright line across the middle, then the picture opens.
                float tall = max(0.006, saturate(_On * 1.6 - 0.6)), wide = max(0.004, saturate(_On * 2.5));
                float2 p = float2(q.x / wide, q.y / tall) * 1.035 + 0.5; // a dark rim round the picture
                half inside = step(abs(p.x - 0.5), 0.5) * step(abs(p.y - 0.5), 0.5) * step(0.001, _On);
                half3 c = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, p, ddx(i.uv), ddy(i.uv)).rgb;
                half3 soft = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, p, 3.0).rgb;
                float rows = p.y * 240.0;
                half clear = 1.0 - saturate(fwidth(i.uv.y * 240.0) * 1.8 - 0.5);
                half lines = 1.0 - 0.3 * clear * (0.5 + 0.5 * cos(rows * 6.28318));
                c = c * lines * 1.08 + soft * 0.13;
                // A slow band of brightness that rolls down, and a trace of flicker.
                half band = frac(p.y + _Time.y * 0.17);
                c *= 1.0 + 0.05 * band * band + 0.012 * sin(_Time.y * 61.0);
                c *= 1.0 - dot(q, q) * 0.55;
                c = lerp(c, half3(0.9, 0.97, 1.0), saturate(1.0 - tall * 3.0));
                c *= inside;
                // The glass itself: nearly black, with the lamps in it when you look from the side.
                half3 n = normalize(i.normalWS), v = normalize(i.viewWS);
                half side = 1.0 - saturate(dot(n, v));
                half3 r = reflect(-v, n);
                c += half3(0.012, 0.014, 0.016) + half3(0.55, 0.6, 0.65) * (side * side * side * 0.5 + 0.10 * smoothstep(0.55, 0.75, r.y));
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
